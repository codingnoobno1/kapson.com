using Vispl_Kapson.Contracts.Storefront;

namespace Vispl_Kapson.BM.ITF;

/// <summary>
/// KAPSONS NOW boundary for the customer store API.
/// HTTP routes live on <c>api/store/v1/kapsons-now</c> and <c>api/store/v1/mobile</c>.
/// The website can call the same service in-process. The bag stays on the device.
/// </summary>
public interface IKapNowService
{
    Task<KapNowServiceabilityDto> GetServiceabilityAsync(string? pincode, DateTimeOffset? utcNow = null, string tenantKey = "kapson", CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetHubLocationCodesAsync(string tenantKey = "kapson", CancellationToken ct = default);
    Task<IReadOnlyList<KapNowHubDto>> GetHubsAsync(string? pincode, DateTimeOffset? utcNow = null, string tenantKey = "kapson", CancellationToken ct = default);
    Task<ProductStoreStockDto?> GetHubStockAsync(string storeCode, string skuCode, string tenantKey = "kapson", CancellationToken ct = default);
    Task<KapNowPriceDto?> GetHubPriceAsync(string storeCode, string skuCode, string tenantKey = "kapson", CancellationToken ct = default);
    Task<KapNowPincodeResult> CheckPincodeAsync(string? pincode, DateTimeOffset? utcNow = null, string tenantKey = "kapson", CancellationToken ct = default);
    Task<KapNowHubHome> GetHubHomeAsync(KapNowPincodeResult service, string? brandSlug = null, string tenantKey = "kapson", CancellationToken ct = default);
    Task<KapNowStorefrontDto> GetStorefrontAsync(string tenantKey = "kapson", CancellationToken ct = default);
    Task<IReadOnlyList<CatalogProductDto>> SearchCatalogAsync(CatalogSearchRequest request, string tenantKey = "kapson", CancellationToken ct = default);
    Task<KapNowProductView?> GetProductAsync(string skuCode, KapNowPincodeResult? service, string tenantKey = "kapson", CancellationToken ct = default);
    Task<IReadOnlyList<StoreLocationDto>> GetPickupStoresAsync(string tenantKey = "kapson", CancellationToken ct = default);
    Task<(StoreOrderSummaryDto? Order, string? Error)> PlaceOrderAsync(CreateStoreOrderRequest request, DateTimeOffset? utcNow = null, string tenantKey = "kapson", CancellationToken ct = default);
    Task<IReadOnlyList<StoreOrderSummaryDto>> GetOrdersAsync(string emailOrCustomerId, string tenantKey = "kapson", CancellationToken ct = default);
}
