# 01 — Current Architecture Audit

**Baseline Date:** 2026-11-28  
**Planning Branch (`kapson.com`):** `audit/hrms-kapson-integration` *(read-only redesign; zero source, DB, or infra modifications)*  
**Authoritative Inputs:** `Kapsons_Retail_ERP_Scope_Document.docx` (v0.1, 25 Nov 2026), `docs/HRMS_KAPSON_INTEGRATION/00..14`, `Vispl_Kapson.sln`, and `Kapson.HRManagement.sln` (`main` @ `11734cf3e6ce6c95dcc4274e35b9c3d694daeecd`).

---

## 1. Current Deployed Landscape (`As-Is`) `[VERIFIED]`

Kapson currently operates **two physically distinct .NET 9 modular solutions** following the canonical VISPL N-tier architecture (`UI → UIVM → BM.ITF ← BM → DL.ITF ← DL`):

```mermaid
flowchart LR
    subgraph App1["Application 1: Vispl_Kapson.Host (Azure App Service B1)"]
        Store["kapson.com Storefront\n(10 Minimalist Editorial Pages)"]
        Manage["/kapmanage Hub\n(16 RBAC Portals + Admin Suite)"]
        ApiK["Vispl_Kapson.Api\n(/api/store/v1/*, /api/mobile/v1/auth)"]
        WrkK["Vispl_Kapson.Worker\n(OutboxAndAlertsWorker · 45s loop)"]
    end

    subgraph DBK["Azure SQL Server (sql-kapson-dev-um4u7q · 4 Basic DBs)"]
        CustDB[("Zone A: KapsonCustomerAuthDb")]
        StoreDB[("Zone A: KapsonStoreDb")]
        EntDB[("Zone B: KapsonEnterpriseAuthDb")]
        ErpDB[("Zone B: KapsonErpDb")]
    end

    subgraph App2["Application 2: Vispl.HRManagement.Host (Independent Runtime)"]
        HRWeb["HR Web Portal (/hr/* · 26 pages)\n+ Admin (/admin/* · 16 pages)"]
        CandWeb["Public Careers & Onboarding\n(/kapson/careers*, /onboarding)"]
        ApiH["Vispl.HRManagement.Api\n(/api/public/v1/*, /api/mobile/v1/*,\n/api/candidate/v1/*, /hubs/hr)"]
        WrkH["Vispl.HRManagement.Worker\n(AttendanceDayClose, OverdueMovement)"]
    end

    subgraph DBH["HRMS SQL Server + Local Disk"]
        HRDB[("VisplHRManagement\n(35 EF Migrations · 60+ Tables)")]
        Disk[("Local Disk .data/media")]
    end

    subgraph Mob["Deployed MAUI Mobile Apps"]
        MobHR["Vispl.HRManagement.Mobile (HR)"]
        MobEmp["Vispl.HRManagement.EmployeeApp (ESS)"]
    end

    App1 --- CustDB
    App1 --- StoreDB
    App1 --- EntDB
    App1 --- ErpDB
    App2 --- HRDB
    App2 --- Disk
    MobHR --> ApiH
    MobEmp --> ApiH
```

---

## 2. Strengths Worth Preserving (Do Not Discard) `[VERIFIED]`

1. **Disciplined N-Tier Dependency Direction in Both Codebases:**
   - `Vispl_Kapson.sln` (16 projects, `0` warnings, `11/11` xUnit tests) strictly prevents `Vispl_Kapson.UI` from referencing `DL` or any `DbContext`.
   - `Kapson.HRManagement.sln` (24 projects, `446` code files) has mature domain logic across Recruitment, 8-section Employee Master, Attendance, Leave, Shifts, Movements, Payroll Runs, Bank Transfer Batches, and Loans/Advances.
2. **Physical 2-Zone / 4-DB Separation Already Live on Azure:**
   - `KapsonCustomerAuthDb` and `KapsonStoreDb` (Zone A public commerce) are already physically separated from `KapsonEnterpriseAuthDb` and `KapsonErpDb` (Zone B enterprise), with distinct JWT signing keys (`EnterpriseSigningKeyProvider` vs. `CustomerSigningKeyProvider`) and distinct cookies (`Kapson.Manage.Auth.v1` vs. `Kapson.Store.Customer.v1`).
