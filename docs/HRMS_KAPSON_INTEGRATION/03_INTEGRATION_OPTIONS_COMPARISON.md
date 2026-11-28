# 03 — Comparison of Three Integration Architectures

This evaluation compares **Option A**, **Option B**, and **Option C** strictly against code evidence audited in `Vispl.HRManagement` (`11734cf`) and `Vispl_Kapson` (`Vispl_Kapson.sln`), including compatibility with future **VISPL FinSys** integration.

---

## 1. Architecture Definitions

- **Option A — Independent HRMS with API Wrapper & SSO:** Keep `Vispl.HRManagement.Host` deployed as an independent web/API host serving HR Web Portal + Recruitment/Onboarding backend + existing MAUI Mobile Apps. Integrate `kapson.com` (native Careers) and `/kapmanage` (SSO, selected admin links/proxies, summary KPIs) strictly via versioned HTTP APIs and federated OIDC/JWT auth.
- **Option B — Full Source Integration (Combined Monolith):** Add HRMS projects into `Vispl_Kapson.sln`, refactor conflicting auth/DI/routes/CSS, and serve `kapson.com`, `/kapmanage`, HR Web Portal, and HR Mobile APIs from one combined ASP.NET Core Host process.
- **Option C — Reusable Modular Libraries (Configurable Host Composition):** Refactor HRMS into cleanly separated, versioned .NET NuGet/project libraries (`Contracts`, `Core.DL/BM`, `PublicCareers`, `Admin.Components`, `Accounting.Contracts`) with opt-in DI methods (`AddHrCore()`, `AddHrRecruitment()`, etc.) so the exact same business logic can run either inside a standalone HRMS host (for other VISPL clients) **or** be composed selectively inside a Kapson host / dedicated HR host.

---

## 2. Twelve-Dimension Evidence Matrix

| # | Evaluation Criterion | Option A: Independent HRMS + API/SSO | Option B: Full Source Monolith Merge | Option C: Reusable Modular Libraries (Federated Hosts + Shared Packages) |
|---|---|---|---|---|
| 1 | **Development Effort** | **Low (4–6 weeks).** Only ~15-line `GET /openings` endpoint in HRMS + BFF client + SSO bridge. | **Very High (14–22 weeks).** Must rewrite `HrIdentityExtensions`, merge `AdminUser`/`EnterpriseUser`, resolve `/api/mobile/v1/auth` collision, rewrite `AdminNav`/`site.css`, merge `Routes.razor` & Data Protection keys. | **Medium-High Phased (8–14 weeks total; Phase-1 PoC in 1 week).** Incremental extraction of contracts, modular DI split (`AddHrData`/`AddHrBusiness` by slice), and clean client/contract packages. |
| 2 | **Code Duplication** | **Low-Moderate.** Recruitment/HR logic stays 100% in HRMS; small DTO mirror in `kapson.com` unless `Contracts` package is shared. | **Zero initially, High drift over time.** Forking/modifying HRMS source inside Kapson breaks upstream sync with standalone VISPL HRMS. | **Zero.** Versioned `Vispl.HRManagement.Contracts` & `Vispl.HRManagement.Public.Client` consumed directly by both standalone HRMS and Kapson. |
| 3 | **Authentication Complexity** | **Moderate (Clean).** Keep 3 isolated zones via OIDC/SSO (Enterprise IdP issues tokens accepted by both Kapmanage and HRMS; Customer & Candidate stay separate). | **Extreme (Fragile).** Direct hard collisions on `Identity.Application` cookie, `UserManager<T>`, `HrPortal` policy, `tenant_key` vs `tenant_id`, and `MobilePermissionPolicyProvider`. | **Moderate (Cleanest Long-Term).** Extract shared token/claim contract (`Vispl.Platform.Auth.Contracts`); each host validates tokens from the central Enterprise IdP without sharing `IdentityDbContext` internals. |
| 4 | **Database Connectivity** | **Clean Isolation.** `VisplHRManagement` stays solely behind HRMS host; Zone A (`KapsonStoreDb`) never touches HR PII or Data Protection keys. | **High Risk.** Single host holds 5–6 `DbContext`s (`EnterpriseAuth`, `CustomerAuth`, `Store`, `Erp`, `HrManagement`, `AdminIdentity`); `DataProtection` app name conflicts break `AadhaarProtected` decryption. | **Clean Isolation.** HRMS libraries own `VisplHRManagement`; Kapson owns its 4 DBs; cross-domain data flows only via typed service/API/event contracts — never cross-DB joins. |
| 5 | **Performance & Memory** | **High Predictability.** Retail flash-sale traffic on `kapson.com` never contends with heavy Syncfusion Excel payroll exports or 60-table EF model caches in HRMS. | **Poor Under Peak Retail Load.** Blazor Server circuits for storefront + 16 portals + 26 HR pages + SignalR `/hubs/hr` + Syncfusion XlsIO all compete in one process memory pool. | **Optimal.** Run `Vispl_Kapson.Host` (Commerce + Kapmanage) and `Vispl.HRManagement.Host` (HR Portal + Mobile API) as separate runtime processes composed from shared modular libraries. |
| 6 | **Independent Scalability** | **Excellent.** Scale `kapson.com` aggressively for festival sales while keeping HRMS on modest B1/S1 compute. | **Impossible.** Scaling storefront forces scaling HR workers (`AttendanceDayCloseWorker` duplicate runs!) and HR Blazor circuits. | **Excellent.** Runtime boundaries stay independent while libraries are shared at build time; worker host can even run standalone (`Vispl.HRManagement.Worker.Host`). |
| 7 | **Failure Isolation** | **Strong.** An HRMS payroll migration or restart cannot take down `kapson.com` checkout or store Touch POS. | **None (Single Blast Radius).** Any unhandled crash, EF migration lock, or memory spike in HR kills POS & ecommerce globally. | **Strong.** Separate runtime hosts with circuit breakers + `IAppCache` fallback ensure POS and `kapson.com` keep running if HRMS is down. |
| 8 | **Deployment Complexity** | **Low.** Two existing App Services / containers deployed independently with zero downtime coupling. | **High.** Every HR tweak forces retesting and redeploying storefront + POS + 16 portals + mobile APIs simultaneously. | **Low-Moderate.** Standard NuGet/internal feed (or Git submodule/package ref) versioning + independent host CI/CD pipelines. |
| 9 | **Future FinSys Integration** | **Good.** FinSys consumes REST/Outbox feeds from both ERP and HRMS. | **Poor (Tight Monolith).** Adding a 3rd domain (`VISPL FinSys`) into one process compounds DI, EF, and auth collisions exponentially. | **Best-in-Class.** Shared `Vispl.Finance.Integration.Contracts` (`PayrollJournalPosting`, `LoanDisbursement`, `CostCentreLookup`) lets ERP, HRMS, and FinSys integrate with zero circular dependencies. |
| 10 | **Maintainability** | **High.** Small blast radius per team; HR team owns `kapson_hrms`, Retail team owns `kapson.com`. | **Low.** Merging 446 HRMS files + 79 Kapson files creates massive merge friction and cognitive load. | **Highest.** Strict library boundaries enforce clean architecture (`structure.md`) across all VISPL products. |
| 11 | **Mobile App Compatibility** | **100% Preserved (Zero Rewrite).** `Vispl.HRManagement.Mobile` & `EmployeeApp` keep calling `/api/mobile/v1/*` and `/hubs/hr` on HRMS untouched. | **High Breakage Risk.** `/api/mobile/v1/auth/token` collides directly with `Vispl_Kapson.Api`; `AllowedPortals` and JWT `tenant_id` contract risk silent breakage. | **100% Preserved.** Existing MAUI apps continue targeting HRMS host (`/api/mobile/v1/*` & `/hubs/hr`) with zero APK rewrite required during initial phases. |
| 12 | **Long-Term VISPL Product Reusability** | **Preserved** (HRMS untouched), though shared auth/FinSys patterns aren't yet packaged as VISPL platform libraries. | **Destroyed.** Kapson-specific ERP/storefront code leaks into HRMS, making it hard to sell standalone HRMS to non-Kapson VISPL customers. | **Maximum.** VISPL ships standalone HRMS to any client, standalone FinSys to any client, or composed Enterprise Suites (Kapson = Retail ERP + HRMS + FinSys) from the same versioned packages! |

