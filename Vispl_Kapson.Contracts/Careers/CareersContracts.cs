using System.ComponentModel.DataAnnotations;

namespace Vispl_Kapson.Contracts.Careers;

/// <summary>
/// Runtime configuration for Phase 0 federated Careers integration with VISPL HRMS (/api/public/v1/*).
/// Flipping UseLiveHrmsApi=false instantaneously falls back to KapsonStoreDb without code changes.
/// </summary>
public sealed class CareersIntegrationOptions
{
    public const string SectionName = "Careers";

    public bool UseLiveHrmsApi { get; set; } = true;
    public string HrmsBaseUrl { get; set; } = "http://localhost:7000";
    public string? OnboardingBaseUrl { get; set; }
    public string TenantKey { get; set; } = "kapson";
    public int CacheMinutes { get; set; } = 3;
    public int TimeoutSeconds { get; set; } = 15;

    public string ResolveOnboardingUrl(string? fallbackUrl = null)
    {
        var root = !string.IsNullOrWhiteSpace(OnboardingBaseUrl)
            ? OnboardingBaseUrl.Trim()
            : !string.IsNullOrWhiteSpace(HrmsBaseUrl)
                ? HrmsBaseUrl.Trim()
                : (fallbackUrl ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(root))
        {
            return "/careers";
        }

        return $"{root.TrimEnd('/')}/onboarding?tenant={Uri.EscapeDataString(string.IsNullOrWhiteSpace(TenantKey) ? "kapson" : TenantKey.Trim().ToLowerInvariant())}";
    }
}

public static class CareerDocumentRules
{
    /// <summary>Matches Vispl.HRManagement.Contracts.Recruitment.ApplicationDocumentRules.ResumeCategory.</summary>
    public const string ResumeCategory = "Resume";
    public const long MaximumFileBytes = 10L * 1024 * 1024;
    public const long MaximumSubmissionBytes = 25L * 1024 * 1024;

    public static IReadOnlyList<string> AllowedExtensions { get; } =
        [".pdf", ".doc", ".docx", ".png", ".jpg", ".jpeg"];
}

public sealed record PublicCareerOpeningSummaryDto(
    long Id,
    string Slug,
    string Title,
    string Department,
    string Location,
    string EmploymentType,
    string WorkMode,
    string Experience,
    string Summary,
    DateOnly? ExpiresOn,
    DateTimeOffset? PublishedUtc);

public sealed record CareerScreeningQuestionDto(
    string Key,
    string Prompt,
    string Type,
    bool IsRequired,
    IReadOnlyList<string> Options);

public sealed record CareerRequiredDocumentDto(
    string CategoryCode,
    string DisplayName);

public sealed record PublicCareerOpeningDetailDto(
    long Id,
    string Slug,
    string Title,
    string Department,
    string Location,
    string EmploymentType,
    string WorkMode,
    string Experience,
    string Summary,
    IReadOnlyList<string> Responsibilities,
    IReadOnlyList<string> Requirements,
    string? SalaryRange,
    DateOnly? ExpiresOn,
    IReadOnlyList<CareerRequiredDocumentDto> RequiredDocuments,
    IReadOnlyList<CareerScreeningQuestionDto> ScreeningQuestions,
    bool IsLiveHrms = true);

public sealed class CareerApplicationSubmitRequest
{
    [Required, StringLength(160, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(20, MinimumLength = 7)]
    public string Phone { get; set; } = string.Empty;

    [Range(0, 60)]
    public decimal TotalExperienceYears { get; set; }

    [StringLength(180)]
    public string? CurrentLocation { get; set; }

    [Range(0, 365)]
    public int NoticePeriodDays { get; set; }

    [Range(0, 999999999)]
    public decimal? ExpectedCtc { get; set; }

    public Dictionary<string, string> Answers { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public bool ConsentGranted { get; set; }

    [StringLength(40)]
    public string? ConsentPolicyVersion { get; set; } = "kapson-careers-v1";
}

public sealed record CareerApplicationUploadFile(
    string CategoryCode,
    string FileName,
    string ContentType,
    long Length,
    Stream Content);

public sealed record CareerApplicationResultDto(
    bool Succeeded,
    long? ApplicationId,
    string? Reference,
    string? Stage,
    DateTimeOffset? AppliedUtc,
    bool WasUpdate,
    string? ErrorCode,
    string? ErrorMessage)
{
    public static CareerApplicationResultDto Fail(string code, string message) =>
        new(false, null, null, null, null, false, code, message);
}

public sealed record CareersFeedResultDto(
    IReadOnlyList<PublicCareerOpeningSummaryDto> Openings,
    bool IsLiveHrms,
    string SourceLabel,
    string? StatusNotice,
    string OnboardingTrackingUrl);
