# 20 — Final Recommended Enterprise Architecture & Approval Gate

## 1. Recommended Target Service Boundaries (5 Services + Gateway + Shared Mail)

| Service | Deployable Host | Owned Database(s) | Primary Portals / Channels Served | Scaling Tier |
|---|---|---|---|---|
| **0. Edge Gateway** | `Vispl.Gateway.Host` (YARP + optional Azure Front Door) | *(Stateless)* | Unified TLS routing, rate limits & correlation IDs across `kapson.com`, `manage.kapson.com`, `hr.kapson.com` | Stateless horizontal |
| **1. Enterprise Identity & Access** | `Vispl.Identity.Host` *(Phase 3 extraction)* | `KapsonEnterpriseAuthDb` | Central RS256 OIDC IdP, §4.4 non-name IDs, `/kapmanage/admin/accounts`, `/roles`, `/tenants`, `/audit`, Enterprise Org Master SoR | Low-compute HA (2 instances) |
| **2. Commerce & Customer Storefront** | `Vispl_Kapson.Commerce.Host` *(Phase 2 extraction)* | `KapsonCustomerAuthDb`, `KapsonStoreDb` | `kapson.com` storefront (Static SSR + interactive bag/checkout), Dynamic Brand Houses, Store Locator / KAPSONS NOW, Customer Loyalty, **Native Careers BFF** | High-burst horizontal + CDN + Redis |
| **3. Retail Core & Store Operations** | `Vispl_Kapson.RetailCore.Host` + `RetailCore.Worker` + Store Offline POS Edge | `KapsonErpDb` *(+ Read Replica @ 100+ stores)* | **12 `/kapmanage` Operational Portals:** Director, Retail ERP/Procurement, WMS/SCM/Own-Brand Prod, Store Ops/Replenishment/IST, VM/PSPD, BD→Projects, Touch POS (FIFO/Dual-MRP), Promotions (`Core ≤15%` / `Fashion ≤45%`), Vendor B2B, Fixed Assets, Security/IT Desk, CS/QC | Steady OLTP + Dedicated Worker |
| **4. VISPL HRMS & Recruitment** | `Vispl.HRManagement.Host` + `HRManagement.Worker` *(Already Independent!)* | `VisplHRManagement` + Private Azure Blob `hr-documents` | Dedicated HR Web Portal (`/hr/*`, 26 pages), Public ATS API (`/api/public/v1/*`), Candidate Onboarding (`/onboarding`), **Existing MAUI HR & Employee Mobile Apps (`/api/mobile/v1/*`, `/hubs/hr`)**, **100% Standalone VISPL Product** | Independent HR scale (+ Azure SignalR @ 2+ nodes) |
| **5. VISPL FinSys (Upcoming)** | `Vispl.FinSys.Host` *(Phase 5)* | `VisplFinSysDb` | `/kapmanage/finance`, CoA, GL, Vouchers, Auto TCS (0.1%), Store Budgets, Payroll & Loan Reconciliation, **100% Standalone VISPL Product** | Independent Finance scale |
| **Utility: Shared Mail Relay** | `Vispl.HRManagement.MailSender` *(Existing 0-ref Web App)* | *(Stateless)* | Outbox-backed SMTP relay for orders, brand PO/SO alerts, candidate invites & finance notices | Shared lightweight utility |

---

## 2. Smallest Practical Implementation Roadmap (Step-by-Step)

1. **Step 1 — Week 1 Proof of Concept (Native `kapson.com/careers`):**
   - Add ~15-line `GET /api/public/v1/openings?tenant=kapson` to `Vispl.HRManagement.Api\Recruitment\Controllers\PublicApplyController.cs`.
   - Wire `IHrmsCareersGateway` + `IAppCache` fallback + native `ks-*` `/careers`, `/careers/{slug}`, and `/careers/{slug}/apply` pages in `Vispl_Kapson` (gated behind `Careers:UseLiveHrmsApi`).
   - *Outcome:* Proves cross-service HTTPS integration, DB isolation, caching/failover, and zero HRMS breakage in 3–5 days.
