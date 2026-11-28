# 00 — Executive Summary: Kapson Retail ERP × VISPL HRMS Modular Integration Audit

**Audit Date:** 2026-11-28  
**Audit Branch (`kapson.com`):** `audit/hrms-kapson-integration` *(no source code, database, or deployment modified)*  
**HRMS Baseline Audited:** `kapson_hrms` (`F:\projects\deploymentadvancekapson\kapson`) — `main` @ `11734cf3e6ce6c95dcc4274e35b9c3d694daeecd` (verified identical to `origin/main`)  
**Kapson ERP Baseline Audited:** `kapson.com` (`F:\projects\deploymentadvancekapson\kapson.com`) — `Vispl_Kapson.sln` (16-project N-tier solution, 16 `/kapmanage` portals, 4-DB Azure SQL layout)

---

## 1. Verdict at a Glance

| Question | Code-Verified Verdict |
|---|---|
| **How reusable is `Vispl.HRManagement` today?** | **Partially reusable (Tiered):** Bottom contract/domain layers (`Contracts`, `VO`, `BM.ITF`, `DL.ITF`, `Mobile.Client`, `MailSender`, `MailReceiver`) are clean libraries. However, `Composition`, `Identity`, `Api`, `UI`, and `Worker` are **application-coupled** and **cannot be dropped directly into `Vispl_Kapson.Host`** without causing immediate startup exceptions, route collisions, CSS/layout clashes, and PII decryption failures. |
| **Can we do a single-process monolith merge (Option B)?** | **Not recommended.** Hard collisions exist across `Identity.Application` cookies, `UserManager<AdminUser>` vs `EnterpriseUser`, `/api/mobile/v1/auth/*` routes, global `IAuthorizationPolicyProvider`, `site.css` + `/admin/*` Blazor routes, `DataProtection` PII keys, and failure blast radius (POS/storefront traffic vs. Payroll/HR). |
| **Recommended Architecture** | **Federated Modular Platform (Option A Runtime Topology + Selective Option C Reusable Libraries):** Keep `Vispl.HRManagement.Host` as an independently deployable runtime serving the HR Web Portal, Recruitment/Onboarding backend, and existing MAUI Mobile Apps; extract/modularize versioned shared libraries (`Contracts`, `PublicCareers.Client`, `Accounting.Contracts`, `Auth` token conventions); federate identity via OIDC/SSO + Enterprise IdP; deliver native `kapson.com/careers` via server-side BFF over HRMS `/api/public/v1/*`. |
| **Smallest Validating Proof of Concept (PoC)** | **Native `kapson.com/careers` + Live HRMS Headless ATS Federation (3–5 days, 1 dev):** Add one ~15-line `GET /api/public/v1/openings?tenant=kapson` endpoint to `PublicApplyController.cs` in HRMS; consume live openings + existing `GET /openings/{slug}` + `POST /openings/{slug}/apply` from `Vispl_Kapson` behind `IAppCache` with graceful fallback; hand off post-apply tracking to HRMS `/onboarding?tenant=kapson`. Validates cross-app HTTPS contract, DB isolation, caching, zero mobile impact, and multi-tenant VISPL reusability in under 1 week. |

---

## 2. Maturity Separation: Verified vs. Seeded Demo vs. Incomplete

Per Section 12 audit rules, every capability referenced across these 15 documents is classified explicitly:

