using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Contracts.Caching;
using Vispl_Kapson.Contracts.Careers;
using Vispl_Kapson.Contracts.Platform;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.BM.Careers;

/// <summary>
/// Orchestrates native kapson.com careers discovery, job details, and application submission
/// against VISPL HRMS (/api/public/v1/*) while maintaining strict blast-radius isolation:
/// if HRMS is offline, /careers serves cached/fallback openings without failing checkout or storefront.
/// </summary>
public sealed class CareersManager(
    IHrmsCareersGateway hrmsGateway,
    IStorefrontRepository storefrontRepository,
    IAppCache appCache,
    IOptions<CareersIntegrationOptions> options,
    IOptions<PortalRoutingOptions> routingOptions,
    ILogger<CareersManager> logger) : ICareersManager
{
    public string GetOnboardingTrackingUrl() =>
        options.Value.ResolveOnboardingUrl(routingOptions.Value.HrmsCareersUrl);

    public async Task<CareersFeedResultDto> GetCareersFeedAsync(CancellationToken ct = default)
    {
        var cfg = options.Value;
        var tenant = NormalizeTenant(cfg.TenantKey);
        var trackingUrl = GetOnboardingTrackingUrl();

        if (!cfg.UseLiveHrmsApi)
        {
            var fallback = await GetFallbackOpeningsAsync(tenant, ct);
            return new CareersFeedResultDto(
                Openings: fallback,
                IsLiveHrms: false,
                SourceLabel: "Storefront Snapshot",
                StatusNotice: "Showing cached Kapson openings (live HRMS feed disabled by configuration).",
                OnboardingTrackingUrl: trackingUrl);
        }

        var cacheKey = $"careers:openings:{tenant}";
        var staleKey = $"careers:openings:stale:{tenant}";
        var cached = await appCache.GetAsync<List<PublicCareerOpeningSummaryDto>>(cacheKey, ct);
        if (cached is not null)
        {
            return new CareersFeedResultDto(
                Openings: cached,
                IsLiveHrms: true,
                SourceLabel: "Live VISPL HRMS",
                StatusNotice: null,
                OnboardingTrackingUrl: trackingUrl);
        }

        try
        {
            var live = await hrmsGateway.GetPublishedOpeningsAsync(tenant, ct);
            var materialized = live.ToList();
            var ttl = TimeSpan.FromMinutes(Math.Clamp(cfg.CacheMinutes, 1, 30));
            await appCache.SetAsync(cacheKey, materialized, ttl, ct);
            await appCache.SetAsync(staleKey, materialized, TimeSpan.FromMinutes(30), ct);

            return new CareersFeedResultDto(
                Openings: materialized,
                IsLiveHrms: true,
                SourceLabel: "Live VISPL HRMS",
                StatusNotice: null,
                OnboardingTrackingUrl: trackingUrl);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            logger.LogWarning(ex, "Live HRMS careers feed unavailable at '{BaseUrl}'; checking stale cache before KapsonStoreDb fallback.", cfg.HrmsBaseUrl);
            var stale = await appCache.GetAsync<List<PublicCareerOpeningSummaryDto>>(staleKey, ct);
            if (stale is { Count: > 0 })
            {
                return new CareersFeedResultDto(
                    Openings: stale,
                    IsLiveHrms: false,
                    SourceLabel: "Recent HRMS Snapshot",
                    StatusNotice: "Live recruitment service is momentarily reconnecting — showing recently synced Kapson openings.",
                    OnboardingTrackingUrl: trackingUrl);
            }

            var fallback = await GetFallbackOpeningsAsync(tenant, ct);
            return new CareersFeedResultDto(
                Openings: fallback,
                IsLiveHrms: false,
                SourceLabel: "Fallback Cache",
                StatusNotice: "Live recruitment service is temporarily reconnecting — displaying recent Kapson openings.",
                OnboardingTrackingUrl: trackingUrl);
        }
    }

    public async Task<PublicCareerOpeningDetailDto?> GetOpeningDetailAsync(string slug, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(slug)) return null;

        var cfg = options.Value;
        var tenant = NormalizeTenant(cfg.TenantKey);
        var cleanSlug = slug.Trim().ToLowerInvariant();
        var cacheKey = $"careers:detail:{tenant}:{cleanSlug}";
        var staleKey = $"careers:detail:stale:{tenant}:{cleanSlug}";

        if (cfg.UseLiveHrmsApi)
        {
            var cached = await appCache.GetAsync<PublicCareerOpeningDetailDto>(cacheKey, ct);
            if (cached is not null)
            {
                return cached;
            }

            try
            {
                var detail = await hrmsGateway.GetOpeningDetailAsync(tenant, cleanSlug, ct);
                if (detail is not null)
                {
                    await appCache.SetAsync(cacheKey, detail, TimeSpan.FromMinutes(Math.Clamp(cfg.CacheMinutes, 1, 15)), ct);
                    await appCache.SetAsync(staleKey, detail, TimeSpan.FromMinutes(30), ct);
                    return detail;
                }
                return null;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
            {
                logger.LogWarning(ex, "Live HRMS opening detail unavailable for '{Slug}'; checking stale cache.", cleanSlug);
                var staleDetail = await appCache.GetAsync<PublicCareerOpeningDetailDto>(staleKey, ct);
                if (staleDetail is not null)
                {
                    return staleDetail with { IsLiveHrms = false };
                }
            }
        }

        // Graceful fallback detail if HRMS is temporarily offline
        var fallbackList = await GetFallbackOpeningsAsync(tenant, ct);
        var match = fallbackList.FirstOrDefault(o => string.Equals(o.Slug, cleanSlug, StringComparison.OrdinalIgnoreCase));
        if (match is null) return null;

        return new PublicCareerOpeningDetailDto(
            match.Id,
            match.Slug,
            match.Title,
            match.Department,
            match.Location,
            match.EmploymentType,
            match.WorkMode,
            match.Experience,
            match.Summary,
            Responsibilities: ["Lead day-to-day excellence within your Kapson retail or head-office function.", "Collaborate with cross-functional merchandising, operations, and brand partner teams."],
            Requirements: ["Relevant fashion retail, merchandising, or enterprise technology experience.", "Strong communication, ownership, and customer-first mindset."],
            SalaryRange: null,
            ExpiresOn: match.ExpiresOn,
            RequiredDocuments: [],
            ScreeningQuestions: [],
            IsLiveHrms: false);
    }

    public async Task<CareerApplicationResultDto> SubmitApplicationAsync(
        string slug,
        CareerApplicationSubmitRequest request,
        IReadOnlyList<CareerApplicationUploadFile> files,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return CareerApplicationResultDto.Fail("INVALID_OPENING", "No job opening was specified.");

        if (!request.ConsentGranted)
            return CareerApplicationResultDto.Fail("CONSENT_REQUIRED", "Please confirm consent so Kapson may process your application and documents.");

        var hasResume = files.Any(f => string.Equals(f.CategoryCode, CareerDocumentRules.ResumeCategory, StringComparison.OrdinalIgnoreCase));
        if (!hasResume)
            return CareerApplicationResultDto.Fail("RESUME_REQUIRED", "Please attach your résumé (PDF, DOC, DOCX, PNG or JPEG) before submitting.");

        long totalBytes = 0;
        foreach (var file in files)
        {
            if (file.Length <= 0 || file.Length > CareerDocumentRules.MaximumFileBytes)
                return CareerApplicationResultDto.Fail("FILE_TOO_LARGE", $"'{file.FileName}' must be between 1 byte and 10 MB.");

            var ext = Path.GetExtension(file.FileName);
            if (!CareerDocumentRules.AllowedExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
                return CareerApplicationResultDto.Fail("UNSUPPORTED_FILE_TYPE", $"'{file.FileName}' is not an accepted file type (use PDF, DOC, DOCX, PNG or JPEG).");

            totalBytes += file.Length;
        }

        if (totalBytes > CareerDocumentRules.MaximumSubmissionBytes)
            return CareerApplicationResultDto.Fail("SUBMISSION_TOO_LARGE", "Total attached documents exceed the 25 MB submission limit.");

        var cfg = options.Value;
        if (!cfg.UseLiveHrmsApi)
            return CareerApplicationResultDto.Fail("HRMS_DISABLED", "Online applications are currently routed directly through the Kapson Candidate Portal.");

        var tenant = NormalizeTenant(cfg.TenantKey);
        try
        {
            return await hrmsGateway.SubmitApplicationAsync(tenant, slug.Trim().ToLowerInvariant(), request, files, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Could not reach VISPL HRMS to submit application for '{Slug}'.", slug);
            return CareerApplicationResultDto.Fail(
                "HRMS_UNAVAILABLE",
                "Our recruitment service is momentarily unavailable. Your form entries are preserved — please click Submit again in a moment.");
        }
    }

    private async Task<IReadOnlyList<PublicCareerOpeningSummaryDto>> GetFallbackOpeningsAsync(string tenant, CancellationToken ct)
    {
        var local = await storefrontRepository.GetPublishedCareersAsync(tenant, ct);
        return local.Select(item => new PublicCareerOpeningSummaryDto(
            item.Id,
            item.Slug,
            item.Title,
            item.Department,
            item.Location,
            item.EmploymentType,
            item.WorkMode,
            Experience: "2-6 years",
            item.Summary,
            ExpiresOn: null,
            PublishedUtc: null)).ToList();
    }

    private static string NormalizeTenant(string? tenant) =>
        string.IsNullOrWhiteSpace(tenant) ? "kapson" : tenant.Trim().ToLowerInvariant();
}
