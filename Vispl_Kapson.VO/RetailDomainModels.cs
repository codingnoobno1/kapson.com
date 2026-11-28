namespace Vispl_Kapson.VO.Retail;

/// <summary>
/// Pure domain Value Objects (zero persistence behavior per Vispl structure.md Rule #4).
/// Encapsulates Scope Document business rules: PSPD, Core vs Fashion Discount Guardrails,
/// Auto TCS on Brand Bills, Own-Brand EAN/SKU series, and 45-day IST vs Replenishment PO.
/// </summary>
public sealed record PspdMetricVO(
    string StoreCode,
    string StoreName,
    string BrandName,
    string Category,
    decimal FloorSqFt,
    decimal DailyProfitInr)
{
    public decimal Pspd => FloorSqFt <= 0 ? 0 : Math.Round(DailyProfitInr / FloorSqFt, 2);
    public string Grade => Pspd switch
    {
        >= 0.25m => "A+",
        >= 0.14m => "A",
        >= 0.08m => "B",
        _ => "C"
    };
}

public sealed record ReplenishmentDecisionVO(
    string StyleCode,
    string StoreCode,
    int CurrentStock,
    int MinStock,
    int MaxStock,
    int DaysAtLocation,
    bool InFreshSeasonPeriod,
    bool WithinReplenishmentWindow,
    int SurplusAvailableInChain)
{
    public int RequiredQty => CurrentStock < MinStock ? Math.Max(0, MaxStock - CurrentStock) : 0;

    /// <summary>
    /// Scope Doc §8.3 Decision Logic (RP-01..RP-07):
    /// 1) Only trigger if stock < MinStock.
    /// 2) In fresh period & within replenishment window -> Raise Auto Replenishment PO (no approval needed per RP-04).
    /// 3) Outside replenishment window -> Only IST if DaysAtLocation >= 45 & surplus exists (RP-02, RP-05).
    /// 4) Otherwise -> Route to Buyer Review.
    /// </summary>
    public string RecommendedAction
    {
        get
        {
            if (CurrentStock >= MinStock) return "Healthy Stock";
            if (InFreshSeasonPeriod && WithinReplenishmentWindow)
                return $"Auto Replenishment PO ({RequiredQty} units)";
            if (DaysAtLocation >= 45 && SurplusAvailableInChain > 0)
                return $"Inter-Store Transfer ({Math.Min(RequiredQty, SurplusAvailableInChain)} units)";
            return "Buyer Review Queue";
        }
    }
}

public sealed record BrandPurchaseBillVO(
    string PoNumber,
    string BrandName,
    int OrderedQty,
    int ReceivedQty,
    decimal TolerancePercent,
    decimal BaseAmountInr,
    decimal TcsRatePercent = 0.10m)
{
    public decimal MaxAllowedQty => Math.Ceiling(OrderedQty * (1m + TolerancePercent / 100m));
    public bool ExceedsTolerance => ReceivedQty > MaxAllowedQty;
    public decimal AutoTcsAmountInr => Math.Round(BaseAmountInr * (TcsRatePercent / 100m), 2);
    public decimal NetPayableInr => BaseAmountInr + AutoTcsAmountInr;
}

public sealed record DiscountRuleCheckVO(
    string Classification, // Core | Fashion
    decimal RequestedDiscountPercent)
{
    public decimal MaxAllowedPercent =>
        string.Equals(Classification, "Core", StringComparison.OrdinalIgnoreCase) ? 15m : 45m;
    public bool IsCompliant => RequestedDiscountPercent <= MaxAllowedPercent;
}
