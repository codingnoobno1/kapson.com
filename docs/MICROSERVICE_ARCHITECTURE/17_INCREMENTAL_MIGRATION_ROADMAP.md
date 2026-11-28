# 17 — Incremental Migration Roadmap (Zero-Rewrite Extraction Plan)

Every step builds directly on existing **`Vispl_Kapson.sln`** and **`Kapson.HRManagement.sln`** without discarding working code, breaking MAUI mobile apps, or requiring a risky "big-bang" rewrite.

---

## 1. Asset Disposition Summary (Retain vs. Refactor vs. Extract)

| Asset | Disposition | Concrete Action |
|---|---|---|
| `Vispl.HRManagement.*` (core BM, DL, Api, UI, Mobile, EmployeeApp, 35 EF migrations) | **RETAIN AS DOMAIN SERVICE #1** | Harden for multi-instance Azure (`AzureBlobMediaStorage`, SQL `sp_getapplock`, `GET /api/public/v1/openings`), split `Composition` into composable methods, add optional OIDC `Auth:Mode=Federated`, add `LocationCode`/`CostCentreCode` on `PayrollLines`. |
| `Vispl.HRManagement.MailSender` / `MailReceiver` | **RETAIN & PROMOTE TO SHARED UTILITY** | Zero-ref standalone web apps reused by Commerce, RetailCore, HRMS, and FinSys. |
| `Vispl_Kapson.VO`, `Contracts`, `Resx`, `UIVM`, `Tests` | **RETAIN** | Keep as core shared retail domain layers; reference `Vispl.Platform.Contracts`. |
| `Vispl_Kapson.UI` | **REFACTOR INTO 2 RCLs (Phase 2)** | Split `Components/Storefront/` (`Vispl_Kapson.Storefront.UI`) from `Components/Management/` + `Admin/` (`Vispl_Kapson.Management.UI`) so storefront deploys never recycle `/kapmanage`. |
| `Vispl_Kapson.DL` & `BM` | **REFACTOR INTO 2 BOUNDED SLICES (Phase 2)** | Separate `StorefrontDbContext`/`StorefrontManager` (Commerce) from `ErpDbContext`/`EnterprisePortalManager` (RetailCore); convert `EnsureCreatedAsync` → formal EF Core Migrations; replace `InMemoryStockHoldStore` with SQL `inv.StockReservations`. |
| `Vispl_Kapson.Identity` | **SPLIT INTO 2 AUTH BOUNDARIES (Phase 2)** | `CustomerIdentity` stays inside `Commerce.Host` (`KapsonCustomerAuthDb`); `EnterpriseIdentity` extracts into `Vispl.Identity.Host` (`KapsonEnterpriseAuthDb`) with RS256 OIDC JWKS. |
| `Vispl_Kapson.Api` | **REFACTOR ROUTES (Phase 1)** | Namespace retail mobile routes under `/api/retail/v1/*` (keeping `/api/store/v1/*` for storefront) so zero route overlap exists with HRMS `/api/mobile/v1/*`. |
| `infra/azure/*.bicep` | **RETAIN & EXTEND** | Keep existing 4-DB Bicep base; add optional `hrms-appservice.bicep`, `servicebus.bicep`, and `finsys.bicep` modules. |

---

## 2. Six-Phase Incremental Extraction Sequence

```mermaid
flowchart LR
    P0["Phase 0 (Wk 1)\nCareers PoC\n(Native kapson.com/careers\nover HRMS Public API)"]
    P1["Phase 1 (Wk 2-4)\nHarden HRMS Host\n(hr.kapson.com, Blob,\nWorker Locks, Mobile)"]
    P2["Phase 2 (Wk 5-8)\nSplit Commerce vs RetailCore\n+ YARP Gateway\n+ EF Migrations & SQL Holds"]
    P3["Phase 3 (Wk 9-11)\nExtract Enterprise Identity\n(RS256 OIDC SSO, §4.4,\nHRMS Sync & Revocation)"]
    P4["Phase 4 (Wk 12-16)\nOffline Store POS Edge\n+ Full FIFO/GRN/IST\n+ Azure Service Bus"]
    P5["Phase 5 (Parallel / Future)\nOnboard VISPL FinSys\n(Idempotent Journals:\nPOS, TCS, Payroll, Loans)"]

    P0 --> P1 --> P2 --> P3 --> P4 --> P5
```

### Phase 0 — Smallest Practical Proof of Concept (Week 1 · 3–5 Days)
- **What changes:** Add ~15-line `GET /api/public/v1/openings?tenant=kapson` to HRMS `PublicApplyController.cs`; add `IHrmsCareersGateway` + native `/careers`, `/careers/{slug}`, `/careers/{slug}/apply` in `Vispl_Kapson` behind `IAppCache` + `Careers:UseLiveHrmsApi` feature flag.
- **Validation:** Live HR job publish → native Kapson apply → résumé arrives in HRMS → HRMS outage gracefully degrades without affecting shopping/POS.