3. **Production-Grade Data Integrity in HRMS:**
   - `HrManagementDbContext.Integrity.cs` enforces 32 `ON DELETE RESTRICT` foreign keys and 23 SQL `CHECK` constraints across 35 EF Core migrations (`29` domain + `6` identity).
4. **Standalone Mail Microservices Already Zero-Dependency:**
   - `Vispl.HRManagement.MailSender` and `Vispl.HRManagement.MailReceiver` have **0 project references** and can immediately serve as shared transactional mail infrastructure.
5. **Provision-Ready Azure Bicep IaC (`infra/azure/main.bicep`):**
   - Modular Bicep already provisions App Service, 4 Azure SQL DBs, Key Vault (RBAC), Storage, Log Analytics + App Insights, plus toggleable `enableRedis`, `enableAks`, `enableVmss`, and `enableFrontDoor` modules.

---

## 3. Architectural Bottlenecks & Technical Debt Exposed by Audit `[VERIFIED]`

| # | Area | Exact Code Evidence | Microservices Redesign Implication |
|---|---|---|---|
| 1 | **Single-Process Coupling of Zone A + Zone B in `Vispl_Kapson.Host`** | `Vispl_Kapson.Composition/VisplKapsonComposition.cs` wires `kapson.com` public storefront, all 16 `/kapmanage` portals, and `OutboxAndAlertsWorker` inside one host process (`app-kapson-dev-um4u7q`). | Festival traffic spikes on `kapson.com` compete for CPU/RAM/Blazor circuits with store POS billing and ERP procurement. |
| 2 | **Single-Instance In-Memory Stock Holds** | `Vispl_Kapson.DL/Caching/CachingAndDataExtensions.cs:L42-86` (`InMemoryStockHoldStore`) uses process-local `ConcurrentDictionary` + `lock`. | Scaling to 2+ web instances or splitting Storefront from POS causes **overselling** unless reservations move to transactional SQL + atomic Redis holds. |
| 3 | **Single-Instance HRMS Media & Workers** | `LocalMediaStorage.cs:L12` writes résumés/docs to `.data/media`; `AttendanceDayCloseWorker.cs` & `OverdueMovementWorker.cs` lack distributed locks; `OutboxAndAlertsWorker.cs` polls without `UPDLOCK, READPAST`. | Multi-instance scaling breaks document downloads (404s) and causes duplicate background sweeps. |
| 4 | **Hard Identity, Route & Data Protection Collisions** | Both apps register `Identity.Application` cookie scheme, `POST /api/mobile/v1/auth/token`, and conflicting `"HrPortal"` policies; HRMS encrypts `AadhaarProtected` under `ApplicationName="Vispl.HRManagement"`. | **Proves** HRMS and Kapson must run as **independent deployable services**, never merged into one ASP.NET Core host. |
| 5 | **No EF Core Migrations in `Vispl_Kapson`** | `StorefrontSeeder` / `ErpSeeder` / `EnterpriseIdentityInitializer` use `EnsureCreatedAsync()` + raw idempotent SQL scripts. | Acceptable for Phase-1 pilot, but formal EF Core Migrations per service DB are mandatory before multi-store production. |
| 6 | **Phase-1 Seeded Operational Slices vs. Full ERP** | `ErpDbContext` currently models operational slices across 13 tables (`vm`, `proj`, `proc`, `fin`, `mkt`, `asset`, `sec`, `comp`, `prod`), while HRMS has 18 mobile services still behind `NotReadyProxy` (HTTP 501). | Service boundaries must distinguish **verified production modules** from **Phase-1 interactive prototypes** and **Phase-2 scope** so extraction happens in the right order. |
| 7 | **Master-Data Code Drift** | HRMS uses regional `LocationCode` (`CHD_MOH`) and omits `LocationCode`/`CostCentre` on `PayrollLineEntity`; Kapson ERP uses store codes (`STR-CHD-01`). | Must establish a single Enterprise Org Master SoR before FinSys store-level P&L accounting goes live. |
