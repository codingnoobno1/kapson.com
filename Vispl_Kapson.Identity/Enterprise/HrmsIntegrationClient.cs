using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Vispl_Kapson.Contracts.Auth;
using Vispl_Kapson.Contracts.Finance;
using Vispl_Kapson.Contracts.Platform;

namespace Vispl_Kapson.Identity.Enterprise;

public interface IHrmsIntegrationClient
{
    Task NotifyUserRevokedAsync(string tenantKey, string? userName, string? employeeNumber, string reason, CancellationToken ct = default);
    Task NotifyTenantHrPortalDisabledAsync(string tenantKey, string reason, CancellationToken ct = default);
    Task<HrmsExecutiveSummaryDto> GetExecutiveSummaryAsync(string tenantKey = "kapson", CancellationToken ct = default);
    Task<OrgMasterSyncResultDto> SyncOrgMastersAsync(OrgMasterSyncRequest request, CancellationToken ct = default);
    Task<bool> SyncTenantPolicyAsync(TenantPolicySyncRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<SyncedLocationOptionDto>> GetSyncedLocationsAsync(string tenantKey = "kapson", CancellationToken ct = default);
    Task<IReadOnlyList<HrmsAccountingOutboxItemDto>> GetAccountingOutboxAsync(string tenantKey = "kapson", CancellationToken ct = default);
    Task<HrmsAccountingDispatchResultDto> DispatchAccountingOutboxAsync(string tenantKey = "kapson", CancellationToken ct = default);
    Task<IReadOnlyList<IdentityAuditDto>> GetIdentityAuditsAsync(string tenantKey = "kapson", int take = 50, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<IdentityAuditDto>>([]);
}

/// <summary>
/// Server-to-server RS256 M2M client connecting Kapson Enterprise IdP / Kapmanage to VISPL HRMS.
/// Never throws on HRMS unavailability so /kapmanage remains strictly fault-isolated.
/// </summary>
public sealed class HrmsIntegrationClient(
    HttpClient httpClient,
    IEnterpriseOidcService oidcService,
    IOptions<EnterpriseOidcOptions> oidcOptions,
    IOptions<PortalRoutingOptions> routingOptions,
    IConfiguration configuration,
    ILogger<HrmsIntegrationClient> logger) : IHrmsIntegrationClient
{
    private static readonly TimeSpan HrmsTimeout = TimeSpan.FromSeconds(15);

    public Task NotifyUserRevokedAsync(
        string tenantKey,
        string? userName,
        string? employeeNumber,
        string reason,
        CancellationToken ct = default) =>
        SendRevocationAsync(new EnterpriseSsoRevocationRequest(
            TenantKey: tenantKey,
            UserName: userName,
            EmployeeNumber: employeeNumber,
            RevokeEntireTenantHrPortal: false,
            Reason: reason), ct);

    public Task NotifyTenantHrPortalDisabledAsync(
        string tenantKey,
        string reason,
        CancellationToken ct = default) =>
        SendRevocationAsync(new EnterpriseSsoRevocationRequest(
            TenantKey: tenantKey,
            UserName: null,
            EmployeeNumber: null,
            RevokeEntireTenantHrPortal: true,
            Reason: reason), ct);

    public async Task<HrmsExecutiveSummaryDto> GetExecutiveSummaryAsync(string tenantKey = "kapson", CancellationToken ct = default)
    {
        var cleanTenant = string.IsNullOrWhiteSpace(tenantKey) ? "kapson" : tenantKey.Trim().ToLowerInvariant();
        var baseUrl = ResolveHrmsBaseUrl();
        if (!oidcOptions.Value.Enabled || string.IsNullOrWhiteSpace(baseUrl))
        {
            return OfflineSummary(cleanTenant, "HRMS federation is not configured in this environment.");
        }

        try
        {
            var issuer = oidcService.ResolveConfiguredIssuer(routingOptions.Value.StorefrontBaseUrl);
            var token = oidcService.MintInternalServiceToken(issuer, "vispl.hr.api", "hrms.admin.read");
            var uri = $"{baseUrl.TrimEnd('/')}/api/internal/v1/kapmanage/summary?tenant={Uri.EscapeDataString(cleanTenant)}";

            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(HrmsTimeout);

            using var response = await httpClient.SendAsync(request, timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("HRMS executive summary endpoint returned {StatusCode}.", (int)response.StatusCode);
                return OfflineSummary(cleanTenant, $"VISPL HRMS telemetry returned HTTP {(int)response.StatusCode}.");
            }

            var dto = await response.Content.ReadFromJsonAsync<HrmsExecutiveSummaryDto>(cancellationToken: timeoutCts.Token);
            return dto ?? OfflineSummary(cleanTenant, "Empty response from VISPL HRMS.");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not fetch live HRMS executive summary from '{BaseUrl}'.", baseUrl);
            return OfflineSummary(cleanTenant, "VISPL HRMS telemetry is temporarily unreachable; SSO launch remains available.");
        }
    }

    public async Task<OrgMasterSyncResultDto> SyncOrgMastersAsync(OrgMasterSyncRequest request, CancellationToken ct = default)
    {
        var cleanTenant = string.IsNullOrWhiteSpace(request.TenantKey) ? "kapson" : request.TenantKey.Trim().ToLowerInvariant();
        var baseUrl = ResolveHrmsBaseUrl();
        if (!oidcOptions.Value.Enabled || string.IsNullOrWhiteSpace(baseUrl))
        {
            return new OrgMasterSyncResultDto(cleanTenant, 0, 0, 0, 0, DateTimeOffset.UtcNow, Succeeded: false,
                Message: "HRMS federation is not configured in this environment.");
        }

        try
        {
            var issuer = oidcService.ResolveConfiguredIssuer(routingOptions.Value.StorefrontBaseUrl);
            var token = oidcService.MintInternalServiceToken(issuer, "vispl.hr.api", "hrms.masters.sync");
            var uri = $"{baseUrl.TrimEnd('/')}/api/internal/v1/kapmanage/masters/sync";

            using var httpReq = new HttpRequestMessage(HttpMethod.Post, uri)
            {
                Content = JsonContent.Create(request with { TenantKey = cleanTenant })
            };
            httpReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(HrmsTimeout);

            using var response = await httpClient.SendAsync(httpReq, timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("HRMS org master sync returned HTTP {StatusCode}.", (int)response.StatusCode);
                return new OrgMasterSyncResultDto(cleanTenant, 0, 0, 0, 0, DateTimeOffset.UtcNow, Succeeded: false,
                    Message: $"VISPL HRMS master sync returned HTTP {(int)response.StatusCode}.");
            }

            var dto = await response.Content.ReadFromJsonAsync<OrgMasterSyncResultDto>(cancellationToken: timeoutCts.Token);
            if (dto is null)
            {
                return new OrgMasterSyncResultDto(cleanTenant, 0, 0, 0, 0, DateTimeOffset.UtcNow, Succeeded: false,
                    Message: "Empty response from VISPL HRMS master sync.");
            }

            return dto with
            {
                Succeeded = true,
                Message = $"Synced {dto.CompaniesUpserted} company, {dto.LocationsUpserted} stores, and {dto.CostCentresUpserted} cost centres to VISPL HRMS."
            };
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not sync org masters to VISPL HRMS at '{BaseUrl}'.", baseUrl);
            return new OrgMasterSyncResultDto(cleanTenant, 0, 0, 0, 0, DateTimeOffset.UtcNow, Succeeded: false,
                Message: "VISPL HRMS master sync could not reach HRMS (stores saved locally in KapsonStoreDb).");
        }
    }

    public async Task<bool> SyncTenantPolicyAsync(TenantPolicySyncRequest request, CancellationToken ct = default)
    {
        var baseUrl = ResolveHrmsBaseUrl();
        if (!oidcOptions.Value.Enabled || string.IsNullOrWhiteSpace(baseUrl))
        {
            return false;
        }

        try
        {
            var issuer = oidcService.ResolveConfiguredIssuer(routingOptions.Value.StorefrontBaseUrl);
            var token = oidcService.MintInternalServiceToken(issuer, "vispl.hr.api", "hrms.masters.sync");
            var uri = $"{baseUrl.TrimEnd('/')}/api/internal/v1/kapmanage/tenant-policy/sync";

            using var httpReq = new HttpRequestMessage(HttpMethod.Post, uri)
            {
                Content = JsonContent.Create(request)
            };
            httpReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(HrmsTimeout);

            using var response = await httpClient.SendAsync(httpReq, timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("HRMS tenant policy sync returned HTTP {StatusCode} for tenant '{TenantKey}'.",
                    (int)response.StatusCode, request.TenantKey);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not sync tenant policy for '{TenantKey}' to VISPL HRMS.", request.TenantKey);
            return false;
        }
    }

    public async Task<IReadOnlyList<SyncedLocationOptionDto>> GetSyncedLocationsAsync(string tenantKey = "kapson", CancellationToken ct = default)
    {
        var cleanTenant = string.IsNullOrWhiteSpace(tenantKey) ? "kapson" : tenantKey.Trim().ToLowerInvariant();
        var baseUrl = ResolveHrmsBaseUrl();
        if (!oidcOptions.Value.Enabled || string.IsNullOrWhiteSpace(baseUrl))
        {
            return [];
        }

        try
        {
            var issuer = oidcService.ResolveConfiguredIssuer(routingOptions.Value.StorefrontBaseUrl);
            var token = oidcService.MintInternalServiceToken(issuer, "vispl.hr.api", "hrms.admin.read");
            var uri = $"{baseUrl.TrimEnd('/')}/api/internal/v1/kapmanage/masters/locations?tenant={Uri.EscapeDataString(cleanTenant)}";

            using var httpReq = new HttpRequestMessage(HttpMethod.Get, uri);
            httpReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(HrmsTimeout);

            using var response = await httpClient.SendAsync(httpReq, timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                return [];
            }

            return await response.Content.ReadFromJsonAsync<List<SyncedLocationOptionDto>>(cancellationToken: timeoutCts.Token) ?? [];
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not fetch synced HRMS locations from '{BaseUrl}'.", baseUrl);
            return [];
        }
    }

    public async Task<IReadOnlyList<HrmsAccountingOutboxItemDto>> GetAccountingOutboxAsync(string tenantKey = "kapson", CancellationToken ct = default)
    {
        var cleanTenant = string.IsNullOrWhiteSpace(tenantKey) ? "kapson" : tenantKey.Trim().ToLowerInvariant();
        var baseUrl = ResolveHrmsBaseUrl();
        if (!oidcOptions.Value.Enabled || string.IsNullOrWhiteSpace(baseUrl))
        {
            return [];
        }

        try
        {
            var issuer = oidcService.ResolveConfiguredIssuer(routingOptions.Value.StorefrontBaseUrl);
            var token = oidcService.MintInternalServiceToken(issuer, "vispl.hr.api", "hrms.admin.read");
            var uri = $"{baseUrl.TrimEnd('/')}/api/internal/v1/kapmanage/accounting/outbox?tenant={Uri.EscapeDataString(cleanTenant)}";

            using var httpReq = new HttpRequestMessage(HttpMethod.Get, uri);
            httpReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(HrmsTimeout);

            using var response = await httpClient.SendAsync(httpReq, timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                return [];
            }

            return await response.Content.ReadFromJsonAsync<List<HrmsAccountingOutboxItemDto>>(cancellationToken: timeoutCts.Token) ?? [];
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not fetch HRMS accounting outbox from '{BaseUrl}'.", baseUrl);
            return [];
        }
    }

    public async Task<IReadOnlyList<IdentityAuditDto>> GetIdentityAuditsAsync(string tenantKey = "kapson", int take = 50, CancellationToken ct = default)
    {
        var cleanTenant = string.IsNullOrWhiteSpace(tenantKey) ? "kapson" : tenantKey.Trim().ToLowerInvariant();
        var limit = Math.Clamp(take, 1, 200);
        var baseUrl = ResolveHrmsBaseUrl();
        if (!oidcOptions.Value.Enabled || string.IsNullOrWhiteSpace(baseUrl))
        {
            return [];
        }

        try
        {
            var issuer = oidcService.ResolveConfiguredIssuer(routingOptions.Value.StorefrontBaseUrl);
            var token = oidcService.MintInternalServiceToken(issuer, "vispl.hr.api", "hrms.admin.read");
            var uri = $"{baseUrl.TrimEnd('/')}/api/internal/v1/kapmanage/audits?tenant={Uri.EscapeDataString(cleanTenant)}&take={limit}";

            using var httpReq = new HttpRequestMessage(HttpMethod.Get, uri);
            httpReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(HrmsTimeout);

            using var response = await httpClient.SendAsync(httpReq, timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                return [];
            }

            return await response.Content.ReadFromJsonAsync<List<IdentityAuditDto>>(cancellationToken: timeoutCts.Token) ?? [];
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not fetch HRMS identity audits from '{BaseUrl}'.", baseUrl);
            return [];
        }
    }

    public async Task<HrmsAccountingDispatchResultDto> DispatchAccountingOutboxAsync(string tenantKey = "kapson", CancellationToken ct = default)
    {
        var cleanTenant = string.IsNullOrWhiteSpace(tenantKey) ? "kapson" : tenantKey.Trim().ToLowerInvariant();
        var baseUrl = ResolveHrmsBaseUrl();
        if (!oidcOptions.Value.Enabled || string.IsNullOrWhiteSpace(baseUrl))
        {
            return new HrmsAccountingDispatchResultDto(0, 0, 0, false, DateTimeOffset.UtcNow, Succeeded: false,
                Message: "HRMS federation is not configured in this environment.");
        }

        try
        {
            var issuer = oidcService.ResolveConfiguredIssuer(routingOptions.Value.StorefrontBaseUrl);
            var token = oidcService.MintInternalServiceToken(issuer, "vispl.hr.api", "hrms.masters.sync");
            var uri = $"{baseUrl.TrimEnd('/')}/api/internal/v1/kapmanage/accounting/dispatch?tenant={Uri.EscapeDataString(cleanTenant)}";

            using var httpReq = new HttpRequestMessage(HttpMethod.Post, uri);
            httpReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(HrmsTimeout);

            using var response = await httpClient.SendAsync(httpReq, timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                return new HrmsAccountingDispatchResultDto(0, 0, 0, true, DateTimeOffset.UtcNow, Succeeded: false,
                    Message: $"HRMS accounting outbox dispatch returned HTTP {(int)response.StatusCode}.");
            }

            var dto = await response.Content.ReadFromJsonAsync<HrmsAccountingDispatchResultDto>(cancellationToken: timeoutCts.Token);
            if (dto is null)
            {
                return new HrmsAccountingDispatchResultDto(0, 0, 0, true, DateTimeOffset.UtcNow, Succeeded: false,
                    Message: "Empty response from HRMS accounting outbox dispatch.");
            }

            return dto with
            {
                Succeeded = true,
                Message = dto.Attempted == 0
                    ? "HRMS accounting outbox is up to date (0 pending batches)."
                    : $"Dispatched {dto.Attempted} HRMS batch(es): {dto.Posted} posted to FinSys, {dto.Failed} failed."
            };
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not dispatch HRMS accounting outbox at '{BaseUrl}'.", baseUrl);
            return new HrmsAccountingDispatchResultDto(0, 0, 0, true, DateTimeOffset.UtcNow, Succeeded: false,
                Message: "VISPL HRMS accounting outbox endpoint is temporarily unreachable.");
        }
    }

    private async Task SendRevocationAsync(EnterpriseSsoRevocationRequest payload, CancellationToken ct)
    {
        var baseUrl = ResolveHrmsBaseUrl();
        if (!oidcOptions.Value.Enabled || string.IsNullOrWhiteSpace(baseUrl))
        {
            return;
        }

        try
        {
            var issuer = oidcService.ResolveConfiguredIssuer(routingOptions.Value.StorefrontBaseUrl);
            var token = oidcService.MintInternalServiceToken(issuer, "vispl.hr.api", "hrms.identity.revoke");
            var targetUri = $"{baseUrl.TrimEnd('/')}/identity/sso/revoke";

            using var request = new HttpRequestMessage(HttpMethod.Post, targetUri)
            {
                Content = JsonContent.Create(payload)
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(HrmsTimeout);

            using var response = await httpClient.SendAsync(request, timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("HRMS back-channel revocation returned {StatusCode} for tenant '{TenantKey}' user '{UserName}'.",
                    (int)response.StatusCode, payload.TenantKey, payload.UserName ?? "*");
            }
            else
            {
                logger.LogInformation("HRMS back-channel revocation acknowledged for tenant '{TenantKey}' user '{UserName}'.",
                    payload.TenantKey, payload.UserName ?? "*");
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "HRMS back-channel revocation could not reach HRMS for tenant '{TenantKey}' user '{UserName}'.",
                payload.TenantKey, payload.UserName ?? "*");
        }
    }

    private string? ResolveHrmsBaseUrl()
    {
        if (!string.IsNullOrWhiteSpace(oidcOptions.Value.HrmsServiceBaseUrl))
        {
            return oidcOptions.Value.HrmsServiceBaseUrl.Trim();
        }

        var careersBase = configuration["Careers:HrmsBaseUrl"];
        if (!string.IsNullOrWhiteSpace(careersBase))
        {
            return careersBase.Trim();
        }

        var external = routingOptions.Value.HrmsExternalUrl;
        if (!string.IsNullOrWhiteSpace(external) && Uri.TryCreate(external, UriKind.Absolute, out var parsed))
        {
            return parsed.GetLeftPart(UriPartial.Authority);
        }

        return null;
    }

    private static HrmsExecutiveSummaryDto OfflineSummary(string tenant, string message) =>
        new(tenant, 0, 0, 0, 0, 0, IsLive: false, StatusMessage: message, AsOfUtc: DateTimeOffset.UtcNow);
}
