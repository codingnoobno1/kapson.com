using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Contracts.Enterprise;
using Vispl_Kapson.Contracts.Finance;
using Vispl_Kapson.DL.ITF;
using Vispl_Kapson.VO.Retail;

namespace Vispl_Kapson.BM.Enterprise;

/// <summary>
/// Business Manager enforcing Kapsons Scope Document rules across all 16 portals:
/// PSPD math, Core vs Fashion discount guardrails (PM-04), Own-Brand auto EAN/SKU series (AU-03),
/// Agent-Based Department Request Routing (Table 8), and Retail Core -> VISPL FinSys accounting outbox.
/// </summary>
public sealed class EnterprisePortalManager(
    IEnterprisePortalRepository repo,
    IFinSysJournalManager? finSysManager = null,
    ILogger<EnterprisePortalManager>? logger = null) : IEnterprisePortalManager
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

    public async Task ApproveProcurementGrnAsync(long id, CancellationToken ct = default)
    {
        var po = await repo.ApproveProcurementGrnAsync(id, ct);
        if (po is null) return;

        var baseAmt = Math.Round(po.BasicRate * po.ReceivedQty, 2, MidpointRounding.AwayFromZero);
        if (baseAmt > 0m)
        {
            var envelope = RetailAccountingJournalBuilder.BuildProcurementGrnWithTcs(
                tenantKey: "kapson",
                poNumber: po.PoNumber,
                brandSlug: po.BrandSlug,
                brandName: po.BrandName,
                storeCode: po.StoreCode,
                lotCode: po.LotCode,
                baseAmount: baseAmt,
                tcsAmount: po.AutoTcsAmount,
                postingDate: DateOnly.FromDateTime(DateTime.UtcNow));

            await repo.EnqueueOutboxJournalAsync(envelope, ct);
            await DispatchErpOutboxToFinSysAsync(ct);
        }
    }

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
        var batchCode = await repo.CreateOwnBrandBatchAsync(brandName, category, manufacturerName, skuSeries, eanPrefix, quantity, directBillAmount, ct);
        if (directBillAmount > 0m)
        {
            var envelope = RetailAccountingJournalBuilder.BuildOwnBrandDirectBill(
                tenantKey: "kapson",
                batchCode: batchCode,
                brandName: brandName,
                manufacturerName: manufacturerName,
                directBillAmount: directBillAmount,
                quantity: quantity,
                postingDate: DateOnly.FromDateTime(DateTime.UtcNow));

            await repo.EnqueueOutboxJournalAsync(envelope, ct);
            await DispatchErpOutboxToFinSysAsync(ct);
        }
        return (skuSeries, eanPrefix);
    }

    public async Task<string> RecordPosBillSettlementAsync(
        string storeCode,
        string posMode,
        decimal totalAmount,
        int itemCount,
        string billedBy,
        CancellationToken ct = default)
    {
        if (totalAmount <= 0m)
            throw new InvalidOperationException("POS bill amount must be greater than zero.");

        var cleanStore = string.IsNullOrWhiteSpace(storeCode) || storeCode.Trim() == "*"
            ? "STR-CHD-01"
            : storeCode.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)[0].ToUpperInvariant();

        var billNo = $"POS-{DateTime.UtcNow:yyMMdd}-{RandomNumberGenerator.GetInt32(100000, 999999)}";
        var envelope = RetailAccountingJournalBuilder.BuildPosBillSettlement(
            tenantKey: "kapson",
            storeCode: cleanStore,
            billNumber: billNo,
            posMode: posMode,
            grossTotalAmount: totalAmount,
            itemCount: Math.Max(1, itemCount),
            postingDate: DateOnly.FromDateTime(DateTime.UtcNow),
            billedBy: string.IsNullOrWhiteSpace(billedBy) ? "POS-COUNTER" : billedBy);

        await repo.EnqueueOutboxJournalAsync(envelope, ct);
        await DispatchErpOutboxToFinSysAsync(ct);
        return billNo;
    }

    public async Task EnqueueOnlineOrderSettlementAsync(
        string orderNumber,
        string? fulfillingStoreCode,
        string paymentMethod,
        decimal totalAmount,
        CancellationToken ct = default)
    {
        if (totalAmount <= 0m || string.IsNullOrWhiteSpace(orderNumber)) return;

        var envelope = RetailAccountingJournalBuilder.BuildOnlineOrderSettlement(
            tenantKey: "kapson",
            orderNumber: orderNumber,
            fulfillingStoreCode: fulfillingStoreCode,
            paymentMethod: paymentMethod,
            totalAmount: totalAmount,
            postingDate: DateOnly.FromDateTime(DateTime.UtcNow));

        await repo.EnqueueOutboxJournalAsync(envelope, ct);
    }

    public async Task<ErpOutboxDispatchResultDto> DispatchErpOutboxToFinSysAsync(CancellationToken ct = default)
    {
        var pending = await repo.TakePendingOutboxAsync(take: 25, ct);
        if (pending.Count == 0)
        {
            return new ErpOutboxDispatchResultDto(0, 0, 0, DateTimeOffset.UtcNow, "ERP outbox is up to date (0 pending events).");
        }

        var processed = 0;
        var postedToFinSys = 0;
        var failed = 0;

        foreach (var item in pending)
        {
            try
            {
                if (string.Equals(item.EventType, RetailAccountingEventTypes.OutboxEnvelopeEventType, StringComparison.Ordinal))
                {
                    if (finSysManager is null)
                    {
                        continue;
                    }

                    var envelope = JsonSerializer.Deserialize<JournalBatchEnvelope>(item.PayloadJson);
                    if (envelope is null)
                    {
                        failed++;
                        continue;
                    }

                    var receipt = await finSysManager.IngestAsync(envelope, ct);
                    if (string.Equals(receipt.Status, "Accepted", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(receipt.Status, "DuplicateIgnored", StringComparison.OrdinalIgnoreCase))
                    {
                        await repo.MarkOutboxProcessedAsync(item.Id, ct);
                        processed++;
                        postedToFinSys++;
                    }
                    else
                    {
                        failed++;
                        logger?.LogWarning("FinSys rejected ERP outbox message {Id} ({Key}): {Errors}",
                            item.Id, envelope.IdempotencyKey, string.Join("; ", receipt.Errors));
                    }
                }
                else
                {
                    await repo.MarkOutboxProcessedAsync(item.Id, ct);
                    processed++;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                failed++;
                logger?.LogWarning(ex, "Transient error relaying ERP outbox message {Id}.", item.Id);
            }
        }

        return new ErpOutboxDispatchResultDto(
            Processed: processed,
            PostedToFinSys: postedToFinSys,
            Failed: failed,
            DispatchedUtc: DateTimeOffset.UtcNow,
            Message: $"Processed {processed} ERP outbox event(s): {postedToFinSys} posted to VISPL FinSys, {failed} failed.");
    }
}
