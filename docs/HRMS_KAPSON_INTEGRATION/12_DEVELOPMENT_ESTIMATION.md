# 12 — Integration Time & Effort Estimation

All estimates reflect **working days (8h/day)** of engineering, code review, automated testing, and staging verification, calibrated directly against the audited codebases (`446` HRMS files, `79` Kapson ERP files, `35` EF migrations, `2` MAUI apps).

---

## 1. Effort Breakdown by Workstream (1 Developer vs. 3-Developer Team)

*3-Developer Team Composition Assumed: 1 Senior Backend/Auth Architect (.NET/EF/OIDC), 1 Full-Stack Blazor/API Developer, 1 Mobile/QA/DevOps Engineer (~2.2–2.4× parallel speedup after coordination overhead, not a naive 3×).*

| # | Workstream | Lightly Coupled *(Option A — API/Deep-Link)* | Moderately Coupled *(Recommended — Federated + Option C Libraries)* | Deeply Coupled *(Option B — Single-Host Monolith)* |
|---|---|---|---|---|
| 1 | **Basic Careers Integration** *(config deep-links + `GET /api/public/v1/openings` + cached `/careers` listing)* | 1 dev: **2–3 d**<br>3 devs: **2 d** | 1 dev: **3–4 d**<br>3 devs: **2–3 d** | 1 dev: **5–7 d**<br>3 devs: **3–4 d** |
| 2 | **Native Careers Frontend** *(`/careers/{slug}`, `/careers/{slug}/apply` multipart BFF proxy, validation, confirmation, `/onboarding` handoff + SEO)* | 1 dev: **5–7 d**<br>3 devs: **3–4 d** | 1 dev: **6–8 d**<br>3 devs: **3–4 d** | 1 dev: **8–11 d**<br>3 devs: **4–6 d** |
| 3 | **Selected Admin Component Integration** *(Kapmanage control-plane sync for Accounts, Roles, `HrPortalEnabled`, Org Masters, Audit aggregation)* | 1 dev: **5–8 d**<br>3 devs: **3–4 d** | 1 dev: **8–12 d**<br>3 devs: **4–6 d** | 1 dev: **15–22 d** *(CSS/route/Nav rewrite across 16 pages)*<br>3 devs: **8–11 d** |
| 4 | **Shared Enterprise Authentication** *(OIDC/SSO federation, `EmployeeNumber` link, §4.4 non-name policy, live termination revocation, 3-zone isolation)* | 1 dev: **6–9 d** *(token exchange / provisioning sync)*<br>3 devs: **4–5 d** | 1 dev: **10–14 d** *(full OIDC SSO + standalone mode flag)*<br>3 devs: **5–7 d** | 1 dev: **20–30 d** *(merging `AdminUser`/`EnterpriseUser`, cookies, policies, Data Protection PII re-encryption)*<br>3 devs: **10–15 d** |
| 5 | **HRMS Library Modularisation** *(split `Composition`, strip Kapson dev seeders from core, extract `Contracts`/`Public.Client`/`Syncfusion` adapter, SQL worker lock, Azure Blob `IMediaStorage`)* | 1 dev: **2–3 d** *(Blob + worker lock only)*<br>3 devs: **1–2 d** | 1 dev: **8–12 d**<br>3 devs: **4–6 d** | 1 dev: **16–24 d**<br>3 devs: **8–12 d** |
| 6 | **Database & Master-Data Mapping** *(canonical `StoreCode`/`DepartmentCode`/`CostCentre` sync, `PayrollLine` `LocationCode`+`CostCentre` EF migration, Outbox/Inbox tables, FinSys contract prep)* | 1 dev: **4–6 d**<br>3 devs: **2–3 d** | 1 dev: **7–10 d**<br>3 devs: **4–5 d** | 1 dev: **14–20 d** *(multi-context migration harmonization + cross-table refactors)*<br>3 devs: **7–10 d** |
| 7 | **Mobile App Compatibility** *(migrate off `trycloudflare.com` to `hr.kapson.com`, verify `Mobile` + `EmployeeApp` + SignalR `/hubs/hr` + tenant discovery + termination revoke)* | 1 dev: **2–4 d**<br>3 devs: **2 d** | 1 dev: **3–5 d**<br>3 devs: **2–3 d** | 1 dev: **10–15 d** *(route refactor, token contract rework, full APK rebuild/QA)*<br>3 devs: **5–8 d** |
| 8 | **Full Integration, Security & Regression Testing** *(xUnit contract tests, RBAC/isolation pen-checks, failover drills for all 13 scenarios, staging UAT)* | 1 dev: **5–7 d**<br>3 devs: **3–4 d** | 1 dev: **7–10 d**<br>3 devs: **4–5 d** | 1 dev: **15–22 d**<br>3 devs: **8–11 d** |
| | **TOTAL EFFORT** | **1 Dev: 31–47 days** (~6–9 wks)<br>**3 Devs: 20–26 days** (~4–5 wks) | **1 Dev: 52–75 days** (~10–15 wks)<br>**3 Devs: 28–39 days** (~6–8 wks) | **1 Dev: 103–151 days** (~21–30 wks)<br>**3 Devs: 53–77 days** (~11–15 wks) |

---

## 2. Critical Path, Assumptions & Blockers

### Assumptions
1. **No Rewrite of HR Core or Mobile UI:** All 26 HR Portal pages, 8-section Employee Master, Candidate Onboarding (1,381 LOC), and both MAUI apps are reused intact.
2. **FinSys Scope Excluded from Totals Above:** Totals cover defining & publishing `Vispl.Finance.Integration.Contracts` + HRMS Outbox/snapshot readiness (Workstream #6); building VISPL FinSys itself is a separate project.
3. **Azure Hosting Already Provisioned:** Existing `rg-kapson-platform-dev` SQL/Storage/Key Vault infrastructure is available for staging; adding a second Linux App Service for `Vispl.HRManagement.Host` takes <1 day in Bicep.

### Key Blockers & Dependencies (Must Resolve Before Phase 2)
1. **Permanent HRMS HTTPS Domain (`hr.kapson.com`):** Moving off ephemeral `*.trycloudflare.com` is a hard prerequisite for production Careers API calls, candidate email activation links (`MailSettings.PublicBaseUrl`), and MAUI APK builds.
2. **Syncfusion License Key Governance:** Both `Vispl.HRManagement.BM` (`XlsIO`) and `EmployeeApp` (`Syncfusion.Maui.*`) require `SYNCFUSION_LICENSE_KEY` in Key Vault / CI secrets to suppress trial watermarks.
3. **Store Code Alignment Sign-Off from Kapson Finance & HR:** Business sign-off is required to replace HRMS region codes (`CHD_MOH`) with canonical store/unit codes (`STR-CHD-01`, `STR-CHD-02`, `HQ-CHD-01`, `DC-LDH-01`) and map Cost Centres before freezing `PayrollLineEntity` schema additions.
4. **Kapson `Vispl_Kapson` EF Core Migration Cutover:** Before production launch, `Vispl_Kapson` should transition from `EnsureCreatedAsync()` to formal EF Core Migrations (matching `Vispl.HRManagement`'s 35-migration discipline) to ensure auditable schema rollouts.