| Classification | `Vispl.HRManagement` (HRMS) | `Vispl_Kapson` (Kapson Retail ERP) |
|---|---|---|
| **[VERIFIED] Production-Grade Code** | 35 EF Core migrations (`HrManagementDbContext` + `AdminIdentityDbContext`), FK/CHECK SQL integrity, 8-section Employee Master, Attendance/Leave/Shift/Movement/On-Duty/GatePass, Payroll runs & bank batches, Loans/Advances, Public Apply + Resume Upload + Candidate Onboarding (`/onboarding`), `MobileTokenService` refresh-token family rotation, MAUI HR & Employee apps + SignalR `/hubs/hr`, standalone `MailSender`/`MailReceiver`. | 16-project N-tier `Vispl_Kapson.sln` (`0` warnings, `11/11` tests), 2-Zone / 4-DB physical separation live on Azure SQL, minimalist mobile-responsive `kapson.com` storefront (`/`, `/shop`, `/search`, `/brands`, `/b/{slug}`, `/product/{sku}`, `/bag`, `/stores`, `/careers`, `/account`), `/kapmanage` 16-portal RBAC hub, DB-gated `MobileChannelGateMiddleware`, Bicep IaC (`app-kapson-dev-um4u7q`). |
| **[SEEDED DEMO]** | `LinkHrAccountsToEmployeesAsync` in `HrManagementComposition.cs` (`mgr.vikram`, `emp.rohan`, hardcoded Kapson notifications), `WorkforceSampleSeeder`, `MobileAppSampleSeeder`, `EmployeeAndCandidateUpgradeSeeder`, JSON seed packs in `SeedData/`. | `StorefrontSeeder` (5 brands, 6 stores, 18 SKUs, 4 static `CareerOpenings`), `ErpSeeder` (seeded sample datasets across 13 Scope Doc portal schemas), 15 dev portal accounts when `Seed:DemoAccounts=true`. |
| **[INCOMPLETE / NOT-READY STUB]** | `Vispl.HRManagement.UIVM` (0 files), `Vispl.HRManagement.Resx` (0 code files), 4 empty `Add*Identity` module methods, 18 mobile business interfaces still backed by `NotReadyProxy` (HTTP 501) in `MobileBusinessServiceCollectionExtensions.cs` (Requisitions, Offers, Reimbursements, Benefits, Offboarding, Sync, ProtectedFiles, etc.), `LocalMediaStorage` (single-node local disk), no distributed locks on workers, `MobileApiOptions.DefaultBaseAddress` hardcoded to `trycloudflare.com`. | `EnsureCreatedAsync()` + idempotent SQL DDL instead of EF Core migrations; `/kapmanage/hr` is currently a bridge summary workspace rather than full HR operations; POS/ERP/FinSys portals are Phase-1 interactive operational slices rather than full accounting ledgers; Redis/AKS/VMSS/Front Door Bicep flags provisioned-ready (`false` by default). |
| **[PROPOSED]** | `GET /api/public/v1/openings` list endpoint, modular `AddHrManagementCore()` split, Azure Blob `IMediaStorage`, OIDC/SSO trust with Kapson Enterprise IdP, `IPayrollAccountingFeed` + `HrOutbox` for FinSys, distributed worker lease. | `IHrmsCareersGateway` + native `/careers/{slug}` & `/careers/{slug}/apply`, centralized `/kapmanage` Enterprise SSO + user provisioning sync to HRMS, canonical Store/CostCentre/Department cross-reference registry, FinSys journal ingestion contract. |

---

## 3. Top 6 Architectural & Connectivity Risks

