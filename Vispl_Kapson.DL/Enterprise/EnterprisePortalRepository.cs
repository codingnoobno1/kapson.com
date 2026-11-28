using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Vispl_Kapson.Contracts.Enterprise;
using Vispl_Kapson.Contracts.Finance;
using Vispl_Kapson.DL.ITF;
using Vispl_Kapson.VO.Retail;

namespace Vispl_Kapson.DL.Enterprise;

public sealed class EnterprisePortalRepository(
    ErpDbContext db,
    IStorefrontRepository storefrontRepo) : IEnterprisePortalRepository
{
    public async Task<PortalWorkspaceSnapshotDto> GetWorkspaceSnapshotAsync(string? allowedBrandCodes = null, CancellationToken ct = default)
    {
        HashSet<string>? brandFilter = null;
        if (!string.IsNullOrWhiteSpace(allowedBrandCodes) && allowedBrandCodes.Trim() != "*")
        {
            brandFilter = allowedBrandCodes
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        var pspdEntities = await db.PspdAllocations.AsNoTracking().OrderByDescending(x => x.DailyProfitInr).ToListAsync(ct);
        var pspd = pspdEntities.Select(x =>
        {
            var vo = new PspdMetricVO(x.StoreCode, x.StoreName, x.BrandName, x.Category, x.FloorSqFt, x.DailyProfitInr);
            return new PspdAllocationDto(x.Id, x.StoreCode, x.StoreName, x.BrandSlug, x.BrandName, x.Category, x.FloorSqFt, x.DailyProfitInr, vo.Pspd, vo.Grade);
        }).OrderByDescending(x => x.Pspd).ToList();

        var mannequins = (await db.MannequinApprovals.AsNoTracking().OrderByDescending(x => x.SubmittedUtc).ToListAsync(ct))
            .Select(x => new MannequinApprovalDto(x.Id, x.StoreCode, x.StoreName, x.BrandName, x.DisplayZone, x.OutfitTitle, x.SubmittedBy, x.Status, x.AiWindowMatchScore, x.SubmittedUtc)).ToList();

        var projects = (await db.StoreProjects.AsNoTracking().OrderByDescending(x => x.UpdatedUtc).ToListAsync(ct))
            .Select(x => new StoreLifecycleItemDto(x.Id, x.ProjectCode, x.ProposedCity, x.LocationName, x.Stage, x.AiLocationScore, x.CompletionPercent, x.WeekNumber, x.OwnerTeam, x.NextCheckpoint, x.DirectorApprovalStatus, x.UpdatedUtc)).ToList();

        var pos = (await db.ProcurementOrders.AsNoTracking().OrderByDescending(x => x.CreatedUtc).ToListAsync(ct))
            .Where(x => brandFilter is null || brandFilter.Contains(x.BrandSlug) || brandFilter.Contains(x.BrandName))
            .Select(x =>
            {
                var bill = new BrandPurchaseBillVO(x.PoNumber, x.BrandName, x.OrderedQty, x.ReceivedQty, x.TolerancePercent, x.BasicRate * x.ReceivedQty);
                return new ProcurementOrderDto(x.Id, x.PoNumber, x.BrandSoNumber, x.BrandSlug, x.BrandName, x.StoreCode, x.StyleCode,
                    x.OrderedQty, x.ReceivedQty, x.TolerancePercent, x.BasicRate, x.Mrp, x.LotCode, x.Status, bill.ExceedsTolerance, bill.AutoTcsAmountInr, x.CreatedUtc);
            }).ToList();

        var repl = (await db.ReplenishmentRules.AsNoTracking().OrderBy(x => x.CurrentStock).ToListAsync(ct))
            .Select(x =>
            {
                var vo = new ReplenishmentDecisionVO(x.StyleCode, x.StoreCode, x.CurrentStock, x.MinStock, x.MaxStock, x.DaysAtLocation, x.InFreshPeriod, x.WithinWindow, x.ChainSurplus);
                return new ReplenishmentItemDto(x.Id, x.StoreCode, x.BrandName, x.StyleCode, x.ProductName, x.CurrentStock, x.MinStock, x.MaxStock, x.DaysAtLocation, x.InFreshPeriod, x.WithinWindow, x.ChainSurplus, vo.RecommendedAction, x.Status);
            }).ToList();

        var vouchers = (await db.FinanceVouchers.AsNoTracking().OrderByDescending(x => x.PostedUtc).ToListAsync(ct))
            .Select(x => new FinanceVoucherDto(x.Id, x.VoucherNumber, x.VoucherType, x.AccountHead, x.Counterparty, x.FinancialYear, x.Currency, x.BaseAmount, x.TcsAmount, x.TotalAmount, x.Status, x.PostedUtc)).ToList();

        var campaigns = (await db.Campaigns.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync(ct))
            .Select(x =>
            {
                var check = new DiscountRuleCheckVO(x.Classification, x.DiscountPercent);
                return new CampaignSchemeDto(x.Id, x.CampaignCode, x.Name, x.Classification, x.DiscountPercent, x.PromoCode, x.Channel, x.IsActive, check.IsCompliant, x.ValidUntilUtc);
            }).ToList();

        var assets = (await db.FixedAssets.AsNoTracking().OrderBy(x => x.StoreCode).ToListAsync(ct))
            .Select(x => new FixedAssetDto(x.Id, x.AssetTag, x.Category, x.AssetName, x.StoreCode, x.SerialNumber, x.AmcStatus, x.MaintenanceStatus, x.NextServiceUtc)).ToList();

        var secEvents = (await db.SecurityEvents.AsNoTracking().OrderByDescending(x => x.DetectedUtc).ToListAsync(ct))
            .Select(x => new SecurityFootfallEventDto(x.Id, x.StoreCode, x.ZoneName, x.HourlyFootfall, x.AlertType, x.Severity, x.Status, x.DetectedUtc)).ToList();

        var tickets = (await db.RoutingTickets.AsNoTracking().OrderByDescending(x => x.CreatedUtc).ToListAsync(ct))
            .Select(x => new DepartmentRoutingTicketDto(x.Id, x.TicketCode, x.RaisedByStore, x.Summary, x.RoutedDepartment, x.Priority, x.Status, x.CreatedUtc)).ToList();

        var filings = (await db.StatutoryFilings.AsNoTracking().OrderBy(x => x.DueDateUtc).ToListAsync(ct))
            .Select(x => new StatutoryFilingDto(x.Id, x.FilingCode, x.Category, x.Title, x.Authority, x.DueDateUtc, x.Status, x.OwnerRole)).ToList();

        var qc = (await db.QualityChecks.AsNoTracking().OrderByDescending(x => x.InspectedUtc).ToListAsync(ct))
            .Select(x => new QualityInspectionDto(x.Id, x.LotCode, x.BrandName, x.StyleCode, x.SampleSize, x.DefectCount, x.Grade, x.Decision, x.InspectedUtc)).ToList();

        var batches = (await db.OwnBrandBatches.AsNoTracking().OrderByDescending(x => x.CreatedUtc).ToListAsync(ct))
            .Select(x => new OwnBrandProductionBatchDto(x.Id, x.BatchCode, x.BrandName, x.Category, x.ManufacturerName, x.GeneratedSkuSeries, x.GeneratedEanPrefix, x.Quantity, x.DirectBillAmount, x.Status, x.CreatedUtc)).ToList();

        var digital = await storefrontRepo.GetDigitalSummaryAsync("kapson", ct);

        return new PortalWorkspaceSnapshotDto
        {
            PspdAllocations = pspd,
            MannequinApprovals = mannequins,
            StoreProjects = projects,
            ProcurementOrders = pos,
            ReplenishmentQueue = repl,
            FinanceVouchers = vouchers,
            Campaigns = campaigns,
            FixedAssets = assets,
            SecurityEvents = secEvents,
            RoutingTickets = tickets,
            StatutoryFilings = filings,
            QualityChecks = qc,
            OwnBrandBatches = batches,
            TotalOnlineOrders = digital.TotalOrders,
            TotalOnlineRevenue = digital.TotalRevenue,
            TotalPublishedBrands = digital.PublishedBrands,
            TotalActiveStores = digital.ActiveStores,
            DarkStoreCount = digital.DarkStores
        };
    }

    public async Task UpdateMannequinStatusAsync(long id, string status, CancellationToken ct = default)
    {
        var item = await db.MannequinApprovals.FindAsync([id], ct);
        if (item is null) return;
        item.Status = status;
        await db.SaveChangesAsync(ct);
    }

    public async Task AddOrUpdatePspdAsync(string storeCode, string storeName, string brandSlug, string brandName, string category, decimal floorSqFt, decimal dailyProfitInr, CancellationToken ct = default)
    {
        db.PspdAllocations.Add(new PspdAllocationEntity
        {
            StoreCode = storeCode, StoreName = storeName, BrandSlug = brandSlug, BrandName = brandName,
            Category = category, FloorSqFt = floorSqFt, DailyProfitInr = dailyProfitInr, UpdatedUtc = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task AdvanceStoreProjectStageAsync(long id, CancellationToken ct = default)
    {
        var prj = await db.StoreProjects.FindAsync([id], ct);
        if (prj is null) return;
        if (prj.Stage == "BD Research")
        {
            prj.Stage = "Projects";
            prj.OwnerTeam = "Projects & Director";
            prj.CompletionPercent = 55;
            prj.WeekNumber = 6;
            prj.NextCheckpoint = "Week 8: Civil, VM Layout & POS Setup";
            prj.DirectorApprovalStatus = "Approved for Projects";
        }
        else if (prj.Stage == "Projects")
        {
            prj.Stage = "Operations Handover";
            prj.OwnerTeam = "Store Operations";
            prj.CompletionPercent = 100;
            prj.WeekNumber = 12;
            prj.NextCheckpoint = "Live Store · Handover Complete (Photos & KPIs Carried Forward)";
            prj.DirectorApprovalStatus = "AI + Director Approved";
        }
        prj.UpdatedUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public async Task<ProcurementOrderDto?> ApproveProcurementGrnAsync(long id, CancellationToken ct = default)
    {
        var po = await db.ProcurementOrders.FindAsync([id], ct);
        if (po is null) return null;
        po.Status = "GRN Posted";
        var baseAmt = po.BasicRate * po.ReceivedQty;
        var bill = new BrandPurchaseBillVO(po.PoNumber, po.BrandName, po.OrderedQty, po.ReceivedQty, po.TolerancePercent, baseAmt);
        db.OutboxMessages.Add(new ErpOutboxMessageEntity
        {
            EventType = "PROC_GRN_POSTED",
            PayloadJson = $"{{\"po\":\"{po.PoNumber}\",\"lot\":\"{po.LotCode}\",\"qty\":{po.ReceivedQty}}}",
            CreatedUtc = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
        return new ProcurementOrderDto(
            po.Id, po.PoNumber, po.BrandSoNumber, po.BrandSlug, po.BrandName, po.StoreCode, po.StyleCode,
            po.OrderedQty, po.ReceivedQty, po.TolerancePercent, po.BasicRate, po.Mrp, po.LotCode, po.Status,
            bill.ExceedsTolerance, bill.AutoTcsAmountInr, po.CreatedUtc);
    }

    public async Task ExecuteReplenishmentActionAsync(long id, CancellationToken ct = default)
    {
        var rule = await db.ReplenishmentRules.FindAsync([id], ct);
        if (rule is null) return;
        rule.Status = "Executed";
        rule.CurrentStock = rule.MaxStock;
        await db.SaveChangesAsync(ct);
    }

    public async Task PostFinanceVoucherAsync(string voucherType, string accountHead, string counterparty, decimal baseAmount, bool applyAutoTcs, CancellationToken ct = default)
    {
        var tcs = applyAutoTcs ? Math.Round(baseAmount * 0.001m, 2) : 0m;
        db.FinanceVouchers.Add(new FinanceVoucherEntity
        {
            VoucherNumber = $"FIN-{DateTime.UtcNow:yyMMdd}-{Random.Shared.Next(100, 999)}",
            VoucherType = voucherType, AccountHead = accountHead, Counterparty = counterparty,
            FinancialYear = "FY2026-27", Currency = "INR",
            BaseAmount = baseAmount, TcsAmount = tcs, TotalAmount = baseAmount + tcs,
            Status = "Posted", PostedUtc = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task CreateCampaignAsync(string name, string classification, decimal discountPercent, string promoCode, string channel, CancellationToken ct = default)
    {
        db.Campaigns.Add(new CampaignSchemeEntity
        {
            CampaignCode = $"CMP-{DateTime.UtcNow:MMdd}-{Random.Shared.Next(10, 99)}",
            Name = name.Trim(), Classification = classification, DiscountPercent = discountPercent,
            PromoCode = promoCode.Trim().ToUpperInvariant(), Channel = channel,
            IsActive = true, ValidUntilUtc = DateTimeOffset.UtcNow.AddDays(30)
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task ToggleAssetMaintenanceAsync(long id, string nextStatus, CancellationToken ct = default)
    {
        var asset = await db.FixedAssets.FindAsync([id], ct);
        if (asset is null) return;
        asset.MaintenanceStatus = nextStatus;
        await db.SaveChangesAsync(ct);
    }

    public async Task CreateRoutedTicketAsync(string storeCode, string summary, string routedDepartment, string priority, CancellationToken ct = default)
    {
        db.RoutingTickets.Add(new DepartmentRoutingTicketEntity
        {
            TicketCode = $"REQ-{DateTime.UtcNow:MMdd}-{Random.Shared.Next(10, 99)}",
            RaisedByStore = storeCode, Summary = summary.Trim(),
            RoutedDepartment = routedDepartment, Priority = priority,
            Status = "Routed", CreatedUtc = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateFilingStatusAsync(long id, string status, CancellationToken ct = default)
    {
        var f = await db.StatutoryFilings.FindAsync([id], ct);
        if (f is null) return;
        f.Status = status;
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateQualityDecisionAsync(long id, string decision, CancellationToken ct = default)
    {
        var q = await db.QualityChecks.FindAsync([id], ct);
        if (q is null) return;
        q.Decision = decision;
        await db.SaveChangesAsync(ct);
    }

    public async Task<string> CreateOwnBrandBatchAsync(string brandName, string category, string manufacturerName, string skuSeries, string eanPrefix, int quantity, decimal directBillAmount, CancellationToken ct = default)
    {
        var batchCode = $"PRD-{DateTime.UtcNow:MMdd}-{Random.Shared.Next(100, 999)}";
        db.OwnBrandBatches.Add(new OwnBrandProductionBatchEntity
        {
            BatchCode = batchCode,
            BrandName = brandName, Category = category, ManufacturerName = manufacturerName,
            GeneratedSkuSeries = skuSeries, GeneratedEanPrefix = eanPrefix,
            Quantity = quantity, DirectBillAmount = directBillAmount,
            Status = "Auto EAN Generated · Direct Bill (No PO)", CreatedUtc = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
        return batchCode;
    }

    public async Task EnqueueOutboxJournalAsync(JournalBatchEnvelope envelope, CancellationToken ct = default)
    {
        db.OutboxMessages.Add(new ErpOutboxMessageEntity
        {
            EventType = RetailAccountingEventTypes.OutboxEnvelopeEventType,
            PayloadJson = JsonSerializer.Serialize(envelope),
            CreatedUtc = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<(long Id, string EventType, string PayloadJson)>> TakePendingOutboxAsync(int take = 25, CancellationToken ct = default)
    {
        var rows = await db.OutboxMessages.AsNoTracking()
            .Where(m => m.ProcessedUtc == null)
            .OrderBy(m => m.Id)
            .Take(Math.Clamp(take, 1, 100))
            .Select(m => new { m.Id, m.EventType, m.PayloadJson })
            .ToListAsync(ct);

        return rows.Select(r => (r.Id, r.EventType, r.PayloadJson)).ToList();
    }

    public async Task MarkOutboxProcessedAsync(long id, CancellationToken ct = default)
    {
        var msg = await db.OutboxMessages.FindAsync([id], ct);
        if (msg is null) return;
        msg.ProcessedUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public async Task<int> ProcessPendingOutboxAsync(CancellationToken ct = default)
    {
        var pending = await db.OutboxMessages.Where(m => m.ProcessedUtc == null).Take(25).ToListAsync(ct);
        if (pending.Count == 0) return 0;
        var now = DateTimeOffset.UtcNow;
        foreach (var msg in pending) msg.ProcessedUtc = now;
        await db.SaveChangesAsync(ct);
        return pending.Count;
    }
}
