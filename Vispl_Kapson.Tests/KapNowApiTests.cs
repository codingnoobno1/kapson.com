using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Vispl_Kapson.Api.Controllers;
using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Contracts.Auth;
using Vispl_Kapson.Contracts.Storefront;
using Vispl_Kapson.Identity.Customer;
using Xunit;

namespace Vispl_Kapson.Tests;

public sealed class KapNowApiTests
{
    [Fact]
    public async Task PublicRoutes_ReturnHubStockAndPrice_ForTheCatalogSku()
    {
        var kap = new FakeKapNow();
        var api = Controller(kap, new FakeStorefront(), new FakeCustomers());

        var gate = Assert.IsType<OkObjectResult>(await api.KapNowServiceability("110048", CancellationToken.None));
        Assert.Equal("110048", Assert.IsType<KapNowServiceabilityDto>(gate.Value).Pincode);

        var hubs = Assert.IsType<OkObjectResult>(await api.KapNowHubs("110048", CancellationToken.None));
        var hubList = Assert.IsAssignableFrom<IReadOnlyList<KapNowHubDto>>(hubs.Value);
        Assert.Equal("STR-DEL-DS1", hubList[0].StoreCode);

        Assert.IsType<BadRequestObjectResult>(await api.KapNowHubStock("STR-DEL-DS1", null, CancellationToken.None));
        Assert.IsType<NotFoundResult>(await api.KapNowHubStock("STR-LDH-01", "PM-CRT-WHT-UK8", CancellationToken.None));

        var stock = Assert.IsType<OkObjectResult>(await api.KapNowHubStock("STR-DEL-DS1", "PM-CRT-WHT-UK8", CancellationToken.None));
        Assert.Equal(0, Assert.IsType<ProductStoreStockDto>(stock.Value).OnHandQty);

        var price = Assert.IsType<OkObjectResult>(await api.KapNowHubPrice("STR-DEL-DS1", "PM-CRT-WHT-UK8", CancellationToken.None));
        var quote = Assert.IsType<KapNowPriceDto>(price.Value);
        Assert.Equal("PM-CRT-WHT-UK8", quote.SkuCode);
        Assert.Equal(6999m, quote.SellingPrice);
    }

    [Fact]
    public async Task Orders_UseTheSignedInCustomer_AndRejectOtherFulfillment()
    {
        var kap = new FakeKapNow();
        var customers = new FakeCustomers();
        var anonymous = Controller(kap, new FakeStorefront(), customers);
        Assert.IsType<UnauthorizedResult>(await anonymous.PlaceKapNowOrder(Order("someone@else.com"), CancellationToken.None));

        var api = Controller(kap, new FakeStorefront(), customers, customers.Principal);
        Assert.IsType<BadRequestObjectResult>(await api.PlaceKapNowOrder(Order("someone@else.com", "Delivery"), CancellationToken.None));

        var placed = Assert.IsType<OkObjectResult>(await api.PlaceKapNowOrder(Order("someone@else.com"), CancellationToken.None));
        Assert.Equal("KPS-API-1", Assert.IsType<StoreOrderSummaryDto>(placed.Value).OrderNumber);
        Assert.Equal(customers.Profile.Id, kap.LastOrder!.CustomerId);
        Assert.Equal(customers.Profile.Email, kap.LastOrder.CustomerEmail);
        Assert.Equal("KapsonsNow", kap.LastOrder.FulfillmentType);

        var list = Assert.IsType<OkObjectResult>(await api.CustomerOrders(CancellationToken.None));
        Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<StoreOrderSummaryDto>>(list.Value));
        Assert.IsType<NotFoundResult>(await api.CustomerOrder("KPS-MISSING", CancellationToken.None));

