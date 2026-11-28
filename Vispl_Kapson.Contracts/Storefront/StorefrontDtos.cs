using System.ComponentModel.DataAnnotations;

namespace Vispl_Kapson.Contracts.Storefront;

public sealed class BrandStorefrontDto
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";

    [Required, StringLength(60, MinimumLength = 2)]
    [RegularExpression("^[a-z0-9-]+$", ErrorMessage = "Use lowercase letters, numbers and hyphens only.")]
    public string Slug { get; set; } = string.Empty;

    [Required, StringLength(120, MinimumLength = 2)]
    public string BrandName { get; set; } = string.Empty;

    [StringLength(60)]
    public string PortalSubtitle { get; set; } = "OFFICIAL STOREFRONT";

    [StringLength(4)]
    public string BrandInitial { get; set; } = "K";

    [StringLength(40)]
    public string OwnershipType { get; set; } = "ThirdParty"; // ThirdParty | OwnBrand | Flagship

    [StringLength(80)]
    public string CountryOfOrigin { get; set; } = "India";

    [StringLength(160)]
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
    public int ProductCount { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
}

public sealed class StoreLocationDto
{
    public long Id { get; set; }
    public string TenantKey { get; set; } = "kapson";

    [Required, StringLength(30, MinimumLength = 2)]
    public string StoreCode { get; set; } = string.Empty;

    [Required, StringLength(140, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string City { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string State { get; set; } = string.Empty;

    [Required, StringLength(12)]
    public string Pincode { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;
    public string StoreGroup { get; set; } = "NORTH_RETAIL";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string OpeningHours { get; set; } = "10:30 AM – 9:30 PM";
    public bool IsDarkStoreEnabled { get; set; }
    public bool ClickAndCollectEnabled { get; set; } = true;
    public string StockedBrandSlugs { get; set; } = string.Empty; // comma-separated
    public bool IsActive { get; set; } = true;
    public double? DistanceKm { get; set; }
}

public sealed class CatalogProductDto
{
    public long Id { get; set; }
    public string StyleCode { get; set; } = string.Empty;
    public string SkuCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string BrandSlug { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string OwnershipType { get; set; } = "ThirdParty"; // ThirdParty | OwnBrand
    public string Category { get; set; } = string.Empty;
    public string SubCategory { get; set; } = string.Empty;
    public string SeasonCode { get; set; } = "AW26";
    public string Classification { get; set; } = "Fashion"; // Core | Fashion
    public string Gender { get; set; } = "Unisex";
    public string Fit { get; set; } = "Regular Fit";
    public string ColourName { get; set; } = string.Empty;
    public string ColourHex { get; set; } = "#111111";
    public string AvailableSizes { get; set; } = "S,M,L,XL";
    public decimal Mrp { get; set; }
    public decimal SellingPrice { get; set; }
    public int AvailableQty { get; set; }
    public string BadgeText { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string SecondaryImageUrl { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string FabricCare { get; set; } = string.Empty;
    public bool IsFeatured { get; set; }
    public bool IsNewArrival { get; set; }

    public int DiscountPercent => Mrp > SellingPrice && Mrp > 0
        ? (int)Math.Round((Mrp - SellingPrice) / Mrp * 100m)
        : 0;
}

public sealed class CatalogSearchRequest
{
    public string? Query { get; set; }
    public string? BrandSlug { get; set; }
    public IReadOnlyCollection<string>? BrandSlugs { get; set; }
    public string? OwnershipType { get; set; } // ThirdParty | OwnBrand
    public string? Gender { get; set; }        // Men | Women | Kids | Unisex
    public string? Category { get; set; }
    public string? Size { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string? StoreCode { get; set; }
    public bool OnlyNewArrivals { get; set; }
    public string SortBy { get; set; } = "featured"; // featured | newest | price-asc | price-desc
}

public sealed class ProductStoreStockDto
{
    public string StoreCode { get; set; } = string.Empty;
    public string StoreName { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string OpeningHours { get; set; } = string.Empty;
    public int OnHandQty { get; set; }
    public bool ClickAndCollectEnabled { get; set; }
    public bool IsDarkStoreEnabled { get; set; }
}

public sealed class ProductDetailDto
{
    public required CatalogProductDto Product { get; init; }
    public BrandStorefrontDto? Brand { get; init; }
    public IReadOnlyList<ProductStoreStockDto> StoreAvailability { get; init; } = [];
    public IReadOnlyList<CatalogProductDto> MoreFromBrand { get; init; } = [];
    public IReadOnlyList<CatalogProductDto> RelatedStyles { get; init; } = [];
}

public sealed class ShoppingBagItemDto
{
    public string SkuCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string BrandName { get; set; } = string.Empty;
    public string BrandSlug { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string ColourName { get; set; } = string.Empty;
    public string SelectedSize { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal Mrp { get; set; }
    public int Quantity { get; set; } = 1;
}

public sealed class CreateStoreOrderRequest
{
    public string? CustomerId { get; set; }
    [Required, StringLength(120, MinimumLength = 2)]
    public string CustomerName { get; set; } = string.Empty;
    [Required, EmailAddress, StringLength(180)]
    public string CustomerEmail { get; set; } = string.Empty;
    [Required, StringLength(30, MinimumLength = 8)]
    public string CustomerPhone { get; set; } = string.Empty;
    public string FulfillmentType { get; set; } = "Delivery"; // Delivery | StorePickup
    public string? PickupStoreCode { get; set; }
    public string? ShippingAddress { get; set; }
    public string? City { get; set; }
    public string? Pincode { get; set; }
    public string? PromoCode { get; set; }
    public List<ShoppingBagItemDto> Items { get; set; } = [];
}

public sealed class StoreOrderSummaryDto
{
    public long Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string FulfillmentType { get; set; } = "Delivery";
    public string? PickupStoreCode { get; set; }
    public string? PickupStoreName { get; set; }
    public string Status { get; set; } = "Confirmed";
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal TotalAmount { get; set; }
    public int ItemCount { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public List<ShoppingBagItemDto> Items { get; set; } = [];
}

public sealed class CareerOpeningSummaryDto
{
    public long Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string WorkMode { get; set; } = "On-site";
    public string EmploymentType { get; set; } = "Full-time";
    public string Summary { get; set; } = string.Empty;
}

