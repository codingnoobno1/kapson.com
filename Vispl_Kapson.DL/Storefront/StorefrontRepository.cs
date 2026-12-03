using Microsoft.EntityFrameworkCore;
using Vispl_Kapson.Contracts.Caching;
using Vispl_Kapson.Contracts.Storefront;

using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.DL.Storefront;

public interface IStorefrontService
{
    Task<IReadOnlyList<BrandStorefrontDto>> GetPublishedBrandsAsync(string tenantKey = "kapson", CancellationToken ct = default);
    Task<IReadOnlyList<BrandStorefrontDto>> GetAllBrandsAsync(string tenantKey = "kapson", CancellationToken ct = default);
    Task<BrandStorefrontDto?> GetBrandBySlugAsync(string? slug, string tenantKey = "kapson", CancellationToken ct = default);
    Task<BrandStorefrontDto> SaveBrandAsync(BrandStorefrontDto dto, CancellationToken ct = default);

    Task<IReadOnlyList<StoreLocationDto>> GetStoresAsync(string? searchOrPincode = null, double? lat = null, double? lng = null, bool activeOnly = true, string tenantKey = "kapson", CancellationToken ct = default);
    Task<StoreLocationDto> SaveStoreAsync(StoreLocationDto dto, CancellationToken ct = default);

    Task<IReadOnlyList<CatalogProductDto>> GetCatalogAsync(string? brandSlug = null, string? storeCode = null, string? search = null, string tenantKey = "kapson", CancellationToken ct = default);
    Task<IReadOnlyList<CatalogProductDto>> SearchCatalogAsync(CatalogSearchRequest request, string tenantKey = "kapson", CancellationToken ct = default);
    Task<ProductDetailDto?> GetProductDetailAsync(string skuCode, string tenantKey = "kapson", CancellationToken ct = default);

    Task<(StoreOrderSummaryDto? Order, string? Error)> CreateOrderAsync(CreateStoreOrderRequest request, string tenantKey = "kapson", CancellationToken ct = default);
    Task<IReadOnlyList<StoreOrderSummaryDto>> GetOrdersForCustomerAsync(string emailOrCustomerId, string tenantKey = "kapson", CancellationToken ct = default);

    Task<IReadOnlyList<CareerOpeningSummaryDto>> GetPublishedCareersAsync(string tenantKey = "kapson", CancellationToken ct = default);
}

