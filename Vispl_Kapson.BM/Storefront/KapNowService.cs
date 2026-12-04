using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Contracts.Storefront;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.BM.Storefront;

/// <summary>
/// KAPSONS NOW customer boundary. Pincodes come from store channel config.
/// Hub stock is the published online quantity for the same catalog SKU.
/// Hub price is the store rule, then the chain rule, then FinSys MRP for that SKU,
/// and otherwise the published catalog price. There is no second catalog.
/// </summary>
public sealed class KapNowService(IStorefrontManager storefront, IStorefrontAdminRepository channels) : IKapNowService
{
    private static readonly TimeSpan IstOffset = TimeSpan.FromMinutes(330);

    public async Task<IReadOnlyList<string>> GetHubLocationCodesAsync(string tenantKey = "kapson", CancellationToken ct = default)
    {
        var rows = await channels.ListStoreChannelsAsync(tenantKey, ct);
        return rows.Where(c => c.ShowOnWebsite && c.ErpIsActive && c.AllowKapsonsNow)
            .Select(c => c.LocationCode)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<KapNowServiceabilityDto> GetServiceabilityAsync(string? pincode, DateTimeOffset? utcNow = null, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var digits = Digits(pincode);
        if (digits.Length != 6)
            return new KapNowServiceabilityDto { Pincode = digits };

        var matches = (await channels.ListStoreChannelsAsync(tenantKey, ct))
            .Where(c => c.ShowOnWebsite && c.ErpIsActive && c.AllowKapsonsNow && ListsPincode(c.ServiceablePincodes, digits))
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.LocationCode, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (matches.Count == 0)
            return new KapNowServiceabilityDto { Pincode = digits };

        var stores = await storefront.GetStoresAsync(activeOnly: true, tenantKey: tenantKey, ct: ct);
        var hubs = new List<KapNowHubDto>();
        foreach (var channel in matches)
        {
            var store = stores.FirstOrDefault(s => string.Equals(s.StoreCode, channel.LocationCode, StringComparison.OrdinalIgnoreCase));
            if (store is null || !store.IsActive) continue;
            hubs.Add(new KapNowHubDto
            {
                StoreCode = store.StoreCode,
                Name = store.Name,
                City = store.City,
                State = store.State,
                Pincode = store.Pincode,
                Address = store.Address,
                Latitude = store.Latitude,
                Longitude = store.Longitude,
                Phone = store.Phone,
                OpeningHours = store.OpeningHours,
                IsDarkStoreEnabled = store.IsDarkStoreEnabled,
                ClickAndCollectEnabled = store.ClickAndCollectEnabled,
                IsActive = store.IsActive,
                LocationType = string.IsNullOrWhiteSpace(channel.LocationType) ? "Store" : channel.LocationType,
                AllowKapsonsNow = true,
                AllowClickAndCollect = channel.AllowClickAndCollect,
                ServiceablePincodes = channel.ServiceablePincodes,
                CutoffTime = string.IsNullOrWhiteSpace(channel.CutoffTime) ? "21:30" : channel.CutoffTime.Trim()
            });
        }

        if (hubs.Count == 0)
            return new KapNowServiceabilityDto { Pincode = digits };

        var now = utcNow ?? DateTimeOffset.UtcNow;
        return new KapNowServiceabilityDto
        {
            Pincode = digits,
            Serviceable = true,
            WithinCutoff = IsOnOrBeforeCutoff(hubs[0].CutoffTime, now),
            Hubs = hubs
        };
    }

    public async Task<IReadOnlyList<KapNowHubDto>> GetHubsAsync(string? pincode, DateTimeOffset? utcNow = null, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var result = await GetServiceabilityAsync(pincode, utcNow, tenantKey, ct);
        return result.Hubs;
    }

    public async Task<ProductStoreStockDto?> GetHubStockAsync(string storeCode, string skuCode, string tenantKey = "kapson", CancellationToken ct = default)
    {
        if (!await IsKapNowHubAsync(storeCode, tenantKey, ct)) return null;
        var store = await FindStoreAsync(storeCode, tenantKey, ct);
        var product = await storefront.GetProductDetailAsync(skuCode, tenantKey, ct);
        if (store is null || product is null) return null;

        var qty = await channels.GetComputedOnlineQtyAsync(store.StoreCode, product.Product.SkuCode, tenantKey, ct);
        return new ProductStoreStockDto
        {
            StoreCode = store.StoreCode,
            StoreName = store.Name,
            City = store.City,
            Address = store.Address,
            OpeningHours = store.OpeningHours,
            OnHandQty = qty,
            ClickAndCollectEnabled = store.ClickAndCollectEnabled,
            IsDarkStoreEnabled = store.IsDarkStoreEnabled
        };
    }

    public async Task<KapNowPriceDto?> GetHubPriceAsync(string storeCode, string skuCode, string tenantKey = "kapson", CancellationToken ct = default)
    {
        if (!await IsKapNowHubAsync(storeCode, tenantKey, ct)) return null;
        var product = await storefront.GetProductDetailAsync(skuCode, tenantKey, ct);
        if (product is null) return null;

        var (selling, mrp, source) = await channels.TryResolveHubPriceAsync(storeCode, product.Product.SkuCode, tenantKey, ct);
        var qty = await channels.GetComputedOnlineQtyAsync(storeCode, product.Product.SkuCode, tenantKey, ct);
        return new KapNowPriceDto
        {
            SkuCode = product.Product.SkuCode,
            Mrp = mrp ?? product.Product.Mrp,
            SellingPrice = selling ?? product.Product.SellingPrice,
            AvailableQty = qty,
            PriceSource = source ?? "FinSys MRP"
        };
    }

    public async Task<KapNowPincodeResult> CheckPincodeAsync(string? pincode, DateTimeOffset? utcNow = null, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var gate = await GetServiceabilityAsync(pincode, utcNow, tenantKey, ct);
        if (gate.Pincode.Length != 6)
        {
            return new KapNowPincodeResult
            {
                Pincode = gate.Pincode,
                Message = "Enter a 6-digit pincode to see KAPSONS NOW or Click & Collect."
            };
        }

        if (!gate.Serviceable || gate.Hubs.Count == 0)
        {
            return new KapNowPincodeResult
            {
                Pincode = gate.Pincode,
                IsValidPincode = true,
                Message = $"30-minute delivery is not available for {gate.Pincode}. Checkout is Click & Collect."
            };
        }

        var hub = gate.Hubs[0];
        var stores = await storefront.GetStoresAsync(activeOnly: true, tenantKey: tenantKey, ct: ct);
        var store = stores.FirstOrDefault(s => string.Equals(s.StoreCode, hub.StoreCode, StringComparison.OrdinalIgnoreCase));
        if (!gate.WithinCutoff)
        {
            return new KapNowPincodeResult
            {
                Pincode = gate.Pincode,
                IsValidPincode = true,
                InHub = true,
                CutoffPassed = true,
                HubStoreCode = hub.StoreCode,
                HubName = hub.Name,
                HubCity = hub.City,
                CutoffTime = hub.CutoffTime,
                Store = store,
                Message = $"{hub.Name} delivers {gate.Pincode} in 30 minutes until {hub.CutoffTime} IST. That window has closed, so checkout is Click & Collect."
            };
        }

        return new KapNowPincodeResult
        {
            Pincode = gate.Pincode,
            IsValidPincode = true,
            InHub = true,
            OffersThirtyMinuteDelivery = true,
            HubStoreCode = hub.StoreCode,
            HubName = hub.Name,
            HubCity = hub.City,
            CutoffTime = hub.CutoffTime,
            Store = store,
            Message = $"KAPSONS NOW delivers {gate.Pincode} in 30 minutes from {hub.Name}. Order by {hub.CutoffTime} IST."
        };
    }

    public async Task<KapNowHubHome> GetHubHomeAsync(KapNowPincodeResult service, string? brandSlug = null, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var brands = (await storefront.GetPublishedBrandsAsync(tenantKey, ct))
            .Where(b => !b.IsDefaultFlagship)
            .ToList();

        var stocked = service.Store?.StockedBrandSlugs;
        if (!string.IsNullOrWhiteSpace(stocked))
        {
            var allowed = stocked.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            brands = brands.Where(b => allowed.Contains(b.Slug)).ToList();
        }

        var styles = (await storefront.SearchCatalogAsync(new CatalogSearchRequest
        {
            BrandSlug = string.IsNullOrWhiteSpace(brandSlug) ? null : brandSlug.Trim(),
            StoreCode = service.HubStoreCode,
            SortBy = "featured"
        }, tenantKey, ct)).ToList();

        if (!string.IsNullOrWhiteSpace(brandSlug))
            styles = styles.Where(p => string.Equals(p.BrandSlug, brandSlug.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        else
        {
            var featured = styles.Where(p => p.IsFeatured).ToList();
            styles = (featured.Count > 0 ? featured : styles).Take(8).ToList();
        }

        return new KapNowHubHome { Service = service, Brands = brands, Styles = styles };
    }

    public async Task<KapNowStorefrontDto> GetStorefrontAsync(string tenantKey = "kapson", CancellationToken ct = default)
    {
        var brands = await storefront.GetPublishedBrandsAsync(tenantKey, ct);
        var products = await storefront.SearchCatalogAsync(new CatalogSearchRequest { SortBy = "featured" }, tenantKey, ct);
        var stores = await storefront.GetStoresAsync(activeOnly: true, tenantKey: tenantKey, ct: ct);
        var hubs = await GetHubLocationCodesAsync(tenantKey, ct);
        return new KapNowStorefrontDto
        {
            Brands = brands,
            Products = products,
            Stores = stores.OrderBy(s => s.City).ThenBy(s => s.Name).ToList(),
            HubStoreCodes = hubs
        };
    }

    public Task<IReadOnlyList<CatalogProductDto>> SearchCatalogAsync(CatalogSearchRequest request, string tenantKey = "kapson", CancellationToken ct = default) =>
        storefront.SearchCatalogAsync(request, tenantKey, ct);

    public async Task<KapNowProductView?> GetProductAsync(string skuCode, KapNowPincodeResult? service, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var detail = await storefront.GetProductDetailAsync(skuCode, tenantKey, ct);
        if (detail is null) return null;

        var product = detail.Product;
        var sizes = product.AvailableSizes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var onHand = 0;
        decimal price = product.SellingPrice;
        decimal mrp = product.Mrp;
        var source = "FinSys MRP";

        if (!string.IsNullOrWhiteSpace(service?.HubStoreCode))
        {
            var stock = await GetHubStockAsync(service.HubStoreCode, product.SkuCode, tenantKey, ct);
            var quote = await GetHubPriceAsync(service.HubStoreCode, product.SkuCode, tenantKey, ct);
            onHand = stock?.OnHandQty ?? 0;
            if (quote is not null)
            {
                price = quote.SellingPrice;
                mrp = quote.Mrp;
                source = quote.PriceSource;
            }
        }

        var windowOpen = service?.OffersThirtyMinuteDelivery == true;
        return new KapNowProductView
        {
            Detail = detail,
            Price = price,
            Mrp = mrp,
            PriceSource = source,
            HubOnHandQty = onHand,
            HubDeliversInThirtyMinutes = windowOpen && onHand > 0,
            DeliveryNote = DescribeDelivery(service, onHand),
            Sizes = sizes,
            Service = service
        };
    }

    public async Task<IReadOnlyList<StoreLocationDto>> GetPickupStoresAsync(string tenantKey = "kapson", CancellationToken ct = default)
    {
        var stores = await storefront.GetStoresAsync(activeOnly: true, tenantKey: tenantKey, ct: ct);
        return stores.Where(s => s.ClickAndCollectEnabled).ToList();
    }

    public async Task<(StoreOrderSummaryDto? Order, string? Error)> PlaceOrderAsync(CreateStoreOrderRequest request, DateTimeOffset? utcNow = null, string tenantKey = "kapson", CancellationToken ct = default)
    {
        if (request.Items.Count == 0)
            return (null, "Your shopping bag is empty.");

        var wantsNow = string.Equals(request.FulfillmentType, "KapsonsNow", StringComparison.OrdinalIgnoreCase)
            || string.Equals(request.FulfillmentType, "Delivery", StringComparison.OrdinalIgnoreCase);

        if (wantsNow)
        {
            var check = await CheckPincodeAsync(request.Pincode, utcNow, tenantKey, ct);
            if (!check.OffersThirtyMinuteDelivery)
                return (null, check.IsValidPincode
                    ? check.Message
                    : "Enter the delivery pincode before placing a KAPSONS NOW order.");

            if (string.IsNullOrWhiteSpace(request.ShippingAddress))
                return (null, "Enter a delivery address for 30-minute delivery.");

            if (!string.IsNullOrWhiteSpace(request.PickupStoreCode) &&
                !string.Equals(request.PickupStoreCode, check.HubStoreCode, StringComparison.OrdinalIgnoreCase))
                return (null, $"30-minute delivery for {check.Pincode} is fulfilled by {check.HubName}.");

            request.FulfillmentType = "KapsonsNow";
            request.PickupStoreCode = check.HubStoreCode;
            request.City = string.IsNullOrWhiteSpace(request.City) ? check.HubCity : request.City;
            request.Pincode = check.Pincode;
        }
        else
        {
            request.FulfillmentType = "StorePickup";
            if (string.IsNullOrWhiteSpace(request.PickupStoreCode))
                return (null, "Choose a store for Click & Collect.");
        }

        return await storefront.CreateOrderAsync(request, tenantKey, ct);
    }

    public Task<IReadOnlyList<StoreOrderSummaryDto>> GetOrdersAsync(string emailOrCustomerId, string tenantKey = "kapson", CancellationToken ct = default) =>
        storefront.GetOrdersForCustomerAsync(emailOrCustomerId, tenantKey, ct);

    private async Task<bool> IsKapNowHubAsync(string storeCode, string tenantKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(storeCode)) return false;
        var code = storeCode.Trim();
        var rows = await channels.ListStoreChannelsAsync(tenantKey, ct);
        return rows.Any(c => c.ShowOnWebsite && c.ErpIsActive && c.AllowKapsonsNow
            && string.Equals(c.LocationCode, code, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<StoreLocationDto?> FindStoreAsync(string storeCode, string tenantKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(storeCode)) return null;
        var stores = await storefront.GetStoresAsync(activeOnly: true, tenantKey: tenantKey, ct: ct);
        return stores.FirstOrDefault(s => string.Equals(s.StoreCode, storeCode.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static string DescribeDelivery(KapNowPincodeResult? service, int onHand)
    {
        if (service is null || !service.IsValidPincode)
            return "Enter your pincode to see if a hub can deliver this style in 30 minutes.";

        if (!service.InHub)
            return $"30-minute delivery is not available for {service.Pincode}. Click & Collect only.";

        if (service.CutoffPassed)
            return $"{service.HubName} delivers in 30 minutes until {service.CutoffTime} IST. That window has closed, so this style is Click & Collect.";

        if (onHand <= 0)
            return $"{service.HubName} is open for 30-minute delivery until {service.CutoffTime} IST, but this style has no hub stock.";

        return $"Yes. {service.HubName} can deliver this style in 30 minutes. Order by {service.CutoffTime} IST. {onHand} in stock at this hub.";
    }

    private static bool ListsPincode(string? csv, string pincode)
    {
        if (string.IsNullOrWhiteSpace(csv)) return false;
        foreach (var part in csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Digits(part) == pincode) return true;
        }
        return false;
    }

    private static bool IsOnOrBeforeCutoff(string cutoff, DateTimeOffset utcNow)
    {
        if (!TimeOnly.TryParse(cutoff, out var cut)) return true;
        var ist = utcNow.ToOffset(IstOffset);
        return TimeOnly.FromTimeSpan(ist.TimeOfDay) <= cut;
    }

    private static string Digits(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        return new string(value.Where(char.IsDigit).ToArray());
    }
}
