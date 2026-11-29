using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Vispl_Kapson.Contracts.Finance;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.DL.Enterprise;

public sealed class FinSysCoreRepository(ErpDbContext db) : IFinSysCoreRepository
{
    public async Task<FinSysCoreDashboardDto> GetDashboardAsync(string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var accounts = await db.ChartOfAccounts.AsNoTracking()
            .Where(x => x.TenantKey == tenant)
            .OrderBy(x => x.AccountCode)
            .Select(x => new FinSysAccountDto
            {
                Id = x.Id, AccountCode = x.AccountCode, AccountName = x.AccountName,
                AccountType = x.AccountType, AccountGroup = x.AccountGroup, Level = x.Level,
                Nature = x.Nature, Currency = x.Currency, IsPostable = x.IsPostable, IsActive = x.IsActive
            }).ToListAsync(ct);

        var locations = await db.FinSysLocations.AsNoTracking()
            .Where(x => x.TenantKey == tenant)
            .OrderBy(x => x.LocationType).ThenBy(x => x.LocationCode)
            .Select(x => new FinSysLocationDto
            {
                Id = x.Id, LocationCode = x.LocationCode, Name = x.Name, LocationType = x.LocationType,
                LocationGroup = x.LocationGroup, City = x.City, State = x.State, Pincode = x.Pincode,
                Gstin = x.Gstin, CostCentreCode = x.CostCentreCode, IsActive = x.IsActive
            }).ToListAsync(ct);

        var locationLookup = locations.ToDictionary(l => l.LocationCode, StringComparer.OrdinalIgnoreCase);

        var rawItems = await db.FinSysItems.AsNoTracking()
            .Where(x => x.TenantKey == tenant)
            .OrderBy(x => x.ProductNumber)
            .ToListAsync(ct);

        var itemLookup = rawItems.ToDictionary(i => i.SkuCode, StringComparer.OrdinalIgnoreCase);

        var rawLots = await db.FinSysStockLots.AsNoTracking()
            .Where(x => x.TenantKey == tenant)
            .OrderBy(x => x.BillDate).ThenBy(x => x.Id)
            .ToListAsync(ct);

        var brandItemCounts = rawItems.GroupBy(i => i.BrandCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);

        var brands = await db.Brands.AsNoTracking()
            .Where(x => x.TenantKey == tenant)
            .OrderBy(x => x.BrandName)
            .Select(x => new FinSysBrandDto
            {
                Id = x.Id, BrandCode = x.BrandCode, BrandName = x.BrandName,
                CountryOfOrigin = x.CountryOfOrigin, OwnershipType = x.OwnershipType,
                ValuationMethod = x.ValuationMethod, IsActive = x.IsActive
            }).ToListAsync(ct);
        foreach (var b in brands)
        {
            b.ItemCount = brandItemCounts.TryGetValue(b.BrandCode, out var cnt) ? cnt : 0;
        }

        var seasons = await db.FinSysSeasons.AsNoTracking()
            .Where(x => x.TenantKey == tenant)
            .OrderBy(x => x.SeasonCode)
            .Select(x => new FinSysSeasonDto
            {
                Id = x.Id, SeasonCode = x.SeasonCode, Name = x.Name, SeasonType = x.SeasonType,
                FreshWindowStart = x.FreshWindowStart, FreshWindowEnd = x.FreshWindowEnd, IsActive = x.IsActive
            }).ToListAsync(ct);

        var hsnCodes = await db.FinSysHsnCodes.AsNoTracking()
            .Where(x => x.TenantKey == tenant)
            .OrderBy(x => x.Code)
            .Select(x => new FinSysHsnDto
            {
                Id = x.Id, Code = x.Code, Kind = x.Kind, Description = x.Description,
                Chapter = x.Chapter, GstRatePercent = x.GstRatePercent, CessPercent = x.CessPercent, IsActive = x.IsActive
            }).ToListAsync(ct);

        var brandMaps = await db.FinSysBrandAttributeMaps.AsNoTracking()
            .Where(x => x.TenantKey == tenant)
            .OrderBy(x => x.BrandCode).ThenBy(x => x.AttributeType).ThenBy(x => x.BrandValue)
            .Select(x => new FinSysBrandMapDto
            {
                Id = x.Id, BrandCode = x.BrandCode, AttributeType = x.AttributeType,
                BrandValue = x.BrandValue, KapsonStandardGroup = x.KapsonStandardGroup,
                KapsonValue = x.KapsonValue, IsActive = x.IsActive
            }).ToListAsync(ct);

        var lotsBySku = rawLots.GroupBy(l => l.SkuCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        var items = rawItems.Select(x =>
        {
            var skuLots = lotsBySku.TryGetValue(x.SkuCode, out var list) ? list : [];
            return new FinSysItemDto
            {
                Id = x.Id, ProductNumber = x.ProductNumber, StyleCode = x.StyleCode, SkuCode = x.SkuCode,
                ItemName = x.ItemName, ItemKind = x.ItemKind, BrandCode = x.BrandCode, SubBrand = x.SubBrand,
                Category = x.Category, SubCategory = x.SubCategory, ItemGroupCode = x.ItemGroupCode,
                Classification = x.Classification, Grade = x.Grade, SeasonCode = x.SeasonCode,
                Gender = x.Gender, Fabric = x.Fabric, Fit = x.Fit, Colour = x.Colour,
                SizeGroup = x.SizeGroup, Size = x.Size, EanBarcode = x.EanBarcode,
                BaseUom = x.BaseUom, Moq = x.Moq, HsnCode = x.HsnCode, GstRatePercent = x.GstRatePercent,
                BasicRate = x.BasicRate, Mrp = x.Mrp, SellingPrice = x.SellingPrice, StandardCost = x.StandardCost,
                ValuationMethod = x.ValuationMethod, ReorderLevel = x.ReorderLevel,
                MinStock = x.MinStock, MaxStock = x.MaxStock, IsActive = x.IsActive,
                TotalOnHandQty = skuLots.Sum(l => l.OnHandQty),
                TotalReservedQty = skuLots.Sum(l => l.ReservedQty),
                TotalStockValue = skuLots.Sum(l => l.OnHandQty * l.CostRate),
                UpdatedUtc = x.UpdatedUtc
            };
        }).ToList();

        var stockLots = rawLots.Select(l =>
        {
            locationLookup.TryGetValue(l.LocationCode, out var loc);
            itemLookup.TryGetValue(l.SkuCode, out var item);
            var ageingDays = Math.Max(0, today.DayNumber - l.BillDate.DayNumber);
            return new FinSysStockLotDto(
                l.Id, l.LotCode, l.PurchaseBillNo, l.BillDate,
                l.LocationCode, loc?.Name ?? l.LocationCode, loc?.LocationType ?? "Store",
                l.SkuCode, l.StyleCode, item?.ItemName ?? l.SkuCode, l.BrandCode,
                item?.Classification ?? "Fashion",
                l.ReceivedQty, l.OnHandQty, l.ReservedQty,
                l.CostRate, l.Mrp, l.SellingPrice,
                Math.Round(l.OnHandQty * l.CostRate, 2),
                ageingDays,
                l.OnHandQty <= 0 ? "Exhausted" : l.Status);
        }).ToList();

        var summaryRows = stockLots
            .GroupBy(l => new { l.LocationCode, l.SkuCode })
            .Select(g =>
            {
                var first = g.First();
                itemLookup.TryGetValue(g.Key.SkuCode, out var item);
                var onHand = g.Sum(x => x.OnHandQty);
                var reserved = g.Sum(x => x.ReservedQty);
                var available = Math.Max(0, onHand - reserved);
                var stockVal = g.Sum(x => x.StockValue);
                var avgCost = onHand > 0 ? Math.Round(stockVal / onHand, 2) : (item?.StandardCost ?? first.CostRate);
                var minStock = item?.MinStock ?? 4;
                var reorder = item?.ReorderLevel ?? 8;
                var maxStock = item?.MaxStock ?? 40;
                var maxAge = g.Where(x => x.OnHandQty > 0).Select(x => x.AgeingDays).DefaultIfEmpty(0).Max();
                var status = onHand <= 0 ? "OutOfStock"
                    : onHand <= reorder ? "Reorder"
                    : onHand > maxStock ? "OverMax"
                    : "Healthy";

                return new FinSysStockSummaryRowDto(
                    first.LocationCode, first.LocationName, first.LocationType,
                    first.SkuCode, first.StyleCode, first.ItemName, first.BrandCode,
                    item?.Category ?? "Apparel", first.Classification,
                    item?.Colour ?? "-", item?.Size ?? "-",
                    onHand, reserved, available, minStock, reorder, maxStock,
                    avgCost, first.Mrp, stockVal, maxAge, status);
            })
            .OrderBy(r => r.LocationCode).ThenBy(r => r.SkuCode)
            .ToList();

        var recentMovements = await db.FinSysStockMovements.AsNoTracking()
            .Where(m => m.TenantKey == tenant)
            .OrderByDescending(m => m.CreatedUtc).ThenByDescending(m => m.Id)
            .Take(80)
            .Select(m => new FinSysStockMovementDto(
                m.Id, m.DocumentNo, m.MovementType, m.LocationCode, m.CounterpartyLocationCode,
                m.SkuCode, m.LotCode, m.QuantityDelta, m.UnitCost, m.Mrp,
                m.ReferenceNo, m.Remarks, m.CreatedBy, m.CreatedUtc))
            .ToListAsync(ct);

        var totalStockValue = stockLots.Sum(l => l.StockValue);
        var totalOnHand = stockLots.Sum(l => l.OnHandQty);
        var activeLocsHolding = stockLots.Where(l => l.OnHandQty > 0).Select(l => l.LocationCode).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        var atOrBelowReorder = summaryRows.Count(r => r.StockStatus is "Reorder" or "OutOfStock");
        var outOfStock = summaryRows.Count(r => r.StockStatus == "OutOfStock");
        var ageingOver45 = stockLots.Count(l => l.OnHandQty > 0 && l.AgeingDays > 45);

        return new FinSysCoreDashboardDto(
            accounts, locations, brands, seasons, hsnCodes, brandMaps, items,
            stockLots, summaryRows, recentMovements,
            totalStockValue, totalOnHand, activeLocsHolding, atOrBelowReorder, outOfStock, ageingOver45);
    }

    public async Task<FinSysLocationDto> SaveLocationAsync(FinSysLocationDto dto, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var code = dto.LocationCode.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code)) throw new InvalidOperationException("Location Code is required.");

