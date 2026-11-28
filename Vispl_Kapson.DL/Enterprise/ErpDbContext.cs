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
            """;

        await db.Database.ExecuteSqlRawAsync(sql, ct);
    }
}
