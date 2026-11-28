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
    int CustomerUserCount);

