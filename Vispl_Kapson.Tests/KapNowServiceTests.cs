using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.BM.Storefront;
using Vispl_Kapson.Contracts.Storefront;
using Vispl_Kapson.DL.Enterprise;
using Vispl_Kapson.DL.ITF;
using Xunit;

namespace Vispl_Kapson.Tests;

public sealed class KapNowServiceTests
{
    private static readonly DateTimeOffset EveningOpen = new(2026, 12, 3, 14, 30, 0, TimeSpan.Zero); // 20:00 IST
    private static readonly DateTimeOffset AfterElante = new(2026, 12, 3, 16, 30, 0, TimeSpan.Zero); // 22:00 IST
    private static readonly DateTimeOffset AfterBoth = new(2026, 12, 3, 17, 30, 0, TimeSpan.Zero); // 23:00 IST

    [Fact]
    public async Task Pincode_UsesSeededHubs_AndRefusesEveryoneElse()
    {
        await using var db = await CreateErpAsync();
        var storefront = new FakeStorefront();
        var kapnow = new KapNowService(storefront, new StorefrontAdminRepository(db));

        var elanteGate = await kapnow.GetServiceabilityAsync("160002", EveningOpen);
        Assert.True(elanteGate.Serviceable);
        Assert.True(elanteGate.WithinCutoff);
        Assert.Equal("Store", Assert.Single(elanteGate.Hubs).LocationType);
        Assert.Equal("STR-CHD-02", elanteGate.Hubs[0].StoreCode);

        var elante = await kapnow.CheckPincodeAsync("160002", EveningOpen);
        Assert.True(elante.OffersThirtyMinuteDelivery);
        Assert.Equal("STR-CHD-02", elante.HubStoreCode);
        Assert.Equal("21:30", elante.CutoffTime);
        Assert.Contains("Elante", elante.HubName);

        var elanteLate = await kapnow.CheckPincodeAsync("160 003", AfterElante);
        Assert.True(elanteLate.InHub);
        Assert.True(elanteLate.CutoffPassed);
        Assert.False(elanteLate.OffersThirtyMinuteDelivery);
        Assert.Equal("StorePickup", elanteLate.FulfillmentType);

        var delhiGate = await kapnow.GetServiceabilityAsync("110048", AfterElante);
        Assert.True(delhiGate.Serviceable);
        Assert.True(delhiGate.WithinCutoff);
        var delhiHub = Assert.Single(delhiGate.Hubs);
        Assert.Equal("STR-DEL-DS1", delhiHub.StoreCode);
        Assert.Equal("110017", delhiHub.Pincode);
        Assert.Equal("DarkStore", delhiHub.LocationType);
        Assert.Equal("22:30", delhiHub.CutoffTime);

        var delhi = await kapnow.CheckPincodeAsync("110048", AfterElante);
        Assert.True(delhi.OffersThirtyMinuteDelivery);
        Assert.Equal("STR-DEL-DS1", delhi.HubStoreCode);

        var delhiClosed = await kapnow.CheckPincodeAsync("110024", AfterBoth);
        Assert.True(delhiClosed.InHub);
        Assert.False(delhiClosed.OffersThirtyMinuteDelivery);

        var ludhiana = await kapnow.CheckPincodeAsync("141001", EveningOpen);
        Assert.False(ludhiana.InHub);
        Assert.False(ludhiana.OffersThirtyMinuteDelivery);
        Assert.Null(ludhiana.HubStoreCode);
        Assert.Contains("not available", ludhiana.Message, StringComparison.OrdinalIgnoreCase);

        var sector17 = await kapnow.GetServiceabilityAsync("160017", EveningOpen);
        Assert.False(sector17.Serviceable);
        Assert.Empty(sector17.Hubs);

        var junk = await kapnow.CheckPincodeAsync("16002", EveningOpen);
        Assert.False(junk.IsValidPincode);
    }

