using Vispl_Kapson.Contracts.Finance;

namespace Vispl_Kapson.BM.Enterprise;

/// <summary>
/// Pure deterministic double-entry accounting journal builder for Kapson Retail Core ERP
/// (Procurement GRN + Auto 0.1% TCS, Own-Brand Direct Bill, Store POS Settlement + FIFO COGS,
/// and kapson.com Online Order Settlement). Every envelope is validated DR == CR pre-flight.
/// </summary>
public static class RetailAccountingJournalBuilder
{
    public const string SourceSystem = "KAPSON_ERP";

    public static string ComputeIndianFinancialYear(DateOnly date)
    {
        var startYear = date.Month >= 4 ? date.Year : date.Year - 1;
        return $"FY{startYear}-{(startYear + 1) % 100:D2}";
    }

    public static JournalBatchEnvelope BuildProcurementGrnWithTcs(
        string tenantKey,
        string poNumber,
        string brandSlug,
        string brandName,
        string storeCode,
        string lotCode,
        decimal baseAmount,
        decimal tcsAmount,
        DateOnly postingDate,
        string approvedBy = "ERP-GRN")
    {
        var tenant = NormalizeTenant(tenantKey);
        var cleanBase = Round2(baseAmount);
        var cleanTcs = Round2(tcsAmount);
        var total = Round2(cleanBase + cleanTcs);
        var cleanStore = NormalizeCode(storeCode, "STR-CHD-01");
        var cleanBrand = NormalizeCode(brandSlug, "BRAND");

        var lines = new List<JournalLineItem>
        {
            new(
                NaturalAccountKey: RetailAccountingNaturalKeys.InvMerchandiseFifo,
                Direction: "DR",
                Amount: cleanBase,
                StoreOrLocationCode: cleanStore,
                DepartmentCode: "MERCHANDISING",
                CostCentreCode: $"CC-{cleanStore}",
                SubLedgerPartyType: "Vendor",
                SubLedgerPartyCode: cleanBrand,
                Narration: $"Merchandise inward GRN {poNumber} · FIFO Lot {lotCode} ({brandName})"),
            new(
                NaturalAccountKey: RetailAccountingNaturalKeys.ApBrandVendor,
                Direction: "CR",
                Amount: total,
                StoreOrLocationCode: cleanStore,
                DepartmentCode: "MERCHANDISING",
                CostCentreCode: $"CC-{cleanStore}",
                SubLedgerPartyType: "Vendor",
                SubLedgerPartyCode: cleanBrand,
                Narration: $"Brand payable {brandName} ({poNumber}, incl. 0.1% TCS)")
        };

        if (cleanTcs > 0m)
        {
            lines.Insert(1, new JournalLineItem(
                NaturalAccountKey: RetailAccountingNaturalKeys.TaxTcs01Control,
                Direction: "DR",
                Amount: cleanTcs,
                StoreOrLocationCode: cleanStore,
                DepartmentCode: "FINANCE",
                CostCentreCode: $"CC-{cleanStore}",
                SubLedgerPartyType: "StatutoryAuthority",
                SubLedgerPartyCode: "TCS-206C1H",
                Narration: $"Auto 0.1% TCS on brand purchase bill {poNumber}"));
        }

        var envelope = new JournalBatchEnvelope(
            IdempotencyKey: $"ERP:PURCHASE_BILL:{tenant}:{poNumber.Trim().ToUpperInvariant()}",
            SourceSystem: SourceSystem,
            EventType: RetailAccountingEventTypes.PurchaseBill,
            TenantKey: tenant,
            CompanyCode: "KAPSON-RETAIL",
            FinancialYear: ComputeIndianFinancialYear(postingDate),
            PostingDate: postingDate,
            CurrencyCode: "INR",
            SourceReferenceNo: poNumber.Trim(),
            ApprovedBy: approvedBy,
            ApprovedUtc: DateTimeOffset.UtcNow,
            Lines: lines);

        EnsureValid(envelope);
        return envelope;
    }

