using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Vispl_Kapson.Contracts.Auth;

namespace Vispl_Kapson.Identity.Enterprise;

public interface IEnterpriseAccessRoleService
{
    IReadOnlyList<PermissionDefinitionDto> GetPermissionCatalog(AccountPortal portal);
    Task<IReadOnlyList<AccessRoleDto>> GetAllAsync(string tenantKey, AccountPortal? portal = null, CancellationToken ct = default);
    Task<AccessRoleDto> SaveAsync(SaveAccessRoleRequest request, string? actorUserId = null, CancellationToken ct = default);
    Task DeleteAsync(string roleId, string? actorUserId = null, CancellationToken ct = default);
    Task EnsureSystemRolesAsync(string tenantKey, CancellationToken ct = default);
}

/// <summary>
/// Copied &amp; enhanced from Vispl.HRManagement.Identity.Admin.AccessRoleService.
/// Automatically seeds &amp; reconciles protected System Roles across all 7 Enterprise portals.
/// </summary>
public sealed class EnterpriseAccessRoleService(
    EnterpriseIdentityDbContext dbContext,
    RoleManager<EnterpriseRole> roleManager) : IEnterpriseAccessRoleService
{
    private sealed record SystemRoleTemplate(
        AccountPortal Portal,
        string Code,
        string Name,
        string Description,
        Func<PermissionDefinitionDto, bool> PermissionFilter);

    private static readonly SystemRoleTemplate[] SystemRoles =
    [
        // Director Executive & Digital Analytics
        new(AccountPortal.Director, "DIRECTOR_EXECUTIVE", "Director & Executive Analytics",
            "Executive KPIs, kapson.com analytics, KAPSONS NOW dark stores and project/VM approvals.", _ => true),

        // Retail ERP (Merchandise, Procurement & Inventory)
        new(AccountPortal.Erp, "ERP_ADMINISTRATOR", "ERP Merchandise & Inventory Administrator",
            "Full access to Garment Item Masters, Brand Mappings, PO/SO, GRN, FIFO Lots and Replenishment.", _ => true),
        new(AccountPortal.Erp, "INVENTORY_BUYER", "Merchandise & Inventory Buyer",
            "Item Masters, Brand Mappings, PO/SO, GRN, FIFO Lots and Stock Replenishment.",
            p => p.Key.StartsWith("MERCH.", StringComparison.Ordinal) || p.Key.StartsWith("PROC.", StringComparison.Ordinal) || p.Key.StartsWith("INV.", StringComparison.Ordinal) || p.Key == "ERP.DASHBOARD.VIEW"),

        // Accounts, Finance & Budgets (VISPL FinSys)
        new(AccountPortal.Finance, "FINANCE_CONTROLLER", "Finance Controller (FinSys)",
            "Chart of Accounts, Vouchers, Auto TCS on Brand Bills, Budgets, IFRS Balance Sheet/P&L and Year-End Close.", _ => true),
        new(AccountPortal.Finance, "ACCOUNTS_EXECUTIVE", "Accounts Executive",
            "Day-to-day voucher posting, GRNI verification and financial reporting.",
            p => p.Key is "FIN.VOUCHERS.POST" or "FIN.REPORTS.VIEW"),

        // Supply Chain, WMS & Own-Brand Production
        new(AccountPortal.SupplyChain, "SCM_WAREHOUSE_LEAD", "Supply Chain & Warehouse Lead",
            "Warehouse/store grouping, 45-day IST execution, Auto-PO, quotations and own-brand production.", _ => true),

        // Store Operations & Mobile KPIs
        new(AccountPortal.Operations, "OPS_DIRECTOR", "Store Operations Director",
            "Store KPIs, daily/weekly/yearly targets, AI flaw alerts and KAPSONS auto-replenishment control.", _ => true),

        // Visual Merchandising & PSPD Studio
        new(AccountPortal.VisualMerchandising, "VM_STUDIO_LEAD", "Visual Merchandising & PSPD Lead",
            "Automated PSPD analytics, store sq-ft floor layouts, mannequin outfit approvals and AI window checks.", _ => true),

        // Business Development & New-Store Projects
        new(AccountPortal.Projects, "BD_PROJECTS_MANAGER", "BD & New-Store Projects Manager",
            "BD scientific location studies, Projects opening checkpoints and 12-week AI handover.", _ => true),

        // Store & Touch POS
        new(AccountPortal.Pos, "POS_STORE_MANAGER", "POS Store Manager",
            "Billing, FIFO/dual-MRP sales, return approvals, loyalty/schemes and end-of-day shift close.", _ => true),
        new(AccountPortal.Pos, "POS_CASHIER", "POS Cashier",
            "Counter billing, barcode/EAN scanning and loyalty redemption.",
            p => p.Key is "POS.BILLING.SELL" or "POS.PROMOS.APPLY"),

        // CRM Loyalty & Marketing Campaigns
        new(AccountPortal.Marketing, "CRM_MARKETING_MANAGER", "CRM & Campaigns Manager",
            "Customer loyalty tiers, festival schemes and Core vs. Fashion discount rule enforcement.", _ => true),

        // Vendor / B2B Brand Portal
        new(AccountPortal.Vendor, "BRAND_PARTNER", "Brand / Vendor Partner",
            "Own-brand sales dashboard, ranking reports and PO / SO exchange.", _ => true),

        // Asset Management (Separate Portal)
        new(AccountPortal.AssetAdmin, "ASSET_MANAGER", "Asset & Maintenance Manager",
            "Manage store & HQ fixed assets (ACs, computers, POS hardware) and maintenance tickets.", _ => true),

        // IT, Security & AI Vision
        new(AccountPortal.SecurityIt, "IT_SECURITY_LEAD", "IT, Security & AI Vision Lead",
            "Footfall positioning, object detection alerts and agent-based department request routing.", _ => true),

        // CS Compliance & Quality (QC)
        new(AccountPortal.ComplianceQuality, "CS_COMPLIANCE_LEAD", "CS Compliance & Quality Lead",
            "Company Secretarial & statutory filing agenda plus inbound garment quality inspections.", _ => true),

        // HR & Payroll (Preserved from kapson_hrms)
        new(AccountPortal.Hr, "HR_ADMINISTRATOR", "HR Administrator",
            "Full HR, 8-section Employee Master, Recruitment, Attendance, Leave and Payroll access.", _ => true),
        new(AccountPortal.Hr, "HR_EXECUTIVE", "HR Executive",
            "Day-to-day employee, recruitment, attendance and leave operations.",
            p => !p.Key.StartsWith("PAYROLL.", StringComparison.Ordinal)),

        // Employee Self-Service
        new(AccountPortal.Employee, "EMPLOYEE", "Employee",
            "Standard employee self-service mobile access.",
            p => p.Key.StartsWith("SELF.", StringComparison.Ordinal)),
        new(AccountPortal.Employee, "REPORTING_MANAGER", "Reporting Manager",
            "Employee self-service plus reporting team visibility and approvals.", _ => true)
    ];

    public IReadOnlyList<PermissionDefinitionDto> GetPermissionCatalog(AccountPortal portal) =>
        EnterprisePermissionCatalog.ForPortal(portal);

    public async Task<IReadOnlyList<AccessRoleDto>> GetAllAsync(
        string tenantKey,
        AccountPortal? portal = null,
        CancellationToken ct = default)
    {
        tenantKey = await ValidateTenantAsync(tenantKey, ct);
        await EnsureSystemRolesAsync(tenantKey, ct);

        var roles = await dbContext.Roles.AsNoTracking()
            .Where(r => r.TenantKey == tenantKey && (!portal.HasValue || r.Portal == portal.Value))
            .OrderBy(r => r.Portal)
            .ThenByDescending(r => r.IsSystem)
            .ThenBy(r => r.DisplayName)
            .ToListAsync(ct);

        var roleIds = roles.Select(r => r.Id).ToList();
        var permissions = await dbContext.RolePermissions.AsNoTracking()
            .Where(p => roleIds.Contains(p.RoleId))
            .GroupBy(p => p.RoleId)
            .ToDictionaryAsync(
                g => g.Key,
                g => g.Select(x => x.PermissionKey).OrderBy(k => k).ToList(),
                ct);

        var counts = await dbContext.UserRoles.AsNoTracking()
            .Where(ur => roleIds.Contains(ur.RoleId))
            .GroupBy(ur => ur.RoleId)
            .ToDictionaryAsync(g => g.Key, g => g.Count(), ct);

        return roles.Select(r => ToDto(r, permissions.GetValueOrDefault(r.Id, []), counts.GetValueOrDefault(r.Id))).ToList();
    }

    public async Task<AccessRoleDto> SaveAsync(
        SaveAccessRoleRequest request,
        string? actorUserId = null,
        CancellationToken ct = default)
    {
        if (request.Portal == AccountPortal.Platform)
        {
            throw new InvalidOperationException("Platform roles are protected and cannot be modified here.");
        }

        var tenantKey = await ValidateTenantAsync(request.TenantKey, ct);
        var roleCode = request.RoleCode.Trim().ToUpperInvariant();
        var permissions = request.PermissionKeys
            .Select(k => k.Trim().ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var invalid = permissions.FirstOrDefault(k => !EnterprisePermissionCatalog.IsValid(k, request.Portal));
        if (invalid is not null)
        {
            throw new InvalidOperationException($"Permission '{invalid}' does not belong to the {request.Portal} portal.");
        }

        EnterpriseRole role;
        var action = "ROLE_CREATED";
        if (string.IsNullOrWhiteSpace(request.Id))
        {
            var duplicate = await dbContext.Roles.AnyAsync(
                r => r.TenantKey == tenantKey && r.Portal == request.Portal && r.RoleCode == roleCode, ct);
            if (duplicate)
            {
                throw new InvalidOperationException($"Role code '{roleCode}' already exists for this client and portal.");
            }

            role = new EnterpriseRole
            {
                Name = BuildInternalName(tenantKey, request.Portal, roleCode),
                TenantKey = tenantKey,
                Portal = request.Portal,
                RoleCode = roleCode,
                DisplayName = request.DisplayName.Trim(),
                Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
                IsSystem = false,
                IsActive = request.IsActive,
                CreatedUtc = DateTimeOffset.UtcNow,
                UpdatedUtc = DateTimeOffset.UtcNow
            };
            EnsureSucceeded(await roleManager.CreateAsync(role));
        }
        else
        {
            role = await roleManager.FindByIdAsync(request.Id)
                ?? throw new InvalidOperationException("Role was not found.");
            if (role.TenantKey != tenantKey)
                throw new InvalidOperationException("The selected role belongs to another tenant.");
            if (role.IsSystem)
                throw new InvalidOperationException("System roles are protected and cannot be modified.");
            if (role.Portal != request.Portal || role.RoleCode != roleCode)
                throw new InvalidOperationException("A role's tenant, portal and code cannot change after creation.");

            role.DisplayName = request.DisplayName.Trim();
            role.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
            role.IsActive = request.IsActive;
            role.UpdatedUtc = DateTimeOffset.UtcNow;
            EnsureSucceeded(await roleManager.UpdateAsync(role));
            action = "ROLE_UPDATED";
        }

        var existing = await dbContext.RolePermissions.Where(p => p.RoleId == role.Id).ToListAsync(ct);
        dbContext.RolePermissions.RemoveRange(existing);
        dbContext.RolePermissions.AddRange(permissions.Select(k => new EnterpriseRolePermission
        {
            RoleId = role.Id,
            PermissionKey = k,
            CreatedUtc = DateTimeOffset.UtcNow
        }));

        dbContext.IdentityAudits.Add(new EnterpriseAuditEntry
        {
            TenantKey = tenantKey,
            ActorUserId = actorUserId,
            Action = action,
            SubjectType = "Role",
            SubjectId = role.Id,
            DetailJson = JsonSerializer.Serialize(new { role.RoleCode, role.DisplayName, Portal = role.Portal.ToString(), Permissions = permissions }),
            OccurredUtc = DateTimeOffset.UtcNow
        });

        await dbContext.SaveChangesAsync(ct);
        var count = await dbContext.UserRoles.CountAsync(ur => ur.RoleId == role.Id, ct);
        return ToDto(role, permissions, count);
    }

    public async Task DeleteAsync(string roleId, string? actorUserId = null, CancellationToken ct = default)
    {
        var role = await roleManager.FindByIdAsync(roleId)
            ?? throw new InvalidOperationException("Role was not found.");
        if (role.IsSystem)
            throw new InvalidOperationException("System roles are protected and cannot be deleted.");

        var count = await dbContext.UserRoles.CountAsync(ur => ur.RoleId == role.Id, ct);
        if (count > 0)
            throw new InvalidOperationException($"Remove this role from {count} account(s) before deleting it.");

        dbContext.IdentityAudits.Add(new EnterpriseAuditEntry
        {
            TenantKey = role.TenantKey,
            ActorUserId = actorUserId,
            Action = "ROLE_DELETED",
            SubjectType = "Role",
            SubjectId = role.Id,
            DetailJson = JsonSerializer.Serialize(new { role.RoleCode, role.DisplayName, Portal = role.Portal.ToString() }),
            OccurredUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(ct);
        EnsureSucceeded(await roleManager.DeleteAsync(role));
    }

    public async Task EnsureSystemRolesAsync(string tenantKey, CancellationToken ct = default)
    {
        foreach (var template in SystemRoles)
        {
            var expectedKeys = EnterprisePermissionCatalog.ForPortal(template.Portal)
                .Where(template.PermissionFilter)
                .Select(p => p.Key)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var existing = await dbContext.Roles.SingleOrDefaultAsync(
                r => r.TenantKey == tenantKey && r.Portal == template.Portal && r.RoleCode == template.Code, ct);

            if (existing is not null)
            {
                var currentKeys = await dbContext.RolePermissions
                    .Where(p => p.RoleId == existing.Id)
                    .Select(p => p.PermissionKey)
                    .ToListAsync(ct);

                var missing = expectedKeys.Except(currentKeys, StringComparer.OrdinalIgnoreCase).ToList();
                if (missing.Count > 0)
                {
                    dbContext.RolePermissions.AddRange(missing.Select(k => new EnterpriseRolePermission
                    {
                        RoleId = existing.Id,
                        PermissionKey = k,
                        CreatedUtc = DateTimeOffset.UtcNow
                    }));
                    await dbContext.SaveChangesAsync(ct);
                }
                continue;
            }

            var role = new EnterpriseRole
            {
                Name = BuildInternalName(tenantKey, template.Portal, template.Code),
                TenantKey = tenantKey,
                Portal = template.Portal,
                RoleCode = template.Code,
                DisplayName = template.Name,
                Description = template.Description,
                IsSystem = true,
                IsActive = true,
                CreatedUtc = DateTimeOffset.UtcNow,
                UpdatedUtc = DateTimeOffset.UtcNow
            };
            EnsureSucceeded(await roleManager.CreateAsync(role));
            dbContext.RolePermissions.AddRange(expectedKeys.Select(k => new EnterpriseRolePermission
            {
                RoleId = role.Id,
                PermissionKey = k,
                CreatedUtc = DateTimeOffset.UtcNow
            }));
            await dbContext.SaveChangesAsync(ct);
        }
    }

    public static string BuildInternalName(string tenantKey, AccountPortal portal, string roleCode) =>
        $"TENANT::{tenantKey.ToUpperInvariant()}::{portal.ToString().ToUpperInvariant()}::{roleCode.ToUpperInvariant()}";

    private async Task<string> ValidateTenantAsync(string tenantKey, CancellationToken ct)
    {
        var key = tenantKey.Trim().ToLowerInvariant();
        var exists = await dbContext.TenantChannelPolicies.AnyAsync(t => t.TenantKey == key, ct);
        if (!exists) throw new InvalidOperationException($"Client '{tenantKey}' was not found.");
        return key;
    }

    private static AccessRoleDto ToDto(EnterpriseRole role, List<string> permissions, int accountCount) => new()
    {
        Id = role.Id,
        TenantKey = role.TenantKey ?? string.Empty,
        Portal = role.Portal,
        RoleCode = role.RoleCode,
        DisplayName = role.DisplayName,
        Description = role.Description,
        IsSystem = role.IsSystem,
        IsActive = role.IsActive,
        AccountCount = accountCount,
        CreatedUtc = role.CreatedUtc,
        UpdatedUtc = role.UpdatedUtc,
        PermissionKeys = permissions
    };

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}

