# 10 — VISPL FinSys Integration Architecture (Upcoming Independent Domain)

Designs **VISPL FinSys (`Vispl.FinSys.Host`)** as an independently deployable accounting & statutory compliance domain that ingests auditable financial transactions from **Retail Core** and **VISPL HRMS** via versioned, non-circular contracts (`Vispl.Finance.Integration.Contracts`).

---

## 1. Accounting Event Flows Into FinSys (All 7 Source Transaction Streams)

```mermaid
flowchart LR
    subgraph Retail["Retail Core (KapsonErpDb)"]
        POS["1. Retail POS Sales,\nReturns & Tender Settlement"]
        Ecom["2. Online kapson.com\nPrepaid/COD Orders & Refunds"]
        Proc["3. Brand Purchase Bills\n(PI Match + Auto TCS 0.1%)"]
        InvVal["4. FIFO COGS, Shrinkage &\nInventory Valuation"]
        Budg["7. Store Budgets, Fixed Asset\nCapex & Maintenance"]
    end

    subgraph HRMS["VISPL HRMS (VisplHRManagement)"]
        Pay["5. Approved Payroll Accruals\n& Bank Disbursement Batches"]
        Loan["6. Employee Loans, Advances\n& Payroll EMI Recoveries"]
    end

    subgraph FinSys["VISPL FinSys (VisplFinSysDb)"]
        Inbox["Idempotent Journal Inbox\nUNIQUE(TenantKey, IdempotencyKey)"]
        Rules["Tenant CoA Posting Rules\n(NaturalAccountKey -> GL Code)"]
        GL["General Ledger, Sub-Ledgers,\nGST/TCS Returns & Recon"]
    end

    POS -->|"Outbox: PosShiftSettlement"| Inbox
    Ecom -->|"Outbox: OnlineOrderSettlement"| Inbox
    Proc -->|"Outbox: PurchaseBillPosted"| Inbox
    InvVal -->|"Outbox: FifoCogsAndAdjustment"| Inbox
    Budg -->|"Sync Check + Outbox: Expense"| Inbox
    Pay -->|"Outbox: PayrollAccrual / Disbursement"| Inbox
    Loan -->|"Outbox: LoanDisbursed / Recovery"| Inbox

    Inbox --> Rules --> GL
    GL -.->|"Reconciliation Receipt\n(FinSysVoucherNo)"| Retail
    GL -.->|"Reconciliation Receipt\n(FinSysVoucherNo)"| HRMS
```

---

## 2. Transaction-by-Transaction Accounting Contract Matrix `[PROPOSED]`

