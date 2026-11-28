using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Vispl_Kapson.Contracts.Auth;

namespace Vispl_Kapson.Identity.Enterprise;

public interface IEnterpriseAccessAccountService
{
    Task<IReadOnlyList<AccessAccountDto>> GetAllAsync(string tenantKey, AccountPortal? portal = null, CancellationToken ct = default);
    Task<AccessAccountDto> CreateAsync(CreateAccessAccountRequest request, string? actorUserId = null, CancellationToken ct = default);
    Task<AccessAccountDto> UpdateAsync(UpdateAccessAccountRequest request, string? actorUserId = null, CancellationToken ct = default);
    Task SetActiveAsync(string accountId, bool isActive, string? actorUserId = null, CancellationToken ct = default);
    Task SetMobileAccessAsync(string accountId, bool enabled, string? actorUserId = null, CancellationToken ct = default);
    Task UnlockAsync(string accountId, string? actorUserId = null, CancellationToken ct = default);
    Task ResetPasswordAsync(ResetAccountPasswordRequest request, string? actorUserId = null, CancellationToken ct = default);

    Task<IReadOnlyList<TenantChannelPolicyDto>> GetTenantsAsync(CancellationToken ct = default);
    Task<TenantChannelPolicyDto?> GetTenantPolicyAsync(string tenantKey, CancellationToken ct = default);
    Task<TenantChannelPolicyDto> SaveTenantPolicyAsync(TenantChannelPolicyDto policy, string? actorUserId = null, CancellationToken ct = default);
    Task<IReadOnlyList<IdentityAuditDto>> GetAuditLogsAsync(string? tenantKey = null, int take = 100, CancellationToken ct = default);
}

