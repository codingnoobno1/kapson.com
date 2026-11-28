using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Contracts.Finance;
using Vispl_Kapson.Identity.Enterprise;

namespace Vispl_Kapson.Api.Controllers;

/// <summary>
/// Validates RS256 Enterprise M2M Bearer JWT and required scope in the MVC Authorization stage
/// BEFORE model binding so unauthenticated callers never leak 400 schema validation details.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class RequireFinSysM2mScopeAttribute(params string[] allowedScopes) : Attribute, IAsyncAuthorizationFilter
{
    public const string VerifiedItemKey = "__FinSysM2mVerified";

    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var oidc = context.HttpContext.RequestServices.GetService<IEnterpriseOidcService>();
        if (oidc is null)
        {
            return Task.CompletedTask;
        }

        var authHeader = context.HttpContext.Request.Headers.Authorization.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            context.Result = new ObjectResult(new { error = "missing_bearer_token" }) { StatusCode = StatusCodes.Status401Unauthorized };
            return Task.CompletedTask;
        }

        var token = authHeader["Bearer ".Length..].Trim();
        var issuer = oidc.ResolveIssuer(context.HttpContext.Request);
        var principal = oidc.ValidateBearerAccessToken(token, issuer);
        if (principal is null || !principal.HasClaim("auth_zone", "enterprise_service"))
        {
            context.Result = new ObjectResult(new { error = "invalid_service_token" }) { StatusCode = StatusCodes.Status401Unauthorized };
            return Task.CompletedTask;
        }

        var tokenScopes = principal.FindAll("scp").Select(c => c.Value)
            .Concat((principal.FindFirst("scope")?.Value ?? string.Empty)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!allowedScopes.Any(s => tokenScopes.Contains(s)))
        {
            context.Result = new ObjectResult(new { error = "insufficient_scope", required = allowedScopes }) { StatusCode = StatusCodes.Status403Forbidden };
            return Task.CompletedTask;
        }

        context.HttpContext.Items[VerifiedItemKey] = true;
        return Task.CompletedTask;
    }
}

/// <summary>
/// VISPL FinSys RS256 M2M Accounting Journal Receiver &amp; Reconciliation API.
/// Accepts balanced double-entry journals from VISPL HRMS and Retail Core,
/// enforces SQL idempotency, and returns deterministic voucher receipts.
/// </summary>
[ApiController]
[Route("api/finsys/v1")]
[AllowAnonymous]
public sealed class FinSysJournalController(IFinSysJournalManager journalManager) : ControllerBase
{
    [HttpPost("journals")]
    [RequireFinSysM2mScope("finsys.journals.write")]
    [ProducesResponseType(typeof(JournalSubmissionReceipt), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(JournalSubmissionReceipt), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SubmitJournal(
        [FromBody] JournalBatchEnvelope envelope,
        CancellationToken ct = default)
    {
        var receipt = await journalManager.IngestAsync(envelope, ct);
        if (string.Equals(receipt.Status, "ValidationFailed", StringComparison.OrdinalIgnoreCase))
        {
            return UnprocessableEntity(receipt);
        }

        return Ok(receipt);
    }

    [HttpGet("journals/status")]
    [RequireFinSysM2mScope("finsys.reconciliation.read", "finsys.journals.write")]
    [ProducesResponseType(typeof(JournalSubmissionReceipt), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetJournalStatus(
        [FromQuery] string idempotencyKey,
        [FromQuery] string tenant = "kapson",
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return BadRequest(new { error = "idempotencyKey is required." });
        }

        var receipt = await journalManager.GetReceiptAsync(tenant, idempotencyKey, ct);
        return receipt is null ? NotFound(new { error = "not_found" }) : Ok(receipt);
    }

    [HttpGet("reconciliation/summary")]
    [RequireFinSysM2mScope("finsys.reconciliation.read")]
    [ProducesResponseType(typeof(FinSysReconciliationSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetReconciliationSummary(
        [FromQuery] string tenant = "kapson",
        [FromQuery] string? source = null,
        [FromQuery] string? fy = "FY2026-27",
        [FromQuery] int take = 25,
        CancellationToken ct = default)
    {
        var normalizedSource = string.IsNullOrWhiteSpace(source) ||
                               string.Equals(source.Trim(), "ALL", StringComparison.OrdinalIgnoreCase)
            ? null
            : source.Trim();
        var summary = await journalManager.GetReconciliationSummaryAsync(tenant, normalizedSource, fy, take, ct);
        return Ok(summary);
    }
}
