namespace Vispl_Kapson.Contracts.Finance;

/// <summary>
/// Versioned non-circular accounting journal contract accepted by VISPL FinSys
/// from VISPL HRMS (Payroll Accruals, Bank Disbursements, Employee Loans/Advances)
/// and Retail Core (POS Settlements, Purchase Bills, FIFO COGS).
/// </summary>
public sealed record JournalBatchEnvelope(
    string IdempotencyKey,
    string SourceSystem,
    string EventType,
    string TenantKey,
    string CompanyCode,
    string FinancialYear,
    DateOnly PostingDate,
    string CurrencyCode,
    string SourceReferenceNo,
    string ApprovedBy,
    DateTimeOffset ApprovedUtc,
    IReadOnlyList<JournalLineItem> Lines);

public sealed record JournalLineItem(
    string NaturalAccountKey,
    string Direction,
    decimal Amount,
    string? StoreOrLocationCode,
    string? DepartmentCode,
    string? CostCentreCode,
    string? SubLedgerPartyType,
    string? SubLedgerPartyCode,
    string Narration);

public sealed record JournalSubmissionReceipt(
    string IdempotencyKey,
    string Status, // Accepted | DuplicateIgnored | ValidationFailed
    string? FinSysVoucherNumber,
    decimal TotalDebit,
    decimal TotalCredit,
    DateTimeOffset ProcessedUtc,
    IReadOnlyList<string> Errors);

public sealed record FinSysJournalLineViewDto(
    string NaturalAccountKey,
    string GlAccountCode,
    string GlAccountName,
    string Direction,
    decimal Amount,
    string? StoreOrLocationCode,
    string? DepartmentCode,
    string? CostCentreCode,
    string? SubLedgerPartyType,
    string? SubLedgerPartyCode,
    string Narration);

public sealed record FinSysJournalBatchSummaryDto(
    long Id,
    string IdempotencyKey,
    string SourceSystem,
    string EventType,
    string CompanyCode,
    string FinancialYear,
    DateOnly PostingDate,
    string SourceReferenceNo,
    string FinSysVoucherNumber,
    decimal TotalDebit,
    decimal TotalCredit,
    int LineCount,
    string Status,
    DateTimeOffset ProcessedUtc,
    IReadOnlyList<FinSysJournalLineViewDto> Lines);

public sealed record FinSysReconciliationSummaryDto(
    string TenantKey,
    string SourceSystem,
    string FinancialYear,
    int AcceptedBatches,
    decimal TotalDebits,
    decimal TotalCredits,
    bool IsBalanced,
    IReadOnlyList<FinSysJournalBatchSummaryDto> RecentBatches);

public sealed record HrmsAccountingDispatchResultDto(
    int Attempted,
    int Posted,
    int Failed,
    bool TransportEnabled,
    DateTimeOffset DispatchedUtc,
    bool Succeeded = true,
    string? Message = null);