    public static JournalBatchEnvelope BuildOwnBrandDirectBill(
        string tenantKey,
        string batchCode,
        string brandName,
        string manufacturerName,
        decimal directBillAmount,
        int quantity,
        DateOnly postingDate,
        string approvedBy = "SCM-PROD")
    {
        var tenant = NormalizeTenant(tenantKey);
        var amount = Round2(directBillAmount);
        var makerCode = NormalizeCode(brandName.Replace(" ", "-"), "OWN-BRAND");

        var lines = new List<JournalLineItem>
        {
            new(
                NaturalAccountKey: RetailAccountingNaturalKeys.InvMerchandiseFifo,
                Direction: "DR",
                Amount: amount,
                StoreOrLocationCode: "HQ-MOH",
                DepartmentCode: "PRODUCTION",
                CostCentreCode: "CC-HQ-PROD",
                SubLedgerPartyType: "Manufacturer",
                SubLedgerPartyCode: makerCode,
                Narration: $"Own-brand batch {batchCode} ({brandName}, {quantity} pcs, AU-05 Direct Bill)"),
            new(
                NaturalAccountKey: RetailAccountingNaturalKeys.ApBrandVendor,
                Direction: "CR",
                Amount: amount,
                StoreOrLocationCode: "HQ-MOH",
                DepartmentCode: "PRODUCTION",
                CostCentreCode: "CC-HQ-PROD",
                SubLedgerPartyType: "Manufacturer",
                SubLedgerPartyCode: makerCode,
                Narration: $"Direct manufacturer bill payable to {manufacturerName} ({batchCode})")
        };

        var envelope = new JournalBatchEnvelope(
            IdempotencyKey: $"ERP:OWN_BRAND_BILL:{tenant}:{batchCode.Trim().ToUpperInvariant()}",
            SourceSystem: SourceSystem,
            EventType: RetailAccountingEventTypes.OwnBrandDirectBill,
            TenantKey: tenant,
            CompanyCode: "KAPSON-RETAIL",
            FinancialYear: ComputeIndianFinancialYear(postingDate),
            PostingDate: postingDate,
            CurrencyCode: "INR",
            SourceReferenceNo: batchCode.Trim(),
            ApprovedBy: approvedBy,
            ApprovedUtc: DateTimeOffset.UtcNow,
            Lines: lines);

        EnsureValid(envelope);
        return envelope;
    }

    public static JournalBatchEnvelope BuildPosBillSettlement(
        string tenantKey,
        string storeCode,
        string billNumber,
        string posMode,
        decimal grossTotalAmount,
        int itemCount,
        DateOnly postingDate,
        string billedBy = "POS-COUNTER")
    {
        var tenant = NormalizeTenant(tenantKey);
        var cleanStore = NormalizeCode(storeCode, "STR-CHD-01");
        var total = Round2(grossTotalAmount);
        var netSales = Round2(total / 1.12m);
        var gst = Round2(total - netSales);
        var cogs = Round2(netSales * 0.55m);

        var lines = new List<JournalLineItem>
        {
            new(
                NaturalAccountKey: RetailAccountingNaturalKeys.CashPosClearing,
                Direction: "DR",
                Amount: total,
                StoreOrLocationCode: cleanStore,
                DepartmentCode: "RETAIL_POS",
                CostCentreCode: $"CC-{cleanStore}",
                SubLedgerPartyType: "Store",
                SubLedgerPartyCode: cleanStore,
                Narration: $"POS tender clearing {billNumber} ({posMode}, {itemCount} item(s))"),
            new(
                NaturalAccountKey: RetailAccountingNaturalKeys.RevRetailPosSales,
                Direction: "CR",
                Amount: netSales,
                StoreOrLocationCode: cleanStore,
                DepartmentCode: "RETAIL_POS",
                CostCentreCode: $"CC-{cleanStore}",
                SubLedgerPartyType: "Store",
                SubLedgerPartyCode: cleanStore,
                Narration: $"Net retail counter sales {billNumber} ({cleanStore})")
        };

        if (gst > 0m)
        {
            lines.Add(new JournalLineItem(
                NaturalAccountKey: RetailAccountingNaturalKeys.TaxOutputGst,
                Direction: "CR",
                Amount: gst,
                StoreOrLocationCode: cleanStore,
                DepartmentCode: "FINANCE",
                CostCentreCode: $"CC-{cleanStore}",
                SubLedgerPartyType: "StatutoryAuthority",
                SubLedgerPartyCode: "GSTN",
                Narration: $"Output GST (12%) on POS bill {billNumber}"));
        }

        if (cogs > 0m)
        {
            lines.Add(new JournalLineItem(
                NaturalAccountKey: RetailAccountingNaturalKeys.ExpCogsFifo,
                Direction: "DR",
                Amount: cogs,
                StoreOrLocationCode: cleanStore,
                DepartmentCode: "RETAIL_POS",
                CostCentreCode: $"CC-{cleanStore}",
                SubLedgerPartyType: "Store",
                SubLedgerPartyCode: cleanStore,
                Narration: $"FIFO lot COGS recognition for POS bill {billNumber}"));
            lines.Add(new JournalLineItem(
                NaturalAccountKey: RetailAccountingNaturalKeys.InvMerchandiseFifo,
                Direction: "CR",
                Amount: cogs,
                StoreOrLocationCode: cleanStore,
                DepartmentCode: "RETAIL_POS",
                CostCentreCode: $"CC-{cleanStore}",
                SubLedgerPartyType: "Store",
                SubLedgerPartyCode: cleanStore,
                Narration: $"FIFO inventory relief for POS bill {billNumber}"));
        }

        var envelope = new JournalBatchEnvelope(
            IdempotencyKey: $"ERP:POS_BILL:{tenant}:{cleanStore}:{billNumber.Trim().ToUpperInvariant()}",
            SourceSystem: SourceSystem,
            EventType: RetailAccountingEventTypes.PosSettlement,
            TenantKey: tenant,
            CompanyCode: "KAPSON-RETAIL",
            FinancialYear: ComputeIndianFinancialYear(postingDate),
            PostingDate: postingDate,
            CurrencyCode: "INR",
            SourceReferenceNo: billNumber.Trim(),
            ApprovedBy: billedBy,
            ApprovedUtc: DateTimeOffset.UtcNow,
            Lines: lines);

        EnsureValid(envelope);
        return envelope;
    }