| # | Transaction Stream | Source Service | Trigger Event | Idempotency Key Format | Double-Entry Pattern (Logical Keys) | Sub-Ledger & Dimension Granularity |
|---|---|---|---|---|---|---|
| 1 | **Retail POS Sales & Returns** | Retail Core | POS Shift Close / Day-End Z-Report *(or real-time per invoice for GST e-invoicing)* | `ERP:POS_DAY:{tenant}:{store}:{yyyy-MM-dd}:S{shift}` | `DR Cash/Card/UPI Clearing` · `CR Retail Sales` · `CR Output GST (CGST/SGST)` · `DR Sales Returns` | `StoreCode`, `BrandCode`, `PaymentTender` |
| 2 | **Online Orders & Refunds (`kapson.com`)** | Commerce → Retail Core | Order Dispatched / Payment Captured / Refund Settled | `ERP:ECOM_ORDER:{tenant}:{orderNo}:v{rev}` | `DR PG Settlement Receivable` · `CR Online Sales` · `CR Output IGST/CGST/SGST` | `FulfillingStoreCode` (or Dark Store), `PaymentGateway` |
| 3 | **Procurement Purchase Bills & Auto TCS (0.1%)** | Retail Core | Purchase Inward (PI) matched & approved (`PR-08`, `BrandPurchaseBillVO`) | `ERP:PURCHASE_BILL:{tenant}:{vendor}:{billNo}` | `DR Merchandise Inventory` · `DR Input GST` · `DR/CR TCS 0.1% Control` · `CR Brand Vendor Payable` | `VendorCode`, `BrandCode`, `Store/DC Code`, `LotCode` |
| 4 | **FIFO Inventory Valuation & COGS** | Retail Core | Daily COGS Rollup / Stock Write-Off / Damaged Return (`SL-02`) | `ERP:FIFO_COGS:{tenant}:{store}:{yyyy-MM-dd}` | `DR Cost of Goods Sold (FIFO Lot Cost)` · `CR Merchandise Inventory` *(IST between stores of same legal entity = branch-transfer memo, zero P&L impact)* | `StoreCode`, `BrandCode`, `Category` |
| 5 | **HRMS Payroll Accrual & Disbursement** | VISPL HRMS | (a) `PayrollRun.ApprovedUtc` set; (b) `BankTransferBatch` marked paid | `HRMS:PAYROLL_ACCRUAL:{tenant}:{yyyy-MM}:RUN-{id}:v{rev}` & `HRMS:PAYROLL_DISB:{tenant}:BATCH-{id}` | **(a)** `DR Salary Expense (Basic/HRA/Allowances)` + `DR Employer PF/ESI` · `CR Net Salary Payable` + `CR PF/ESI/TDS Payable` + `CR Loan Recovery`; **(b)** `DR Net Salary Payable` · `CR Bank GL` | **Aggregated by `(StoreCode/LocationCode, DepartmentCode, CostCentreCode)`** — individual salaries never leaked to general Finance GL! |
| 6 | **Employee Loans & Salary Advances** | VISPL HRMS | `LoanEntity.DisbursedOn` set / `LoanRepaymentEntity` recorded | `HRMS:LOAN_DISB:{tenant}:{voucherNo}` | `DR Employee Loan/Advance Asset` · `CR Bank/Cash GL`; recovered automatically inside Payroll Accrual entry | `EmployeeNumber` (`SubLedgerPartyCode`), `AdvanceTypeCode`, `StoreCode` |
| 7 | **Store Budgets & Fixed Asset Expenses** | FinSys ↔ Retail Core | Budget allocation in FinSys; PO/Capex check from Retail Core | `ERP:EXPENSE:{tenant}:{docNo}` | Pre-commit budget check (`GET /api/finsys/v1/budgets/check?store=...&dept=...&fy=...`) + Asset Capex capitalization | `StoreCode`, `DepartmentCode`, `CostCentreCode`, `FinancialYear` |

---

## 3. Reconciliation, Failure Recovery & Governance Controls

1. **Zero Circular Dependencies:** Retail Core and HRMS ONLY reference `Vispl.Finance.Integration.Contracts` (pure DTOs). FinSys implements the posting receiver. Neither ERP nor HRMS ever imports FinSys `BM`/`DL`/`DbContext`.
2. **Pre-Flight Balanced Validation:** Outbox producers validate $\sum \text{DR} = \sum \text{CR}$ and non-zero positive amounts **before** writing the outbox record; FinSys validates again before committing to GL.
3. **Strict SQL Idempotency Inbox:** `VisplFinSysDb` enforces `UNIQUE(TenantKey, IdempotencyKey)` on `integration.InboxMessages`. Re-delivering any network-timed-out payroll or POS batch returns `200 OK { Status: "DuplicateIgnored", FinSysVoucherNumber: "JV-2026-00412" }`.
4. **Immutable Reversals & Period Locks:** If a fiscal period is closed in FinSys, FinSys rejects backdated postings with `422 PERIOD_CLOSED`; the source system flags the batch for Finance Manager override or posts an adjustment journal in the current open period. Posted journals are **never mutated** — corrections emit an explicit reversal (`:REV-1`) + replacement (`:v2`).
5. **Automated Daily Reconciliation Report:** FinSys exposes `GET /api/finsys/v1/reconciliation/summary?source=VISPL_HRMS&period=2026-10` returning batch counts, total debit/credit checksums, and any `ValidationFailed` dead-letter batches so Finance Controllers can close month-end with mathematical certainty.
6. **Failure Recovery When FinSys Is Offline:** Store POS billing, online orders, GRN Purchase Inward, and HRMS payroll approval **never block** if FinSys is down for maintenance — outbox records queue safely in `KapsonErpDb` and `VisplHRManagement` and drain in chronological order automatically once FinSys recovers!
