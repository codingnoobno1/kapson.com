# 10 — Future VISPL FinSys Connectivity & Non-Circular Module Boundaries

## 1. Architectural Goal (Zero Circular Dependencies)

Future **VISPL FinSys** (Modules #4 & #14 of the Kapsons Retail ERP Scope Document) must receive auditable financial postings from **both** Kapson Retail ERP (sales, procurement GRNs, TCS 0.1%, store budgets) **and** VISPL HRMS (payroll journals, statutory liabilities, loans/advances, store/department cost allocation) — **without** creating circular references between ERP, HRMS, and FinSys.

```mermaid
flowchart TD
    FC["Vispl.Finance.Integration.Contracts\n(Pure Zero-Dep Leaf NuGet Package)"]

    HRMS["VISPL HRMS\n(Payroll, Loans, Employees)"]
    ERP["Kapson Retail ERP\n(POS, Procurement, Stores, Budgets)"]
    FinSys["VISPL FinSys\n(GL, CoA, Vouchers, Reconciliation)"]

    HRMS -->|"Depends only on contracts;\nemits Outbox events"| FC
    ERP -->|"Depends only on contracts;\nemits Outbox events"| FC
    FinSys -->|"Implements posting consumer\n& reconciliation ledger"| FC

    HRMS -.->|"Async Idempotent Outbox / HTTPS"| FinSys
    ERP -.->|"Async Idempotent Outbox / HTTPS"| FinSys
    FinSys -.->|"Reconciliation Ack Webhook / Poll"| HRMS
    FinSys -.->|"Budget & Ledger Summary Read API"| ERP
```

**Dependency Rule:** `HRMS → Contracts`, `Retail ERP → Contracts`, `FinSys → Contracts`. **None of the three domain codebases ever references another domain's `BM`, `DL`, or `DbContext`!**

---

## 2. Audit of Existing HRMS Payroll & Loan Data Readiness `[VERIFIED]`

Inspected `PayrollEntities.cs`, `LoanEntities.cs`, and `EmployeeEntities.cs` in `Vispl.HRManagement.DL`:

| FinSys Accounting Need | Existing HRMS Data (`VisplHRManagement`) | Verified Gap to Close Before FinSys Integration |
|---|---|---|
| **Approved Payroll Accounting Entries** | `PayrollRunEntity` (`Id`, `TenantKey`, `Year`, `Month`, `SalaryType`, `ApprovedUtc`, `ApprovedBy`) + `PayrollLineEntity` (`Basic`, `Hra`, `Conveyance`, `OtherAllowances`, `Gross`, `Pf`, `Esi`, `Tds`, `OtherDeductions`, `Deductions`, `NetPayable`, `BreakdownJson`, `Status`, `PaidOn`, `TransferBatchId`). | **Gap 1 (Employer Share):** `PayrollLineEntity` stores employee deductions (`Pf`, `Esi`, `Tds`), while employer PF/ESI contributions must be extracted explicitly from `BreakdownJson` or stored as typed columns (`EmployerPf`, `EmployerEsi`) so Dr Salary Expense / Cr Statutory Payable balances cleanly! **Gap 2 (Posting Lock):** Needs `AccountingStatus` (`Unposted | Queued | Posted | Reversed`) + `FinSysVoucherId` on `PayrollRunEntity` / `BankTransferBatchEntity` to prevent re-editing an already posted payroll run. |
| **Salary Liabilities & Bank Disbursements** | `BankTransferBatchEntity` (`RunId`, `ReferenceNo`, `CompanyBankAccountId`, `TransferDate`, `TransferMode`, `TotalAmount`, `EmployeeCount`). | Links cleanly to FinSys Payment Voucher (`Dr Salaries Payable / Cr Bank GL`) once `CompanyBankAccountEntity` stores an optional `FinSysBankLedgerCode`. |
| **Employee Advances & Loans** | `LoanEntity` (`VoucherNo`, `EmployeeId`, `Type` = `"Loan"|"Advance"`, `Principal`, `InterestPercent`, `AdvanceTypeCode`, `DisbursedOn`, `Status`) + `LoanRepaymentEntity` (`LoanId`, `Year`, `Month`, `Amount`, `Source`, `PayrollRunId`). | **Already has `VoucherNo`, `AdvanceTypeCode`, `DisbursedOn`, and `PayrollRunId` link!** Needs `FinSysDisbursementVoucherId` to avoid double-posting disbursements and tie monthly payroll EMI deductions (`LoanRepaymentEntity`) to `Cr Employee Advances/Loans Sub-Ledger`. |
| **Department-Wise Expenses** | `PayrollLineEntity.DepartmentCode` + `DivisionCode` (`RETAIL_FLOOR`, `FINOPS_ACCOUNTS`, etc.). | Ready — requires mapping table `DepartmentCode → FinSys Expense Account / Dept Dimension`. |
| **Store-Wise Employee Costs & Cost Centres** | `EmployeeEntity.LocationCode` + `EmployeeEntity.CostCentre` exist on `Employees`, **but are NOT snapshotted on `PayrollLineEntity`!** | **CRITICAL GAP:** Add `LocationCode` (mapped to canonical `StoreCode` e.g. `STR-CHD-01`) and `CostCentreCode` columns to `PayrollLineEntity` at payroll generation time! Without this snapshot, transferring an employee from `STR-CHD-01` to `STR-LDH-01` mid-year would retroactively shift past months' payroll costs onto the new store! |
| **Financial Reconciliation** | No outbox / posting receipt table in HRMS yet. | Add `payroll.AccountingPostings` + `integration.OutboxMessages` in HRMS to track `IdempotencyKey`, `PayloadHash`, `Status`, `FinSysVoucherNo`, `PostedUtc`, and `ReconciledUtc`. |

---

## 3. Proposed Integration Contracts (`Vispl.Finance.Integration.Contracts`) `[PROPOSED]`

Pure zero-dependency C# records/interfaces (not implemented yet — ready for Phase 4):

```csharp
namespace Vispl.Finance.Integration.Contracts;

public interface IAccountingJournalPublisher
{
    Task<JournalSubmissionReceipt> SubmitAsync(
        JournalBatchEnvelope batch,
        CancellationToken cancellationToken = default);

    Task<ReconciliationStatusDto?> GetStatusAsync(
        string tenantKey,
        string idempotencyKey,
        CancellationToken cancellationToken = default);
}

public sealed record JournalBatchEnvelope(
    string IdempotencyKey,          // e.g. "HRMS:PAYROLL_ACCRUAL:kapson:2026-10:RUN-14:v1"
    string SourceSystem,            // "VISPL_HRMS" | "KAPSON_ERP"
    string EventType,               // "PayrollAccrual" | "PayrollDisbursement" | "LoanDisbursement" | "LoanRecovery"
    string TenantKey,
    string CompanyCode,             // "KAPSON-RETAIL"
    string FinancialYear,           // "FY2026-27"
    DateOnly PostingDate,
    string CurrencyCode,            // "INR"
    string SourceReferenceNo,       // PayrollRunId / TransferBatch.ReferenceNo / Loan.VoucherNo
    string ApprovedBy,
    DateTimeOffset ApprovedUtc,
    IReadOnlyList<JournalLineItem> Lines);

public sealed record JournalLineItem(
    string NaturalAccountKey,       // Logical key mapped in FinSys CoA (e.g. "EXP_SALARY_BASIC", "LIAB_PF_PAYABLE", "LIAB_NET_SALARY", "ASSET_EMP_LOAN")
    string Direction,               // "DR" | "CR"
    decimal Amount,
    string? StoreOrLocationCode,    // "STR-CHD-01" | "HQ-CHD-01"
    string? DepartmentCode,         // "RETAIL_FLOOR"
    string? CostCentreCode,         // "CC-STR-CHD-01"
    string? SubLedgerPartyType,     // "Employee" | "StatutoryAuthority" | "Bank"
    string? SubLedgerPartyCode,     // "EMP-1001" (for loans/advances) or null (aggregated for salary confidentiality!)
    string Narration);

public sealed record JournalSubmissionReceipt(
    string IdempotencyKey,
    string Status,                  // "Accepted" | "DuplicateIgnored" | "ValidationFailed"
    string? FinSysVoucherNumber,
    DateTimeOffset ProcessedUtc,
    IReadOnlyList<string> Errors);
```

### Key Accounting Design Safeguards
1. **Salary Confidentiality in General Ledger:** Payroll accrual journals aggregate by `(StoreCode, DepartmentCode, CostCentreCode, NaturalAccountKey)` — individual employee salaries are **never** exposed in general Finance GL views; only Employee Loans/Advances carry `SubLedgerPartyCode = EmployeeNumber` for recovery reconciliation.
2. **Logical Account Keys (Zero CoA Hardcoding in HRMS):** HRMS never hardcodes FinSys GL account numbers (`510101`). HRMS emits semantic keys (`EXP_SALARY_BASIC`, `LIAB_PF_EMPLOYEE`, `LIAB_PF_EMPLOYER`, `LIAB_ESI_PAYABLE`, `LIAB_TDS_SALARY`, `LIAB_SALARY_NET`, `ASSET_EMP_ADVANCE`) that FinSys maps per company/client in its own Posting Rules table — preserving standalone VISPL reusability!
3. **Strict Balanced-Journal + Idempotency Invariant:** Every `JournalBatchEnvelope` must satisfy $\sum \text{DR} = \sum \text{CR}$ before leaving HRMS, and FinSys enforces a `UNIQUE(TenantKey, IdempotencyKey)` database constraint so retries can never double-post payroll!
4. **Immutable Reversals Only:** If an approved payroll run is corrected after FinSys posting, HRMS emits a new reversal batch (`:REV-1`) + corrected batch (`:v2`), never mutating a posted voucher in place.
