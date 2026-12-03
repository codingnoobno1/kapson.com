using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Vispl_Kapson.DL.Enterprise;

public sealed class ErpCompanyEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string CompanyCode { get; set; } = string.Empty;
    public string LegalName { get; set; } = string.Empty;
    public string BaseCurrency { get; set; } = "INR";
    public string CurrentFinancialYear { get; set; } = "FY2026-27";
    public bool IsActive { get; set; } = true;
}

public sealed class ErpBrandMasterEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string BrandCode { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string CountryOfOrigin { get; set; } = "India";
    public string OwnershipType { get; set; } = "ThirdParty";
    public string ValuationMethod { get; set; } = "FIFO";
    public bool IsActive { get; set; } = true;
}

public sealed class ErpOutboxMessageEntity
{
    public long Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = string.Empty;
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset? ProcessedUtc { get; set; }
}

public sealed class PspdAllocationEntity
{
    public long Id { get; set; }
    public string StoreCode { get; set; } = string.Empty;
    public string StoreName { get; set; } = string.Empty;
    public string BrandSlug { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal FloorSqFt { get; set; }
    public decimal DailyProfitInr { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
}

public sealed class MannequinApprovalEntity
{
    public long Id { get; set; }
    public string StoreCode { get; set; } = string.Empty;
    public string StoreName { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string DisplayZone { get; set; } = string.Empty;
    public string OutfitTitle { get; set; } = string.Empty;
    public string SubmittedBy { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending"; // Pending | Approved | RevisionRequested
    public decimal AiWindowMatchScore { get; set; }
    public DateTimeOffset SubmittedUtc { get; set; }
}

public sealed class StoreLifecycleProjectEntity
{
    public long Id { get; set; }
    public string ProjectCode { get; set; } = string.Empty;
    public string ProposedCity { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public string Stage { get; set; } = "BD Research"; // BD Research | Projects | Operations Handover
    public int AiLocationScore { get; set; }
    public int CompletionPercent { get; set; }
    public int WeekNumber { get; set; }
    public string OwnerTeam { get; set; } = "Business Development";
    public string NextCheckpoint { get; set; } = string.Empty;
    public string DirectorApprovalStatus { get; set; } = "Pending";
    public DateTimeOffset UpdatedUtc { get; set; }
}

public sealed class ProcurementOrderEntity
{
    public long Id { get; set; }
    public string PoNumber { get; set; } = string.Empty;
    public string? BrandSoNumber { get; set; }
    public string BrandSlug { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string StoreCode { get; set; } = string.Empty;
    public string StyleCode { get; set; } = string.Empty;
    public int OrderedQty { get; set; }
    public int ReceivedQty { get; set; }
    public decimal TolerancePercent { get; set; } = 12m;
    public decimal BasicRate { get; set; }
    public decimal Mrp { get; set; }
    public string LotCode { get; set; } = string.Empty;
    public string Status { get; set; } = "SO Extracted"; // PO Released | SO Extracted | Tolerance Blocked | GRN Posted
    public DateTimeOffset CreatedUtc { get; set; }
}

public sealed class ReplenishmentRuleEntity
{
    public long Id { get; set; }
    public string StoreCode { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string StyleCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int CurrentStock { get; set; }
    public int MinStock { get; set; }
    public int MaxStock { get; set; }
    public int DaysAtLocation { get; set; }
    public bool InFreshPeriod { get; set; } = true;
    public bool WithinWindow { get; set; } = true;
    public int ChainSurplus { get; set; }
    public string Status { get; set; } = "Pending"; // Pending | Executed
}

public sealed class FinanceVoucherEntity
{
    public long Id { get; set; }
    public string VoucherNumber { get; set; } = string.Empty;
    public string VoucherType { get; set; } = "Purchase Bill (TCS)";
    public string AccountHead { get; set; } = string.Empty;
    public string Counterparty { get; set; } = string.Empty;
    public string FinancialYear { get; set; } = "FY2026-27";
    public string Currency { get; set; } = "INR";
    public decimal BaseAmount { get; set; }
    public decimal TcsAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "Posted";
    public DateTimeOffset PostedUtc { get; set; }
}

/// <summary>
/// Idempotent SQL Inbox for double-entry accounting journal batches ingested by VISPL FinSys
/// (from VISPL HRMS Payroll/Loans and Kapson Retail Core). Enforces UNIQUE(TenantKey, IdempotencyKey).
/// </summary>
public sealed class FinSysJournalBatchEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string IdempotencyKey { get; set; } = string.Empty;
    public string SourceSystem { get; set; } = "VISPL_HRMS";
    public string EventType { get; set; } = string.Empty;
    public string CompanyCode { get; set; } = "KAPSON-RETAIL";
    public string FinancialYear { get; set; } = "FY2026-27";
    public DateOnly PostingDate { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string SourceReferenceNo { get; set; } = string.Empty;
    public string FinSysVoucherNumber { get; set; } = string.Empty;
    public decimal TotalDebit { get; set; }
    public decimal TotalCredit { get; set; }
    public int LineCount { get; set; }
    public string Status { get; set; } = "Accepted";
    public string ApprovedBy { get; set; } = string.Empty;
    public DateTimeOffset ApprovedUtc { get; set; }
    public DateTimeOffset ProcessedUtc { get; set; }
}

public sealed class FinSysJournalLineEntity
{
    public long Id { get; set; }
    public long BatchId { get; set; }
    public string NaturalAccountKey { get; set; } = string.Empty;
    public string GlAccountCode { get; set; } = string.Empty;
    public string GlAccountName { get; set; } = string.Empty;
    public string Direction { get; set; } = "DR";
    public decimal Amount { get; set; }
    public string? StoreOrLocationCode { get; set; }
    public string? DepartmentCode { get; set; }
    public string? CostCentreCode { get; set; }
    public string? SubLedgerPartyType { get; set; }
    public string? SubLedgerPartyCode { get; set; }
    public string Narration { get; set; } = string.Empty;
}

public sealed class FinSysAccountMappingEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string NaturalAccountKey { get; set; } = string.Empty;
    public string GlAccountCode { get; set; } = string.Empty;
    public string GlAccountName { get; set; } = string.Empty;
    public string AccountCategory { get; set; } = "Expense";
    public bool IsActive { get; set; } = true;
}

public sealed class CampaignSchemeEntity
{
    public long Id { get; set; }
    public string CampaignCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Classification { get; set; } = "Fashion"; // Core | Fashion
    public decimal DiscountPercent { get; set; }
    public string PromoCode { get; set; } = string.Empty;
    public string Channel { get; set; } = "Omnichannel (Web + POS)";
    public bool IsActive { get; set; } = true;
    public DateTimeOffset ValidUntilUtc { get; set; }
}

public sealed class FixedAssetEntity
{
    public long Id { get; set; }
    public string AssetTag { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string AssetName { get; set; } = string.Empty;
    public string StoreCode { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string AmcStatus { get; set; } = "Active AMC";
    public string MaintenanceStatus { get; set; } = "Operational"; // Operational | Ticket Open | Under Service
    public DateTimeOffset NextServiceUtc { get; set; }
}

public sealed class SecurityFootfallEventEntity
{
    public long Id { get; set; }
    public string StoreCode { get; set; } = string.Empty;
    public string ZoneName { get; set; } = string.Empty;
    public int HourlyFootfall { get; set; }
    public string AlertType { get; set; } = string.Empty;
    public string Severity { get; set; } = "Info";
    public string Status { get; set; } = "Monitored";
    public DateTimeOffset DetectedUtc { get; set; }
}

public sealed class DepartmentRoutingTicketEntity
{
    public long Id { get; set; }
    public string TicketCode { get; set; } = string.Empty;
    public string RaisedByStore { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string RoutedDepartment { get; set; } = string.Empty;
    public string Priority { get; set; } = "Normal";
    public string Status { get; set; } = "Routed";
    public DateTimeOffset CreatedUtc { get; set; }
}

public sealed class StatutoryFilingEntity
{
    public long Id { get; set; }
    public string FilingCode { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Authority { get; set; } = string.Empty;
    public DateTimeOffset DueDateUtc { get; set; }
    public string Status { get; set; } = "Upcoming"; // Upcoming | Filed
    public string OwnerRole { get; set; } = "CS Compliance";
}

public sealed class QualityInspectionEntity
{
    public long Id { get; set; }
    public string LotCode { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string StyleCode { get; set; } = string.Empty;
    public int SampleSize { get; set; }
    public int DefectCount { get; set; }
    public string Grade { get; set; } = "A+";
    public string Decision { get; set; } = "Pending"; // Pending | Approved | Hold
    public DateTimeOffset InspectedUtc { get; set; }
}

public sealed class OwnBrandProductionBatchEntity
{
    public long Id { get; set; }
    public string BatchCode { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string ManufacturerName { get; set; } = string.Empty;
    public string GeneratedSkuSeries { get; set; } = string.Empty;
    public string GeneratedEanPrefix { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal DirectBillAmount { get; set; }
    public string Status { get; set; } = "In Production (No PO · Direct Bill)";
    public DateTimeOffset CreatedUtc { get; set; }
}

/// <summary>
/// Zone B Retail ERP &amp; FinSys Database (KapsonErpDb).
/// Hosts all 16 enterprise portals' operational tables cleanly separated from Zone A Storefront &amp; Customer Auth.
/// </summary>
public sealed class ErpDbContext(DbContextOptions<ErpDbContext> options) : DbContext(options)
{
    public DbSet<ErpCompanyEntity> Companies => Set<ErpCompanyEntity>();
    public DbSet<ErpBrandMasterEntity> Brands => Set<ErpBrandMasterEntity>();
    public DbSet<ErpOutboxMessageEntity> OutboxMessages => Set<ErpOutboxMessageEntity>();
    public DbSet<PspdAllocationEntity> PspdAllocations => Set<PspdAllocationEntity>();
    public DbSet<MannequinApprovalEntity> MannequinApprovals => Set<MannequinApprovalEntity>();
    public DbSet<StoreLifecycleProjectEntity> StoreProjects => Set<StoreLifecycleProjectEntity>();
    public DbSet<ProcurementOrderEntity> ProcurementOrders => Set<ProcurementOrderEntity>();
    public DbSet<ReplenishmentRuleEntity> ReplenishmentRules => Set<ReplenishmentRuleEntity>();
    public DbSet<FinanceVoucherEntity> FinanceVouchers => Set<FinanceVoucherEntity>();
    public DbSet<FinSysJournalBatchEntity> FinSysJournalInbox => Set<FinSysJournalBatchEntity>();
    public DbSet<FinSysJournalLineEntity> FinSysJournalLines => Set<FinSysJournalLineEntity>();
    public DbSet<FinSysAccountMappingEntity> FinSysAccountMappings => Set<FinSysAccountMappingEntity>();
    public DbSet<CampaignSchemeEntity> Campaigns => Set<CampaignSchemeEntity>();
    public DbSet<FixedAssetEntity> FixedAssets => Set<FixedAssetEntity>();
    public DbSet<SecurityFootfallEventEntity> SecurityEvents => Set<SecurityFootfallEventEntity>();
    public DbSet<DepartmentRoutingTicketEntity> RoutingTickets => Set<DepartmentRoutingTicketEntity>();
    public DbSet<StatutoryFilingEntity> StatutoryFilings => Set<StatutoryFilingEntity>();
    public DbSet<QualityInspectionEntity> QualityChecks => Set<QualityInspectionEntity>();
    public DbSet<OwnBrandProductionBatchEntity> OwnBrandBatches => Set<OwnBrandProductionBatchEntity>();

    // Phase 1 Step 2 — VISPL FinSys Core (F1 Masters, F2 Inventory Masters, F3 Bill-Wise FIFO Stock)
    public DbSet<FinSysLocationEntity> FinSysLocations => Set<FinSysLocationEntity>();
    public DbSet<FinSysAccountEntity> ChartOfAccounts => Set<FinSysAccountEntity>();
    public DbSet<FinSysSeasonEntity> FinSysSeasons => Set<FinSysSeasonEntity>();
    public DbSet<FinSysHsnEntity> FinSysHsnCodes => Set<FinSysHsnEntity>();
    public DbSet<FinSysBrandAttributeMapEntity> FinSysBrandAttributeMaps => Set<FinSysBrandAttributeMapEntity>();
    public DbSet<FinSysItemEntity> FinSysItems => Set<FinSysItemEntity>();
    public DbSet<FinSysStockLotEntity> FinSysStockLots => Set<FinSysStockLotEntity>();
    public DbSet<FinSysStockMovementEntity> FinSysStockMovements => Set<FinSysStockMovementEntity>();

    // Phase 1 Step 3 — Dedicated kapson.com Storefront Admin Controls ([ecom] schema)
    public DbSet<StoreChannelConfigEntity> StoreChannelConfigs => Set<StoreChannelConfigEntity>();
    public DbSet<StoreBrandOnlineRuleEntity> StoreBrandOnlineRules => Set<StoreBrandOnlineRuleEntity>();
    public DbSet<StoreSkuOnlineRuleEntity> StoreSkuOnlineRules => Set<StoreSkuOnlineRuleEntity>();
    public DbSet<OnlinePriceRuleEntity> OnlinePriceRules => Set<OnlinePriceRuleEntity>();

    // Phase 1 Step 5 — Touch POS Counter Billing ([pos] schema)
    public DbSet<PosBillEntity> PosBills => Set<PosBillEntity>();
    public DbSet<PosBillLineEntity> PosBillLines => Set<PosBillLineEntity>();
    public DbSet<ErpUserThemePreferenceEntity> UserThemePreferences => Set<ErpUserThemePreferenceEntity>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<ErpCompanyEntity>(e =>
        {
            e.ToTable("Companies", "org"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.CompanyCode }).IsUnique();
            e.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.CompanyCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.LegalName).HasMaxLength(180).IsRequired();
            e.Property(x => x.BaseCurrency).HasMaxLength(10).IsRequired();
            e.Property(x => x.CurrentFinancialYear).HasMaxLength(20).IsRequired();
        });

        builder.Entity<ErpBrandMasterEntity>(e =>
        {
            e.ToTable("Brands", "merch"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.BrandCode }).IsUnique();
            e.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.BrandCode).HasMaxLength(30).IsRequired();
            e.Property(x => x.BrandName).HasMaxLength(120).IsRequired();
            e.Property(x => x.CountryOfOrigin).HasMaxLength(80).IsRequired();
            e.Property(x => x.OwnershipType).HasMaxLength(30).IsRequired();
            e.Property(x => x.ValuationMethod).HasMaxLength(30).IsRequired();
        });

        builder.Entity<ErpOutboxMessageEntity>(e =>
        {
            e.ToTable("OutboxMessages", "integration"); e.HasKey(x => x.Id);
            e.HasIndex(x => x.ProcessedUtc);
            e.Property(x => x.EventType).HasMaxLength(120).IsRequired();
            e.Property(x => x.PayloadJson).IsRequired();
        });

        builder.Entity<PspdAllocationEntity>(e =>
        {
            e.ToTable("PspdAllocations", "vm"); e.HasKey(x => x.Id);
            e.Property(x => x.FloorSqFt).HasPrecision(18, 2);
            e.Property(x => x.DailyProfitInr).HasPrecision(18, 2);
        });
        builder.Entity<MannequinApprovalEntity>(e =>
        {
            e.ToTable("MannequinApprovals", "vm"); e.HasKey(x => x.Id);
            e.Property(x => x.AiWindowMatchScore).HasPrecision(5, 2);
        });
        builder.Entity<StoreLifecycleProjectEntity>(e => { e.ToTable("StoreLifecycleProjects", "proj"); e.HasKey(x => x.Id); });
        builder.Entity<ProcurementOrderEntity>(e =>
        {
            e.ToTable("ProcurementOrders", "proc"); e.HasKey(x => x.Id);
            e.Property(x => x.TolerancePercent).HasPrecision(6, 2);
            e.Property(x => x.BasicRate).HasPrecision(18, 2);
            e.Property(x => x.Mrp).HasPrecision(18, 2);
        });
        builder.Entity<ReplenishmentRuleEntity>(e => { e.ToTable("ReplenishmentRules", "proc"); e.HasKey(x => x.Id); });
        builder.Entity<FinanceVoucherEntity>(e =>
        {
            e.ToTable("FinanceVouchers", "fin"); e.HasKey(x => x.Id);
            e.Property(x => x.BaseAmount).HasPrecision(18, 2);
            e.Property(x => x.TcsAmount).HasPrecision(18, 2);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
        });
        builder.Entity<FinSysJournalBatchEntity>(e =>
        {
            e.ToTable("JournalInbox", "fin"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.IdempotencyKey }).IsUnique();
            e.HasIndex(x => new { x.TenantKey, x.SourceSystem, x.FinancialYear });
            e.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.IdempotencyKey).HasMaxLength(180).IsRequired();
            e.Property(x => x.SourceSystem).HasMaxLength(40).IsRequired();
            e.Property(x => x.EventType).HasMaxLength(60).IsRequired();
            e.Property(x => x.CompanyCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.FinancialYear).HasMaxLength(24).IsRequired();
            e.Property(x => x.CurrencyCode).HasMaxLength(12).IsRequired();
            e.Property(x => x.SourceReferenceNo).HasMaxLength(120).IsRequired();
            e.Property(x => x.FinSysVoucherNumber).HasMaxLength(80).IsRequired();
            e.Property(x => x.Status).HasMaxLength(32).IsRequired();
            e.Property(x => x.ApprovedBy).HasMaxLength(120).IsRequired();
            e.Property(x => x.TotalDebit).HasPrecision(18, 2);
            e.Property(x => x.TotalCredit).HasPrecision(18, 2);
        });
        builder.Entity<FinSysJournalLineEntity>(e =>
        {
            e.ToTable("JournalLines", "fin"); e.HasKey(x => x.Id);
            e.HasIndex(x => x.BatchId);
            e.Property(x => x.NaturalAccountKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.GlAccountCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.GlAccountName).HasMaxLength(180).IsRequired();
            e.Property(x => x.Direction).HasMaxLength(8).IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.StoreOrLocationCode).HasMaxLength(60);
            e.Property(x => x.DepartmentCode).HasMaxLength(60);
            e.Property(x => x.CostCentreCode).HasMaxLength(60);
            e.Property(x => x.SubLedgerPartyType).HasMaxLength(40);
            e.Property(x => x.SubLedgerPartyCode).HasMaxLength(80);
            e.Property(x => x.Narration).HasMaxLength(300).IsRequired();
        });
        builder.Entity<FinSysAccountMappingEntity>(e =>
        {
            e.ToTable("AccountMappingRules", "fin"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.NaturalAccountKey }).IsUnique();
            e.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.NaturalAccountKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.GlAccountCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.GlAccountName).HasMaxLength(180).IsRequired();
            e.Property(x => x.AccountCategory).HasMaxLength(40).IsRequired();
        });
        builder.Entity<CampaignSchemeEntity>(e =>
        {
            e.ToTable("CampaignSchemes", "mkt"); e.HasKey(x => x.Id);
            e.Property(x => x.DiscountPercent).HasPrecision(6, 2);
        });
        builder.Entity<FixedAssetEntity>(e => { e.ToTable("FixedAssets", "asset"); e.HasKey(x => x.Id); });
        builder.Entity<SecurityFootfallEventEntity>(e => { e.ToTable("SecurityFootfallEvents", "sec"); e.HasKey(x => x.Id); });
        builder.Entity<DepartmentRoutingTicketEntity>(e => { e.ToTable("DepartmentRoutingTickets", "sec"); e.HasKey(x => x.Id); });
        builder.Entity<StatutoryFilingEntity>(e => { e.ToTable("StatutoryFilings", "comp"); e.HasKey(x => x.Id); });
        builder.Entity<QualityInspectionEntity>(e => { e.ToTable("QualityInspections", "comp"); e.HasKey(x => x.Id); });
        builder.Entity<OwnBrandProductionBatchEntity>(e =>
        {
            e.ToTable("OwnBrandProductionBatches", "prod"); e.HasKey(x => x.Id);
            e.Property(x => x.DirectBillAmount).HasPrecision(18, 2);
        });

        builder.Entity<FinSysLocationEntity>(e =>
        {
            e.ToTable("Locations", "inv"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.LocationCode }).IsUnique();
            e.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.LocationCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.Name).HasMaxLength(160).IsRequired();
            e.Property(x => x.LocationType).HasMaxLength(30).IsRequired();
            e.Property(x => x.LocationGroup).HasMaxLength(80).IsRequired();
            e.Property(x => x.City).HasMaxLength(80).IsRequired();
            e.Property(x => x.State).HasMaxLength(80).IsRequired();
            e.Property(x => x.Pincode).HasMaxLength(20).IsRequired();
            e.Property(x => x.Gstin).HasMaxLength(30).IsRequired();
            e.Property(x => x.CostCentreCode).HasMaxLength(60).IsRequired();
        });

        builder.Entity<FinSysAccountEntity>(e =>
        {
            e.ToTable("ChartOfAccounts", "fin"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.AccountCode }).IsUnique();
            e.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.AccountCode).HasMaxLength(30).IsRequired();
            e.Property(x => x.AccountName).HasMaxLength(180).IsRequired();
            e.Property(x => x.AccountType).HasMaxLength(30).IsRequired();
            e.Property(x => x.AccountGroup).HasMaxLength(100).IsRequired();
            e.Property(x => x.Nature).HasMaxLength(8).IsRequired();
            e.Property(x => x.Currency).HasMaxLength(10).IsRequired();
        });