### Phase 1 — Production-Harden HRMS & Shared Contracts (Weeks 2–4)
- Provision dedicated Azure App Service (`https://hr.kapson.com`) for `Vispl.HRManagement.Host` + `/health/live` & `/health/ready`.
- Swap `LocalMediaStorage` → `AzureBlobMediaStorage` (`hr-documents` private container); add SQL `sp_getapplock` to HRMS workers; fix `BuildServiceProvider()` in `MobileApiServiceCollectionExtensions.cs`.
- Update `MobileApiOptions.DefaultBaseAddress` to `https://hr.kapson.com` and smoke-test both MAUI apps (`Mobile` & `EmployeeApp`) + SignalR `/hubs/hr`.
- Extract Kapson dev seeding (`mgr.vikram`) out of `HrManagementComposition.cs` and publish `vispl-platform-shared` NuGet packages (`Vispl.Platform.Contracts`, `Vispl.Finance.Integration.Contracts`).
- Add 1 EF migration in HRMS for `PayrollLines.LocationCode` + `CostCentreCode` + `integration.OutboxMessages`.

### Phase 2 — Extract `Commerce` from `RetailCore` + Introduce YARP Gateway (Weeks 5–8)
- Convert `Vispl_Kapson` DBs (`KapsonStoreDb`, `KapsonErpDb`, `KapsonEnterpriseAuthDb`, `KapsonCustomerAuthDb`) to formal EF Core Migrations (`InitializeOnStartup=false` in Prod).
- Replace `InMemoryStockHoldStore` with ACID SQL `inv.StockReservations` inside `RetailCore`.
- Extract `Vispl_Kapson.Commerce.Host` (Zone A: `kapson.com` + `KapsonStoreDb` + `KapsonCustomerAuthDb`, using Static SSR for catalog browsing + Interactive islands for bag/checkout/apply) separately from `Vispl_Kapson.RetailCore.Host` (Zone B: `/kapmanage` + `KapsonErpDb`).
- Stand up `Vispl.Gateway.Host` (YARP) routing `/` & `/careers*` → Commerce, `/kapmanage*` → RetailCore, `/onboarding*` & `/hr*` → HRMS.
- Move catalog & store-inventory updates from RetailCore → Commerce onto Transactional Outbox (`UPDLOCK, READPAST`).

### Phase 3 — Extract `Enterprise Identity` (RS256 OIDC SSO) & Control-Plane Sync (Weeks 9–11)
- Extract `Vispl.Identity.Host` (`KapsonEnterpriseAuthDb`) issuing RS256 JWTs (`/.well-known/jwks.json`) and OIDC SSO for `/kapmanage`, `/hr`, and future FinSys.
- Add `EmployeeNumber` to `EnterpriseUser`; sync Org Masters (`StoreCode`, `DepartmentCode`, `CostCentreCode`) + `HrPortalEnabled` from `/kapmanage` → HRMS.
- Wire HRMS Outbox (`EmployeeHired`, `EmployeeTransferred`, `EmployeeTerminated`) → Identity for automatic §4.4 account provisioning, store-scope transfers, and <5s termination revocation.
- Enable `Auth:Mode = Federated` on Kapson's HRMS instance (preserving `Auth:Mode = Standalone` for all other VISPL customers!).

### Phase 4 — Deepen Retail Core Transactions, Store Offline POS & Service Bus (Weeks 12–16)
- Implement full production FIFO lot ledger, Dual-MRP POS billing, PO/SO FTP+Email parser, ±10–15% tolerance GRN/PI, 45-day IST two-phase workflow, and Store Offline POS Edge sync agent.
- Enable Azure Service Bus (Standard) for reliable multi-subscriber Outbox fan-out (`RetailCore` + `HRMS` → `FinSys`, `Commerce`, `Identity`, `Notifications`).

### Phase 5 — Onboard Upcoming VISPL FinSys (Independent Track)
- Deploy `Vispl.FinSys.Host` + `VisplFinSysDb` implementing `Vispl.Finance.Integration.Contracts` Inbox (`UNIQUE(TenantKey, IdempotencyKey)`).
- Flip `FinSys:OutboxPostingEnabled = true` on `RetailCore` (POS settlements, GRN + Auto TCS 0.1%, FIFO COGS) and `HRMS` (Payroll Accruals, Disbursements, Loans/Advances) — zero changes needed to either RetailCore or HRMS core logic!