    [Fact]
    public async Task Product_UsesStorefrontCatalog_AndDeliveryFollowsTheHub()
    {
        await using var db = await CreateErpAsync();
        var storefront = new FakeStorefront();
        var kapnow = new KapNowService(storefront, new StorefrontAdminRepository(db));
        var open = await kapnow.CheckPincodeAsync("160002", EveningOpen);

        var view = await kapnow.GetProductAsync("TH-CHMB-IND-L", open);
        Assert.NotNull(view);
        Assert.Equal(storefront.Shirt.SellingPrice, view!.Price);
        Assert.Equal(storefront.Shirt.Mrp, view.Mrp);
        Assert.Equal("FinSys MRP", view.PriceSource);
        Assert.Contains("L", view.Sizes);
        Assert.Equal(0, view.HubOnHandQty);
        Assert.False(view.HubDeliversInThirtyMinutes);
        Assert.Contains("no hub stock", view.DeliveryNote, StringComparison.OrdinalIgnoreCase);

        var outside = await kapnow.CheckPincodeAsync("141001", EveningOpen);
        var refused = await kapnow.GetProductAsync("TH-CHMB-IND-L", outside);
        Assert.NotNull(refused);
        Assert.False(refused!.HubDeliversInThirtyMinutes);
        Assert.Contains("not available", refused.DeliveryNote, StringComparison.OrdinalIgnoreCase);

        var home = await kapnow.GetHubHomeAsync(open);
        Assert.Contains(home.Styles, s => s.SkuCode == "TH-CHMB-IND-L");
        Assert.DoesNotContain(home.Brands, b => b.IsDefaultFlagship);

        var floor = await kapnow.GetStorefrontAsync();
        Assert.Contains(floor.Products, p => p.SkuCode == "TH-CHMB-IND-L" && p.ImageUrl == "/img/shirt.jpg");
        Assert.Equal(3, floor.Stores.Count);
        Assert.Contains("STR-DEL-DS1", floor.HubStoreCodes);
        Assert.Contains("STR-CHD-02", floor.HubStoreCodes);
        Assert.DoesNotContain("STR-LDH-01", floor.HubStoreCodes);

        var stock = await kapnow.GetHubStockAsync("STR-DEL-DS1", "PM-CRT-WHT-UK8");
        Assert.NotNull(stock);
        Assert.Equal(0, stock!.OnHandQty);
        Assert.NotEqual(13, stock.OnHandQty);

        var price = await kapnow.GetHubPriceAsync("STR-DEL-DS1", "PM-CRT-WHT-UK8");
        Assert.NotNull(price);
        Assert.Equal(6999m, price!.SellingPrice);
        Assert.Equal(8499m, price.Mrp);
        Assert.Equal("FinSys MRP", price.PriceSource);
        Assert.Null(await kapnow.GetHubPriceAsync("STR-DEL-DS1", "KPS-PM-10005-BLK-UK8"));
        Assert.Null(await kapnow.GetHubStockAsync("STR-LDH-01", "PM-CRT-WHT-UK8"));
        Assert.Null(await kapnow.GetHubPriceAsync("STR-LDH-01", "PM-CRT-WHT-UK8"));
    }

    [Fact]
    public async Task PlaceOrder_BlocksThirtyMinuteDelivery_OutsideAHubOrAfterCutoff()
    {
        await using var db = await CreateErpAsync();
        var storefront = new FakeStorefront();
        var kapnow = new KapNowService(storefront, new StorefrontAdminRepository(db));

        var refused = await kapnow.PlaceOrderAsync(Order("141001", "Delivery"), EveningOpen);
        Assert.Null(refused.Order);
        Assert.Contains("not available", refused.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, storefront.OrdersPlaced);

        var late = await kapnow.PlaceOrderAsync(Order("160002", "Delivery"), AfterBoth);
        Assert.Null(late.Order);
        Assert.Equal(0, storefront.OrdersPlaced);

        var placed = await kapnow.PlaceOrderAsync(Order("110017", "Delivery"), AfterElante);
        Assert.NotNull(placed.Order);
        Assert.Equal("KapsonsNow", storefront.LastRequest?.FulfillmentType);
        Assert.Equal("STR-DEL-DS1", storefront.LastRequest?.PickupStoreCode);
        Assert.Equal(1, storefront.OrdersPlaced);
    }

    private static CreateStoreOrderRequest Order(string pincode, string fulfillment) => new()
    {
        CustomerName = "Aarav Mehta",
        CustomerEmail = "aarav@kapson.com",
        CustomerPhone = "+91 9876500101",
        FulfillmentType = fulfillment,
        ShippingAddress = "12 Ring Road",
        Pincode = pincode,
        Items = [new ShoppingBagItemDto { SkuCode = "TH-CHMB-IND-L", ProductName = "Shirt", Quantity = 1, UnitPrice = 100 }]
    };

    private static async Task<ErpDbContext> CreateErpAsync()
    {
        var opts = new DbContextOptionsBuilder<ErpDbContext>()
            .UseInMemoryDatabase($"kapnow-{Guid.NewGuid():N}")
            .Options;
        var db = new ErpDbContext(opts);
        await new ErpSeeder(db, NullLogger<ErpSeeder>.Instance).InitializeAsync();
        return db;
    }

    private sealed class FakeStorefront : IStorefrontManager
    {
        public int OrdersPlaced { get; private set; }
        public CreateStoreOrderRequest? LastRequest { get; private set; }

        public CatalogProductDto Court { get; } = new()
        {
            SkuCode = "PM-CRT-WHT-UK8",
            ProductName = "Smash V2 Leather Court Sneaker",
            BrandName = "Puma",
            BrandSlug = "puma",
            SellingPrice = 6999m,
            Mrp = 8499m,
            AvailableSizes = "UK8",
            IsFeatured = true
        };

