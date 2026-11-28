# 01 — Git and Codebase Audit

## 1. Repository Audit: VISPL HRMS (`kapson_hrms`)

- **Local Git Root:** `F:\projects\deploymentadvancekapson\kapson` (`.git` resides at root; .NET solution resides nested at `F:\projects\deploymentadvancekapson\kapson\kapson\Kapson.HRManagement.sln`)
- **Remote (`origin`):** `https://github.com/codingnoobno1/kapson_hrms.git`
- **Verification Commands Executed:** `git fetch --all --prune`, `git ls-remote origin`, `git branch -a -vv`, `git status --short`, `git rev-list --left-right --count HEAD...origin/main`

### 1.1 Branch, Commit & Diff Verification `[VERIFIED]`

| Check | Result |
|---|---|
| **Current Local Branch** | `main` |
| **Local `HEAD` SHA** | `11734cf3e6ce6c95dcc4274e35b9c3d694daeecd` |
| **Remote `origin/main` SHA** | `11734cf3e6ce6c95dcc4274e35b9c3d694daeecd` |
| **Local vs. Remote Delta** | `0 ahead / 0 behind` — **local matches latest remote commit byte-for-byte** |
| **Available Branches (Local + Remote)** | Only `main` and `remotes/origin/main` (no feature branches or tags on remote) |
| **Modified / Staged Tracked Files** | **0** (working tree for tracked HRMS source is 100% clean) |
| **Untracked Paths** | Only `docs2/` (5 planning Markdown files + 30 reference UI screenshots — does not touch any `.cs`, `.razor`, `.csproj`, or SQL code) |
| **Does Local Contain Newer Functionality?** | **No.** Local `HEAD` is identical to `11734cf` on GitHub. |

### 1.2 HRMS Commit History (`main`, oldest → newest) `[VERIFIED]`
1. `170febc` — Initial commit: Kapson HRMS source, mobile app and scope docs
2. `3bbac85` — Update HRMS backend, mobile apps, and seed data
3. `6ed3cfa` — Update Kapson HRMS backend, DB integrity, MAUI apps, HR toast UI, and deploy scripts
4. `4f788de` — Add Employees Explorer and 8-section Employee Workspace with EF migration
5. `11734cf` — Upgrade candidate onboarding to 8-section Employee Master, backfill existing data, add interactive org chart and employee card view

### 1.3 HRMS Solution Inventory (`Kapson.HRManagement.sln`) `[VERIFIED]`
- **Total `.csproj` discovered under `F:\projects\deploymentadvancekapson\kapson\kapson`:** **24 projects** (22 core `Vispl.HRManagement.*` projects + 2 utility tools under `tools/`: `DemoDataRefresh`, `OnboardEmployee`)
- **Runtime / SDK:** `.NET 9.0` (`net9.0`, plus `net9.0-android` / MAUI multi-target for `Mobile` and `EmployeeApp`), EF Core `9.0.14`, ASP.NET Core Identity `9.0.14`, JwtBearer `9.0.14`.
- **Third-Party Commercial Dependency:** `Syncfusion.XlsIO.Net.Core@34.2.7` in `Vispl.HRManagement.BM` and `Syncfusion.Maui.*@34.2.7` in `Vispl.HRManagement.EmployeeApp` (license read via `Syncfusion:LicenseKey` / `SYNCFUSION_LICENSE_KEY`).
- **Empty / Stub Projects Found:**
  - `Vispl.HRManagement.UIVM` — **0 `.cs` files** `[INCOMPLETE]`
  - `Vispl.HRManagement.Resx` — **0 `.cs` files** `[INCOMPLETE]`
- **Non-Code Artifacts Present in Repo Root:** `kapsonmail.rar` (910 KB), `structure.md` (canonical N-tier layering rules), `SQL-SERVER-LOCAL.md`, `create.bat`, `clean-for-zip.ps1`.

---

## 2. Repository Audit: Kapson Retail ERP (`kapson.com`)

- **Local Git Root:** `F:\projects\deploymentadvancekapson\kapson.com`
- **Remote (`origin`):** `https://github.com/codingnoobno1/kapson.com.git`
- **Remote State (`git ls-remote origin`):** Empty remote repository (0 commits pushed yet).
- **Local Git State:** Previously on unborn `main` with untracked `Vispl_Kapson.*` solution files; switched cleanly to audit branch **`audit/hrms-kapson-integration`** prior to creating `docs/HRMS_KAPSON_INTEGRATION/`. Zero commits pushed; zero code files modified.

