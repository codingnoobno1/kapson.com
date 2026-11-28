using Vispl_Kapson.Contracts.Finance;

namespace Vispl_Kapson.DL.ITF;

public interface IFinSysJournalRepository
{
    Task<JournalSubmissionReceipt> IngestBalancedBatchAsync(
        JournalBatchEnvelope envelope,
        decimal totalDebit,
        decimal totalCredit,
        CancellationToken ct = default);

    Task<JournalSubmissionReceipt?> GetReceiptAsync(
        string tenantKey,
        string idempotencyKey,
        CancellationToken ct = default);

    Task<FinSysReconciliationSummaryDto> GetReconciliationSummaryAsync(
        string tenantKey = "kapson",
        string? sourceSystem = null,
        string? financialYear = null,
        int take = 25,
        CancellationToken ct = default);
}