        builder.Entity<FinSysSeasonEntity>(e =>
        {
            e.ToTable("Seasons", "inv"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.SeasonCode }).IsUnique();
            e.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.SeasonCode).HasMaxLength(30).IsRequired();
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.SeasonType).HasMaxLength(40).IsRequired();
        });

        builder.Entity<FinSysHsnEntity>(e =>
        {
            e.ToTable("HsnCodes", "inv"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.Code }).IsUnique();
            e.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.Code).HasMaxLength(20).IsRequired();
            e.Property(x => x.Kind).HasMaxLength(10).IsRequired();
            e.Property(x => x.Description).HasMaxLength(200).IsRequired();
            e.Property(x => x.Chapter).HasMaxLength(20).IsRequired();
            e.Property(x => x.GstRatePercent).HasPrecision(5, 2);
            e.Property(x => x.CessPercent).HasPrecision(5, 2);
        });

        builder.Entity<FinSysBrandAttributeMapEntity>(e =>
        {
            e.ToTable("BrandAttributeMaps", "inv"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.BrandCode, x.AttributeType, x.BrandValue }).IsUnique();
            e.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.BrandCode).HasMaxLength(30).IsRequired();
            e.Property(x => x.AttributeType).HasMaxLength(20).IsRequired();
            e.Property(x => x.BrandValue).HasMaxLength(60).IsRequired();
            e.Property(x => x.KapsonStandardGroup).HasMaxLength(60).IsRequired();
            e.Property(x => x.KapsonValue).HasMaxLength(60).IsRequired();
        });

        builder.Entity<FinSysItemEntity>(e =>
        {
            e.ToTable("Items", "inv"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.SkuCode }).IsUnique();
            e.HasIndex(x => new { x.TenantKey, x.BrandCode });
            e.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.StyleCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.SkuCode).HasMaxLength(60).IsRequired();
            e.Property(x => x.ItemName).HasMaxLength(180).IsRequired();
            e.Property(x => x.ItemKind).HasMaxLength(30).IsRequired();
            e.Property(x => x.BrandCode).HasMaxLength(30).IsRequired();
            e.Property(x => x.SubBrand).HasMaxLength(80).IsRequired();
            e.Property(x => x.Category).HasMaxLength(80).IsRequired();
            e.Property(x => x.SubCategory).HasMaxLength(80).IsRequired();
            e.Property(x => x.ItemGroupCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.Classification).HasMaxLength(20).IsRequired();
            e.Property(x => x.Grade).HasMaxLength(12).IsRequired();
            e.Property(x => x.SeasonCode).HasMaxLength(30).IsRequired();
            e.Property(x => x.Gender).HasMaxLength(30).IsRequired();
            e.Property(x => x.Fabric).HasMaxLength(80).IsRequired();
            e.Property(x => x.Fit).HasMaxLength(50).IsRequired();
            e.Property(x => x.Colour).HasMaxLength(40).IsRequired();
            e.Property(x => x.SizeGroup).HasMaxLength(30).IsRequired();
            e.Property(x => x.Size).HasMaxLength(24).IsRequired();
            e.Property(x => x.EanBarcode).HasMaxLength(40).IsRequired();
            e.Property(x => x.BaseUom).HasMaxLength(20).IsRequired();
            e.Property(x => x.HsnCode).HasMaxLength(20).IsRequired();
            e.Property(x => x.ValuationMethod).HasMaxLength(24).IsRequired();
            e.Property(x => x.GstRatePercent).HasPrecision(5, 2);
            e.Property(x => x.BasicRate).HasPrecision(18, 2);
            e.Property(x => x.Mrp).HasPrecision(18, 2);
            e.Property(x => x.SellingPrice).HasPrecision(18, 2);
            e.Property(x => x.StandardCost).HasPrecision(18, 2);
        });

        builder.Entity<FinSysStockLotEntity>(e =>
        {
            e.ToTable("StockLots", "inv"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.LocationCode, x.SkuCode, x.Status });
            e.HasIndex(x => new { x.TenantKey, x.LotCode, x.LocationCode });
            e.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.LotCode).HasMaxLength(60).IsRequired();
            e.Property(x => x.PurchaseBillNo).HasMaxLength(80).IsRequired();
            e.Property(x => x.LocationCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.SkuCode).HasMaxLength(60).IsRequired();
            e.Property(x => x.StyleCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.BrandCode).HasMaxLength(30).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.CostRate).HasPrecision(18, 2);
            e.Property(x => x.Mrp).HasPrecision(18, 2);
            e.Property(x => x.SellingPrice).HasPrecision(18, 2);
        });

        builder.Entity<FinSysStockMovementEntity>(e =>
        {
            e.ToTable("StockMovements", "inv"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.CreatedUtc });
            e.HasIndex(x => new { x.TenantKey, x.LocationCode, x.SkuCode });
            e.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.DocumentNo).HasMaxLength(60).IsRequired();
            e.Property(x => x.MovementType).HasMaxLength(30).IsRequired();
            e.Property(x => x.LocationCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.CounterpartyLocationCode).HasMaxLength(40);
            e.Property(x => x.SkuCode).HasMaxLength(60).IsRequired();
            e.Property(x => x.LotCode).HasMaxLength(60).IsRequired();
            e.Property(x => x.ReferenceNo).HasMaxLength(80).IsRequired();
            e.Property(x => x.Remarks).HasMaxLength(300).IsRequired();
            e.Property(x => x.CreatedBy).HasMaxLength(100).IsRequired();
            e.Property(x => x.UnitCost).HasPrecision(18, 2);
            e.Property(x => x.Mrp).HasPrecision(18, 2);
        });

        builder.Entity<StoreChannelConfigEntity>(e =>
        {
            e.ToTable("StoreChannelConfigs", "ecom"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.LocationCode }).IsUnique();
            e.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.LocationCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.ServiceablePincodes).HasMaxLength(300).IsRequired();
            e.Property(x => x.CutoffTime).HasMaxLength(20).IsRequired();
        });

        builder.Entity<StoreBrandOnlineRuleEntity>(e =>
        {
            e.ToTable("StoreBrandOnlineRules", "ecom"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.LocationCode, x.BrandCode }).IsUnique();
            e.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.LocationCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.BrandCode).HasMaxLength(30).IsRequired();
        });

        builder.Entity<StoreSkuOnlineRuleEntity>(e =>
        {
            e.ToTable("StoreSkuOnlineRules", "ecom"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.LocationCode, x.SkuCode }).IsUnique();
            e.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.LocationCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.SkuCode).HasMaxLength(60).IsRequired();
        });

        builder.Entity<OnlinePriceRuleEntity>(e =>
        {
            e.ToTable("OnlinePriceRules", "ecom"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.SkuCode, x.LocationCode });
            e.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.SkuCode).HasMaxLength(60).IsRequired();
            e.Property(x => x.LocationCode).HasMaxLength(40);
            e.Property(x => x.OnlineSellingPrice).HasPrecision(18, 2);
        });

        builder.Entity<PosBillEntity>(e =>
        {
            e.ToTable("PosBills", "pos"); e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.BillNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantKey, x.StoreCode, x.BilledUtc });
            e.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            e.Property(x => x.BillNumber).HasMaxLength(60).IsRequired();
            e.Property(x => x.StoreCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.CustomerName).HasMaxLength(140).IsRequired();
            e.Property(x => x.CustomerPhone).HasMaxLength(30).IsRequired();
            e.Property(x => x.TenderMode).HasMaxLength(30).IsRequired();
            e.Property(x => x.PromoCode).HasMaxLength(40);
            e.Property(x => x.Status).HasMaxLength(30).IsRequired();
            e.Property(x => x.CashierName).HasMaxLength(100).IsRequired();
            e.Property(x => x.GrossMrpTotal).HasPrecision(18, 2);
            e.Property(x => x.DiscountTotal).HasPrecision(18, 2);
            e.Property(x => x.TaxableValue).HasPrecision(18, 2);
            e.Property(x => x.GstTotal).HasPrecision(18, 2);
            e.Property(x => x.NetPayable).HasPrecision(18, 2);
            e.Property(x => x.TotalFifoCogs).HasPrecision(18, 2);
            e.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.PosBillId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PosBillLineEntity>(e =>
        {
            e.ToTable("PosBillLines", "pos"); e.HasKey(x => x.Id);
            e.HasIndex(x => x.PosBillId);
            e.Property(x => x.SkuCode).HasMaxLength(60).IsRequired();
            e.Property(x => x.ItemName).HasMaxLength(180).IsRequired();
            e.Property(x => x.LotCode).HasMaxLength(60).IsRequired();
            e.Property(x => x.UnitMrp).HasPrecision(18, 2);
            e.Property(x => x.UnitSellingPrice).HasPrecision(18, 2);
            e.Property(x => x.UnitFifoCost).HasPrecision(18, 2);
            e.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            e.Property(x => x.GstRatePercent).HasPrecision(5, 2);
            e.Property(x => x.LineNetAmount).HasPrecision(18, 2);
        });

        builder.Entity<ErpUserThemePreferenceEntity>(e =>
        {
            e.ToTable("UserThemePreferences", "erp");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenantKey, x.UserKey }).IsUnique();
            e.Property(x => x.TenantKey).HasMaxLength(64).IsRequired();
            e.Property(x => x.UserKey).HasMaxLength(200).IsRequired();
            e.Property(x => x.ThemeKey).HasMaxLength(64).IsRequired();
            e.Property(x => x.CustomPrimaryHex).HasMaxLength(16);
        });
    }
}

