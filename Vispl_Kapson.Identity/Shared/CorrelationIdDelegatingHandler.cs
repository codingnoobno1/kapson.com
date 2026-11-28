using Microsoft.AspNetCore.Http;

namespace Vispl_Kapson.Identity.Shared;

/// <summary>
/// Attaches the current request's X-Correlation-ID (or generates a background ID)
/// to outbound server-to-server HTTP calls from Kapson to VISPL HRMS.
/// </summary>
public sealed class CorrelationIdDelegatingHandler(IHttpContextAccessor httpContextAccessor) : DelegatingHandler
{
    public const string HeaderName = "X-Correlation-ID";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!request.Headers.Contains(HeaderName))
        {
            var id = httpContextAccessor.HttpContext?.TraceIdentifier;
            if (string.IsNullOrWhiteSpace(id))
            {
                id = $"kps-s2s-{Guid.NewGuid().ToString("N")[..12]}";
            }

            request.Headers.TryAddWithoutValidation(HeaderName, id);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
