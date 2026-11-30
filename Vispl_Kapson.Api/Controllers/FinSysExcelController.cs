using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Identity.Shared;

namespace Vispl_Kapson.Api.Controllers;

[ApiController]
[Route("api/erp/finsys")]
[Authorize(Policy = PlatformPolicies.EnterpriseActive)]
public sealed class FinSysExcelController(
    IFinSysCoreManager finSysCore,
    IStorefrontAdminManager storefrontAdmin,
    IFinSysReportsManager finSysReports,
    IRetailOperationsManager retailOps,
    IExcelWorkbookService excel) : ControllerBase
{
    [HttpGet("export/{reportKey}")]
    public async Task<IActionResult> ExportAsync(
        string reportKey,
        [FromQuery] string format = "xlsx",
        [FromQuery] string? location = null,
        [FromQuery] string? brand = null,
        CancellationToken ct = default)
    {
        var tenant = User.FindFirst("tenant_key")?.Value ?? "kapson";
        var actor = User.FindFirst("display_name")?.Value ?? User.Identity?.Name ?? "Enterprise User";

        if (reportKey is "pos-sales" or "replenishment" or "vendor-sellthrough")
        {
            ExcelSheetRequest opsSheet;
            if (reportKey == "pos-sales")
            {
                var store = string.IsNullOrWhiteSpace(location) ? "STR-CHD-02" : location.Trim().ToUpperInvariant();
                var pos = await retailOps.GetPosCounterAsync(store, tenant, ct);
                opsSheet = new ExcelSheetRequest(
                    "POS Z-Report", $"Store Touch POS Sales Register — {store}", actor,
                    [new("Bill No"), new("Time"), new("Customer"), new("Tender"), new("Qty", true), new("MRP Gross", true, true), new("Discount", true, true), new("Taxable", true, true), new("GST", true, true), new("Net Paid", true, true), new("FIFO COGS", true, true), new("Status")],
                    pos.RecentBills.Select(b => (IReadOnlyList<object?>)[b.BillNumber, b.BilledUtc, b.CustomerName, b.TenderMode, b.TotalQty, b.GrossMrpTotal, b.DiscountTotal, b.TaxableValue, b.GstTotal, b.NetPayable, b.TotalFifoCogs, b.Status]).ToList(),
                    IncludeTotalsRow: true);
            }
            else if (reportKey == "replenishment")
            {
                var rep = await retailOps.GetReplenishmentDashboardAsync(tenant, ct);
                opsSheet = new ExcelSheetRequest(
                    "Replenishment & IST", "Scope §8.3 Replenishment & IST Recommendations (RP-03)", actor,
                    [new("ID"), new("Action"), new("Priority"), new("Brand"), new("SKU"), new("Item Name"), new("From"), new("To"), new("Current", true), new("Reorder", true), new("Rec Qty", true), new("Age (d)", true), new("Reason")],
                    rep.Recommendations.Select(r => (IReadOnlyList<object?>)[r.RecommendationId, r.ActionType, r.Priority, r.BrandCode, r.SkuCode, r.ItemName, r.FromLocationCode, r.ToLocationCode, r.CurrentStockAtTarget, r.ReorderLevel, r.RecommendedQty, r.MaxAgeingDays, r.Reason]).ToList(),
                    IncludeTotalsRow: true);
            }
            else
            {
                var vnd = await retailOps.GetVendorDashboardAsync(brand, tenant, ct);
                opsSheet = new ExcelSheetRequest(
                    "Brand Sell-Through", $"Vendor Brand Sell-Through & Stock Ranking (RP-06) — {vnd.BrandFilter}", actor,
                    [new("Brand"), new("SKU"), new("Item Name"), new("Category"), new("Class"), new("Received", true), new("Sold", true), new("On Hand", true), new("Sell-Through %", true), new("Stock Value", true, true), new("Stores", true)],
                    vnd.SellThrough.Select(s => (IReadOnlyList<object?>)[s.BrandCode, s.SkuCode, s.ItemName, s.Category, s.Classification, s.TotalReceivedQty, s.SoldUnits, s.CurrentOnHandQty, s.SellThroughPercent, s.StockValueAtCost, s.ActiveStoreCount]).ToList(),
                    IncludeTotalsRow: true);
            }

            var opsCsv = string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase);
            var opsBytes = opsCsv ? excel.BuildCsv(opsSheet) : excel.BuildXlsx(opsSheet);
            return File(opsBytes, opsCsv ? "text/csv; charset=utf-8" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"kapsons-{reportKey}-{DateTime.UtcNow:yyyyMMdd}.{(opsCsv ? "csv" : "xlsx")}");
        }

        if (reportKey is "trial-balance" or "profit-and-loss" or "balance-sheet" or "tcs-register")
        {
            var pack = await finSysReports.GetFinancialPackAsync(tenant, "FY2026-27", ct);
            ExcelSheetRequest finSheet = reportKey switch
            {
                "trial-balance" => new ExcelSheetRequest(
                    "Trial Balance", "VISPL FinSys — Trial Balance (FY 2026-27)", actor,
                    [new("Code"), new("Account Name"), new("Type"), new("Group"), new("Total Debit", true, true), new("Total Credit", true, true), new("Closing Debit", true, true), new("Closing Credit", true, true)],
                    pack.TrialBalance.Select(r => (IReadOnlyList<object?>)[r.AccountCode, r.AccountName, r.AccountType, r.AccountGroup, r.TotalDebit, r.TotalCredit, r.ClosingDebit, r.ClosingCredit]).ToList(),
                    IncludeTotalsRow: true),
                "profit-and-loss" => new ExcelSheetRequest(
                    "Profit and Loss", "VISPL FinSys — Statement of Profit & Loss (FY 2026-27)", actor,
                    [new("Section"), new("Account Code"), new("Account Name"), new("Group"), new("Amount (INR)", true, true)],
                    pack.ProfitAndLoss.Select(r => (IReadOnlyList<object?>)[r.Section, r.AccountCode, r.AccountName, r.AccountGroup, r.Amount]).ToList(),
                    IncludeTotalsRow: false),
                "balance-sheet" => new ExcelSheetRequest(
                    "Balance Sheet", "VISPL FinSys — Balance Sheet (FY 2026-27)", actor,
                    [new("Section"), new("Account Code"), new("Account Name"), new("Group"), new("Balance (INR)", true, true)],
                    pack.BalanceSheet.Select(r => (IReadOnlyList<object?>)[r.Section, r.AccountCode, r.AccountName, r.AccountGroup, r.Amount]).ToList(),
                    IncludeTotalsRow: false),
                _ => new ExcelSheetRequest(
                    "TCS Register", "VISPL FinSys — Sec 206C(1H) 0.1% TCS Register", actor,
                    [new("Voucher No"), new("Date"), new("Counterparty"), new("Account Head"), new("Base Amount", true, true), new("TCS %", true), new("TCS Amount", true, true), new("Total Amount", true, true), new("Status")],
                    pack.TcsRegister.Select(r => (IReadOnlyList<object?>)[r.VoucherNumber, r.PostedUtc, r.Counterparty, r.AccountHead, r.BaseAmount, r.TcsRatePercent, r.TcsAmount, r.TotalAmount, r.Status]).ToList(),
                    IncludeTotalsRow: true)
            };

            var finCsv = string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase);
            var finBytes = finCsv ? excel.BuildCsv(finSheet) : excel.BuildXlsx(finSheet);
            return File(finBytes, finCsv ? "text/csv; charset=utf-8" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"kapsons-finsys-{reportKey}-{DateTime.UtcNow:yyyyMMdd}.{(finCsv ? "csv" : "xlsx")}");
        }

        if (reportKey.StartsWith("storefront-", StringComparison.OrdinalIgnoreCase))
        {
            var ecom = await storefrontAdmin.GetDashboardAsync(tenant, ct);
            ExcelSheetRequest ecomSheet = reportKey.Trim().ToLowerInvariant() switch
            {
                "storefront-channels" => new ExcelSheetRequest(
                    "Store Online Visibility", "kapson.com Admin — Store Visibility & KAPSONS NOW Config", actor,
                    [new("Location Code"), new("Store Name"), new("Type"), new("City"), new("ERP Active"), new("Show On Website"), new("Click & Collect"), new("KAPSONS NOW"), new("Pincodes"), new("Cutoff")],
                    ecom.StoreChannels.Select(s => (IReadOnlyList<object?>)[s.LocationCode, s.LocationName, s.LocationType, s.City, s.ErpIsActive ? "Yes" : "No", s.ShowOnWebsite ? "Yes" : "No", s.AllowClickAndCollect ? "Yes" : "No", s.AllowKapsonsNow ? "Yes" : "No", s.ServiceablePincodes, s.CutoffTime]).ToList()),
                "storefront-matrix" => new ExcelSheetRequest(
                    "Store x Brand Matrix", "kapson.com Admin — Store × Brand Publishing Matrix", actor,
                    [new("Location Code"), new("Brand Code"), new("Brand Name"), new("Visible Online"), new("In-Stock SKUs", true), new("On-Hand Units", true)],
                    ecom.StoreBrandMatrix.Select(m => (IReadOnlyList<object?>)[m.LocationCode, m.BrandCode, m.BrandName, m.IsEnabledOnline ? "Yes" : "No", m.LiveInStockSkuCount, m.TotalOnHandUnits]).ToList()),
                "storefront-pricing" => new ExcelSheetRequest(
                    "Online Pricing Rules", "kapson.com Admin — Online & KAPSONS NOW Price Rules", actor,
                    [new("SKU Code"), new("Item Name"), new("Brand"), new("Class"), new("Scope / Store"), new("FinSys MRP", true, true), new("Online Price", true, true), new("Discount %", true), new("Effective From"), new("Effective To"), new("Active")],
                    ecom.PriceRules.Select(p => (IReadOnlyList<object?>)[p.SkuCode, p.ItemName, p.BrandCode, p.Classification, string.IsNullOrWhiteSpace(p.LocationCode) ? "Chain-Wide" : p.LocationCode, p.FinSysMrp, p.OnlineSellingPrice, p.DiscountPercent, p.EffectiveFrom, p.EffectiveTo, p.IsActive ? "Yes" : "No"]).ToList()),
                _ => new ExcelSheetRequest(
                    "Per-Store Online Stock", "kapson.com Admin — Per-Store Item Availability & Safety Buffers", actor,
                    [new("Location"), new("SKU"), new("Item Name"), new("Brand"), new("Class"), new("On Hand", true), new("Reserved", true), new("Safety Buffer", true), new("Online Qty", true), new("MRP", true, true), new("Effective Online Price", true, true), new("Price Source")],
                    ecom.StoreSkuAvailability.Select(a => (IReadOnlyList<object?>)[a.LocationCode, a.SkuCode, a.ItemName, a.BrandCode, a.Classification, a.FinSysOnHandQty, a.FinSysReservedQty, a.SafetyBufferQty, a.ComputedOnlineQty, a.FinSysMrp, a.EffectiveOnlinePrice, a.PriceSource]).ToList(),
                    IncludeTotalsRow: true)
            };

            var ecomCsv = string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase);
            var ecomBytes = ecomCsv ? excel.BuildCsv(ecomSheet) : excel.BuildXlsx(ecomSheet);
            return File(ecomBytes, ecomCsv ? "text/csv; charset=utf-8" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"kapsons-{reportKey.ToLowerInvariant()}-{DateTime.UtcNow:yyyyMMdd}.{(ecomCsv ? "csv" : "xlsx")}");
        }

        var data = await finSysCore.GetDashboardAsync(tenant, ct);

        ExcelSheetRequest sheet = reportKey.Trim().ToLowerInvariant() switch
        {
            "items" => new ExcelSheetRequest(
                "Item Master",
                "VISPL FinSys — Item Master & Live FIFO Stock",
                actor,
                [
                    new("Product No", IsNumeric: true), new("Style Code"), new("SKU Code"), new("Item Name"),
                    new("Brand"), new("Sub-Brand"), new("Category"), new("Core/Fashion"), new("Grade"),
                    new("Season"), new("Colour"), new("Size"), new("EAN Barcode"), new("HSN"),
                    new("GST %", IsNumeric: true), new("Basic Rate", IsNumeric: true, IsCurrency: true),
                    new("MRP", IsNumeric: true, IsCurrency: true), new("On Hand", IsNumeric: true),
                    new("Stock Value", IsNumeric: true, IsCurrency: true), new("Status")
                ],
                data.Items
                    .Where(i => string.IsNullOrWhiteSpace(brand) || string.Equals(i.BrandCode, brand, StringComparison.OrdinalIgnoreCase))
                    .Select(i => (IReadOnlyList<object?>)[
                        i.ProductNumber, i.StyleCode, i.SkuCode, i.ItemName, i.BrandCode, i.SubBrand,
                        i.Category, i.Classification, i.Grade, i.SeasonCode, i.Colour, i.Size,
                        i.EanBarcode, i.HsnCode, i.GstRatePercent, i.BasicRate, i.Mrp,
                        i.TotalOnHandQty, i.TotalStockValue, i.IsActive ? "Active" : "Inactive"
                    ]).ToList(),
                IncludeTotalsRow: true),

            "stock-summary" => new ExcelSheetRequest(
                "Stock Summary",
                "VISPL FinSys — Location-Wise Stock Summary & Ageing",
                actor,
                [
                    new("Location Code"), new("Location Name"), new("Type"), new("SKU Code"), new("Item Name"),
                    new("Brand"), new("Category"), new("Core/Fashion"), new("Colour"), new("Size"),
                    new("On Hand", IsNumeric: true), new("Reserved", IsNumeric: true), new("Available", IsNumeric: true),
                    new("Min", IsNumeric: true), new("Reorder", IsNumeric: true), new("Max", IsNumeric: true),
                    new("Avg Cost", IsNumeric: true, IsCurrency: true), new("MRP", IsNumeric: true, IsCurrency: true),
                    new("Stock Value", IsNumeric: true, IsCurrency: true), new("Max Age (Days)", IsNumeric: true), new("Status")
                ],
                data.StockSummary
                    .Where(r => string.IsNullOrWhiteSpace(location) || string.Equals(r.LocationCode, location, StringComparison.OrdinalIgnoreCase))
                    .Where(r => string.IsNullOrWhiteSpace(brand) || string.Equals(r.BrandCode, brand, StringComparison.OrdinalIgnoreCase))
                    .Select(r => (IReadOnlyList<object?>)[
                        r.LocationCode, r.LocationName, r.LocationType, r.SkuCode, r.ItemName,
                        r.BrandCode, r.Category, r.Classification, r.Colour, r.Size,
                        r.OnHandQty, r.ReservedQty, r.AvailableQty, r.MinStock, r.ReorderLevel, r.MaxStock,
                        r.AvgCost, r.Mrp, r.StockValue, r.MaxAgeingDays, r.StockStatus
                    ]).ToList(),
                IncludeTotalsRow: true),

            "stock-lots" => new ExcelSheetRequest(
                "FIFO Stock Lots",
                "VISPL FinSys — Bill-Wise FIFO Stock Lot Ledger",
                actor,
                [
                    new("Lot Code"), new("Purchase Bill No"), new("Bill Date"), new("Location"), new("SKU Code"),
                    new("Item Name"), new("Brand"), new("Received", IsNumeric: true), new("On Hand", IsNumeric: true),
                    new("Reserved", IsNumeric: true), new("Cost Rate", IsNumeric: true, IsCurrency: true),
                    new("MRP", IsNumeric: true, IsCurrency: true), new("Stock Value", IsNumeric: true, IsCurrency: true),
                    new("Age (Days)", IsNumeric: true), new("Status")
                ],
                data.StockLots
                    .Where(l => string.IsNullOrWhiteSpace(location) || string.Equals(l.LocationCode, location, StringComparison.OrdinalIgnoreCase))
                    .Where(l => string.IsNullOrWhiteSpace(brand) || string.Equals(l.BrandCode, brand, StringComparison.OrdinalIgnoreCase))
                    .Select(l => (IReadOnlyList<object?>)[
                        l.LotCode, l.PurchaseBillNo, l.BillDate, l.LocationCode, l.SkuCode, l.ItemName,
                        l.BrandCode, l.ReceivedQty, l.OnHandQty, l.ReservedQty, l.CostRate, l.Mrp,
                        l.StockValue, l.AgeingDays, l.Status
                    ]).ToList(),
                IncludeTotalsRow: true),

            "coa" => new ExcelSheetRequest(
                "Chart of Accounts",
                "VISPL FinSys — Chart of Accounts",
                actor,
                [
                    new("Code"), new("Account Name"), new("Type"), new("Group"),
                    new("Level", IsNumeric: true), new("Nature"), new("Currency"), new("Postable"), new("Status")
                ],
                data.Accounts.Select(a => (IReadOnlyList<object?>)[
                    a.AccountCode, a.AccountName, a.AccountType, a.AccountGroup,
                    a.Level, a.Nature, a.Currency, a.IsPostable ? "Yes" : "No", a.IsActive ? "Active" : "Inactive"
                ]).ToList()),

            "locations" => new ExcelSheetRequest(
                "Locations Master",
                "VISPL FinSys — Warehouses, Stores & Dark Stores",
                actor,
                [
                    new("Location Code"), new("Name"), new("Type"), new("Group"),
                    new("City"), new("State"), new("Pincode"), new("GSTIN"), new("Cost Centre"), new("Status")
                ],
                data.Locations.Select(l => (IReadOnlyList<object?>)[
                    l.LocationCode, l.Name, l.LocationType, l.LocationGroup,
                    l.City, l.State, l.Pincode, l.Gstin, l.CostCentreCode, l.IsActive ? "Active" : "Inactive"
                ]).ToList()),

            "brand-maps" => new ExcelSheetRequest(
                "Brand Attribute Maps",
                "VISPL FinSys — Brand Size & Colour Standardisation",
                actor,
                [
                    new("Brand Code"), new("Attribute Type"), new("Brand Value"),
                    new("KAPSONS Standard Group"), new("KAPSONS Value"), new("Status")
                ],
                data.BrandMaps.Select(m => (IReadOnlyList<object?>)[
                    m.BrandCode, m.AttributeType, m.BrandValue, m.KapsonStandardGroup, m.KapsonValue, m.IsActive ? "Active" : "Inactive"
                ]).ToList()),

            _ => new ExcelSheetRequest(
                "Stock Movements",
                "VISPL FinSys — Stock Movement Ledger",
                actor,
                [
                    new("Document No"), new("Type"), new("Location"), new("Counterparty"),
                    new("SKU Code"), new("Lot Code"), new("Qty Delta", IsNumeric: true),
                    new("Unit Cost", IsNumeric: true, IsCurrency: true), new("MRP", IsNumeric: true, IsCurrency: true),
                    new("Reference"), new("Remarks"), new("By"), new("Timestamp")
                ],
                data.RecentMovements.Select(m => (IReadOnlyList<object?>)[
                    m.DocumentNo, m.MovementType, m.LocationCode, m.CounterpartyLocationCode ?? "-",
                    m.SkuCode, m.LotCode, m.QuantityDelta, m.UnitCost, m.Mrp,
                    m.ReferenceNo, m.Remarks, m.CreatedBy, m.CreatedUtc
                ]).ToList())
        };

        var isCsv = string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase);
        var bytes = isCsv ? excel.BuildCsv(sheet) : excel.BuildXlsx(sheet);
        var ext = isCsv ? "csv" : "xlsx";
        var mime = isCsv
            ? "text/csv; charset=utf-8"
            : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        var fileName = $"kapsons-finsys-{reportKey.ToLowerInvariant()}-{DateTime.UtcNow:yyyyMMdd}.{ext}";
        return File(bytes, mime, fileName);
    }

    [HttpGet("template/{templateKey}")]
    public IActionResult DownloadTemplate(string templateKey, [FromQuery] string format = "xlsx")
    {
        var actor = User.FindFirst("display_name")?.Value ?? "Template";
        ExcelSheetRequest sheet = string.Equals(templateKey, "opening-stock", StringComparison.OrdinalIgnoreCase)
            ? new ExcelSheetRequest(
                "I-03 Opening Stock",
                "Template I-03 — Opening Stock Upload (FIFO Lots)",
                actor,
                [new("LocationCode"), new("SkuCode"), new("Qty", true), new("Rate", true), new("MRP", true), new("BillNo"), new("BillDate")],
                [[ "WH-MOH-01", "KPS-TH-10001-NVY-M", 20, 3100, 6499, "OPEN-2611-01", "2026-11-01" ]])
            : new ExcelSheetRequest(
                "I-01 Brand Items",
                "Template I-01 — Brand Product & SKU Upload",
                actor,
                [
                    new("BrandCode"), new("StyleCode"), new("ProductName"), new("SubBrand"), new("Category"),
                    new("SubCategory"), new("Season"), new("Gender"), new("Fabric"), new("Fit"),
                    new("Colour"), new("Size"), new("BasicRate", true), new("MRP", true), new("HSN"),
                    new("Core/Fashion"), new("Grade")
                ],
                [[
                    "TH-US", "", "Tommy Hilfiger Heritage Chino", "TH Classic", "Trousers",
                    "Chinos", "AW26", "Men", "Stretch Cotton Twill", "Slim Fit",
                    "Beige", "32", 2600, 5499, "6203", "Core", "A+"
                ]]);

        var isCsv = string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase);
        var bytes = isCsv ? excel.BuildCsv(sheet) : excel.BuildXlsx(sheet);
        var ext = isCsv ? "csv" : "xlsx";
        var mime = isCsv
            ? "text/csv; charset=utf-8"
            : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        return File(bytes, mime, $"kapsons-template-{templateKey.ToLowerInvariant()}.{ext}");
    }
}
