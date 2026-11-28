# 13 — Phased Implementation Plan & Validation Gates

Every phase below is independently deployable, reversible via configuration flags, and preserves **100% standalone VISPL HRMS compatibility** for other clients.

---

## Phase 0 — Smallest Validating Proof of Concept (Week 1 · 3–5 Days · 1 Dev)
**Goal:** Prove cross-app modular integration end-to-end with minimum blast radius and zero auth/DB disruption.

- **HRMS (`kapson_hrms`, ~15 lines):** Add `GET /api/public/v1/openings?tenant={tenant}` to `PublicApplyController.cs` backed by `IJobOpeningService.GetPublishedAsync`, omitting internal salary fields and expired openings.
- **Kapson (`kapson.com`):**
  - Add `IHrmsCareersGateway` (`Vispl_Kapson.DL.ITF`) + `HrmsCareersHttpGateway` (`Vispl_Kapson.DL`) behind `IAppCache` (3-min TTL + automatic fallback to `KapsonStoreDb` on outage).
  - Upgrade `/careers` to show live HRMS openings, and add native `/careers/{slug}` + `/careers/{slug}/apply` pages forwarding `multipart/form-data` directly to HRMS `POST /api/public/v1/openings/{slug}/apply?tenant=kapson`.
  - Link `"Track My Application"` cleanly to `{HrmsPublicUrl}/onboarding?tenant=kapson`.
- **Exit Gate:**
  - HR publishes a test job in HRMS → appears on `kapson.com/careers` within TTL.
  - Candidate submits résumé on `kapson.com/careers/{slug}/apply` → appears immediately in HRMS `HrRecruitment.razor` + receives activation email.
  - Stop HRMS temporarily → `kapson.com/careers` stays `200 OK` (cached fallback) and `kapson.com` checkout/POS remain 100% unaffected.

---

## Phase 1 — Production-Hardening HRMS Host & Mobile Continuity (Weeks 2–3 · 1–2 Weeks)
**Goal:** Eliminate single-node traps and ephemeral tunnels before Enterprise Auth or multi-store rollout.

- Deploy `Vispl.HRManagement.Host` on dedicated Azure App Service (`https://hr.kapson.com`) with `/health/live` & `/health/ready` probes and Azure Key Vault Data Protection ring (`ApplicationName = "Vispl.HRManagement"`).
- Implement `AzureBlobMediaStorage : IMediaStorage` so résumés & employee documents work across multiple instances (keep `LocalMediaStorage` for local dev).
- Add SQL `sp_getapplock` distributed lock + `Workers:Enabled` toggle to `AttendanceDayCloseWorker` and `OverdueMovementWorker`.
- Fix `services.BuildServiceProvider()` anti-pattern in `MobileApiServiceCollectionExtensions.cs:L58`.
- Update `MobileApiOptions.DefaultBaseAddress` from `trycloudflare.com` to `https://hr.kapson.com` and verify both `Vispl.HRManagement.Mobile` and `Vispl.HRManagement.EmployeeApp` + SignalR `/hubs/hr` end-to-end.
- **Exit Gate:** Existing MAUI HR & Employee apps sign in, punch attendance, receive SignalR updates, and download media across 2 HRMS instances with zero duplicate worker runs.

---

## Phase 2 — HRMS Library Modularisation & Master-Data Alignment (Weeks 4–5 · 2 Weeks)
**Goal:** Cleanly package reusable Option C libraries without breaking standalone VISPL customers.

- Refactor `Vispl.HRManagement.Composition`:
  - Move Kapson-hardcoded `LinkHrAccountsToEmployeesAsync` (`mgr.vikram`, `emp.rohan`, Kapson notifications) out of `Composition` into an optional `Seed:KapsonDemo` dev tool.
  - Split registration into composable `AddHrManagementCoreData()`, `AddHrManagementCoreBusiness()`, `AddHrStandaloneIdentity()`, `AddHrWorkers()`, and optional `Vispl.HRManagement.Export.Syncfusion`.
- Publish internal NuGet packages (e.g., GitHub Packages / Azure Artifacts):
  - `Vispl.HRManagement.Contracts` (includes `HrPermissionCatalog`)
  - `Vispl.HRManagement.Public.Client` (typed public careers SDK)
  - `Vispl.Finance.Integration.Contracts` (zero-dependency FinSys posting contracts)
- Add 1 EF migration in HRMS adding `LocationCode` + `CostCentreCode` + `AccountingStatus` snapshots to `PayrollLineEntity`/`PayrollRunEntity` + `integration.OutboxMessages` table.
- Synchronize canonical Kapson Store (`STR-*`, `HQ-*`, `DC-*`) and Department/CostCentre codes from Kapmanage → HRMS `platform.MasterOptions`.
- **Exit Gate:** Standalone HRMS builds & passes all tests with zero Kapson dependency; `PayrollLines` capture immutable `LocationCode` and `CostCentreCode` at payroll generation.

---

## Phase 3 — Enterprise Control Plane & Federated SSO (`/kapmanage` × HRMS) (Weeks 6–7 · 2 Weeks)
**Goal:** Unify Enterprise identity, account provisioning, and termination kill-switch while keeping Customer & Candidate zones strictly isolated.

- Add `EmployeeNumber` column to `EnterpriseUser` (`KapsonEnterpriseAuthDb`).
- Wire Kapmanage `/kapmanage/admin/accounts` & `/tenants` as Enterprise Control Plane:
  - Creating/updating/revoking an HR or Employee user in `/kapmanage` syncs `IsActive`, `MobileAccessEnabled`, `EmployeeNumber`, and HR roles to HRMS via signed internal API + Outbox.
  - Toggling `HrPortalEnabled` in `/kapmanage/admin/tenants` propagates immediately to HRMS `platform.Tenants.HrPortalEnabled`.
  - Aggregated Audit Log in `/kapmanage/admin/audit` displays both Kapmanage and HRMS identity audit events.
- Wire HRMS Outbox events (`EmployeeHired`, `EmployeeTransferred`, `EmployeeTerminated`) → Kapmanage consumer so:
  - New hires auto-receive §4.4 non-name IDs (`KPS-EMP-XXXX`) scoped to their assigned store.
  - Store transfers automatically shift POS/Ops `AllowedStoreCodes`.
  - Terminations revoke all web cookies and mobile refresh token families within seconds.
- Enable optional OIDC SSO (`Auth:Mode = Federated`) from Kapson Enterprise IdP into `/hr` so staff clicking `/kapmanage/hr` enter the HR Web Portal seamlessly without a second password prompt (while `Auth:Mode = Standalone` remains intact for other VISPL clients).
- **Exit Gate:** End-to-end test of Hire → POS login → Store Transfer → Termination revocation passes with zero stale permissions; rollback to `Auth:Mode = Standalone` verified in <5 minutes.

---

## Phase 4 — Single-Domain UX & FinSys Payroll Integration Readiness (Week 8+ · Optional / When FinSys Starts)
- Place Azure Front Door (Bicep module already authored!) in front of `kapson.com` and `hr.kapson.com` so `/onboarding*` and `/api/candidate/v1/*` present seamlessly under `kapson.com` without moving candidate auth into Zone A.
- Wire HRMS Payroll Approval & Loan Disbursement to emit balanced `JournalBatchEnvelope` messages to `integration.OutboxMessages` targeting `IAccountingJournalPublisher` once VISPL FinSys ingestion endpoints are provisioned.
