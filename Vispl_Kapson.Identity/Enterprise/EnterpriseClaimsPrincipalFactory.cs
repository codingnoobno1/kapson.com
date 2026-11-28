using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Vispl_Kapson.Identity.Enterprise;

/// <summary>
/// Copied &amp; enhanced from Vispl.HRManagement.Identity.Admin.AdminClaimsPrincipalFactory.
/// Embeds portal isolation, organizational scope (company, store, brand, FY), and live RBAC permissions.
/// </summary>
public sealed class EnterpriseClaimsPrincipalFactory(
    UserManager<EnterpriseUser> userManager,
    RoleManager<EnterpriseRole> roleManager,
    IOptions<IdentityOptions> options,
    EnterpriseIdentityDbContext dbContext)
    : UserClaimsPrincipalFactory<EnterpriseUser, EnterpriseRole>(userManager, roleManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(EnterpriseUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim("auth_zone", "enterprise"));
        identity.AddClaim(new Claim("must_change_password", user.MustChangePassword ? "true" : "false"));
        identity.AddClaim(new Claim("display_name", user.DisplayName));
        identity.AddClaim(new Claim("account_portal", user.Portal.ToString()));
        identity.AddClaim(new Claim("account_active", user.IsActive ? "true" : "false"));
        identity.AddClaim(new Claim("mobile_access_enabled", user.MobileAccessEnabled ? "true" : "false"));

        if (user.PreviousLoginUtc is { } previousLogin)
        {
            identity.AddClaim(new Claim("previous_login_utc", previousLogin.ToString("O", CultureInfo.InvariantCulture)));
        }

        if (!string.IsNullOrWhiteSpace(user.TenantKey))
        {
            identity.AddClaim(new Claim("tenant_key", user.TenantKey));
            identity.AddClaim(new Claim("tenant_id", user.TenantKey));
        }

        if (!string.IsNullOrWhiteSpace(user.EmployeeNumber))
        {
            identity.AddClaim(new Claim("employee_number", user.EmployeeNumber));
        }

        if (!string.IsNullOrWhiteSpace(user.AllowedCompanyCodes))
        {
            identity.AddClaim(new Claim("allowed_companies", user.AllowedCompanyCodes));
        }

        if (!string.IsNullOrWhiteSpace(user.AllowedStoreCodes))
        {
            identity.AddClaim(new Claim("allowed_stores", user.AllowedStoreCodes));
        }

        if (!string.IsNullOrWhiteSpace(user.AllowedBrandCodes))
        {
            identity.AddClaim(new Claim("allowed_brands", user.AllowedBrandCodes));
        }

        if (!string.IsNullOrWhiteSpace(user.AllowedFinancialYears))
        {
            identity.AddClaim(new Claim("allowed_fys", user.AllowedFinancialYears));
        }

        var roleNames = await UserManager.GetRolesAsync(user);
        var roleIds = await dbContext.Roles
            .Where(role => role.Name != null && roleNames.Contains(role.Name))
            .Select(role => role.Id)
            .ToListAsync();

        var permissions = await dbContext.RolePermissions
            .Where(permission => roleIds.Contains(permission.RoleId))
            .Select(permission => permission.PermissionKey)
            .Distinct()
            .ToListAsync();

        foreach (var permission in permissions)
        {
            identity.AddClaim(new Claim("permission", permission));
        }

        return identity;
    }
}

