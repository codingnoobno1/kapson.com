namespace Vispl_Kapson.Contracts.Finance;

public sealed record TrialBalanceRowDto(
    string AccountCode,
    string AccountName,
    string AccountType,
    string AccountGroup,
    string Nature,
    decimal TotalDebit,
    decimal TotalCredit,
    decimal ClosingDebit,
    decimal ClosingCredit);

public sealed record FinancialStatementLineDto(
    string Section, // Revenue | Expense | Asset | Liability | Equity
    string AccountCode,
    string AccountName,
    string AccountGroup,
    decimal Amount);

public sealed record TcsRegisterRowDto(
    long VoucherId,
    string VoucherNumber,
    DateTimeOffset PostedUtc,
    string Counterparty,
    string AccountHead,
    decimal BaseAmount,
    decimal TcsRatePercent,
    decimal TcsAmount,
    decimal TotalAmount,
    string Status);

public sealed record FinSysVoucherRowDto(
    long Id,
    string VoucherNumber,
    string VoucherType,
    string AccountHead,
    string Counterparty,
    string FinancialYear,
    string Currency,
    decimal BaseAmount,
    decimal TcsAmount,
    decimal TotalAmount,
    string Status,
    DateTimeOffset PostedUtc);

public sealed class PostFinSysVoucherRequest
{
    public string VoucherType { get; set; } = "Payment Voucher"; // Journal Voucher | Payment Voucher | Receipt Voucher | Purchase Invoice (Auto 0.1% TCS) | Sales Invoice | Contra Voucher
    public string DebitAccountCode { get; set; } = "5201";
    public string CreditAccountCode { get; set; } = "1010";
    public string Counterparty { get; set; } = string.Empty;
    public decimal BaseAmount { get; set; }
    public bool ApplyAutoTcs { get; set; }
    public string Narration { get; set; } = string.Empty;
    public string FinancialYear { get; set; } = "FY2026-27";
}

public sealed record FinSysFinancialPackDto(
    decimal RevenueYtd,
    decimal ExpensesYtd,
    decimal NetProfitYtd,
    decimal NetMarginPercent,
    decimal CashAndBankBalance,
    decimal InventoryFifoValue,
    decimal TradePayablesBalance,
    decimal TotalAssets,
    decimal TotalLiabilitiesAndEquity,
    decimal TcsAccruedTotal,
    int PendingApprovalCount,
    decimal TotalTrialDebit,
    decimal TotalTrialCredit,
    bool IsTrialBalanceBalanced,
    IReadOnlyList<TrialBalanceRowDto> TrialBalance,
    IReadOnlyList<FinancialStatementLineDto> ProfitAndLoss,
    IReadOnlyList<FinancialStatementLineDto> BalanceSheet,
    IReadOnlyList<TcsRegisterRowDto> TcsRegister,
    IReadOnlyList<FinSysVoucherRowDto> Vouchers);
