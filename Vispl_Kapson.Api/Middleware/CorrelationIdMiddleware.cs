using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Vispl_Kapson.Api.Middleware;

/// <summary>
/// Propagates or generates a safe X-Correlation-ID header on every HTTP request/response
/// across Storefront, /kapmanage, OIDC IdP, and VISPL FinSys APIs, binding it to
/// HttpContext.TraceIdentifier and structured logging scopes.
/// </summary>
public sealed class CorrelationIdMiddleware(
    RequestDelegate next,
    ILogger<CorrelationIdMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-ID";

    public static string ResolveSafeCorrelationId(string? supplied)
    {
        if (!string.IsNullOrWhiteSpace(supplied))
        {
            var trimmed = supplied.Trim();
            if (trimmed.Length <= 100 &&
                trimmed.All(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' or '.'))
            {
                return trimmed;
            }
        }

        return $"kps-{Guid.NewGuid().ToString("N")[..12]}";
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveSafeCorrelationId(context.Request.Headers[HeaderName].FirstOrDefault());
        context.TraceIdentifier = correlationId;
        context.Response.Headers[HeaderName] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using var _ = logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = correlationId
        });

        await next(context);
    }
}
