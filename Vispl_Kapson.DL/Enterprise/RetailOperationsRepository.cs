using Microsoft.EntityFrameworkCore;
using Vispl_Kapson.Contracts.Enterprise;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.DL.Enterprise;

public sealed class RetailOperationsRepository(
    ErpDbContext db,
    IStorefrontAdminRepository storefrontAdmin) : IRetailOperationsRepository
{
    public async Task<PosCounterDashboardDto> GetPosCounterAsync(
        string storeCode, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var store = string.IsNullOrWhiteSpace(storeCode) ? "STR-CHD-02" : storeCode.Trim().ToUpperInvariant();

        var items = (await db.FinSysItems.AsNoTracking()
            .Where(i => i.TenantKey == tenant && i.IsActive)
            .ToListAsync(ct))
            .ToDictionary(i => i.SkuCode, StringComparer.OrdinalIgnoreCase);

        var openLots = await db.FinSysStockLots.AsNoTracking()
            .Where(l => l.TenantKey == tenant && l.LocationCode == store && l.OnHandQty > l.ReservedQty)
            .OrderBy(l => l.BillDate).ThenBy(l => l.Id)
            .ToListAsync(ct);

        var mrpCountsBySku = openLots
            .GroupBy(l => l.SkuCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Mrp).Distinct().Count(), StringComparer.OrdinalIgnoreCase);

        var lotOptions = openLots.Select(l =>
        {
            items.TryGetValue(l.SkuCode, out var item);
            var avail = Math.Max(0, l.OnHandQty - l.ReservedQty);
            var hasMultiMrp = mrpCountsBySku.TryGetValue(l.SkuCode, out var c) && c > 1;
            return new PosStoreLotOptionDto(
                l.Id, l.LotCode, l.SkuCode,
                item?.ItemName ?? l.SkuCode, l.BrandCode, item?.Classification ?? "Fashion",
                item?.Colour ?? "-", item?.Size ?? "-", item?.EanBarcode ?? string.Empty,
                avail, l.CostRate, l.Mrp, l.SellingPrice > 0 ? l.SellingPrice : l.Mrp,
                item?.GstRatePercent ?? 12m, l.BillDate, hasMultiMrp);
        }).ToList();

        var recentBills = await db.PosBills.AsNoTracking()
            .Where(b => b.TenantKey == tenant && b.StoreCode == store)
            .OrderByDescending(b => b.BilledUtc).ThenByDescending(b => b.Id)
            .Take(40)
            .Select(b => new PosBillSummaryDto(
                b.Id, b.BillNumber, b.StoreCode, b.CustomerName, b.CustomerPhone,
                b.TenderMode, b.PromoCode, b.TotalQty, b.GrossMrpTotal, b.DiscountTotal,
                b.TaxableValue, b.GstTotal, b.NetPayable, b.TotalFifoCogs,
                b.Status, b.CashierName, b.BilledUtc))
            .ToListAsync(ct);

        var todayIst = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5.5));
        var todayCompleted = recentBills
            .Where(b => b.Status == "Completed" && DateOnly.FromDateTime(b.BilledUtc.ToOffset(TimeSpan.FromHours(5.5)).DateTime) == todayIst)
            .ToList();

        var todaySales = todayCompleted.Sum(b => b.NetPayable);
        var todayBills = todayCompleted.Count;
        var todayUnits = todayCompleted.Sum(b => b.TotalQty);
        var atv = todayBills > 0 ? Math.Round(todaySales / todayBills, 0) : 0m;
        var todayTaxable = todayCompleted.Sum(b => b.TaxableValue);
        var todayCogs = todayCompleted.Sum(b => b.TotalFifoCogs);
        var marginPct = todayTaxable > 0 ? Math.Round(((todayTaxable - todayCogs) / todayTaxable) * 100m, 1) : 0m;

        return new PosCounterDashboardDto(store, lotOptions, recentBills, todaySales, todayBills, todayUnits, atv, marginPct);
    }

    public async Task<(bool Succeeded, string Message, PosBillSummaryDto? Bill)> PostPosBillAsync(
        PostPosBillRequest request, string cashierName, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var store = request.StoreCode.Trim().ToUpperInvariant();
        if (request.Lines is null || request.Lines.Count == 0)
            return (false, "Add at least one SKU to the POS bill.", null);

        var items = (await db.FinSysItems.AsNoTracking()
            .Where(i => i.TenantKey == tenant)
            .ToListAsync(ct))
            .ToDictionary(i => i.SkuCode, StringComparer.OrdinalIgnoreCase);

        var now = DateTimeOffset.UtcNow;
        var billNo = $"POS-{store.Split('-')[^1]}-{now:yyMMdd}-{Random.Shared.Next(1000, 9999)}";
        var billLines = new List<PosBillLineEntity>();
        var movements = new List<FinSysStockMovementEntity>();

        decimal grossMrpTotal = 0m;
        decimal lineDiscountTotal = 0m;
        decimal netBeforePromo = 0m;
        decimal totalFifoCogs = 0m;
        decimal gstTotal = 0m;
        decimal taxableTotal = 0m;
        int totalQty = 0;

        foreach (var line in request.Lines)
        {
            if (line.Quantity <= 0) return (false, "Quantity must be greater than zero.", null);
            var sku = line.SkuCode.Trim().ToUpperInvariant();
            if (!items.TryGetValue(sku, out var item))
                return (false, $"SKU '{sku}' not found in FinSys Item Master.", null);

            // Scope PM-04 discount guard at POS counter
            var maxCap = string.Equals(item.Classification, "Core", StringComparison.OrdinalIgnoreCase) ? 15m : 45m;
            if (line.LineDiscountPercent < 0 || line.LineDiscountPercent > maxCap)
                return (false, $"Discount blocked (Scope PM-04): {line.LineDiscountPercent:N1}% exceeds the {maxCap:N0}% cap for {item.Classification} item {sku}.", null);

            // Fetch store lots (prefer cashier's selected Dual-MRP lot first, then strictly FIFO oldest lot first!)
            var openLots = await db.FinSysStockLots
                .Where(l => l.TenantKey == tenant && l.LocationCode == store && l.SkuCode == sku && l.OnHandQty > l.ReservedQty)
                .OrderBy(l => l.BillDate).ThenBy(l => l.CreatedUtc).ThenBy(l => l.Id)
                .ToListAsync(ct);

            if (line.PreferredLotId.HasValue)
            {
                var preferred = openLots.FirstOrDefault(l => l.Id == line.PreferredLotId.Value);
                if (preferred is not null)
                {
                    openLots.Remove(preferred);
                    openLots.Insert(0, preferred);
                }
            }

            var avail = openLots.Sum(l => l.OnHandQty - l.ReservedQty);
            if (avail < line.Quantity)
                return (false, $"Insufficient FIFO stock at {store} for {sku}. Available: {avail}, Requested: {line.Quantity}.", null);

            var remaining = line.Quantity;
            foreach (var lot in openLots)
            {
                if (remaining <= 0) break;
                var free = lot.OnHandQty - lot.ReservedQty;
                if (free <= 0) continue;

                var take = Math.Min(remaining, free);
                lot.OnHandQty -= take;
                if (lot.OnHandQty <= 0) lot.Status = "Exhausted";

                var unitMrp = lot.Mrp;
                var unitDisc = Math.Round(unitMrp * (line.LineDiscountPercent / 100m), 2);
                var unitNet = Math.Max(0m, unitMrp - unitDisc);
                var lineGross = Math.Round(unitMrp * take, 2);
                var lineDisc = Math.Round(unitDisc * take, 2);
                var lineNet = Math.Round(unitNet * take, 2);
                var lineCogs = Math.Round(lot.CostRate * take, 2);

                grossMrpTotal += lineGross;
                lineDiscountTotal += lineDisc;
                netBeforePromo += lineNet;
                totalFifoCogs += lineCogs;
                totalQty += take;

                billLines.Add(new PosBillLineEntity
                {
                    SkuCode = sku,
                    ItemName = item.ItemName,
                    LotCode = lot.LotCode,
                    Quantity = take,
                    UnitMrp = unitMrp,
                    UnitSellingPrice = unitNet,
                    UnitFifoCost = lot.CostRate,
                    DiscountAmount = lineDisc,
                    GstRatePercent = item.GstRatePercent,
                    LineNetAmount = lineNet
                });

                movements.Add(new FinSysStockMovementEntity
                {
                    TenantKey = tenant,
                    DocumentNo = billNo,
                    MovementType = "PosSale",
                    LocationCode = store,
                    SkuCode = sku,
                    LotCode = lot.LotCode,
                    QuantityDelta = -take,
                    UnitCost = lot.CostRate,
                    Mrp = unitMrp,
                    ReferenceNo = billNo,
                    Remarks = $"Touch POS sale ({request.TenderMode})",
                    CreatedBy = string.IsNullOrWhiteSpace(cashierName) ? "POS Cashier" : cashierName.Trim(),
                    CreatedUtc = now
                });

                remaining -= take;
            }
        }

        // Optional CRM Promo Code resolution
        decimal promoDiscount = 0m;
        if (!string.IsNullOrWhiteSpace(request.PromoCode))
        {
            var promo = await storefrontAdmin.ResolvePromoDiscountAsync(request.PromoCode, netBeforePromo, ct);
            if (!promo.Matched)
                return (false, $"Promo code '{request.PromoCode}' is invalid or expired.", null);
            promoDiscount = promo.DiscountAmount;
        }

        var totalDiscount = Math.Round(lineDiscountTotal + promoDiscount, 2);
        var netPayable = Math.Max(0m, Math.Round(netBeforePromo - promoDiscount, 2));

        // Tax-inclusive Indian retail MRP GST split (average weighted by line GST rate)
        foreach (var bl in billLines)
        {
            var share = netBeforePromo > 0 ? bl.LineNetAmount / netBeforePromo : 0m;
            var adjustedNet = Math.Round(netPayable * share, 2);
            var taxable = Math.Round(adjustedNet / (1m + (bl.GstRatePercent / 100m)), 2);
            var gst = adjustedNet - taxable;
            taxableTotal += taxable;
            gstTotal += gst;
        }

        // Adjust rounding cent so Taxable + GST == NetPayable exactly
        var roundingDiff = netPayable - (taxableTotal + gstTotal);
        taxableTotal += roundingDiff;

        var bill = new PosBillEntity
        {
            TenantKey = tenant,
            BillNumber = billNo,
            StoreCode = store,
            CustomerName = string.IsNullOrWhiteSpace(request.CustomerName) ? "Walk-in Customer" : request.CustomerName.Trim(),
            CustomerPhone = request.CustomerPhone?.Trim() ?? string.Empty,
            TenderMode = string.IsNullOrWhiteSpace(request.TenderMode) ? "UPI" : request.TenderMode.Trim(),
            PromoCode = string.IsNullOrWhiteSpace(request.PromoCode) ? null : request.PromoCode.Trim().ToUpperInvariant(),
            TotalQty = totalQty,
            GrossMrpTotal = grossMrpTotal,
            DiscountTotal = totalDiscount,
            TaxableValue = taxableTotal,
            GstTotal = gstTotal,
            NetPayable = netPayable,
            TotalFifoCogs = totalFifoCogs,
            Status = "Completed",
            CashierName = string.IsNullOrWhiteSpace(cashierName) ? "POS Cashier" : cashierName.Trim(),
            BilledUtc = now,
            Lines = billLines
        };

        db.PosBills.Add(bill);
        db.FinSysStockMovements.AddRange(movements);

        // Post balanced double-entry POS sale & FIFO COGS journal straight to VISPL FinSys GL!
        var totalDrCr = netPayable + totalFifoCogs;
        var batch = new FinSysJournalBatchEntity
        {
            TenantKey = tenant,
            IdempotencyKey = $"POS-{billNo}",
            SourceSystem = "POS",
            EventType = "POS_SALE",
            CompanyCode = "KAPSON-RETAIL",
            FinancialYear = "FY2026-27",
            PostingDate = DateOnly.FromDateTime(now.ToOffset(TimeSpan.FromHours(5.5)).DateTime),
            CurrencyCode = "INR",
            SourceReferenceNo = billNo,
            FinSysVoucherNumber = $"FIN-{billNo}",
            TotalDebit = totalDrCr,
            TotalCredit = totalDrCr,
            LineCount = 5,
            Status = "Posted",
            ApprovedBy = bill.CashierName,
            ApprovedUtc = now,
            ProcessedUtc = now
        };
        db.FinSysJournalInbox.Add(batch);
        await db.SaveChangesAsync(ct);

        db.FinSysJournalLines.AddRange(
            new FinSysJournalLineEntity { BatchId = batch.Id, NaturalAccountKey = "CASH_POS_CLEARING", GlAccountCode = "1020", GlAccountName = "Store POS Tender Clearing (Cash/Card/UPI)", Direction = "Debit", Amount = netPayable, StoreOrLocationCode = store, Narration = $"POS {billNo} ({bill.TenderMode})" },
            new FinSysJournalLineEntity { BatchId = batch.Id, NaturalAccountKey = "REV_RETAIL_POS_SALES", GlAccountCode = "4010", GlAccountName = "Retail Counter Sales (Store POS)", Direction = "Credit", Amount = taxableTotal, StoreOrLocationCode = store, Narration = $"POS {billNo} taxable sales" },
            new FinSysJournalLineEntity { BatchId = batch.Id, NaturalAccountKey = "TAX_OUTPUT_GST", GlAccountCode = "2130", GlAccountName = "Output GST Payable (CGST/SGST/IGST)", Direction = "Credit", Amount = gstTotal, StoreOrLocationCode = store, Narration = $"POS {billNo} GST" },
            new FinSysJournalLineEntity { BatchId = batch.Id, NaturalAccountKey = "EXP_COGS_FIFO", GlAccountCode = "5010", GlAccountName = "Cost of Goods Sold — FIFO Lot Valuation", Direction = "Debit", Amount = totalFifoCogs, StoreOrLocationCode = store, Narration = $"POS {billNo} FIFO COGS" },
            new FinSysJournalLineEntity { BatchId = batch.Id, NaturalAccountKey = "INV_MERCHANDISE_FIFO", GlAccountCode = "1310", GlAccountName = "Merchandise Inventory — Retail FIFO", Direction = "Credit", Amount = totalFifoCogs, StoreOrLocationCode = store, Narration = $"POS {billNo} FIFO stock deduction" }
        );

        await db.SaveChangesAsync(ct);

        var summary = new PosBillSummaryDto(
            bill.Id, bill.BillNumber, bill.StoreCode, bill.CustomerName, bill.CustomerPhone,
            bill.TenderMode, bill.PromoCode, bill.TotalQty, bill.GrossMrpTotal, bill.DiscountTotal,
            bill.TaxableValue, bill.GstTotal, bill.NetPayable, bill.TotalFifoCogs,
            bill.Status, bill.CashierName, bill.BilledUtc);
        return (true, $"Bill {bill.BillNumber} completed (₹{bill.NetPayable:N2} · {bill.TenderMode}) — FIFO stock & FinSys GL posted.", summary);
    }

    public async Task<(bool Succeeded, string Message)> ReturnPosBillAsync(
        long billId, string actorName, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var bill = await db.PosBills.Include(b => b.Lines).FirstOrDefaultAsync(b => b.Id == billId && b.TenantKey == tenant, ct);
        if (bill is null) return (false, "POS bill not found.");
        if (bill.Status == "Returned") return (false, $"Bill {bill.BillNumber} is already returned.");

        var now = DateTimeOffset.UtcNow;
        var retDoc = $"RET-{bill.BillNumber}";

        foreach (var line in bill.Lines)
        {
            var lot = await db.FinSysStockLots.FirstOrDefaultAsync(
                l => l.TenantKey == tenant && l.LocationCode == bill.StoreCode && l.LotCode == line.LotCode, ct);
            if (lot is not null)
            {
                lot.OnHandQty += line.Quantity;
                lot.Status = "Open";
            }

            db.FinSysStockMovements.Add(new FinSysStockMovementEntity
            {
                TenantKey = tenant,
                DocumentNo = retDoc,
                MovementType = "PosReturn",
                LocationCode = bill.StoreCode,
                SkuCode = line.SkuCode,
                LotCode = line.LotCode,
                QuantityDelta = line.Quantity,
                UnitCost = line.UnitFifoCost,
                Mrp = line.UnitMrp,
                ReferenceNo = bill.BillNumber,
                Remarks = "POS bill return — stock restored to original FIFO lot",
                CreatedBy = actorName,
                CreatedUtc = now
            });
        }

        bill.Status = "Returned";

        var totalDrCr = bill.NetPayable + bill.TotalFifoCogs;
        var revBatch = new FinSysJournalBatchEntity
        {
            TenantKey = tenant,
            IdempotencyKey = $"POS-RET-{bill.BillNumber}",
            SourceSystem = "POS",
            EventType = "POS_RETURN",
            CompanyCode = "KAPSON-RETAIL",
            FinancialYear = "FY2026-27",
            PostingDate = DateOnly.FromDateTime(now.ToOffset(TimeSpan.FromHours(5.5)).DateTime),
            CurrencyCode = "INR",
            SourceReferenceNo = retDoc,
            FinSysVoucherNumber = $"FIN-{retDoc}",
            TotalDebit = totalDrCr,
            TotalCredit = totalDrCr,
            LineCount = 5,
            Status = "Posted",
            ApprovedBy = actorName,
            ApprovedUtc = now,
            ProcessedUtc = now
        };
        db.FinSysJournalInbox.Add(revBatch);
        await db.SaveChangesAsync(ct);

        db.FinSysJournalLines.AddRange(
            new FinSysJournalLineEntity { BatchId = revBatch.Id, NaturalAccountKey = "REV_RETAIL_POS_SALES", GlAccountCode = "4010", GlAccountName = "Retail Counter Sales (Store POS)", Direction = "Debit", Amount = bill.TaxableValue, StoreOrLocationCode = bill.StoreCode, Narration = $"Return {bill.BillNumber}" },
            new FinSysJournalLineEntity { BatchId = revBatch.Id, NaturalAccountKey = "TAX_OUTPUT_GST", GlAccountCode = "2130", GlAccountName = "Output GST Payable (CGST/SGST/IGST)", Direction = "Debit", Amount = bill.GstTotal, StoreOrLocationCode = bill.StoreCode, Narration = $"Return GST {bill.BillNumber}" },
            new FinSysJournalLineEntity { BatchId = revBatch.Id, NaturalAccountKey = "CASH_POS_CLEARING", GlAccountCode = "1020", GlAccountName = "Store POS Tender Clearing (Cash/Card/UPI)", Direction = "Credit", Amount = bill.NetPayable, StoreOrLocationCode = bill.StoreCode, Narration = $"Refund {bill.BillNumber}" },
            new FinSysJournalLineEntity { BatchId = revBatch.Id, NaturalAccountKey = "INV_MERCHANDISE_FIFO", GlAccountCode = "1310", GlAccountName = "Merchandise Inventory — Retail FIFO", Direction = "Debit", Amount = bill.TotalFifoCogs, StoreOrLocationCode = bill.StoreCode, Narration = $"Restore FIFO stock {bill.BillNumber}" },
            new FinSysJournalLineEntity { BatchId = revBatch.Id, NaturalAccountKey = "EXP_COGS_FIFO", GlAccountCode = "5010", GlAccountName = "Cost of Goods Sold — FIFO Lot Valuation", Direction = "Credit", Amount = bill.TotalFifoCogs, StoreOrLocationCode = bill.StoreCode, Narration = $"Reverse COGS {bill.BillNumber}" }
        );

        await db.SaveChangesAsync(ct);
        return (true, $"Bill {bill.BillNumber} returned: stock restored to original FIFO lot(s) and reversing GL journal posted.");
    }

    public async Task<ReplenishmentDashboardDto> GetReplenishmentDashboardAsync(
        string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5.5));

        var locations = await db.FinSysLocations.AsNoTracking()
            .Where(l => l.TenantKey == tenant && l.IsActive)
            .ToListAsync(ct);
        var warehouseCodes = locations.Where(l => l.LocationType == "Warehouse").Select(l => l.LocationCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var primaryWh = locations.FirstOrDefault(l => l.LocationType == "Warehouse")?.LocationCode ?? "WH-MOH-01";
        var stores = locations.Where(l => l.LocationType != "Warehouse").ToList();

        var items = await db.FinSysItems.AsNoTracking()
            .Where(i => i.TenantKey == tenant && i.IsActive)
            .ToListAsync(ct);

        var lots = await db.FinSysStockLots.AsNoTracking()
            .Where(l => l.TenantKey == tenant && l.OnHandQty > 0)
            .ToListAsync(ct);

        var recs = new List<ReplenishmentRecommendationDto>();
        var idx = 1;

        foreach (var item in items)
        {
            var skuLots = lots.Where(l => string.Equals(l.SkuCode, item.SkuCode, StringComparison.OrdinalIgnoreCase)).ToList();
            var whStock = skuLots.Where(l => warehouseCodes.Contains(l.LocationCode)).Sum(l => l.OnHandQty - l.ReservedQty);

            // 1. Check ageing > 45 days at any retail store -> IST rebalance to highest-need store
            foreach (var store in stores)
            {
                var stLots = skuLots.Where(l => string.Equals(l.LocationCode, store.LocationCode, StringComparison.OrdinalIgnoreCase)).ToList();
                var stQty = stLots.Sum(l => l.OnHandQty - l.ReservedQty);
                var maxAge = stLots.Select(l => Math.Max(0, today.DayNumber - l.BillDate.DayNumber)).DefaultIfEmpty(0).Max();

                if (stQty > 0 && maxAge > 45)
                {
                    var targetStore = stores.FirstOrDefault(s => !string.Equals(s.LocationCode, store.LocationCode, StringComparison.OrdinalIgnoreCase))?.LocationCode ?? "STR-CHD-02";
                    recs.Add(new ReplenishmentRecommendationDto(
                        $"REP-{idx++:D3}", "IST_AGEING_REBALANCE", "High", item.BrandCode, item.SkuCode, item.ItemName,
                        item.Classification, store.LocationCode, targetStore,
                        stQty, item.ReorderLevel, item.MaxStock, Math.Min(stQty, Math.Max(2, stQty / 2)), maxAge,
                        $"Stock aged {maxAge} days (>45d §8.3 IST rule) at {store.LocationCode} — rebalance to {targetStore}."));
                }
                else if (stQty <= item.ReorderLevel && stLots.Count > 0)
                {
                    var needed = Math.Max(item.Moq, item.MaxStock - stQty);
                    if (whStock >= 4)
                    {
                        var moveQty = Math.Min(needed, whStock);
                        recs.Add(new ReplenishmentRecommendationDto(
                            $"REP-{idx++:D3}", "WH_TO_STORE_TRANSFER", stQty == 0 ? "High" : "Medium", item.BrandCode, item.SkuCode, item.ItemName,
                            item.Classification, primaryWh, store.LocationCode,
                            stQty, item.ReorderLevel, item.MaxStock, moveQty, maxAge,
                            $"Store at {stQty} pcs (≤ reorder {item.ReorderLevel}); {primaryWh} holds {whStock} pcs surplus."));
                    }
                    else
                    {
                        recs.Add(new ReplenishmentRecommendationDto(
                            $"REP-{idx++:D3}", "NEW_BRAND_PO", "High", item.BrandCode, item.SkuCode, item.ItemName,
                            item.Classification, item.BrandCode, store.LocationCode,
                            stQty, item.ReorderLevel, item.MaxStock, Math.Max(item.Moq, needed), maxAge,
                            $"Store at {stQty} pcs and {primaryWh} has only {whStock} pcs — raise Brand PO (MOQ {item.Moq})."));
                    }
                }
            }
        }

        return new ReplenishmentDashboardDto(
            recs,
            recs.Count(r => r.ActionType == "WH_TO_STORE_TRANSFER"),
            recs.Count(r => r.ActionType == "IST_AGEING_REBALANCE"),
            recs.Count(r => r.ActionType == "NEW_BRAND_PO"),
            recs.Sum(r => r.RecommendedQty));
    }

    public async Task<(bool Succeeded, string Message)> ExecuteReplenishmentPoAsync(
        string brandCode, string storeCode, string skuCode, int quantity, string actorName, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var item = await db.FinSysItems.AsNoTracking().FirstOrDefaultAsync(i => i.TenantKey == tenant && i.SkuCode == skuCode, ct);
        var brand = await db.Brands.AsNoTracking().FirstOrDefaultAsync(b => b.TenantKey == tenant && b.BrandCode == brandCode, ct);
        if (item is null) return (false, $"SKU '{skuCode}' not found.");

        var now = DateTimeOffset.UtcNow;
        var poNo = $"PO-2026-{brandCode.Split('-')[0]}-{Random.Shared.Next(100, 999)}";
        db.ProcurementOrders.Add(new ProcurementOrderEntity
        {
            PoNumber = poNo,
            BrandSlug = brandCode.ToLowerInvariant(),
            BrandName = brand?.BrandName ?? brandCode,
            StoreCode = storeCode.ToUpperInvariant(),
            StyleCode = item.StyleCode,
            OrderedQty = Math.Max(item.Moq, quantity),
            ReceivedQty = 0,
            TolerancePercent = 12m,
            BasicRate = item.BasicRate,
            Mrp = item.Mrp,
            LotCode = $"LOT-PEND-{Random.Shared.Next(100, 999)}",
            Status = "PO Released",
            CreatedUtc = now
        });
        await db.SaveChangesAsync(ct);
        return (true, $"Replenishment PO {poNo} released to {brand?.BrandName ?? brandCode} for {Math.Max(item.Moq, quantity)} pcs of {skuCode} ({storeCode}).");
    }

    public async Task<VendorB2bDashboardDto> GetVendorDashboardAsync(
        string? brandFilter = null, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var cleanFilter = string.IsNullOrWhiteSpace(brandFilter) || brandFilter == "*" ? string.Empty : brandFilter.Trim();

        var brands = await db.Brands.AsNoTracking().Where(b => b.TenantKey == tenant).ToListAsync(ct);
        var matchedBrandCodes = string.IsNullOrWhiteSpace(cleanFilter)
            ? brands.Select(b => b.BrandCode).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : brands.Where(b =>
                b.BrandCode.Contains(cleanFilter, StringComparison.OrdinalIgnoreCase) ||
                b.BrandName.Contains(cleanFilter.Replace('-', ' '), StringComparison.OrdinalIgnoreCase))
                .Select(b => b.BrandCode)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var pos = await db.ProcurementOrders.AsNoTracking()
            .OrderByDescending(p => p.CreatedUtc)
            .ToListAsync(ct);

        var vendorPos = pos
            .Where(p => string.IsNullOrWhiteSpace(cleanFilter) ||
                p.BrandSlug.Contains(cleanFilter, StringComparison.OrdinalIgnoreCase) ||
                p.BrandName.Contains(cleanFilter.Replace('-', ' '), StringComparison.OrdinalIgnoreCase))
            .Select(p => new VendorPoRowDto(
                p.Id, p.PoNumber, p.BrandSlug.ToUpperInvariant(), p.BrandName, p.StoreCode,
                p.StyleCode, p.OrderedQty, p.ReceivedQty, p.BasicRate, p.Mrp, p.Status, p.BrandSoNumber, p.CreatedUtc))
            .ToList();

        var items = await db.FinSysItems.AsNoTracking()
            .Where(i => i.TenantKey == tenant && matchedBrandCodes.Contains(i.BrandCode))
            .ToListAsync(ct);

        var lots = await db.FinSysStockLots.AsNoTracking()
            .Where(l => l.TenantKey == tenant && matchedBrandCodes.Contains(l.BrandCode))
            .ToListAsync(ct);

        var sellThrough = items.Select(i =>
        {
            var skuLots = lots.Where(l => string.Equals(l.SkuCode, i.SkuCode, StringComparison.OrdinalIgnoreCase)).ToList();
            var received = skuLots.Sum(l => l.ReceivedQty);
            var onHand = skuLots.Sum(l => l.OnHandQty);
            var sold = Math.Max(0, received - onHand);
            var stPct = received > 0 ? Math.Round((sold / (decimal)received) * 100m, 1) : 0m;
            var valCost = skuLots.Sum(l => l.OnHandQty * l.CostRate);
            var activeStores = skuLots.Where(l => l.OnHandQty > 0).Select(l => l.LocationCode).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            return new VendorBrandSellThroughRowDto(
                i.BrandCode, i.SkuCode, i.ItemName, i.Category, i.Classification,
                received, onHand, sold, stPct, Math.Round(valCost, 2), activeStores);
        }).OrderByDescending(x => x.SellThroughPercent).ToList();

        var avgSt = sellThrough.Count > 0 ? Math.Round(sellThrough.Average(x => x.SellThroughPercent), 1) : 0m;
        return new VendorB2bDashboardDto(
            string.IsNullOrWhiteSpace(cleanFilter) ? "All Brands" : cleanFilter,
            vendorPos,
            sellThrough,
            vendorPos.Count(p => p.Status != "GRN Posted"),
            vendorPos.Count(p => string.IsNullOrWhiteSpace(p.BrandSoNumber)),
            avgSt,
            sellThrough.Sum(x => x.StockValueAtCost));
    }

    public async Task<(bool Succeeded, string Message)> AcknowledgeVendorPoAsync(
        long poId, string brandSoNumber, string actorName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(brandSoNumber))
            return (false, "Brand SO / ASN Dispatch Reference is required.");

        var po = await db.ProcurementOrders.FirstOrDefaultAsync(p => p.Id == poId, ct);
        if (po is null) return (false, "Purchase Order not found.");

        po.BrandSoNumber = brandSoNumber.Trim().ToUpperInvariant();
        if (po.Status == "PO Released") po.Status = "SO Extracted";
        await db.SaveChangesAsync(ct);
        return (true, $"PO {po.PoNumber} acknowledged with Brand SO / ASN '{po.BrandSoNumber}' by {actorName}.");
    }

    private static string NormalizeTenant(string tenantKey) =>
        string.IsNullOrWhiteSpace(tenantKey) ? "kapson" : tenantKey.Trim().ToLowerInvariant();
}