### 2.1 Kapson ERP Solution Inventory (`Vispl_Kapson.sln`) `[VERIFIED]`
- **Total Projects:** **16 canonical N-tier `Vispl_Kapson.*` projects**, matching the `Vispl.HRManagement` layering standard (`structure.md`):
  - `Vispl_Kapson.VO`, `Vispl_Kapson.Resx`, `Vispl_Kapson.Contracts`
  - `Vispl_Kapson.DL.ITF`, `Vispl_Kapson.DL`
  - `Vispl_Kapson.BM.ITF`, `Vispl_Kapson.BM`
  - `Vispl_Kapson.Identity`
  - `Vispl_Kapson.UIVM`, `Vispl_Kapson.UI`
  - `Vispl_Kapson.Api`, `Vispl_Kapson.Mobile.Client`
  - `Vispl_Kapson.Worker`, `Vispl_Kapson.Composition`, `Vispl_Kapson.Host`, `Vispl_Kapson.Tests`
- **Build & Test Baseline (Pre-Audit):** `0` warnings, `0` errors; `11/11` xUnit tests passing.
- **Live Azure Dev Deployment (`rg-kapson-platform-dev`, `centralindia`):** App Service `app-kapson-dev-um4u7q` connected to 4 physically separated Azure SQL DBs (`KapsonEnterpriseAuthDb`, `KapsonCustomerAuthDb`, `KapsonStoreDb`, `KapsonErpDb`), Key Vault, Storage, Log Analytics & Application Insights.

---

## 3. Side-by-Side Maturity & Code Footprint Comparison

| Dimension | `Vispl.HRManagement` (HRMS) | `Vispl_Kapson` (Retail ERP + Storefront) |
|---|---|---|
| **Code Files (`.cs` + `.razor`)** | ~446 files (excluding `bin`/`obj`) | ~79 files (excluding `bin`/`obj`) |
| **Database Schema Maturity** | **35 EF Core Migrations** (`6` Identity + `29` HR domain), 60+ tables, SQL FKs (`RESTRICT`) & `CHECK` constraints `[VERIFIED]` | **4 separated DBs** using `EnsureCreatedAsync()` + idempotent SQL DDL upgrades; no EF migrations yet `[VERIFIED / PHASE-1]` |
| **Web Portals** | Platform Admin (`/admin/*`, 16 pages), HR Portal (`/hr/*`, 26 pages), Public Careers (`/kapson_home`, `/kapson/careers*`, 6 pages), Candidate Onboarding (`/onboarding`, 1,381 LOC) `[VERIFIED]` | Public Storefront (`kapson.com`, 10 pages), `/kapmanage` Hub + Admin (7 pages) + 15 operational portal routes in `PortalWorkspace.razor` `[VERIFIED / PHASE-1]` |
| **REST & Mobile APIs** | 16 API controller files (`/api/mobile/v1/*`, `/api/public/v1/*`, `/api/candidate/v1/*`, SignalR `/hubs/hr`), 27 implemented mobile services + 18 `NotReadyProxy` stubs `[VERIFIED + INCOMPLETE]` | Storefront & Customer Mobile APIs (`/api/store/v1/*`), Enterprise Mobile Token API (`/api/mobile/v1/auth/token`), DB-gated `MobileChannelGateMiddleware` `[VERIFIED]` |
| **Mobile Apps** | 2 full .NET MAUI apps (`Vispl.HRManagement.Mobile` 51 files, `Vispl.HRManagement.EmployeeApp` 43 files) + `Mobile.Client` SDK `[VERIFIED]` | Typed `Vispl_Kapson.Mobile.Client` HTTP SDK stub (1 file); no MAUI app head yet `[PROPOSED]` |
| **Mail Subsystem** | `Mail` client + standalone `MailSender` relay + standalone `MailReceiver` test inbox `[VERIFIED]` | Not yet implemented `[PROPOSED]` |
| **Background Workers** | `AttendanceDayCloseWorker` (1h), `OverdueMovementWorker` (10m) — no distributed lock `[VERIFIED]` | `OutboxAndAlertsWorker` (processes `integration.OutboxMessages`) `[VERIFIED]` |

---

## 4. Key Codebase Discrepancies Identified Early
1. **Bottom-Layer Dependency Inversion:** In HRMS, `VO → Contracts` (`Vispl.HRManagement.VO` references `Contracts`). In `Vispl_Kapson`, `Contracts → VO` (`Vispl_Kapson.Contracts` references `VO`). Any shared library must enforce one consistent leaf rule (pure `Contracts` with zero internal refs).
2. **Hardcoded Tenant Assumptions in HRMS Composition:** `Vispl.HRManagement.Composition\Shared\HrManagementComposition.cs` (`L93-L385`) embeds Kapson-specific dev users (`mgr.vikram`, `emp.rohan`) and Kapson notification seed text directly inside the shared `Composition` assembly, violating both multi-tenant VISPL cleanliness and Kapson's §4.4 Non-Name Username policy.
3. **Active `NotReadyProxy` Surfaces:** 18 interfaces in `Vispl.HRManagement.BM\Mobile\MobileBusinessServiceCollectionExtensions.cs` are registered via `AddNotReady<T>()` and return HTTP `501 Not Implemented` at runtime — important when scoping what HRMS truly provides today versus what is roadmap.
