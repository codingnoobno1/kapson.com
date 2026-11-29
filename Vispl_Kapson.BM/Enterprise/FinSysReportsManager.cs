using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Contracts.Finance;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.BM.Enterprise;

public sealed class FinSysReportsManager(IFinSysReportsRepository repo) : IFinSysReportsManager
{
    public Task<FinSysFinancialPackDto> GetFinancialPackAsync(string tenantKey = "kapson", string financialYear = "FY2026-27", CancellationToken ct = default) =>
        repo.GetFinancialPackAsync(tenantKey, financialYear, ct);

    public Task<(bool Succeeded, string Message, string? VoucherNumber)> PostVoucherAsync(PostFinSysVoucherRequest request, string actorUserName, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.PostVoucherAsync(request, actorUserName, tenantKey, ct);

    public Task<(bool Succeeded, string Message)> DecideVoucherApprovalAsync(long voucherId, bool approve, string actorUserName, string tenantKey = "kapson", CancellationToken ct = default) =>
        repo.DecideVoucherApprovalAsync(voucherId, approve, actorUserName, tenantKey, ct);
}