public sealed class ErpSeeder(ErpDbContext db, ILogger<ErpSeeder> logger)
{
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        logger.LogInformation("Initializing Enterprise ERP DB (KapsonErpDb) across all 16 portal schemas.");
        await db.Database.EnsureCreatedAsync(ct);

        if (db.Database.IsSqlServer())
        {
            await EnsurePortalSchemasAndTablesAsync(ct);
        }

        var now = DateTimeOffset.UtcNow;

        if (!await db.Companies.AnyAsync(ct))
        {
            db.Companies.Add(new ErpCompanyEntity
            {
                TenantKey = "kapson", CompanyCode = "KAPSON-RETAIL",
                LegalName = "Kapsons Retail Pvt. Ltd.", BaseCurrency = "INR",
                CurrentFinancialYear = "FY2026-27", IsActive = true
            });
            await db.SaveChangesAsync(ct);
        }

        if (!await db.Brands.AnyAsync(ct))
        {
            db.Brands.AddRange(
                new ErpBrandMasterEntity { BrandCode = "TH-US", BrandName = "Tommy Hilfiger", CountryOfOrigin = "United States", OwnershipType = "ThirdParty", ValuationMethod = "FIFO" },
                new ErpBrandMasterEntity { BrandCode = "CK-US", BrandName = "Calvin Klein", CountryOfOrigin = "United States", OwnershipType = "ThirdParty", ValuationMethod = "FIFO" },
                new ErpBrandMasterEntity { BrandCode = "LV-US", BrandName = "Levi's", CountryOfOrigin = "United States", OwnershipType = "ThirdParty", ValuationMethod = "FIFO" },
                new ErpBrandMasterEntity { BrandCode = "PM-DE", BrandName = "Puma", CountryOfOrigin = "Germany", OwnershipType = "ThirdParty", ValuationMethod = "FIFO" },
                new ErpBrandMasterEntity { BrandCode = "KM-IN", BrandName = "Kap Men", CountryOfOrigin = "India", OwnershipType = "OwnBrand", ValuationMethod = "FIFO" },
                new ErpBrandMasterEntity { BrandCode = "KW-IN", BrandName = "Kap Women", CountryOfOrigin = "India", OwnershipType = "OwnBrand", ValuationMethod = "FIFO" },
                new ErpBrandMasterEntity { BrandCode = "KK-IN", BrandName = "KapKids", CountryOfOrigin = "India", OwnershipType = "OwnBrand", ValuationMethod = "FIFO" }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.PspdAllocations.AnyAsync(ct))
        {
            db.PspdAllocations.AddRange(
                new PspdAllocationEntity { StoreCode = "STR-CHD-01", StoreName = "Sector 17 Flagship", BrandSlug = "kap-men", BrandName = "Kap Men", Category = "Tailoring", FloorSqFt = 700, DailyProfitInr = 210, UpdatedUtc = now },
                new PspdAllocationEntity { StoreCode = "STR-CHD-01", StoreName = "Sector 17 Flagship", BrandSlug = "tommy-hilfiger", BrandName = "Tommy Hilfiger", Category = "Upperwear", FloorSqFt = 2000, DailyProfitInr = 160, UpdatedUtc = now },
                new PspdAllocationEntity { StoreCode = "STR-CHD-02", StoreName = "Elante Mall", BrandSlug = "calvin-klein", BrandName = "Calvin Klein", Category = "Outerwear", FloorSqFt = 1100, DailyProfitInr = 295, UpdatedUtc = now },
                new PspdAllocationEntity { StoreCode = "STR-CHD-02", StoreName = "Elante Mall", BrandSlug = "puma", BrandName = "Puma", Category = "Footwear", FloorSqFt = 850, DailyProfitInr = 195, UpdatedUtc = now },
                new PspdAllocationEntity { StoreCode = "STR-LDH-01", StoreName = "Mall Road Ludhiana", BrandSlug = "levis", BrandName = "Levi's", Category = "Denim", FloorSqFt = 900, DailyProfitInr = 152, UpdatedUtc = now }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.MannequinApprovals.AnyAsync(ct))
        {
            db.MannequinApprovals.AddRange(
                new MannequinApprovalEntity { StoreCode = "STR-CHD-02", StoreName = "Elante Mall", BrandName = "Tommy Hilfiger", DisplayZone = "Main Atrium Window A", OutfitTitle = "AW26 Chambray Oxford + Charcoal Chino Look", SubmittedBy = "KPS-VM-1002", Status = "Pending", AiWindowMatchScore = 94.5m, SubmittedUtc = now.AddHours(-3) },
                new MannequinApprovalEntity { StoreCode = "STR-CHD-01", StoreName = "Sector 17 Flagship", BrandName = "Kap Women", DisplayZone = "Front Bay 2", OutfitTitle = "Double-Breasted Camel Trench + Ivory Satin", SubmittedBy = "KPS-VM-1004", Status = "Pending", AiWindowMatchScore = 91.2m, SubmittedUtc = now.AddHours(-6) },
                new MannequinApprovalEntity { StoreCode = "STR-LDH-01", StoreName = "Mall Road Ludhiana", BrandName = "Kap Men", DisplayZone = "Tailoring Podium", OutfitTitle = "Windowpane Wool Blazer Festive Edit", SubmittedBy = "KPS-VM-1005", Status = "Approved", AiWindowMatchScore = 97.0m, SubmittedUtc = now.AddDays(-1) }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.StoreProjects.AnyAsync(ct))
        {
            db.StoreProjects.AddRange(
                new StoreLifecycleProjectEntity { ProjectCode = "PRJ-AMR-26", ProposedCity = "Amritsar", LocationName = "Trilium Mall Flagship", Stage = "Projects", AiLocationScore = 92, CompletionPercent = 78, WeekNumber = 9, OwnerTeam = "Projects & Director", NextCheckpoint = "Week 10: VM Layout & POS Trial Run", DirectorApprovalStatus = "Pending", UpdatedUtc = now },
                new StoreLifecycleProjectEntity { ProjectCode = "BD-PKL-26", ProposedCity = "Panchkula", LocationName = "Sector 9 High Street", Stage = "BD Research", AiLocationScore = 88, CompletionPercent = 35, WeekNumber = 3, OwnerTeam = "Business Development", NextCheckpoint = "Catchment Rent-to-PSPD Sign-off", DirectorApprovalStatus = "Under Review", UpdatedUtc = now },
                new StoreLifecycleProjectEntity { ProjectCode = "PRJ-GGN-26", ProposedCity = "Gurugram", LocationName = "DLF Avenue Express Hub", Stage = "Projects", AiLocationScore = 95, CompletionPercent = 92, WeekNumber = 12, OwnerTeam = "Projects → Operations", NextCheckpoint = "Week 12: Final AI Approval & Handover", DirectorApprovalStatus = "Pending", UpdatedUtc = now }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.ProcurementOrders.AnyAsync(ct))
        {
            db.ProcurementOrders.AddRange(
                new ProcurementOrderEntity { PoNumber = "PO-2026-TH-014", BrandSoNumber = "SO-TH-8841", BrandSlug = "tommy-hilfiger", BrandName = "Tommy Hilfiger", StoreCode = "STR-CHD-01", StyleCode = "KPS-TH-101", OrderedQty = 200, ReceivedQty = 216, TolerancePercent = 12m, BasicRate = 2850, Mrp = 5499, LotCode = "LOT-2611-014", Status = "SO Extracted", CreatedUtc = now.AddDays(-2) },
                new ProcurementOrderEntity { PoNumber = "PO-2026-LV-022", BrandSoNumber = "SO-LV-5102", BrandSlug = "levis", BrandName = "Levi's", StoreCode = "STR-LDH-01", StyleCode = "KPS-LV-301", OrderedQty = 150, ReceivedQty = 185, TolerancePercent = 12m, BasicRate = 2900, Mrp = 5599, LotCode = "LOT-2611-022", Status = "Tolerance Blocked", CreatedUtc = now.AddDays(-1) },
                new ProcurementOrderEntity { PoNumber = "PO-2026-PM-031", BrandSoNumber = "SO-PM-7719", BrandSlug = "puma", BrandName = "Puma", StoreCode = "STR-CHD-02", StyleCode = "KPS-PM-401", OrderedQty = 120, ReceivedQty = 120, TolerancePercent = 10m, BasicRate = 3400, Mrp = 6999, LotCode = "LOT-2611-031", Status = "GRN Posted", CreatedUtc = now.AddDays(-4) }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.ReplenishmentRules.AnyAsync(ct))
        {
            db.ReplenishmentRules.AddRange(
                new ReplenishmentRuleEntity { StoreCode = "STR-CHD-01", BrandName = "Tommy Hilfiger", StyleCode = "KPS-TH-101", ProductName = "Micro-Print Chambray Oxford Shirt", CurrentStock = 8, MinStock = 20, MaxStock = 48, DaysAtLocation = 18, InFreshPeriod = true, WithinWindow = true, ChainSurplus = 14, Status = "Pending" },
                new ReplenishmentRuleEntity { StoreCode = "STR-MOH-01", BrandName = "Kap Men", StyleCode = "KPS-KM-502", ProductName = "Tapered Cotton-Stretch Chino", CurrentStock = 6, MinStock = 18, MaxStock = 40, DaysAtLocation = 52, InFreshPeriod = true, WithinWindow = false, ChainSurplus = 35, Status = "Pending" },
                new ReplenishmentRuleEntity { StoreCode = "STR-JAL-01", BrandName = "Puma", StyleCode = "KPS-PM-401", ProductName = "Smash V2 Leather Court Sneaker", CurrentStock = 4, MinStock = 15, MaxStock = 30, DaysAtLocation = 29, InFreshPeriod = false, WithinWindow = false, ChainSurplus = 0, Status = "Pending" }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.FinanceVouchers.AnyAsync(ct))
        {
            db.FinanceVouchers.AddRange(
                new FinanceVoucherEntity { VoucherNumber = "FIN-PB-261101", VoucherType = "Purchase Bill (Auto TCS)", AccountHead = "2010 · Trade Payables — Brand", Counterparty = "Tommy Hilfiger India Pvt. Ltd.", FinancialYear = "FY2026-27", Currency = "INR", BaseAmount = 615600m, TcsAmount = 615.60m, TotalAmount = 616215.60m, Status = "Posted", PostedUtc = now.AddDays(-2) },
                new FinanceVoucherEntity { VoucherNumber = "FIN-GRNI-261102", VoucherType = "GRNI Accrual", AccountHead = "1310 · Merchandise Inventory (FIFO)", Counterparty = "Puma Sports India", FinancialYear = "FY2026-27", Currency = "INR", BaseAmount = 408000m, TcsAmount = 408.00m, TotalAmount = 408408.00m, Status = "Posted", PostedUtc = now.AddDays(-1) },
                new FinanceVoucherEntity { VoucherNumber = "FIN-POS-261103", VoucherType = "POS Daily Settlement", AccountHead = "4010 · Retail Counter Sales", Counterparty = "STR-CHD-02 Elante Mall", FinancialYear = "FY2026-27", Currency = "INR", BaseAmount = 342800m, TcsAmount = 0m, TotalAmount = 342800m, Status = "Posted", PostedUtc = now.AddHours(-5) }
            );
            await db.SaveChangesAsync(ct);
        }

        // Additive CoA posting rules seed (HRMS Payroll/Loans + Retail Core ERP POS/Procurement/E-Com)
        var existingCoaKeys = (await db.FinSysAccountMappings.AsNoTracking()
            .Where(m => m.TenantKey == "kapson")
            .Select(m => m.NaturalAccountKey)
            .ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var requiredCoaRules = new FinSysAccountMappingEntity[]
        {
            new() { TenantKey = "kapson", NaturalAccountKey = "EXP_SALARY_BASIC", GlAccountCode = "5101", GlAccountName = "Salaries & Wages — Basic", AccountCategory = "Expense", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "EXP_SALARY_HRA", GlAccountCode = "5102", GlAccountName = "House Rent Allowance (HRA)", AccountCategory = "Expense", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "EXP_SALARY_ALLOWANCES", GlAccountCode = "5103", GlAccountName = "Retail Staff Allowances & Conveyance", AccountCategory = "Expense", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "LIAB_PF_PAYABLE", GlAccountCode = "2110", GlAccountName = "Statutory Payable — Provident Fund (EPF)", AccountCategory = "Liability", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "LIAB_ESI_PAYABLE", GlAccountCode = "2111", GlAccountName = "Statutory Payable — ESI", AccountCategory = "Liability", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "LIAB_TDS_SALARY", GlAccountCode = "2112", GlAccountName = "Statutory Payable — TDS on Salaries (Sec 192)", AccountCategory = "Liability", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "LIAB_OTHER_DEDUCTIONS", GlAccountCode = "2119", GlAccountName = "Payroll Deductions Clearing", AccountCategory = "Liability", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "LIAB_SALARY_NET", GlAccountCode = "2101", GlAccountName = "Net Salaries Payable", AccountCategory = "Liability", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "ASSET_EMP_LOAN", GlAccountCode = "1251", GlAccountName = "Employee Loans Receivable", AccountCategory = "Asset", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "ASSET_EMP_ADVANCE", GlAccountCode = "1252", GlAccountName = "Employee Salary Advances", AccountCategory = "Asset", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "CASH_BANK_CLEARING", GlAccountCode = "1010", GlAccountName = "HDFC Corporate Salary & Disbursement Bank", AccountCategory = "Asset", IsActive = true },
            // Retail Core ERP Accounting Streams (Phase 4)
            new() { TenantKey = "kapson", NaturalAccountKey = "INV_MERCHANDISE_FIFO", GlAccountCode = "1310", GlAccountName = "Merchandise Inventory (FIFO)", AccountCategory = "Asset", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "TAX_TCS_01_CONTROL", GlAccountCode = "2140", GlAccountName = "TCS 0.1% Control (Sec 206C(1H))", AccountCategory = "Liability", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "AP_BRAND_VENDOR", GlAccountCode = "2010", GlAccountName = "Trade Payables — Brand & Maker", AccountCategory = "Liability", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "CASH_POS_CLEARING", GlAccountCode = "1020", GlAccountName = "Store POS Tender Clearing (Cash/Card/UPI)", AccountCategory = "Asset", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "AR_ECOM_PG_SETTLEMENT", GlAccountCode = "1120", GlAccountName = "Online PG Settlement Receivable (kapson.com)", AccountCategory = "Asset", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "REV_RETAIL_POS_SALES", GlAccountCode = "4010", GlAccountName = "Retail Counter Sales", AccountCategory = "Revenue", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "REV_ONLINE_STORE_SALES", GlAccountCode = "4020", GlAccountName = "kapson.com E-Commerce Sales", AccountCategory = "Revenue", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "TAX_OUTPUT_GST", GlAccountCode = "2130", GlAccountName = "Output GST Payable (CGST/SGST/IGST)", AccountCategory = "Liability", IsActive = true },
            new() { TenantKey = "kapson", NaturalAccountKey = "EXP_COGS_FIFO", GlAccountCode = "5010", GlAccountName = "Cost of Goods Sold (FIFO Lot Valuation)", AccountCategory = "Expense", IsActive = true }
        };

        var missingCoaRules = requiredCoaRules.Where(r => !existingCoaKeys.Contains(r.NaturalAccountKey)).ToList();
        if (missingCoaRules.Count > 0)
        {
            db.FinSysAccountMappings.AddRange(missingCoaRules);
            await db.SaveChangesAsync(ct);
        }

        if (!await db.Campaigns.AnyAsync(ct))
        {
            db.Campaigns.AddRange(
                new CampaignSchemeEntity { CampaignCode = "CMP-AW26-FSH", Name = "Autumn/Winter Fashion Privilege", Classification = "Fashion", DiscountPercent = 25m, PromoCode = "AWFASHION25", Channel = "Omnichannel (Web + POS)", IsActive = true, ValidUntilUtc = now.AddDays(45) },
                new CampaignSchemeEntity { CampaignCode = "CMP-CORE-PRIV", Name = "Kapson Core Essentials Privilege", Classification = "Core", DiscountPercent = 10m, PromoCode = "KAPSON10", Channel = "Omnichannel (Web + POS)", IsActive = true, ValidUntilUtc = now.AddDays(90) }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.FixedAssets.AnyAsync(ct))
        {
            db.FixedAssets.AddRange(
                new FixedAssetEntity { AssetTag = "AST-CHD01-AC04", Category = "HVAC / AC", AssetName = "Daikin 5-Ton Cassette AC (Bay 2)", StoreCode = "STR-CHD-01", SerialNumber = "DK-9910248", AmcStatus = "Active AMC", MaintenanceStatus = "Ticket Open", NextServiceUtc = now.AddDays(12) },
                new FixedAssetEntity { AssetTag = "AST-CHD02-POS03", Category = "POS Terminal", AssetName = "Epson Touch POS + Barcode Scanner #3", StoreCode = "STR-CHD-02", SerialNumber = "EP-448219", AmcStatus = "Active AMC", MaintenanceStatus = "Operational", NextServiceUtc = now.AddDays(40) },
                new FixedAssetEntity { AssetTag = "AST-HQ-SRV01", Category = "IT Infrastructure", AssetName = "Mohali HQ Replication & FTP Gateway", StoreCode = "HQ-MOH", SerialNumber = "DL-772109", AmcStatus = "Active AMC", MaintenanceStatus = "Operational", NextServiceUtc = now.AddDays(28) }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.SecurityEvents.AnyAsync(ct))
        {
            db.SecurityEvents.AddRange(
                new SecurityFootfallEventEntity { StoreCode = "STR-CHD-02", ZoneName = "Main Entrance & Denim Wall", HourlyFootfall = 184, AlertType = "Peak Footfall Surge (+32%)", Severity = "Info", Status = "Active", DetectedUtc = now.AddMinutes(-25) },
                new SecurityFootfallEventEntity { StoreCode = "STR-CHD-01", ZoneName = "Trial Room Corridor B", HourlyFootfall = 62, AlertType = "AI Object Tag Mismatch Alert", Severity = "Warning", Status = "Reviewing", DetectedUtc = now.AddMinutes(-50) },
                new SecurityFootfallEventEntity { StoreCode = "STR-DEL-DS1", ZoneName = "KAPSONS NOW Dispatch Dock", HourlyFootfall = 28, AlertType = "After-Hours Gate Scan Verified", Severity = "Info", Status = "Cleared", DetectedUtc = now.AddHours(-2) }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.RoutingTickets.AnyAsync(ct))
        {
            db.RoutingTickets.AddRange(
                new DepartmentRoutingTicketEntity { TicketCode = "REQ-2611-01", RaisedByStore = "STR-CHD-01", Summary = "Bay 2 AC compressor tripping during afternoon peak", RoutedDepartment = "Asset Management", Priority = "High", Status = "Routed", CreatedUtc = now.AddHours(-4) },
                new DepartmentRoutingTicketEntity { TicketCode = "REQ-2611-02", RaisedByStore = "STR-LDH-01", Summary = "Levi's PO-2026-LV-022 arrived 23% above PO quantity", RoutedDepartment = "Procurement & ERP", Priority = "High", Status = "Routed", CreatedUtc = now.AddHours(-2) }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.StatutoryFilings.AnyAsync(ct))
        {
            db.StatutoryFilings.AddRange(
                new StatutoryFilingEntity { FilingCode = "CS-GST-NOV26", Category = "Indirect Tax", Title = "GSTR-3B Monthly Multi-State Return (PB/CH/DL)", Authority = "GSTN", DueDateUtc = now.AddDays(18), Status = "Upcoming", OwnerRole = "Accounts & CS" },
                new StatutoryFilingEntity { FilingCode = "CS-TCS-Q3", Category = "Direct Tax", Title = "Form 27EQ Quarterly TCS Statement (Brand Purchases)", Authority = "Income Tax India", DueDateUtc = now.AddDays(34), Status = "Upcoming", OwnerRole = "FinSys Tax Desk" },
                new StatutoryFilingEntity { FilingCode = "CS-MCA-BM04", Category = "Company Secretarial", Title = "Q3 Board Meeting Agenda & New-Store Lease Ratification", Authority = "MCA / ROC", DueDateUtc = now.AddDays(10), Status = "Upcoming", OwnerRole = "Company Secretary" }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.QualityChecks.AnyAsync(ct))
        {
            db.QualityChecks.AddRange(
                new QualityInspectionEntity { LotCode = "LOT-2611-014", BrandName = "Tommy Hilfiger", StyleCode = "KPS-TH-101", SampleSize = 25, DefectCount = 0, Grade = "A+", Decision = "Approved", InspectedUtc = now.AddHours(-8) },
                new QualityInspectionEntity { LotCode = "LOT-2611-KM88", BrandName = "Kap Men", StyleCode = "KPS-KM-501", SampleSize = 20, DefectCount = 1, Grade = "A", Decision = "Pending", InspectedUtc = now.AddHours(-2) }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.OwnBrandBatches.AnyAsync(ct))
        {
            db.OwnBrandBatches.AddRange(
                new OwnBrandProductionBatchEntity { BatchCode = "PRD-KM-2611", BrandName = "Kap Men", Category = "Tailoring", ManufacturerName = "Ludhiana Heritage Mills (In-House Direct Bill)", GeneratedSkuSeries = "KPS-KM-2611-001..250", GeneratedEanPrefix = "8904120501", Quantity = 250, DirectBillAmount = 725000m, Status = "Direct Bill Received (No PO per AU-05)", CreatedUtc = now.AddDays(-3) },
                new OwnBrandProductionBatchEntity { BatchCode = "PRD-KK-2612", BrandName = "KapKids", Category = "Occasion", ManufacturerName = "Jaipur Junior Atelier (In-House Direct Bill)", GeneratedSkuSeries = "KPS-KK-2612-001..400", GeneratedEanPrefix = "8904120701", Quantity = 400, DirectBillAmount = 340000m, Status = "Auto EAN Generated · Cutting", CreatedUtc = now.AddDays(-1) }
            );
            await db.SaveChangesAsync(ct);
        }

        await SeedFinSysCoreAsync(now, ct);
        await SeedStorefrontAdminAsync(now, ct);
    }

    private async Task SeedStorefrontAdminAsync(DateTimeOffset now, CancellationToken ct)
    {
        if (!await db.StoreChannelConfigs.AnyAsync(ct))
        {
            db.StoreChannelConfigs.AddRange(
                new StoreChannelConfigEntity { LocationCode = "STR-CHD-01", ShowOnWebsite = true, AllowClickAndCollect = true, AllowKapsonsNow = false, ServiceablePincodes = "160017,160018,160019,160022", CutoffTime = "20:00", DisplayOrder = 1, UpdatedUtc = now },
                new StoreChannelConfigEntity { LocationCode = "STR-CHD-02", ShowOnWebsite = true, AllowClickAndCollect = true, AllowKapsonsNow = true, ServiceablePincodes = "160002,160003,160020,160036", CutoffTime = "21:30", DisplayOrder = 2, UpdatedUtc = now },
                new StoreChannelConfigEntity { LocationCode = "STR-LDH-01", ShowOnWebsite = true, AllowClickAndCollect = true, AllowKapsonsNow = false, ServiceablePincodes = "141001,141002,141008", CutoffTime = "20:00", DisplayOrder = 3, UpdatedUtc = now },
                new StoreChannelConfigEntity { LocationCode = "STR-ASR-01", ShowOnWebsite = true, AllowClickAndCollect = true, AllowKapsonsNow = false, ServiceablePincodes = "143001,143006", CutoffTime = "19:30", DisplayOrder = 4, UpdatedUtc = now },
                new StoreChannelConfigEntity { LocationCode = "STR-DEL-DS1", ShowOnWebsite = true, AllowClickAndCollect = true, AllowKapsonsNow = true, ServiceablePincodes = "110048,110017,110019,110024", CutoffTime = "22:30", DisplayOrder = 5, UpdatedUtc = now }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.StoreBrandOnlineRules.AnyAsync(ct))
        {
            var storeCodes = new[] { "STR-CHD-01", "STR-CHD-02", "STR-LDH-01", "STR-ASR-01", "STR-DEL-DS1" };
            var brandCodes = new[] { "TH-US", "CK-US", "LV-US", "PM-DE", "KM-IN", "KW-IN", "KK-IN" };
            var rules = new List<StoreBrandOnlineRuleEntity>();
            foreach (var st in storeCodes)
            {
                foreach (var br in brandCodes)
                {
                    // Realistic curation: South Delhi KAPSONS NOW focuses on TH/CK/LV/PM + Kap Men; Amritsar hides CK online
                    var enabled = !(st == "STR-ASR-01" && br == "CK-US") && !(st == "STR-DEL-DS1" && br == "KK-IN");
                    rules.Add(new StoreBrandOnlineRuleEntity { LocationCode = st, BrandCode = br, IsEnabledOnline = enabled, UpdatedUtc = now });
                }
            }
            db.StoreBrandOnlineRules.AddRange(rules);
            await db.SaveChangesAsync(ct);
        }

        if (!await db.OnlinePriceRules.AnyAsync(ct))
        {
            var today = DateOnly.FromDateTime(now.UtcDateTime);
            db.OnlinePriceRules.AddRange(
                // Chain-wide online markdown on Fashion item (25% off, within 45% Fashion cap)
                new OnlinePriceRuleEntity { SkuCode = "KPS-CK-10003-BLK-M", LocationCode = null, OnlineSellingPrice = 3499m, EffectiveFrom = today.AddDays(-5), EffectiveTo = today.AddDays(30), IsActive = true, UpdatedUtc = now },
                // Store-specific KAPSONS NOW South Delhi drop price on Puma Sneaker (17% off, within 45% Fashion cap)
                new OnlinePriceRuleEntity { SkuCode = "KPS-PM-10005-BLK-UK8", LocationCode = "STR-DEL-DS1", OnlineSellingPrice = 7499m, EffectiveFrom = today.AddDays(-2), EffectiveTo = today.AddDays(15), IsActive = true, UpdatedUtc = now },
                // Chain-wide Core privilege price (10% off, within 15% Core cap)
                new OnlinePriceRuleEntity { SkuCode = "KPS-TH-10001-NVY-M", LocationCode = null, OnlineSellingPrice = 5849m, EffectiveFrom = today.AddDays(-1), EffectiveTo = today.AddDays(45), IsActive = true, UpdatedUtc = now }
            );
            await db.SaveChangesAsync(ct);
        }
    }

    private async Task SeedFinSysCoreAsync(DateTimeOffset now, CancellationToken ct)
    {
        if (!await db.FinSysLocations.AnyAsync(ct))
        {
            db.FinSysLocations.AddRange(
                new FinSysLocationEntity { LocationCode = "WH-MOH-01", Name = "Mohali Central Warehouse", LocationType = "Warehouse", LocationGroup = "Central Distribution", City = "Mohali", State = "Punjab", Pincode = "160055", Gstin = "03AAACK1234A1Z5", CostCentreCode = "CC-WH-MOH-01", IsActive = true },
                new FinSysLocationEntity { LocationCode = "STR-CHD-01", Name = "Kapsons — Sector 17 Flagship", LocationType = "Store", LocationGroup = "Tricity Flagships", City = "Chandigarh", State = "Chandigarh", Pincode = "160017", Gstin = "04AAACK1234A1Z3", CostCentreCode = "CC-STR-CHD-01", IsActive = true },
                new FinSysLocationEntity { LocationCode = "STR-CHD-02", Name = "Kapsons — Elante Mall", LocationType = "Store", LocationGroup = "Tricity Flagships", City = "Chandigarh", State = "Chandigarh", Pincode = "160002", Gstin = "04AAACK1234A1Z3", CostCentreCode = "CC-STR-CHD-02", IsActive = true },
                new FinSysLocationEntity { LocationCode = "STR-LDH-01", Name = "Kapsons — Pavilion Mall Ludhiana", LocationType = "Store", LocationGroup = "Punjab Retail", City = "Ludhiana", State = "Punjab", Pincode = "141001", Gstin = "03AAACK1234A1Z5", CostCentreCode = "CC-STR-LDH-01", IsActive = true },
                new FinSysLocationEntity { LocationCode = "STR-ASR-01", Name = "Kapsons — Mall Road Amritsar", LocationType = "Store", LocationGroup = "Punjab Retail", City = "Amritsar", State = "Punjab", Pincode = "143001", Gstin = "03AAACK1234A1Z5", CostCentreCode = "CC-STR-ASR-01", IsActive = true },
                new FinSysLocationEntity { LocationCode = "STR-DEL-DS1", Name = "KAPSONS NOW — South Delhi Hub", LocationType = "DarkStore", LocationGroup = "NCR Quick Commerce", City = "New Delhi", State = "Delhi", Pincode = "110048", Gstin = "07AAACK1234A1Z7", CostCentreCode = "CC-STR-DEL-DS1", IsActive = true }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.ChartOfAccounts.AnyAsync(ct))
        {
            db.ChartOfAccounts.AddRange(
                new FinSysAccountEntity { AccountCode = "1010", AccountName = "HDFC Corporate Operating & Salary Bank", AccountType = "Asset", AccountGroup = "Cash & Bank", Level = 2, Nature = "Dr", Currency = "INR", IsPostable = true, IsActive = true },
                new FinSysAccountEntity { AccountCode = "1020", AccountName = "Store POS Tender Clearing (Cash/Card/UPI)", AccountType = "Asset", AccountGroup = "Cash & Bank", Level = 2, Nature = "Dr", Currency = "INR", IsPostable = true, IsActive = true },
                new FinSysAccountEntity { AccountCode = "1120", AccountName = "Online Payment Gateway Receivable (kapson.com)", AccountType = "Asset", AccountGroup = "Accounts Receivable", Level = 2, Nature = "Dr", Currency = "INR", IsPostable = true, IsActive = true },
                new FinSysAccountEntity { AccountCode = "1251", AccountName = "TCS Input Credit Receivable (Sec 206C(1H))", AccountType = "Asset", AccountGroup = "Tax Receivables", Level = 2, Nature = "Dr", Currency = "INR", IsPostable = true, IsActive = true },
                new FinSysAccountEntity { AccountCode = "1310", AccountName = "Merchandise Inventory — Retail FIFO", AccountType = "Asset", AccountGroup = "Inventory", Level = 2, Nature = "Dr", Currency = "INR", IsPostable = true, IsActive = true },
                new FinSysAccountEntity { AccountCode = "2010", AccountName = "Trade Payables — Brands & Manufacturers", AccountType = "Liability", AccountGroup = "Accounts Payable", Level = 2, Nature = "Cr", Currency = "INR", IsPostable = true, IsActive = true },
                new FinSysAccountEntity { AccountCode = "2020", AccountName = "Goods Received Not Invoiced (GRNI)", AccountType = "Liability", AccountGroup = "Current Liabilities", Level = 2, Nature = "Cr", Currency = "INR", IsPostable = true, IsActive = true },
                new FinSysAccountEntity { AccountCode = "2130", AccountName = "Output GST Payable (CGST/SGST/IGST)", AccountType = "Liability", AccountGroup = "Tax Payables", Level = 2, Nature = "Cr", Currency = "INR", IsPostable = true, IsActive = true },
                new FinSysAccountEntity { AccountCode = "2140", AccountName = "TCS 0.1% Control Account", AccountType = "Liability", AccountGroup = "Tax Payables", Level = 2, Nature = "Cr", Currency = "INR", IsPostable = true, IsActive = true },
                new FinSysAccountEntity { AccountCode = "2150", AccountName = "Customer Loyalty Points Liability", AccountType = "Liability", AccountGroup = "Deferred Revenue", Level = 2, Nature = "Cr", Currency = "INR", IsPostable = true, IsActive = true },
                new FinSysAccountEntity { AccountCode = "3010", AccountName = "Share Capital & Retained Earnings", AccountType = "Equity", AccountGroup = "Equity", Level = 1, Nature = "Cr", Currency = "INR", IsPostable = true, IsActive = true },
                new FinSysAccountEntity { AccountCode = "4010", AccountName = "Retail Counter Sales (Store POS)", AccountType = "Revenue", AccountGroup = "Operating Revenue", Level = 2, Nature = "Cr", Currency = "INR", IsPostable = true, IsActive = true },
                new FinSysAccountEntity { AccountCode = "4020", AccountName = "kapson.com Online & KAPSONS NOW Sales", AccountType = "Revenue", AccountGroup = "Operating Revenue", Level = 2, Nature = "Cr", Currency = "INR", IsPostable = true, IsActive = true },
                new FinSysAccountEntity { AccountCode = "4090", AccountName = "Promotional Discounts & Markdowns", AccountType = "Revenue", AccountGroup = "Sales Deductions", Level = 2, Nature = "Dr", Currency = "INR", IsPostable = true, IsActive = true },
                new FinSysAccountEntity { AccountCode = "5010", AccountName = "Cost of Goods Sold — FIFO Lot Valuation", AccountType = "Expense", AccountGroup = "Direct Costs", Level = 2, Nature = "Dr", Currency = "INR", IsPostable = true, IsActive = true },
                new FinSysAccountEntity { AccountCode = "5101", AccountName = "Store & HQ Payroll Expenses", AccountType = "Expense", AccountGroup = "Employee Costs", Level = 2, Nature = "Dr", Currency = "INR", IsPostable = true, IsActive = true },
                new FinSysAccountEntity { AccountCode = "5201", AccountName = "Store Rent, CAM & Mall Occupancy", AccountType = "Expense", AccountGroup = "Operating Expenses", Level = 2, Nature = "Dr", Currency = "INR", IsPostable = true, IsActive = true }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.FinSysSeasons.AnyAsync(ct))
        {
            db.FinSysSeasons.AddRange(
                new FinSysSeasonEntity { SeasonCode = "AW26", Name = "Autumn / Winter 2026", SeasonType = "Autumn/Winter", FreshWindowStart = new DateOnly(2026, 9, 1), FreshWindowEnd = new DateOnly(2027, 1, 31), IsActive = true },
                new FinSysSeasonEntity { SeasonCode = "SS26", Name = "Spring / Summer 2026", SeasonType = "Spring/Summer", FreshWindowStart = new DateOnly(2026, 3, 1), FreshWindowEnd = new DateOnly(2026, 8, 31), IsActive = true },
                new FinSysSeasonEntity { SeasonCode = "CORE", Name = "Core — Never Out of Stock", SeasonType = "Core", FreshWindowStart = new DateOnly(2026, 4, 1), FreshWindowEnd = new DateOnly(2027, 3, 31), IsActive = true },
                new FinSysSeasonEntity { SeasonCode = "FEST26", Name = "Festive & Wedding 2026", SeasonType = "Festive", FreshWindowStart = new DateOnly(2026, 10, 1), FreshWindowEnd = new DateOnly(2026, 12, 31), IsActive = true }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.FinSysHsnCodes.AnyAsync(ct))
        {
            db.FinSysHsnCodes.AddRange(
                new FinSysHsnEntity { Code = "6105", Kind = "HSN", Description = "Men's / Boys' Knitted Polo & Casual Shirts", Chapter = "61", GstRatePercent = 12m, CessPercent = 0m, IsActive = true },
                new FinSysHsnEntity { Code = "6109", Kind = "HSN", Description = "T-Shirts, Singlets & Knitted Tops", Chapter = "61", GstRatePercent = 5m, CessPercent = 0m, IsActive = true },
                new FinSysHsnEntity { Code = "6203", Kind = "HSN", Description = "Men's Suits, Blazers, Trousers & Denim", Chapter = "62", GstRatePercent = 12m, CessPercent = 0m, IsActive = true },
                new FinSysHsnEntity { Code = "6204", Kind = "HSN", Description = "Women's Dresses, Ethnic & Tailored Wear", Chapter = "62", GstRatePercent = 12m, CessPercent = 0m, IsActive = true },
                new FinSysHsnEntity { Code = "6205", Kind = "HSN", Description = "Men's Woven Formal & Casual Shirts", Chapter = "62", GstRatePercent = 12m, CessPercent = 0m, IsActive = true },
                new FinSysHsnEntity { Code = "6403", Kind = "HSN", Description = "Footwear & Sneakers", Chapter = "64", GstRatePercent = 18m, CessPercent = 0m, IsActive = true }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.FinSysBrandAttributeMaps.AnyAsync(ct))
        {
            db.FinSysBrandAttributeMaps.AddRange(
                new FinSysBrandAttributeMapEntity { BrandCode = "TH-US", AttributeType = "Size", BrandValue = "06", KapsonStandardGroup = "UK/IN", KapsonValue = "S", IsActive = true },
                new FinSysBrandAttributeMapEntity { BrandCode = "TH-US", AttributeType = "Size", BrandValue = "08", KapsonStandardGroup = "UK/IN", KapsonValue = "M", IsActive = true },
                new FinSysBrandAttributeMapEntity { BrandCode = "TH-US", AttributeType = "Size", BrandValue = "10", KapsonStandardGroup = "UK/IN", KapsonValue = "L", IsActive = true },
                new FinSysBrandAttributeMapEntity { BrandCode = "TH-US", AttributeType = "Colour", BrandValue = "DW5", KapsonStandardGroup = "Colour Wheel", KapsonValue = "Navy", IsActive = true },
                new FinSysBrandAttributeMapEntity { BrandCode = "LV-US", AttributeType = "Size", BrandValue = "32/32", KapsonStandardGroup = "Waist", KapsonValue = "32", IsActive = true },
                new FinSysBrandAttributeMapEntity { BrandCode = "LV-US", AttributeType = "Colour", BrandValue = "IND-04", KapsonStandardGroup = "Colour Wheel", KapsonValue = "Indigo", IsActive = true },
                new FinSysBrandAttributeMapEntity { BrandCode = "PM-DE", AttributeType = "Size", BrandValue = "UK8", KapsonStandardGroup = "Footwear UK/IN", KapsonValue = "UK8 / IN42", IsActive = true },
                new FinSysBrandAttributeMapEntity { BrandCode = "PM-DE", AttributeType = "Colour", BrandValue = "PBLK", KapsonStandardGroup = "Colour Wheel", KapsonValue = "Black", IsActive = true }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.FinSysItems.AnyAsync(ct))
        {
            db.FinSysItems.AddRange(
                new FinSysItemEntity { ProductNumber = 10001, StyleCode = "GS-10001", SkuCode = "KPS-TH-10001-NVY-M", ItemName = "Tommy Hilfiger Heritage Oxford Shirt", ItemKind = "Garment", BrandCode = "TH-US", SubBrand = "TH Classic", Category = "Shirts", SubCategory = "Casual Shirts", ItemGroupCode = "FG-MEN", Classification = "Core", Grade = "A+", SeasonCode = "CORE", Gender = "Men", Fabric = "100% Organic Cotton", Fit = "Slim Fit", Colour = "Navy", SizeGroup = "UK/IN", Size = "M", EanBarcode = "8720115100012", BaseUom = "Pcs", Moq = 6, HsnCode = "6205", GstRatePercent = 12m, BasicRate = 3100m, Mrp = 6499m, SellingPrice = 6499m, StandardCost = 3100m, ValuationMethod = "FIFO", ReorderLevel = 10, MinStock = 6, MaxStock = 40, IsActive = true, UpdatedUtc = now.AddDays(-12) },
                new FinSysItemEntity { ProductNumber = 10002, StyleCode = "GS-10002", SkuCode = "KPS-TH-10002-WHT-L", ItemName = "Tommy Hilfiger Tipped Pique Polo", ItemKind = "Garment", BrandCode = "TH-US", SubBrand = "TH Sport", Category = "Polos", SubCategory = "Knitted Polos", ItemGroupCode = "FG-MEN", Classification = "Core", Grade = "A+", SeasonCode = "CORE", Gender = "Men", Fabric = "Cotton Pique 220 GSM", Fit = "Regular Fit", Colour = "White", SizeGroup = "UK/IN", Size = "L", EanBarcode = "8720115100029", BaseUom = "Pcs", Moq = 6, HsnCode = "6105", GstRatePercent = 12m, BasicRate = 2450m, Mrp = 4999m, SellingPrice = 4999m, StandardCost = 2450m, ValuationMethod = "FIFO", ReorderLevel = 12, MinStock = 6, MaxStock = 45, IsActive = true, UpdatedUtc = now.AddDays(-10) },
                new FinSysItemEntity { ProductNumber = 10003, StyleCode = "GS-10003", SkuCode = "KPS-CK-10003-BLK-M", ItemName = "Calvin Klein Monogram Crew Tee", ItemKind = "Garment", BrandCode = "CK-US", SubBrand = "CK Jeans", Category = "T-Shirts", SubCategory = "Graphic Tees", ItemGroupCode = "FG-MEN", Classification = "Fashion", Grade = "A", SeasonCode = "AW26", Gender = "Men", Fabric = "Jersey Cotton 190 GSM", Fit = "Slim Fit", Colour = "Black", SizeGroup = "UK/IN", Size = "M", EanBarcode = "8719852100034", BaseUom = "Pcs", Moq = 6, HsnCode = "6109", GstRatePercent = 5m, BasicRate = 1850m, Mrp = 3999m, SellingPrice = 3499m, StandardCost = 1850m, ValuationMethod = "FIFO", ReorderLevel = 8, MinStock = 4, MaxStock = 36, IsActive = true, UpdatedUtc = now.AddDays(-8) },
                new FinSysItemEntity { ProductNumber = 10004, StyleCode = "GS-10004", SkuCode = "KPS-LV-10004-IND-32", ItemName = "Levi's 511 Slim Tapered Selvedge Denim", ItemKind = "Garment", BrandCode = "LV-US", SubBrand = "Red Tab", Category = "Denim", SubCategory = "Slim Jeans", ItemGroupCode = "FG-DENIM", Classification = "Core", Grade = "A+", SeasonCode = "CORE", Gender = "Men", Fabric = "12oz Stretch Denim", Fit = "Slim Tapered", Colour = "Indigo", SizeGroup = "Waist", Size = "32", EanBarcode = "5400898100047", BaseUom = "Pcs", Moq = 8, HsnCode = "6203", GstRatePercent = 12m, BasicRate = 2300m, Mrp = 4799m, SellingPrice = 4799m, StandardCost = 2300m, ValuationMethod = "FIFO", ReorderLevel = 10, MinStock = 6, MaxStock = 50, IsActive = true, UpdatedUtc = now.AddDays(-18) },
                new FinSysItemEntity { ProductNumber = 10005, StyleCode = "GS-10005", SkuCode = "KPS-PM-10005-BLK-UK8", ItemName = "Puma RS-X Efekt Heritage Sneaker", ItemKind = "Garment", BrandCode = "PM-DE", SubBrand = "Puma Select", Category = "Footwear", SubCategory = "Sneakers", ItemGroupCode = "FG-FOOT", Classification = "Fashion", Grade = "A", SeasonCode = "AW26", Gender = "Unisex", Fabric = "Mesh & Suede", Fit = "Standard", Colour = "Black", SizeGroup = "Footwear UK/IN", Size = "UK8 / IN42", EanBarcode = "4065452100051", BaseUom = "Pcs", Moq = 4, HsnCode = "6403", GstRatePercent = 18m, BasicRate = 4100m, Mrp = 8999m, SellingPrice = 7999m, StandardCost = 4100m, ValuationMethod = "FIFO", ReorderLevel = 6, MinStock = 3, MaxStock = 24, IsActive = true, UpdatedUtc = now.AddDays(-5) },
                new FinSysItemEntity { ProductNumber = 10006, StyleCode = "GS-10006", SkuCode = "KPS-KM-10006-OLV-L", ItemName = "Kap Men Tailored Linen Nehru Jacket", ItemKind = "Garment", BrandCode = "KM-IN", SubBrand = "Kap Men Festive", Category = "Ethnic & Tailoring", SubCategory = "Nehru Jackets", ItemGroupCode = "FG-OWN", Classification = "Fashion", Grade = "A+", SeasonCode = "FEST26", Gender = "Men", Fabric = "Pure Belgian Linen", Fit = "Tailored Fit", Colour = "Olive", SizeGroup = "UK/IN", Size = "L", EanBarcode = "8904120100061", BaseUom = "Pcs", Moq = 10, HsnCode = "6203", GstRatePercent = 12m, BasicRate = 2150m, Mrp = 5499m, SellingPrice = 4999m, StandardCost = 2150m, ValuationMethod = "FIFO", ReorderLevel = 8, MinStock = 4, MaxStock = 30, IsActive = true, UpdatedUtc = now.AddDays(-4) },
                new FinSysItemEntity { ProductNumber = 10007, StyleCode = "GS-10007", SkuCode = "KPS-KW-10007-MRN-M", ItemName = "Kap Women Chanderi Silk Festive Kurta Set", ItemKind = "Garment", BrandCode = "KW-IN", SubBrand = "Kap Women Studio", Category = "Women Ethnic", SubCategory = "Kurta Sets", ItemGroupCode = "FG-OWN", Classification = "Fashion", Grade = "A+", SeasonCode = "FEST26", Gender = "Women", Fabric = "Chanderi Silk Blend", Fit = "A-Line", Colour = "Maroon", SizeGroup = "UK/IN", Size = "M", EanBarcode = "8904120100078", BaseUom = "Pcs", Moq = 8, HsnCode = "6204", GstRatePercent = 12m, BasicRate = 2400m, Mrp = 5999m, SellingPrice = 5499m, StandardCost = 2400m, ValuationMethod = "FIFO", ReorderLevel = 8, MinStock = 4, MaxStock = 28, IsActive = true, UpdatedUtc = now.AddDays(-3) },
                new FinSysItemEntity { ProductNumber = 10008, StyleCode = "GS-10008", SkuCode = "KPS-KK-10008-SKY-6Y", ItemName = "KapKids Embroidered Festive Bundi Set", ItemKind = "Garment", BrandCode = "KK-IN", SubBrand = "KapKids Occasion", Category = "Kids Wear", SubCategory = "Festive Sets", ItemGroupCode = "FG-OWN", Classification = "Fashion", Grade = "A", SeasonCode = "FEST26", Gender = "Kids", Fabric = "Cotton Silk", Fit = "Comfort Fit", Colour = "Sky Blue", SizeGroup = "Kids Age", Size = "6Y", EanBarcode = "8904120100085", BaseUom = "Pcs", Moq = 10, HsnCode = "6203", GstRatePercent = 12m, BasicRate = 1150m, Mrp = 2799m, SellingPrice = 2499m, StandardCost = 1150m, ValuationMethod = "FIFO", ReorderLevel = 10, MinStock = 5, MaxStock = 35, IsActive = true, UpdatedUtc = now.AddDays(-2) }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.FinSysStockLots.AnyAsync(ct))
        {
            var today = DateOnly.FromDateTime(now.UtcDateTime);
            db.FinSysStockLots.AddRange(
                new FinSysStockLotEntity { LotCode = "LOT-2610-001", PurchaseBillNo = "TH-INV-26-0812", BillDate = today.AddDays(-52), LocationCode = "WH-MOH-01", SkuCode = "KPS-TH-10001-NVY-M", StyleCode = "GS-10001", BrandCode = "TH-US", ReceivedQty = 40, OnHandQty = 26, ReservedQty = 0, CostRate = 3050m, Mrp = 6299m, SellingPrice = 6299m, Status = "Open", CreatedUtc = now.AddDays(-52) },
                new FinSysStockLotEntity { LotCode = "LOT-2611-014", PurchaseBillNo = "TH-INV-26-1094", BillDate = today.AddDays(-12), LocationCode = "STR-CHD-02", SkuCode = "KPS-TH-10001-NVY-M", StyleCode = "GS-10001", BrandCode = "TH-US", ReceivedQty = 18, OnHandQty = 14, ReservedQty = 2, CostRate = 3100m, Mrp = 6499m, SellingPrice = 6499m, Status = "Open", CreatedUtc = now.AddDays(-12) },
                new FinSysStockLotEntity { LotCode = "LOT-2611-015", PurchaseBillNo = "TH-INV-26-1095", BillDate = today.AddDays(-10), LocationCode = "STR-CHD-01", SkuCode = "KPS-TH-10002-WHT-L", StyleCode = "GS-10002", BrandCode = "TH-US", ReceivedQty = 20, OnHandQty = 7, ReservedQty = 1, CostRate = 2450m, Mrp = 4999m, SellingPrice = 4999m, Status = "Open", CreatedUtc = now.AddDays(-10) },
                new FinSysStockLotEntity { LotCode = "LOT-2610-022", PurchaseBillNo = "CK-INV-26-0441", BillDate = today.AddDays(-48), LocationCode = "STR-LDH-01", SkuCode = "KPS-CK-10003-BLK-M", StyleCode = "GS-10003", BrandCode = "CK-US", ReceivedQty = 16, OnHandQty = 5, ReservedQty = 0, CostRate = 1850m, Mrp = 3999m, SellingPrice = 3499m, Status = "Open", CreatedUtc = now.AddDays(-48) },
                new FinSysStockLotEntity { LotCode = "LOT-2611-028", PurchaseBillNo = "LV-INV-26-0911", BillDate = today.AddDays(-18), LocationCode = "WH-MOH-01", SkuCode = "KPS-LV-10004-IND-32", StyleCode = "GS-10004", BrandCode = "LV-US", ReceivedQty = 48, OnHandQty = 34, ReservedQty = 0, CostRate = 2300m, Mrp = 4799m, SellingPrice = 4799m, Status = "Open", CreatedUtc = now.AddDays(-18) },
                new FinSysStockLotEntity { LotCode = "LOT-2611-029", PurchaseBillNo = "LV-INV-26-0911", BillDate = today.AddDays(-14), LocationCode = "STR-CHD-02", SkuCode = "KPS-LV-10004-IND-32", StyleCode = "GS-10004", BrandCode = "LV-US", ReceivedQty = 14, OnHandQty = 11, ReservedQty = 1, CostRate = 2300m, Mrp = 4799m, SellingPrice = 4799m, Status = "Open", CreatedUtc = now.AddDays(-14) },
                new FinSysStockLotEntity { LotCode = "LOT-2611-031", PurchaseBillNo = "PM-INV-26-0610", BillDate = today.AddDays(-6), LocationCode = "STR-DEL-DS1", SkuCode = "KPS-PM-10005-BLK-UK8", StyleCode = "GS-10005", BrandCode = "PM-DE", ReceivedQty = 12, OnHandQty = 9, ReservedQty = 1, CostRate = 4100m, Mrp = 8999m, SellingPrice = 7999m, Status = "Open", CreatedUtc = now.AddDays(-6) },
                new FinSysStockLotEntity { LotCode = "LOT-2611-KM01", PurchaseBillNo = "DIR-KM-2611-01", BillDate = today.AddDays(-4), LocationCode = "WH-MOH-01", SkuCode = "KPS-KM-10006-OLV-L", StyleCode = "GS-10006", BrandCode = "KM-IN", ReceivedQty = 60, OnHandQty = 48, ReservedQty = 0, CostRate = 2150m, Mrp = 5499m, SellingPrice = 4999m, Status = "Open", CreatedUtc = now.AddDays(-4) },
                new FinSysStockLotEntity { LotCode = "LOT-2611-KW01", PurchaseBillNo = "DIR-KW-2611-04", BillDate = today.AddDays(-3), LocationCode = "STR-CHD-01", SkuCode = "KPS-KW-10007-MRN-M", StyleCode = "GS-10007", BrandCode = "KW-IN", ReceivedQty = 16, OnHandQty = 12, ReservedQty = 1, CostRate = 2400m, Mrp = 5999m, SellingPrice = 5499m, Status = "Open", CreatedUtc = now.AddDays(-3) },
                new FinSysStockLotEntity { LotCode = "LOT-2611-KK01", PurchaseBillNo = "DIR-KK-2611-02", BillDate = today.AddDays(-2), LocationCode = "STR-ASR-01", SkuCode = "KPS-KK-10008-SKY-6Y", StyleCode = "GS-10008", BrandCode = "KK-IN", ReceivedQty = 12, OnHandQty = 0, ReservedQty = 0, CostRate = 1150m, Mrp = 2799m, SellingPrice = 2499m, Status = "Exhausted", CreatedUtc = now.AddDays(-2) }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.FinSysStockMovements.AnyAsync(ct))
        {
            db.FinSysStockMovements.AddRange(
                new FinSysStockMovementEntity { DocumentNo = "GRN-2611-014", MovementType = "GRN", LocationCode = "STR-CHD-02", SkuCode = "KPS-TH-10001-NVY-M", LotCode = "LOT-2611-014", QuantityDelta = 18, UnitCost = 3100m, Mrp = 6499m, ReferenceNo = "TH-INV-26-1094", Remarks = "Brand GRN inwarded with mapped size/colour", CreatedBy = "KPS-FIN-0201", CreatedUtc = now.AddDays(-12) },
                new FinSysStockMovementEntity { DocumentNo = "IST-2611-004", MovementType = "TransferOut", LocationCode = "WH-MOH-01", CounterpartyLocationCode = "STR-CHD-02", SkuCode = "KPS-LV-10004-IND-32", LotCode = "LOT-2611-028", QuantityDelta = -14, UnitCost = 2300m, Mrp = 4799m, ReferenceNo = "IST-2611-004", Remarks = "Replenishment dispatch to Elante Mall", CreatedBy = "KPS-SCM-0301", CreatedUtc = now.AddDays(-14) },
                new FinSysStockMovementEntity { DocumentNo = "IST-2611-004", MovementType = "TransferIn", LocationCode = "STR-CHD-02", CounterpartyLocationCode = "WH-MOH-01", SkuCode = "KPS-LV-10004-IND-32", LotCode = "LOT-2611-029", QuantityDelta = 14, UnitCost = 2300m, Mrp = 4799m, ReferenceNo = "IST-2611-004", Remarks = "Received from Mohali Central Warehouse", CreatedBy = "KPS-SCM-0301", CreatedUtc = now.AddDays(-14) },
                new FinSysStockMovementEntity { DocumentNo = "GRN-2611-KM01", MovementType = "GRN", LocationCode = "WH-MOH-01", SkuCode = "KPS-KM-10006-OLV-L", LotCode = "LOT-2611-KM01", QuantityDelta = 60, UnitCost = 2150m, Mrp = 5499m, ReferenceNo = "DIR-KM-2611-01", Remarks = "Own-brand direct bill inward (Auto EAN)", CreatedBy = "KPS-SCM-0301", CreatedUtc = now.AddDays(-4) }
            );
            await db.SaveChangesAsync(ct);
        }
    }

    private async Task EnsurePortalSchemasAndTablesAsync(CancellationToken ct)
    {
        const string sql = """
            IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'vm') EXEC('CREATE SCHEMA [vm]');
            IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'proj') EXEC('CREATE SCHEMA [proj]');
            IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'proc') EXEC('CREATE SCHEMA [proc]');
            IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'fin') EXEC('CREATE SCHEMA [fin]');
            IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'mkt') EXEC('CREATE SCHEMA [mkt]');
            IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'asset') EXEC('CREATE SCHEMA [asset]');
            IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'sec') EXEC('CREATE SCHEMA [sec]');
            IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'comp') EXEC('CREATE SCHEMA [comp]');
            IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'prod') EXEC('CREATE SCHEMA [prod]');
            IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'inv') EXEC('CREATE SCHEMA [inv]');
            IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'ecom') EXEC('CREATE SCHEMA [ecom]');
            IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'pos') EXEC('CREATE SCHEMA [pos]');

            IF OBJECT_ID('vm.PspdAllocations', 'U') IS NULL
                CREATE TABLE [vm].[PspdAllocations] ([Id] bigint IDENTITY(1,1) PRIMARY KEY, [StoreCode] nvarchar(40) NOT NULL, [StoreName] nvarchar(140) NOT NULL, [BrandSlug] nvarchar(60) NOT NULL, [BrandName] nvarchar(120) NOT NULL, [Category] nvarchar(80) NOT NULL, [FloorSqFt] decimal(18,2) NOT NULL, [DailyProfitInr] decimal(18,2) NOT NULL, [UpdatedUtc] datetimeoffset NOT NULL);
            IF OBJECT_ID('vm.MannequinApprovals', 'U') IS NULL
                CREATE TABLE [vm].[MannequinApprovals] ([Id] bigint IDENTITY(1,1) PRIMARY KEY, [StoreCode] nvarchar(40) NOT NULL, [StoreName] nvarchar(140) NOT NULL, [BrandName] nvarchar(120) NOT NULL, [DisplayZone] nvarchar(140) NOT NULL, [OutfitTitle] nvarchar(200) NOT NULL, [SubmittedBy] nvarchar(80) NOT NULL, [Status] nvarchar(40) NOT NULL, [AiWindowMatchScore] decimal(5,2) NOT NULL, [SubmittedUtc] datetimeoffset NOT NULL);
            IF OBJECT_ID('proj.StoreLifecycleProjects', 'U') IS NULL
                CREATE TABLE [proj].[StoreLifecycleProjects] ([Id] bigint IDENTITY(1,1) PRIMARY KEY, [ProjectCode] nvarchar(40) NOT NULL, [ProposedCity] nvarchar(80) NOT NULL, [LocationName] nvarchar(180) NOT NULL, [Stage] nvarchar(60) NOT NULL, [AiLocationScore] int NOT NULL, [CompletionPercent] int NOT NULL, [WeekNumber] int NOT NULL, [OwnerTeam] nvarchar(100) NOT NULL, [NextCheckpoint] nvarchar(200) NOT NULL, [DirectorApprovalStatus] nvarchar(40) NOT NULL, [UpdatedUtc] datetimeoffset NOT NULL);
            IF OBJECT_ID('proc.ProcurementOrders', 'U') IS NULL
                CREATE TABLE [proc].[ProcurementOrders] ([Id] bigint IDENTITY(1,1) PRIMARY KEY, [PoNumber] nvarchar(60) NOT NULL, [BrandSoNumber] nvarchar(60) NULL, [BrandSlug] nvarchar(60) NOT NULL, [BrandName] nvarchar(120) NOT NULL, [StoreCode] nvarchar(40) NOT NULL, [StyleCode] nvarchar(60) NOT NULL, [OrderedQty] int NOT NULL, [ReceivedQty] int NOT NULL, [TolerancePercent] decimal(6,2) NOT NULL, [BasicRate] decimal(18,2) NOT NULL, [Mrp] decimal(18,2) NOT NULL, [LotCode] nvarchar(60) NOT NULL, [Status] nvarchar(50) NOT NULL, [CreatedUtc] datetimeoffset NOT NULL);
            IF OBJECT_ID('proc.ReplenishmentRules', 'U') IS NULL
                CREATE TABLE [proc].[ReplenishmentRules] ([Id] bigint IDENTITY(1,1) PRIMARY KEY, [StoreCode] nvarchar(40) NOT NULL, [BrandName] nvarchar(120) NOT NULL, [StyleCode] nvarchar(60) NOT NULL, [ProductName] nvarchar(180) NOT NULL, [CurrentStock] int NOT NULL, [MinStock] int NOT NULL, [MaxStock] int NOT NULL, [DaysAtLocation] int NOT NULL, [InFreshPeriod] bit NOT NULL, [WithinWindow] bit NOT NULL, [ChainSurplus] int NOT NULL, [Status] nvarchar(40) NOT NULL);
            IF OBJECT_ID('fin.FinanceVouchers', 'U') IS NULL
                CREATE TABLE [fin].[FinanceVouchers] ([Id] bigint IDENTITY(1,1) PRIMARY KEY, [VoucherNumber] nvarchar(60) NOT NULL, [VoucherType] nvarchar(80) NOT NULL, [AccountHead] nvarchar(160) NOT NULL, [Counterparty] nvarchar(160) NOT NULL, [FinancialYear] nvarchar(24) NOT NULL, [Currency] nvarchar(12) NOT NULL, [BaseAmount] decimal(18,2) NOT NULL, [TcsAmount] decimal(18,2) NOT NULL, [TotalAmount] decimal(18,2) NOT NULL, [Status] nvarchar(40) NOT NULL, [PostedUtc] datetimeoffset NOT NULL);
            IF OBJECT_ID('fin.JournalInbox', 'U') IS NULL
            BEGIN
                CREATE TABLE [fin].[JournalInbox] (
                    [Id] bigint IDENTITY(1,1) NOT NULL CONSTRAINT [PK_FinSysJournalInbox] PRIMARY KEY,
                    [TenantKey] nvarchar(80) NOT NULL,
                    [IdempotencyKey] nvarchar(180) NOT NULL,
                    [SourceSystem] nvarchar(40) NOT NULL,
                    [EventType] nvarchar(60) NOT NULL,
                    [CompanyCode] nvarchar(40) NOT NULL,
                    [FinancialYear] nvarchar(24) NOT NULL,
                    [PostingDate] date NOT NULL,
                    [CurrencyCode] nvarchar(12) NOT NULL,
                    [SourceReferenceNo] nvarchar(120) NOT NULL,
                    [FinSysVoucherNumber] nvarchar(80) NOT NULL,
                    [TotalDebit] decimal(18,2) NOT NULL,
                    [TotalCredit] decimal(18,2) NOT NULL,
                    [LineCount] int NOT NULL,
                    [Status] nvarchar(32) NOT NULL,
                    [ApprovedBy] nvarchar(120) NOT NULL,
                    [ApprovedUtc] datetimeoffset NOT NULL,
                    [ProcessedUtc] datetimeoffset NOT NULL
                );
                CREATE UNIQUE INDEX [IX_JournalInbox_TenantKey_IdempotencyKey] ON [fin].[JournalInbox] ([TenantKey], [IdempotencyKey]);
                CREATE INDEX [IX_JournalInbox_Tenant_Source_Fy] ON [fin].[JournalInbox] ([TenantKey], [SourceSystem], [FinancialYear]);
            END;
            IF OBJECT_ID('fin.JournalLines', 'U') IS NULL
            BEGIN
                CREATE TABLE [fin].[JournalLines] (
                    [Id] bigint IDENTITY(1,1) NOT NULL CONSTRAINT [PK_FinSysJournalLines] PRIMARY KEY,
                    [BatchId] bigint NOT NULL,
                    [NaturalAccountKey] nvarchar(80) NOT NULL,
                    [GlAccountCode] nvarchar(40) NOT NULL,
                    [GlAccountName] nvarchar(180) NOT NULL,
                    [Direction] nvarchar(8) NOT NULL,
                    [Amount] decimal(18,2) NOT NULL,
                    [StoreOrLocationCode] nvarchar(60) NULL,
                    [DepartmentCode] nvarchar(60) NULL,
                    [CostCentreCode] nvarchar(60) NULL,
                    [SubLedgerPartyType] nvarchar(40) NULL,
                    [SubLedgerPartyCode] nvarchar(80) NULL,
                    [Narration] nvarchar(300) NOT NULL
                );
                CREATE INDEX [IX_JournalLines_BatchId] ON [fin].[JournalLines] ([BatchId]);
            END;
            IF OBJECT_ID('fin.AccountMappingRules', 'U') IS NULL
            BEGIN
                CREATE TABLE [fin].[AccountMappingRules] (
                    [Id] bigint IDENTITY(1,1) NOT NULL CONSTRAINT [PK_FinSysAccountMappingRules] PRIMARY KEY,
                    [TenantKey] nvarchar(80) NOT NULL,
                    [NaturalAccountKey] nvarchar(80) NOT NULL,
                    [GlAccountCode] nvarchar(40) NOT NULL,
                    [GlAccountName] nvarchar(180) NOT NULL,
                    [AccountCategory] nvarchar(40) NOT NULL,
                    [IsActive] bit NOT NULL
                );
                CREATE UNIQUE INDEX [IX_AccountMappingRules_Tenant_Key] ON [fin].[AccountMappingRules] ([TenantKey], [NaturalAccountKey]);
            END;
            IF OBJECT_ID('mkt.CampaignSchemes', 'U') IS NULL
                CREATE TABLE [mkt].[CampaignSchemes] ([Id] bigint IDENTITY(1,1) PRIMARY KEY, [CampaignCode] nvarchar(40) NOT NULL, [Name] nvarchar(180) NOT NULL, [Classification] nvarchar(30) NOT NULL, [DiscountPercent] decimal(6,2) NOT NULL, [PromoCode] nvarchar(40) NOT NULL, [Channel] nvarchar(80) NOT NULL, [IsActive] bit NOT NULL, [ValidUntilUtc] datetimeoffset NOT NULL);
            IF OBJECT_ID('asset.FixedAssets', 'U') IS NULL
                CREATE TABLE [asset].[FixedAssets] ([Id] bigint IDENTITY(1,1) PRIMARY KEY, [AssetTag] nvarchar(60) NOT NULL, [Category] nvarchar(80) NOT NULL, [AssetName] nvarchar(180) NOT NULL, [StoreCode] nvarchar(40) NOT NULL, [SerialNumber] nvarchar(80) NOT NULL, [AmcStatus] nvarchar(40) NOT NULL, [MaintenanceStatus] nvarchar(40) NOT NULL, [NextServiceUtc] datetimeoffset NOT NULL);
            IF OBJECT_ID('sec.SecurityFootfallEvents', 'U') IS NULL
                CREATE TABLE [sec].[SecurityFootfallEvents] ([Id] bigint IDENTITY(1,1) PRIMARY KEY, [StoreCode] nvarchar(40) NOT NULL, [ZoneName] nvarchar(140) NOT NULL, [HourlyFootfall] int NOT NULL, [AlertType] nvarchar(140) NOT NULL, [Severity] nvarchar(30) NOT NULL, [Status] nvarchar(40) NOT NULL, [DetectedUtc] datetimeoffset NOT NULL);
            IF OBJECT_ID('sec.DepartmentRoutingTickets', 'U') IS NULL
                CREATE TABLE [sec].[DepartmentRoutingTickets] ([Id] bigint IDENTITY(1,1) PRIMARY KEY, [TicketCode] nvarchar(40) NOT NULL, [RaisedByStore] nvarchar(40) NOT NULL, [Summary] nvarchar(300) NOT NULL, [RoutedDepartment] nvarchar(100) NOT NULL, [Priority] nvarchar(30) NOT NULL, [Status] nvarchar(40) NOT NULL, [CreatedUtc] datetimeoffset NOT NULL);
            IF OBJECT_ID('comp.StatutoryFilings', 'U') IS NULL
                CREATE TABLE [comp].[StatutoryFilings] ([Id] bigint IDENTITY(1,1) PRIMARY KEY, [FilingCode] nvarchar(40) NOT NULL, [Category] nvarchar(80) NOT NULL, [Title] nvarchar(200) NOT NULL, [Authority] nvarchar(100) NOT NULL, [DueDateUtc] datetimeoffset NOT NULL, [Status] nvarchar(40) NOT NULL, [OwnerRole] nvarchar(80) NOT NULL);
            IF OBJECT_ID('comp.QualityInspections', 'U') IS NULL
                CREATE TABLE [comp].[QualityInspections] ([Id] bigint IDENTITY(1,1) PRIMARY KEY, [LotCode] nvarchar(60) NOT NULL, [BrandName] nvarchar(120) NOT NULL, [StyleCode] nvarchar(60) NOT NULL, [SampleSize] int NOT NULL, [DefectCount] int NOT NULL, [Grade] nvarchar(20) NOT NULL, [Decision] nvarchar(40) NOT NULL, [InspectedUtc] datetimeoffset NOT NULL);
            IF OBJECT_ID('prod.OwnBrandProductionBatches', 'U') IS NULL
                CREATE TABLE [prod].[OwnBrandProductionBatches] ([Id] bigint IDENTITY(1,1) PRIMARY KEY, [BatchCode] nvarchar(40) NOT NULL, [BrandName] nvarchar(120) NOT NULL, [Category] nvarchar(80) NOT NULL, [ManufacturerName] nvarchar(180) NOT NULL, [GeneratedSkuSeries] nvarchar(120) NOT NULL, [GeneratedEanPrefix] nvarchar(40) NOT NULL, [Quantity] int NOT NULL, [DirectBillAmount] decimal(18,2) NOT NULL, [Status] nvarchar(80) NOT NULL, [CreatedUtc] datetimeoffset NOT NULL);

            IF OBJECT_ID('fin.ChartOfAccounts', 'U') IS NULL
            BEGIN
                CREATE TABLE [fin].[ChartOfAccounts] (
                    [Id] bigint IDENTITY(1,1) PRIMARY KEY,
                    [TenantKey] nvarchar(80) NOT NULL,
                    [AccountCode] nvarchar(30) NOT NULL,
                    [AccountName] nvarchar(180) NOT NULL,
                    [AccountType] nvarchar(30) NOT NULL,
                    [AccountGroup] nvarchar(100) NOT NULL,
                    [Level] int NOT NULL,
                    [Nature] nvarchar(8) NOT NULL,
                    [Currency] nvarchar(10) NOT NULL,
                    [IsPostable] bit NOT NULL,
                    [IsActive] bit NOT NULL
                );
                CREATE UNIQUE INDEX [IX_ChartOfAccounts_Tenant_Code] ON [fin].[ChartOfAccounts] ([TenantKey], [AccountCode]);
            END;

            IF OBJECT_ID('inv.Locations', 'U') IS NULL
            BEGIN
                CREATE TABLE [inv].[Locations] (
                    [Id] bigint IDENTITY(1,1) PRIMARY KEY,
                    [TenantKey] nvarchar(80) NOT NULL,
                    [LocationCode] nvarchar(40) NOT NULL,
                    [Name] nvarchar(160) NOT NULL,
                    [LocationType] nvarchar(30) NOT NULL,
                    [LocationGroup] nvarchar(80) NOT NULL,
                    [City] nvarchar(80) NOT NULL,
                    [State] nvarchar(80) NOT NULL,
                    [Pincode] nvarchar(20) NOT NULL,
                    [Gstin] nvarchar(30) NOT NULL,
                    [CostCentreCode] nvarchar(60) NOT NULL,
                    [IsActive] bit NOT NULL
                );
                CREATE UNIQUE INDEX [IX_Locations_Tenant_Code] ON [inv].[Locations] ([TenantKey], [LocationCode]);
            END;

            IF OBJECT_ID('inv.Seasons', 'U') IS NULL
            BEGIN
                CREATE TABLE [inv].[Seasons] (
                    [Id] bigint IDENTITY(1,1) PRIMARY KEY,
                    [TenantKey] nvarchar(80) NOT NULL,
                    [SeasonCode] nvarchar(30) NOT NULL,
                    [Name] nvarchar(120) NOT NULL,
                    [SeasonType] nvarchar(40) NOT NULL,
                    [FreshWindowStart] date NOT NULL,
                    [FreshWindowEnd] date NOT NULL,
                    [IsActive] bit NOT NULL
                );
                CREATE UNIQUE INDEX [IX_Seasons_Tenant_Code] ON [inv].[Seasons] ([TenantKey], [SeasonCode]);
            END;

            IF OBJECT_ID('inv.HsnCodes', 'U') IS NULL
            BEGIN
                CREATE TABLE [inv].[HsnCodes] (
                    [Id] bigint IDENTITY(1,1) PRIMARY KEY,
                    [TenantKey] nvarchar(80) NOT NULL,
                    [Code] nvarchar(20) NOT NULL,
                    [Kind] nvarchar(10) NOT NULL,
                    [Description] nvarchar(200) NOT NULL,
                    [Chapter] nvarchar(20) NOT NULL,
                    [GstRatePercent] decimal(5,2) NOT NULL,
                    [CessPercent] decimal(5,2) NOT NULL,
                    [IsActive] bit NOT NULL
                );
                CREATE UNIQUE INDEX [IX_HsnCodes_Tenant_Code] ON [inv].[HsnCodes] ([TenantKey], [Code]);
            END;

            IF OBJECT_ID('inv.BrandAttributeMaps', 'U') IS NULL
            BEGIN
                CREATE TABLE [inv].[BrandAttributeMaps] (
                    [Id] bigint IDENTITY(1,1) PRIMARY KEY,
                    [TenantKey] nvarchar(80) NOT NULL,
                    [BrandCode] nvarchar(30) NOT NULL,
                    [AttributeType] nvarchar(20) NOT NULL,
                    [BrandValue] nvarchar(60) NOT NULL,
                    [KapsonStandardGroup] nvarchar(60) NOT NULL,
                    [KapsonValue] nvarchar(60) NOT NULL,
                    [IsActive] bit NOT NULL
                );
                CREATE UNIQUE INDEX [IX_BrandAttributeMaps_Unique] ON [inv].[BrandAttributeMaps] ([TenantKey], [BrandCode], [AttributeType], [BrandValue]);
            END;

            IF OBJECT_ID('inv.Items', 'U') IS NULL
            BEGIN
                CREATE TABLE [inv].[Items] (
                    [Id] bigint IDENTITY(1,1) PRIMARY KEY,
                    [TenantKey] nvarchar(80) NOT NULL,
                    [ProductNumber] int NOT NULL,
                    [StyleCode] nvarchar(40) NOT NULL,
                    [SkuCode] nvarchar(60) NOT NULL,
                    [ItemName] nvarchar(180) NOT NULL,
                    [ItemKind] nvarchar(30) NOT NULL,
                    [BrandCode] nvarchar(30) NOT NULL,
                    [SubBrand] nvarchar(80) NOT NULL,
                    [Category] nvarchar(80) NOT NULL,
                    [SubCategory] nvarchar(80) NOT NULL,
                    [ItemGroupCode] nvarchar(40) NOT NULL,
                    [Classification] nvarchar(20) NOT NULL,
                    [Grade] nvarchar(12) NOT NULL,
                    [SeasonCode] nvarchar(30) NOT NULL,
                    [Gender] nvarchar(30) NOT NULL,
                    [Fabric] nvarchar(80) NOT NULL,
                    [Fit] nvarchar(50) NOT NULL,
                    [Colour] nvarchar(40) NOT NULL,
                    [SizeGroup] nvarchar(30) NOT NULL,
                    [Size] nvarchar(24) NOT NULL,
                    [EanBarcode] nvarchar(40) NOT NULL,
                    [BaseUom] nvarchar(20) NOT NULL,
                    [Moq] int NOT NULL,
                    [HsnCode] nvarchar(20) NOT NULL,
                    [GstRatePercent] decimal(5,2) NOT NULL,
                    [BasicRate] decimal(18,2) NOT NULL,
                    [Mrp] decimal(18,2) NOT NULL,
                    [SellingPrice] decimal(18,2) NOT NULL,
                    [StandardCost] decimal(18,2) NOT NULL,
                    [ValuationMethod] nvarchar(24) NOT NULL,
                    [ReorderLevel] int NOT NULL,
                    [MinStock] int NOT NULL,
                    [MaxStock] int NOT NULL,
                    [IsActive] bit NOT NULL,
                    [UpdatedUtc] datetimeoffset NOT NULL
                );
                CREATE UNIQUE INDEX [IX_Items_Tenant_Sku] ON [inv].[Items] ([TenantKey], [SkuCode]);
                CREATE INDEX [IX_Items_Tenant_Brand] ON [inv].[Items] ([TenantKey], [BrandCode]);
            END;

            IF OBJECT_ID('inv.StockLots', 'U') IS NULL
            BEGIN
                CREATE TABLE [inv].[StockLots] (
                    [Id] bigint IDENTITY(1,1) PRIMARY KEY,
                    [TenantKey] nvarchar(80) NOT NULL,
                    [LotCode] nvarchar(60) NOT NULL,
                    [PurchaseBillNo] nvarchar(80) NOT NULL,
                    [BillDate] date NOT NULL,
                    [LocationCode] nvarchar(40) NOT NULL,
                    [SkuCode] nvarchar(60) NOT NULL,
                    [StyleCode] nvarchar(40) NOT NULL,
                    [BrandCode] nvarchar(30) NOT NULL,
                    [ReceivedQty] int NOT NULL,
                    [OnHandQty] int NOT NULL,
                    [ReservedQty] int NOT NULL,
                    [CostRate] decimal(18,2) NOT NULL,
                    [Mrp] decimal(18,2) NOT NULL,
                    [SellingPrice] decimal(18,2) NOT NULL,
                    [Status] nvarchar(20) NOT NULL,
                    [CreatedUtc] datetimeoffset NOT NULL
                );
                CREATE INDEX [IX_StockLots_Tenant_Loc_Sku] ON [inv].[StockLots] ([TenantKey], [LocationCode], [SkuCode], [Status]);
                CREATE INDEX [IX_StockLots_Tenant_Lot_Loc] ON [inv].[StockLots] ([TenantKey], [LotCode], [LocationCode]);
            END;

            IF OBJECT_ID('inv.StockMovements', 'U') IS NULL
            BEGIN
                CREATE TABLE [inv].[StockMovements] (
                    [Id] bigint IDENTITY(1,1) PRIMARY KEY,
                    [TenantKey] nvarchar(80) NOT NULL,
                    [DocumentNo] nvarchar(60) NOT NULL,
                    [MovementType] nvarchar(30) NOT NULL,
                    [LocationCode] nvarchar(40) NOT NULL,
                    [CounterpartyLocationCode] nvarchar(40) NULL,
                    [SkuCode] nvarchar(60) NOT NULL,
                    [LotCode] nvarchar(60) NOT NULL,
                    [QuantityDelta] int NOT NULL,
                    [UnitCost] decimal(18,2) NOT NULL,
                    [Mrp] decimal(18,2) NOT NULL,
                    [ReferenceNo] nvarchar(80) NOT NULL,
                    [Remarks] nvarchar(300) NOT NULL,
                    [CreatedBy] nvarchar(100) NOT NULL,
                    [CreatedUtc] datetimeoffset NOT NULL
                );
                CREATE INDEX [IX_StockMovements_Tenant_Created] ON [inv].[StockMovements] ([TenantKey], [CreatedUtc]);
                CREATE INDEX [IX_StockMovements_Tenant_Loc_Sku] ON [inv].[StockMovements] ([TenantKey], [LocationCode], [SkuCode]);
            END;

            IF OBJECT_ID('ecom.StoreChannelConfigs', 'U') IS NULL
            BEGIN
                CREATE TABLE [ecom].[StoreChannelConfigs] (
                    [Id] bigint IDENTITY(1,1) PRIMARY KEY,
                    [TenantKey] nvarchar(80) NOT NULL,
                    [LocationCode] nvarchar(40) NOT NULL,
                    [ShowOnWebsite] bit NOT NULL,
                    [AllowClickAndCollect] bit NOT NULL,
                    [AllowKapsonsNow] bit NOT NULL,
                    [ServiceablePincodes] nvarchar(300) NOT NULL,
                    [CutoffTime] nvarchar(20) NOT NULL,
                    [DisplayOrder] int NOT NULL,
                    [UpdatedUtc] datetimeoffset NOT NULL
                );
                CREATE UNIQUE INDEX [IX_StoreChannelConfigs_Tenant_Loc] ON [ecom].[StoreChannelConfigs] ([TenantKey], [LocationCode]);
            END;

            IF OBJECT_ID('ecom.StoreBrandOnlineRules', 'U') IS NULL
            BEGIN
                CREATE TABLE [ecom].[StoreBrandOnlineRules] (
                    [Id] bigint IDENTITY(1,1) PRIMARY KEY,
                    [TenantKey] nvarchar(80) NOT NULL,
                    [LocationCode] nvarchar(40) NOT NULL,
                    [BrandCode] nvarchar(30) NOT NULL,
                    [IsEnabledOnline] bit NOT NULL,
                    [UpdatedUtc] datetimeoffset NOT NULL
                );
                CREATE UNIQUE INDEX [IX_StoreBrandOnlineRules_Unique] ON [ecom].[StoreBrandOnlineRules] ([TenantKey], [LocationCode], [BrandCode]);
            END;

            IF OBJECT_ID('ecom.StoreSkuOnlineRules', 'U') IS NULL
            BEGIN
                CREATE TABLE [ecom].[StoreSkuOnlineRules] (
                    [Id] bigint IDENTITY(1,1) PRIMARY KEY,
                    [TenantKey] nvarchar(80) NOT NULL,
                    [LocationCode] nvarchar(40) NOT NULL,
                    [SkuCode] nvarchar(60) NOT NULL,
                    [PublishOnWebsite] bit NOT NULL,
                    [IsHiddenAtStore] bit NOT NULL,
                    [SafetyBufferQty] int NOT NULL,
                    [UpdatedUtc] datetimeoffset NOT NULL
                );
                CREATE UNIQUE INDEX [IX_StoreSkuOnlineRules_Unique] ON [ecom].[StoreSkuOnlineRules] ([TenantKey], [LocationCode], [SkuCode]);
            END;

            IF OBJECT_ID('ecom.OnlinePriceRules', 'U') IS NULL
            BEGIN
                CREATE TABLE [ecom].[OnlinePriceRules] (
                    [Id] bigint IDENTITY(1,1) PRIMARY KEY,
                    [TenantKey] nvarchar(80) NOT NULL,
                    [SkuCode] nvarchar(60) NOT NULL,
                    [LocationCode] nvarchar(40) NULL,
                    [OnlineSellingPrice] decimal(18,2) NOT NULL,
                    [EffectiveFrom] date NOT NULL,
                    [EffectiveTo] date NOT NULL,
                    [IsActive] bit NOT NULL,
                    [UpdatedUtc] datetimeoffset NOT NULL
                );
                CREATE INDEX [IX_OnlinePriceRules_Tenant_Sku_Loc] ON [ecom].[OnlinePriceRules] ([TenantKey], [SkuCode], [LocationCode]);
            END;

            IF OBJECT_ID('pos.PosBills', 'U') IS NULL
            BEGIN
                CREATE TABLE [pos].[PosBills] (
                    [Id] bigint IDENTITY(1,1) PRIMARY KEY,
                    [TenantKey] nvarchar(80) NOT NULL,
                    [BillNumber] nvarchar(60) NOT NULL,
                    [StoreCode] nvarchar(40) NOT NULL,
                    [CustomerName] nvarchar(140) NOT NULL,
                    [CustomerPhone] nvarchar(30) NOT NULL,
                    [TenderMode] nvarchar(30) NOT NULL,
                    [PromoCode] nvarchar(40) NULL,
                    [TotalQty] int NOT NULL,
                    [GrossMrpTotal] decimal(18,2) NOT NULL,
                    [DiscountTotal] decimal(18,2) NOT NULL,
                    [TaxableValue] decimal(18,2) NOT NULL,
                    [GstTotal] decimal(18,2) NOT NULL,
                    [NetPayable] decimal(18,2) NOT NULL,
                    [TotalFifoCogs] decimal(18,2) NOT NULL,
                    [Status] nvarchar(30) NOT NULL,
                    [CashierName] nvarchar(100) NOT NULL,
                    [BilledUtc] datetimeoffset NOT NULL
                );
                CREATE UNIQUE INDEX [IX_PosBills_Tenant_BillNo] ON [pos].[PosBills] ([TenantKey], [BillNumber]);
                CREATE INDEX [IX_PosBills_Tenant_Store_Date] ON [pos].[PosBills] ([TenantKey], [StoreCode], [BilledUtc]);
            END;

            IF OBJECT_ID('pos.PosBillLines', 'U') IS NULL
            BEGIN
                CREATE TABLE [pos].[PosBillLines] (
                    [Id] bigint IDENTITY(1,1) PRIMARY KEY,
                    [PosBillId] bigint NOT NULL,
                    [SkuCode] nvarchar(60) NOT NULL,
                    [ItemName] nvarchar(180) NOT NULL,
                    [LotCode] nvarchar(60) NOT NULL,
                    [Quantity] int NOT NULL,
                    [UnitMrp] decimal(18,2) NOT NULL,
                    [UnitSellingPrice] decimal(18,2) NOT NULL,
                    [UnitFifoCost] decimal(18,2) NOT NULL,
                    [DiscountAmount] decimal(18,2) NOT NULL,
                    [GstRatePercent] decimal(5,2) NOT NULL,
                    [LineNetAmount] decimal(18,2) NOT NULL
                );
                CREATE INDEX [IX_PosBillLines_PosBillId] ON [pos].[PosBillLines] ([PosBillId]);
            END;

            IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'erp') EXEC('CREATE SCHEMA [erp]');

            IF OBJECT_ID('erp.UserThemePreferences', 'U') IS NULL
            BEGIN
                CREATE TABLE [erp].[UserThemePreferences] (
                    [Id] bigint IDENTITY(1,1) PRIMARY KEY,
                    [TenantKey] nvarchar(64) NOT NULL,
                    [UserKey] nvarchar(200) NOT NULL,
                    [ThemeKey] nvarchar(64) NOT NULL,
                    [CustomPrimaryHex] nvarchar(16) NULL,
                    [UpdatedUtc] datetimeoffset NOT NULL
                );
                CREATE UNIQUE INDEX [IX_UserThemePreferences_Tenant_User] ON [erp].[UserThemePreferences] ([TenantKey], [UserKey]);
            END;
            """;

        await db.Database.ExecuteSqlRawAsync(sql, ct);
    }
}

public sealed class ErpUserThemePreferenceEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string UserKey { get; set; } = string.Empty;
    public string ThemeKey { get; set; } = "kapson-navy";
    public string? CustomPrimaryHex { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; } = DateTimeOffset.UtcNow;
}
