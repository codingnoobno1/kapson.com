# 06 — Database Ownership Matrix & Shared Master-Data Governance

**Strict Microservice Data Rule:** **One Owning Service Per Database — Zero Cross-Database SQL Joins, Zero Shared Write Tables, Zero Distributed 2PC Transactions.** Every service reads/writes ONLY its own database(s) and exchanges canonical reference codes (`TenantKey`, `CompanyCode`, `StoreCode`, `DepartmentCode`, `CostCentreCode`, `EmployeeNumber`, `SkuCode`, `LotCode`) through versioned APIs or Transactional Outbox/Inbox events.

---

## 1. Physical Database Ownership Matrix (6 Databases Across 5 Domain Services)

| Database | Security Zone | Sole Owning Service | Current Status | Migration Strategy | SQL Schemas / Core Entities |
|---|---|---|---|---|---|
| **`KapsonEnterpriseAuthDb`** | Zone B (Enterprise) | **Enterprise Identity Service** (`Vispl.Identity.Host`) | `[VERIFIED LIVE]` on Azure SQL | Convert from `EnsureCreated` → EF Core Migrations | `identity` (`Users`, `Roles`, `RolePermissions`, `IdentityAudit`, `TenantChannelPolicies`, `RefreshTokens`, `OrgMasters` *[proposed]*) |
| **`KapsonCustomerAuthDb`** | Zone A (Public) | **Commerce & Storefront Service** (`Vispl_Kapson.Commerce.Host`) | `[VERIFIED LIVE]` on Azure SQL | Convert to EF Core Migrations | `customer` (`Customers`, `CustomerRefreshTokens`, `LoyaltyLedger` *[proposed]*) |
| **`KapsonStoreDb`** | Zone A (Public) | **Commerce & Storefront Service** (`Vispl_Kapson.Commerce.Host`) | `[VERIFIED LIVE]` on Azure SQL | Convert to EF Core Migrations | `store` (`BrandStorefronts`, `StoreLocations` read-copy, `CatalogProducts` read-copy, `StoreInventory` read-copy, `StoreOrders`, `CareerOpenings` fallback cache) |
| **`KapsonErpDb`** | Zone B (Enterprise) | **Retail Core & Store Ops Service** (`Vispl_Kapson.RetailCore.Host`) | `[VERIFIED LIVE]` on Azure SQL | Convert to EF Core Migrations | `erp` (Masters: SKU/Size/Colour/Brand/Store), `inv` (FIFO Lots, StockReservations, IST), `pos` (Bills, Returns, Dual-MRP), `proc` (PO, Brand SO, GRN, BrandBills), `ops` (Replenishment), `prod` (Own-Brand Batches), `vm`, `proj`, `mkt`, `asset`, `sec`, `comp`, `integration` (`OutboxMessages`, `InboxMessages`) |
| **`VisplHRManagement`** | Zone B (HRMS) | **VISPL HRMS Service** (`Vispl.HRManagement.Host`) | **`[VERIFIED PRODUCTION]`** (35 EF Migrations, 60+ tables, 32 FKs, 23 CHECKs) | **Preserve existing EF Core Migrations** (`dbo` + `identity` history tables) | `identity` (standalone + `Portal=Candidate`), `platform`, `recruitment`, `employee`, `workforce`, `payroll`, `integration` (`OutboxMessages` *[proposed]*) |
| **`VisplFinSysDb`** | Zone B (FinSys) | **VISPL FinSys Service** (`Vispl.FinSys.Host`) | `[PROPOSED]` *(upcoming)* | EF Core Migrations from Day 1 | `fin` (`ChartOfAccounts`, `JournalBatches`, `JournalLines`, `Vouchers`, `TcsLedgers`, `StoreBudgets`, `CostCentres`, `PostingRules`), `integration` (`InboxMessages` with `UNIQUE(TenantKey, IdempotencyKey)`) |

*(Note: Azure SQL Elastic Pool can host all 5–6 databases economically at 50–500 stores while keeping 100% logical/credential/schema isolation — each service gets its own least-privilege SQL login granted access ONLY to its own DB!)*

---

## 2. Shared Master-Data Ownership & Sync Matrix