---

## 3. Code-Evidence-Backed Recommendation

### Recommended Choice: **Phased Option A → Option C ("Federated Modular Platform")**
*(Deploy runtime-isolated hosts — Option A topology — while incrementally modularizing HRMS into clean reusable libraries — Option C packaging.)*

**Why the code forces this choice (not merely preference):**
1. **Six verified compile/runtime blockers disqualify Option B (In-Process Monolith):**
   - `IdentityConstants.ApplicationScheme` double-registration crash (`HrIdentityExtensions.cs:L74` vs `PlatformIdentityExtensions.cs:L22`).
   - Route collision on `POST /api/mobile/v1/auth/token` (`MobileAuthController.cs:L102` vs `Vispl_Kapson.Api`).
   - Global `IAuthorizationPolicyProvider` replacement (`MobileApiServiceCollectionExtensions.cs:L80`).
   - `DataProtectionSensitiveValueProtector` ciphertext incompatibility (`ApplicationName = "Vispl.HRManagement"` vs `"Vispl_Kapson"`).
   - Monolithic `Vispl.HRManagement.UI` RCL CSS collisions (both UI projects define `.admin-header`, `.admin-page`, `.vertex-login-*` in `site.css`) and hardcoded `/admin/*` navigation.
   - `AttendanceDayCloseWorker` & `OverdueMovementWorker` lack distributed locking, causing race conditions if scaled alongside `kapson.com`.
2. **Pure Option A alone leaves value on the table:** Without extracting versioned contract/client libraries and refactoring `Vispl.HRManagement.Composition` (to remove hardcoded Kapson seeders and separate `AddHrManagementData/Business` from `AddHrIdentity`/`AddHrWorkers`), every future VISPL module (especially **VISPL FinSys**) would face repeated integration glue work.
3. **Combining Option A's runtime isolation with Option C's library modularization** gives:
   - **Immediate value in Week 1** (Native `kapson.com/careers` calling HRMS `/api/public/v1/*`).
   - **Zero mobile breakage** (MAUI apps keep working untouched on stable HRMS URL).
   - **Zero blast radius** between POS/storefront and HR/Payroll.
   - **True VISPL multi-customer product reusability** across HRMS, Retail ERP, and FinSys.