        public CatalogProductDto Shirt { get; } = new()
        {
            SkuCode = "TH-CHMB-IND-L",
            ProductName = "Chambray Shirt",
            BrandName = "Tommy Hilfiger",
            BrandSlug = "tommy-hilfiger",
            SellingPrice = 4299m,
            Mrp = 4999m,
            AvailableSizes = "S,M,L",
            IsFeatured = true,
            ImageUrl = "/img/shirt.jpg",
            Description = "Catalog style"
        };

        public Task<IReadOnlyList<StoreLocationDto>> GetStoresAsync(string? searchOrPincode = null, double? lat = null, double? lng = null, bool activeOnly = true, string tenantKey = "kapson", CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<StoreLocationDto>>(
            [
                new() { StoreCode = "STR-CHD-02", Name = "Kapsons — Elante Mall", City = "Chandigarh", ClickAndCollectEnabled = true, IsDarkStoreEnabled = true, StockedBrandSlugs = "tommy-hilfiger,kap-men" },
                new() { StoreCode = "STR-DEL-DS1", Name = "KAPSONS NOW Dark Store — South Delhi", City = "New Delhi", State = "Delhi", Pincode = "110017", Address = "Saket Express Hub, New Delhi", ClickAndCollectEnabled = false, IsDarkStoreEnabled = true, IsActive = true, StockedBrandSlugs = "tommy-hilfiger,puma" },
                new() { StoreCode = "STR-LDH-01", Name = "Kapsons — Mall Road Ludhiana", City = "Ludhiana", ClickAndCollectEnabled = true, StockedBrandSlugs = "tommy-hilfiger" }
            ]);

        public Task<IReadOnlyList<BrandStorefrontDto>> GetPublishedBrandsAsync(string tenantKey = "kapson", CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<BrandStorefrontDto>>(
            [
                new() { Slug = "kapson", BrandName = "Kapson", IsDefaultFlagship = true },
                new() { Slug = "tommy-hilfiger", BrandName = "Tommy Hilfiger" },
                new() { Slug = "kapkids", BrandName = "KapKids" }
            ]);

        public Task<IReadOnlyList<CatalogProductDto>> SearchCatalogAsync(CatalogSearchRequest request, string tenantKey = "kapson", CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<CatalogProductDto>>([Shirt]);

        public Task<ProductDetailDto?> GetProductDetailAsync(string skuCode, string tenantKey = "kapson", CancellationToken ct = default)
        {
            CatalogProductDto? product = string.Equals(skuCode, Shirt.SkuCode, StringComparison.OrdinalIgnoreCase) ? Shirt
                : string.Equals(skuCode, Court.SkuCode, StringComparison.OrdinalIgnoreCase) ? Court
                : null;
            if (product is null) return Task.FromResult<ProductDetailDto?>(null);
            return Task.FromResult<ProductDetailDto?>(new ProductDetailDto
            {
                Product = product,
                StoreAvailability =
                [
                    new() { StoreCode = "STR-CHD-02", StoreName = "Kapsons — Elante Mall", OnHandQty = 13, IsDarkStoreEnabled = true },
                    new() { StoreCode = "STR-DEL-DS1", StoreName = "KAPSONS NOW Dark Store — South Delhi", OnHandQty = 13, IsDarkStoreEnabled = true }
                ]
            });
        }

        public Task<(StoreOrderSummaryDto? Order, string? Error)> CreateOrderAsync(CreateStoreOrderRequest request, string tenantKey = "kapson", CancellationToken ct = default)
        {
            OrdersPlaced++;
            LastRequest = request;
            return Task.FromResult<(StoreOrderSummaryDto? Order, string? Error)>((new StoreOrderSummaryDto
            {
                OrderNumber = "KPS-TEST-1",
                FulfillmentType = request.FulfillmentType,
                CustomerName = request.CustomerName
            }, null));
        }

        public Task<IReadOnlyList<StoreOrderSummaryDto>> GetOrdersForCustomerAsync(string emailOrCustomerId, string tenantKey = "kapson", CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<StoreOrderSummaryDto>>([]);

        public Task<IReadOnlyList<BrandStorefrontDto>> GetAllBrandsAsync(string tenantKey = "kapson", CancellationToken ct = default) => throw new NotImplementedException();
        public Task<BrandStorefrontDto?> GetBrandBySlugAsync(string? slug, string tenantKey = "kapson", CancellationToken ct = default) => throw new NotImplementedException();
        public Task<BrandStorefrontDto> SaveBrandAsync(BrandStorefrontDto dto, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<StoreLocationDto> SaveStoreAsync(StoreLocationDto dto, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<CatalogProductDto>> GetCatalogAsync(string? brandSlug = null, string? storeCode = null, string? search = null, string tenantKey = "kapson", CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<CareerOpeningSummaryDto>> GetPublishedCareersAsync(string tenantKey = "kapson", CancellationToken ct = default) => throw new NotImplementedException();
    }
}