2. **Step 2 — Weeks 2–4 (Harden HRMS as Service #1):**
   - Deploy `Vispl.HRManagement.Host` to permanent Azure App Service (`https://hr.kapson.com`), swap `LocalMediaStorage` → `AzureBlobMediaStorage`, add SQL `sp_getapplock` on workers, update MAUI `DefaultBaseAddress`, split `HrManagementComposition.cs`, and add `LocationCode`/`CostCentreCode` snapshot migration to `PayrollLines`.
3. **Step 3 — Weeks 5–8 (Separate `Commerce` from `RetailCore` + Add YARP Gateway):**
   - Convert `Vispl_Kapson` DBs to EF Core Migrations, replace `InMemoryStockHoldStore` with SQL `inv.StockReservations`, convert public storefront browsing to Static SSR + interactive islands, split `Commerce.Host` vs `RetailCore.Host`, and introduce `Vispl.Gateway.Host`.
4. **Step 4 — Weeks 9–11 (Central RS256 OIDC Identity & Control-Plane Sync):**
   - Extract `Vispl.Identity.Host`, sync Accounts / `HrPortalEnabled` / canonical `StoreCode` (`STR-*`) between Kapmanage & HRMS, enable `Auth:Mode=Federated` SSO, and wire <5s Employee Termination revocation.
5. **Step 5 — Weeks 12–16 (Retail Consistency Hardening + FinSys Onboarding):**
   - Complete Store Offline POS Edge sync, full FIFO/Dual-MRP/GRN-tolerance/45-day IST execution, enable Azure Service Bus (Standard), and activate `FinSys:OutboxPostingEnabled` once `Vispl.FinSys.Host` comes online.

---

## 3. Complete Document Index (`docs/MICROSERVICE_ARCHITECTURE/`)

| # | Document | Topic |
|---|---|---|
| 01 | `01_CURRENT_ARCHITECTURE_AUDIT.md` | As-is audit of `Vispl_Kapson` & `Vispl.HRManagement` strengths and bottlenecks |
| 02 | `02_RETAIL_SCOPE_TO_SERVICE_MAPPING.md` | Verbatim traceability of all 17 Scope Doc modules + 12 functional areas |
| 03 | `03_BUSINESS_DOMAIN_BOUNDARIES.md` | Evaluation of all 15 candidate boundaries (why 5 coarse services win) |
| 04 | `04_RECOMMENDED_MICROSERVICE_ARCHITECTURE.md` | Target 5-service + YARP Gateway topology & service contracts |
| 05 | `05_PROJECT_AND_LIBRARY_STRUCTURE.md` | 4-repo structure, shared zero-dep NuGet packages, N-tier evolution |
| 06 | `06_DATABASE_OWNERSHIP_MATRIX.md` | 6-DB ownership matrix, master-data SoR governance, Blob container split |
| 07 | `07_IDENTITY_AND_SSO_ARCHITECTURE.md` | 3-zone isolation, RS256 OIDC SSO, canonical claims, conflict resolution |
| 08 | `08_API_GATEWAY_AND_SERVICE_CONNECTIVITY.md` | YARP routes, internal sync/async matrix, Key Vault & OpenTelemetry |
| 09 | `09_HRMS_INTEGRATION_ARCHITECTURE.md` | Preserving HRMS web, MAUI apps, standalone product & resolving audit conflicts |
| 10 | `10_FINSYS_INTEGRATION_ARCHITECTURE.md` | All 7 accounting streams into upcoming FinSys, idempotency & reconciliation |
| 11 | `11_EVENT_AND_MESSAGING_ARCHITECTURE.md` | SQL Outbox → Azure Service Bus progression, event catalog, SQL worker locks |
| 12 | `12_RETAIL_TRANSACTION_CONSISTENCY.md` | Strong ACID vs. eventual rules for all 11 retail concurrency & POS scenarios |
| 13 | `13_INFRASTRUCTURE_AND_AZURE_COST_ANALYSIS.md` | 12-technology verdict + Model A/B/C Azure costs across 10, 50, 100 & 500 stores |
| 14 | `14_SECURITY_AND_FAILURE_ISOLATION.md` | Zero-trust SQL/network/PII isolation + 7-component failure degradation matrix |
| 15 | `15_CICD_AND_DEPLOYMENT_ARCHITECTURE.md` | Independent CI/CD pipelines, expand-and-contract migrations, feature-flag rollback |
| 16 | `16_SCALABILITY_AND_PERFORMANCE_PLAN.md` | SLOs, Blazor SSR optimization, covering indexes, read replicas & k6 load gates |
| 17 | `17_INCREMENTAL_MIGRATION_ROADMAP.md` | Zero-rewrite extraction order from current 2-host baseline |
| 18 | `18_DEVELOPMENT_EFFORT_ESTIMATION.md` | 1-dev vs. 3-dev vs. 5-dev effort across Models A, B & C |
| 19 | `19_ARCHITECTURE_DECISION_RECORDS.md` | Formal ADR-001 through ADR-010 with verified code evidence |
| 20 | `20_FINAL_RECOMMENDED_ARCHITECTURE.md` | Executive target blueprint, smallest roadmap & approval checklist |

---

## 4. Approval Gate — Required Decisions Before Development Starts

- [ ] **Approve Target Topology:** 5 Coarse-Grained Domain Services (`Identity`, `Commerce`, `Retail Core`, `VISPL HRMS`, `VISPL FinSys`) + `YARP` Gateway + Shared `MailSender` (Model B reached incrementally from Model A).
- [ ] **Approve Step 1 PoC (Week 1):** Authorize creating a feature branch in `kapson_hrms` for the 15-line `GET /api/public/v1/openings` endpoint + native `/careers/{slug}` & `/careers/{slug}/apply` in `kapson.com`.
- [ ] **Confirm Hosting Progression:** Azure App Service + SQL Outbox + Azure Blob Storage for 10–50 stores → Azure Container Apps + Redis + Azure Service Bus at 50–100+ stores (deferring AKS & Kafka).
- [ ] **Close Priority Scope Doc Open Points (§13):** Confirm SKU behaviour on MRP change (#1), replenishment window (#2), and canonical StoreCode/CostCentre alignment across Retail Core, HRMS, and FinSys.
