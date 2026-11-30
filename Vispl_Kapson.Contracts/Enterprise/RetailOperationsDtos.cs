namespace Vispl_Kapson.Contracts.Enterprise;

public sealed record PosStoreLotOptionDto(
    long LotId,
    string LotCode,
    string SkuCode,
    string ItemName,
    string BrandCode,
    string Classification,
    string Colour,
    string Size,
    string EanBarcode,
    int AvailableQty,
    decimal CostRate,
    decimal Mrp,
    decimal SellingPrice,
    decimal GstRatePercent,
    DateOnly BillDate,
    bool HasMultipleMrpsAtStore);

public sealed class PostPosBillLineRequest
{
    public string SkuCode { get; set; } = string.Empty;
    public long? PreferredLotId { get; set; } // Dual-MRP lot choice (SL-01)
    public int Quantity { get; set; } = 1;
    public decimal LineDiscountPercent { get; set; }
}

public sealed class PostPosBillRequest
{
    public string StoreCode { get; set; } = "STR-CHD-02";
    public string CustomerName { get; set; } = "Walk-in Customer";
    public string CustomerPhone { get; set; } = string.Empty;
    public string TenderMode { get; set; } = "UPI"; // Cash | Card | UPI | Split
    public string? PromoCode { get; set; }
    public List<PostPosBillLineRequest> Lines { get; set; } = [];
}

public sealed record PosBillSummaryDto(
    long Id,
    string BillNumber,
    string StoreCode,
    string CustomerName,
    string CustomerPhone,
    string TenderMode,
    string? PromoCode,
    int TotalQty,
    decimal GrossMrpTotal,
    decimal DiscountTotal,
    decimal TaxableValue,
    decimal GstTotal,
    decimal NetPayable,
    decimal TotalFifoCogs,
    string Status, // Completed | Returned
    string CashierName,
    DateTimeOffset BilledUtc);

public sealed record PosCounterDashboardDto(
    string StoreCode,
    IReadOnlyList<PosStoreLotOptionDto> StoreLots,
    IReadOnlyList<PosBillSummaryDto> RecentBills,
    decimal TodaySalesNet,
    int TodayBillCount,
    int TodayUnitsSold,
    decimal TodayAvgTicketValue,
    decimal TodayGrossMarginPercent);

public sealed record ReplenishmentRecommendationDto(
    string RecommendationId,
    string ActionType, // WH_TO_STORE_TRANSFER | IST_AGEING_REBALANCE | NEW_BRAND_PO
    string Priority, // High | Medium
    string BrandCode,
    string SkuCode,
    string ItemName,
    string Classification,
    string FromLocationCode,
    string ToLocationCode,
    int CurrentStockAtTarget,
    int ReorderLevel,
    int MaxStock,
    int RecommendedQty,
    int MaxAgeingDays,
    string Reason);

public sealed record ReplenishmentDashboardDto(
    IReadOnlyList<ReplenishmentRecommendationDto> Recommendations,
    int WhTransferCount,
    int IstAgeingCount,
    int NewPoCount,
    int TotalRecommendedUnits);

public sealed record VendorBrandSellThroughRowDto(
    string BrandCode,
    string SkuCode,
    string ItemName,
    string Category,
    string Classification,
    int TotalReceivedQty,
    int CurrentOnHandQty,
    int SoldUnits,
    decimal SellThroughPercent,
    decimal StockValueAtCost,
    int ActiveStoreCount);

public sealed record VendorPoRowDto(
    long Id,
    string PoNumber,
    string BrandCode,
    string BrandName,
    string StoreCode,
    string StyleCode,
    int OrderedQty,
    int ReceivedQty,
    decimal BasicRate,
    decimal Mrp,
    string Status,
    string? BrandSoNumber,
    DateTimeOffset CreatedUtc);

public sealed record VendorB2bDashboardDto(
    string BrandFilter,
    IReadOnlyList<VendorPoRowDto> PurchaseOrders,
    IReadOnlyList<VendorBrandSellThroughRowDto> SellThrough,
    int OpenPoCount,
    int PendingAckCount,
    decimal AvgSellThroughPercent,
    decimal TotalStockValueAtCost);
