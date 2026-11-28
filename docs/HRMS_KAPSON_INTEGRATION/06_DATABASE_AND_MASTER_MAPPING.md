# 06 — Database Connectivity & Master-Data Mapping Audit

**Hard Rule:** **Do NOT merge databases automatically.** Each bounded context retains physical database ownership; cross-domain references use immutable business codes (`TenantKey`, `EmployeeNumber`, `StoreCode`, `DepartmentCode`, `CostCentreCode`) synchronized via governed master registries and outbox events.

---

## 1. Database Topology Comparison `[VERIFIED]`

| Database | Owning System | EF DbContext(s) | Migration Mechanism | SQL Schemas & Scope |
|---|---|---|---|---|
| **`VisplHRManagement`** | VISPL HRMS | `HrManagementDbContext` (60+ tables) + `AdminIdentityDbContext` (11 tables) | **35 EF Core Migrations** (`29` in `dbo.__EFMigrationsHistory` + `6` in `identity.__EFMigrationsHistory`), full `RESTRICT` FKs & `CHECK` constraints (`HrManagementDbContext.Integrity.cs`) | `identity`, `platform`, `recruitment`, `employee`, `workforce`, `payroll` |
| **`KapsonEnterpriseAuthDb`** | Kapson ERP (Zone B) | `EnterpriseIdentityDbContext` | `EnsureCreatedAsync()` + idempotent SQL `ALTER TABLE` upgrades *(no EF migrations yet)* | `identity` (`Users`, `Roles`, `RolePermissions`, `IdentityAudit`, `TenantChannelPolicies`, `RefreshTokens`) |
| **`KapsonCustomerAuthDb`** | Kapson Storefront (Zone A) | `CustomerIdentityDbContext` | `EnsureCreatedAsync()` | `customer` (`Customers`, `CustomerRefreshTokens`) |
| **`KapsonStoreDb`** | Kapson Storefront (Zone A) | `StorefrontDbContext` | `EnsureCreatedAsync()` + idempotent SQL DDL | `store` (`BrandStorefronts`, `StoreLocations`, `CatalogProducts`, `StoreInventory`, `StoreOrders`, `CareerOpenings`) |
| **`KapsonErpDb`** | Kapson ERP (Zone B) | `ErpDbContext` | `EnsureCreatedAsync()` + idempotent SQL DDL | `erp`, `integration` (`OutboxMessages`), `vm`, `proj`, `proc`, `fin`, `mkt`, `asset`, `sec`, `comp`, `prod` |

---

## 2. Shared Master Data & Overlap Matrix `[VERIFIED]`

