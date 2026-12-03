using Vispl_Kapson.Contracts.Storefront;

namespace Vispl_Kapson.DL.ITF;

public interface IStorefrontAdminRepository
{
    Task<StorefrontAdminDashboardDto> GetDashboardAsync(string tenantKey = "kapson", CancellationToken ct = default);
    Task<IReadOnlyList<StoreChannelConfigDto>> ListStoreChannelsAsync(string tenantKey = "kapson", CancellationToken ct = default);
    Task<int> GetComputedOnlineQtyAsync(string locationCode, string skuCode, string tenantKey = "kapson", CancellationToken ct = default);
    Task<(decimal? SellingPrice, decimal? Mrp, string? PriceSource)> TryResolveHubPriceAsync(string locationCode, string skuCode, string tenantKey = "kapson", CancellationToken ct = default);
    Task<(bool Succeeded, string Message)> SaveStoreChannelConfigAsync(StoreChannelConfigDto dto, string tenantKey = "kapson", CancellationToken ct = default);
    Task<(bool Succeeded, string Message)> ToggleStoreBrandAsync(string locationCode, string brandCode, bool isEnabledOnline, string tenantKey = "kapson", CancellationToken ct = default);
    Task<(bool Succeeded, string Message)> SaveStoreSkuRuleAsync(string locationCode, string skuCode, bool publishOnWebsite, bool isHiddenAtStore, int safetyBufferQty, string tenantKey = "kapson", CancellationToken ct = default);
    Task<(bool Succeeded, string Message)> SaveOnlinePriceRuleAsync(OnlinePriceRuleDto dto, string tenantKey = "kapson", CancellationToken ct = default);
    Task<(bool Matched, string CampaignName, decimal DiscountPercent, decimal DiscountAmount)> ResolvePromoDiscountAsync(string? promoCode, decimal subtotal, CancellationToken ct = default);
    Task<(bool Succeeded, string Message, decimal TotalCogs)> DeductFifoStockForSaleAsync(string locationCode, string skuCode, int quantity, string movementType, string documentNo, string actorUserName, string tenantKey = "kapson", CancellationToken ct = default);
}
