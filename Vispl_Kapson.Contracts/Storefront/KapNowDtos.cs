namespace Vispl_Kapson.Contracts.Storefront;

public sealed class KapNowServiceabilityDto
{
    public string Pincode { get; set; } = string.Empty;
    public bool Serviceable { get; set; }
    public bool WithinCutoff { get; set; }
    public List<KapNowHubDto> Hubs { get; set; } = [];
}

/// <summary>
/// Public store pin plus the channel fields a KAPSONS NOW screen needs.
/// No warehouse, GSTIN, cost centre, lot, or cost fields.
/// </summary>
public sealed class KapNowHubDto
{
    public string StoreCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Pincode { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string OpeningHours { get; set; } = string.Empty;
    public bool IsDarkStoreEnabled { get; set; }
    public bool ClickAndCollectEnabled { get; set; }
    public bool IsActive { get; set; } = true;
    public string LocationType { get; set; } = "Store";
    public bool AllowKapsonsNow { get; set; }
    public bool AllowClickAndCollect { get; set; }
    public string ServiceablePincodes { get; set; } = string.Empty;
    public string CutoffTime { get; set; } = string.Empty;
}

public sealed class KapNowPriceDto
{
    public string SkuCode { get; set; } = string.Empty;
    public decimal Mrp { get; set; }
    public decimal SellingPrice { get; set; }
    public int AvailableQty { get; set; }
    public string PriceSource { get; set; } = "FinSys MRP";
}

/// <summary>
/// Customer-facing KAPSONS NOW result. Pincode coverage comes from store channel config,
/// not a second catalog.
/// </summary>
public sealed class KapNowPincodeResult
{
    public string Pincode { get; init; } = string.Empty;
    public bool IsValidPincode { get; init; }
    public bool InHub { get; init; }
    public bool OffersThirtyMinuteDelivery { get; init; }
    public bool CutoffPassed { get; init; }
    public string? HubStoreCode { get; init; }
    public string? HubName { get; init; }
    public string? HubCity { get; init; }
    public string? CutoffTime { get; init; }
    public string Message { get; init; } = string.Empty;
    public StoreLocationDto? Store { get; init; }

    public string FulfillmentType => OffersThirtyMinuteDelivery ? "KapsonsNow" : "StorePickup";
}

public sealed class KapNowHubHome
{
    public required KapNowPincodeResult Service { get; init; }
    public IReadOnlyList<BrandStorefrontDto> Brands { get; init; } = [];
    public IReadOnlyList<CatalogProductDto> Styles { get; init; } = [];
}

/// <summary>
/// The same published brands, catalog rows, and stores the website renders.
/// Product <see cref="CatalogProductDto.ImageUrl"/> values are the website images.
/// </summary>
public sealed class KapNowStorefrontDto
{
    public IReadOnlyList<BrandStorefrontDto> Brands { get; init; } = [];
    public IReadOnlyList<CatalogProductDto> Products { get; init; } = [];
    public IReadOnlyList<StoreLocationDto> Stores { get; init; } = [];
    public IReadOnlyList<string> HubStoreCodes { get; init; } = [];
}

public sealed class KapNowProductView
{
    public required ProductDetailDto Detail { get; init; }
    public decimal Price { get; init; }
    public decimal Mrp { get; init; }
    public string PriceSource { get; init; } = "kapson.com catalog";
    public int HubOnHandQty { get; init; }
    public bool HubDeliversInThirtyMinutes { get; init; }
    public string DeliveryNote { get; init; } = string.Empty;
    public IReadOnlyList<string> Sizes { get; init; } = [];
    public KapNowPincodeResult? Service { get; init; }
}
