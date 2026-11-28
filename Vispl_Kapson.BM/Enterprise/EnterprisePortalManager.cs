using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Contracts.Enterprise;
using Vispl_Kapson.DL.ITF;
using Vispl_Kapson.VO.Retail;

namespace Vispl_Kapson.BM.Enterprise;

/// <summary>
/// Business Manager enforcing Kapsons Scope Document rules across all 16 portals:
/// PSPD math, Core vs Fashion discount guardrails (PM-04), Own-Brand auto EAN/SKU series (AU-03),
/// and Agent-Based Department Request Routing (Table 8).
/// </summary>
public sealed class EnterprisePortalManager(IEnterprisePortalRepository repo) : IEnterprisePortalManager
{
    public Task<PortalWorkspaceSnapshotDto> GetWorkspaceSnapshotAsync(string? allowedBrandCodes = null, CancellationToken ct = default) =>
        repo.GetWorkspaceSnapshotAsync(allowedBrandCodes, ct);

    public Task UpdateMannequinStatusAsync(long id, string status, CancellationToken ct = default) =>
        repo.UpdateMannequinStatusAsync(id, status, ct);

    public Task SavePspdAllocationAsync(string storeCode, string storeName, string brandSlug, string brandName, string category, decimal floorSqFt, decimal dailyProfitInr, CancellationToken ct = default)
    {
        if (floorSqFt <= 0) throw new InvalidOperationException("Floor area (sq ft) must be greater than zero.");
        return repo.AddOrUpdatePspdAsync(storeCode, storeName, brandSlug, brandName, category, floorSqFt, dailyProfitInr, ct);
    }

    public Task AdvanceStoreProjectStageAsync(long id, CancellationToken ct = default) =>
        repo.AdvanceStoreProjectStageAsync(id, ct);

    public Task ApproveProcurementGrnAsync(long id, CancellationToken ct = default) =>
        repo.ApproveProcurementGrnAsync(id, ct);

    public Task ExecuteReplenishmentActionAsync(long id, CancellationToken ct = default) =>
        repo.ExecuteReplenishmentActionAsync(id, ct);

    public Task PostFinanceVoucherAsync(string voucherType, string accountHead, string counterparty, decimal baseAmount, bool applyAutoTcs, CancellationToken ct = default)
    {
        if (baseAmount <= 0) throw new InvalidOperationException("Voucher base amount must be positive.");
        return repo.PostFinanceVoucherAsync(voucherType, accountHead, counterparty, baseAmount, applyAutoTcs, ct);
    }

    public async Task<(bool Succeeded, string Message)> CreateCampaignAsync(
        string name, string classification, decimal discountPercent, string promoCode, string channel, CancellationToken ct = default)
    {
        var check = new DiscountRuleCheckVO(classification, discountPercent);
        if (!check.IsCompliant)
        {
            return (false, $"Scope Doc PM-04 Guardrail: '{classification}' items allow a maximum {check.MaxAllowedPercent}% discount (requested {discountPercent}%).");
        }
        await repo.CreateCampaignAsync(name, classification, discountPercent, promoCode, channel, ct);
        return (true, $"Campaign '{name}' created under {classification} rules ({discountPercent}% off).");
    }

    public Task ToggleAssetMaintenanceAsync(long id, string nextStatus, CancellationToken ct = default) =>
        repo.ToggleAssetMaintenanceAsync(id, nextStatus, ct);

    public async Task<string> RouteDepartmentRequestAsync(string storeCode, string summary, string priority, CancellationToken ct = default)
    {
        var s = summary.ToLowerInvariant();
        var department = s switch
        {
            _ when s.Contains("ac") || s.Contains("air") || s.Contains("fixture") || s.Contains("pos hardware") || s.Contains("printer") => "Asset Management",
            _ when s.Contains("mannequin") || s.Contains("window") || s.Contains("pspd") || s.Contains("display") => "Visual Merchandising",
            _ when s.Contains("po") || s.Contains("grn") || s.Contains("lot") || s.Contains("stock") || s.Contains("ist") => "Procurement & ERP",
            _ when s.Contains("tcs") || s.Contains("gst") || s.Contains("bill") || s.Contains("voucher") => "Finance (FinSys)",
            _ when s.Contains("camera") || s.Contains("cctv") || s.Contains("theft") || s.Contains("footfall") || s.Contains("network") => "IT & Security",
            _ when s.Contains("filing") || s.Contains("license") || s.Contains("defect") || s.Contains("quality") => "CS Compliance & QC",
            _ when s.Contains("leave") || s.Contains("salary") || s.Contains("payroll") || s.Contains("staff") => "HR & Payroll",
            _ => "Store Operations"
        };

        await repo.CreateRoutedTicketAsync(storeCode, summary, department, priority, ct);
        return department;
    }

    public Task UpdateFilingStatusAsync(long id, string status, CancellationToken ct = default) =>
        repo.UpdateFilingStatusAsync(id, status, ct);

    public Task UpdateQualityDecisionAsync(long id, string decision, CancellationToken ct = default) =>
        repo.UpdateQualityDecisionAsync(id, decision, ct);

    public async Task<(string SkuSeries, string EanPrefix)> GenerateOwnBrandProductionBatchAsync(
        string brandName, string category, string manufacturerName, int quantity, decimal directBillAmount, CancellationToken ct = default)
    {
        var prefix = brandName.ToLowerInvariant() switch
        {
            var b when b.Contains("kid") => "KK",
            var b when b.Contains("women") => "KW",
            _ => "KM"
        };
        var seq = DateTime.UtcNow.ToString("yyMM");
        var skuSeries = $"KPS-{prefix}-{seq}-001..{quantity:D3}";
        var eanPrefix = $"890412{Random.Shared.Next(1000, 9999)}";
        await repo.CreateOwnBrandBatchAsync(brandName, category, manufacturerName, skuSeries, eanPrefix, quantity, directBillAmount, ct);
        return (skuSeries, eanPrefix);
    }
}
