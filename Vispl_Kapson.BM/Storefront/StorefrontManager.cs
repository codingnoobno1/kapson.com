using Microsoft.Extensions.Logging;
using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Contracts.Storefront;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.BM.Storefront;

/// <summary>
/// Business Manager for Storefront commerce (cleanly separates UI/API from DL per Vispl structure.md).
/// </summary>
public sealed class StorefrontManager(
    IStorefrontRepository repo,
    IEnterprisePortalManager? enterprisePortal = null,
    ILogger<StorefrontManager>? logger = null) : IStorefrontManager
{
    public Task<IReadOnlyList<BrandStorefrontDto>> GetPublishedBrandsAsync(string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.GetPublishedBrandsAsync(tenantKey, ct);

    public Task<IReadOnlyList<BrandStorefrontDto>> GetAllBrandsAsync(string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.GetAllBrandsAsync(tenantKey, ct);

    public Task<BrandStorefrontDto?> GetBrandBySlugAsync(string? slug, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.GetBrandBySlugAsync(slug, tenantKey, ct);

    public Task<BrandStorefrontDto> SaveBrandAsync(BrandStorefrontDto dto, CancellationToken ct = default) =>
        repo.SaveBrandAsync(dto, ct);

    public Task<IReadOnlyList<StoreLocationDto>> GetStoresAsync(string? searchOrPincode = null, double? lat = null, double? lng = null, bool activeOnly = true, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.GetStoresAsync(searchOrPincode, lat, lng, activeOnly, tenantKey, ct);

    public Task<StoreLocationDto> SaveStoreAsync(StoreLocationDto dto, CancellationToken ct = default) =>
        repo.SaveStoreAsync(dto, ct);

    public Task<IReadOnlyList<CatalogProductDto>> GetCatalogAsync(string? brandSlug = null, string? storeCode = null, string? search = null, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.SearchCatalogAsync(new CatalogSearchRequest { BrandSlug = brandSlug, StoreCode = storeCode, Query = search }, tenantKey, ct);

    public Task<IReadOnlyList<CatalogProductDto>> SearchCatalogAsync(CatalogSearchRequest request, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.SearchCatalogAsync(request, tenantKey, ct);

    public Task<ProductDetailDto?> GetProductDetailAsync(string skuCode, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.GetProductDetailAsync(skuCode, tenantKey, ct);

    public async Task<(StoreOrderSummaryDto? Order, string? Error)> CreateOrderAsync(CreateStoreOrderRequest request, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var result = await repo.CreateOrderAsync(request, tenantKey, ct);
        if (result.Order is { TotalAmount: > 0 } order && enterprisePortal is not null)
        {
            try
            {
                await enterprisePortal.EnqueueOnlineOrderSettlementAsync(
                    order.OrderNumber,
                    order.PickupStoreCode,
                    order.FulfillmentType,
                    order.TotalAmount,
                    ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Fault isolation: never fail storefront checkout if ERP outbox is temporarily unavailable
                logger?.LogWarning(ex, "Could not enqueue FinSys accounting outbox for online order {OrderNo}.", order.OrderNumber);
            }
        }

        return result;
    }

    public Task<IReadOnlyList<StoreOrderSummaryDto>> GetOrdersForCustomerAsync(string emailOrCustomerId, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.GetOrdersForCustomerAsync(emailOrCustomerId, tenantKey, ct);

    public Task<IReadOnlyList<CareerOpeningSummaryDto>> GetPublishedCareersAsync(string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.GetPublishedCareersAsync(tenantKey, ct);
}