/// <summary>
/// Copied &amp; enhanced from Vispl.HRManagement.Identity.Admin.AccessAccountService.
/// Enforces Scope Doc §4.4 (non-name usernames), org scoping (Company/Store/Brand/FY),
/// DB-driven Mobile API switches, and full security auditing.
/// </summary>
public sealed class EnterpriseAccessAccountService(
    EnterpriseIdentityDbContext dbContext,
    UserManager<EnterpriseUser> userManager,
    IHrmsIntegrationClient? hrmsIntegration = null) : IEnterpriseAccessAccountService
{
    public async Task<IReadOnlyList<AccessAccountDto>> GetAllAsync(
        string tenantKey,
        AccountPortal? portal = null,
        CancellationToken ct = default)
    {
        var key = tenantKey.Trim().ToLowerInvariant();
        var users = await dbContext.Users.AsNoTracking()
            .Where(u => u.TenantKey == key &&
                        u.Portal != AccountPortal.Platform &&
                        (!portal.HasValue || u.Portal == portal.Value))
            .OrderBy(u => u.Portal)
            .ThenBy(u => u.DisplayName)
            .ToListAsync(ct);

        return await MapAsync(users, ct);
    }

    public async Task<AccessAccountDto> CreateAsync(
        CreateAccessAccountRequest request,
        string? actorUserId = null,
        CancellationToken ct = default)
    {
        if (request.Portal == AccountPortal.Platform)
            throw new InvalidOperationException("Platform administrator accounts are provisioned separately.");

        var tenant = await dbContext.TenantChannelPolicies.AsNoTracking()
            .SingleOrDefaultAsync(t => t.TenantKey == request.TenantKey.Trim().ToLowerInvariant(), ct)
            ?? throw new InvalidOperationException($"Client '{request.TenantKey}' was not found.");

        if (tenant.EnforceNonNameUsernames)
        {
            var (ok, err) = NonNameUsernamePolicy.Validate(request.UserName, request.DisplayName);
            if (!ok) throw new InvalidOperationException(err);
        }

        var roles = await ResolveRolesAsync(tenant.TenantKey, request.Portal, request.RoleIds, ct);

        if (await userManager.FindByNameAsync(request.UserName.Trim()) is not null)
            throw new InvalidOperationException($"Username '{request.UserName.Trim()}' is already in use.");

        var normalizedEmail = userManager.NormalizeEmail(request.Email.Trim());
        if (await dbContext.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail, ct))
            throw new InvalidOperationException($"Email '{request.Email.Trim()}' is already assigned to another account.");

        EnterpriseUser? created = null;
        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await dbContext.Database.BeginTransactionAsync(ct);
            var now = DateTimeOffset.UtcNow;
            var user = new EnterpriseUser
            {
                TenantKey = tenant.TenantKey,
                Portal = request.Portal,
                UserName = request.UserName.Trim(),
                Email = request.Email.Trim(),
                EmailConfirmed = true,
                DisplayName = request.DisplayName.Trim(),
                EmployeeNumber = NormalizeOptional(request.EmployeeNumber),
                AllowedCompanyCodes = NormalizeOptional(request.AllowedCompanyCodes) ?? "KAPSON-RETAIL",
                AllowedStoreCodes = NormalizeOptional(request.AllowedStoreCodes) ?? "*",
                AllowedBrandCodes = NormalizeOptional(request.AllowedBrandCodes) ?? "*",
                AllowedFinancialYears = NormalizeOptional(request.AllowedFinancialYears) ?? "FY2026-27",
                IsActive = request.IsActive,
                MobileAccessEnabled = request.MobileAccessEnabled,
                MustChangePassword = true,
                LockoutEnabled = true,
                CreatedUtc = now,
                UpdatedUtc = now,
                CreatedByUserId = actorUserId
            };

            EnsureSucceeded(await userManager.CreateAsync(user, request.TemporaryPassword));
            EnsureSucceeded(await userManager.AddToRolesAsync(user, roles.Select(r => r.Name!)));
            AddAudit(tenant.TenantKey, actorUserId, "ACCOUNT_CREATED", "Account", user.Id, new
            {
                user.UserName,
                user.Email,
                user.DisplayName,
                Portal = user.Portal.ToString(),
                user.AllowedStoreCodes,
                user.AllowedBrandCodes,
                user.MobileAccessEnabled,
                Roles = roles.Select(r => r.RoleCode)
            });

            await dbContext.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            created = user;
        });

        return (await MapAsync([created!], ct)).Single();
    }

    public async Task<AccessAccountDto> UpdateAsync(
        UpdateAccessAccountRequest request,
        string? actorUserId = null,
        CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(request.Id)
            ?? throw new InvalidOperationException("Account was not found.");
        if (user.Portal == AccountPortal.Platform || string.IsNullOrWhiteSpace(user.TenantKey))
            throw new InvalidOperationException("Platform administrator accounts cannot be modified here.");

        var roles = await ResolveRolesAsync(user.TenantKey, user.Portal, request.RoleIds, ct);

        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await dbContext.Database.BeginTransactionAsync(ct);
            user.DisplayName = request.DisplayName.Trim();
            user.Email = request.Email.Trim();
            user.EmployeeNumber = NormalizeOptional(request.EmployeeNumber);
            user.AllowedCompanyCodes = NormalizeOptional(request.AllowedCompanyCodes) ?? "KAPSON-RETAIL";
            user.AllowedStoreCodes = NormalizeOptional(request.AllowedStoreCodes) ?? "*";
            user.AllowedBrandCodes = NormalizeOptional(request.AllowedBrandCodes) ?? "*";
            user.AllowedFinancialYears = NormalizeOptional(request.AllowedFinancialYears) ?? "FY2026-27";
            user.IsActive = request.IsActive;
            user.MobileAccessEnabled = request.MobileAccessEnabled;
            user.UpdatedUtc = DateTimeOffset.UtcNow;

            EnsureSucceeded(await userManager.UpdateAsync(user));

            var currentRoles = await userManager.GetRolesAsync(user);
            var targetRoles = roles.Select(r => r.Name!).ToList();
            var toRemove = currentRoles.Except(targetRoles, StringComparer.OrdinalIgnoreCase).ToList();
            var toAdd = targetRoles.Except(currentRoles, StringComparer.OrdinalIgnoreCase).ToList();
            if (toRemove.Count > 0) EnsureSucceeded(await userManager.RemoveFromRolesAsync(user, toRemove));
            if (toAdd.Count > 0) EnsureSucceeded(await userManager.AddToRolesAsync(user, toAdd));

            AddAudit(user.TenantKey, actorUserId, "ACCOUNT_UPDATED", "Account", user.Id, new
            {
                user.UserName,
                Portal = user.Portal.ToString(),
                user.AllowedStoreCodes,
                user.AllowedBrandCodes,
                user.IsActive,
                user.MobileAccessEnabled,
                Roles = roles.Select(r => r.RoleCode)
            });

            await dbContext.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });

        return (await MapAsync([user], ct)).Single();
    }

    public async Task SetActiveAsync(string accountId, bool isActive, string? actorUserId = null, CancellationToken ct = default)
    {
        var user = await GetClientUserAsync(accountId);
        user.IsActive = isActive;
        user.UpdatedUtc = DateTimeOffset.UtcNow;
        EnsureSucceeded(await userManager.UpdateAsync(user));
        AddAudit(user.TenantKey, actorUserId, isActive ? "ACCOUNT_ENABLED" : "ACCOUNT_DISABLED", "Account", user.Id,
            new { user.UserName, user.IsActive });
        await dbContext.SaveChangesAsync(ct);

        if (!isActive && hrmsIntegration is not null && !string.IsNullOrWhiteSpace(user.TenantKey))
        {
            await hrmsIntegration.NotifyUserRevokedAsync(
                user.TenantKey,
                user.UserName,
                user.EmployeeNumber,
                "Deactivated in Kapson Enterprise Identity (/kapmanage)",
                ct);
        }
    }

    public async Task SetMobileAccessAsync(string accountId, bool enabled, string? actorUserId = null, CancellationToken ct = default)
    {
        var user = await GetClientUserAsync(accountId);
        user.MobileAccessEnabled = enabled;
        user.UpdatedUtc = DateTimeOffset.UtcNow;
        EnsureSucceeded(await userManager.UpdateAsync(user));
        AddAudit(user.TenantKey, actorUserId, enabled ? "MOBILE_ACCESS_GRANTED" : "MOBILE_ACCESS_REVOKED", "Account", user.Id,
            new { user.UserName, Portal = user.Portal.ToString(), user.MobileAccessEnabled });
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task UnlockAsync(string accountId, string? actorUserId = null, CancellationToken ct = default)
    {
        var user = await GetClientUserAsync(accountId);
        EnsureSucceeded(await userManager.SetLockoutEndDateAsync(user, null));
        EnsureSucceeded(await userManager.ResetAccessFailedCountAsync(user));
        user.UpdatedUtc = DateTimeOffset.UtcNow;
        EnsureSucceeded(await userManager.UpdateAsync(user));
        AddAudit(user.TenantKey, actorUserId, "ACCOUNT_UNLOCKED", "Account", user.Id, new { user.UserName });
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task ResetPasswordAsync(ResetAccountPasswordRequest request, string? actorUserId = null, CancellationToken ct = default)
    {
        var user = await GetClientUserAsync(request.AccountId);
        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        EnsureSucceeded(await userManager.ResetPasswordAsync(user, token, request.TemporaryPassword));
        user.MustChangePassword = true;
        user.PasswordChangedUtc = null;
        user.UpdatedUtc = DateTimeOffset.UtcNow;
        EnsureSucceeded(await userManager.UpdateAsync(user));
        AddAudit(user.TenantKey, actorUserId, "PASSWORD_RESET", "Account", user.Id, new { user.UserName });
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<TenantChannelPolicyDto>> GetTenantsAsync(CancellationToken ct = default) =>
        (await dbContext.TenantChannelPolicies.AsNoTracking().OrderBy(t => t.DisplayName).ToListAsync(ct))
        .Select(ToPolicyDto).ToList();

    public async Task<TenantChannelPolicyDto?> GetTenantPolicyAsync(string tenantKey, CancellationToken ct = default)
    {
        var entity = await dbContext.TenantChannelPolicies.AsNoTracking()
            .SingleOrDefaultAsync(t => t.TenantKey == tenantKey.Trim().ToLowerInvariant(), ct);
        return entity is null ? null : ToPolicyDto(entity);
    }

    public async Task<TenantChannelPolicyDto> SaveTenantPolicyAsync(
        TenantChannelPolicyDto dto,
        string? actorUserId = null,
        CancellationToken ct = default)
    {
        var key = dto.TenantKey.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException("Tenant key is required.");

        var entity = await dbContext.TenantChannelPolicies.SingleOrDefaultAsync(t => t.TenantKey == key, ct);
        var isNew = entity is null;
        if (entity is null)
        {
            entity = new TenantChannelPolicyEntity
            {
                TenantKey = key,
                CreatedUtc = DateTimeOffset.UtcNow
            };
            dbContext.TenantChannelPolicies.Add(entity);
        }

        entity.DisplayName = dto.DisplayName.Trim();
        entity.PrimaryDomain = NormalizeOptional(dto.PrimaryDomain)?.ToLowerInvariant();
        entity.ManagementDomain = NormalizeOptional(dto.ManagementDomain)?.ToLowerInvariant();
        entity.ManagementPath = string.IsNullOrWhiteSpace(dto.ManagementPath) ? "/kapmanage" : dto.ManagementPath.Trim();
        entity.TimeZoneId = string.IsNullOrWhiteSpace(dto.TimeZoneId) ? "India Standard Time" : dto.TimeZoneId.Trim();
        entity.IsActive = dto.IsActive;
        entity.StorefrontEnabled = dto.StorefrontEnabled;
        entity.CareersEnabled = dto.CareersEnabled;
        entity.DirectorPortalEnabled = dto.DirectorPortalEnabled;
        entity.ErpPortalEnabled = dto.ErpPortalEnabled;
        entity.FinancePortalEnabled = dto.FinancePortalEnabled;
        entity.SupplyChainPortalEnabled = dto.SupplyChainPortalEnabled;
        entity.OperationsPortalEnabled = dto.OperationsPortalEnabled;
        entity.VmPortalEnabled = dto.VmPortalEnabled;
        entity.ProjectsPortalEnabled = dto.ProjectsPortalEnabled;
        entity.PosPortalEnabled = dto.PosPortalEnabled;
        entity.MarketingPortalEnabled = dto.MarketingPortalEnabled;
        entity.VendorPortalEnabled = dto.VendorPortalEnabled;
        entity.AssetsPortalEnabled = dto.AssetsPortalEnabled;
        entity.SecurityItPortalEnabled = dto.SecurityItPortalEnabled;
        entity.CompliancePortalEnabled = dto.CompliancePortalEnabled;
        var wasHrEnabled = entity.HrPortalEnabled;
        entity.HrPortalEnabled = dto.HrPortalEnabled;
        entity.EmployeePortalEnabled = dto.EmployeePortalEnabled;
        entity.CustomerMobileApiEnabled = dto.CustomerMobileApiEnabled;
        entity.EnterpriseMobileApiEnabled = dto.EnterpriseMobileApiEnabled;
        entity.PosApiEnabled = dto.PosApiEnabled;
        entity.MinimumMobileAppVersion = string.IsNullOrWhiteSpace(dto.MinimumMobileAppVersion) ? "0.1.0" : dto.MinimumMobileAppVersion.Trim();
        entity.EnforceNonNameUsernames = dto.EnforceNonNameUsernames;
        entity.UpdatedUtc = DateTimeOffset.UtcNow;

        AddAudit(key, actorUserId, isNew ? "TENANT_CREATED" : "TENANT_POLICY_UPDATED", "Tenant", key, new
        {
            entity.PrimaryDomain,
            entity.ManagementDomain,
            entity.ManagementPath,
            entity.CustomerMobileApiEnabled,
            entity.EnterpriseMobileApiEnabled,
            entity.PosApiEnabled,
            entity.EnforceNonNameUsernames
        });

        await dbContext.SaveChangesAsync(ct);

        if (hrmsIntegration is not null)
        {
            await hrmsIntegration.SyncTenantPolicyAsync(
                new TenantPolicySyncRequest(
                    TenantKey: entity.TenantKey,
                    DisplayName: entity.DisplayName,
                    IsActive: entity.IsActive,
                    HrPortalEnabled: entity.HrPortalEnabled),
                ct);

            if (wasHrEnabled && !entity.HrPortalEnabled)
            {
                await hrmsIntegration.NotifyTenantHrPortalDisabledAsync(
                    entity.TenantKey,
                    "Tenant HR portal disabled in Kapson Platform Control Plane",
                    ct);
            }
        }

        return ToPolicyDto(entity);
    }

    public async Task<IReadOnlyList<IdentityAuditDto>> GetAuditLogsAsync(string? tenantKey = null, int take = 100, CancellationToken ct = default)
    {
        var query = dbContext.IdentityAudits.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(tenantKey))
        {
            var key = tenantKey.Trim().ToLowerInvariant();
            query = query.Where(a => a.TenantKey == key);
        }

        return await query
            .OrderByDescending(a => a.OccurredUtc)
            .Take(Math.Clamp(take, 1, 500))
            .Select(a => new IdentityAuditDto
            {
                Id = a.Id,
                TenantKey = a.TenantKey,
                ActorUserId = a.ActorUserId,
                Action = a.Action,
                SubjectType = a.SubjectType,
                SubjectId = a.SubjectId,
                DetailJson = a.DetailJson,
                OccurredUtc = a.OccurredUtc
            })
            .ToListAsync(ct);
    }

    private async Task<EnterpriseUser> GetClientUserAsync(string accountId)
    {
        var user = await userManager.FindByIdAsync(accountId)
            ?? throw new InvalidOperationException("Account was not found.");
        if (user.Portal == AccountPortal.Platform)
            throw new InvalidOperationException("Platform administrator accounts cannot be changed here.");
        return user;
    }

    private async Task<List<EnterpriseRole>> ResolveRolesAsync(
        string tenantKey, AccountPortal portal, IEnumerable<string> roleIds, CancellationToken ct)
    {
        var distinct = roleIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
        if (distinct.Count == 0) throw new InvalidOperationException("Select at least one role.");

        var roles = await dbContext.Roles.Where(r => distinct.Contains(r.Id)).ToListAsync(ct);
        if (roles.Count != distinct.Count)
            throw new InvalidOperationException("One or more selected roles no longer exist.");
        if (roles.Any(r => r.TenantKey != tenantKey || r.Portal != portal))
            throw new InvalidOperationException("Every assigned role must belong to the same client and portal.");
        if (roles.Any(r => !r.IsActive))
            throw new InvalidOperationException("Inactive roles cannot be assigned.");
        return roles;
    }

    private async Task<IReadOnlyList<AccessAccountDto>> MapAsync(IReadOnlyList<EnterpriseUser> users, CancellationToken ct)
    {
        var userIds = users.Select(u => u.Id).ToList();
        var assignments = await (
            from ur in dbContext.UserRoles.AsNoTracking()
            join r in dbContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where userIds.Contains(ur.UserId)
            select new { ur.UserId, r.Id, r.DisplayName }
        ).ToListAsync(ct);

        var lookup = assignments.GroupBy(x => x.UserId).ToDictionary(g => g.Key, g => g.ToList());
        var now = DateTimeOffset.UtcNow;

        return users.Select(u =>
        {
            var roles = lookup.GetValueOrDefault(u.Id, []);
            return new AccessAccountDto
            {
                Id = u.Id,
                TenantKey = u.TenantKey ?? string.Empty,
                Portal = u.Portal,
                DisplayName = u.DisplayName,
                UserName = u.UserName ?? string.Empty,
                Email = u.Email ?? string.Empty,
                EmployeeNumber = u.EmployeeNumber,
                AllowedCompanyCodes = u.AllowedCompanyCodes,
                AllowedStoreCodes = u.AllowedStoreCodes,
                AllowedBrandCodes = u.AllowedBrandCodes,
                AllowedFinancialYears = u.AllowedFinancialYears,
                IsActive = u.IsActive,
                MobileAccessEnabled = u.MobileAccessEnabled,
                MustChangePassword = u.MustChangePassword,
                IsLocked = u.LockoutEnd.HasValue && u.LockoutEnd > now,
                LockoutEnd = u.LockoutEnd,
                LastLoginUtc = u.LastLoginUtc,
                CreatedUtc = u.CreatedUtc,
                UpdatedUtc = u.UpdatedUtc,
                RoleIds = roles.Select(r => r.Id).ToList(),
                RoleNames = roles.Select(r => r.DisplayName).OrderBy(n => n).ToList()
            };
        }).ToList();
    }

    private void AddAudit(string? tenantKey, string? actorUserId, string action, string subjectType, string subjectId, object detail)
    {
        dbContext.IdentityAudits.Add(new EnterpriseAuditEntry
        {
            TenantKey = tenantKey,
            ActorUserId = actorUserId,
            Action = action,
            SubjectType = subjectType,
            SubjectId = subjectId,
            DetailJson = JsonSerializer.Serialize(detail),
            OccurredUtc = DateTimeOffset.UtcNow
        });
    }

    private static TenantChannelPolicyDto ToPolicyDto(TenantChannelPolicyEntity e) => new()
    {
        TenantKey = e.TenantKey,
        DisplayName = e.DisplayName,
        PrimaryDomain = e.PrimaryDomain,
        ManagementDomain = e.ManagementDomain,
        ManagementPath = e.ManagementPath,
        TimeZoneId = e.TimeZoneId,
        IsActive = e.IsActive,
        StorefrontEnabled = e.StorefrontEnabled,
        CareersEnabled = e.CareersEnabled,
        DirectorPortalEnabled = e.DirectorPortalEnabled,
        ErpPortalEnabled = e.ErpPortalEnabled,
        FinancePortalEnabled = e.FinancePortalEnabled,
        SupplyChainPortalEnabled = e.SupplyChainPortalEnabled,
        OperationsPortalEnabled = e.OperationsPortalEnabled,
        VmPortalEnabled = e.VmPortalEnabled,
        ProjectsPortalEnabled = e.ProjectsPortalEnabled,
        PosPortalEnabled = e.PosPortalEnabled,
        MarketingPortalEnabled = e.MarketingPortalEnabled,
        VendorPortalEnabled = e.VendorPortalEnabled,
        AssetsPortalEnabled = e.AssetsPortalEnabled,
        SecurityItPortalEnabled = e.SecurityItPortalEnabled,
        CompliancePortalEnabled = e.CompliancePortalEnabled,
        HrPortalEnabled = e.HrPortalEnabled,
        EmployeePortalEnabled = e.EmployeePortalEnabled,
        CustomerMobileApiEnabled = e.CustomerMobileApiEnabled,
        EnterpriseMobileApiEnabled = e.EnterpriseMobileApiEnabled,
        PosApiEnabled = e.PosApiEnabled,
        MinimumMobileAppVersion = e.MinimumMobileAppVersion,
        EnforceNonNameUsernames = e.EnforceNonNameUsernames,
        UpdatedUtc = e.UpdatedUtc
    };

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}

