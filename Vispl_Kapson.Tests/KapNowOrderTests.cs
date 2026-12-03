using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Vispl_Kapson.Contracts.Caching;
using Vispl_Kapson.Contracts.Storefront;
using Vispl_Kapson.DL.Caching;
using Vispl_Kapson.DL.Enterprise;
using Vispl_Kapson.DL.Storefront;
using Xunit;

namespace Vispl_Kapson.Tests;

public sealed class KapNowOrderTests
{
    [Fact]
    public async Task KapsonsNowOrder_KeepsHubPrice_AndRejectsCatalogSkuWithNoLot()
    {
        await using var erp = await CreateErpAsync();
        await using var store = await CreateStoreAsync();
        var repo = new StorefrontRepository(store, new NoCache(), new InMemoryStockHoldStore(), new StorefrontAdminRepository(erp));

        var noHub = Order("KapsonsNow", unitPrice: 50m);
        noHub.PickupStoreCode = null;
        var missingHub = await repo.CreateOrderAsync(noHub);
        Assert.Null(missingHub.Order);
        Assert.Contains("hub", missingHub.Error, StringComparison.OrdinalIgnoreCase);

        var blocked = await repo.CreateOrderAsync(Order("KapsonsNow", unitPrice: 50m));
        Assert.Null(blocked.Order);
        Assert.Contains("Insufficient stock", blocked.Error);

        erp.FinSysStockLots.Add(new FinSysStockLotEntity
        {
            TenantKey = "kapson",
            LotCode = "LOT-CAT-PM",
            PurchaseBillNo = "PM-CAT-1",
            BillDate = DateOnly.FromDateTime(DateTime.UtcNow),
            LocationCode = "STR-DEL-DS1",
            SkuCode = "PM-CRT-WHT-UK8",
            StyleCode = "KPS-PM-401",
            BrandCode = "PM-DE",
            ReceivedQty = 4,
            OnHandQty = 4,
            ReservedQty = 0,
            CostRate = 4100m,
            Mrp = 8499m,
            SellingPrice = 6999m,
            Status = "Open",
            CreatedUtc = DateTimeOffset.UtcNow
        });
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5.5));
        erp.OnlinePriceRules.Add(new OnlinePriceRuleEntity
        {
            TenantKey = "kapson",
            SkuCode = "PM-CRT-WHT-UK8",
            LocationCode = "STR-DEL-DS1",
            OnlineSellingPrice = 1000m,
            EffectiveFrom = today.AddDays(-1),
            EffectiveTo = today.AddDays(10),
            IsActive = true,
            UpdatedUtc = DateTimeOffset.UtcNow
        });
        await erp.SaveChangesAsync();

        var placed = await repo.CreateOrderAsync(Order("KapsonsNow", unitPrice: 50m));
        Assert.NotNull(placed.Order);
        Assert.Equal("KapsonsNow", placed.Order!.FulfillmentType);
        Assert.Equal("Confirmed", placed.Order.Status);
        Assert.Equal("STR-DEL-DS1", placed.Order.PickupStoreCode);
        Assert.Equal(1000m, placed.Order.Subtotal);
        Assert.Equal(199m, placed.Order.ShippingFee);
        Assert.Equal(1199m, placed.Order.TotalAmount);
        Assert.Equal(1000m, Assert.Single(placed.Order.Items).UnitPrice);
        Assert.NotEqual(7499m, placed.Order.Items[0].UnitPrice);

        var website = await repo.CreateOrderAsync(Order("Delivery", unitPrice: 50m));
        Assert.NotNull(website.Order);
        Assert.Equal(6999m, Assert.Single(website.Order!.Items).UnitPrice);
    }

    [Fact]
    public async Task HubQty_UsesFifoForTheCatalogSkuOnly()
    {
        await using var erp = await CreateErpAsync();
        var admin = new StorefrontAdminRepository(erp);

        Assert.Equal(0, await admin.GetComputedOnlineQtyAsync("STR-DEL-DS1", "PM-CRT-WHT-UK8"));
        Assert.Equal(7, await admin.GetComputedOnlineQtyAsync("STR-DEL-DS1", "KPS-PM-10005-BLK-UK8"));

        var (selling, _, source) = await admin.TryResolveHubPriceAsync("STR-DEL-DS1", "PM-CRT-WHT-UK8");
        Assert.Null(selling);
        Assert.Null(source);

        var finsys = await admin.TryResolveHubPriceAsync("STR-DEL-DS1", "KPS-PM-10005-BLK-UK8");
        Assert.Equal(7499m, finsys.SellingPrice);
        Assert.Equal("Store Override (KAPSONS NOW)", finsys.PriceSource);
    }

    private static CreateStoreOrderRequest Order(string fulfillment, decimal unitPrice) => new()
    {
        CustomerName = "Asha Kapoor",
        CustomerEmail = "asha@example.com",
        CustomerPhone = "+919876543210",
        FulfillmentType = fulfillment,
        PickupStoreCode = "STR-DEL-DS1",
        ShippingAddress = "14 Saket",
        City = "New Delhi",
        Pincode = "110048",
        Items =
        [
            new ShoppingBagItemDto
            {
                SkuCode = "PM-CRT-WHT-UK8",
                ProductName = "Smash V2 Leather Court Sneaker",
                Quantity = 1,
                UnitPrice = unitPrice,
                Mrp = 8499m
            }
        ]
    };

    private static async Task<ErpDbContext> CreateErpAsync()
    {
        var opts = new DbContextOptionsBuilder<ErpDbContext>()
            .UseInMemoryDatabase($"kapnow-order-erp-{Guid.NewGuid():N}")
            .Options;
        var db = new ErpDbContext(opts);
        await new ErpSeeder(db, NullLogger<ErpSeeder>.Instance).InitializeAsync();
        return db;
    }

    private static async Task<StorefrontDbContext> CreateStoreAsync()
    {
        var opts = new DbContextOptionsBuilder<StorefrontDbContext>()
            .UseInMemoryDatabase($"kapnow-order-store-{Guid.NewGuid():N}")
            .Options;
        var db = new StorefrontDbContext(opts);
        await db.Database.EnsureCreatedAsync();
        db.StoreLocations.Add(new StoreLocationEntity
        {
            TenantKey = "kapson",
            StoreCode = "STR-DEL-DS1",
            Name = "KAPSONS NOW Dark Store — South Delhi",
            City = "New Delhi",
            State = "Delhi",
            Pincode = "110017",
            Address = "Saket Express Hub, New Delhi",
            IsDarkStoreEnabled = true,
            ClickAndCollectEnabled = false,
            IsActive = true,
            UpdatedUtc = DateTimeOffset.UtcNow
        });
        db.CatalogProducts.Add(new CatalogProductEntity
        {
            TenantKey = "kapson",
            StyleCode = "KPS-PM-401",
            SkuCode = "PM-CRT-WHT-UK8",
            ProductName = "Smash V2 Leather Court Sneaker",
            BrandSlug = "puma",
            BrandName = "Puma",
            SellingPrice = 6999m,
            Mrp = 8499m,
            GlobalAvailableQty = 55,
            IsPublished = true
        });
        await db.SaveChangesAsync();
        return db;
    }

    private sealed class NoCache : IAppCache
    {
        public string ProviderName => "test";
        public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) => Task.FromResult<T?>(default);
        public Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RemoveAsync(string key, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
