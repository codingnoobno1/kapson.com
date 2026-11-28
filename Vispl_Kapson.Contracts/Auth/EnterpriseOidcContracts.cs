namespace Vispl_Kapson.Contracts.Auth;

/// <summary>
/// Configuration for the Kapson Central Enterprise OIDC / OAuth 2.0 Identity Provider
/// (Zone B — Enterprise &amp; Brand Partners only; strictly isolated from Zone A Customers and Zone C Candidates).
/// </summary>
public sealed class EnterpriseOidcOptions
{
    public const string SectionName = "EnterpriseOidc";

    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Canonical OIDC issuer URL (e.g. https://app-kapson-dev-um4u7q.azurewebsites.net).
    /// When left blank, resolved dynamically from the incoming request's scheme and host.
    /// </summary>
    public string? Issuer { get; set; }

    /// <summary>
    /// Optional RSA private key in PEM format (or base64-encoded PEM) for RS256 token signing.
    /// When omitted, a 2048-bit RSA key is generated and persisted under DataProtection:KeysPath.
    /// </summary>
    public string? SigningPrivateKeyPem { get; set; }

    public int AuthorizationCodeSeconds { get; set; } = 60;
    public int AccessTokenMinutes { get; set; } = 15;
    public int IdTokenMinutes { get; set; } = 15;

    /// <summary>
    /// Optional HRMS base URL for server-to-server back-channel revocation and Kapmanage KPI reads.
    /// Falls back to Careers:HrmsBaseUrl when omitted.
    /// </summary>
    public string? HrmsServiceBaseUrl { get; set; }

    public List<EnterpriseOidcClientOptions> Clients { get; set; } = [];
}

public sealed class EnterpriseOidcClientOptions
{
    public string ClientId { get; set; } = string.Empty;
    public string? ClientSecret { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public List<string> RedirectUris { get; set; } = [];
    public List<string> PostLogoutRedirectUris { get; set; } = [];
    public List<string> AllowedScopes { get; set; } = ["openid", "profile", "email", "enterprise", "hr"];
    public List<string> AllowedGrantTypes { get; set; } = ["authorization_code"];
    public List<string> AllowedPortals { get; set; } = ["Hr", "Platform"];
    public bool RequirePkce { get; set; } = true;
    public string Audience { get; set; } = "vispl.hr.api";
}

/// <summary>
/// Back-channel revocation payload pushed from Enterprise IdP to VISPL HRMS
/// when an enterprise account is deactivated or a tenant HR portal is disabled.
/// </summary>
public sealed record EnterpriseSsoRevocationRequest(
    string TenantKey,
    string? UserName,
    string? EmployeeNumber,
    bool RevokeEntireTenantHrPortal,
    string Reason);

/// <summary>
/// Live executive HR KPIs pulled over RS256 M2M bearer auth from VISPL HRMS
/// into /kapmanage/hr (degrades gracefully when HRMS is unreachable).
/// </summary>
public sealed record HrmsExecutiveSummaryDto(
    string TenantKey,
    int ActiveEmployees,
    int PublishedOpenings,
    int TotalApplications,
    int PendingLeaveRequests,
    int PendingOnboarding,
    bool IsLive,
    string StatusMessage,
    DateTimeOffset AsOfUtc);

/// <summary>
/// Governed organization master item pushed from Kapson ERP -> VISPL HRMS
/// (Companies, physical Store Locations, and Store Cost Centres).
/// </summary>
public sealed record OrgMasterSyncItemDto(
    string Code,
    string Name,
    string? ParentCode,
    string? Description,
    bool IsActive,
    int SortOrder);

public sealed record OrgMasterSyncRequest(
    string TenantKey,
    IReadOnlyList<OrgMasterSyncItemDto> Companies,
    IReadOnlyList<OrgMasterSyncItemDto> Locations,
    IReadOnlyList<OrgMasterSyncItemDto> CostCentres);

public sealed record OrgMasterSyncResultDto(
    string TenantKey,
    int CompaniesUpserted,
    int LocationsUpserted,
    int CostCentresUpserted,
    int TotalActiveLocations,
    DateTimeOffset SyncedUtc,
    bool Succeeded = true,
    string? Message = null);

public sealed record TenantPolicySyncRequest(
    string TenantKey,
    string? DisplayName,
    bool IsActive,
    bool HrPortalEnabled);

public sealed record SyncedLocationOptionDto(
    string Code,
    string Name,
    string? ParentCode,
    string? Description,
    bool IsActive);

/// <summary>
/// Inbound workforce lifecycle event pushed from VISPL HRMS -> Kapson Enterprise Identity
/// over RS256 M2M bearer auth (scope: hrms.lifecycle.write) and deduplicated via identity.LifecycleInbox.
/// </summary>
public sealed record HrmsLifecycleEventRequest(
    string IdempotencyKey,
    string EventType,
    string TenantKey,
    string EmployeeNumber,
    string DisplayName,
    string? Email,
    string? DepartmentCode,
    string? LocationCode,
    string? CompanyCode,
    bool IsManager,
    string? Reason,
    DateTimeOffset OccurredUtc);

public sealed record HrmsLifecycleEventResultDto(
    string IdempotencyKey,
    string EventType,
    bool AlreadyProcessed,
    string? AccountUserName,
    string ActionTaken,
    DateTimeOffset ProcessedUtc);

public static class HrmsLifecycleEventTypes
{
    public const string EmployeeHired = "hrms.employee.hired.v1";
    public const string EmployeeTransferred = "hrms.employee.transferred.v1";
    public const string EmployeeTerminated = "hrms.employee.terminated.v1";
}
