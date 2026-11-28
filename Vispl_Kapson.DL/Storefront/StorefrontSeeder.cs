using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Vispl_Kapson.DL.Storefront;

public sealed class StorefrontSeeder(StorefrontDbContext db, ILogger<StorefrontSeeder> logger)
{
    private const string Img = "_content/Vispl_Kapson.UI/images";

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        logger.LogInformation("Initializing Customer Storefront DB (KapsonStoreDb).");
        await db.Database.EnsureCreatedAsync(ct);

        // Idempotent SQL schema upgrade for existing local/Azure SQL databases
        await EnsureSchemaUpgradesAsync(ct);

        var now = DateTimeOffset.UtcNow;

        await UpsertBrandsAsync(now, ct);
        await UpsertStoresAsync(now, ct);
        await UpsertCatalogAsync(ct);
        await UpsertCareersAsync(ct);
    }

    private async Task EnsureSchemaUpgradesAsync(CancellationToken ct)
    {
        if (!db.Database.IsSqlServer()) return;

        const string upgradeSql = """
            IF COL_LENGTH('cms.BrandStorefronts', 'HeroImageUrl') IS NULL
                ALTER TABLE [cms].[BrandStorefronts] ADD [HeroImageUrl] nvarchar(400) NOT NULL CONSTRAINT DF_Brand_HeroImageUrl DEFAULT '';

            IF COL_LENGTH('catalog.CatalogProducts', 'OwnershipType') IS NULL
                ALTER TABLE [catalog].[CatalogProducts] ADD [OwnershipType] nvarchar(40) NOT NULL CONSTRAINT DF_Prod_Ownership DEFAULT 'ThirdParty';
            IF COL_LENGTH('catalog.CatalogProducts', 'SubCategory') IS NULL
                ALTER TABLE [catalog].[CatalogProducts] ADD [SubCategory] nvarchar(80) NOT NULL CONSTRAINT DF_Prod_SubCat DEFAULT '';
            IF COL_LENGTH('catalog.CatalogProducts', 'ImageUrl') IS NULL
                ALTER TABLE [catalog].[CatalogProducts] ADD [ImageUrl] nvarchar(400) NOT NULL CONSTRAINT DF_Prod_Img DEFAULT '';
            IF COL_LENGTH('catalog.CatalogProducts', 'SecondaryImageUrl') IS NULL
                ALTER TABLE [catalog].[CatalogProducts] ADD [SecondaryImageUrl] nvarchar(400) NOT NULL CONSTRAINT DF_Prod_Img2 DEFAULT '';
            IF COL_LENGTH('catalog.CatalogProducts', 'Description') IS NULL
                ALTER TABLE [catalog].[CatalogProducts] ADD [Description] nvarchar(1200) NOT NULL CONSTRAINT DF_Prod_Desc DEFAULT '';
            IF COL_LENGTH('catalog.CatalogProducts', 'FabricCare') IS NULL
                ALTER TABLE [catalog].[CatalogProducts] ADD [FabricCare] nvarchar(600) NOT NULL CONSTRAINT DF_Prod_Care DEFAULT '';
            IF COL_LENGTH('catalog.CatalogProducts', 'IsFeatured') IS NULL
                ALTER TABLE [catalog].[CatalogProducts] ADD [IsFeatured] bit NOT NULL CONSTRAINT DF_Prod_Feat DEFAULT 0;
            IF COL_LENGTH('catalog.CatalogProducts', 'IsNewArrival') IS NULL
                ALTER TABLE [catalog].[CatalogProducts] ADD [IsNewArrival] bit NOT NULL CONSTRAINT DF_Prod_New DEFAULT 0;

            IF OBJECT_ID('store.StoreOrders', 'U') IS NULL
            BEGIN
                CREATE TABLE [store].[StoreOrders] (
                    [Id] bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [TenantKey] nvarchar(80) NOT NULL,
                    [OrderNumber] nvarchar(40) NOT NULL,
                    [CustomerId] nvarchar(80) NULL,
                    [CustomerName] nvarchar(120) NOT NULL,
                    [CustomerEmail] nvarchar(180) NOT NULL,
                    [CustomerPhone] nvarchar(40) NOT NULL,
                    [FulfillmentType] nvarchar(30) NOT NULL,
                    [PickupStoreCode] nvarchar(30) NULL,
                    [PickupStoreName] nvarchar(140) NULL,
                    [ShippingAddress] nvarchar(400) NULL,
                    [City] nvarchar(80) NULL,
                    [Pincode] nvarchar(16) NULL,
                    [Status] nvarchar(40) NOT NULL,
                    [Subtotal] decimal(18,2) NOT NULL,
                    [DiscountAmount] decimal(18,2) NOT NULL,
                    [ShippingFee] decimal(18,2) NOT NULL,
                    [TotalAmount] decimal(18,2) NOT NULL,
                    [CreatedUtc] datetimeoffset NOT NULL
                );
                CREATE UNIQUE INDEX [IX_StoreOrders_Tenant_OrderNumber] ON [store].[StoreOrders]([TenantKey], [OrderNumber]);
                CREATE INDEX [IX_StoreOrders_Tenant_Email] ON [store].[StoreOrders]([TenantKey], [CustomerEmail]);
            END

            IF OBJECT_ID('store.StoreOrderItems', 'U') IS NULL
            BEGIN
                CREATE TABLE [store].[StoreOrderItems] (
                    [Id] bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [StoreOrderId] bigint NOT NULL,
                    [SkuCode] nvarchar(60) NOT NULL,
                    [ProductName] nvarchar(180) NOT NULL,
                    [BrandName] nvarchar(120) NOT NULL,
                    [BrandSlug] nvarchar(60) NOT NULL,
                    [ImageUrl] nvarchar(400) NOT NULL DEFAULT '',
                    [ColourName] nvarchar(60) NOT NULL DEFAULT '',
                    [SelectedSize] nvarchar(24) NOT NULL,
                    [UnitPrice] decimal(18,2) NOT NULL,
                    [Mrp] decimal(18,2) NOT NULL,
                    [Quantity] int NOT NULL,
                    CONSTRAINT [FK_StoreOrderItems_StoreOrders] FOREIGN KEY ([StoreOrderId]) REFERENCES [store].[StoreOrders]([Id]) ON DELETE CASCADE
                );
            END
            """;

        await db.Database.ExecuteSqlRawAsync(upgradeSql, ct);
        await db.Database.ExecuteSqlRawAsync("""
            UPDATE [cms].[BrandStorefronts] SET [HeroImageUrl] = REPLACE([HeroImageUrl], '_content/Kapson.Platform.UI/', '_content/Vispl_Kapson.UI/') WHERE [HeroImageUrl] LIKE '%Kapson.Platform.UI%';
            UPDATE [catalog].[CatalogProducts] SET [ImageUrl] = REPLACE([ImageUrl], '_content/Kapson.Platform.UI/', '_content/Vispl_Kapson.UI/'), [SecondaryImageUrl] = REPLACE([SecondaryImageUrl], '_content/Kapson.Platform.UI/', '_content/Vispl_Kapson.UI/') WHERE [ImageUrl] LIKE '%Kapson.Platform.UI%' OR [SecondaryImageUrl] LIKE '%Kapson.Platform.UI%';
            """, ct);
    }

    private async Task UpsertBrandsAsync(DateTimeOffset now, CancellationToken ct)
    {
        var seedBrands = new BrandStorefrontEntity[]
        {
            new()
            {
                Slug = "kapson",
                BrandName = "KAPSON",
                PortalSubtitle = "MULTI-BRAND DEPARTMENT HOUSE",
                BrandInitial = "K",
                OwnershipType = "Flagship",
                CountryOfOrigin = "India",
                PrimaryColor = "#111111",
                AccentColor = "#9c7a3c",
                SurfaceColor = "#f8f7f4",
                HeroEyebrow = "AUTUMN / WINTER 2026 EDIT",
                HeroTitle = "Curated global houses, tailored for modern India.",
                HeroSummary = "Discover authorized international partner boutiques alongside Kapson's signature private labels — available online and in flagship stores across North India.",
                HighlightTitle = "Established 1989",
                HighlightSubtitle = "Authorized Global Partners & Signature House Labels",
                HeroImageUrl = $"{Img}/editorial/house-kapson.jpg",
                IsDefaultFlagship = true,
                IsPublished = true,
                SortOrder = 1,
                UpdatedUtc = now
            },
            new()
            {
                Slug = "tommy-hilfiger",
                BrandName = "Tommy Hilfiger",
                PortalSubtitle = "AUTHORIZED PARTNER BOUTIQUE",
                BrandInitial = "TH",
                OwnershipType = "ThirdParty",
                CountryOfOrigin = "United States",
                PrimaryColor = "#0f1c38",
                AccentColor = "#9e1b32",
                SurfaceColor = "#f6f7f9",
                HeroEyebrow = "PARTNER HOUSE · NEW YORK",
                HeroTitle = "Classic American heritage, refined.",
                HeroSummary = "Crisp Oxford shirting, tailored chinos, and seasonal wardrobe staples sourced directly from Tommy Hilfiger seasonal collections.",
                HighlightTitle = "Authorized Partner Boutique",
                HighlightSubtitle = "Direct seasonal drops across Chandigarh, Ludhiana & NCR",
                HeroImageUrl = $"{Img}/products/kapmen-linen-olive.jpg",
                IsPublished = true,
                SortOrder = 2,
                UpdatedUtc = now
            },
            new()
            {
                Slug = "calvin-klein",
                BrandName = "Calvin Klein",
                PortalSubtitle = "AUTHORIZED PARTNER BOUTIQUE",
                BrandInitial = "CK",
                OwnershipType = "ThirdParty",
                CountryOfOrigin = "United States",
                PrimaryColor = "#141414",
                AccentColor = "#6b6b6b",
                SurfaceColor = "#f7f7f7",
                HeroEyebrow = "PARTNER HOUSE · MINIMALIST STUDIO",
                HeroTitle = "Architectural minimalism for every day.",
                HeroSummary = "Clean silhouettes, heavyweight cotton essentials, and sculpted outerwear defined by understated modern proportion.",
                HighlightTitle = "Authorized Partner Boutique",
                HighlightSubtitle = "Core essentials & tailored outerwear",
                HeroImageUrl = $"{Img}/products/ck-trench-stone.jpg",
                IsPublished = true,
                SortOrder = 3,
                UpdatedUtc = now
            },
            new()
            {
                Slug = "levis",
                BrandName = "Levi's",
                PortalSubtitle = "AUTHORIZED PARTNER BOUTIQUE",
                BrandInitial = "LV",
                OwnershipType = "ThirdParty",
                CountryOfOrigin = "United States",
                PrimaryColor = "#1a2332",
                AccentColor = "#8c2d2d",
                SurfaceColor = "#f6f6f5",
                HeroEyebrow = "PARTNER HOUSE · SAN FRANCISCO",
                HeroTitle = "Authentic selvedge and enduring denim craft.",
                HeroSummary = "Iconic 511 slim silhouettes, heritage Type III trucker jackets, and archival indigo washes built to last.",
                HighlightTitle = "Authorized Partner Boutique",
                HighlightSubtitle = "Original denim fits & archival jackets",
                HeroImageUrl = $"{Img}/products/levis-trucker-ecru.jpg",
                IsPublished = true,
                SortOrder = 4,
                UpdatedUtc = now
            },
            new()
            {
                Slug = "puma",
                BrandName = "Puma",
                PortalSubtitle = "AUTHORIZED PARTNER BOUTIQUE",
                BrandInitial = "PM",
                OwnershipType = "ThirdParty",
                CountryOfOrigin = "Germany",
                PrimaryColor = "#121212",
                AccentColor = "#a83232",
                SurfaceColor = "#f6f6f7",
                HeroEyebrow = "PARTNER HOUSE · SPORTSTYLE",
                HeroTitle = "Clean court sneakers and engineered comfort.",
                HeroSummary = "Minimalist leather court footwear, tonal fleece sets, and everyday athletic layers curated for contemporary movement.",
                HighlightTitle = "Authorized Partner Boutique",
                HighlightSubtitle = "Footwear & Sportstyle essentials",
                HeroImageUrl = $"{Img}/products/puma-runner-black.jpg",
                IsPublished = true,
                SortOrder = 5,
                UpdatedUtc = now
            },
            new()
            {
                Slug = "kap-men",
                BrandName = "Kap Men",
                PortalSubtitle = "HOUSE OF KAPSON · MENSWEAR",
                BrandInitial = "KM",
                OwnershipType = "OwnBrand",
                CountryOfOrigin = "India",
                CustomDomain = "kapmen.kapson.com",
                PrimaryColor = "#1a1a1a",
                AccentColor = "#9c7a3c",
                SurfaceColor = "#f8f7f4",
                HeroEyebrow = "HOUSE OF KAPSON · PRIVATE LABEL",
                HeroTitle = "Precision tailoring for the modern wardrobe.",
                HeroSummary = "Windowpane wool blazers, structured evening jackets, and tapered stretch chinos designed in-house for effortless versatility.",
                HighlightTitle = "House of Kapson Private Label",
                HighlightSubtitle = "Designed in India · Tailored & Slim Silhouettes",
                HeroImageUrl = $"{Img}/editorial/dept-men.jpg",
                IsPublished = true,
                SortOrder = 6,
                UpdatedUtc = now
            },
            new()
            {
                Slug = "kap-women",
                BrandName = "Kap Women",
                PortalSubtitle = "HOUSE OF KAPSON · WOMENSWEAR",
                BrandInitial = "KW",
                OwnershipType = "OwnBrand",
                CountryOfOrigin = "India",
                CustomDomain = "kapwomen.kapson.com",
                PrimaryColor = "#211d1a",
                AccentColor = "#a17c56",
                SurfaceColor = "#faf8f5",
                HeroEyebrow = "HOUSE OF KAPSON · PRIVATE LABEL",
                HeroTitle = "Quiet refinement in fluid silhouettes.",
                HeroSummary = "Double-breasted wool-blend trenches, lustrous satin shirting, and modern separates crafted in timeless warm neutrals.",
                HighlightTitle = "House of Kapson Private Label",
                HighlightSubtitle = "Contemporary tailoring & occasion pieces",
                HeroImageUrl = $"{Img}/editorial/dept-women.jpg",
                IsPublished = true,
                SortOrder = 7,
                UpdatedUtc = now
            },
            new()
            {
                Slug = "kapkids",
                BrandName = "KapKids",
                PortalSubtitle = "HOUSE OF KAPSON · JUNIOR",
                BrandInitial = "KK",
                OwnershipType = "OwnBrand",
                CountryOfOrigin = "India",
                CustomDomain = "kapkids.kapson.com",
                PrimaryColor = "#1d2738",
                AccentColor = "#b08234",
                SurfaceColor = "#f9f7f2",
                HeroEyebrow = "HOUSE OF KAPSON · JUNIOR EDIT",
                HeroTitle = "Thoughtful everyday and occasion wear for ages 2–14.",
                HeroSummary = "Soft-washed denim sets, preppy knit cardigans, and breathable occasion outfits engineered for comfort and movement.",
                HighlightTitle = "House of Kapson Private Label",
                HighlightSubtitle = "Junior denim, knitwear & festive sets",
                HeroImageUrl = $"{Img}/editorial/dept-kids.jpg",
                IsPublished = true,
                SortOrder = 8,
                UpdatedUtc = now
            }
        };

        var existing = await db.BrandStorefronts.Where(b => b.TenantKey == "kapson").ToDictionaryAsync(b => b.Slug, StringComparer.OrdinalIgnoreCase, ct);
        foreach (var seed in seedBrands)
        {
            if (existing.TryGetValue(seed.Slug, out var current))
            {
                current.PortalSubtitle = seed.PortalSubtitle;
                current.OwnershipType = seed.OwnershipType;
                current.CountryOfOrigin = seed.CountryOfOrigin;
                current.PrimaryColor = seed.PrimaryColor;
                current.AccentColor = seed.AccentColor;
                current.SurfaceColor = seed.SurfaceColor;
                current.HeroEyebrow = seed.HeroEyebrow;
                current.HeroTitle = seed.HeroTitle;
                current.HeroSummary = seed.HeroSummary;
                current.HighlightTitle = seed.HighlightTitle;
                current.HighlightSubtitle = seed.HighlightSubtitle;
                current.HeroImageUrl = seed.HeroImageUrl;
                current.SortOrder = seed.SortOrder;
                current.UpdatedUtc = now;
            }
            else
            {
                db.BrandStorefronts.Add(seed);
            }
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task UpsertStoresAsync(DateTimeOffset now, CancellationToken ct)
    {
        var allBrands = "kapson,tommy-hilfiger,calvin-klein,levis,puma,kap-men,kap-women,kapkids";
        var seedStores = new StoreLocationEntity[]
        {
            new() { StoreCode = "STR-CHD-01", Name = "Kapsons Flagship — Sector 17", City = "Chandigarh", State = "Chandigarh", Pincode = "160017", Address = "SCO 45-47, Sector 17E, Chandigarh", StoreGroup = "TRICITY_FLAGSHIP", Latitude = 30.7415, Longitude = 76.7830, Phone = "+91 172 400 1700", OpeningHours = "10:30 AM – 9:30 PM", IsDarkStoreEnabled = true, ClickAndCollectEnabled = true, StockedBrandSlugs = allBrands, IsActive = true, UpdatedUtc = now },
            new() { StoreCode = "STR-CHD-02", Name = "Kapsons — Elante Mall", City = "Chandigarh", State = "Chandigarh", Pincode = "160002", Address = "Ground & 1st Floor, Nexus Elante Mall, Industrial Area Phase I", StoreGroup = "TRICITY_FLAGSHIP", Latitude = 30.7055, Longitude = 76.8013, Phone = "+91 172 400 1800", OpeningHours = "11:00 AM – 10:00 PM", IsDarkStoreEnabled = true, ClickAndCollectEnabled = true, StockedBrandSlugs = allBrands, IsActive = true, UpdatedUtc = now },
            new() { StoreCode = "STR-MOH-01", Name = "Kapsons — Mohali Walk", City = "Mohali", State = "Punjab", Pincode = "160062", Address = "Sector 62, Mohali, Punjab", StoreGroup = "TRICITY_FLAGSHIP", Latitude = 30.6942, Longitude = 76.7375, Phone = "+91 172 400 1900", OpeningHours = "10:30 AM – 9:30 PM", IsDarkStoreEnabled = true, ClickAndCollectEnabled = true, StockedBrandSlugs = "kapson,tommy-hilfiger,levis,puma,kap-men,kap-women,kapkids", IsActive = true, UpdatedUtc = now },
            new() { StoreCode = "STR-LDH-01", Name = "Kapsons — Mall Road Ludhiana", City = "Ludhiana", State = "Punjab", Pincode = "141001", Address = "The Mall Road, Civil Lines, Ludhiana", StoreGroup = "PUNJAB_CORE", Latitude = 30.9010, Longitude = 75.8573, Phone = "+91 161 400 2100", OpeningHours = "10:30 AM – 9:30 PM", IsDarkStoreEnabled = false, ClickAndCollectEnabled = true, StockedBrandSlugs = "kapson,tommy-hilfiger,calvin-klein,levis,kap-men,kap-women,kapkids", IsActive = true, UpdatedUtc = now },
            new() { StoreCode = "STR-JAL-01", Name = "Kapsons — Model Town Jalandhar", City = "Jalandhar", State = "Punjab", Pincode = "144003", Address = "Model Town Market, Jalandhar", StoreGroup = "PUNJAB_CORE", Latitude = 31.3075, Longitude = 75.5762, Phone = "+91 181 400 2200", OpeningHours = "10:30 AM – 9:30 PM", IsDarkStoreEnabled = false, ClickAndCollectEnabled = true, StockedBrandSlugs = "kapson,tommy-hilfiger,puma,levis,kap-men,kapkids", IsActive = true, UpdatedUtc = now },
            new() { StoreCode = "STR-DEL-DS1", Name = "KAPSONS NOW Express — South Delhi", City = "New Delhi", State = "Delhi", Pincode = "110017", Address = "Saket Express Hub, New Delhi", StoreGroup = "NCR_DARKSTORES", Latitude = 28.5245, Longitude = 77.2066, Phone = "+91 11 4000 3030", OpeningHours = "09:00 AM – 11:00 PM", IsDarkStoreEnabled = true, ClickAndCollectEnabled = false, StockedBrandSlugs = "kapson,tommy-hilfiger,calvin-klein,levis,puma,kap-men,kap-women", IsActive = true, UpdatedUtc = now }
        };

        var existing = await db.StoreLocations.Where(s => s.TenantKey == "kapson").ToDictionaryAsync(s => s.StoreCode, StringComparer.OrdinalIgnoreCase, ct);
        foreach (var seed in seedStores)
        {
            if (existing.TryGetValue(seed.StoreCode, out var current))
            {
                current.StockedBrandSlugs = seed.StockedBrandSlugs;
                current.UpdatedUtc = now;
            }
            else
            {
                db.StoreLocations.Add(seed);
            }
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task UpsertCatalogAsync(CancellationToken ct)
    {
        var products = new CatalogProductEntity[]
        {
            // ── GLOBAL PARTNER HOUSES (ThirdParty) ────────────────────────────
            new()
            {
                StyleCode = "KPS-TH-101", SkuCode = "TH-CHMB-IND-L",
                ProductName = "Micro-Print Chambray Oxford Shirt",
                BrandSlug = "tommy-hilfiger", BrandName = "Tommy Hilfiger", OwnershipType = "ThirdParty",
                Category = "Shirts", SubCategory = "Casual Shirts", SeasonCode = "AW26", Classification = "Fashion",
                Gender = "Men", Fit = "Tailored Fit", ColourName = "Washed Indigo", ColourHex = "#3d5673",
                AvailableSizes = "S,M,L,XL,XXL", Mrp = 6499, SellingPrice = 5499, GlobalAvailableQty = 68,
                BadgeText = "NEW", ImageUrl = $"{Img}/products/th-oxford-white.jpg", SecondaryImageUrl = $"{Img}/products/kapmen-linen-olive.jpg",
                Description = "Cut from breathable pure cotton chambray with a subtle tonal micro-motif, structured button-down collar, and signature locker loop.",
                FabricCare = "100% Organic Cotton Chambray · Cold machine wash · Warm iron inside out · Imported",
                IsFeatured = true, IsNewArrival = true
            },
            new()
            {
                StyleCode = "KPS-TH-102", SkuCode = "TH-CHNO-CHR-32",
                ProductName = "Tailored Stretch Twill Chino",
                BrandSlug = "tommy-hilfiger", BrandName = "Tommy Hilfiger", OwnershipType = "ThirdParty",
                Category = "Trousers", SubCategory = "Chinos", SeasonCode = "CORE", Classification = "Core",
                Gender = "Men", Fit = "Slim Tapered", ColourName = "Charcoal Slate", ColourHex = "#2a3038",
                AvailableSizes = "30,32,34,36", Mrp = 5999, SellingPrice = 5999, GlobalAvailableQty = 84,
                BadgeText = "", ImageUrl = $"{Img}/products/th-chino-sand.jpg", SecondaryImageUrl = $"{Img}/products/kapmen-chino-stone.jpg",
                Description = "Clean flat-front silhouette crafted in garment-dyed stretch cotton twill with slanted side pockets and tonal horn buttons.",
                FabricCare = "97% Cotton, 3% Elastane · Machine wash gentle cycle · Do not tumble dry",
                IsFeatured = true, IsNewArrival = false
            },
            new()
            {
                StyleCode = "KPS-TH-103", SkuCode = "TH-SHRT-NVY-40",
                ProductName = "Heritage Crisp Poplin Dress Shirt",
                BrandSlug = "tommy-hilfiger", BrandName = "Tommy Hilfiger", OwnershipType = "ThirdParty",
                Category = "Shirts", SubCategory = "Formal Shirts", SeasonCode = "CORE", Classification = "Core",
                Gender = "Men", Fit = "Slim Fit", ColourName = "Midnight Navy", ColourHex = "#182438",
                AvailableSizes = "38,40,42,44", Mrp = 4999, SellingPrice = 4999, GlobalAvailableQty = 52,
                BadgeText = "", ImageUrl = $"{Img}/products/kapmen-linen-olive.jpg", SecondaryImageUrl = $"{Img}/products/th-oxford-white.jpg",
                Description = "Two-ply fine cotton poplin woven for a crisp finish under tailoring. Finished with mitred cuffs and spread collar.",
                FabricCare = "100% Two-Ply Cotton Poplin · Cold wash · Steam press for crisp finish",
                IsFeatured = false, IsNewArrival = false
            },
            new()
            {
                StyleCode = "KPS-CK-201", SkuCode = "CK-COAT-BLU-M",
                ProductName = "Architectural Belted Wool Overcoat",
                BrandSlug = "calvin-klein", BrandName = "Calvin Klein", OwnershipType = "ThirdParty",
                Category = "Outerwear", SubCategory = "Coats", SeasonCode = "AW26", Classification = "Fashion",
                Gender = "Women", Fit = "Relaxed Tailored", ColourName = "Ice Slate", ColourHex = "#8ea8c3",
                AvailableSizes = "XS,S,M,L", Mrp = 17999, SellingPrice = 14999, GlobalAvailableQty = 26,
                BadgeText = "LIMITED", ImageUrl = $"{Img}/products/ck-trench-stone.jpg", SecondaryImageUrl = $"{Img}/editorial/dept-women.jpg",
                Description = "Full-length double-faced wool-blend coat with clean lapel geometry, self-tie waist belt, and fluid architectural drape.",
                FabricCare = "72% Virgin Wool, 28% Recycled Polyamide · Specialist dry clean only",
                IsFeatured = true, IsNewArrival = true
            },
            new()
            {
                StyleCode = "KPS-CK-202", SkuCode = "CK-CRW-WHT-L",
                ProductName = "Minimalist Heavyweight Terry Crewneck",
                BrandSlug = "calvin-klein", BrandName = "Calvin Klein", OwnershipType = "ThirdParty",
                Category = "Knitwear", SubCategory = "Sweatshirts", SeasonCode = "AW26", Classification = "Core",
                Gender = "Men", Fit = "Relaxed Fit", ColourName = "Optic White", ColourHex = "#ecebe6",
                AvailableSizes = "S,M,L,XL", Mrp = 6499, SellingPrice = 6499, GlobalAvailableQty = 61,
                BadgeText = "NEW", ImageUrl = $"{Img}/products/ck-knit-espresso.jpg", SecondaryImageUrl = $"{Img}/products/th-polo-navy.jpg",
                Description = "Structured 420gsm loopback cotton jersey featuring clean drop shoulders and deep rib-knit collar, cuffs, and hem.",
                FabricCare = "100% Heavyweight Cotton French Terry · Wash cold inside out · Reshape flat",
                IsFeatured = true, IsNewArrival = true
            },
            new()
            {
                StyleCode = "KPS-CK-203", SkuCode = "CK-TEE-WHT-M",
                ProductName = "Essential Mercerised Supima Tee",
                BrandSlug = "calvin-klein", BrandName = "Calvin Klein", OwnershipType = "ThirdParty",
                Category = "T-Shirts", SubCategory = "Essentials", SeasonCode = "CORE", Classification = "Core",
                Gender = "Men", Fit = "Regular Fit", ColourName = "Pure White", ColourHex = "#f2f1ed",
                AvailableSizes = "S,M,L,XL", Mrp = 3299, SellingPrice = 3299, GlobalAvailableQty = 120,
                BadgeText = "", ImageUrl = $"{Img}/products/th-polo-navy.jpg", SecondaryImageUrl = $"{Img}/products/ck-knit-espresso.jpg",
                Description = "Ultra-smooth mercerised Supima cotton jersey with a fine-ribbed crewneck engineered to hold structure wash after wash.",
                FabricCare = "100% Supima Cotton · Cold gentle machine wash · Line dry in shade",
                IsFeatured = false, IsNewArrival = false
            },
            new()
            {
                StyleCode = "KPS-LV-301", SkuCode = "LV-511-IND-32",
                ProductName = "511 Slim Selvedge Denim Jeans",
                BrandSlug = "levis", BrandName = "Levi's", OwnershipType = "ThirdParty",
                Category = "Denim", SubCategory = "Jeans", SeasonCode = "CORE", Classification = "Core",
                Gender = "Men", Fit = "Slim Fit", ColourName = "Raw Indigo", ColourHex = "#1f2e46",
                AvailableSizes = "30,32,34,36", Mrp = 6299, SellingPrice = 5599, GlobalAvailableQty = 94,
                BadgeText = "", ImageUrl = $"{Img}/products/levis-trucker-ecru.jpg", SecondaryImageUrl = $"{Img}/products/levis-jacket-denim.jpg",
                Description = "Signature 511 slim cut crafted in 13.5oz shuttle-loom selvedge denim with natural indigo fade character and copper rivets.",
                FabricCare = "99% Cotton, 1% Elastane Selvedge · Wash sparingly inside out with cold water",
                IsFeatured = true, IsNewArrival = false
            },
            new()
            {
                StyleCode = "KPS-LV-302", SkuCode = "LV-TRK-WSH-L",
                ProductName = "Type III Heritage Trucker Jacket",
                BrandSlug = "levis", BrandName = "Levi's", OwnershipType = "ThirdParty",
                Category = "Outerwear", SubCategory = "Jackets", SeasonCode = "AW26", Classification = "Fashion",
                Gender = "Men", Fit = "Regular Fit", ColourName = "Vintage Indigo", ColourHex = "#4c6a82",
                AvailableSizes = "S,M,L,XL", Mrp = 6999, SellingPrice = 6999, GlobalAvailableQty = 41,
                BadgeText = "NEW", ImageUrl = $"{Img}/products/levis-jacket-denim.jpg", SecondaryImageUrl = $"{Img}/products/levis-trucker-ecru.jpg",
                Description = "Archival Type III silhouette in stone-washed non-stretch denim with pointed pocket flaps and adjustable waist tabs.",
                FabricCare = "100% Non-Stretch Cotton Denim · Cold wash separately",
                IsFeatured = true, IsNewArrival = true
            },
            new()
            {
                StyleCode = "KPS-PM-401", SkuCode = "PM-CRT-WHT-UK8",
                ProductName = "Smash V2 Leather Court Sneaker",
                BrandSlug = "puma", BrandName = "Puma", OwnershipType = "ThirdParty",
                Category = "Footwear", SubCategory = "Sneakers", SeasonCode = "AW26", Classification = "Core",
                Gender = "Unisex", Fit = "Standard Fit", ColourName = "Optic White", ColourHex = "#f5f5f5",
                AvailableSizes = "UK7,UK8,UK9,UK10,UK11", Mrp = 8499, SellingPrice = 6999, GlobalAvailableQty = 55,
                BadgeText = "BESTSELLER", ImageUrl = $"{Img}/products/puma-runner-black.jpg", SecondaryImageUrl = $"{Img}/products/puma-runner-black.jpg",
                Description = "Tennis-inspired low-profile court sneaker in supple full-grain white leather with perforated formstrip and SoftFoam+ footbed.",
                FabricCare = "Full-grain leather upper · Vulcanized rubber cupsole · Wipe with damp cloth",
                IsFeatured = true, IsNewArrival = true
            },
            new()
            {
                StyleCode = "KPS-PM-402", SkuCode = "PM-FLC-MGD-M",
                ProductName = "Studio Heavyweight Fleece Set",
                BrandSlug = "puma", BrandName = "Puma", OwnershipType = "ThirdParty",
                Category = "Activewear", SubCategory = "Co-ords", SeasonCode = "AW26", Classification = "Fashion",
                Gender = "Women", Fit = "Relaxed Fit", ColourName = "Ochre Gold", ColourHex = "#d19324",
                AvailableSizes = "XS,S,M,L", Mrp = 5499, SellingPrice = 5499, GlobalAvailableQty = 38,
                BadgeText = "NEW", ImageUrl = $"{Img}/products/kapwomen-trouser-camel.jpg", SecondaryImageUrl = $"{Img}/products/puma-hoodie-crimson.jpg",
                Description = "Cropped brushed fleece hoodie paired with high-waist tapered track pants engineered for travel and studio recovery.",
                FabricCare = "80% Cotton, 20% Recycled Polyester Fleece · Cold machine wash",
                IsFeatured = false, IsNewArrival = true
            },
            new()
            {
                StyleCode = "KPS-PM-403", SkuCode = "PM-KNT-GRY-L",
                ProductName = "Essentials Ribbed Crew Knit",
                BrandSlug = "puma", BrandName = "Puma", OwnershipType = "ThirdParty",
                Category = "Knitwear", SubCategory = "Sweaters", SeasonCode = "AW26", Classification = "Core",
                Gender = "Unisex", Fit = "Relaxed Fit", ColourName = "Heather Grey", ColourHex = "#9a9da3",
                AvailableSizes = "S,M,L,XL", Mrp = 4299, SellingPrice = 4299, GlobalAvailableQty = 49,
                BadgeText = "", ImageUrl = $"{Img}/products/puma-hoodie-crimson.jpg", SecondaryImageUrl = $"{Img}/products/ck-knit-espresso.jpg",
                Description = "Soft combed cotton-blend ribbed pullover crafted for off-duty layering over crisp shirting or heavyweight tees.",
                FabricCare = "85% Combed Cotton, 15% Polyamide · Gentle cold wash · Dry flat",
                IsFeatured = false, IsNewArrival = false
            },

            // ── HOUSE OF KAPSON (OwnBrand Private Labels) ─────────────────────
            new()
            {
                StyleCode = "KPS-KM-501", SkuCode = "KM-BLZ-PLT-40",
                ProductName = "Tailored Windowpane Wool-Blend Blazer",
                BrandSlug = "kap-men", BrandName = "Kap Men", OwnershipType = "OwnBrand",
                Category = "Tailoring", SubCategory = "Blazers", SeasonCode = "AW26", Classification = "Fashion",
                Gender = "Men", Fit = "Tailored Fit", ColourName = "Slate Blue", ColourHex = "#33506f",
                AvailableSizes = "38,40,42,44", Mrp = 11999, SellingPrice = 9999, GlobalAvailableQty = 34,
                BadgeText = "HOUSE EDIT", ImageUrl = $"{Img}/products/kapmen-blazer-charcoal.jpg", SecondaryImageUrl = $"{Img}/editorial/dept-men.jpg",
                Description = "Half-canvas two-button tailored jacket woven in subtle windowpane wool-blend suiting with soft natural shoulders and Bemberg lining.",
                FabricCare = "65% Merino Wool, 35% Recycled Polyester · Dry clean only · Crafted in India",
                IsFeatured = true, IsNewArrival = true
            },
            new()
            {
                StyleCode = "KPS-KM-502", SkuCode = "KM-CHN-SND-32",
                ProductName = "Tapered Cotton-Stretch Chino",
                BrandSlug = "kap-men", BrandName = "Kap Men", OwnershipType = "OwnBrand",
                Category = "Trousers", SubCategory = "Chinos", SeasonCode = "CORE", Classification = "Core",
                Gender = "Men", Fit = "Tapered Fit", ColourName = "Warm Sand", ColourHex = "#b7a78a",
                AvailableSizes = "30,32,34,36", Mrp = 3499, SellingPrice = 2899, GlobalAvailableQty = 112,
                BadgeText = "", ImageUrl = $"{Img}/products/kapmen-chino-stone.jpg", SecondaryImageUrl = $"{Img}/products/th-chino-sand.jpg",
                Description = "Everyday tailored chino in brushed compact cotton twill with 2% comfort stretch and clean ankle taper.",
                FabricCare = "98% Combed Cotton, 2% Elastane · Cold machine wash · Medium iron",
                IsFeatured = true, IsNewArrival = false
            },
            new()
            {
                StyleCode = "KPS-KM-503", SkuCode = "KM-SUT-NVY-42",
                ProductName = "Executive Single-Breasted Navy Jacket",
                BrandSlug = "kap-men", BrandName = "Kap Men", OwnershipType = "OwnBrand",
                Category = "Tailoring", SubCategory = "Suits", SeasonCode = "CORE", Classification = "Core",
                Gender = "Men", Fit = "Slim Fit", ColourName = "Obsidian Navy", ColourHex = "#141d2e",
                AvailableSizes = "38,40,42,44", Mrp = 12499, SellingPrice = 12499, GlobalAvailableQty = 29,
                BadgeText = "SIGNATURE", ImageUrl = $"{Img}/editorial/dept-men.jpg", SecondaryImageUrl = $"{Img}/products/kapmen-blazer-charcoal.jpg",
                Description = "Sharp boardroom-to-evening jacket cut from Super 110s Australian wool with notch lapels and dual back vents.",
                FabricCare = "100% Super 110s Wool · Specialist dry clean only",
                IsFeatured = true, IsNewArrival = false
            },
            new()
            {
                StyleCode = "KPS-KW-601", SkuCode = "KW-TRN-CML-S",
                ProductName = "Double-Breasted Camel Wool Trench",
                BrandSlug = "kap-women", BrandName = "Kap Women", OwnershipType = "OwnBrand",
                Category = "Outerwear", SubCategory = "Coats", SeasonCode = "AW26", Classification = "Fashion",
                Gender = "Women", Fit = "Tailored Fit", ColourName = "Warm Camel", ColourHex = "#a67c52",
                AvailableSizes = "XS,S,M,L", Mrp = 9999, SellingPrice = 8499, GlobalAvailableQty = 44,
                BadgeText = "HOUSE EDIT", ImageUrl = $"{Img}/editorial/dept-women.jpg", SecondaryImageUrl = $"{Img}/editorial/house-kapson.jpg",
                Description = "Timeless structured camel coat tailored with sweeping notch lapels, deep welt pockets, and smooth viscose lining.",
                FabricCare = "60% Fine Wool, 40% Recycled Viscose · Dry clean only",
                IsFeatured = true, IsNewArrival = true
            },
            new()
            {
                StyleCode = "KPS-KW-602", SkuCode = "KW-SLK-IVR-M",
                ProductName = "Fluid Satin Button-Down Shirt",
                BrandSlug = "kap-women", BrandName = "Kap Women", OwnershipType = "OwnBrand",
                Category = "Shirts", SubCategory = "Blouses", SeasonCode = "AW26", Classification = "Fashion",
                Gender = "Women", Fit = "Relaxed Drape", ColourName = "Pearl Ivory", ColourHex = "#eee9e0",
                AvailableSizes = "XS,S,M,L,XL", Mrp = 3699, SellingPrice = 3699, GlobalAvailableQty = 67,
                BadgeText = "NEW", ImageUrl = $"{Img}/products/kapwomen-silk-ivory.jpg", SecondaryImageUrl = $"{Img}/editorial/hero-editorial.jpg",
                Description = "Liquid-drape satin blouse featuring a concealed front placket, elongated cuffs, and subtle ivory sheen.",
                FabricCare = "100% Ecovero Viscose Satin · Hand wash cold or dry clean · Steam gently",
                IsFeatured = true, IsNewArrival = true
            },
            new()
            {
                StyleCode = "KPS-KK-701", SkuCode = "KK-CRD-NVY-6Y",
                ProductName = "Junior Heritage Cardigan & Bow-Tie Set",
                BrandSlug = "kapkids", BrandName = "KapKids", OwnershipType = "OwnBrand",
                Category = "Occasion", SubCategory = "Junior Sets", SeasonCode = "AW26", Classification = "Fashion",
                Gender = "Kids", Fit = "Comfort Fit", ColourName = "Royal Navy", ColourHex = "#1e2e4f",
                AvailableSizes = "4Y,6Y,8Y,10Y,12Y", Mrp = 2699, SellingPrice = 2199, GlobalAvailableQty = 88,
                BadgeText = "HOUSE EDIT", ImageUrl = $"{Img}/products/kapkids-kurta-gold.jpg", SecondaryImageUrl = $"{Img}/products/kapkids-denim-indigo.jpg",
                Description = "Soft combed-cotton fine-knit navy cardigan paired with crisp collared shirting and detachable tailored bow-tie.",
                FabricCare = "100% Breathable Combed Cotton · Gentle cold machine wash",
                IsFeatured = true, IsNewArrival = true
            },
            new()
            {
                StyleCode = "KPS-KK-702", SkuCode = "KK-DNM-IND-8Y",
                ProductName = "Soft-Flex Trucker & Indigo Denim Set",
                BrandSlug = "kapkids", BrandName = "KapKids", OwnershipType = "OwnBrand",
                Category = "Denim", SubCategory = "Junior Sets", SeasonCode = "CORE", Classification = "Core",
                Gender = "Kids", Fit = "Relaxed Fit", ColourName = "Classic Indigo", ColourHex = "#4f7299",
                AvailableSizes = "4Y,6Y,8Y,10Y,12Y", Mrp = 2499, SellingPrice = 2499, GlobalAvailableQty = 104,
                BadgeText = "", ImageUrl = $"{Img}/products/kapkids-denim-indigo.jpg", SecondaryImageUrl = $"{Img}/editorial/dept-kids.jpg",
                Description = "Enzyme-washed soft-flex cotton denim jacket and elasticated-waist jeans crafted for active all-day comfort.",
                FabricCare = "98% Soft Cotton, 2% Elastane · Cold wash with like colours",
                IsFeatured = true, IsNewArrival = false
            }
        };

        var existing = await db.CatalogProducts.Where(p => p.TenantKey == "kapson").ToListAsync(ct);
        var seedSkus = products.Select(p => p.SkuCode).ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Unpublish legacy placeholder SKUs without studio photography so the catalog stays 100% photography-backed
        foreach (var legacy in existing.Where(e => !seedSkus.Contains(e.SkuCode)))
        {
            legacy.IsPublished = false;
        }

        var bySku = existing.ToDictionary(p => p.SkuCode, StringComparer.OrdinalIgnoreCase);
        foreach (var seed in products)
        {
            if (bySku.TryGetValue(seed.SkuCode, out var current))
            {
                current.StyleCode = seed.StyleCode;
                current.ProductName = seed.ProductName;
                current.BrandSlug = seed.BrandSlug;
                current.BrandName = seed.BrandName;
                current.OwnershipType = seed.OwnershipType;
                current.Category = seed.Category;
                current.SubCategory = seed.SubCategory;
                current.SeasonCode = seed.SeasonCode;
                current.Classification = seed.Classification;
                current.Gender = seed.Gender;
                current.Fit = seed.Fit;
                current.ColourName = seed.ColourName;
                current.ColourHex = seed.ColourHex;
                current.AvailableSizes = seed.AvailableSizes;
                current.Mrp = seed.Mrp;
                current.SellingPrice = seed.SellingPrice;
                current.GlobalAvailableQty = seed.GlobalAvailableQty;
                current.BadgeText = seed.BadgeText;
                current.ImageUrl = seed.ImageUrl;
                current.SecondaryImageUrl = seed.SecondaryImageUrl;
                current.Description = seed.Description;
                current.FabricCare = seed.FabricCare;
                current.IsFeatured = seed.IsFeatured;
                current.IsNewArrival = seed.IsNewArrival;
                current.IsPublished = true;
            }
            else
            {
                db.CatalogProducts.Add(seed);
            }
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task UpsertCareersAsync(CancellationToken ct)
    {
        if (await db.CareerOpenings.AnyAsync(ct)) return;

        db.CareerOpenings.AddRange(
            new CareerOpeningProjectionEntity { Slug = "senior-merchandise-planner", Title = "Senior Merchandise & Replenishment Planner", Department = "Merchandising", Location = "Mohali HQ, Punjab", WorkMode = "On-site", EmploymentType = "Full-time", Summary = "Own seasonal buying plans, fit-wise forecasting, week-cover analytics and automated replenishment windows across 25+ stores." },
            new CareerOpeningProjectionEntity { Slug = "store-visual-merchandiser", Title = "Regional Visual Merchandiser", Department = "Visual Merchandising", Location = "Chandigarh · Tricity", WorkMode = "Field & Store", EmploymentType = "Full-time", Summary = "Lead mannequin styling, window layouts, store space-productivity optimization and partner brand visual compliance." },
            new CareerOpeningProjectionEntity { Slug = "retail-store-manager", Title = "Flagship Store Manager", Department = "Store Operations", Location = "Chandigarh · Sector 17", WorkMode = "On-site", EmploymentType = "Full-time", Summary = "Drive flagship store KPIs, clienteling excellence, click-and-collect execution and high-performing retail teams." },
            new CareerOpeningProjectionEntity { Slug = "ecommerce-product-designer", Title = "Digital Commerce & Brand Designer", Department = "Digital & Technology", Location = "Mohali HQ, Punjab", WorkMode = "Hybrid", EmploymentType = "Full-time", Summary = "Shape kapson.com brand boutiques, lookbook storytelling and omnichannel customer journeys." }
        );
        await db.SaveChangesAsync(ct);
    }
}

