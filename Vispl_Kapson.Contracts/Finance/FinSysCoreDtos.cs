namespace Vispl_Kapson.Contracts.Finance;

public sealed class FinSysLocationDto
{
    public long Id { get; set; }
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

public sealed class FinSysAccountDto
{
    public long Id { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public string AccountType { get; set; } = "Asset"; // Asset | Liability | Equity | Revenue | Expense
    public string AccountGroup { get; set; } = string.Empty;
    public int Level { get; set; } = 2;
    public string Nature { get; set; } = "Dr"; // Dr | Cr
    public string Currency { get; set; } = "INR";
    public bool IsPostable { get; set; } = true;
    public bool IsActive { get; set; } = true;
}

public sealed class FinSysSeasonDto
{
    public long Id { get; set; }
    public string SeasonCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string SeasonType { get; set; } = "Autumn/Winter"; // Autumn/Winter | Spring/Summer | Core | Festive
    public DateOnly FreshWindowStart { get; set; } = new(2026, 9, 1);
    public DateOnly FreshWindowEnd { get; set; } = new(2027, 2, 28);
    public bool IsActive { get; set; } = true;
}

public sealed class FinSysHsnDto
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Kind { get; set; } = "HSN"; // HSN | SAC
    public string Description { get; set; } = string.Empty;
    public string Chapter { get; set; } = "62";
    public decimal GstRatePercent { get; set; } = 12m;
    public decimal CessPercent { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class FinSysBrandMapDto
{
    public long Id { get; set; }
    public string BrandCode { get; set; } = string.Empty;
    public string AttributeType { get; set; } = "Size"; // Size | Colour
    public string BrandValue { get; set; } = string.Empty;
    public string KapsonStandardGroup { get; set; } = "UK/IN";
    public string KapsonValue { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public sealed class FinSysBrandDto
{
    public long Id { get; set; }
    public string BrandCode { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string CountryOfOrigin { get; set; } = "India";
    public string OwnershipType { get; set; } = "ThirdParty"; // ThirdParty | Own | Flagship
    public string ValuationMethod { get; set; } = "FIFO";
    public bool IsActive { get; set; } = true;
    public int ItemCount { get; set; }
}

public sealed class FinSysItemDto
{
    public long Id { get; set; }
    public int ProductNumber { get; set; }
    public string StyleCode { get; set; } = string.Empty;
    public string SkuCode { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string ItemKind { get; set; } = "Garment"; // Garment | Consumable | Other
    public string BrandCode { get; set; } = string.Empty;
    public string SubBrand { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string SubCategory { get; set; } = string.Empty;
    public string ItemGroupCode { get; set; } = "FG-APP";
    public string Classification { get; set; } = "Fashion"; // Core | Fashion
    public string Grade { get; set; } = "A"; // A+ | A | B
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
    public int TotalOnHandQty { get; set; }
    public int TotalReservedQty { get; set; }
    public decimal TotalStockValue { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
}

public sealed record FinSysStockLotDto(
    long Id,
    string LotCode,
    string PurchaseBillNo,
    DateOnly BillDate,
    string LocationCode,
    string LocationName,
    string LocationType,
    string SkuCode,
    string StyleCode,
    string ItemName,
    string BrandCode,
    string Classification,
    int ReceivedQty,
    int OnHandQty,
    int ReservedQty,
    decimal CostRate,
    decimal Mrp,
    decimal SellingPrice,
    decimal StockValue,
    int AgeingDays,
    string Status);

public sealed record FinSysStockMovementDto(
    long Id,
    string DocumentNo,
    string MovementType,
    string LocationCode,
    string? CounterpartyLocationCode,
    string SkuCode,
    string LotCode,
    int QuantityDelta,
    decimal UnitCost,
    decimal Mrp,
    string ReferenceNo,
    string Remarks,
    string CreatedBy,
    DateTimeOffset CreatedUtc);

public sealed class PostStockReceiptRequest
{
    public string MovementType { get; set; } = "GRN"; // GRN | OpeningStock
    public string LocationCode { get; set; } = "WH-MOH-01";
    public string SkuCode { get; set; } = string.Empty;
    public string PurchaseBillNo { get; set; } = string.Empty;
    public DateOnly BillDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public int Quantity { get; set; } = 10;
    public decimal CostRate { get; set; }
    public decimal Mrp { get; set; }
    public string? BrandSizeInput { get; set; }
    public string? BrandColourInput { get; set; }
    public string Remarks { get; set; } = string.Empty;
}

public sealed class PostStockTransferRequest
{
    public string FromLocationCode { get; set; } = "WH-MOH-01";
    public string ToLocationCode { get; set; } = "STR-CHD-02";
    public string SkuCode { get; set; } = string.Empty;
    public int Quantity { get; set; } = 4;
    public string Remarks { get; set; } = "Replenishment IST";
}

public sealed record FinSysStockSummaryRowDto(
    string LocationCode,
    string LocationName,
    string LocationType,
    string SkuCode,
    string StyleCode,
    string ItemName,
    string BrandCode,
    string Category,
    string Classification,
    string Colour,
    string Size,
    int OnHandQty,
    int ReservedQty,
    int AvailableQty,
    int MinStock,
    int ReorderLevel,
    int MaxStock,
    decimal AvgCost,
    decimal Mrp,
    decimal StockValue,
    int MaxAgeingDays,
    string StockStatus); // Healthy | Reorder | OutOfStock | OverMax

public sealed record FinSysCoreDashboardDto(
    IReadOnlyList<FinSysAccountDto> Accounts,
    IReadOnlyList<FinSysLocationDto> Locations,
    IReadOnlyList<FinSysBrandDto> Brands,
    IReadOnlyList<FinSysSeasonDto> Seasons,
    IReadOnlyList<FinSysHsnDto> HsnCodes,
    IReadOnlyList<FinSysBrandMapDto> BrandMaps,
    IReadOnlyList<FinSysItemDto> Items,
    IReadOnlyList<FinSysStockLotDto> StockLots,
    IReadOnlyList<FinSysStockSummaryRowDto> StockSummary,
    IReadOnlyList<FinSysStockMovementDto> RecentMovements,
    decimal TotalStockValueInr,
    int TotalOnHandUnits,
    int ActiveLocationsHoldingStock,
    int AtOrBelowReorderCount,
    int OutOfStockCount,
    int AgeingOver45DaysLots);

public sealed record ExcelImportRowPreview(
    int RowNumber,
    string BusinessKey,
    string Summary,
    string Status, // Valid | Warning | Error
    string Message,
    Dictionary<string, string> Values);

public sealed record ExcelImportPreviewResult(
    string TemplateName,
    int TotalRows,
    int ValidCount,
    int WarningCount,
    int ErrorCount,
    IReadOnlyList<ExcelImportRowPreview> Rows);

public sealed record ExcelImportCommitResult(
    bool Succeeded,
    int ImportedCount,
    int UpdatedCount,
    int SkippedCount,
    string Message);