        var me = Assert.IsType<OkObjectResult>(await api.UpdateCustomerMe(
            new UpdatePreferredStoreRequest { PreferredStoreCode = "STR-DEL-DS1" }, CancellationToken.None));
        Assert.Equal(customers.Profile.Id, Assert.IsType<CustomerProfileDto>(me.Value).Id);
        Assert.Equal("STR-DEL-DS1", customers.PreferredStore);
    }

    private static CreateStoreOrderRequest Order(string email, string fulfillment = "KapsonsNow") => new()
    {
        CustomerName = "Other Person",
        CustomerEmail = email,
        CustomerPhone = "+910000000000",
        FulfillmentType = fulfillment,
        PickupStoreCode = "STR-DEL-DS1",
        ShippingAddress = "14 Saket",
        City = "New Delhi",
        Pincode = "110048",
        Items = [new ShoppingBagItemDto { SkuCode = "PM-CRT-WHT-UK8", ProductName = "Sneaker", Quantity = 1, UnitPrice = 50m }]
    };

    private static StorefrontApiController Controller(FakeKapNow kap, FakeStorefront store, FakeCustomers customers, ClaimsPrincipal? user = null)
    {
        var http = new DefaultHttpContext { User = user ?? new ClaimsPrincipal(new ClaimsIdentity()) };
        return new StorefrontApiController(store, kap, customers)
        {
            ControllerContext = new ControllerContext { HttpContext = http }
        };
    }

    private sealed class FakeCustomers : ICustomerAuthService
    {
        public CustomerProfileDto Profile { get; } = new(
            "cust-1", "Asha Kapoor", "asha@example.com", "+919876543210", null, "Silver", 250, true, DateTimeOffset.UnixEpoch, null);

        public ClaimsPrincipal Principal => new(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, Profile.Id)], "CustomerBearer"));

        public string? PreferredStore { get; private set; }

        public Task<CustomerProfileDto?> GetProfileAsync(string customerId, CancellationToken ct = default) =>
            Task.FromResult<CustomerProfileDto?>(customerId == Profile.Id ? Profile : null);

        public Task UpdatePreferredStoreAsync(string customerId, string storeCode, CancellationToken ct = default)
        {
            PreferredStore = storeCode;
            return Task.CompletedTask;
        }

        public Task<(CustomerProfileDto? Profile, string? Error)> RegisterAsync(RegisterCustomerRequest request, CancellationToken ct = default) =>
            Task.FromResult<(CustomerProfileDto?, string?)>((null, null));

        public Task<(CustomerUser? User, string? Error)> ValidateCredentialsAsync(string identifier, string password, CancellationToken ct = default) =>
            Task.FromResult<(CustomerUser?, string?)>((null, null));

        public Task<CustomerTokenGrant> IssueTokenAsync(CustomerUser user, string? deviceId, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<int> GetCustomerCountAsync(CancellationToken ct = default) => Task.FromResult(1);
    }

    private sealed class FakeKapNow : IKapNowService
    {
        public CreateStoreOrderRequest? LastOrder { get; private set; }

        public Task<KapNowServiceabilityDto> GetServiceabilityAsync(string? pincode, DateTimeOffset? utcNow = null, string tenantKey = "kapson", CancellationToken ct = default) =>
            Task.FromResult(new KapNowServiceabilityDto
            {
                Pincode = pincode ?? string.Empty,
                Serviceable = true,
                WithinCutoff = true,
                Hubs = [Hub()]
            });

        public Task<IReadOnlyList<KapNowHubDto>> GetHubsAsync(string? pincode, DateTimeOffset? utcNow = null, string tenantKey = "kapson", CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<KapNowHubDto>>([Hub()]);

        public Task<ProductStoreStockDto?> GetHubStockAsync(string storeCode, string skuCode, string tenantKey = "kapson", CancellationToken ct = default) =>
            Task.FromResult<ProductStoreStockDto?>(storeCode == "STR-DEL-DS1"
                ? new ProductStoreStockDto { StoreCode = storeCode, OnHandQty = 0 }
                : null);

        public Task<KapNowPriceDto?> GetHubPriceAsync(string storeCode, string skuCode, string tenantKey = "kapson", CancellationToken ct = default) =>
            Task.FromResult<KapNowPriceDto?>(new KapNowPriceDto
            {
                SkuCode = skuCode,
                Mrp = 8499m,
                SellingPrice = 6999m,
                AvailableQty = 0,
                PriceSource = "FinSys MRP"
            });

        public Task<(StoreOrderSummaryDto? Order, string? Error)> PlaceOrderAsync(CreateStoreOrderRequest request, DateTimeOffset? utcNow = null, string tenantKey = "kapson", CancellationToken ct = default)
        {
            LastOrder = request;
            return Task.FromResult<(StoreOrderSummaryDto?, string?)>((new StoreOrderSummaryDto
            {
                OrderNumber = "KPS-API-1",
                FulfillmentType = request.FulfillmentType,
                CustomerEmail = request.CustomerEmail
            }, null));
        }

        public Task<IReadOnlyList<string>> GetHubLocationCodesAsync(string tenantKey = "kapson", CancellationToken ct = default) => throw new NotSupportedException();
        public Task<KapNowPincodeResult> CheckPincodeAsync(string? pincode, DateTimeOffset? utcNow = null, string tenantKey = "kapson", CancellationToken ct = default) => throw new NotSupportedException();
        public Task<KapNowHubHome> GetHubHomeAsync(KapNowPincodeResult service, string? brandSlug = null, string tenantKey = "kapson", CancellationToken ct = default) => throw new NotSupportedException();
        public Task<KapNowStorefrontDto> GetStorefrontAsync(string tenantKey = "kapson", CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<CatalogProductDto>> SearchCatalogAsync(CatalogSearchRequest request, string tenantKey = "kapson", CancellationToken ct = default) => throw new NotSupportedException();
        public Task<KapNowProductView?> GetProductAsync(string skuCode, KapNowPincodeResult? service, string tenantKey = "kapson", CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<StoreLocationDto>> GetPickupStoresAsync(string tenantKey = "kapson", CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<StoreOrderSummaryDto>> GetOrdersAsync(string emailOrCustomerId, string tenantKey = "kapson", CancellationToken ct = default) => throw new NotSupportedException();

        private static KapNowHubDto Hub() => new()
        {
            StoreCode = "STR-DEL-DS1",
            Name = "KAPSONS NOW Dark Store — South Delhi",
            AllowKapsonsNow = true,
            LocationType = "DarkStore",
            CutoffTime = "22:30"
        };
    }

    private sealed class FakeStorefront : IStorefrontManager
    {
        public Task<IReadOnlyList<StoreOrderSummaryDto>> GetOrdersForCustomerAsync(string emailOrCustomerId, string tenantKey = "kapson", CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<StoreOrderSummaryDto>>([new StoreOrderSummaryDto { OrderNumber = "KPS-API-1", CustomerEmail = "asha@example.com" }]);

        public Task<IReadOnlyList<BrandStorefrontDto>> GetPublishedBrandsAsync(string tenantKey = "kapson", CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<BrandStorefrontDto>> GetAllBrandsAsync(string tenantKey = "kapson", CancellationToken ct = default) => throw new NotSupportedException();
        public Task<BrandStorefrontDto?> GetBrandBySlugAsync(string? slug, string tenantKey = "kapson", CancellationToken ct = default) => throw new NotSupportedException();
        public Task<BrandStorefrontDto> SaveBrandAsync(BrandStorefrontDto dto, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<StoreLocationDto>> GetStoresAsync(string? searchOrPincode = null, double? lat = null, double? lng = null, bool activeOnly = true, string tenantKey = "kapson", CancellationToken ct = default) => throw new NotSupportedException();
        public Task<StoreLocationDto> SaveStoreAsync(StoreLocationDto dto, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<CatalogProductDto>> GetCatalogAsync(string? brandSlug = null, string? storeCode = null, string? search = null, string tenantKey = "kapson", CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<CatalogProductDto>> SearchCatalogAsync(CatalogSearchRequest request, string tenantKey = "kapson", CancellationToken ct = default) => throw new NotSupportedException();
        public Task<ProductDetailDto?> GetProductDetailAsync(string skuCode, string tenantKey = "kapson", CancellationToken ct = default) => throw new NotSupportedException();
        public Task<(StoreOrderSummaryDto? Order, string? Error)> CreateOrderAsync(CreateStoreOrderRequest request, string tenantKey = "kapson", CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<CareerOpeningSummaryDto>> GetPublishedCareersAsync(string tenantKey = "kapson", CancellationToken ct = default) => throw new NotSupportedException();
    }
}