public sealed class StorefrontRepository(
    StorefrontDbContext db,
    IAppCache cache,
    IStockHoldStore stockHolds,
    IStorefrontAdminRepository? storefrontAdmin = null) : IStorefrontRepository
{
    public async Task<IReadOnlyList<BrandStorefrontDto>> GetPublishedBrandsAsync(string tenantKey = "kapson", CancellationToken ct = default)
    {
        var cacheKey = $"brands:published:{tenantKey}";
        var cached = await cache.GetAsync<List<BrandStorefrontDto>>(cacheKey, ct);
        if (cached is not null) return cached;

        var counts = await db.CatalogProducts.AsNoTracking()
            .Where(p => p.TenantKey == tenantKey && p.IsPublished)
            .GroupBy(p => p.BrandSlug)
            .Select(g => new { Slug = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Slug, x => x.Count, StringComparer.OrdinalIgnoreCase, ct);

        var totalPublished = counts.Values.Sum();

        var entities = await db.BrandStorefronts.AsNoTracking()
            .Where(b => b.TenantKey == tenantKey && b.IsPublished)
            .OrderBy(b => b.SortOrder)
            .ThenBy(b => b.BrandName)
            .ToListAsync(ct);

        var items = entities.Select(b =>
        {
            var dto = ToBrandDto(b);
            dto.ProductCount = b.IsDefaultFlagship
                ? totalPublished
                : counts.TryGetValue(b.Slug, out var cnt) ? cnt : 0;
            return dto;
        }).ToList();

        await cache.SetAsync(cacheKey, items, TimeSpan.FromMinutes(5), ct);
        return items;
    }

    public async Task<IReadOnlyList<BrandStorefrontDto>> GetAllBrandsAsync(string tenantKey = "kapson", CancellationToken ct = default) =>
        await db.BrandStorefronts.AsNoTracking()
            .Where(b => b.TenantKey == tenantKey)
            .OrderBy(b => b.SortOrder)
            .ThenBy(b => b.BrandName)
            .Select(b => ToBrandDto(b))
            .ToListAsync(ct);

    public async Task<BrandStorefrontDto?> GetBrandBySlugAsync(string? slug, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var brands = await GetPublishedBrandsAsync(tenantKey, ct);
        if (string.IsNullOrWhiteSpace(slug))
            return brands.FirstOrDefault(b => b.IsDefaultFlagship) ?? brands.FirstOrDefault();

        return brands.FirstOrDefault(b => string.Equals(b.Slug, slug.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public async Task<BrandStorefrontDto> SaveBrandAsync(BrandStorefrontDto dto, CancellationToken ct = default)
    {
        var slug = dto.Slug.Trim().ToLowerInvariant();
        var entity = dto.Id == 0
            ? await db.BrandStorefronts.SingleOrDefaultAsync(b => b.TenantKey == dto.TenantKey && b.Slug == slug, ct)
            : await db.BrandStorefronts.SingleOrDefaultAsync(b => b.Id == dto.Id, ct);

        if (entity is null)
        {
            entity = new BrandStorefrontEntity { TenantKey = dto.TenantKey };
            db.BrandStorefronts.Add(entity);
        }

        entity.Slug = slug;
        entity.BrandName = dto.BrandName.Trim();
        entity.PortalSubtitle = string.IsNullOrWhiteSpace(dto.PortalSubtitle) ? "OFFICIAL STOREFRONT" : dto.PortalSubtitle.Trim();
        entity.BrandInitial = string.IsNullOrWhiteSpace(dto.BrandInitial) ? entity.BrandName[..1].ToUpperInvariant() : dto.BrandInitial.Trim().ToUpperInvariant();
        entity.OwnershipType = dto.OwnershipType;
        entity.CountryOfOrigin = dto.CountryOfOrigin.Trim();
        entity.CustomDomain = string.IsNullOrWhiteSpace(dto.CustomDomain) ? null : dto.CustomDomain.Trim().ToLowerInvariant();
        entity.PrimaryColor = dto.PrimaryColor;
        entity.AccentColor = dto.AccentColor;
        entity.SurfaceColor = dto.SurfaceColor;
        entity.HeroEyebrow = dto.HeroEyebrow.Trim();
        entity.HeroTitle = dto.HeroTitle.Trim();
        entity.HeroSummary = dto.HeroSummary.Trim();
        entity.HighlightTitle = dto.HighlightTitle.Trim();
        entity.HighlightSubtitle = dto.HighlightSubtitle.Trim();
        entity.LogoUrl = string.IsNullOrWhiteSpace(dto.LogoUrl) ? null : dto.LogoUrl.Trim();
        entity.HeroImageUrl = dto.HeroImageUrl.Trim();
        entity.IsDefaultFlagship = dto.IsDefaultFlagship;
        entity.IsPublished = dto.IsPublished;
        entity.SortOrder = dto.SortOrder;
        entity.UpdatedUtc = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(ct);
        await cache.RemoveAsync($"brands:published:{dto.TenantKey}", ct);
        return ToBrandDto(entity);
    }

    public async Task<IReadOnlyList<StoreLocationDto>> GetStoresAsync(
        string? searchOrPincode = null, double? lat = null, double? lng = null, bool activeOnly = true, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var query = db.StoreLocations.AsNoTracking().Where(s => s.TenantKey == tenantKey);
        if (activeOnly) query = query.Where(s => s.IsActive);

        var list = (await query.OrderBy(s => s.City).ThenBy(s => s.Name).ToListAsync(ct))
            .Select(s => new StoreLocationDto
            {
                Id = s.Id,
                TenantKey = s.TenantKey,
                StoreCode = s.StoreCode,
                Name = s.Name,
                City = s.City,
                State = s.State,
                Pincode = s.Pincode,
                Address = s.Address,
                StoreGroup = s.StoreGroup,
                Latitude = s.Latitude,
                Longitude = s.Longitude,
                Phone = s.Phone,
                OpeningHours = s.OpeningHours,
                IsDarkStoreEnabled = s.IsDarkStoreEnabled,
                ClickAndCollectEnabled = s.ClickAndCollectEnabled,
                StockedBrandSlugs = s.StockedBrandSlugs,
                IsActive = s.IsActive,
                DistanceKm = lat.HasValue && lng.HasValue ? HaversineKm(lat.Value, lng.Value, s.Latitude, s.Longitude) : null
            }).ToList();

        if (!string.IsNullOrWhiteSpace(searchOrPincode))
        {
            var term = searchOrPincode.Trim();
            list = list.Where(s =>
                s.City.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.State.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.Pincode.StartsWith(term, StringComparison.OrdinalIgnoreCase) ||
                s.StoreCode.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        if (lat.HasValue && lng.HasValue)
        {
            list = list.OrderBy(s => s.DistanceKm ?? double.MaxValue).ToList();
        }

        return list;
    }

    public async Task<StoreLocationDto> SaveStoreAsync(StoreLocationDto dto, CancellationToken ct = default)
    {
        var code = dto.StoreCode.Trim().ToUpperInvariant();
        var entity = dto.Id == 0
            ? await db.StoreLocations.SingleOrDefaultAsync(s => s.TenantKey == dto.TenantKey && s.StoreCode == code, ct)
            : await db.StoreLocations.SingleOrDefaultAsync(s => s.Id == dto.Id, ct);

        if (entity is null)
        {
            entity = new StoreLocationEntity { TenantKey = dto.TenantKey };
            db.StoreLocations.Add(entity);
        }

        entity.StoreCode = code;
        entity.Name = dto.Name.Trim();
        entity.City = dto.City.Trim();
        entity.State = dto.State.Trim();
        entity.Pincode = dto.Pincode.Trim();
        entity.Address = dto.Address.Trim();
        entity.StoreGroup = dto.StoreGroup.Trim();
        entity.Latitude = dto.Latitude;
        entity.Longitude = dto.Longitude;
        entity.Phone = dto.Phone.Trim();
        entity.OpeningHours = dto.OpeningHours.Trim();
        entity.IsDarkStoreEnabled = dto.IsDarkStoreEnabled;
        entity.ClickAndCollectEnabled = dto.ClickAndCollectEnabled;
        entity.StockedBrandSlugs = dto.StockedBrandSlugs.Trim();
        entity.IsActive = dto.IsActive;
        entity.UpdatedUtc = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(ct);
        dto.Id = entity.Id;
        dto.StoreCode = entity.StoreCode;
        return dto;
    }

    public Task<IReadOnlyList<CatalogProductDto>> GetCatalogAsync(
        string? brandSlug = null, string? storeCode = null, string? search = null, string tenantKey = "kapson", CancellationToken ct = default) =>
        SearchCatalogAsync(new CatalogSearchRequest
        {
            BrandSlug = brandSlug,
            StoreCode = storeCode,
            Query = search
        }, tenantKey, ct);

    public async Task<IReadOnlyList<CatalogProductDto>> SearchCatalogAsync(
        CatalogSearchRequest request, string tenantKey = "kapson", CancellationToken ct = default)
    {
        HashSet<string>? allowedBrandsInStore = null;
        if (!string.IsNullOrWhiteSpace(request.StoreCode))
        {
            var store = await db.StoreLocations.AsNoTracking()
                .SingleOrDefaultAsync(s => s.TenantKey == tenantKey && s.StoreCode == request.StoreCode.Trim().ToUpperInvariant(), ct);
            if (store is not null && !string.IsNullOrWhiteSpace(store.StockedBrandSlugs))
            {
                allowedBrandsInStore = store.StockedBrandSlugs
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
            }
        }

        var query = db.CatalogProducts.AsNoTracking()
            .Where(p => p.TenantKey == tenantKey && p.IsPublished);

        if (!string.IsNullOrWhiteSpace(request.BrandSlug) &&
            !string.Equals(request.BrandSlug, "kapson", StringComparison.OrdinalIgnoreCase))
        {
            var slug = request.BrandSlug.Trim().ToLowerInvariant();
            query = query.Where(p => p.BrandSlug == slug);
        }

        if (request.BrandSlugs is { Count: > 0 })
        {
            var slugs = request.BrandSlugs.Select(s => s.Trim().ToLowerInvariant()).ToList();
            query = query.Where(p => slugs.Contains(p.BrandSlug));
        }

        if (!string.IsNullOrWhiteSpace(request.OwnershipType))
        {
            var own = request.OwnershipType.Trim();
            query = query.Where(p => p.OwnershipType == own);
        }

        if (!string.IsNullOrWhiteSpace(request.Gender))
        {
            var g = request.Gender.Trim();
            query = query.Where(p => p.Gender == g || (g != "Kids" && p.Gender == "Unisex"));
        }

        if (!string.IsNullOrWhiteSpace(request.Category))
        {
            var cat = request.Category.Trim();
            query = query.Where(p => p.Category == cat || p.SubCategory == cat);
        }

        if (request.MinPrice.HasValue)
            query = query.Where(p => p.SellingPrice >= request.MinPrice.Value);

        if (request.MaxPrice.HasValue)
            query = query.Where(p => p.SellingPrice <= request.MaxPrice.Value);

        if (request.OnlyNewArrivals)
            query = query.Where(p => p.IsNewArrival);

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var term = request.Query.Trim();
            query = query.Where(p =>
                p.ProductName.Contains(term) ||
                p.BrandName.Contains(term) ||
                p.Category.Contains(term) ||
                p.SubCategory.Contains(term) ||
                p.ColourName.Contains(term) ||
                p.Gender.Contains(term) ||
                p.Description.Contains(term));
        }

        var items = await query.ToListAsync(ct);

        if (allowedBrandsInStore is not null)
            items = items.Where(p => allowedBrandsInStore.Contains(p.BrandSlug)).ToList();

        if (!string.IsNullOrWhiteSpace(request.Size))
        {
            var sz = request.Size.Trim();
            items = items.Where(p => p.AvailableSizes
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Any(s => string.Equals(s, sz, StringComparison.OrdinalIgnoreCase))).ToList();
        }

        IEnumerable<CatalogProductEntity> ordered = request.SortBy?.ToLowerInvariant() switch
        {
            "price-asc" => items.OrderBy(p => p.SellingPrice).ThenBy(p => p.ProductName),
            "price-desc" => items.OrderByDescending(p => p.SellingPrice).ThenBy(p => p.ProductName),
            "newest" => items.OrderByDescending(p => p.IsNewArrival).ThenByDescending(p => p.Id),
            _ => items.OrderByDescending(p => p.IsFeatured).ThenBy(p => p.BrandName).ThenBy(p => p.ProductName)
        };

        return ordered.Select(ToProductDto).ToList();
    }

    public async Task<ProductDetailDto?> GetProductDetailAsync(string skuCode, string tenantKey = "kapson", CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(skuCode)) return null;
        var norm = skuCode.Trim();

        var entity = await db.CatalogProducts.AsNoTracking()
            .FirstOrDefaultAsync(p => p.TenantKey == tenantKey && p.IsPublished &&
                (p.SkuCode == norm || p.StyleCode == norm), ct);
        if (entity is null) return null;

        var product = ToProductDto(entity);
        var brand = await GetBrandBySlugAsync(entity.BrandSlug, tenantKey, ct);
        var stores = await GetStoresAsync(activeOnly: true, tenantKey: tenantKey, ct: ct);

        // Compute deterministic per-store stock distribution from global inventory & stocked brand list
        var stockList = new List<ProductStoreStockDto>();
        var eligibleStores = stores.Where(s =>
            s.StockedBrandSlugs.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Any(b => string.Equals(b, entity.BrandSlug, StringComparison.OrdinalIgnoreCase))).ToList();

        var storeIndex = 0;
        foreach (var store in stores)
        {
            var carriesBrand = eligibleStores.Any(e => e.StoreCode == store.StoreCode);
            var onHand = 0;
            if (carriesBrand)
            {
                var baseShare = Math.Max(2, entity.GlobalAvailableQty / Math.Max(1, eligibleStores.Count));
                var variance = ((int)entity.Id + storeIndex * 3) % 5;
                onHand = Math.Max(1, baseShare + variance - 2);
                var held = await stockHolds.GetReservedAsync(store.StoreCode, entity.SkuCode, ct);
                onHand = Math.Max(0, onHand - held);
                storeIndex++;
            }

            stockList.Add(new ProductStoreStockDto
            {
                StoreCode = store.StoreCode,
                StoreName = store.Name,
                City = store.City,
                Address = store.Address,
                OpeningHours = store.OpeningHours,
                OnHandQty = onHand,
                ClickAndCollectEnabled = store.ClickAndCollectEnabled,
                IsDarkStoreEnabled = store.IsDarkStoreEnabled
            });
        }

        var moreFromBrand = (await db.CatalogProducts.AsNoTracking()
            .Where(p => p.TenantKey == tenantKey && p.IsPublished && p.BrandSlug == entity.BrandSlug && p.Id != entity.Id)
            .OrderByDescending(p => p.IsFeatured)
            .Take(4)
            .ToListAsync(ct)).Select(ToProductDto).ToList();

        var related = (await db.CatalogProducts.AsNoTracking()
            .Where(p => p.TenantKey == tenantKey && p.IsPublished && p.BrandSlug != entity.BrandSlug &&
                        (p.Gender == entity.Gender || p.Category == entity.Category))
            .OrderByDescending(p => p.IsFeatured)
            .Take(4)
            .ToListAsync(ct)).Select(ToProductDto).ToList();

        return new ProductDetailDto
        {
            Product = product,
            Brand = brand,
            StoreAvailability = stockList,
            MoreFromBrand = moreFromBrand,
            RelatedStyles = related
        };
    }

    public async Task<(StoreOrderSummaryDto? Order, string? Error)> CreateOrderAsync(
        CreateStoreOrderRequest request, string tenantKey = "kapson", CancellationToken ct = default)
    {
        if (request.Items.Count == 0)
            return (null, "Your shopping bag is empty.");

        var skuSet = request.Items.Select(i => i.SkuCode).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var catalogMap = await db.CatalogProducts
            .Where(p => p.TenantKey == tenantKey && skuSet.Contains(p.SkuCode))
            .ToDictionaryAsync(p => p.SkuCode, StringComparer.OrdinalIgnoreCase, ct);

        var isPickup = string.Equals(request.FulfillmentType, "StorePickup", StringComparison.OrdinalIgnoreCase);
        var isKapNow = string.Equals(request.FulfillmentType, "KapsonsNow", StringComparison.OrdinalIgnoreCase);
        if (isKapNow && string.IsNullOrWhiteSpace(request.PickupStoreCode))
            return (null, "Choose a KAPSONS NOW hub for 30-minute delivery.");

        string? pickupStoreName = null;
        var holdStoreCode = isKapNow ? request.PickupStoreCode!.Trim() : request.PickupStoreCode ?? "STR-CHD-01";
        if ((isPickup || isKapNow) && !string.IsNullOrWhiteSpace(request.PickupStoreCode))
        {
            var store = await db.StoreLocations.AsNoTracking()
                .FirstOrDefaultAsync(s => s.TenantKey == tenantKey && s.StoreCode == request.PickupStoreCode, ct);
            pickupStoreName = store?.Name ?? request.PickupStoreCode;
        }

        decimal subtotal = 0;
        var orderItems = new List<StoreOrderItemEntity>();
        foreach (var line in request.Items)
        {
            if (line.Quantity <= 0) continue;
            if (!catalogMap.TryGetValue(line.SkuCode, out var prod))
                return (null, $"Product '{line.ProductName}' is no longer available.");

            decimal unitPrice = prod.SellingPrice;
            decimal mrp = prod.Mrp;
            var reserveCap = Math.Max(1, prod.GlobalAvailableQty);
            if (isKapNow)
            {
                if (storefrontAdmin is null)
                    return (null, "KAPSONS NOW hub stock is not available for this order.");

                var hubQty = await storefrontAdmin.GetComputedOnlineQtyAsync(holdStoreCode, prod.SkuCode, tenantKey, ct);
                reserveCap = hubQty;
                var (hubSelling, hubMrp, _) = await storefrontAdmin.TryResolveHubPriceAsync(holdStoreCode, prod.SkuCode, tenantKey, ct);
                unitPrice = hubSelling ?? prod.SellingPrice;
                mrp = hubMrp ?? prod.Mrp;
            }

            var reserved = await stockHolds.TryReserveAsync(holdStoreCode, prod.SkuCode, line.Quantity, reserveCap, TimeSpan.FromMinutes(15), ct);
            if (!reserved)
                return (null, $"Insufficient stock for {prod.ProductName}.");

            subtotal += unitPrice * line.Quantity;
            orderItems.Add(new StoreOrderItemEntity
            {
                SkuCode = prod.SkuCode,
                ProductName = prod.ProductName,
                BrandName = prod.BrandName,
                BrandSlug = prod.BrandSlug,
                ImageUrl = prod.ImageUrl,
                ColourName = prod.ColourName,
                SelectedSize = string.IsNullOrWhiteSpace(line.SelectedSize) ? "M" : line.SelectedSize,
                UnitPrice = unitPrice,
                Mrp = mrp,
                Quantity = line.Quantity
            });
        }

        if (orderItems.Count == 0)
            return (null, "No valid items in bag.");

        decimal discount = 0;
        if (!string.IsNullOrWhiteSpace(request.PromoCode))
        {
            if (storefrontAdmin is not null)
            {
                var promo = await storefrontAdmin.ResolvePromoDiscountAsync(request.PromoCode, subtotal, ct);
                if (promo.Matched) discount = promo.DiscountAmount;
            }
            else if (string.Equals(request.PromoCode.Trim(), "KAPSON10", StringComparison.OrdinalIgnoreCase))
            {
                discount = Math.Round(subtotal * 0.10m, 0);
            }
        }

        var shipping = string.Equals(request.FulfillmentType, "StorePickup", StringComparison.OrdinalIgnoreCase) || subtotal >= 4999m
            ? 0m
            : 199m;

        var total = Math.Max(0, subtotal - discount + shipping);
        var orderNumber = $"KPS-{DateTime.UtcNow:yyMMdd}-{Random.Shared.Next(1000, 9999)}";

        var order = new StoreOrderEntity
        {
            TenantKey = tenantKey,
            OrderNumber = orderNumber,
            CustomerId = request.CustomerId,
            CustomerName = request.CustomerName.Trim(),
            CustomerEmail = request.CustomerEmail.Trim().ToLowerInvariant(),
            CustomerPhone = request.CustomerPhone.Trim(),
            FulfillmentType = request.FulfillmentType,
            PickupStoreCode = request.PickupStoreCode,
            PickupStoreName = pickupStoreName,
            ShippingAddress = request.ShippingAddress?.Trim(),
            City = request.City?.Trim(),
            Pincode = request.Pincode?.Trim(),
            Status = string.Equals(request.FulfillmentType, "StorePickup", StringComparison.OrdinalIgnoreCase)
                ? "Ready for Store Pickup"
                : "Confirmed",
            Subtotal = subtotal,
            DiscountAmount = discount,
            ShippingFee = shipping,
            TotalAmount = total,
            CreatedUtc = DateTimeOffset.UtcNow,
            Items = orderItems
        };

        db.StoreOrders.Add(order);
        await db.SaveChangesAsync(ct);

        return (ToOrderDto(order), null);
    }

    public async Task<IReadOnlyList<StoreOrderSummaryDto>> GetOrdersForCustomerAsync(
        string emailOrCustomerId, string tenantKey = "kapson", CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(emailOrCustomerId)) return [];
        var key = emailOrCustomerId.Trim().ToLowerInvariant();

        var orders = await db.StoreOrders.AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.TenantKey == tenantKey &&
                (o.CustomerEmail == key || (o.CustomerId != null && o.CustomerId == emailOrCustomerId)))
            .OrderByDescending(o => o.CreatedUtc)
            .Take(20)
            .ToListAsync(ct);

        return orders.Select(ToOrderDto).ToList();
    }

        public async Task<(int TotalOrders, decimal TotalRevenue, int PublishedBrands, int ActiveStores, int DarkStores)> GetDigitalSummaryAsync(string tenantKey = "kapson", CancellationToken ct = default)
    {
        var orders = await db.StoreOrders.AsNoTracking().Where(o => o.TenantKey == tenantKey).ToListAsync(ct);
        var brands = await db.BrandStorefronts.AsNoTracking().CountAsync(b => b.TenantKey == tenantKey && b.IsPublished && !b.IsDefaultFlagship, ct);
        var stores = await db.StoreLocations.AsNoTracking().Where(s => s.TenantKey == tenantKey && s.IsActive).ToListAsync(ct);
        return (orders.Count, orders.Sum(o => o.TotalAmount), brands, stores.Count, stores.Count(s => s.IsDarkStoreEnabled));
    }

    public async Task<IReadOnlyList<CareerOpeningSummaryDto>> GetPublishedCareersAsync(string tenantKey = "kapson", CancellationToken ct = default) =>
        await db.CareerOpenings.AsNoTracking()
            .Where(c => c.TenantKey == tenantKey && c.IsPublished)
            .OrderBy(c => c.Department)
            .ThenBy(c => c.Title)
            .Select(c => new CareerOpeningSummaryDto
            {
                Id = c.Id,
                Slug = c.Slug,
                Title = c.Title,
                Department = c.Department,
                Location = c.Location,
                WorkMode = c.WorkMode,
                EmploymentType = c.EmploymentType,
                Summary = c.Summary
            })
            .ToListAsync(ct);

    private static BrandStorefrontDto ToBrandDto(BrandStorefrontEntity b) => new()
    {
        Id = b.Id,
        TenantKey = b.TenantKey,
        Slug = b.Slug,
        BrandName = b.BrandName,
        PortalSubtitle = b.PortalSubtitle,
        BrandInitial = b.BrandInitial,
        OwnershipType = b.OwnershipType,
        CountryOfOrigin = b.CountryOfOrigin,
        CustomDomain = b.CustomDomain,
        PrimaryColor = b.PrimaryColor,
        AccentColor = b.AccentColor,
        SurfaceColor = b.SurfaceColor,
        HeroEyebrow = b.HeroEyebrow,
        HeroTitle = b.HeroTitle,
        HeroSummary = b.HeroSummary,
        HighlightTitle = b.HighlightTitle,
        HighlightSubtitle = b.HighlightSubtitle,
        LogoUrl = b.LogoUrl,
        HeroImageUrl = b.HeroImageUrl,
        IsDefaultFlagship = b.IsDefaultFlagship,
        IsPublished = b.IsPublished,
        SortOrder = b.SortOrder,
        UpdatedUtc = b.UpdatedUtc
    };

    private static CatalogProductDto ToProductDto(CatalogProductEntity p) => new()
    {
        Id = p.Id,
        StyleCode = p.StyleCode,
        SkuCode = p.SkuCode,
        ProductName = p.ProductName,
        BrandSlug = p.BrandSlug,
        BrandName = p.BrandName,
        OwnershipType = p.OwnershipType,
        Category = p.Category,
        SubCategory = p.SubCategory,
        SeasonCode = p.SeasonCode,
        Classification = p.Classification,
        Gender = p.Gender,
        Fit = p.Fit,
        ColourName = p.ColourName,
        ColourHex = p.ColourHex,
        AvailableSizes = p.AvailableSizes,
        Mrp = p.Mrp,
        SellingPrice = p.SellingPrice,
        AvailableQty = p.GlobalAvailableQty,
        BadgeText = p.BadgeText,
        ImageUrl = p.ImageUrl,
        SecondaryImageUrl = p.SecondaryImageUrl,
        Description = p.Description,
        FabricCare = p.FabricCare,
        IsFeatured = p.IsFeatured,
        IsNewArrival = p.IsNewArrival
    };

    private static StoreOrderSummaryDto ToOrderDto(StoreOrderEntity o) => new()
    {
        Id = o.Id,
        OrderNumber = o.OrderNumber,
        CustomerName = o.CustomerName,
        CustomerEmail = o.CustomerEmail,
        FulfillmentType = o.FulfillmentType,
        PickupStoreCode = o.PickupStoreCode,
        PickupStoreName = o.PickupStoreName,
        Status = o.Status,
        Subtotal = o.Subtotal,
        DiscountAmount = o.DiscountAmount,
        ShippingFee = o.ShippingFee,
        TotalAmount = o.TotalAmount,
        ItemCount = o.Items.Sum(i => i.Quantity),
        CreatedUtc = o.CreatedUtc,
        Items = o.Items.Select(i => new ShoppingBagItemDto
        {
            SkuCode = i.SkuCode,
            ProductName = i.ProductName,
            BrandName = i.BrandName,
            BrandSlug = i.BrandSlug,
            ImageUrl = i.ImageUrl,
            ColourName = i.ColourName,
            SelectedSize = i.SelectedSize,
            UnitPrice = i.UnitPrice,
            Mrp = i.Mrp,
            Quantity = i.Quantity
        }).ToList()
    };

    private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371.0;
        var dLat = (lat2 - lat1) * Math.PI / 180.0;
        var dLon = (lon2 - lon1) * Math.PI / 180.0;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return Math.Round(R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a)), 1);
    }
}