        var entity = await db.FinSysLocations.FirstOrDefaultAsync(x => x.TenantKey == tenant && x.LocationCode == code, ct);
        if (entity is null)
        {
            entity = new FinSysLocationEntity { TenantKey = tenant, LocationCode = code };
            db.FinSysLocations.Add(entity);
        }

        entity.Name = dto.Name.Trim();
        entity.LocationType = string.IsNullOrWhiteSpace(dto.LocationType) ? "Store" : dto.LocationType.Trim();
        entity.LocationGroup = string.IsNullOrWhiteSpace(dto.LocationGroup) ? "General" : dto.LocationGroup.Trim();
        entity.City = dto.City.Trim();
        entity.State = dto.State.Trim();
        entity.Pincode = dto.Pincode.Trim();
        entity.Gstin = dto.Gstin.Trim().ToUpperInvariant();
        entity.CostCentreCode = string.IsNullOrWhiteSpace(dto.CostCentreCode) ? $"CC-{code}" : dto.CostCentreCode.Trim().ToUpperInvariant();
        entity.IsActive = dto.IsActive;

        await db.SaveChangesAsync(ct);
        dto.Id = entity.Id;
        dto.LocationCode = entity.LocationCode;
        dto.CostCentreCode = entity.CostCentreCode;
        return dto;
    }

    public async Task<FinSysAccountDto> SaveAccountAsync(FinSysAccountDto dto, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var code = dto.AccountCode.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code)) throw new InvalidOperationException("Account Code is required.");

        var entity = await db.ChartOfAccounts.FirstOrDefaultAsync(x => x.TenantKey == tenant && x.AccountCode == code, ct);
        if (entity is null)
        {
            entity = new FinSysAccountEntity { TenantKey = tenant, AccountCode = code };
            db.ChartOfAccounts.Add(entity);
        }

        entity.AccountName = dto.AccountName.Trim();
        entity.AccountType = dto.AccountType.Trim();
        entity.AccountGroup = dto.AccountGroup.Trim();
        entity.Level = Math.Clamp(dto.Level, 1, 3);
        entity.Nature = dto.Nature is "Cr" ? "Cr" : "Dr";
        entity.Currency = string.IsNullOrWhiteSpace(dto.Currency) ? "INR" : dto.Currency.Trim().ToUpperInvariant();
        entity.IsPostable = dto.IsPostable;
        entity.IsActive = dto.IsActive;

        await db.SaveChangesAsync(ct);
        dto.Id = entity.Id;
        dto.AccountCode = entity.AccountCode;
        return dto;
    }

    public async Task<FinSysBrandDto> SaveBrandAsync(FinSysBrandDto dto, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var code = dto.BrandCode.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code)) throw new InvalidOperationException("Brand Code is required.");

        var entity = await db.Brands.FirstOrDefaultAsync(x => x.TenantKey == tenant && x.BrandCode == code, ct);
        if (entity is null)
        {
            entity = new ErpBrandMasterEntity { TenantKey = tenant, BrandCode = code };
            db.Brands.Add(entity);
        }

        entity.BrandName = dto.BrandName.Trim();
        entity.CountryOfOrigin = string.IsNullOrWhiteSpace(dto.CountryOfOrigin) ? "India" : dto.CountryOfOrigin.Trim();
        entity.OwnershipType = string.IsNullOrWhiteSpace(dto.OwnershipType) ? "ThirdParty" : dto.OwnershipType.Trim();
        entity.ValuationMethod = "FIFO";
        entity.IsActive = dto.IsActive;

        await db.SaveChangesAsync(ct);
        dto.Id = entity.Id;
        dto.BrandCode = entity.BrandCode;
        return dto;
    }

    public async Task<FinSysSeasonDto> SaveSeasonAsync(FinSysSeasonDto dto, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var code = dto.SeasonCode.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code)) throw new InvalidOperationException("Season Code is required.");

        var entity = await db.FinSysSeasons.FirstOrDefaultAsync(x => x.TenantKey == tenant && x.SeasonCode == code, ct);
        if (entity is null)
        {
            entity = new FinSysSeasonEntity { TenantKey = tenant, SeasonCode = code };
            db.FinSysSeasons.Add(entity);
        }

        entity.Name = dto.Name.Trim();
        entity.SeasonType = dto.SeasonType.Trim();
        entity.FreshWindowStart = dto.FreshWindowStart;
        entity.FreshWindowEnd = dto.FreshWindowEnd;
        entity.IsActive = dto.IsActive;

        await db.SaveChangesAsync(ct);
        dto.Id = entity.Id;
        dto.SeasonCode = entity.SeasonCode;
        return dto;
    }

    public async Task<FinSysHsnDto> SaveHsnAsync(FinSysHsnDto dto, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var code = dto.Code.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code)) throw new InvalidOperationException("HSN/SAC Code is required.");

        var entity = await db.FinSysHsnCodes.FirstOrDefaultAsync(x => x.TenantKey == tenant && x.Code == code, ct);
        if (entity is null)
        {
            entity = new FinSysHsnEntity { TenantKey = tenant, Code = code };
            db.FinSysHsnCodes.Add(entity);
        }

        entity.Kind = dto.Kind is "SAC" ? "SAC" : "HSN";
        entity.Description = dto.Description.Trim();
        entity.Chapter = string.IsNullOrWhiteSpace(dto.Chapter) && code.Length >= 2 ? code[..2] : dto.Chapter.Trim();
        entity.GstRatePercent = Math.Max(0m, dto.GstRatePercent);
        entity.CessPercent = Math.Max(0m, dto.CessPercent);
        entity.IsActive = dto.IsActive;

        await db.SaveChangesAsync(ct);
        dto.Id = entity.Id;
        dto.Code = entity.Code;
        return dto;
    }

    public async Task<FinSysBrandMapDto> SaveBrandMapAsync(FinSysBrandMapDto dto, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var brandCode = dto.BrandCode.Trim().ToUpperInvariant();
        var attrType = dto.AttributeType is "Colour" ? "Colour" : "Size";
        var brandVal = dto.BrandValue.Trim();
        if (string.IsNullOrWhiteSpace(brandCode) || string.IsNullOrWhiteSpace(brandVal) || string.IsNullOrWhiteSpace(dto.KapsonValue))
            throw new InvalidOperationException("Brand, Brand Value, and KAPSONS Standard Value are required.");

        var entity = await db.FinSysBrandAttributeMaps.FirstOrDefaultAsync(
            x => x.TenantKey == tenant && x.BrandCode == brandCode && x.AttributeType == attrType && x.BrandValue == brandVal, ct);
        if (entity is null)
        {
            entity = new FinSysBrandAttributeMapEntity { TenantKey = tenant, BrandCode = brandCode, AttributeType = attrType, BrandValue = brandVal };
            db.FinSysBrandAttributeMaps.Add(entity);
        }

        entity.KapsonStandardGroup = string.IsNullOrWhiteSpace(dto.KapsonStandardGroup) ? (attrType == "Colour" ? "Colour Wheel" : "UK/IN") : dto.KapsonStandardGroup.Trim();
        entity.KapsonValue = dto.KapsonValue.Trim();
        entity.IsActive = dto.IsActive;

        await db.SaveChangesAsync(ct);
        dto.Id = entity.Id;
        return dto;
    }

    public async Task<FinSysItemDto> SaveItemAsync(FinSysItemDto dto, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        if (string.IsNullOrWhiteSpace(dto.ItemName)) throw new InvalidOperationException("Item Name is required.");
        if (string.IsNullOrWhiteSpace(dto.BrandCode)) throw new InvalidOperationException("Brand is required.");

        var brandCode = dto.BrandCode.Trim().ToUpperInvariant();
        var brand = await db.Brands.AsNoTracking().FirstOrDefaultAsync(b => b.TenantKey == tenant && b.BrandCode == brandCode, ct);

        // PM-02: Numeric Product Number first -> StyleCode & SKU generated deterministically (PM-03 / AU-04)
        var productNo = dto.ProductNumber;
        if (productNo <= 0)
        {
            var maxNo = await db.FinSysItems.Where(x => x.TenantKey == tenant).Select(x => (int?)x.ProductNumber).MaxAsync(ct) ?? 10000;
            productNo = maxNo + 1;
        }

        var styleCode = string.IsNullOrWhiteSpace(dto.StyleCode) ? $"GS-{productNo}" : dto.StyleCode.Trim().ToUpperInvariant();
        var brandPrefix = brandCode.Split('-')[0];
        var colourToken = new string((dto.Colour ?? "STD").Where(char.IsLetterOrDigit).Take(3).ToArray()).ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(colourToken)) colourToken = "STD";
        var sizeToken = new string((dto.Size ?? "FS").Where(char.IsLetterOrDigit).Take(4).ToArray()).ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(sizeToken)) sizeToken = "FS";

        var skuCode = string.IsNullOrWhiteSpace(dto.SkuCode)
            ? $"KPS-{brandPrefix}-{productNo}-{colourToken}-{sizeToken}"
            : dto.SkuCode.Trim().ToUpperInvariant();

        // AU-03: Auto-generate Own-Brand EAN-13 if blank
        var ean = dto.EanBarcode?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(ean) && string.Equals(brand?.OwnershipType, "OwnBrand", StringComparison.OrdinalIgnoreCase))
        {
            ean = ComputeEan13($"8904120{productNo:D5}");
        }

        // Auto-resolve GST rate from HSN master if present
        var hsnCode = string.IsNullOrWhiteSpace(dto.HsnCode) ? "6205" : dto.HsnCode.Trim().ToUpperInvariant();
        var hsn = await db.FinSysHsnCodes.AsNoTracking().FirstOrDefaultAsync(h => h.TenantKey == tenant && h.Code == hsnCode, ct);
        var gstRate = hsn?.GstRatePercent ?? dto.GstRatePercent;

        var entity = await db.FinSysItems.FirstOrDefaultAsync(x => x.TenantKey == tenant && x.SkuCode == skuCode, ct);
        if (entity is null)
        {
            entity = new FinSysItemEntity { TenantKey = tenant, SkuCode = skuCode };
            db.FinSysItems.Add(entity);
        }

        entity.ProductNumber = productNo;
        entity.StyleCode = styleCode;
        entity.ItemName = dto.ItemName.Trim();
        entity.ItemKind = string.IsNullOrWhiteSpace(dto.ItemKind) ? "Garment" : dto.ItemKind.Trim();
        entity.BrandCode = brandCode;
        entity.SubBrand = dto.SubBrand?.Trim() ?? string.Empty;
        entity.Category = string.IsNullOrWhiteSpace(dto.Category) ? "Apparel" : dto.Category.Trim();
        entity.SubCategory = dto.SubCategory?.Trim() ?? string.Empty;
        entity.ItemGroupCode = string.IsNullOrWhiteSpace(dto.ItemGroupCode) ? "FG-APP" : dto.ItemGroupCode.Trim().ToUpperInvariant();
        entity.Classification = dto.Classification is "Core" ? "Core" : "Fashion";
        entity.Grade = string.IsNullOrWhiteSpace(dto.Grade) ? "A" : dto.Grade.Trim().ToUpperInvariant();
        entity.SeasonCode = string.IsNullOrWhiteSpace(dto.SeasonCode) ? "AW26" : dto.SeasonCode.Trim().ToUpperInvariant();
        entity.Gender = string.IsNullOrWhiteSpace(dto.Gender) ? "Unisex" : dto.Gender.Trim();
        entity.Fabric = dto.Fabric?.Trim() ?? string.Empty;
        entity.Fit = dto.Fit?.Trim() ?? string.Empty;
        entity.Colour = dto.Colour?.Trim() ?? "Navy";
        entity.SizeGroup = string.IsNullOrWhiteSpace(dto.SizeGroup) ? "UK/IN" : dto.SizeGroup.Trim();
        entity.Size = dto.Size?.Trim() ?? "M";
        entity.EanBarcode = ean;
        entity.BaseUom = string.IsNullOrWhiteSpace(dto.BaseUom) ? "Pcs" : dto.BaseUom.Trim();
        entity.Moq = Math.Max(1, dto.Moq);
        entity.HsnCode = hsnCode;
        entity.GstRatePercent = gstRate;
        entity.BasicRate = Math.Max(0m, dto.BasicRate);
        entity.Mrp = Math.Max(0m, dto.Mrp);
        entity.SellingPrice = dto.SellingPrice > 0 ? Math.Min(dto.SellingPrice, entity.Mrp > 0 ? entity.Mrp : dto.SellingPrice) : entity.Mrp;
        entity.StandardCost = dto.StandardCost > 0 ? dto.StandardCost : entity.BasicRate;
        entity.ValuationMethod = string.Equals(entity.ItemKind, "Garment", StringComparison.OrdinalIgnoreCase) ? "FIFO" : dto.ValuationMethod;
        entity.ReorderLevel = Math.Max(0, dto.ReorderLevel);
        entity.MinStock = Math.Max(0, dto.MinStock);
        entity.MaxStock = Math.Max(entity.MinStock, dto.MaxStock);
        entity.IsActive = dto.IsActive;
        entity.UpdatedUtc = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(ct);

        dto.Id = entity.Id;
        dto.ProductNumber = entity.ProductNumber;
        dto.StyleCode = entity.StyleCode;
        dto.SkuCode = entity.SkuCode;
        dto.EanBarcode = entity.EanBarcode;
        dto.GstRatePercent = entity.GstRatePercent;
        dto.ValuationMethod = entity.ValuationMethod;
        dto.UpdatedUtc = entity.UpdatedUtc;
        return dto;
    }

    public async Task<(bool Succeeded, string Message, string? DocumentNo)> PostStockReceiptAsync(
        PostStockReceiptRequest request,
        string actorUserName,
        string tenantKey = "kapson",
        CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        if (request.Quantity <= 0) return (false, "Quantity must be greater than zero.", null);

        var locCode = request.LocationCode.Trim().ToUpperInvariant();
        var skuCode = request.SkuCode.Trim().ToUpperInvariant();

        var loc = await db.FinSysLocations.AsNoTracking().FirstOrDefaultAsync(l => l.TenantKey == tenant && l.LocationCode == locCode && l.IsActive, ct);
        if (loc is null) return (false, $"Active location '{locCode}' was not found in Locations Master.", null);

        var item = await db.FinSysItems.AsNoTracking().FirstOrDefaultAsync(i => i.TenantKey == tenant && i.SkuCode == skuCode, ct);
        if (item is null) return (false, $"SKU '{skuCode}' was not found in Item Master.", null);

        // Scope Table 16: Unmapped brand size/colour values BLOCK GRN!
        if (string.Equals(request.MovementType, "GRN", StringComparison.OrdinalIgnoreCase))
        {
            if (!string.IsNullOrWhiteSpace(request.BrandSizeInput))
            {
                var sizeMapped = await db.FinSysBrandAttributeMaps.AsNoTracking().AnyAsync(
                    m => m.TenantKey == tenant && m.BrandCode == item.BrandCode && m.AttributeType == "Size" &&
                         m.BrandValue == request.BrandSizeInput.Trim() && m.IsActive, ct);
                if (!sizeMapped)
                    return (false, $"GRN Blocked (Scope Table 16): Brand size '{request.BrandSizeInput}' is not mapped for {item.BrandCode}. Add it in Brand Size/Colour Mapping first.", null);
            }

            if (!string.IsNullOrWhiteSpace(request.BrandColourInput))
            {
                var colourMapped = await db.FinSysBrandAttributeMaps.AsNoTracking().AnyAsync(
                    m => m.TenantKey == tenant && m.BrandCode == item.BrandCode && m.AttributeType == "Colour" &&
                         m.BrandValue == request.BrandColourInput.Trim() && m.IsActive, ct);
                if (!colourMapped)
                    return (false, $"GRN Blocked (Scope Table 16): Brand colour '{request.BrandColourInput}' is not mapped for {item.BrandCode}. Add it in Brand Size/Colour Mapping first.", null);
            }
        }

        var now = DateTimeOffset.UtcNow;
        var prefix = string.Equals(request.MovementType, "OpeningStock", StringComparison.OrdinalIgnoreCase) ? "OPEN" : "GRN";
        var stamp = now.ToString("yyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var docNo = $"{prefix}-{stamp}";
        var lotCode = $"LOT-{now:yyMM}-{Random.Shared.Next(1000, 9999)}";
        var billNo = string.IsNullOrWhiteSpace(request.PurchaseBillNo) ? docNo : request.PurchaseBillNo.Trim().ToUpperInvariant();
        var costRate = request.CostRate > 0 ? request.CostRate : item.BasicRate;
        var mrp = request.Mrp > 0 ? request.Mrp : item.Mrp;

        db.FinSysStockLots.Add(new FinSysStockLotEntity
        {
            TenantKey = tenant,
            LotCode = lotCode,
            PurchaseBillNo = billNo,
            BillDate = request.BillDate,
            LocationCode = locCode,
            SkuCode = skuCode,
            StyleCode = item.StyleCode,
            BrandCode = item.BrandCode,
            ReceivedQty = request.Quantity,
            OnHandQty = request.Quantity,
            ReservedQty = 0,
            CostRate = costRate,
            Mrp = mrp,
            SellingPrice = item.SellingPrice > 0 ? Math.Min(item.SellingPrice, mrp) : mrp,
            Status = "Open",
            CreatedUtc = now
        });

        db.FinSysStockMovements.Add(new FinSysStockMovementEntity
        {
            TenantKey = tenant,
            DocumentNo = docNo,
            MovementType = prefix == "OPEN" ? "OpeningStock" : "GRN",
            LocationCode = locCode,
            SkuCode = skuCode,
            LotCode = lotCode,
            QuantityDelta = request.Quantity,
            UnitCost = costRate,
            Mrp = mrp,
            ReferenceNo = billNo,
            Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? $"{prefix} posted for {item.ItemName}" : request.Remarks.Trim(),
            CreatedBy = string.IsNullOrWhiteSpace(actorUserName) ? "System" : actorUserName.Trim(),
            CreatedUtc = now
        });

        // Auto 0.1% TCS Purchase Voucher on GRN
        if (prefix == "GRN")
        {
            var baseAmt = Math.Round(request.Quantity * costRate, 2);
            var tcsAmt = Math.Round(baseAmt * 0.001m, 2);
            db.FinanceVouchers.Add(new FinanceVoucherEntity
            {
                VoucherNumber = $"FIN-{docNo}",
                VoucherType = "GRN Purchase Bill (Auto 0.1% TCS)",
                AccountHead = "1310 · Merchandise Inventory (FIFO)",
                Counterparty = $"{item.BrandCode} · Bill {billNo}",
                FinancialYear = "FY2026-27",
                Currency = "INR",
                BaseAmount = baseAmt,
                TcsAmount = tcsAmt,
                TotalAmount = baseAmt + tcsAmt,
                Status = "Posted",
                PostedUtc = now
            });
        }

        await db.SaveChangesAsync(ct);
        return (true, $"{prefix} {docNo} posted: +{request.Quantity} pcs of {skuCode} at {locCode} (FIFO Lot {lotCode}).", docNo);
    }

    public async Task<(bool Succeeded, string Message, string? DocumentNo)> PostStockTransferAsync(
        PostStockTransferRequest request,
        string actorUserName,
        string tenantKey = "kapson",
        CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        if (request.Quantity <= 0) return (false, "Transfer quantity must be greater than zero.", null);

        var fromLoc = request.FromLocationCode.Trim().ToUpperInvariant();
        var toLoc = request.ToLocationCode.Trim().ToUpperInvariant();
        var skuCode = request.SkuCode.Trim().ToUpperInvariant();
        if (string.Equals(fromLoc, toLoc, StringComparison.OrdinalIgnoreCase))
            return (false, "Source and destination locations must be different.", null);

        var destExists = await db.FinSysLocations.AsNoTracking().AnyAsync(l => l.TenantKey == tenant && l.LocationCode == toLoc && l.IsActive, ct);
        if (!destExists) return (false, $"Destination location '{toLoc}' is not active.", null);

        // Strictly FIFO: oldest BillDate / CreatedUtc open lots first!
        var sourceLots = await db.FinSysStockLots
            .Where(l => l.TenantKey == tenant && l.LocationCode == fromLoc && l.SkuCode == skuCode && l.OnHandQty > l.ReservedQty)
            .OrderBy(l => l.BillDate).ThenBy(l => l.CreatedUtc).ThenBy(l => l.Id)
            .ToListAsync(ct);

        var totalAvailable = sourceLots.Sum(l => l.OnHandQty - l.ReservedQty);
        if (totalAvailable < request.Quantity)
            return (false, $"Insufficient available stock at {fromLoc} for {skuCode}. Available: {totalAvailable}, Requested: {request.Quantity}.", null);

        var now = DateTimeOffset.UtcNow;
        var docNo = $"IST-{now:yyMMdd-HHmmss}";
        var remaining = request.Quantity;
        var actor = string.IsNullOrWhiteSpace(actorUserName) ? "System" : actorUserName.Trim();
        var lotsConsumed = 0;

        foreach (var lot in sourceLots)
        {
            if (remaining <= 0) break;
            var freeQty = lot.OnHandQty - lot.ReservedQty;
            if (freeQty <= 0) continue;

            var take = Math.Min(remaining, freeQty);
            lot.OnHandQty -= take;
            if (lot.OnHandQty <= 0) lot.Status = "Exhausted";

            // Preserve original BillDate, PurchaseBillNo, CostRate & MRP at destination for true FIFO ageing & valuation
            var destLotCode = $"{lot.LotCode}-T{Random.Shared.Next(10, 99)}";
            db.FinSysStockLots.Add(new FinSysStockLotEntity
            {
                TenantKey = tenant,
                LotCode = destLotCode,
                PurchaseBillNo = lot.PurchaseBillNo,
                BillDate = lot.BillDate,
                LocationCode = toLoc,
                SkuCode = lot.SkuCode,
                StyleCode = lot.StyleCode,
                BrandCode = lot.BrandCode,
                ReceivedQty = take,
                OnHandQty = take,
                ReservedQty = 0,
                CostRate = lot.CostRate,
                Mrp = lot.Mrp,
                SellingPrice = lot.SellingPrice,
                Status = "Open",
                CreatedUtc = now
            });

            db.FinSysStockMovements.Add(new FinSysStockMovementEntity
            {
                TenantKey = tenant,
                DocumentNo = docNo,
                MovementType = "TransferOut",
                LocationCode = fromLoc,
                CounterpartyLocationCode = toLoc,
                SkuCode = skuCode,
                LotCode = lot.LotCode,
                QuantityDelta = -take,
                UnitCost = lot.CostRate,
                Mrp = lot.Mrp,
                ReferenceNo = docNo,
                Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? $"FIFO transfer to {toLoc}" : request.Remarks.Trim(),
                CreatedBy = actor,
                CreatedUtc = now
            });

            db.FinSysStockMovements.Add(new FinSysStockMovementEntity
            {
                TenantKey = tenant,
                DocumentNo = docNo,
                MovementType = "TransferIn",
                LocationCode = toLoc,
                CounterpartyLocationCode = fromLoc,
                SkuCode = skuCode,
                LotCode = destLotCode,
                QuantityDelta = take,
                UnitCost = lot.CostRate,
                Mrp = lot.Mrp,
                ReferenceNo = docNo,
                Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? $"FIFO receipt from {fromLoc}" : request.Remarks.Trim(),
                CreatedBy = actor,
                CreatedUtc = now
            });

            remaining -= take;
            lotsConsumed++;
        }

        await db.SaveChangesAsync(ct);
        return (true, $"Stock Transfer {docNo} posted: moved {request.Quantity} pcs of {skuCode} from {fromLoc} → {toLoc} across {lotsConsumed} FIFO lot(s).", docNo);
    }

    public async Task<ExcelImportPreviewResult> PreviewImportAsync(
        string templateKey,
        IReadOnlyList<Dictionary<string, string>> rows,
        string tenantKey = "kapson",
        CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        var brandCodes = (await db.Brands.AsNoTracking().Where(b => b.TenantKey == tenant).Select(b => b.BrandCode).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var locCodes = (await db.FinSysLocations.AsNoTracking().Where(l => l.TenantKey == tenant && l.IsActive).Select(l => l.LocationCode).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var skuCodes = (await db.FinSysItems.AsNoTracking().Where(i => i.TenantKey == tenant).Select(i => i.SkuCode).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var previews = new List<ExcelImportRowPreview>(rows.Count);
        var rowNum = 1;

        foreach (var row in rows)
        {
            rowNum++;
            if (string.Equals(templateKey, "opening-stock", StringComparison.OrdinalIgnoreCase))
            {
                var loc = GetVal(row, "LocationCode").ToUpperInvariant();
                var sku = GetVal(row, "SkuCode", "SKU").ToUpperInvariant();
                var qtyOk = int.TryParse(GetVal(row, "Qty", "Quantity"), out var qty) && qty > 0;
                var rateOk = decimal.TryParse(GetVal(row, "Rate", "CostRate"), NumberStyles.Any, CultureInfo.InvariantCulture, out var rate) && rate > 0;
                var mrpOk = decimal.TryParse(GetVal(row, "MRP", "Mrp"), NumberStyles.Any, CultureInfo.InvariantCulture, out var mrp) && mrp > 0;

                var errors = new List<string>();
                if (!locCodes.Contains(loc)) errors.Add($"Unknown location '{loc}'");
                if (!skuCodes.Contains(sku)) errors.Add($"Unknown SKU '{sku}'");
                if (!qtyOk) errors.Add("Qty must be > 0");
                if (!rateOk) errors.Add("Rate must be > 0");
                if (!mrpOk) errors.Add("MRP must be > 0");

                var status = errors.Count > 0 ? "Error" : "Valid";
                previews.Add(new ExcelImportRowPreview(
                    rowNum, $"{loc} · {sku}", $"Qty {qty} · Cost ₹{rate:N0} · MRP ₹{mrp:N0}",
                    status, errors.Count > 0 ? string.Join("; ", errors) : "Ready to post FIFO opening lot", row));
            }
            else
            {
                var brand = GetVal(row, "BrandCode").ToUpperInvariant();
                var name = GetVal(row, "ProductName", "ItemName");
                var mrpOk = decimal.TryParse(GetVal(row, "MRP", "Mrp"), NumberStyles.Any, CultureInfo.InvariantCulture, out var mrp) && mrp > 0;
                var rateOk = decimal.TryParse(GetVal(row, "BasicRate", "Rate"), NumberStyles.Any, CultureInfo.InvariantCulture, out var rate) && rate > 0;
                var sku = GetVal(row, "SkuCode", "SKU").ToUpperInvariant();

                var errors = new List<string>();
                if (!brandCodes.Contains(brand)) errors.Add($"Unknown BrandCode '{brand}'");
                if (string.IsNullOrWhiteSpace(name)) errors.Add("ProductName is required");
                if (!rateOk) errors.Add("BasicRate must be > 0");
                if (!mrpOk) errors.Add("MRP must be > 0");

                var exists = !string.IsNullOrWhiteSpace(sku) && skuCodes.Contains(sku);
                var status = errors.Count > 0 ? "Error" : exists ? "Warning" : "Valid";
                var msg = errors.Count > 0 ? string.Join("; ", errors) : exists ? "Existing SKU will be updated (idempotent)" : "New item ready to create";
                previews.Add(new ExcelImportRowPreview(
                    rowNum, string.IsNullOrWhiteSpace(sku) ? $"{brand} · {name}" : sku,
                    $"{name} · ₹{mrp:N0}", status, msg, row));
            }
        }

        return new ExcelImportPreviewResult(
            templateKey,
            previews.Count,
            previews.Count(p => p.Status == "Valid"),
            previews.Count(p => p.Status == "Warning"),
            previews.Count(p => p.Status == "Error"),
            previews);
    }

    public async Task<ExcelImportCommitResult> CommitImportAsync(
        string templateKey,
        IReadOnlyList<Dictionary<string, string>> rows,
        string actorUserName,
        string tenantKey = "kapson",
        CancellationToken ct = default)
    {
        var preview = await PreviewImportAsync(templateKey, rows, tenantKey, ct);
        var imported = 0;
        var updated = 0;
        var skipped = 0;

        foreach (var row in preview.Rows)
        {
            if (row.Status == "Error")
            {
                skipped++;
                continue;
            }

            if (string.Equals(templateKey, "opening-stock", StringComparison.OrdinalIgnoreCase))
            {
                var req = new PostStockReceiptRequest
                {
                    MovementType = "OpeningStock",
                    LocationCode = GetVal(row.Values, "LocationCode"),
                    SkuCode = GetVal(row.Values, "SkuCode", "SKU"),
                    Quantity = int.Parse(GetVal(row.Values, "Qty", "Quantity"), CultureInfo.InvariantCulture),
                    CostRate = decimal.Parse(GetVal(row.Values, "Rate", "CostRate"), CultureInfo.InvariantCulture),
                    Mrp = decimal.Parse(GetVal(row.Values, "MRP", "Mrp"), CultureInfo.InvariantCulture),
                    PurchaseBillNo = GetVal(row.Values, "BillNo", "LotCode"),
                    BillDate = DateOnly.TryParse(GetVal(row.Values, "BillDate"), out var bd) ? bd : DateOnly.FromDateTime(DateTime.Today),
                    Remarks = "Opening Stock Excel Import (I-03)"
                };
                var res = await PostStockReceiptAsync(req, actorUserName, tenantKey, ct);
                if (res.Succeeded) imported++; else skipped++;
            }
            else
            {
                var dto = new FinSysItemDto
                {
                    SkuCode = GetVal(row.Values, "SkuCode", "SKU"),
                    StyleCode = GetVal(row.Values, "StyleCode"),
                    BrandCode = GetVal(row.Values, "BrandCode"),
                    SubBrand = GetVal(row.Values, "SubBrand"),
                    ItemName = GetVal(row.Values, "ProductName", "ItemName"),
                    Category = GetVal(row.Values, "Category"),
                    SubCategory = GetVal(row.Values, "SubCategory"),
                    SeasonCode = GetVal(row.Values, "Season", "SeasonCode"),
                    Gender = GetVal(row.Values, "Gender"),
                    Fabric = GetVal(row.Values, "Fabric"),
                    Fit = GetVal(row.Values, "Fit"),
                    Colour = GetVal(row.Values, "Colour", "Color"),
                    Size = GetVal(row.Values, "Size"),
                    HsnCode = GetVal(row.Values, "HSN", "HsnCode"),
                    Classification = GetVal(row.Values, "Core/Fashion", "Classification"),
                    Grade = GetVal(row.Values, "Grade"),
                    BasicRate = decimal.Parse(GetVal(row.Values, "BasicRate", "Rate"), CultureInfo.InvariantCulture),
                    Mrp = decimal.Parse(GetVal(row.Values, "MRP", "Mrp"), CultureInfo.InvariantCulture),
                    IsActive = true
                };
                await SaveItemAsync(dto, tenantKey, ct);
                if (row.Status == "Warning") updated++; else imported++;
            }
        }

        return new ExcelImportCommitResult(
            true, imported, updated, skipped,
            $"Import completed: {imported} created, {updated} updated, {skipped} skipped.");
    }

    private static string NormalizeTenant(string tenantKey) =>
        string.IsNullOrWhiteSpace(tenantKey) ? "kapson" : tenantKey.Trim().ToLowerInvariant();

    private static string GetVal(Dictionary<string, string> row, params string[] keys)
    {
        foreach (var k in keys)
        {
            foreach (var kv in row)
            {
                if (string.Equals(kv.Key.Trim(), k, StringComparison.OrdinalIgnoreCase))
                    return kv.Value?.Trim() ?? string.Empty;
            }
        }
        return string.Empty;
    }

    private static string ComputeEan13(string digits12)
    {
        var clean = new string(digits12.Where(char.IsDigit).Take(12).ToArray()).PadRight(12, '0');
        var sum = 0;
        for (var i = 0; i < 12; i++)
        {
            var d = clean[i] - '0';
            sum += (i % 2 == 0) ? d : d * 3;
        }
        var check = (10 - (sum % 10)) % 10;
        return clean + check;
    }
}
