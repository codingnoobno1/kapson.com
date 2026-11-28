using Microsoft.AspNetCore.Identity;
using Vispl_Kapson.Contracts.Auth;

namespace Vispl_Kapson.Identity.Enterprise;

/// <summary>
/// Evolved directly from Vispl.HRManagement.Identity.Admin.AdminUser.
/// Adds multi-company, branch/store, brand, and financial-year organizational scoping
/// (aligned with VISPL FinSys top context bar &amp; Retail ERP Scope Doc).
/// </summary>
public sealed class EnterpriseUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
    public string? TenantKey { get; set; }
    public AccountPortal Portal { get; set; } = AccountPortal.Platform;
    public string? EmployeeNumber { get; set; }
    public long? CandidateId { get; set; }

    // Organizational scopes (comma-separated codes; "*" or null means all within tenant)
    public string? AllowedCompanyCodes { get; set; } = "KAPSON-RETAIL";
    public string? AllowedStoreCodes { get; set; } = "*";
    public string? AllowedBrandCodes { get; set; } = "*";
    public string? AllowedFinancialYears { get; set; } = "FY2026-27";

    public bool IsActive { get; set; } = true;
    public bool MobileAccessEnabled { get; set; }
    public bool MustChangePassword { get; set; } = true;
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
    public DateTimeOffset? PasswordChangedUtc { get; set; }
    public DateTimeOffset? LastLoginUtc { get; set; }
    public DateTimeOffset? PreviousLoginUtc { get; set; }
    public string? CreatedByUserId { get; set; }
}

public sealed class EnterpriseRole : IdentityRole
{
    public string? TenantKey { get; set; }
    public AccountPortal Portal { get; set; }
    public string RoleCode { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSystem { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
}

public sealed class EnterpriseRolePermission
{
    public long Id { get; set; }
    public string RoleId { get; set; } = string.Empty;
    public string PermissionKey { get; set; } = string.Empty;
    public DateTimeOffset CreatedUtc { get; set; }
    public EnterpriseRole? Role { get; set; }
}

public sealed class EnterpriseRefreshToken
{
    public long Id { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string? TenantKey { get; set; }
    public string FamilyId { get; set; } = string.Empty;
    public string? DeviceId { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset ExpiresUtc { get; set; }
    public DateTimeOffset? ConsumedUtc { get; set; }
    public DateTimeOffset? RevokedUtc { get; set; }
    public string? RevokedReason { get; set; }

    public bool IsActive(DateTimeOffset now) =>
        ConsumedUtc is null && RevokedUtc is null && ExpiresUtc > now;
}

public sealed class EnterpriseAuditEntry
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

/// <summary>
/// DB-driven tenant configuration controlling custom domains, /kapmanage hostability,
/// portal entitlements, and live Mobile App API gates.
/// </summary>
public sealed class TenantChannelPolicyEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? PrimaryDomain { get; set; }
    public string? ManagementDomain { get; set; }
    public string ManagementPath { get; set; } = "/kapmanage";
    public string TimeZoneId { get; set; } = "India Standard Time";
    public bool IsActive { get; set; } = true;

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

    public bool CustomerMobileApiEnabled { get; set; } = true;
    public bool EnterpriseMobileApiEnabled { get; set; } = true;
    public bool PosApiEnabled { get; set; } = true;
    public string MinimumMobileAppVersion { get; set; } = "0.1.0";
    public bool EnforceNonNameUsernames { get; set; } = true;

    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
}

public sealed class RegisteredDeviceEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string DeviceId { get; set; } = string.Empty;
    public string? AppHead { get; set; }
    public string? AppVersion { get; set; }
    public bool IsRevoked { get; set; }
    public DateTimeOffset RegisteredUtc { get; set; }
    public DateTimeOffset LastSeenUtc { get; set; }
}

/// <summary>
/// Single-use, short-lived OAuth 2.0 / OIDC Authorization Code persisted in KapsonEnterpriseAuthDb
/// so PKCE code exchanges work identically across multi-instance Azure scale-out nodes.
/// </summary>
public sealed class EnterpriseOidcAuthCodeEntity
{
    public long Id { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string? TenantKey { get; set; }
    public string RedirectUri { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public string? Nonce { get; set; }
    public string? CodeChallenge { get; set; }
    public string? CodeChallengeMethod { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset ExpiresUtc { get; set; }
    public DateTimeOffset? ConsumedUtc { get; set; }

    public bool IsUsable(DateTimeOffset now) => ConsumedUtc is null && ExpiresUtc > now;
}

/// <summary>
/// Idempotent SQL inbox deduplicating inbound HRMS workforce lifecycle events
/// (hrms.employee.hired.v1, hrms.employee.transferred.v1, hrms.employee.terminated.v1).
/// </summary>
public sealed class EnterpriseLifecycleInboxEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string EmployeeNumber { get; set; } = string.Empty;
    public string? AccountUserName { get; set; }
    public string ActionTaken { get; set; } = string.Empty;
    public DateTimeOffset ProcessedUtc { get; set; }
}

