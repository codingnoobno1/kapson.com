using Vispl_Kapson.Contracts.Careers;

namespace Vispl_Kapson.BM.ITF;

/// <summary>
/// Business Manager for native kapson.com/careers powered by VISPL HRMS public APIs
/// with IAppCache caching and graceful degradation to KapsonStoreDb.
/// </summary>
public interface ICareersManager
{
    Task<CareersFeedResultDto> GetCareersFeedAsync(CancellationToken ct = default);

    Task<PublicCareerOpeningDetailDto?> GetOpeningDetailAsync(string slug, CancellationToken ct = default);

    Task<CareerApplicationResultDto> SubmitApplicationAsync(
        string slug,
        CareerApplicationSubmitRequest request,
        IReadOnlyList<CareerApplicationUploadFile> files,
        CancellationToken ct = default);

    string GetOnboardingTrackingUrl();
}
