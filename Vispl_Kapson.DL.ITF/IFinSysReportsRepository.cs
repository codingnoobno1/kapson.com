using Vispl_Kapson.Contracts.Finance;

namespace Vispl_Kapson.DL.ITF;

public interface IFinSysReportsRepository
{
    Task<FinSysFinancialPackDto> GetFinancialPackAsync(string tenantKey = "kapson", string financialYear = "FY2026-27", CancellationToken ct = default);
    Task<(bool Succeeded, string Message, string? VoucherNumber)> PostVoucherAsync(PostFinSysVoucherRequest request, string actorUserName, string tenantKey = "kapson", CancellationToken ct = default);
    Task<(bool Succeeded, string Message)> DecideVoucherApprovalAsync(long voucherId, bool approve, string actorUserName, string tenantKey = "kapson", CancellationToken ct = default);
}
