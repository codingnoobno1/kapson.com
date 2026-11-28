using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Vispl_Kapson.Contracts.Auth;

namespace Vispl_Kapson.Identity.Enterprise;

public interface IEnterpriseLifecycleService
{
    Task<HrmsLifecycleEventResultDto> ProcessEventAsync(HrmsLifecycleEventRequest request, CancellationToken ct = default);
}

/// <summary>
/// Processes idempotent workforce lifecycle events pushed from VISPL HRMS into
/// KapsonEnterpriseAuthDb using a transactional SQL Inbox (identity.LifecycleInbox):
/// - hrms.employee.hired.v1       -> Auto-provisions §4.4 non-name KPS-EMP-* account + Employee/Manager role
/// - hrms.employee.transferred.v1 -> Updates AllowedStoreCodes / AllowedCompanyCodes / DisplayName
/// - hrms.employee.terminated.v1  -> Deactivates account, rotates security stamp & revokes all refresh tokens
/// </summary>
public sealed class EnterpriseLifecycleService(
    EnterpriseIdentityDbContext dbContext,
    UserManager<EnterpriseUser> userManager,
    RoleManager<EnterpriseRole> roleManager,
    ILogger<EnterpriseLifecycleService> logger) : IEnterpriseLifecycleService
{
    /// <summary>
    /// Derives a Scope Doc §4.4 compliant opaque username (never based on a person's name)
    /// from an HRMS EmployeeNumber such as EMP-1099 -> KPS-EMP-1099.
    /// </summary>
    public static string DeriveNonNameEmployeeUserName(string employeeNumber, int collisionSuffix = 0)
    {
        var digits = new string((employeeNumber ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        string code;
        if (digits.Length >= 4)
        {
            code = digits;
        }
        else if (digits.Length > 0)
        {
            code = digits.PadLeft(4, '0');
        }
        else
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes((employeeNumber ?? "EMP").Trim().ToUpperInvariant()));
            code = Convert.ToHexString(hash)[..6];
        }

        return collisionSuffix <= 0
            ? $"KPS-EMP-{code}"
            : $"KPS-EMP-{code}-{collisionSuffix}";
    }

    public async Task<HrmsLifecycleEventResultDto> ProcessEventAsync(
        HrmsLifecycleEventRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.IdempotencyKey))
            throw new ArgumentException("IdempotencyKey is required.", nameof(request));
        if (string.IsNullOrWhiteSpace(request.EventType))
            throw new ArgumentException("EventType is required.", nameof(request));
        if (string.IsNullOrWhiteSpace(request.EmployeeNumber))
            throw new ArgumentException("EmployeeNumber is required.", nameof(request));

        var tenantKey = string.IsNullOrWhiteSpace(request.TenantKey)
            ? "kapson"
            : request.TenantKey.Trim().ToLowerInvariant();
        var idempotencyKey = request.IdempotencyKey.Trim();
        var eventType = request.EventType.Trim().ToLowerInvariant();
        var employeeNumber = request.EmployeeNumber.Trim();

        // Fast-path idempotent replay check before starting a write transaction
        var existingInbox = await dbContext.LifecycleInbox.AsNoTracking()
            .SingleOrDefaultAsync(x => x.TenantKey == tenantKey && x.IdempotencyKey == idempotencyKey, ct);
        if (existingInbox is not null)
        {
            logger.LogInformation("Deduplicated replayed HRMS lifecycle event {EventType} ({Key}).", eventType, idempotencyKey);
            return new HrmsLifecycleEventResultDto(
                existingInbox.IdempotencyKey,
                existingInbox.EventType,
                AlreadyProcessed: true,
                existingInbox.AccountUserName,
                existingInbox.ActionTaken,
                existingInbox.ProcessedUtc);
        }

        var now = DateTimeOffset.UtcNow;
        HrmsLifecycleEventResultDto? outcome = null;

        try
        {
            var strategy = dbContext.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await dbContext.Database.BeginTransactionAsync(ct);

                var doubleCheck = await dbContext.LifecycleInbox.AsNoTracking()
                    .SingleOrDefaultAsync(x => x.TenantKey == tenantKey && x.IdempotencyKey == idempotencyKey, ct);
                if (doubleCheck is not null)
                {
                    outcome = new HrmsLifecycleEventResultDto(
                        doubleCheck.IdempotencyKey,
                        doubleCheck.EventType,
                        AlreadyProcessed: true,
                        doubleCheck.AccountUserName,
                        doubleCheck.ActionTaken,
                        doubleCheck.ProcessedUtc);
                    return;
                }

                var (accountUserName, actionTaken) = eventType switch
                {
                    HrmsLifecycleEventTypes.EmployeeHired => await HandleHiredAsync(tenantKey, employeeNumber, request, now, ct),
                    HrmsLifecycleEventTypes.EmployeeTransferred => await HandleTransferredAsync(tenantKey, employeeNumber, request, now, ct),
                    HrmsLifecycleEventTypes.EmployeeTerminated => await HandleTerminatedAsync(tenantKey, employeeNumber, request, now, ct),
                    _ => (null, $"IGNORED_UNKNOWN_EVENT:{eventType}")
                };

                var inboxEntry = new EnterpriseLifecycleInboxEntity
                {
                    TenantKey = tenantKey,
                    IdempotencyKey = idempotencyKey,
                    EventType = eventType,
                    EmployeeNumber = employeeNumber,
                    AccountUserName = accountUserName,
                    ActionTaken = actionTaken,
                    ProcessedUtc = now
                };
                dbContext.LifecycleInbox.Add(inboxEntry);
                await dbContext.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                outcome = new HrmsLifecycleEventResultDto(
                    idempotencyKey,
                    eventType,
                    AlreadyProcessed: false,
                    accountUserName,
                    actionTaken,
                    now);
            });
        }
        catch (DbUpdateException)
        {
            // Concurrent delivery of the same IdempotencyKey hit UNIQUE(TenantKey, IdempotencyKey)
            var raced = await dbContext.LifecycleInbox.AsNoTracking()
                .SingleOrDefaultAsync(x => x.TenantKey == tenantKey && x.IdempotencyKey == idempotencyKey, ct);
            if (raced is not null)
            {
                return new HrmsLifecycleEventResultDto(
                    raced.IdempotencyKey,
                    raced.EventType,
                    AlreadyProcessed: true,
                    raced.AccountUserName,
                    raced.ActionTaken,
                    raced.ProcessedUtc);
            }
            throw;
        }

        logger.LogInformation("Processed HRMS lifecycle event {EventType} for {EmpNo}: {Action} (user={User}).",
            eventType, employeeNumber, outcome!.ActionTaken, outcome.AccountUserName ?? "-");

        return outcome!;
    }

    private async Task<(string? AccountUserName, string ActionTaken)> HandleHiredAsync(
        string tenantKey,
        string employeeNumber,
        HrmsLifecycleEventRequest request,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var displayName = string.IsNullOrWhiteSpace(request.DisplayName) ? employeeNumber : request.DisplayName.Trim();
        var storeScope = NormalizeScope(request.LocationCode, "*");
        var companyScope = NormalizeScope(request.CompanyCode, "KAPSON-RETAIL");

        var existing = await dbContext.Users
            .FirstOrDefaultAsync(u => u.TenantKey == tenantKey && u.EmployeeNumber == employeeNumber, ct);

        if (existing is not null)
        {
            existing.DisplayName = displayName;
            existing.AllowedStoreCodes = storeScope;
            existing.AllowedCompanyCodes = companyScope;
            existing.IsActive = true;
            existing.MobileAccessEnabled = true;
            existing.UpdatedUtc = now;
            EnsureSucceeded(await userManager.UpdateAsync(existing));

            AddAudit(tenantKey, "LIFECYCLE_REHIRED", existing.Id, new
            {
                existing.UserName,
                employeeNumber,
                existing.AllowedStoreCodes,
                existing.AllowedCompanyCodes,
                request.IdempotencyKey
            });

            return (existing.UserName, "REACTIVATED_AND_UPDATED");
        }

        // Generate a §4.4 non-name username that does not collide with an existing account
        var userName = DeriveNonNameEmployeeUserName(employeeNumber);
        for (var attempt = 1; await userManager.FindByNameAsync(userName) is not null && attempt <= 20; attempt++)
        {
            userName = DeriveNonNameEmployeeUserName(employeeNumber, attempt);
        }

        var (valid, err) = NonNameUsernamePolicy.Validate(userName, displayName);
        if (!valid)
        {
            throw new InvalidOperationException(err ?? "Derived username failed §4.4 policy.");
        }

        var email = string.IsNullOrWhiteSpace(request.Email)
            ? $"{userName.ToLowerInvariant()}@employees.{tenantKey}.local"
            : request.Email.Trim();

        var newUser = new EnterpriseUser
        {
            TenantKey = tenantKey,
            Portal = AccountPortal.Employee,
            UserName = userName,
            Email = email,
            EmailConfirmed = true,
            DisplayName = displayName,
            EmployeeNumber = employeeNumber,
            AllowedCompanyCodes = companyScope,
            AllowedStoreCodes = storeScope,
            AllowedBrandCodes = "*",
            AllowedFinancialYears = "FY2026-27",
            IsActive = true,
            MobileAccessEnabled = true,
            MustChangePassword = true,
            LockoutEnabled = true,
            CreatedUtc = now,
            UpdatedUtc = now,
            CreatedByUserId = "service:vispl-hrms"
        };

        var randomSecret = $"Kps!{Convert.ToHexString(RandomNumberGenerator.GetBytes(8))}a9#";
        EnsureSucceeded(await userManager.CreateAsync(newUser, randomSecret));

        var desiredRoleCode = request.IsManager ? "REPORTING_MANAGER" : "EMPLOYEE";
        var desiredRoleName = EnterpriseAccessRoleService.BuildInternalName(tenantKey, AccountPortal.Employee, desiredRoleCode);
        if (await roleManager.RoleExistsAsync(desiredRoleName))
        {
            EnsureSucceeded(await userManager.AddToRoleAsync(newUser, desiredRoleName));
        }
        else
        {
            var fallbackRole = EnterpriseAccessRoleService.BuildInternalName(tenantKey, AccountPortal.Employee, "EMPLOYEE");
            if (await roleManager.RoleExistsAsync(fallbackRole))
            {
                EnsureSucceeded(await userManager.AddToRoleAsync(newUser, fallbackRole));
            }
        }

        AddAudit(tenantKey, "LIFECYCLE_HIRED", newUser.Id, new
        {
            newUser.UserName,
            employeeNumber,
            newUser.DisplayName,
            newUser.AllowedStoreCodes,
            newUser.AllowedCompanyCodes,
            RoleCode = desiredRoleCode,
            request.IdempotencyKey
        });

        return (newUser.UserName, $"PROVISIONED_{desiredRoleCode}");
    }

    private async Task<(string? AccountUserName, string ActionTaken)> HandleTransferredAsync(
        string tenantKey,
        string employeeNumber,
        HrmsLifecycleEventRequest request,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.TenantKey == tenantKey && u.EmployeeNumber == employeeNumber, ct);

        if (user is null)
        {
            return (null, "NO_ACCOUNT_TO_TRANSFER");
        }

        var oldStores = user.AllowedStoreCodes;
        if (!string.IsNullOrWhiteSpace(request.DisplayName))
        {
            user.DisplayName = request.DisplayName.Trim();
        }
        if (!string.IsNullOrWhiteSpace(request.LocationCode))
        {
            user.AllowedStoreCodes = request.LocationCode.Trim().ToUpperInvariant();
        }
        if (!string.IsNullOrWhiteSpace(request.CompanyCode))
        {
            user.AllowedCompanyCodes = request.CompanyCode.Trim().ToUpperInvariant();
        }

        user.UpdatedUtc = now;
        EnsureSucceeded(await userManager.UpdateAsync(user));

        if (request.IsManager && user.Portal == AccountPortal.Employee)
        {
            var managerRole = EnterpriseAccessRoleService.BuildInternalName(tenantKey, AccountPortal.Employee, "REPORTING_MANAGER");
            if (await roleManager.RoleExistsAsync(managerRole) && !await userManager.IsInRoleAsync(user, managerRole))
            {
                EnsureSucceeded(await userManager.AddToRoleAsync(user, managerRole));
            }
        }

        AddAudit(tenantKey, "LIFECYCLE_TRANSFERRED", user.Id, new
        {
            user.UserName,
            employeeNumber,
            PreviousStores = oldStores,
            NewStores = user.AllowedStoreCodes,
            user.AllowedCompanyCodes,
            request.DepartmentCode,
            request.IdempotencyKey
        });

        return (user.UserName, $"SCOPE_UPDATED:{user.AllowedStoreCodes}");
    }

    private async Task<(string? AccountUserName, string ActionTaken)> HandleTerminatedAsync(
        string tenantKey,
        string employeeNumber,
        HrmsLifecycleEventRequest request,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.TenantKey == tenantKey && u.EmployeeNumber == employeeNumber, ct);

        if (user is null)
        {
            return (null, "NO_ACCOUNT_TO_TERMINATE");
        }

        user.IsActive = false;
        user.MobileAccessEnabled = false;
        user.UpdatedUtc = now;
        EnsureSucceeded(await userManager.UpdateAsync(user));
        EnsureSucceeded(await userManager.UpdateSecurityStampAsync(user));

        var activeTokens = await dbContext.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedUtc == null && t.ConsumedUtc == null && t.ExpiresUtc > now)
            .ToListAsync(ct);

        var reason = string.IsNullOrWhiteSpace(request.Reason)
            ? "Terminated in VISPL HRMS"
            : request.Reason.Trim();

        foreach (var token in activeTokens)
        {
            token.RevokedUtc = now;
            token.RevokedReason = reason;
        }

        AddAudit(tenantKey, "LIFECYCLE_TERMINATED", user.Id, new
        {
            user.UserName,
            employeeNumber,
            RevokedRefreshTokens = activeTokens.Count,
            Reason = reason,
            request.IdempotencyKey
        });

        return (user.UserName, $"DEACTIVATED_AND_REVOKED_TOKENS:{activeTokens.Count}");
    }

    private void AddAudit(string tenantKey, string action, string subjectId, object detail)
    {
        dbContext.IdentityAudits.Add(new EnterpriseAuditEntry
        {
            TenantKey = tenantKey,
            ActorUserId = "service:vispl-hrms",
            Action = action,
            SubjectType = "Account",
            SubjectId = subjectId,
            DetailJson = JsonSerializer.Serialize(detail),
            OccurredUtc = DateTimeOffset.UtcNow
        });
    }

    private static string NormalizeScope(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim().ToUpperInvariant();

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
