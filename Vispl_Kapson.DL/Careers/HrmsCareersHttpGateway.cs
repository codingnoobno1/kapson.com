using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Vispl_Kapson.Contracts.Careers;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.DL.Careers;

/// <summary>
/// Typed server-side BFF gateway calling VISPL HRMS /api/public/v1/openings* over HTTPS.
/// </summary>
public sealed class HrmsCareersHttpGateway(
    HttpClient httpClient,
    ILogger<HrmsCareersHttpGateway> logger) : IHrmsCareersGateway
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<PublicCareerOpeningSummaryDto>> GetPublishedOpeningsAsync(
        string tenantKey,
        CancellationToken ct = default)
    {
        var url = $"api/public/v1/openings?tenant={Uri.EscapeDataString(tenantKey)}";
        using var response = await httpClient.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        var items = await response.Content.ReadFromJsonAsync<List<PublicCareerOpeningSummaryDto>>(Json, ct);
        return items ?? [];
    }

    public async Task<PublicCareerOpeningDetailDto?> GetOpeningDetailAsync(
        string tenantKey,
        string slug,
        CancellationToken ct = default)
    {
        var url = $"api/public/v1/openings/{Uri.EscapeDataString(slug)}?tenant={Uri.EscapeDataString(tenantKey)}";
        using var response = await httpClient.GetAsync(url, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        var wire = await response.Content.ReadFromJsonAsync<HrmsPublicOpeningWire>(Json, ct);
        if (wire is null)
        {
            return null;
        }

        return new PublicCareerOpeningDetailDto(
            wire.Id,
            wire.Slug,
            wire.Title,
            wire.Department,
            wire.Location,
            wire.EmploymentType,
            wire.WorkMode,
            wire.Experience,
            wire.Summary,
            wire.Responsibilities ?? [],
            wire.Requirements ?? [],
            wire.SalaryRange,
            wire.ExpiresOn,
            wire.RequiredDocuments ?? [],
            wire.ScreeningQuestions ?? [],
            IsLiveHrms: true);
    }

    public async Task<CareerApplicationResultDto> SubmitApplicationAsync(
        string tenantKey,
        string slug,
        CareerApplicationSubmitRequest request,
        IReadOnlyList<CareerApplicationUploadFile> files,
        CancellationToken ct = default)
    {
        var url = $"api/public/v1/openings/{Uri.EscapeDataString(slug)}/apply?tenant={Uri.EscapeDataString(tenantKey)}";

        using var multipart = new MultipartFormDataContent();
        var payloadJson = JsonSerializer.Serialize(request, Json);
        multipart.Add(new StringContent(payloadJson, Encoding.UTF8, "application/json"), "payload");

        foreach (var file in files)
        {
            var streamContent = new StreamContent(file.Content);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(
                string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);
            multipart.Add(streamContent, file.CategoryCode, file.FileName);
        }

        using var response = await httpClient.PostAsync(url, multipart, ct);

        if (response.IsSuccessStatusCode)
        {
            var ok = await response.Content.ReadFromJsonAsync<HrmsSubmitResultWire>(Json, ct);
            if (ok is null)
            {
                return CareerApplicationResultDto.Fail("EMPTY_RESPONSE", "The recruitment service returned an empty confirmation.");
            }

            return new CareerApplicationResultDto(
                Succeeded: true,
                ApplicationId: ok.ApplicationId,
                Reference: ok.Reference,
                Stage: ok.Stage,
                AppliedUtc: ok.AppliedUtc,
                WasUpdate: ok.WasUpdate,
                ErrorCode: null,
                ErrorMessage: null);
        }

        var (code, message) = await ReadProblemAsync(response, ct);
        logger.LogWarning("HRMS public apply for '{Slug}' returned {StatusCode}: {Code} - {Message}",
            slug, (int)response.StatusCode, code, message);
        return CareerApplicationResultDto.Fail(code, message);
    }

    private static async Task<(string Code, string Message)> ReadProblemAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            if (!string.IsNullOrWhiteSpace(body))
            {
                using var doc = JsonDocument.Parse(body);
                var root = doc.RootElement;
                var code = root.TryGetProperty("code", out var c) && c.ValueKind == JsonValueKind.String
                    ? c.GetString() ?? $"HTTP_{(int)response.StatusCode}"
                    : $"HTTP_{(int)response.StatusCode}";

                // ValidationProblemDetails returns "errors": { "Field": ["msg"] }
                if (root.TryGetProperty("errors", out var errs) && errs.ValueKind == JsonValueKind.Object)
                {
                    var messages = new List<string>();
                    foreach (var prop in errs.EnumerateObject())
                    {
                        if (prop.Value.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var item in prop.Value.EnumerateArray())
                            {
                                if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
                                    messages.Add(item.GetString()!);
                            }
                        }
                    }
                    if (messages.Count > 0)
                        return (code, string.Join(" ", messages));
                }

                if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(detail.GetString()))
                    return (code, detail.GetString()!);

                if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(title.GetString()))
                    return (code, title.GetString()!);
            }
        }
        catch (JsonException)
        {
            // Non-JSON error body; fall through to friendly message.
        }

        return response.StatusCode == HttpStatusCode.NotFound
            ? ("OPENING_NOT_FOUND", "This opening is no longer accepting applications.")
            : ($"HTTP_{(int)response.StatusCode}", "We could not submit your application right now. Please check your details and try again.");
    }

    private sealed record HrmsPublicOpeningWire(
        long Id,
        string Slug,
        string Title,
        string Department,
        string Location,
        string EmploymentType,
        string WorkMode,
        string Experience,
        string Summary,
        IReadOnlyList<string>? Responsibilities,
        IReadOnlyList<string>? Requirements,
        string? SalaryRange,
        DateOnly? ExpiresOn,
        IReadOnlyList<CareerRequiredDocumentDto>? RequiredDocuments,
        IReadOnlyList<CareerScreeningQuestionDto>? ScreeningQuestions);

    private sealed record HrmsSubmitResultWire(
        long ApplicationId,
        string Reference,
        string Stage,
        DateTimeOffset AppliedUtc,
        bool WasUpdate);
}