1. **Hard Auth & Route Collisions (Blocker for In-Process Hosting):** Both apps register `Identity.Application` cookie scheme, `UserManager<T>` on `identity.Users`, `/api/mobile/v1/auth/token`, and `HrPortal` policy with incompatible semantics.
2. **Data Protection PII Decryption Lock-In:** `DataProtectionSensitiveValueProtector` encrypts `EmployeeStatutory.AadhaarProtected` and `MailSettings.ProtectedApiKey` under `ApplicationName="Vispl.HRManagement"`. Reading HRMS tables from another host without identical key rings throws `CryptographicException`.
3. **Store / Location / CostCentre Identifier Drift:** HRMS uses region codes (`CHD_MOH`, `CHANDIGARH`) and omits `LocationCode`/`CostCentre` snapshots on `PayrollLineEntity`, whereas Kapson Retail ERP uses store codes (`STR-CHD-01`, `STR-CHD-02`). This directly impacts FinSys store-wise payroll costing and employee store transfers.
4. **Username Policy Divergence (§4.4):** Kapson ERP enforces non-name IDs (`KPS-EMP-1501`), whereas HRMS dev seeders create name-based usernames (`mgr.vikram`, `emp.rohan`) and `EmployeeApp` expects `AllowedPortals = ["Employee", "Candidate", "Hr"]` over `api/mobile/v1/auth/token`.
5. **Single-Instance Infrastructure Traps in HRMS:** `LocalMediaStorage` writes resumes/documents to local disk (`.data/media`), and `AttendanceDayCloseWorker` / `OverdueMovementWorker` run without distributed locking — both break under multi-instance horizontal scale or dual hosting.
6. **Ephemeral Tunnel Coupling on Mobile APKs:** `MobileApiOptions.DefaultBaseAddress` in `Vispl.HRManagement.Mobile.Client` currently points to `https://arnold-notes-relief-net.trycloudflare.com`. Moving HRMS behind a stable domain (`hr.kapson.com`) with backward-compatible `/api/mobile/v1/*` and `/hubs/hr` paths is mandatory before production mobile rollout.

---

## 4. Document Index (`docs/HRMS_KAPSON_INTEGRATION/`)

| # | Document | Primary Focus |
|---|---|---|
| 00 | `00_EXECUTIVE_SUMMARY.md` | High-level audit verdict, maturity classification, top risks & index |
| 01 | `01_GIT_AND_CODEBASE_AUDIT.md` | Git history, branch/remote comparison (`11734cf`), repo structure & file inventory |
| 02 | `02_PROJECT_DEPENDENCY_GRAPH.md` | Full direct & transitive dependency graphs (24 HRMS projects + 16 Kapson projects) |
| 03 | `03_INTEGRATION_OPTIONS_COMPARISON.md` | 12-dimension comparison of Options A, B, and C + evidence-backed selection |
| 04 | `04_LIBRARY_AND_MODULE_REUSABILITY.md` | Project-by-project reusability audit, Composition & Blazor UI decoupling audit |
| 05 | `05_AUTHENTICATION_AND_IDENTITY.md` | Deep conflict matrix: schemes, Identity, JWT, claims, policies, 3-zone isolation |
| 06 | `06_DATABASE_AND_MASTER_MAPPING.md` | DbContext/migration comparison, master-data gaps, FK/tenant/cross-DB rules |
| 07 | `07_ADMIN_FEATURE_MIGRATION.md` | Line-verified audit of all 16 HRMS Admin pages & Kapmanage vs. HR Portal boundary |
| 08 | `08_CAREERS_INTEGRATION.md` | Native `kapson.com/careers` design over headless HRMS `/api/public/v1/*` API |
| 09 | `09_MOBILE_COMPATIBILITY.md` | MAUI HR & Employee apps, `Mobile.Client`, SignalR `/hubs/hr`, zero-breakage plan |
| 10 | `10_FINSYS_CONNECTIVITY.md` | Non-circular Payroll/Loans/CostCentre integration contracts for future VISPL FinSys |
| 11 | `11_SCALABILITY_AND_FAILURE_SCENARIOS.md` | Detailed failure-mode analysis for all 13 enterprise resilience scenarios |
| 12 | `12_DEVELOPMENT_ESTIMATION.md` | Realistic effort matrix (1 dev vs. 3 devs; light/moderate/deep coupling) |
| 13 | `13_PHASED_IMPLEMENTATION_PLAN.md` | Gate-driven rollout from 1-week Careers PoC to full federated ERP + FinSys |
| 14 | `14_RECOMMENDED_TARGET_ARCHITECTURE.md` | Target blueprint, deployment topology, module boundaries & approval checklist |
