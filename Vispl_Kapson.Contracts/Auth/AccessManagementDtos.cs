using System.ComponentModel.DataAnnotations;

namespace Vispl_Kapson.Contracts.Auth;

public sealed class AccessAccountDto
{
    public string Id { get; set; } = string.Empty;
    public string TenantKey { get; set; } = string.Empty;
    public AccountPortal Portal { get; set; } = AccountPortal.Erp;
    public string DisplayName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? EmployeeNumber { get; set; }
    public string? AllowedCompanyCodes { get; set; }
    public string? AllowedStoreCodes { get; set; }
    public string? AllowedBrandCodes { get; set; }
    public string? AllowedFinancialYears { get; set; }
    public bool IsActive { get; set; } = true;
    public bool MobileAccessEnabled { get; set; }
    public bool MustChangePassword { get; set; } = true;
    public bool IsLocked { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public DateTimeOffset? LastLoginUtc { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
    public List<string> RoleIds { get; set; } = [];
    public List<string> RoleNames { get; set; } = [];
}

public sealed class CreateAccessAccountRequest
{
    [Required]
    public string TenantKey { get; set; } = "kapson";

    public AccountPortal Portal { get; set; } = AccountPortal.Erp;

    [Required, StringLength(160, MinimumLength = 2)]
    public string DisplayName { get; set; } = string.Empty;

    [Required, StringLength(80, MinimumLength = 3)]
    [RegularExpression("^[a-zA-Z0-9._-]+$", ErrorMessage = "Use letters, numbers, dots, underscores or hyphens only.")]
    public string UserName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [StringLength(60)]
    public string? EmployeeNumber { get; set; }

    [StringLength(300)]
    public string? AllowedCompanyCodes { get; set; }

    [StringLength(400)]
    public string? AllowedStoreCodes { get; set; }

    [StringLength(400)]
    public string? AllowedBrandCodes { get; set; }

    [StringLength(120)]
    public string? AllowedFinancialYears { get; set; } = "FY2026-27";

    [Required, StringLength(100, MinimumLength = 10)]
    public string TemporaryPassword { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public bool MobileAccessEnabled { get; set; }
    public List<string> RoleIds { get; set; } = [];
}

public sealed class UpdateAccessAccountRequest
{
    [Required]
    public string Id { get; set; } = string.Empty;

    [Required, StringLength(160, MinimumLength = 2)]
    public string DisplayName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [StringLength(60)]
    public string? EmployeeNumber { get; set; }

    [StringLength(300)]
    public string? AllowedCompanyCodes { get; set; }

    [StringLength(400)]
    public string? AllowedStoreCodes { get; set; }

    [StringLength(400)]
    public string? AllowedBrandCodes { get; set; }

    [StringLength(120)]
    public string? AllowedFinancialYears { get; set; }

    public bool IsActive { get; set; } = true;
    public bool MobileAccessEnabled { get; set; }
    public List<string> RoleIds { get; set; } = [];
}

public sealed class ResetAccountPasswordRequest
{
    [Required]
    public string AccountId { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 10)]
    public string TemporaryPassword { get; set; } = string.Empty;
}

public sealed class AccessRoleDto
{
    public string Id { get; set; } = string.Empty;
    public string TenantKey { get; set; } = string.Empty;
    public AccountPortal Portal { get; set; }
    public string RoleCode { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSystem { get; set; }
    public bool IsActive { get; set; }
    public int AccountCount { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
    public List<string> PermissionKeys { get; set; } = [];
}

public sealed class SaveAccessRoleRequest
{
    public string? Id { get; set; }

    [Required]
    public string TenantKey { get; set; } = "kapson";

    public AccountPortal Portal { get; set; } = AccountPortal.Erp;

    [Required, StringLength(60, MinimumLength = 2)]
    [RegularExpression("^[A-Z0-9_]+$", ErrorMessage = "Use uppercase letters, numbers and underscores only.")]
    public string RoleCode { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 2)]
    public string DisplayName { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
    public List<string> PermissionKeys { get; set; } = [];
}

public sealed class TenantChannelPolicyDto
{
    public string TenantKey { get; set; } = "kapson";
    public string DisplayName { get; set; } = "Kapson Retail";
    public string? PrimaryDomain { get; set; } = "kapson.com";
    public string? ManagementDomain { get; set; }
    public string ManagementPath { get; set; } = "/kapmanage";
    public string TimeZoneId { get; set; } = "India Standard Time";
    public bool IsActive { get; set; } = true;

    // Portal entitlements (all 16 Scope Doc portals toggleable in SQL)
    public bool StorefrontEnabled { get; set; } = true;
    public bool CareersEnabled { get; set; } = true;
    public bool DirectorPortalEnabled { get; set; } = true;
    public bool ErpPortalEnabled { get; set; } = true;
    public bool FinancePortalEnabled { get; set; } = true;
    public bool SupplyChainPortalEnabled { get; set; } = true;
    public bool OperationsPortalEnabled { get; set; } = true;
    public bool VmPortalEnabled { get; set; } = true;
    public bool ProjectsPortalEnabled { get; set; } = true;
    public bool PosPortalEnabled { get; set; } = true;
    public bool MarketingPortalEnabled { get; set; } = true;
    public bool VendorPortalEnabled { get; set; } = true;
    public bool AssetsPortalEnabled { get; set; } = true;
    public bool SecurityItPortalEnabled { get; set; } = true;
    public bool CompliancePortalEnabled { get; set; } = true;
    public bool HrPortalEnabled { get; set; } = true;
    public bool EmployeePortalEnabled { get; set; } = true;

    // DB-driven Mobile App API Layer switches
    public bool CustomerMobileApiEnabled { get; set; } = true;
    public bool EnterpriseMobileApiEnabled { get; set; } = true;
    public bool PosApiEnabled { get; set; } = true;
    public string MinimumMobileAppVersion { get; set; } = "0.1.0";

    // Scope Doc §4.4 enforcement toggle
    public bool EnforceNonNameUsernames { get; set; } = true;

    public DateTimeOffset UpdatedUtc { get; set; }
}

public sealed class IdentityAuditDto
{
    public long Id { get; set; }
    public string? TenantKey { get; set; }
    public string? ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string SubjectType { get; set; } = string.Empty;
    public string SubjectId { get; set; } = string.Empty;
    public string? DetailJson { get; set; }
    public DateTimeOffset OccurredUtc { get; set; }
}