| Master Domain | HRMS Table (`VisplHRManagement`) | Kapson Table (`Kapson*Db`) | Current Overlap / Mismatch | Proposed System of Record (SoR) |
|---|---|---|---|---|
| **Tenants** | `platform.Tenants` (`TenantKey="kapson"`, `TimeZoneId`, `HrPortalEnabled`) | `identity.TenantChannelPolicies` (`TenantKey="kapson"`, 16 portal flags + 3 mobile flags) | **Duplicate Tenant Toggle!** `HrPortalEnabled` exists in BOTH databases and can fall out of sync. | **Kapmanage (`KapsonEnterpriseAuthDb`)** is SoR for tenant lifecycle & portal enablement; pushes `HrPortalEnabled` + `IsActive` to HRMS `platform.Tenants`. |
| **Company / Legal Entity** | `employee.Employees.CompanyCode` (nullable scalar string; no `Company` rows seeded in `kapson-masters.json`!) | `erp.Companies` (`CompanyCode="KAPSON-RETAIL"`, `BaseCurrency="INR"`, `CurrentFinancialYear="FY2026-27"`) | **Mismatch:** HRMS has no seeded `Company` master for Kapson; ERP uses `KAPSON-RETAIL`. | **Kapson ERP / FinSys** is SoR for Legal Entities & Financial Years; synced to HRMS `MasterOptions (Category='Company')`. |
| **Stores / Locations** | `platform.MasterOptions (Category='Location')`: `CHD_MOH`, `MOHALI`, `CHANDIGARH`, `DELHI_NCR` + `Category='Division'`: `HO`, `REGIONAL`, `BRANCH`, `STORE`, `WAREHOUSE` | `store.StoreLocations` (`StoreCode`: `STR-CHD-01`, `STR-CHD-02`, `STR-LDH-01`, `STR-ASR-01`, `STR-JAL-01`, `STR-GGN-01`) + `erp.*` (`StoreCode`) | **CRITICAL MISMATCH:** HRMS tracks **city regions** (`CHD_MOH`), whereas Retail ERP & POS track **physical retail store codes** (`STR-CHD-01`). Cannot attribute payroll to a store P&L without store-level codes! | **Kapson Retail ERP (`StoreLocations`)** is SoR for physical stores/dark-stores/warehouses. Sync each store into HRMS `MasterOptions (Category='Location')` using canonical `StoreCode` (`STR-CHD-01`, `HQ-CHD-01`, `DC-LDH-01`), keeping `City` as parent metadata. |
| **Departments** | `platform.MasterOptions (Category='Department')`: `RETAIL`, `RETAIL_FLOOR`, `RETAIL_OPS`, `FINOPS`, `FINOPS_ACCOUNTS`, `FINOPS_FPNA`, `HR`, `HR_TALENT`, `HR_PEOPLE_OPS`, `DIGITAL`, `BRAND`, `BRAND_VM` | Free-text strings in `ErpDbContext` (`"IT"`, `"Security"`, `"Finance"`, `"Operations"`, `"VM"`, `"SupplyChain"`) | **Code vs. Display-Name Mismatch:** ERP uses display strings; HRMS uses hierarchical `Code` + `ParentCode`. | **Shared Enterprise Org Registry** (governed in Kapmanage, synced to HRMS & FinSys) adopting HRMS's structured `DepartmentCode` + `ParentCode` hierarchy! |
| **Cost Centres** | `employee.Employees.CostCentre` (nullable scalar string) — **MISSING from `payroll.PayrollLines`!** | `fin.StoreBudgets` (keyed by `StoreCode` + `Department`) | **CRITICAL FINSYS GAP:** `PayrollLineEntity` snapshots `DivisionCode` and `DepartmentCode`, **not** `LocationCode` or `CostCentre`. A mid-month store transfer would corrupt historical store cost allocation if looked up live from `Employees`. | **Add `LocationCode` + `CostCentreCode` snapshot columns to `payroll.PayrollLines`** (1 EF migration in HRMS) populated at payroll generation time! |
| **Employees** | `employee.Employees` (60+ fields across 8 child tables: Statutory, Education, Addresses, Bank, SalaryConfig, Leaving, etc., keyed by `EmployeeNumber` e.g. `EMP-1001`) | No duplicate Employee Master table in `KapsonErpDb` (good!) — only `EnterpriseUser` in `KapsonEnterpriseAuthDb` without `EmployeeNumber` yet. | **No table duplication today (good!)**, but `EnterpriseUser` lacks `EmployeeNumber` link to `employee.Employees`. | **VISPL HRMS (`employee.Employees`)** remains sole SoR for Employee Master. Add optional `EmployeeNumber` column to `EnterpriseUser` (`KapsonEnterpriseAuthDb`) for deterministic 1:1 mapping. |
| **Job Openings** | `recruitment.JobOpenings` (full ATS model: `Slug`, `Status`, `ExpiresOn`, `ScreeningQuestionsJson`, `RequiredDocumentCodesJson`, `SalaryMinimum/Maximum`) | `store.CareerOpenings` (4 static seeded summary rows, no `Slug`, no screening questions) | **Duplicate Data Risk:** Two separate job tables will drift immediately. | **VISPL HRMS (`recruitment.JobOpenings`)** is sole SoR. `store.CareerOpenings` becomes an optional read-through fallback cache (adding `Slug` + `SyncedUtc`), never edited directly. |
| **Enterprise Accounts & Audit** | `identity.Users`, `identity.Roles`, `identity.RolePermissions`, `identity.IdentityAudit` (in `VisplHRManagement`) | `identity.Users`, `identity.Roles`, `identity.RolePermissions`, `identity.IdentityAudit` (in `KapsonEnterpriseAuthDb`) | **Duplicate Auth Store** for Kapson staff. | **Phase 1–2:** Kapmanage provisions & syncs `IsActive` / `EmployeeNumber` / `TenantKey` to HRMS; **Phase 3:** OIDC SSO eliminates duplicate password hashes for staff while HRMS retains `Portal=Candidate` accounts locally. |

