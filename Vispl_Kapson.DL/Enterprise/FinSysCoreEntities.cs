namespace Vispl_Kapson.DL.Enterprise;

public sealed class FinSysLocationEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string LocationCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string LocationType { get; set; } = "Store"; // Warehouse | Store | DarkStore
    public string LocationGroup { get; set; } = "North Retail";
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Pincode { get; set; } = string.Empty;
    public string Gstin { get; set; } = string.Empty;
    public string CostCentreCode { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public sealed class FinSysAccountEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public string AccountType { get; set; } = "Asset";
    public string AccountGroup { get; set; } = string.Empty;
    public int Level { get; set; } = 2;
    public string Nature { get; set; } = "Dr";
    public string Currency { get; set; } = "INR";
    public bool IsPostable { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

public sealed class FinSysSeasonEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string SeasonCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string SeasonType { get; set; } = "Autumn/Winter";
    public DateOnly FreshWindowStart { get; set; }
    public DateOnly FreshWindowEnd { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class FinSysHsnEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string Code { get; set; } = string.Empty;
    public string Kind { get; set; } = "HSN";
    public string Description { get; set; } = string.Empty;
    public string Chapter { get; set; } = "62";
    public decimal GstRatePercent { get; set; } = 12m;
    public decimal CessPercent { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class FinSysBrandAttributeMapEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string BrandCode { get; set; } = string.Empty;
    public string AttributeType { get; set; } = "Size"; // Size | Colour
    public string BrandValue { get; set; } = string.Empty;
    public string KapsonStandardGroup { get; set; } = "UK/IN";
    public string KapsonValue { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public sealed class FinSysItemEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public int ProductNumber { get; set; }
    public string StyleCode { get; set; } = string.Empty;
    public string SkuCode { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string ItemKind { get; set; } = "Garment";
    public string BrandCode { get; set; } = string.Empty;
    public string SubBrand { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string SubCategory { get; set; } = string.Empty;
    public string ItemGroupCode { get; set; } = "FG-APP";
    public string Classification { get; set; } = "Fashion"; // Core | Fashion
    public string Grade { get; set; } = "A";
    public string SeasonCode { get; set; } = "AW26";
    public string Gender { get; set; } = "Men";
    public string Fabric { get; set; } = "100% Cotton";
    public string Fit { get; set; } = "Regular Fit";
    public string Colour { get; set; } = "Navy";
    public string SizeGroup { get; set; } = "UK/IN";
    public string Size { get; set; } = "M";
    public string EanBarcode { get; set; } = string.Empty;
    public string BaseUom { get; set; } = "Pcs";
    public int Moq { get; set; } = 6;
    public string HsnCode { get; set; } = "6205";
    public decimal GstRatePercent { get; set; } = 12m;
    public decimal BasicRate { get; set; }
    public decimal Mrp { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal StandardCost { get; set; }
    public string ValuationMethod { get; set; } = "FIFO";
    public int ReorderLevel { get; set; } = 8;
    public int MinStock { get; set; } = 4;
    public int MaxStock { get; set; } = 40;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedUtc { get; set; }
}

public sealed class FinSysStockLotEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string LotCode { get; set; } = string.Empty;
    public string PurchaseBillNo { get; set; } = string.Empty;
    public DateOnly BillDate { get; set; }
    public string LocationCode { get; set; } = string.Empty;
    public string SkuCode { get; set; } = string.Empty;
    public string StyleCode { get; set; } = string.Empty;
    public string BrandCode { get; set; } = string.Empty;
    public int ReceivedQty { get; set; }
    public int OnHandQty { get; set; }
    public int ReservedQty { get; set; }
    public decimal CostRate { get; set; }
    public decimal Mrp { get; set; }
    public decimal SellingPrice { get; set; }
    public string Status { get; set; } = "Open"; // Open | Exhausted
    public DateTimeOffset CreatedUtc { get; set; }
}

public sealed class FinSysStockMovementEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string DocumentNo { get; set; } = string.Empty;
    public string MovementType { get; set; } = "GRN";
    public string LocationCode { get; set; } = string.Empty;
    public string? CounterpartyLocationCode { get; set; }
    public string SkuCode { get; set; } = string.Empty;
    public string LotCode { get; set; } = string.Empty;
    public int QuantityDelta { get; set; }
    public decimal UnitCost { get; set; }
    public decimal Mrp { get; set; }
    public string ReferenceNo { get; set; } = string.Empty;
    public string Remarks { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = "System";
    public DateTimeOffset CreatedUtc { get; set; }
}
