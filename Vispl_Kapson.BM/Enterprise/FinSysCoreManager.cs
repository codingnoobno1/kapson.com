using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Contracts.Finance;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.BM.Enterprise;

public sealed class FinSysCoreManager(IFinSysCoreRepository repo) : IFinSysCoreManager
{
    public Task<FinSysCoreDashboardDto> GetDashboardAsync(string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.GetDashboardAsync(tenantKey, ct);

    public Task<FinSysLocationDto> SaveLocationAsync(FinSysLocationDto dto, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.SaveLocationAsync(dto, tenantKey, ct);

    public Task<FinSysAccountDto> SaveAccountAsync(FinSysAccountDto dto, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.SaveAccountAsync(dto, tenantKey, ct);

    public Task<FinSysBrandDto> SaveBrandAsync(FinSysBrandDto dto, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.SaveBrandAsync(dto, tenantKey, ct);

    public Task<FinSysSeasonDto> SaveSeasonAsync(FinSysSeasonDto dto, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.SaveSeasonAsync(dto, tenantKey, ct);

    public Task<FinSysHsnDto> SaveHsnAsync(FinSysHsnDto dto, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.SaveHsnAsync(dto, tenantKey, ct);

    public Task<FinSysBrandMapDto> SaveBrandMapAsync(FinSysBrandMapDto dto, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.SaveBrandMapAsync(dto, tenantKey, ct);

    public Task<FinSysItemDto> SaveItemAsync(FinSysItemDto dto, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.SaveItemAsync(dto, tenantKey, ct);

    public Task<(bool Succeeded, string Message, string? DocumentNo)> PostStockReceiptAsync(PostStockReceiptRequest request, string actorUserName, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.PostStockReceiptAsync(request, actorUserName, tenantKey, ct);

    public Task<(bool Succeeded, string Message, string? DocumentNo)> PostStockTransferAsync(PostStockTransferRequest request, string actorUserName, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.PostStockTransferAsync(request, actorUserName, tenantKey, ct);

    public Task<ExcelImportPreviewResult> PreviewImportAsync(string templateKey, IReadOnlyList<Dictionary<string, string>> rows, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.PreviewImportAsync(templateKey, rows, tenantKey, ct);

    public Task<ExcelImportCommitResult> CommitImportAsync(string templateKey, IReadOnlyList<Dictionary<string, string>> rows, string actorUserName, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.CommitImportAsync(templateKey, rows, actorUserName, tenantKey, ct);
}
