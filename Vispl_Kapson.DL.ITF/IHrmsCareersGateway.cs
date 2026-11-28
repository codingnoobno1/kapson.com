using Vispl_Kapson.Contracts.Careers;

namespace Vispl_Kapson.DL.ITF;

/// <summary>
/// Server-to-server HTTP gateway to VISPL HRMS anonymous recruitment endpoints (/api/public/v1/*).
/// Keeps Zone A Commerce strictly isolated from the VisplHRManagement SQL database.
/// </summary>
public interface IHrmsCareersGateway
{
    Task<IReadOnlyList<PublicCareerOpeningSummaryDto>> GetPublishedOpeningsAsync(
        string tenantKey,
        CancellationToken ct = default);

    Task<PublicCareerOpeningDetailDto?> GetOpeningDetailAsync(
        string tenantKey,
        string slug,
        CancellationToken ct = default);

    Task<CareerApplicationResultDto> SubmitApplicationAsync(
        string tenantKey,
        string slug,
        CareerApplicationSubmitRequest request,
        IReadOnlyList<CareerApplicationUploadFile> files,
        CancellationToken ct = default);
}
