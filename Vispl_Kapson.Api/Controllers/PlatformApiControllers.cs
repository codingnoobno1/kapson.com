using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Vispl_Kapson.Contracts.Auth;
using Vispl_Kapson.Contracts.Storefront;
using Vispl_Kapson.Contracts.Platform;
using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Identity.Customer;
using Vispl_Kapson.Identity.Enterprise;
using Vispl_Kapson.Identity.Shared;

namespace Vispl_Kapson.Api.Controllers;

public sealed class PlatformApiAssemblyMarker;

public sealed record EnterpriseTokenRequest(string UserName, string Password, string? DeviceId, string? AppHead, string? AppVersion);
public sealed record RefreshTokenRequest(string RefreshToken, string? DeviceId);

[ApiController]
[Route("api/mobile/v1/auth")]
public sealed class EnterpriseMobileAuthController(IEnterpriseTokenService tokens) : ControllerBase
{
    [HttpPost("token")]
    [AllowAnonymous]
    public async Task<IActionResult> Issue([FromBody] EnterpriseTokenRequest request, CancellationToken ct)
    {
        var result = await tokens.IssueAsync(request.UserName, request.Password, request.DeviceId, request.AppHead, request.AppVersion, ct);
        if (result.Succeeded) return Ok(result.Grant);

        return result.Failure switch
        {
            EnterpriseTokenFailure.TenantMobileApiDisabled => StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { code = "MOBILE_API_DISABLED_IN_DB", message = "Mobile API is disabled for this client in database settings." }),
            EnterpriseTokenFailure.MobileAccessNotGranted => StatusCode(StatusCodes.Status403Forbidden,
                new { code = "MOBILE_ACCESS_NOT_GRANTED", message = "This enterprise account does not have mobile access enabled." }),
            EnterpriseTokenFailure.NotAllowedPortal => StatusCode(StatusCodes.Status403Forbidden,
                new { code = "PORTAL_NOT_ALLOWED", message = "Platform admin accounts must sign in via the web console." }),
            EnterpriseTokenFailure.LockedOut => StatusCode(StatusCodes.Status423Locked,
                new { code = "LOCKED_OUT", message = "Account temporarily locked due to repeated failed attempts." }),
            _ => Unauthorized(new { code = "INVALID_CREDENTIALS", message = "Invalid credentials or inactive account." })
        };
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken ct)
    {
        var result = await tokens.RefreshAsync(request.RefreshToken, request.DeviceId, ct);
        return result.Succeeded ? Ok(result.Grant) : Unauthorized(new { code = result.Failure.ToString() });
    }

    [HttpGet("me")]
    [Authorize(AuthenticationSchemes = PlatformAuthSchemes.EnterpriseBearer)]
    public IActionResult Me() => Ok(new
    {
        userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
        userName = User.Identity?.Name,
        displayName = User.FindFirst("display_name")?.Value,
        portal = User.FindFirst("account_portal")?.Value,
        tenantKey = User.FindFirst("tenant_key")?.Value,
        allowedStores = User.FindFirst("allowed_stores")?.Value,
        allowedBrands = User.FindFirst("allowed_brands")?.Value,
        permissions = User.FindAll("permission").Select(c => c.Value).ToArray()
    });
}

