using Vispl_Kapson.Contracts.Finance;

namespace Vispl_Kapson.DL.ITF;

public interface IFinSysCoreRepository
{
    Task<FinSysCoreDashboardDto> GetDashboardAsync(string tenantKey = "kapson", CancellationToken ct = default);
    Task<FinSysLocationDto> SaveLocationAsync(FinSysLocationDto dto, string tenantKey = "kapson", CancellationToken ct = default);
    Task<FinSysAccountDto> SaveAccountAsync(FinSysAccountDto dto, string tenantKey = "kapson", CancellationToken ct = default);
    Task<FinSysBrandDto> SaveBrandAsync(FinSysBrandDto dto, string tenantKey = "kapson", CancellationToken ct = default);
    Task<FinSysSeasonDto> SaveSeasonAsync(FinSysSeasonDto dto, string tenantKey = "kapson", CancellationToken ct = default);
    Task<FinSysHsnDto> SaveHsnAsync(FinSysHsnDto dto, string tenantKey = "kapson", CancellationToken ct = default);
    Task<FinSysBrandMapDto> SaveBrandMapAsync(FinSysBrandMapDto dto, string tenantKey = "kapson", CancellationToken ct = default);
    Task<FinSysItemDto> SaveItemAsync(FinSysItemDto dto, string tenantKey = "kapson", CancellationToken ct = default);
    Task<(bool Succeeded, string Message, string? DocumentNo)> PostStockReceiptAsync(PostStockReceiptRequest request, string actorUserName, string tenantKey = "kapson", CancellationToken ct = default);
    Task<(bool Succeeded, string Message, string? DocumentNo)> PostStockTransferAsync(PostStockTransferRequest request, string actorUserName, string tenantKey = "kapson", CancellationToken ct = default);
    Task<ExcelImportPreviewResult> PreviewImportAsync(string templateKey, IReadOnlyList<Dictionary<string, string>> rows, string tenantKey = "kapson", CancellationToken ct = default);
    Task<ExcelImportCommitResult> CommitImportAsync(string templateKey, IReadOnlyList<Dictionary<string, string>> rows, string actorUserName, string tenantKey = "kapson", CancellationToken ct = default);
}
