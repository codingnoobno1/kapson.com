using Vispl_Kapson.Contracts.Storefront;

namespace Vispl_Kapson.BM.ITF;

/// <summary>
/// Business Manager interface for public kapson.com storefront &amp; commerce (UI &amp; API boundary).
/// </summary>
public interface IStorefrontManager
{
    Task<IReadOnlyList<BrandStorefrontDto>> GetPublishedBrandsAsync(string tenantKey = "kapson", CancellationToken ct = default);
    Task<IReadOnlyList<BrandStorefrontDto>> GetAllBrandsAsync(string tenantKey = "kapson", CancellationToken ct = default);
    Task<BrandStorefrontDto?> GetBrandBySlugAsync(string? slug, string tenantKey = "kapson", CancellationToken ct = default);
    Task<BrandStorefrontDto> SaveBrandAsync(BrandStorefrontDto dto, CancellationToken ct = default);

    Task<IReadOnlyList<StoreLocationDto>> GetStoresAsync(string? searchOrPincode = null, double? lat = null, double? lng = null, bool activeOnly = true, string tenantKey = "kapson", CancellationToken ct = default);
    Task<StoreLocationDto> SaveStoreAsync(StoreLocationDto dto, CancellationToken ct = default);

    Task<IReadOnlyList<CatalogProductDto>> GetCatalogAsync(string? brandSlug = null, string? storeCode = null, string? search = null, string tenantKey = "kapson", CancellationToken ct = default);
    Task<IReadOnlyList<CatalogProductDto>> SearchCatalogAsync(CatalogSearchRequest request, string tenantKey = "kapson", CancellationToken ct = default);
    Task<ProductDetailDto?> GetProductDetailAsync(string skuCode, string tenantKey = "kapson", CancellationToken ct = default);

    Task<(StoreOrderSummaryDto? Order, string? Error)> CreateOrderAsync(CreateStoreOrderRequest request, string tenantKey = "kapson", CancellationToken ct = default);
    Task<IReadOnlyList<StoreOrderSummaryDto>> GetOrdersForCustomerAsync(string emailOrCustomerId, string tenantKey = "kapson", CancellationToken ct = default);
    Task<IReadOnlyList<CareerOpeningSummaryDto>> GetPublishedCareersAsync(string tenantKey = "kapson", CancellationToken ct = default);
}
