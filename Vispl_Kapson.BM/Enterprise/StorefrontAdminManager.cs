using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Contracts.Storefront;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.BM.Enterprise;

public sealed class StorefrontAdminManager(IStorefrontAdminRepository repo) : IStorefrontAdminManager
{
    public Task<StorefrontAdminDashboardDto> GetDashboardAsync(string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.GetDashboardAsync(tenantKey, ct);

    public Task<(bool Succeeded, string Message)> SaveStoreChannelConfigAsync(StoreChannelConfigDto dto, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.SaveStoreChannelConfigAsync(dto, tenantKey, ct);

    public Task<(bool Succeeded, string Message)> ToggleStoreBrandAsync(string locationCode, string brandCode, bool isEnabledOnline, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.ToggleStoreBrandAsync(locationCode, brandCode, isEnabledOnline, tenantKey, ct);

    public Task<(bool Succeeded, string Message)> SaveStoreSkuRuleAsync(string locationCode, string skuCode, bool publishOnWebsite, bool isHiddenAtStore, int safetyBufferQty, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.SaveStoreSkuRuleAsync(locationCode, skuCode, publishOnWebsite, isHiddenAtStore, safetyBufferQty, tenantKey, ct);

    public Task<(bool Succeeded, string Message)> SaveOnlinePriceRuleAsync(OnlinePriceRuleDto dto, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.SaveOnlinePriceRuleAsync(dto, tenantKey, ct);

    public Task<(bool Matched, string CampaignName, decimal DiscountPercent, decimal DiscountAmount)> ResolvePromoDiscountAsync(string? promoCode, decimal subtotal, CancellationToken ct = default) =>
        repo.ResolvePromoDiscountAsync(promoCode, subtotal, ct);

    public Task<(bool Succeeded, string Message, decimal TotalCogs)> DeductFifoStockForSaleAsync(string locationCode, string skuCode, int quantity, string movementType, string documentNo, string actorUserName, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.DeductFifoStockForSaleAsync(locationCode, skuCode, quantity, movementType, documentNo, actorUserName, tenantKey, ct);
}
