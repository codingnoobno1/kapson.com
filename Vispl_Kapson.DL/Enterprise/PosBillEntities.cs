namespace Vispl_Kapson.DL.Enterprise;

public sealed class PosBillEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string BillNumber { get; set; } = string.Empty;
    public string StoreCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = "Walk-in Customer";
    public string CustomerPhone { get; set; } = string.Empty;
    public string TenderMode { get; set; } = "UPI";
    public string? PromoCode { get; set; }
    public int TotalQty { get; set; }
    public decimal GrossMrpTotal { get; set; }
    public decimal DiscountTotal { get; set; }
    public decimal TaxableValue { get; set; }
    public decimal GstTotal { get; set; }
    public decimal NetPayable { get; set; }
    public decimal TotalFifoCogs { get; set; }
    public string Status { get; set; } = "Completed"; // Completed | Returned
    public string CashierName { get; set; } = string.Empty;
    public DateTimeOffset BilledUtc { get; set; }
    public List<PosBillLineEntity> Lines { get; set; } = [];
}

public sealed class PosBillLineEntity
{
    public long Id { get; set; }
    public long PosBillId { get; set; }
    public string SkuCode { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string LotCode { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitMrp { get; set; }
    public decimal UnitSellingPrice { get; set; }
    public decimal UnitFifoCost { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal GstRatePercent { get; set; }
    public decimal LineNetAmount { get; set; }
}
