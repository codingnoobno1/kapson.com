using Microsoft.EntityFrameworkCore;

namespace Vispl_Kapson.DL.Storefront;

public sealed class BrandStorefrontEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string Slug { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string PortalSubtitle { get; set; } = "OFFICIAL STOREFRONT";
    public string BrandInitial { get; set; } = "K";
    public string OwnershipType { get; set; } = "ThirdParty"; // ThirdParty | OwnBrand | Flagship
    public string CountryOfOrigin { get; set; } = "India";
    public string? CustomDomain { get; set; }
    public string PrimaryColor { get; set; } = "#111111";
    public string AccentColor { get; set; } = "#9c7a3c";
    public string SurfaceColor { get; set; } = "#f8f7f4";
    public string HeroEyebrow { get; set; } = string.Empty;
    public string HeroTitle { get; set; } = string.Empty;
    public string HeroSummary { get; set; } = string.Empty;
    public string HighlightTitle { get; set; } = string.Empty;
    public string HighlightSubtitle { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public string HeroImageUrl { get; set; } = string.Empty;
    public bool IsDefaultFlagship { get; set; }
    public bool IsPublished { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
}

public sealed class StoreLocationEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string StoreCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Pincode { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string StoreGroup { get; set; } = "NORTH_RETAIL";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string OpeningHours { get; set; } = "10:30 AM – 9:30 PM";
    public bool IsDarkStoreEnabled { get; set; }
    public bool ClickAndCollectEnabled { get; set; } = true;
    public string StockedBrandSlugs { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset UpdatedUtc { get; set; }
}

public sealed class CatalogProductEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string StyleCode { get; set; } = string.Empty;
    public string SkuCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string BrandSlug { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string OwnershipType { get; set; } = "ThirdParty";
    public string Category { get; set; } = string.Empty;
    public string SubCategory { get; set; } = string.Empty;
    public string SeasonCode { get; set; } = "AW26";
    public string Classification { get; set; } = "Fashion";
    public string Gender { get; set; } = "Unisex";
    public string Fit { get; set; } = "Regular Fit";
    public string ColourName { get; set; } = string.Empty;
    public string ColourHex { get; set; } = "#111111";
    public string AvailableSizes { get; set; } = "S,M,L,XL";
    public decimal Mrp { get; set; }
    public decimal SellingPrice { get; set; }
    public int GlobalAvailableQty { get; set; }
    public string BadgeText { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string SecondaryImageUrl { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string FabricCare { get; set; } = string.Empty;
    public bool IsFeatured { get; set; }
    public bool IsNewArrival { get; set; }
    public bool IsPublished { get; set; } = true;
}

public sealed class StoreOrderEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string OrderNumber { get; set; } = string.Empty;
    public string? CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string FulfillmentType { get; set; } = "Delivery";
    public string? PickupStoreCode { get; set; }
    public string? PickupStoreName { get; set; }
    public string? ShippingAddress { get; set; }
    public string? City { get; set; }
    public string? Pincode { get; set; }
    public string Status { get; set; } = "Confirmed";
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public List<StoreOrderItemEntity> Items { get; set; } = [];
}

public sealed class StoreOrderItemEntity
{
    public long Id { get; set; }
    public long StoreOrderId { get; set; }
    public string SkuCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string BrandSlug { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string ColourName { get; set; } = string.Empty;
    public string SelectedSize { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal Mrp { get; set; }
    public int Quantity { get; set; }
}

public sealed class CareerOpeningProjectionEntity
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string WorkMode { get; set; } = "On-site";
    public string EmploymentType { get; set; } = "Full-time";
    public string Summary { get; set; } = string.Empty;
    public bool IsPublished { get; set; } = true;
}

/// <summary>
/// Zone A Storefront &amp; Customer Commerce Database (KapsonStoreDb).
/// Physically separate from Enterprise ERP &amp; HRMS databases so public storefront traffic
/// scales independently behind Redis + SQL Read Replicas.
/// </summary>
public sealed class StorefrontDbContext(DbContextOptions<StorefrontDbContext> options) : DbContext(options)
{
    public DbSet<BrandStorefrontEntity> BrandStorefronts => Set<BrandStorefrontEntity>();
    public DbSet<StoreLocationEntity> StoreLocations => Set<StoreLocationEntity>();
    public DbSet<CatalogProductEntity> CatalogProducts => Set<CatalogProductEntity>();
    public DbSet<StoreOrderEntity> StoreOrders => Set<StoreOrderEntity>();
    public DbSet<StoreOrderItemEntity> StoreOrderItems => Set<StoreOrderItemEntity>();
    public DbSet<CareerOpeningProjectionEntity> CareerOpenings => Set<CareerOpeningProjectionEntity>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<BrandStorefrontEntity>(entity =>
        {
            entity.ToTable("BrandStorefronts", "cms");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TenantKey, x.Slug }).IsUnique();
            entity.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Slug).HasMaxLength(60).IsRequired();
            entity.Property(x => x.BrandName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.PortalSubtitle).HasMaxLength(80).IsRequired();
            entity.Property(x => x.BrandInitial).HasMaxLength(4).IsRequired();
            entity.Property(x => x.OwnershipType).HasMaxLength(40).IsRequired();
            entity.Property(x => x.CountryOfOrigin).HasMaxLength(80).IsRequired();
            entity.Property(x => x.CustomDomain).HasMaxLength(160);
            entity.Property(x => x.PrimaryColor).HasMaxLength(20).IsRequired();
            entity.Property(x => x.AccentColor).HasMaxLength(20).IsRequired();
            entity.Property(x => x.SurfaceColor).HasMaxLength(20).IsRequired();
            entity.Property(x => x.HeroEyebrow).HasMaxLength(120);
            entity.Property(x => x.HeroTitle).HasMaxLength(200);
            entity.Property(x => x.HeroSummary).HasMaxLength(600);
            entity.Property(x => x.HighlightTitle).HasMaxLength(160);
            entity.Property(x => x.HighlightSubtitle).HasMaxLength(240);
            entity.Property(x => x.LogoUrl).HasMaxLength(400);
            entity.Property(x => x.HeroImageUrl).HasMaxLength(400);
        });

        builder.Entity<StoreLocationEntity>(entity =>
        {
            entity.ToTable("StoreLocations", "store");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TenantKey, x.StoreCode }).IsUnique();
            entity.HasIndex(x => new { x.TenantKey, x.Pincode });
            entity.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            entity.Property(x => x.StoreCode).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(140).IsRequired();
            entity.Property(x => x.City).HasMaxLength(80).IsRequired();
            entity.Property(x => x.State).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Pincode).HasMaxLength(12).IsRequired();
            entity.Property(x => x.Address).HasMaxLength(300);
            entity.Property(x => x.StoreGroup).HasMaxLength(60);
            entity.Property(x => x.Phone).HasMaxLength(40);
            entity.Property(x => x.OpeningHours).HasMaxLength(80);
            entity.Property(x => x.StockedBrandSlugs).HasMaxLength(600);
        });

        builder.Entity<CatalogProductEntity>(entity =>
        {
            entity.ToTable("CatalogProducts", "catalog");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TenantKey, x.BrandSlug, x.IsPublished });
            entity.HasIndex(x => new { x.TenantKey, x.SkuCode }).IsUnique();
            entity.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            entity.Property(x => x.StyleCode).HasMaxLength(40).IsRequired();
            entity.Property(x => x.SkuCode).HasMaxLength(60).IsRequired();
            entity.Property(x => x.ProductName).HasMaxLength(180).IsRequired();
            entity.Property(x => x.BrandSlug).HasMaxLength(60).IsRequired();
            entity.Property(x => x.BrandName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.OwnershipType).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Category).HasMaxLength(80).IsRequired();
            entity.Property(x => x.SubCategory).HasMaxLength(80);
            entity.Property(x => x.SeasonCode).HasMaxLength(24).IsRequired();
            entity.Property(x => x.Classification).HasMaxLength(24).IsRequired();
            entity.Property(x => x.Gender).HasMaxLength(24).IsRequired();
            entity.Property(x => x.Fit).HasMaxLength(40).IsRequired();
            entity.Property(x => x.ColourName).HasMaxLength(60).IsRequired();
            entity.Property(x => x.ColourHex).HasMaxLength(20).IsRequired();
            entity.Property(x => x.AvailableSizes).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Mrp).HasPrecision(18, 2);
            entity.Property(x => x.SellingPrice).HasPrecision(18, 2);
            entity.Property(x => x.BadgeText).HasMaxLength(60);
            entity.Property(x => x.ImageUrl).HasMaxLength(400);
            entity.Property(x => x.SecondaryImageUrl).HasMaxLength(400);
            entity.Property(x => x.Description).HasMaxLength(1200);
            entity.Property(x => x.FabricCare).HasMaxLength(600);
        });

        builder.Entity<StoreOrderEntity>(entity =>
        {
            entity.ToTable("StoreOrders", "store");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TenantKey, x.OrderNumber }).IsUnique();
            entity.HasIndex(x => new { x.TenantKey, x.CustomerEmail });
            entity.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            entity.Property(x => x.OrderNumber).HasMaxLength(40).IsRequired();
            entity.Property(x => x.CustomerId).HasMaxLength(80);
            entity.Property(x => x.CustomerName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.CustomerEmail).HasMaxLength(180).IsRequired();
            entity.Property(x => x.CustomerPhone).HasMaxLength(40).IsRequired();
            entity.Property(x => x.FulfillmentType).HasMaxLength(30).IsRequired();
            entity.Property(x => x.PickupStoreCode).HasMaxLength(30);
            entity.Property(x => x.PickupStoreName).HasMaxLength(140);
            entity.Property(x => x.ShippingAddress).HasMaxLength(400);
            entity.Property(x => x.City).HasMaxLength(80);
            entity.Property(x => x.Pincode).HasMaxLength(16);
            entity.Property(x => x.Status).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Subtotal).HasPrecision(18, 2);
            entity.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            entity.Property(x => x.ShippingFee).HasPrecision(18, 2);
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
            entity.HasMany(x => x.Items).WithOne().HasForeignKey(i => i.StoreOrderId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<StoreOrderItemEntity>(entity =>
        {
            entity.ToTable("StoreOrderItems", "store");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SkuCode).HasMaxLength(60).IsRequired();
            entity.Property(x => x.ProductName).HasMaxLength(180).IsRequired();
            entity.Property(x => x.BrandName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.BrandSlug).HasMaxLength(60).IsRequired();
            entity.Property(x => x.ImageUrl).HasMaxLength(400);
            entity.Property(x => x.ColourName).HasMaxLength(60);
            entity.Property(x => x.SelectedSize).HasMaxLength(24).IsRequired();
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.Mrp).HasPrecision(18, 2);
        });

        builder.Entity<CareerOpeningProjectionEntity>(entity =>
        {
            entity.ToTable("CareerOpenings", "careers");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TenantKey, x.Slug }).IsUnique();
            entity.Property(x => x.TenantKey).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Slug).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Department).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Location).HasMaxLength(120).IsRequired();
            entity.Property(x => x.WorkMode).HasMaxLength(40).IsRequired();
            entity.Property(x => x.EmploymentType).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Summary).HasMaxLength(500).IsRequired();
        });
    }
}

