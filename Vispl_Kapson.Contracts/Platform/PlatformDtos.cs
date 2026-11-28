namespace Vispl_Kapson.Contracts.Platform;

/// <summary>
/// Allows /kapmanage to live under kapson.com/kapmanage today and move cleanly to
/// manage.kapson.com (or separate per-module domains) purely via configuration + edge routing.
/// </summary>
public sealed class PortalRoutingOptions
{
    public const string SectionName = "PortalRouting";

    public string StorefrontBaseUrl { get; set; } = "http://localhost:7100";
    public string ManagementBasePath { get; set; } = "/kapmanage";
    public string? ManagementCustomHost { get; set; }
    public string HrmsExternalUrl { get; set; } = "http://localhost:7000/hr";
    public string HrmsCareersUrl { get; set; } = "http://localhost:7000/kapson_home";

    public string ManagementPath(string suffix = "")
    {
        var prefix = ManagementBasePath.TrimEnd('/');
        var clean = suffix.TrimStart('/');
        return string.IsNullOrWhiteSpace(clean) ? prefix : $"{prefix}/{clean}";
    }

    /// <summary>
    /// Builds the 1-click Federated OIDC Single Sign-On launch URL into VISPL HRMS,
    /// preserving any deep-link path (e.g. /hr/kapson/recruitment or /hr/kapson/payroll).
    /// </summary>
    public string ResolveHrmsSsoUrl(string tenantKey = "kapson", string? targetPath = null)
    {
        var origin = "http://localhost:7000";
        if (!string.IsNullOrWhiteSpace(HrmsExternalUrl) &&
            Uri.TryCreate(HrmsExternalUrl.Trim(), UriKind.Absolute, out var parsed))
        {
            origin = parsed.GetLeftPart(UriPartial.Authority).TrimEnd('/');
        }

        var cleanTenant = string.IsNullOrWhiteSpace(tenantKey) ? "kapson" : tenantKey.Trim().ToLowerInvariant();
        var cleanTarget = string.IsNullOrWhiteSpace(targetPath)
            ? $"/hr/{cleanTenant}/dashboard"
            : targetPath.Trim();
        return $"{origin}/identity/hr/sso/login?tenant={Uri.EscapeDataString(cleanTenant)}&returnUrl={Uri.EscapeDataString(cleanTarget)}";
    }
}

public sealed record InfraDiagnosticsDto(
    string EnvironmentName,
    string CacheProvider,
    bool RedisConfigured,
    string DataProtectionStorage,
    bool EnterpriseAuthDbHealthy,
    bool CustomerAuthDbHealthy,
    bool StorefrontDbHealthy,
    bool ErpDbHealthy,
    string ManagementEntryUrl,
    string? ManagementCustomHost,
    bool CustomerMobileApiEnabled,
    bool EnterpriseMobileApiEnabled,
    bool PosApiEnabled,
    int BrandStorefrontCount,
    int ActiveStoreCount,
    int EnterpriseUserCount,
    int CustomerUserCount,
    int ErpOutboxPendingCount = 0,
    int FinSysAcceptedBatches = 0,
    decimal FinSysTotalDebits = 0m,
    decimal FinSysTotalCredits = 0m,
    bool FinSysIsBalanced = true,
    int LifecycleInboxCount = 0,
    bool HrmsReachable = false,
    int HrmsActiveEmployees = 0,
    int HrmsOutboxPendingCount = 0,
    int HrmsOutboxPostedCount = 0,
    string HrmsStatusMessage = "Local health check only");

