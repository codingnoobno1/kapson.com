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

    public Task<KapNowServiceabilityDto?> GetKapNowServiceabilityAsync(string pincode, CancellationToken ct = default) =>
        http.GetFromJsonAsync<KapNowServiceabilityDto>($"api/store/v1/kapsons-now/serviceability?pincode={Uri.EscapeDataString(pincode)}", ct);

    public Task<List<KapNowHubDto>?> GetKapNowHubsAsync(string pincode, CancellationToken ct = default) =>
        http.GetFromJsonAsync<List<KapNowHubDto>>($"api/store/v1/kapsons-now/hubs?pincode={Uri.EscapeDataString(pincode)}", ct);

    public Task<ProductStoreStockDto?> GetKapNowStockAsync(string storeCode, string sku, CancellationToken ct = default) =>
        http.GetFromJsonAsync<ProductStoreStockDto>($"api/store/v1/kapsons-now/hubs/{Uri.EscapeDataString(storeCode)}/stock?sku={Uri.EscapeDataString(sku)}", ct);

    public Task<KapNowPriceDto?> GetKapNowPriceAsync(string storeCode, string sku, CancellationToken ct = default) =>
        http.GetFromJsonAsync<KapNowPriceDto>($"api/store/v1/kapsons-now/hubs/{Uri.EscapeDataString(storeCode)}/price?sku={Uri.EscapeDataString(sku)}", ct);

    public Task<CustomerProfileDto?> GetCustomerProfileAsync(CancellationToken ct = default) =>
        http.GetFromJsonAsync<CustomerProfileDto>("api/store/v1/mobile/me", ct);

    public async Task<CustomerProfileDto?> RegisterCustomerAsync(RegisterCustomerRequest request, CancellationToken ct = default)
    {
        using var resp = await http.PostAsJsonAsync("api/store/v1/mobile/auth/register", request, ct);
        return resp.IsSuccessStatusCode
            ? await resp.Content.ReadFromJsonAsync<CustomerProfileDto>(cancellationToken: ct)
            : null;
    }

    public async Task<CustomerProfileDto?> UpdatePreferredStoreAsync(string storeCode, CancellationToken ct = default)
    {
        using var resp = await http.PatchAsJsonAsync("api/store/v1/mobile/me", new UpdatePreferredStoreRequest { PreferredStoreCode = storeCode }, ct);
        return resp.IsSuccessStatusCode
            ? await resp.Content.ReadFromJsonAsync<CustomerProfileDto>(cancellationToken: ct)
            : null;
    }

    public async Task<StoreOrderSummaryDto?> PlaceOrderAsync(CreateStoreOrderRequest request, CancellationToken ct = default)
    {
        using var resp = await http.PostAsJsonAsync("api/store/v1/mobile/orders", request, ct);
        return resp.IsSuccessStatusCode
            ? await resp.Content.ReadFromJsonAsync<StoreOrderSummaryDto>(cancellationToken: ct)
            : null;
    }

    public Task<List<StoreOrderSummaryDto>?> GetOrdersAsync(CancellationToken ct = default) =>
        http.GetFromJsonAsync<List<StoreOrderSummaryDto>>("api/store/v1/mobile/orders", ct);

    public Task<StoreOrderSummaryDto?> GetOrderAsync(string orderNumber, CancellationToken ct = default) =>
        http.GetFromJsonAsync<StoreOrderSummaryDto>($"api/store/v1/mobile/orders/{Uri.EscapeDataString(orderNumber)}", ct);
}
