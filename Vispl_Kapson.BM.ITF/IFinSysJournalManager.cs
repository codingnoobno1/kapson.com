using Vispl_Kapson.Contracts.Finance;

namespace Vispl_Kapson.BM.ITF;

public interface IFinSysJournalManager
{
    Task<JournalSubmissionReceipt> IngestAsync(
        JournalBatchEnvelope envelope,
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
