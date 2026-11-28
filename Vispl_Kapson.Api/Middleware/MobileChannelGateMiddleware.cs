using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Vispl_Kapson.Identity.Enterprise;

namespace Vispl_Kapson.Api.Middleware;

/// <summary>
/// DB-driven Mobile App API Gate:
/// Every call to /api/mobile/v1/* (Enterprise/POS apps) or /api/store/v1/mobile/* (Customer shopping app)
/// is checked against TenantChannelPolicies in KapsonEnterpriseAuthDb.
/// Turning the switch off in /kapmanage/admin/tenants immediately blocks mobile traffic with 503.
/// </summary>
public sealed class MobileChannelGateMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, EnterpriseIdentityDbContext identityDb)
    {
        var path = context.Request.Path;
        var isEnterpriseMobile = path.StartsWithSegments("/api/mobile/v1");
        var isCustomerMobile = path.StartsWithSegments("/api/store/v1/mobile");

        if (!isEnterpriseMobile && !isCustomerMobile)
        {
            await next(context);
            return;
        }

        var tenantKey = context.Request.Headers["X-Tenant-Key"].FirstOrDefault()?.Trim().ToLowerInvariant()
            ?? context.User.FindFirst("tenant_key")?.Value
            ?? "kapson";

        var policy = await identityDb.TenantChannelPolicies.AsNoTracking()
            .SingleOrDefaultAsync(t => t.TenantKey == tenantKey);

        if (policy is null || !policy.IsActive)
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsJsonAsync(new
            {
                code = "TENANT_INACTIVE",
                message = "Mobile API channel is unavailable for this tenant."
            });
            return;
        }

        if (isEnterpriseMobile && !policy.EnterpriseMobileApiEnabled)
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsJsonAsync(new
            {
                code = "ENTERPRISE_MOBILE_API_DISABLED",
                message = "Enterprise Mobile API access is currently disabled in platform configuration."
            });
            return;
        }

        if (isCustomerMobile && !policy.CustomerMobileApiEnabled)
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsJsonAsync(new
            {
                code = "CUSTOMER_MOBILE_API_DISABLED",
                message = "Customer Mobile App API is currently disabled in platform configuration."
            });
            return;
        }

        await next(context);
    }
}