---

## 3. Foreign Key, Migration & Cross-Database Transaction Analysis `[VERIFIED]`

### 3.1 Foreign Key Integrity Inside HRMS
`HrManagementDbContext.Integrity.cs` enforces **32 explicit `ON DELETE RESTRICT` foreign keys** (17 child tables → `employee.Employees`, plus 15 parent/child FKs across `PayrollRuns`, `Loans`, `LeavePolicies`, `Shifts`, `GatePasses`, `Applications`, `Interviews`, `Onboardings`) and **23 SQL `CHECK` constraints** (PAN regex, Aadhaar last-4, 12-digit UAN, 17-digit ESI, IFSC regex, salary/loan non-negative bounds).
- **Implication:** Any external system MUST NEVER write directly into `VisplHRManagement` tables; all mutations must go through HRMS services/APIs so domain invariants, `RowVersion` concurrency tokens, and `DataProtectionSensitiveValueProtector` PII encryption remain intact.

### 3.2 Migration Conflict Risk
- `Vispl.HRManagement` uses strict EF Core Migrations (`__EFMigrationsHistory` in `dbo` and `identity`).
- `Vispl_Kapson` currently uses `EnsureCreatedAsync()` + idempotent SQL DDL.
- **Warning:** Never point two DbContexts from different solutions at the same SQL database without isolating `__EFMigrationsHistory` table/schema AND avoiding shared table names (`identity.Users` exists in BOTH!). Keeping `VisplHRManagement` physically separate from all 4 `Kapson*Db` databases completely eliminates migration conflicts.

### 3.3 Cross-Database Transaction Strategy (Zero Distributed 2PC / MSDTC)
Azure SQL Database does **not** support traditional MSDTC two-phase commit across separate databases cleanly. Therefore:
- **Never attempt distributed SQL transactions** across `KapsonEnterpriseAuthDb`, `KapsonErpDb`, `VisplHRManagement`, or future `FinSysDb`.
- **Use the Transactional Outbox Pattern** (already scaffolded in `KapsonErpDb` as `integration.OutboxMessages` and processed by `Vispl_Kapson.Worker/OutboxAndAlertsWorker.cs`, plus a matching `integration.OutboxMessages` table proposed for HRMS):
  1. Business mutation + Outbox event row commit atomically in the **owning database**.
  2. Outbox dispatcher delivers event over HTTPS with an **idempotency key** (e.g., `payroll-run:{tenant}:{runId}:v1`).
  3. Receiver records processed keys in an **Inbox / Idempotency ledger** so retries never create duplicate vouchers, accounts, or notifications.

### 3.4 Canonical Identifier Cross-Reference Contract `[PROPOSED]`

| Concept | Canonical Format (Kapson Standard) | HRMS Field | Kapson ERP Field | FinSys Field |
|---|---|---|---|---|
| Tenant | `kapson` (lowercase slug) | `TenantKey` | `TenantKey` | `TenantCode` |
| Company | `KAPSON-RETAIL` | `EmployeeEntity.CompanyCode` | `ErpCompanyEntity.CompanyCode` | `CompanyCode` |
| Store / Work Location | `STR-CHD-01`, `HQ-CHD-01`, `DC-LDH-01` | `EmployeeEntity.LocationCode` + `PayrollLineEntity.LocationCode` *(new)* | `StoreLocationEntity.StoreCode` | `BranchCode` |
| Department | `RETAIL_FLOOR`, `FINOPS_ACCOUNTS`, `HR_PEOPLE_OPS` | `EmployeeEntity.DepartmentCode` | `DepartmentCode` *(standardize from text)* | `DepartmentCode` |
| Cost Centre | `CC-STR-CHD-01`, `CC-HQ-FIN` | `EmployeeEntity.CostCentre` + `PayrollLineEntity.CostCentre` *(new)* | `StoreBudget.CostCentreCode` *(new)* | `CostCentreCode` |
| Employee | `EMP-1001` (immutable HR ID) | `EmployeeEntity.EmployeeNumber` | `EnterpriseUser.EmployeeNumber` *(new)* | `SubLedgerPartyCode` |
| Enterprise Login ID | `KPS-EMP-1501` (§4.4 non-name) | `AdminUser.UserName` (Kapson tenant) | `EnterpriseUser.UserName` | SSO `preferred_username` |
