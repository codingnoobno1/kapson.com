using Microsoft.EntityFrameworkCore;
using Vispl_Kapson.Contracts.Storefront;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.DL.Enterprise;

public sealed class StorefrontAdminRepository(ErpDbContext db) : IStorefrontAdminRepository
{
    public async Task<StorefrontAdminDashboardDto> GetDashboardAsync(string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5.5));
        var storeChannels = (await ListStoreChannelsAsync(tenantKey, ct)).ToList();

        var brands = await db.Brands.AsNoTracking()
            .Where(b => b.TenantKey == tenant && b.IsActive)
            .OrderBy(b => b.BrandName)
            .ToListAsync(ct);

        var items = await db.FinSysItems.AsNoTracking()
            .Where(i => i.TenantKey == tenant && i.IsActive)
            .OrderBy(i => i.ProductNumber)
            .ToListAsync(ct);
        var itemLookup = items.ToDictionary(i => i.SkuCode, StringComparer.OrdinalIgnoreCase);

        var lots = await db.FinSysStockLots.AsNoTracking()
            .Where(l => l.TenantKey == tenant && l.OnHandQty > 0)
            .ToListAsync(ct);

        var brandRules = (await db.StoreBrandOnlineRules.AsNoTracking()
            .Where(r => r.TenantKey == tenant)
            .ToListAsync(ct))
            .ToDictionary(r => $"{r.LocationCode}|{r.BrandCode}", StringComparer.OrdinalIgnoreCase);

        var skuRules = (await db.StoreSkuOnlineRules.AsNoTracking()
            .Where(r => r.TenantKey == tenant)
            .ToListAsync(ct))
            .ToDictionary(r => $"{r.LocationCode}|{r.SkuCode}", StringComparer.OrdinalIgnoreCase);

        var rawPriceRules = await db.OnlinePriceRules.AsNoTracking()
            .Where(p => p.TenantKey == tenant)
            .OrderBy(p => p.SkuCode).ThenBy(p => p.LocationCode)
            .ToListAsync(ct);

        var activePriceRules = rawPriceRules
            .Where(p => p.IsActive && p.EffectiveFrom <= today && p.EffectiveTo >= today)
            .ToList();

        // Store x Brand Matrix with live in-stock SKU count per cell
        var matrix = new List<StoreBrandMatrixCellDto>();
        foreach (var store in storeChannels)
        {
            foreach (var brand in brands)
            {
                var key = $"{store.LocationCode}|{brand.BrandCode}";
                var isEnabled = brandRules.TryGetValue(key, out var rule) ? rule.IsEnabledOnline : true;
                var cellLots = lots.Where(l =>
                    string.Equals(l.LocationCode, store.LocationCode, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(l.BrandCode, brand.BrandCode, StringComparison.OrdinalIgnoreCase)).ToList();
                var inStockSkus = cellLots.Select(l => l.SkuCode).Distinct(StringComparer.OrdinalIgnoreCase).Count();
                var totalUnits = cellLots.Sum(l => l.OnHandQty);
                matrix.Add(new StoreBrandMatrixCellDto(store.LocationCode, brand.BrandCode, brand.BrandName, isEnabled, inStockSkus, totalUnits));
            }
        }

        // Per-Store Item Availability & Effective Price (real FIFO lots - safety buffer + KAPSONS NOW store-specific price)
        var availability = new List<StoreSkuOnlineRuleDto>();
        foreach (var store in storeChannels)
        {
            foreach (var item in items)
            {
                var brandKey = $"{store.LocationCode}|{item.BrandCode}";
                var brandOnline = brandRules.TryGetValue(brandKey, out var bRule) ? bRule.IsEnabledOnline : true;

                var skuKey = $"{store.LocationCode}|{item.SkuCode}";
                skuRules.TryGetValue(skuKey, out var sRule);
                var publish = sRule?.PublishOnWebsite ?? true;
                var hidden = sRule?.IsHiddenAtStore ?? false;
                var buffer = sRule?.SafetyBufferQty ?? 1;

                var matchingLots = lots.Where(l =>
                    string.Equals(l.LocationCode, store.LocationCode, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(l.SkuCode, item.SkuCode, StringComparison.OrdinalIgnoreCase)).ToList();

                var onHand = matchingLots.Sum(l => l.OnHandQty);
                var reserved = matchingLots.Sum(l => l.ReservedQty);
                var finSysMrp = matchingLots.Count > 0 ? matchingLots.Max(l => l.Mrp) : item.Mrp;

                var computedOnline = (!store.ShowOnWebsite || !store.ErpIsActive || !brandOnline || !publish || hidden)
                    ? 0
                    : Math.Max(0, onHand - reserved - buffer);

                // Resolve effective online price: Store/KAPSONS NOW override -> Chain-wide rule -> FinSys MRP
                var storePrice = activePriceRules.FirstOrDefault(p =>
                    string.Equals(p.SkuCode, item.SkuCode, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(p.LocationCode, store.LocationCode, StringComparison.OrdinalIgnoreCase));
                var chainPrice = activePriceRules.FirstOrDefault(p =>
                    string.Equals(p.SkuCode, item.SkuCode, StringComparison.OrdinalIgnoreCase) &&
                    string.IsNullOrWhiteSpace(p.LocationCode));

                var effectivePrice = storePrice?.OnlineSellingPrice ?? chainPrice?.OnlineSellingPrice ?? finSysMrp;
                var priceSource = storePrice is not null ? "Store Override (KAPSONS NOW)"
                    : chainPrice is not null ? "Chain-Wide Online"
                    : "FinSys MRP";

                // Show rows that either have stock at that store OR have an explicit rule/price override
                if (onHand > 0 || sRule is not null || storePrice is not null)
                {
                    availability.Add(new StoreSkuOnlineRuleDto
                    {
                        Id = sRule?.Id ?? 0,
                        LocationCode = store.LocationCode,
                        LocationName = store.LocationName,
                        SkuCode = item.SkuCode,
                        ItemName = item.ItemName,
                        BrandCode = item.BrandCode,
                        Classification = item.Classification,
                        PublishOnWebsite = publish,
                        IsHiddenAtStore = hidden,
                        SafetyBufferQty = buffer,
                        FinSysOnHandQty = onHand,
                        FinSysReservedQty = reserved,
                        ComputedOnlineQty = computedOnline,
                        FinSysMrp = finSysMrp,
                        EffectiveOnlinePrice = effectivePrice,
                        PriceSource = priceSource
                    });
                }
            }
        }

        var priceRuleDtos = rawPriceRules.Select(p =>
        {
            itemLookup.TryGetValue(p.SkuCode, out var item);
            var mrp = item?.Mrp ?? p.OnlineSellingPrice;
            var discPct = mrp > 0 ? Math.Round(((mrp - p.OnlineSellingPrice) / mrp) * 100m, 2) : 0m;
            return new OnlinePriceRuleDto
            {
                Id = p.Id,
                SkuCode = p.SkuCode,
                ItemName = item?.ItemName ?? p.SkuCode,
                BrandCode = item?.BrandCode ?? "-",
                Classification = item?.Classification ?? "Fashion",
                LocationCode = p.LocationCode,
                FinSysMrp = mrp,
                OnlineSellingPrice = p.OnlineSellingPrice,
                DiscountPercent = Math.Max(0m, discPct),
                EffectiveFrom = p.EffectiveFrom,
                EffectiveTo = p.EffectiveTo,
                IsActive = p.IsActive
            };
        }).ToList();

        var campaigns = await db.Campaigns.AsNoTracking()
            .OrderByDescending(c => c.IsActive).ThenBy(c => c.CampaignCode)
            .Select(c => new OnlineCampaignSummaryDto(
                c.Id, c.CampaignCode, c.Name, c.Classification, c.DiscountPercent,
                c.PromoCode, c.Channel, c.IsActive, c.ValidUntilUtc))
            .ToListAsync(ct);

        return new StorefrontAdminDashboardDto(
            storeChannels,
            matrix,
            availability,
            priceRuleDtos,
            campaigns,
            storeChannels.Count(s => s.ShowOnWebsite && s.ErpIsActive),
            storeChannels.Count(s => s.ShowOnWebsite && s.AllowKapsonsNow),
            availability.Where(a => a.ComputedOnlineQty > 0).Select(a => a.SkuCode).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
            priceRuleDtos.Count(p => p.IsActive && !string.IsNullOrWhiteSpace(p.LocationCode)),
            campaigns.Count(c => c.IsActive && c.ValidUntilUtc >= DateTimeOffset.UtcNow));
    }

    public async Task<(bool Succeeded, string Message)> SaveStoreChannelConfigAsync(
        StoreChannelConfigDto dto, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var locCode = dto.LocationCode.Trim().ToUpperInvariant();
        var loc = await db.FinSysLocations.AsNoTracking()
            .FirstOrDefaultAsync(l => l.TenantKey == tenant && l.LocationCode == locCode, ct);
        if (loc is null) return (false, $"Location '{locCode}' not found in FinSys Locations Master.");
        if (string.Equals(loc.LocationType, "Warehouse", StringComparison.OrdinalIgnoreCase))
            return (false, $"Warehouse '{locCode}' cannot be displayed on kapson.com.");

        var entity = await db.StoreChannelConfigs.FirstOrDefaultAsync(c => c.TenantKey == tenant && c.LocationCode == locCode, ct);
        if (entity is null)
        {
            entity = new StoreChannelConfigEntity { TenantKey = tenant, LocationCode = locCode };
            db.StoreChannelConfigs.Add(entity);
        }

        entity.ShowOnWebsite = dto.ShowOnWebsite;
        entity.AllowClickAndCollect = dto.AllowClickAndCollect;
        entity.AllowKapsonsNow = dto.AllowKapsonsNow;
        entity.ServiceablePincodes = dto.ServiceablePincodes?.Trim() ?? string.Empty;
        entity.CutoffTime = string.IsNullOrWhiteSpace(dto.CutoffTime) ? "20:00" : dto.CutoffTime.Trim();
        entity.DisplayOrder = dto.DisplayOrder;
        entity.UpdatedUtc = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(ct);
        return (true, $"Storefront visibility saved for {locCode} (ShowOnWebsite={entity.ShowOnWebsite}, KAPSONS NOW={entity.AllowKapsonsNow}).");
    }

    public async Task<(bool Succeeded, string Message)> ToggleStoreBrandAsync(
        string locationCode, string brandCode, bool isEnabledOnline, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var loc = locationCode.Trim().ToUpperInvariant();
        var br = brandCode.Trim().ToUpperInvariant();

        var entity = await db.StoreBrandOnlineRules.FirstOrDefaultAsync(
            r => r.TenantKey == tenant && r.LocationCode == loc && r.BrandCode == br, ct);
        if (entity is null)
        {
            entity = new StoreBrandOnlineRuleEntity { TenantKey = tenant, LocationCode = loc, BrandCode = br };
            db.StoreBrandOnlineRules.Add(entity);
        }

        entity.IsEnabledOnline = isEnabledOnline;
        entity.UpdatedUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"Store {loc} × Brand {br} is now {(isEnabledOnline ? "VISIBLE" : "HIDDEN")} on kapson.com.");
    }

    public async Task<(bool Succeeded, string Message)> SaveStoreSkuRuleAsync(
        string locationCode, string skuCode, bool publishOnWebsite, bool isHiddenAtStore, int safetyBufferQty,
        string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var loc = locationCode.Trim().ToUpperInvariant();
        var sku = skuCode.Trim().ToUpperInvariant();

        var entity = await db.StoreSkuOnlineRules.FirstOrDefaultAsync(
            r => r.TenantKey == tenant && r.LocationCode == loc && r.SkuCode == sku, ct);
        if (entity is null)
        {
            entity = new StoreSkuOnlineRuleEntity { TenantKey = tenant, LocationCode = loc, SkuCode = sku };
            db.StoreSkuOnlineRules.Add(entity);
        }

        entity.PublishOnWebsite = publishOnWebsite;
        entity.IsHiddenAtStore = isHiddenAtStore;
        entity.SafetyBufferQty = Math.Max(0, safetyBufferQty);
        entity.UpdatedUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"Updated online availability rule for {sku} at {loc} (Buffer={entity.SafetyBufferQty}, Hidden={entity.IsHiddenAtStore}).");
    }

    public async Task<(bool Succeeded, string Message)> SaveOnlinePriceRuleAsync(
        OnlinePriceRuleDto dto, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var sku = dto.SkuCode.Trim().ToUpperInvariant();
        var loc = string.IsNullOrWhiteSpace(dto.LocationCode) ? null : dto.LocationCode.Trim().ToUpperInvariant();

        var item = await db.FinSysItems.AsNoTracking().FirstOrDefaultAsync(i => i.TenantKey == tenant && i.SkuCode == sku, ct);
        if (item is null) return (false, $"SKU '{sku}' not found in FinSys Item Master.");
        if (dto.OnlineSellingPrice <= 0) return (false, "Online selling price must be greater than zero.");
        if (dto.OnlineSellingPrice > item.Mrp)
            return (false, $"Price blocked: ₹{dto.OnlineSellingPrice:N0} exceeds FinSys MRP ceiling of ₹{item.Mrp:N0}.");

        // Enforce Scope Doc PM-04 discount caps: Core <= 15%, Fashion <= 45%
        var discPct = item.Mrp > 0 ? Math.Round(((item.Mrp - dto.OnlineSellingPrice) / item.Mrp) * 100m, 2) : 0m;
        var maxCap = string.Equals(item.Classification, "Core", StringComparison.OrdinalIgnoreCase) ? 15m : 45m;
        if (discPct > maxCap)
            return (false, $"Markdown blocked (Scope PM-04): {discPct:N1}% exceeds the {maxCap:N0}% cap for {item.Classification} items (MRP ₹{item.Mrp:N0}).");

        var entity = await db.OnlinePriceRules.FirstOrDefaultAsync(
            p => p.TenantKey == tenant && p.SkuCode == sku && p.LocationCode == loc, ct);
        if (entity is null)
        {
            entity = new OnlinePriceRuleEntity { TenantKey = tenant, SkuCode = sku, LocationCode = loc };
            db.OnlinePriceRules.Add(entity);
        }

        entity.OnlineSellingPrice = dto.OnlineSellingPrice;
        entity.EffectiveFrom = dto.EffectiveFrom;
        entity.EffectiveTo = dto.EffectiveTo;
        entity.IsActive = dto.IsActive;
        entity.UpdatedUtc = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(ct);
        var scopeText = loc is null ? "Chain-Wide" : $"Store/KAPSONS NOW ({loc})";
        return (true, $"Saved {scopeText} online price for {sku}: ₹{entity.OnlineSellingPrice:N0} ({discPct:N1}% off MRP ₹{item.Mrp:N0}).");
    }

    public async Task<(bool Matched, string CampaignName, decimal DiscountPercent, decimal DiscountAmount)> ResolvePromoDiscountAsync(
        string? promoCode, decimal subtotal, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(promoCode) || subtotal <= 0)
            return (false, string.Empty, 0m, 0m);

        var code = promoCode.Trim().ToUpperInvariant();
        var now = DateTimeOffset.UtcNow;
        var campaign = await db.Campaigns.AsNoTracking()
            .FirstOrDefaultAsync(c => c.IsActive && c.ValidUntilUtc >= now && c.PromoCode.ToUpper() == code, ct);

        if (campaign is null) return (false, string.Empty, 0m, 0m);

        // Enforce Scope Doc PM-04 caps even on promo codes
        var maxCap = string.Equals(campaign.Classification, "Core", StringComparison.OrdinalIgnoreCase) ? 15m : 45m;
        var effectivePct = Math.Min(campaign.DiscountPercent, maxCap);
        var amount = Math.Round(subtotal * (effectivePct / 100m), 2);
        return (true, campaign.Name, effectivePct, amount);
    }

    public async Task<(bool Succeeded, string Message, decimal TotalCogs)> DeductFifoStockForSaleAsync(
        string locationCode, string skuCode, int quantity, string movementType, string documentNo, string actorUserName,
        string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        if (quantity <= 0) return (false, "Sale quantity must be greater than zero.", 0m);

        var loc = locationCode.Trim().ToUpperInvariant();
        var sku = skuCode.Trim().ToUpperInvariant();

        var openLots = await db.FinSysStockLots
            .Where(l => l.TenantKey == tenant && l.LocationCode == loc && l.SkuCode == sku && l.OnHandQty > 0)
            .OrderBy(l => l.BillDate).ThenBy(l => l.CreatedUtc).ThenBy(l => l.Id)
            .ToListAsync(ct);

        var totalOnHand = openLots.Sum(l => l.OnHandQty);
        if (totalOnHand < quantity)
            return (false, $"Insufficient FIFO stock at {loc} for {sku} (On Hand: {totalOnHand}, Required: {quantity}).", 0m);

        var remaining = quantity;
        decimal totalCogs = 0m;
        var now = DateTimeOffset.UtcNow;

        foreach (var lot in openLots)
        {
            if (remaining <= 0) break;
            var take = Math.Min(remaining, lot.OnHandQty);
            lot.OnHandQty -= take;
            if (lot.OnHandQty <= 0) lot.Status = "Exhausted";

            totalCogs += Math.Round(take * lot.CostRate, 2);

            db.FinSysStockMovements.Add(new FinSysStockMovementEntity
            {
                TenantKey = tenant,
                DocumentNo = documentNo,
                MovementType = movementType,
                LocationCode = loc,
                SkuCode = sku,
                LotCode = lot.LotCode,
                QuantityDelta = -take,
                UnitCost = lot.CostRate,
                Mrp = lot.Mrp,
                ReferenceNo = documentNo,
                Remarks = $"{movementType} FIFO deduction",
                CreatedBy = string.IsNullOrWhiteSpace(actorUserName) ? "System" : actorUserName.Trim(),
                CreatedUtc = now
            });

            remaining -= take;
        }

        await db.SaveChangesAsync(ct);
        return (true, $"Deducted {quantity} pcs of {sku} at {loc} via FIFO (COGS ₹{totalCogs:N2}).", totalCogs);
    }

    public async Task<IReadOnlyList<StoreChannelConfigDto>> ListStoreChannelsAsync(string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);

        // Warehouses are NEVER eligible for kapson.com display
        var eligibleLocations = await db.FinSysLocations.AsNoTracking()
            .Where(l => l.TenantKey == tenant && l.LocationType != "Warehouse")
            .OrderBy(l => l.LocationCode)
            .ToListAsync(ct);

        var channelConfigs = (await db.StoreChannelConfigs.AsNoTracking()
            .Where(c => c.TenantKey == tenant)
            .ToListAsync(ct))
            .ToDictionary(c => c.LocationCode, StringComparer.OrdinalIgnoreCase);

        return eligibleLocations.Select(loc =>
        {
            channelConfigs.TryGetValue(loc.LocationCode, out var cfg);
            return new StoreChannelConfigDto
            {
                Id = cfg?.Id ?? 0,
                LocationCode = loc.LocationCode,
                LocationName = loc.Name,
                LocationType = loc.LocationType,
                City = loc.City,
                ErpIsActive = loc.IsActive,
                ShowOnWebsite = cfg?.ShowOnWebsite ?? false,
                AllowClickAndCollect = cfg?.AllowClickAndCollect ?? false,
                AllowKapsonsNow = cfg?.AllowKapsonsNow ?? (loc.LocationType == "DarkStore"),
                ServiceablePincodes = cfg?.ServiceablePincodes ?? loc.Pincode,
                CutoffTime = cfg?.CutoffTime ?? "20:00",
                DisplayOrder = cfg?.DisplayOrder ?? 50
            };
        }).OrderBy(s => s.DisplayOrder).ThenBy(s => s.LocationCode).ToList();
    }

    public async Task<int> GetComputedOnlineQtyAsync(string locationCode, string skuCode, string tenantKey = "kapson", CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(locationCode) || string.IsNullOrWhiteSpace(skuCode)) return 0;

        var tenant = NormalizeTenant(tenantKey);
        var loc = locationCode.Trim().ToUpperInvariant();
        var sku = skuCode.Trim();
        var channels = await ListStoreChannelsAsync(tenant, ct);
        var store = channels.FirstOrDefault(c => string.Equals(c.LocationCode, loc, StringComparison.OrdinalIgnoreCase));
        if (store is null || !store.ShowOnWebsite || !store.ErpIsActive) return 0;

        var lots = (await db.FinSysStockLots.AsNoTracking()
            .Where(l => l.TenantKey == tenant && l.LocationCode == loc && l.OnHandQty > 0)
            .ToListAsync(ct))
            .Where(l => string.Equals(l.SkuCode, sku, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (lots.Count == 0) return 0;

        var brand = lots[0].BrandCode;
        var brandOff = await db.StoreBrandOnlineRules.AsNoTracking().AnyAsync(r =>
            r.TenantKey == tenant && r.LocationCode == loc && r.BrandCode == brand && !r.IsEnabledOnline, ct);
        if (brandOff) return 0;

        var skuRule = (await db.StoreSkuOnlineRules.AsNoTracking()
            .Where(r => r.TenantKey == tenant && r.LocationCode == loc)
            .ToListAsync(ct))
            .FirstOrDefault(r => string.Equals(r.SkuCode, sku, StringComparison.OrdinalIgnoreCase));
        if (skuRule is { PublishOnWebsite: false } || skuRule is { IsHiddenAtStore: true }) return 0;

        var buffer = skuRule?.SafetyBufferQty ?? 1;
        var onHand = lots.Sum(l => l.OnHandQty);
        var reserved = lots.Sum(l => l.ReservedQty);
        return Math.Max(0, onHand - reserved - buffer);
    }

    public async Task<(decimal? SellingPrice, decimal? Mrp, string? PriceSource)> TryResolveHubPriceAsync(
        string locationCode, string skuCode, string tenantKey = "kapson", CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(skuCode)) return (null, null, null);

        var tenant = NormalizeTenant(tenantKey);
        var loc = locationCode.Trim().ToUpperInvariant();
        var sku = skuCode.Trim();
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5.5));

        var rules = (await db.OnlinePriceRules.AsNoTracking()
            .Where(p => p.TenantKey == tenant && p.IsActive)
            .ToListAsync(ct))
            .Where(p => string.Equals(p.SkuCode, sku, StringComparison.OrdinalIgnoreCase)
                && p.EffectiveFrom <= today && p.EffectiveTo >= today)
            .ToList();
        var storePrice = rules.FirstOrDefault(p => string.Equals(p.LocationCode, loc, StringComparison.OrdinalIgnoreCase));
        var chainPrice = rules.FirstOrDefault(p => string.IsNullOrWhiteSpace(p.LocationCode));

        var item = (await db.FinSysItems.AsNoTracking()
            .Where(i => i.TenantKey == tenant)
            .ToListAsync(ct))
            .FirstOrDefault(i => string.Equals(i.SkuCode, sku, StringComparison.OrdinalIgnoreCase));
        var lots = (await db.FinSysStockLots.AsNoTracking()
            .Where(l => l.TenantKey == tenant && l.LocationCode == loc && l.OnHandQty > 0)
            .ToListAsync(ct))
            .Where(l => string.Equals(l.SkuCode, sku, StringComparison.OrdinalIgnoreCase))
            .ToList();
        decimal? finSysMrp = lots.Count > 0 ? lots.Max(l => l.Mrp) : item?.Mrp;

        if (storePrice is not null)
            return (storePrice.OnlineSellingPrice, finSysMrp ?? storePrice.OnlineSellingPrice, "Store Override (KAPSONS NOW)");
        if (chainPrice is not null)
            return (chainPrice.OnlineSellingPrice, finSysMrp ?? chainPrice.OnlineSellingPrice, "Chain-Wide Online");
        if (finSysMrp is not null)
            return (finSysMrp, finSysMrp, "FinSys MRP");
        return (null, null, null);
    }

    private static string NormalizeTenant(string tenantKey) =>
        string.IsNullOrWhiteSpace(tenantKey) ? "kapson" : tenantKey.Trim().ToLowerInvariant();
}