[ApiController]
[Route("api/store/v1")]
public sealed class StorefrontApiController(
    IStorefrontManager storefront,
    IKapNowService kapNow,
    ICustomerAuthService customerAuth) : ControllerBase
{
    [HttpGet("brands")]
    [AllowAnonymous]
    public async Task<IActionResult> Brands(CancellationToken ct) =>
        Ok(await storefront.GetPublishedBrandsAsync("kapson", ct));

    [HttpGet("stores/nearby")]
    [AllowAnonymous]
    public async Task<IActionResult> NearbyStores([FromQuery] string? q, [FromQuery] double? lat, [FromQuery] double? lng, CancellationToken ct) =>
        Ok(await storefront.GetStoresAsync(q, lat, lng, activeOnly: true, "kapson", ct));

    [HttpGet("catalog")]
    [AllowAnonymous]
    public async Task<IActionResult> Catalog(
        [FromQuery] string? brand,
        [FromQuery] string? store,
        [FromQuery] string? q,
        [FromQuery] string? ownership,
        [FromQuery] string? gender,
        [FromQuery] string? category,
        [FromQuery] string? sort,
        CancellationToken ct) =>
        Ok(await storefront.SearchCatalogAsync(new Contracts.Storefront.CatalogSearchRequest
        {
            BrandSlug = brand,
            StoreCode = store,
            Query = q,
            OwnershipType = ownership,
            Gender = gender,
            Category = category,
            SortBy = sort ?? "featured"
        }, "kapson", ct));

    [HttpGet("products/{sku}")]
    [AllowAnonymous]
    public async Task<IActionResult> ProductDetail(string sku, CancellationToken ct)
    {
        var detail = await storefront.GetProductDetailAsync(sku, "kapson", ct);
        return detail is null ? NotFound() : Ok(detail);
    }

    [HttpPost("mobile/auth/register")]
    [AllowAnonymous]
    public async Task<IActionResult> RegisterCustomer([FromBody] RegisterCustomerRequest request, CancellationToken ct)
    {
        var (profile, error) = await customerAuth.RegisterAsync(request, ct);
        if (profile is null) return BadRequest(new { code = "REGISTER_FAILED", message = error });
        return Ok(profile);
    }

    [HttpPost("mobile/auth/token")]
    [AllowAnonymous]
    public async Task<IActionResult> IssueCustomerToken([FromBody] CustomerLoginRequest request, CancellationToken ct)
    {
        var (user, error) = await customerAuth.ValidateCredentialsAsync(request.Identifier, request.Password, ct);
        if (user is null) return Unauthorized(new { code = "INVALID_CREDENTIALS", message = error });
        return Ok(await customerAuth.IssueTokenAsync(user, request.DeviceId, ct));
    }

    [HttpGet("mobile/me")]
    [Authorize(AuthenticationSchemes = PlatformAuthSchemes.CustomerBearer)]
    public async Task<IActionResult> CustomerMe(CancellationToken ct)
    {
        var id = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(id)) return Unauthorized();
        var profile = await customerAuth.GetProfileAsync(id, ct);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpPatch("mobile/me")]
    [Authorize(AuthenticationSchemes = PlatformAuthSchemes.CustomerBearer)]
    public async Task<IActionResult> UpdateCustomerMe([FromBody] UpdatePreferredStoreRequest request, CancellationToken ct)
    {
        var id = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(id)) return Unauthorized();
        if (request is null || string.IsNullOrWhiteSpace(request.PreferredStoreCode))
            return BadRequest(new { code = "PREFERRED_STORE_REQUIRED", message = "Choose a preferred store." });

        await customerAuth.UpdatePreferredStoreAsync(id, request.PreferredStoreCode, ct);
        var profile = await customerAuth.GetProfileAsync(id, ct);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpGet("kapsons-now/serviceability")]
    [AllowAnonymous]
    public async Task<IActionResult> KapNowServiceability([FromQuery] string? pincode, CancellationToken ct) =>
        Ok(await kapNow.GetServiceabilityAsync(pincode, ct: ct));

    [HttpGet("kapsons-now/hubs")]
    [AllowAnonymous]
    public async Task<IActionResult> KapNowHubs([FromQuery] string? pincode, CancellationToken ct) =>
        Ok(await kapNow.GetHubsAsync(pincode, ct: ct));

    [HttpGet("kapsons-now/hubs/{storeCode}/stock")]
    [AllowAnonymous]
    public async Task<IActionResult> KapNowHubStock(string storeCode, [FromQuery] string? sku, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(sku))
            return BadRequest(new { code = "SKU_REQUIRED", message = "Pass the catalog sku." });
        var stock = await kapNow.GetHubStockAsync(storeCode, sku, ct: ct);
        return stock is null ? NotFound() : Ok(stock);
    }

    [HttpGet("kapsons-now/hubs/{storeCode}/price")]
    [AllowAnonymous]
    public async Task<IActionResult> KapNowHubPrice(string storeCode, [FromQuery] string? sku, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(sku))
            return BadRequest(new { code = "SKU_REQUIRED", message = "Pass the catalog sku." });
        var price = await kapNow.GetHubPriceAsync(storeCode, sku, ct: ct);
        return price is null ? NotFound() : Ok(price);
    }

    [HttpPost("mobile/orders")]
    [Authorize(AuthenticationSchemes = PlatformAuthSchemes.CustomerBearer)]
    public async Task<IActionResult> PlaceKapNowOrder([FromBody] Contracts.Storefront.CreateStoreOrderRequest request, CancellationToken ct)
    {
        var profile = await CurrentCustomerAsync(ct);
        if (profile is null) return Unauthorized();
        if (request is null) return BadRequest(new { code = "ORDER_REQUIRED", message = "Send the order." });

        var mode = request.FulfillmentType?.Trim() ?? string.Empty;
        if (!mode.Equals("KapsonsNow", StringComparison.OrdinalIgnoreCase) &&
            !mode.Equals("StorePickup", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { code = "FULFILLMENT_NOT_SUPPORTED", message = "Use KapsonsNow or StorePickup on this route." });
        }

        request.CustomerId = profile.Id;
        request.CustomerName = profile.FullName;
        request.CustomerEmail = profile.Email;
        request.CustomerPhone = profile.PhoneNumber;

        var (order, error) = await kapNow.PlaceOrderAsync(request, ct: ct);
        return order is null
            ? BadRequest(new { code = "ORDER_FAILED", message = error ?? "The order could not be placed." })
            : Ok(order);
    }

    [HttpGet("mobile/orders")]
    [Authorize(AuthenticationSchemes = PlatformAuthSchemes.CustomerBearer)]
    public async Task<IActionResult> CustomerOrders(CancellationToken ct)
    {
        var profile = await CurrentCustomerAsync(ct);
        if (profile is null) return Unauthorized();
        return Ok(await CustomerOrdersAsync(profile, ct));
    }

    [HttpGet("mobile/orders/{orderNumber}")]
    [Authorize(AuthenticationSchemes = PlatformAuthSchemes.CustomerBearer)]
    public async Task<IActionResult> CustomerOrder(string orderNumber, CancellationToken ct)
    {
        var profile = await CurrentCustomerAsync(ct);
        if (profile is null) return Unauthorized();
        var order = (await CustomerOrdersAsync(profile, ct))
            .FirstOrDefault(o => string.Equals(o.OrderNumber, orderNumber, StringComparison.OrdinalIgnoreCase));
        return order is null ? NotFound() : Ok(order);
    }

    private async Task<CustomerProfileDto?> CurrentCustomerAsync(CancellationToken ct)
    {
        var id = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return string.IsNullOrWhiteSpace(id) ? null : await customerAuth.GetProfileAsync(id, ct);
    }

    private async Task<IReadOnlyList<Contracts.Storefront.StoreOrderSummaryDto>> CustomerOrdersAsync(CustomerProfileDto profile, CancellationToken ct)
    {
        var byEmail = await storefront.GetOrdersForCustomerAsync(profile.Email, "kapson", ct);
        var byId = await storefront.GetOrdersForCustomerAsync(profile.Id, "kapson", ct);
        return byEmail.Concat(byId)
            .GroupBy(o => o.OrderNumber, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderByDescending(o => o.CreatedUtc)
            .Take(20)
            .ToList();
    }
}

[ApiController]
[Route("api/platform/v1")]
public sealed class PlatformDiscoveryController(
    IEnterpriseAccessAccountService accessService,
    IOptions<PortalRoutingOptions> routing) : ControllerBase
{
    [HttpGet("discovery")]
    [AllowAnonymous]
    public async Task<IActionResult> Discovery(CancellationToken ct)
    {
        var policy = await accessService.GetTenantPolicyAsync("kapson", ct);
        return Ok(new
        {
            platform = "Kapson Unified Retail Platform",
            storefrontBaseUrl = routing.Value.StorefrontBaseUrl,
            managementEntry = policy?.ManagementDomain is not null
                ? $"https://{policy.ManagementDomain}"
                : routing.Value.ManagementBasePath,
            mobileApi = new
            {
                customerEnabled = policy?.CustomerMobileApiEnabled ?? false,
                enterpriseEnabled = policy?.EnterpriseMobileApiEnabled ?? false,
                posEnabled = policy?.PosApiEnabled ?? false,
                minimumVersion = policy?.MinimumMobileAppVersion ?? "0.1.0"
            }
        });
    }
}

