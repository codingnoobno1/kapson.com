# 09 — HRMS Integration Architecture (First Independent Domain Service)

Treats existing **`Vispl.HRManagement`** (`F:\projects\deploymentadvancekapson\kapson\kapson`, `main` @ `11734cf`) as **Domain Service #1** — preserving 100% of its verified functionality, existing MAUI mobile applications, and standalone VISPL multi-customer product capability while closing every conflict uncovered in `docs/HRMS_KAPSON_INTEGRATION/`.

---

## 1. Non-Negotiable Preservation Commitments `[VERIFIED]`

| Preserved HRMS Capability | Exact Codebase Asset Kept Intact |
|---|---|
| **Dedicated HR Web Portal (26 pages)** | `Vispl.HRManagement.UI\Components\Hr\Pages\*.razor` (Recruitment, 8-section Employee Master `HrEmployeeNew.razor`, Org Hierarchy, Attendance, Leave, Payroll Generate, Bank Accounts, Loans, Designations, Grade Salaries, 4 Excel Reports) |
| **HR Mobile App (MAUI)** | `Vispl.HRManagement.Mobile` (`AllowedPortals=["Hr"]`) calling `/api/mobile/v1/*` |
| **Employee Mobile App (MAUI + Syncfusion)** | `Vispl.HRManagement.EmployeeApp` (`AllowedPortals=["Employee","Candidate","Hr"]`) calling `/api/mobile/v1/*` & SignalR `/hubs/hr` |
| **Recruitment & Candidate Onboarding** | `PublicApplyController.cs`, `CandidateActivationController.cs`, `CandidateOnboardingController.cs`, `CandidateOnboarding.razor` (1,381 LOC) |
| **EF Core Schema & Integrity** | `HrManagementDbContext` + `AdminIdentityDbContext` (35 EF migrations, 32 `RESTRICT` FKs, 23 `CHECK` constraints) |
| **Standalone VISPL Product Mode** | Config flags `Auth:Mode=Standalone` + `Integration:KapsonEnabled=false` keep HRMS 100% sellable to non-Kapson companies without referencing any `Vispl_Kapson.*` code |

---

## 2. How Every Previous Audit Conflict Is Resolved

| Audit Conflict (from `HRMS_KAPSON_INTEGRATION`) | Microservice Architecture Resolution |
|---|---|
| **1. `Identity.Application` Cookie & `HrPortal` Policy Collision** | Eliminated permanently by running `Vispl.HRManagement.Host` in its own process with its own cookie (`Vispl.HR.Auth.v1`) and trusting `Vispl.Identity.Host` via OIDC (`Auth:Mode=Federated`). |
| **2. `/api/mobile/v1/auth/token` Route Collision** | HRMS retains `https://hr.kapson.com/api/mobile/v1/*` untouched for existing HR & Employee MAUI apps. Kapson Retail ERP uses `/api/retail/v1/*` and `/api/store/v1/*`. |
| **3. `DataProtectionSensitiveValueProtector` PII Lock-In** | `Vispl.HRManagement.Host` keeps `DataProtection:ApplicationName="Vispl.HRManagement"` backed by its own Azure Key Vault + Blob key ring; no other service reads `VisplHRManagement` SQL directly. |
| **4. `LocalMediaStorage` Single-Instance Local Disk Bug** | Swap `IMediaStorage` registration in Production to `AzureBlobMediaStorage` targeting private container `hr-documents` (keeping `LocalMediaStorage` for local dev). |
| **5. `AttendanceDayCloseWorker` & `OverdueMovementWorker` Duplicate Runs** | Wrap `RunOnceAsync` in SQL Server `sp_getapplock` (zero new infra!) + add `Workers:Enabled` toggle so horizontal scaling never double-closes attendance or double-notifies movements. |
| **6. Monolithic `HrManagementComposition.cs` + Hardcoded Kapson Dev Seeding (`mgr.vikram`)** | Extract `LinkHrAccountsToEmployeesAsync` out of `Composition` into a dev-only CLI/opt-in seeder; split `AddHrManagement()` into `AddHrManagementCoreData()`, `AddHrManagementCoreBusiness()`, `AddHrStandaloneIdentity()`, `AddHrFederatedIdentity()`, `AddHrWorkers()`. |
| **7. Missing Public Published-Jobs Listing API** | Add ~15-line `GET /api/public/v1/openings?tenant={tenant}` to `PublicApplyController.cs` returning sanitized `PublicOpeningSummaryDto` (excluding expired jobs and private salary bands). |
| **8. `PayrollLineEntity` Missing `LocationCode`/`CostCentre` Snapshot** | Add 1 additive EF migration adding `LocationCode`, `CostCentreCode` to `payroll.PayrollLines`, `AccountingStatus`/`FinSysVoucherNo` to `payroll.PayrollRuns`, and `integration.OutboxMessages`. |

---

## 3. Clean Integration Touchpoints (HRMS ↔ Kapson Ecosystem)

```mermaid
flowchart LR
    subgraph Kapson["Kapson Retail Ecosystem"]
        Careers["kapson.com/careers\n(Commerce Native UI)"]
        Admin["/kapmanage Admin\n(Enterprise Identity)"]
        Org["Retail Core\n(Store Locations SoR)"]
        Fin["VISPL FinSys\n(Upcoming)"]
    end

    subgraph HRMS["Vispl.HRManagement.Host (Independent Service)"]
        PubAPI["/api/public/v1/openings*\n& /onboarding"]
        IntAPI["/api/internal/v1/sync/*\n(M2M RS256 Scoped)"]
        MobAPI["/api/mobile/v1/*\n& /hubs/hr (Unchanged)"]
        Outbox["HRMS Outbox Worker\n(SQL-Locked)"]
    end

    Careers -->|"1. Cached GET openings\n2. Multipart POST apply"| PubAPI
    Admin -->|"Account / HrPortalEnabled /\nTermination Revoke"| IntAPI
    Org -->|"StoreCode / DeptCode Sync"| IntAPI
    Outbox -->|"EmployeeHired / Transferred /\nTerminated"| Admin
    Outbox -->|"Balanced Payroll & Loan\nJournalBatchEnvelope"| Fin
```

### Summary of Feature Boundaries (Verified Against All 16 HRMS Admin Pages)
- **Integrated into `/kapmanage` (Enterprise Control Plane):** User account creation/deactivation (§4.4 `KPS-*` IDs), cross-ERP roles & HR permission assignment, Tenant & `HrPortalEnabled` toggle, Org Masters (`Company`, `StoreCode`, `Department`, `CostCentre`), aggregated Identity Audit Trail, and `kapson.com/careers` editorial hero settings.
- **Retained in Dedicated HR Web Portal (`/hr/*`):** Job authoring (`HrRecruitment`), screening, interviews, offers, onboarding verification, 8-section Employee Master, Org Chart, Attendance, Leave Policies, Holidays, Shifts, Company Policies, Payroll Generation, Bank Accounts, Loans/Advances, HR-only Masters (`Grade`, `AllowanceType`, `DeductionType`, `Skill`), and Syncfusion Excel HR Reports.
- **Native in `kapson.com`:** Branded `/careers`, `/careers/{slug}`, `/careers/{slug}/apply` consuming HRMS `/api/public/v1/*` headlessly, handing off post-application tracking to HRMS `/onboarding?tenant=kapson`.
