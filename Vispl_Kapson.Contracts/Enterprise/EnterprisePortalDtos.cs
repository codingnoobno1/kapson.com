namespace Vispl_Kapson.Contracts.Enterprise;

public sealed record PspdAllocationDto(
    long Id, string StoreCode, string StoreName, string BrandSlug, string BrandName,
    string Category, decimal FloorSqFt, decimal DailyProfitInr, decimal Pspd, string Grade);

public sealed record MannequinApprovalDto(
    long Id, string StoreCode, string StoreName, string BrandName, string DisplayZone,
    string OutfitTitle, string SubmittedBy, string Status, decimal AiWindowMatchScore, DateTimeOffset SubmittedUtc);

public sealed record StoreLifecycleItemDto(
    long Id, string ProjectCode, string ProposedCity, string LocationName, string Stage,
    int AiLocationScore, int CompletionPercent, int WeekNumber, string OwnerTeam,
    string NextCheckpoint, string DirectorApprovalStatus, DateTimeOffset UpdatedUtc);

public sealed record ProcurementOrderDto(
    long Id, string PoNumber, string? BrandSoNumber, string BrandSlug, string BrandName,
    string StoreCode, string StyleCode, int OrderedQty, int ReceivedQty, decimal TolerancePercent,
    decimal BasicRate, decimal Mrp, string LotCode, string Status, bool ExceedsTolerance,
    decimal AutoTcsAmount, DateTimeOffset CreatedUtc);

public sealed record ReplenishmentItemDto(
    long Id, string StoreCode, string BrandName, string StyleCode, string ProductName,
    int CurrentStock, int MinStock, int MaxStock, int DaysAtLocation,
    bool InFreshPeriod, bool WithinWindow, int ChainSurplus, string Decision, string Status);

public sealed record FinanceVoucherDto(
    long Id, string VoucherNumber, string VoucherType, string AccountHead, string Counterparty,
    string FinancialYear, string Currency, decimal BaseAmount, decimal TcsAmount, decimal TotalAmount,
    string Status, DateTimeOffset PostedUtc);

public sealed record CampaignSchemeDto(
    long Id, string CampaignCode, string Name, string Classification, decimal DiscountPercent,
    string PromoCode, string Channel, bool IsActive, bool RuleCompliant, DateTimeOffset ValidUntilUtc);

public sealed record FixedAssetDto(
    long Id, string AssetTag, string Category, string AssetName, string StoreCode,
    string SerialNumber, string AmcStatus, string MaintenanceStatus, DateTimeOffset NextServiceUtc);

public sealed record SecurityFootfallEventDto(
    long Id, string StoreCode, string ZoneName, int HourlyFootfall, string AlertType,
    string Severity, string Status, DateTimeOffset DetectedUtc);

public sealed record DepartmentRoutingTicketDto(
    long Id, string TicketCode, string RaisedByStore, string Summary,
    string RoutedDepartment, string Priority, string Status, DateTimeOffset CreatedUtc);

public sealed record StatutoryFilingDto(
    long Id, string FilingCode, string Category, string Title, string Authority,
    DateTimeOffset DueDateUtc, string Status, string OwnerRole);

public sealed record QualityInspectionDto(
    long Id, string LotCode, string BrandName, string StyleCode, int SampleSize,
    int DefectCount, string Grade, string Decision, DateTimeOffset InspectedUtc);

public sealed record OwnBrandProductionBatchDto(
    long Id, string BatchCode, string BrandName, string Category, string ManufacturerName,
    string GeneratedSkuSeries, string GeneratedEanPrefix, int Quantity, decimal DirectBillAmount,
    string Status, DateTimeOffset CreatedUtc);

public sealed record PortalWorkspaceSnapshotDto
{
    public IReadOnlyList<PspdAllocationDto> PspdAllocations { get; init; } = [];
    public IReadOnlyList<MannequinApprovalDto> MannequinApprovals { get; init; } = [];
    public IReadOnlyList<StoreLifecycleItemDto> StoreProjects { get; init; } = [];
    public IReadOnlyList<ProcurementOrderDto> ProcurementOrders { get; init; } = [];
    public IReadOnlyList<ReplenishmentItemDto> ReplenishmentQueue { get; init; } = [];
    public IReadOnlyList<FinanceVoucherDto> FinanceVouchers { get; init; } = [];
    public IReadOnlyList<CampaignSchemeDto> Campaigns { get; init; } = [];
    public IReadOnlyList<FixedAssetDto> FixedAssets { get; init; } = [];
    public IReadOnlyList<SecurityFootfallEventDto> SecurityEvents { get; init; } = [];
    public IReadOnlyList<DepartmentRoutingTicketDto> RoutingTickets { get; init; } = [];
    public IReadOnlyList<StatutoryFilingDto> StatutoryFilings { get; init; } = [];
    public IReadOnlyList<QualityInspectionDto> QualityChecks { get; init; } = [];
    public IReadOnlyList<OwnBrandProductionBatchDto> OwnBrandBatches { get; init; } = [];

    // Cross-zone KPI snapshots for Director / Digital / CRM
    public int TotalOnlineOrders { get; init; }
    public decimal TotalOnlineRevenue { get; init; }
    public int TotalRegisteredShoppers { get; init; }
    public int TotalPublishedBrands { get; init; }
    public int TotalActiveStores { get; init; }
    public int DarkStoreCount { get; init; }
}
