using System.Net.Http.Json;
using Vispl_Kapson.Contracts.Auth;
using Vispl_Kapson.Contracts.Storefront;

namespace Vispl_Kapson.Mobile.Client;

/// <summary>
/// Typed HTTP API client SDK (aligned with Vispl.HRManagement.Mobile.Client)
/// ready for MAUI / iOS / Android Customer, Store POS, Ops KPI and Employee mobile apps.
/// </summary>
public sealed class VisplKapsonMobileClient(HttpClient http)
{
    public Task<List<BrandStorefrontDto>?> GetBrandsAsync(CancellationToken ct = default) =>
        http.GetFromJsonAsync<List<BrandStorefrontDto>>("api/store/v1/brands", ct);

    public Task<List<CatalogProductDto>?> GetCatalogAsync(string? brand = null, string? store = null, string? query = null, CancellationToken ct = default)
    {
        var qs = new List<string>();
        if (!string.IsNullOrWhiteSpace(brand)) qs.Add($"brand={Uri.EscapeDataString(brand)}");
        if (!string.IsNullOrWhiteSpace(store)) qs.Add($"store={Uri.EscapeDataString(store)}");
        if (!string.IsNullOrWhiteSpace(query)) qs.Add($"q={Uri.EscapeDataString(query)}");
        var url = qs.Count == 0 ? "api/store/v1/catalog" : "api/store/v1/catalog?" + string.Join("&", qs);
        return http.GetFromJsonAsync<List<CatalogProductDto>>(url, ct);
    }

    public Task<List<StoreLocationDto>?> GetNearbyStoresAsync(double lat, double lng, CancellationToken ct = default) =>
        http.GetFromJsonAsync<List<StoreLocationDto>>($"api/store/v1/stores/nearby?lat={lat}&lng={lng}", ct);

    public async Task<CustomerTokenGrant?> AuthenticateCustomerAsync(CustomerLoginRequest request, CancellationToken ct = default)
    {
        using var resp = await http.PostAsJsonAsync("api/store/v1/mobile/auth/token", request, ct);
        return resp.IsSuccessStatusCode
            ? await resp.Content.ReadFromJsonAsync<CustomerTokenGrant>(cancellationToken: ct)
            : null;
    }
}
