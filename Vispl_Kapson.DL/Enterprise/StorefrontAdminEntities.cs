namespace Vispl_Kapson.DL.Enterprise;

public sealed class StoreChannelConfigEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string LocationCode { get; set; } = string.Empty;
    public bool ShowOnWebsite { get; set; } = true;
    public bool AllowClickAndCollect { get; set; } = true;
    public bool AllowKapsonsNow { get; set; }
    public string ServiceablePincodes { get; set; } = string.Empty;
    public string CutoffTime { get; set; } = "20:00";
    public int DisplayOrder { get; set; } = 10;
    public DateTimeOffset UpdatedUtc { get; set; }
}

public sealed class StoreBrandOnlineRuleEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string LocationCode { get; set; } = string.Empty;
    public string BrandCode { get; set; } = string.Empty;
    public bool IsEnabledOnline { get; set; } = true;
    public DateTimeOffset UpdatedUtc { get; set; }
}

public sealed class StoreSkuOnlineRuleEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string LocationCode { get; set; } = string.Empty;
    public string SkuCode { get; set; } = string.Empty;
    public bool PublishOnWebsite { get; set; } = true;
    public bool IsHiddenAtStore { get; set; }
    public int SafetyBufferQty { get; set; } = 1;
    public DateTimeOffset UpdatedUtc { get; set; }
}

public sealed class OnlinePriceRuleEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string SkuCode { get; set; } = string.Empty;
    public string? LocationCode { get; set; } // null = chain-wide, non-null = store / KAPSONS NOW override
    public decimal OnlineSellingPrice { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedUtc { get; set; }
}
