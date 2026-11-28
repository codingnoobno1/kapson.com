# 05 — Project, Repository & Reusable Library Structure

Preserves the VISPL canonical N-tier pattern (`VO` / `Contracts` / `DL.ITF` / `DL` / `BM.ITF` / `BM` / `UIVM` / `UI` / `Api` / `Worker` / `Composition` / `Host`) while eliminating circular dependencies and enabling independent deployment + standalone VISPL product reuse.

---

## 1. Repository Strategy (Multi-Repo with Versioned Internal NuGet Packages) `[PROPOSED]`

**Do NOT merge repositories into one giant Git monolith.** Maintain **4 clean repositories** aligned to product & team boundaries, exchanging ONLY versioned contract/platform NuGet packages (hosted on GitHub Packages or Azure Artifacts):

| Repository | Product Ownership | Standalone Reusability |
|---|---|---|
| `vispl-platform-shared` *(New lightweight repo)* | Shared zero-dependency integration contracts & platform building blocks | Shared by **all** VISPL products (Retail ERP, HRMS, FinSys, future apps) |
| `kapson.com` (`Vispl_Kapson.sln` — existing) | Kapson Retail ERP (`Identity`, `Commerce`, `RetailCore`, `Gateway`, `/kapmanage`) | Retail ERP + Storefront product |
| `kapson_hrms` (`Kapson.HRManagement.sln` — existing) | VISPL HRMS Web, API, Workers, MAUI HR & Employee Apps | **100% standalone VISPL HRMS product** |
| `vispl-finsys` *(Upcoming repo)* | VISPL FinSys Accounting, GL, Vouchers, Budgets, Statutory | **100% standalone VISPL FinSys product** |

---

## 2. Shared Versioned Library Packages (`vispl-platform-shared`)

All shared libraries are **strictly leaf/infrastructure packages** — zero `DbContext`, zero UI pages, zero business-domain coupling:

| Package | Contents | Consumed By |
|---|---|---|
| `Vispl.Platform.Contracts` | Canonical `OrgIdentifiers` (`TenantKey`, `CompanyCode`, `StoreCode`, `DepartmentCode`, `CostCentreCode`, `EmployeeNumber`), `IntegrationEventEnvelope<T>`, `OutboxMessageContract`, `PagedResult<T>`. | Identity, Commerce, RetailCore, HRMS, FinSys |
| `Vispl.Platform.Auth.Contracts` | Standard claim constants (`auth_zone`, `tenant_key`, `account_portal`, `employee_number`, `allowed_stores`, `allowed_brands`, `permission`), §4.4 `NonNameUsernamePolicy`, `EnterpriseTokenValidationExtensions`. | Identity, Commerce, RetailCore, HRMS, FinSys, Gateway |
| `Vispl.Finance.Integration.Contracts` | `IAccountingJournalPublisher`, `JournalBatchEnvelope`, `JournalLineItem`, `JournalSubmissionReceipt`, `BudgetCheckDto`, semantic `NaturalAccountKeys` (e.g., `EXP_SALARY_BASIC`, `LIAB_TCS_PAYABLE`). | RetailCore, HRMS, FinSys |
| `Vispl.HRManagement.Public.Contracts` *(published from `kapson_hrms`)* | `PublicOpeningSummaryDto`, `PublicOpeningDto`, `SubmitApplicationRequest`, `SubmitApplicationResultDto`, `HrPermissionCatalog`, `EmployeeLifecycleEvent` (`Hired`, `Transferred`, `Terminated`). | Commerce (Careers BFF), Identity (Provisioning/Revocation) |
| `Vispl.Platform.Observability` | Shared OpenTelemetry tracing/metrics setup, `X-Correlation-Id` middleware, `/health/live` & `/health/ready` builder, SQL `sp_getapplock` `IDistributedWorkerLock`, `AzureBlobMediaStorage`. | All 5 Host services |
| `Vispl.Platform.Mail.Client` *(extracted from `Vispl.HRManagement.Mail`)* | Generic `IEmailSender` HTTP client talking to `Vispl.MailSender` relay (HR-specific `CandidateMail` stays in HRMS). | Commerce, RetailCore, HRMS, FinSys |

---

## 3. Target Project Layout Inside `kapson.com` (`Vispl_Kapson.sln`)

Rather than deleting any of the 16 existing `Vispl_Kapson.*` projects, they evolve cleanly into deployable hosts sharing the existing layers:

| Existing Project (Retained!) | Target Evolution | Deployable Host Membership |
|---|---|---|
| `Vispl_Kapson.VO` | Retain pure retail domain VOs (`PspdMetricVO`, `ReplenishmentDecisionVO`, `BrandPurchaseBillVO`, `DiscountRuleCheckVO`) | Shared by RetailCore & Commerce |
| `Vispl_Kapson.Resx` | Retain shared labels | Shared by UI projects |
| `Vispl_Kapson.Contracts` | Retain storefront, enterprise portal & caching DTOs; reference `Vispl.Platform.Contracts` | Shared across `Vispl_Kapson.*` |
| `Vispl_Kapson.Identity` | Split cleanly into **Enterprise IdP** (`Vispl_Kapson.Identity.Enterprise`) & **Customer Auth** (`Vispl_Kapson.Identity.Customer`) | `Vispl.Identity.Host` (Enterprise) · `Vispl_Kapson.Commerce.Host` (Customer) |
| `Vispl_Kapson.DL.ITF` / `Vispl_Kapson.DL` | Keep Storefront (`StorefrontDbContext`) & ERP (`ErpDbContext`) clearly separated inside `Storefront/` and `Enterprise/` folders (extract into separate assemblies in Phase 2) | `Commerce.Host` (`Storefront`) · `RetailCore.Host` (`Enterprise`) |
| `Vispl_Kapson.BM.ITF` / `Vispl_Kapson.BM` | Keep `StorefrontManager` + add `HrmsCareersManager` separately from `EnterprisePortalManager` | `Commerce.Host` · `RetailCore.Host` |
| `Vispl_Kapson.UIVM` / `Vispl_Kapson.UI` | Split Razor areas into `Storefront.UI` (`kapson.com`) and `Management.UI` (`/kapmanage` 16 portals) so storefront deploys never recycle `/kapmanage` | `Commerce.Host` (`Storefront.UI`) · `RetailCore.Host` (`Management.UI`) |
| `Vispl_Kapson.Api` | Split into Storefront/Customer API (`/api/store/v1/*`) and Retail Core API (`/api/retail/v1/*`) — removing the `/api/mobile/v1/auth` collision with HRMS! | `Commerce.Host` · `RetailCore.Host` |
| `Vispl_Kapson.Worker` | Add `UPDLOCK, READPAST` / `sp_getapplock` + Outbox HTTP delivery to Commerce/FinSys/Identity | `RetailCore.Worker` (or hosted inside `RetailCore.Host` initially) |
| `Vispl_Kapson.Composition` / `Host` | Start with 1 host (`Vispl_Kapson.Host`) + add thin host entry points `Vispl_Kapson.Commerce.Host`, `Vispl_Kapson.RetailCore.Host`, `Vispl.Identity.Host`, `Vispl.Gateway.Host` incrementally per Phase 1–3! | Incremental host extraction |
| `Vispl_Kapson.Mobile.Client` | Retain & extend typed SDK for future Retail Ops / Touch POS / Customer apps | Future Kapson Retail Mobile Apps |

---

## 4. Target Refactoring Inside `kapson_hrms` (`Kapson.HRManagement.sln`)

| HRMS Project | Action | Purpose |
|---|---|---|
| `Vispl.HRManagement.Contracts` | **Publish as versioned NuGet** | Share `PublicOpeningSummaryDto`, `HrPermissionCatalog`, `EmployeeLifecycleEvents` cleanly without copying code. |
| `Vispl.HRManagement.BM` | **Extract `SyncfusionExcelExporter`** → `Vispl.HRManagement.Export.Syncfusion` *(optional)* | Decouples core HR logic from commercial Syncfusion licensing when consumed headlessly. |
| `Vispl.HRManagement.DL` | **Add `AzureBlobMediaStorage` + `LocationCode`/`CostCentreCode` on `PayrollLines` + `OutboxMessages`** | Enables multi-instance Azure scale & FinSys store-level payroll costing. |
| `Vispl.HRManagement.Composition` | **Split `AddHrManagement()` & remove Kapson dev seeding (`mgr.vikram`) from core** | Clean `AddHrManagementCoreData()`, `AddHrManagementCoreBusiness()`, `AddHrStandaloneIdentity()`, `AddHrFederatedIdentity()`, `AddHrWorkers()`. |
| `Vispl.HRManagement.Api` | **Add `GET /api/public/v1/openings` + fix `BuildServiceProvider()`** | Powers native `kapson.com/careers` with zero code duplication; preserves 100% of `/api/mobile/v1/*` and `/hubs/hr`. |
| `Vispl.HRManagement.Worker` | **Add SQL `sp_getapplock` + `Workers:Enabled` flag** | Safe horizontal scaling without duplicate attendance-close or movement sweeps. |
| `Vispl.HRManagement.Mobile` & `EmployeeApp` | **Keep intact** — update `DefaultBaseAddress` from `trycloudflare.com` to `https://hr.kapson.com` | Zero rewrite of existing MAUI apps! |
| `Vispl.HRManagement.MailSender` / `MailReceiver` | **Retain as standalone shared mail relay** | Reused across all 5 Kapson/VISPL services! |