| Master Entity | Authoritative System of Record (SoR) | Consuming Services (Read-Only Projections) | Sync Mechanism | Canonical Natural Key |
|---|---|---|---|---|
| **Tenants & Portal Entitlements** | **Enterprise Identity** (`TenantChannelPolicies`) | HRMS (`platform.Tenants.HrPortalEnabled`), RetailCore, Commerce, FinSys | Synchronous Admin Push + Outbox | `TenantKey` (`"kapson"`) |
| **Legal Companies & Financial Years** | **FinSys** *(or Identity/ERP until FinSys live)* | RetailCore (`erp.Companies`), HRMS (`MasterOptions:Company`) | Outbox `CompanyUpdated` | `CompanyCode` (`"KAPSON-RETAIL"`), `FY2026-27` |
| **Stores, Dark Stores & Warehouses** | **Retail Core** (`StoreLocations` — created via BD→Projects handover) | Commerce (`store.StoreLocations` for Nearby selector), HRMS (`MasterOptions:Location`), FinSys (`BranchMaster`) | Outbox `StoreUpserted` | `StoreCode` (`STR-CHD-01`, `HQ-CHD-01`, `DC-LDH-01`) |
| **Departments & Hierarchy** | **Enterprise Identity / Org Registry** *(adopting HRMS `Code`+`ParentCode` hierarchy)* | HRMS (`MasterOptions:Department`), RetailCore (`DepartmentRequests`, `StoreBudgets`), FinSys | Outbox `DepartmentUpserted` | `DepartmentCode` (`RETAIL_FLOOR`, `FINOPS_ACCOUNTS`, `HR_PEOPLE_OPS`) |
| **Cost Centres** | **FinSys** *(mapped 1:1 to Stores & HQ Depts)* | HRMS (`EmployeeEntity.CostCentre` + **snapshotted on `PayrollLineEntity`**), RetailCore (`StoreBudgets`) | Outbox `CostCentreUpserted` | `CostCentreCode` (`CC-STR-CHD-01`, `CC-HQ-FIN`) |
| **Products, Brands, SKUs, Sizes, Colours** | **Retail Core** (`PM-01..08`, `AU-03..04`) | Commerce (`KapsonStoreDb.CatalogProducts` + `BrandStorefronts` read model) | Outbox `CatalogProductPublished` / `PriceUpdated` | `BrandSlug`, `SkuCode`, `EanCode` |
| **Employees (8-Section Master)** | **VISPL HRMS** (`employee.Employees`) | Enterprise Identity (`EnterpriseUser.EmployeeNumber`, `IsActive`, `AllowedStoreCodes`), FinSys (Sub-ledger party for Loans/Advances ONLY) | Outbox `EmployeeHired` / `Transferred` / `Terminated` | `EmployeeNumber` (`EMP-1001`) |
| **Job Openings & Candidates** | **VISPL HRMS** (`recruitment.JobOpenings`, `Candidates`) | Commerce (`kapson.com/careers` via cached HTTPS BFF; `store.CareerOpenings` = fallback cache ONLY) | Cached HTTPS `/api/public/v1/openings` | `(TenantKey, Slug)` |
| **Customers & Loyalty** | **Commerce** (`KapsonCustomerAuthDb`) | RetailCore POS (lookup by phone/QR during store billing, earn/redeem points via HTTPS + Outbox) | Sync Lookup API + Outbox `LoyaltyPointsChanged` | `CustomerId` / Normalized Phone |

---

## 3. Blob / Document Storage Partitioning (Zero Cross-Zone Sharing)

| Storage Container (Azure Blob Storage) | Owner Service | Access Level | Contents |
|---|---|---|---|
| `storefront-media` | **Commerce** | Public CDN (Read) | Curated brand campaign photos, product photography, lookbooks |
| `retail-erp-media` | **Retail Core** | Private SAS Token | VM mannequin/window photos, BD/Projects site photos, GRN/PO/SO PDFs & FTP files, Asset invoices |
| `hr-documents` | **VISPL HRMS** | **Strictly Private (HR/Candidate SAS only)** | Candidate résumés, offer letters, Aadhaar/PAN/joining documents, employee avatars *(replaces `LocalMediaStorage` `.data/media`!)* |
| `finsys-vouchers` | **VISPL FinSys** | Strictly Private | Statutory TCS/GST filings, signed bank advices, audit vouchers |
