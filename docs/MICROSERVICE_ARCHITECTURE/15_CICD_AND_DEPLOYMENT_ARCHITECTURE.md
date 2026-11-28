# 15 — CI/CD, Versioning & Independent Deployment Architecture

## 1. Independent Pipeline Per Repository & Deployable Host

Each product/service deploys independently without forcing cross-system downtime or synchronized big-bang releases:

| Pipeline (GitHub Actions / Azure DevOps) | Trigger | Build & Test Gate | Artifact & Target Deployment |
|---|---|---|---|
| **1. `vispl-platform-shared`** | Push / Tag `vX.Y.Z` | `dotnet build`, `dotnet test`, SemVer compatibility check | Publishes NuGet packages (`Vispl.Platform.*`, `Vispl.Finance.Integration.Contracts`) to private GitHub Packages / Azure Artifacts |
| **2. `kapson_hrms` (HRMS Service)** | Push to `main` / Release tag | `dotnet build Kapson.HRManagement.sln`, `dotnet test Vispl.HRManagement.Tests`, EF migration idempotent SQL script generation (`dotnet ef migrations script --idempotent`) | Deploys `Vispl.HRManagement.Host` → Staging slot on Azure App Service (`hr.kapson.com`) → Smoke tests (`/health/ready`, `/api/public/v1/openings`, `/api/mobile/v1/discovery`) → Zero-downtime Slot Swap + optional `Vispl.HRManagement.Contracts` NuGet publish |
| **3. `kapson_hrms` (MAUI Mobile Apps)** | Release tag `mobile-vX.Y.Z` | Builds signed Android AAB/APK & iOS IPA injecting `https://hr.kapson.com` + Key Vault `SYNCFUSION_LICENSE_KEY` (never committed!) | Internal Play Console / MDM / TestFlight distribution |
| **4. `kapson.com` — Commerce Host** | Path filter (`Commerce`, `Storefront`, `Shared`) | `dotnet build`, `dotnet test`, Playwright/HTTP storefront smoke checks | Deploys `Vispl_Kapson.Commerce.Host` (POSIX ZIP or Container Image to ACR → App Service / ACA revision swap) |
| **5. `kapson.com` — Retail Core + Identity + Gateway** | Path filter per host | `dotnet build`, `dotnet test`, EF migration check, RBAC security tests | Independent Staging → Prod slot/revision swap per host; Bicep `what-if` validation before any infra change |
| **6. `vispl-finsys` (Upcoming)** | Push to `main` | `dotnet test` + Journal Idempotency contract tests against `Vispl.Finance.Integration.Contracts` | Independent App Service / ACA deployment targeting `VisplFinSysDb` |

---

## 2. Database Migration Safety (Expand-and-Contract Rule)

Because independent hosts can roll back without rolling back databases, **all EF Core migrations across all 6 databases MUST follow Expand-and-Contract**:
1. **Expand (Release N):** Add nullable columns, new tables, or new indexes (`dotnet ef migrations script --idempotent` reviewed in PR and executed in CI pipeline BEFORE slot swap — **turn `Database:InitializeOnStartup = false` in Production!**).
2. **Dual-Read/Write (Release N):** New app version populates new columns (e.g., `PayrollLines.LocationCode` + `CostCentreCode`) while older slot still runs safely without crashing.
3. **Contract (Release N+1):** Drop obsolete columns only after old version is completely retired and verified for ≥ 7 days.

*Code Note `[VERIFIED]`*: Currently `appservice.bicep:L85` sets `Database__InitializeOnStartup = true` for `dev`. In `staging`/`prod`, switch this to `false` and run migrations via the CI release job using an admin-scoped migration identity so runtime web identities never need `db_ddladmin` permissions!

---

## 3. Feature Flags & Instant Rollback Strategy

Every integration seam is gated by runtime configuration flags (Azure App Settings / App Configuration) allowing **<5-minute rollback without code revert**:

| Feature Flag | Service | `false` (Safe Fallback / Rollback) | `true` (Integrated Mode) |
|---|---|---|---|
| `Careers:UseLiveHrmsApi` | Commerce | Serves `KapsonStoreDb.CareerOpenings` + deep-link to HRMS | Live cached `/api/public/v1/openings` + native `/apply` BFF |
| `Auth:Mode` | HRMS | `Standalone` (built-in `/admin`, `/hr`, local Identity) | `Federated` (OIDC SSO from `Vispl.Identity.Host`) |
| `Integration:KapsonControlPlaneSync` | HRMS / Identity | Local admin user management in HRMS | Kapmanage syncs Accounts, `HrPortalEnabled`, Org Masters |
| `FinSys:OutboxPostingEnabled` | Retail Core & HRMS | Generates local vouchers/reports only | Emits balanced `JournalBatchEnvelope` events to FinSys |
| `Caching:Provider` | Commerce & Retail Core | `Memory` (Day-1 single instance) | `Redis` (multi-instance scale-out) |
| `Workers:Enabled` | HRMS & Retail Core | Disables hosted workers on web nodes (when running dedicated worker pod) | Runs SQL-locked `BackgroundService` loops |

### Instant Rollback Procedure
- **App Rollback (<2 min):** Azure App Service **Swap Back** staging/production slot (or ACA traffic shift `100%` back to previous immutable container revision).
- **Integration Rollback (<1 min):** Toggle the corresponding Feature Flag above to `false`; no data is deleted and standalone HRMS continues serving HR web & MAUI mobile users uninterrupted.
- **Database Rollback Safety:** Because migrations are strictly additive (Expand-and-Contract), the previous application revision runs cleanly against the expanded schema!