    public static JournalBatchEnvelope BuildOnlineOrderSettlement(
        string tenantKey,
        string orderNumber,
        string? fulfillingStoreCode,
        string paymentMethod,
        decimal totalAmount,
        DateOnly postingDate)
    {
        var tenant = NormalizeTenant(tenantKey);
        var store = NormalizeCode(fulfillingStoreCode, "STR-CHD-02");
        var total = Round2(totalAmount);
        var netSales = Round2(total / 1.12m);
        var gst = Round2(total - netSales);

        var lines = new List<JournalLineItem>
        {
            new(
                NaturalAccountKey: RetailAccountingNaturalKeys.ArEcomPgSettlement,
                Direction: "DR",
                Amount: total,
                StoreOrLocationCode: store,
                DepartmentCode: "DIGITAL_COMMERCE",
                CostCentreCode: $"CC-{store}",
                SubLedgerPartyType: "PaymentGateway",
                SubLedgerPartyCode: NormalizeCode(paymentMethod, "ONLINE-PG"),
                Narration: $"kapson.com order {orderNumber} receivable ({paymentMethod})"),
            new(
                NaturalAccountKey: RetailAccountingNaturalKeys.RevOnlineStoreSales,
                Direction: "CR",
                Amount: netSales,
                StoreOrLocationCode: store,
                DepartmentCode: "DIGITAL_COMMERCE",
                CostCentreCode: $"CC-{store}",
                SubLedgerPartyType: "Channel",
                SubLedgerPartyCode: "KAPSON-COM",
                Narration: $"kapson.com net online revenue for {orderNumber}")
        };

        if (gst > 0m)
        {
            lines.Add(new JournalLineItem(
                NaturalAccountKey: RetailAccountingNaturalKeys.TaxOutputGst,
                Direction: "CR",
                Amount: gst,
                StoreOrLocationCode: store,
                DepartmentCode: "FINANCE",
                CostCentreCode: $"CC-{store}",
                SubLedgerPartyType: "StatutoryAuthority",
                SubLedgerPartyCode: "GSTN",
                Narration: $"Output GST (12%) on kapson.com order {orderNumber}"));
        }

        var envelope = new JournalBatchEnvelope(
            IdempotencyKey: $"ERP:ECOM_ORDER:{tenant}:{orderNumber.Trim().ToUpperInvariant()}",
            SourceSystem: SourceSystem,
            EventType: RetailAccountingEventTypes.OnlineOrderSettlement,
            TenantKey: tenant,
            CompanyCode: "KAPSON-RETAIL",
            FinancialYear: ComputeIndianFinancialYear(postingDate),
            PostingDate: postingDate,
            CurrencyCode: "INR",
            SourceReferenceNo: orderNumber.Trim(),
            ApprovedBy: "KAPSON-COM",
            ApprovedUtc: DateTimeOffset.UtcNow,
            Lines: lines);

        EnsureValid(envelope);
        return envelope;
    }

    private static void EnsureValid(JournalBatchEnvelope envelope)
    {
        var errors = FinSysJournalManager.ValidateEnvelope(envelope, out _, out _);
        if (errors.Count > 0)
        {
            throw new InvalidOperationException($"Invalid retail journal '{envelope.IdempotencyKey}': {string.Join("; ", errors)}");
        }
    }

    private static decimal Round2(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string NormalizeTenant(string? tenant) =>
        string.IsNullOrWhiteSpace(tenant) ? "kapson" : tenant.Trim().ToLowerInvariant();

    private static string NormalizeCode(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim().ToUpperInvariant();
}
