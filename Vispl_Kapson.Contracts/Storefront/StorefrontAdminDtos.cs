namespace Vispl_Kapson.Contracts.Storefront;

public sealed class StoreChannelConfigDto
{
    public long Id { get; set; }
    public string LocationCode { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public string LocationType { get; set; } = "Store";
    public string City { get; set; } = string.Empty;
    public bool ErpIsActive { get; set; } = true;
    public bool ShowOnWebsite { get; set; } = true;
    public bool AllowClickAndCollect { get; set; } = true;
    public bool AllowKapsonsNow { get; set; }
    public string ServiceablePincodes { get; set; } = string.Empty;
    public string CutoffTime { get; set; } = "20:00";
    public int DisplayOrder { get; set; } = 10;
}

public sealed record StoreBrandMatrixCellDto(
    string LocationCode,
    string BrandCode,
    string BrandName,
    bool IsEnabledOnline,
    int LiveInStockSkuCount,
    int TotalOnHandUnits);

public sealed class StoreSkuOnlineRuleDto
{
    public long Id { get; set; }
    public string LocationCode { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public string SkuCode { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string BrandCode { get; set; } = string.Empty;
    public string Classification { get; set; } = "Fashion";
    public bool PublishOnWebsite { get; set; } = true;
    public bool IsHiddenAtStore { get; set; }
    public int SafetyBufferQty { get; set; } = 1;
    public int FinSysOnHandQty { get; set; }
    public int FinSysReservedQty { get; set; }
    public int ComputedOnlineQty { get; set; }
    public decimal FinSysMrp { get; set; }
    public decimal EffectiveOnlinePrice { get; set; }
    public string PriceSource { get; set; } = "MRP"; // MRP | ChainRule | StoreOverride
}

public sealed class OnlinePriceRuleDto
{
    public long Id { get; set; }
    public string SkuCode { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string BrandCode { get; set; } = string.Empty;
    public string Classification { get; set; } = "Fashion";
    public string? LocationCode { get; set; } // null = Chain-wide, set = Store / KAPSONS NOW override
    public decimal FinSysMrp { get; set; }
    public decimal OnlineSellingPrice { get; set; }
    public decimal DiscountPercent { get; set; }
    public DateOnly EffectiveFrom { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5.5));
    public DateOnly EffectiveTo { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5.5).AddDays(30));
    public bool IsActive { get; set; } = true;
}

public sealed record OnlineCampaignSummaryDto(
    long Id,
    string CampaignCode,
    string Name,
    string Classification,
    decimal DiscountPercent,
    string PromoCode,
    string Channel,
    bool IsActive,
    DateTimeOffset ValidUntilUtc);

public sealed record StorefrontAdminDashboardDto(
    IReadOnlyList<StoreChannelConfigDto> StoreChannels,
    IReadOnlyList<StoreBrandMatrixCellDto> StoreBrandMatrix,
    IReadOnlyList<StoreSkuOnlineRuleDto> StoreSkuAvailability,
    IReadOnlyList<OnlinePriceRuleDto> PriceRules,
    IReadOnlyList<OnlineCampaignSummaryDto> ActiveCampaigns,
    int OnlineEnabledStoreCount,
    int KapsonsNowHubCount,
    int PublishedOnlineSkuCount,
    int StoreSpecificPriceCount,
    int ActiveOnlinePromoCount);
