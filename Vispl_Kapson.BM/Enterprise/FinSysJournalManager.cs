using System.Globalization;
using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Contracts.Finance;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.BM.Enterprise;

/// <summary>
/// Business Manager for VISPL FinSys journal ingestion &amp; reconciliation.
/// Enforces strict double-entry validation (DR == CR, positive lines, required metadata)
/// before touching KapsonErpDb's idempotent SQL Journal Inbox.
/// </summary>
public sealed class FinSysJournalManager(IFinSysJournalRepository repository) : IFinSysJournalManager
{
    public async Task<JournalSubmissionReceipt> IngestAsync(
        JournalBatchEnvelope envelope,
        CancellationToken ct = default)
    {
        var errors = ValidateEnvelope(envelope, out var totalDebit, out var totalCredit);
        if (errors.Count > 0)
        {
            return new JournalSubmissionReceipt(
                envelope?.IdempotencyKey ?? string.Empty,
                Status: "ValidationFailed",
                FinSysVoucherNumber: null,
                TotalDebit: totalDebit,
                TotalCredit: totalCredit,
                ProcessedUtc: DateTimeOffset.UtcNow,
                Errors: errors);
        }

        return await repository.IngestBalancedBatchAsync(envelope, totalDebit, totalCredit, ct);
    }

    public Task<JournalSubmissionReceipt?> GetReceiptAsync(
        string tenantKey,
        string idempotencyKey,
        CancellationToken ct = default) =>
        repository.GetReceiptAsync(tenantKey, idempotencyKey, ct);

    public Task<FinSysReconciliationSummaryDto> GetReconciliationSummaryAsync(
        string tenantKey = "kapson",
        string? sourceSystem = null,
        string? financialYear = null,
        int take = 25,
        CancellationToken ct = default) =>
        repository.GetReconciliationSummaryAsync(tenantKey, sourceSystem, financialYear, take, ct);

    public static List<string> ValidateEnvelope(
        JournalBatchEnvelope? envelope,
        out decimal totalDebit,
        out decimal totalCredit)
    {
        totalDebit = 0m;
        totalCredit = 0m;
        var errors = new List<string>();

        if (envelope is null)
        {
            errors.Add("Journal batch payload is required.");
            return errors;
        }

        if (string.IsNullOrWhiteSpace(envelope.IdempotencyKey))
            errors.Add("IdempotencyKey is required.");
        if (string.IsNullOrWhiteSpace(envelope.SourceSystem))
            errors.Add("SourceSystem is required.");
        if (string.IsNullOrWhiteSpace(envelope.EventType))
            errors.Add("EventType is required.");
        if (string.IsNullOrWhiteSpace(envelope.TenantKey))
            errors.Add("TenantKey is required.");
        if (string.IsNullOrWhiteSpace(envelope.FinancialYear))
            errors.Add("FinancialYear is required.");
        if (envelope.Lines is null || envelope.Lines.Count < 2)
        {
            errors.Add("Journal batch must contain at least one DR line and one CR line.");
            return errors;
        }

        for (var i = 0; i < envelope.Lines.Count; i++)
        {
            var line = envelope.Lines[i];
            if (string.IsNullOrWhiteSpace(line.NaturalAccountKey))
                errors.Add($"Line {i + 1}: NaturalAccountKey is required.");
            if (line.Amount <= 0m)
                errors.Add($"Line {i + 1} ({line.NaturalAccountKey}): Amount must be strictly positive.");

            if (string.Equals(line.Direction, "DR", StringComparison.OrdinalIgnoreCase))
                totalDebit += line.Amount;
            else if (string.Equals(line.Direction, "CR", StringComparison.OrdinalIgnoreCase))
                totalCredit += line.Amount;
            else
                errors.Add($"Line {i + 1}: Direction '{line.Direction}' must be 'DR' or 'CR'.");
        }

        totalDebit = Math.Round(totalDebit, 2, MidpointRounding.AwayFromZero);
        totalCredit = Math.Round(totalCredit, 2, MidpointRounding.AwayFromZero);

        if (totalDebit <= 0m || totalDebit != totalCredit)
        {
            errors.Add(
                $"Journal is unbalanced: Total DR ({totalDebit.ToString("F2", CultureInfo.InvariantCulture)}) != Total CR ({totalCredit.ToString("F2", CultureInfo.InvariantCulture)}).");
        }

        return errors;
    }
}
