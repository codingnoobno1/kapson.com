# 19 — Architecture Decision Records (ADRs)

Concise, evidence-backed records of every foundational decision made in this redesign.

---

### ADR-001: Adopt Coarse-Grained Domain Microservices (5 Services) Over Monolith or 15+ Fine-Grained Services
- **Status:** Proposed (Awaiting Approval)
- **Context:** Kapson requires `kapson.com` (bursty public B2C), 16 `/kapmanage` enterprise portals (POS, FIFO inventory, procurement, VM, projects, vendor B2B), existing standalone VISPL HRMS (with 2 MAUI apps), and upcoming VISPL FinSys.
- **Decision:** Deploy **5 coarse-grained domain services** (`Enterprise Identity`, `Commerce`, `Retail Core`, `VISPL HRMS`, `VISPL FinSys`) behind a lightweight `YARP` Gateway, keeping tightly coupled ACID retail transactions (POS + FIFO Inventory + Pricing + Procurement + IST) inside `Retail Core`.
- **Consequences:** Eliminates distributed sagas on barcode checkout while fully isolating storefront traffic spikes, HR/Payroll PII, FinSys GL audits, and independent VISPL products.

### ADR-002: Keep VISPL HRMS as an Independently Deployed Service — Never Merge Into `Vispl_Kapson.Host`
- **Status:** Proposed (Awaiting Approval)
- **Code Evidence:** Verified hard collisions in `HrIdentityExtensions.cs` vs `PlatformIdentityExtensions.cs` (`Identity.Application` scheme, `HrPortal` policy), `MobileAuthController.cs` (`/api/mobile/v1/auth/token`), global `MobilePermissionPolicyProvider`, `DataProtectionSensitiveValueProtector` (`ApplicationName="Vispl.HRManagement"` encrypting `AadhaarProtected`), and `Vispl.HRManagement.UI/wwwroot/site.css`.
- **Decision:** Keep `Vispl.HRManagement.Host` deployed independently with feature-flagged `Auth:Mode = Standalone | Federated`, preserving 100% mobile compatibility and standalone VISPL multi-customer sales.

### ADR-003: Strict 1-Owner-Per-Database Policy Across 6 Physically Isolated SQL Databases
- **Status:** Proposed (Awaiting Approval)
- **Context:** `VisplHRManagement` has 35 EF migrations, 32 `RESTRICT` FKs, and 23 SQL `CHECK` constraints; `Vispl_Kapson` already runs 4 separated Azure SQL DBs (`KapsonEnterpriseAuthDb`, `KapsonCustomerAuthDb`, `KapsonStoreDb`, `KapsonErpDb`); FinSys will add `VisplFinSysDb`.
- **Decision:** No service may query or migrate another service's database directly. Each service gets least-privilege SQL credentials scoped strictly to its own database(s); cross-domain sync uses Outbox/Inbox + versioned APIs.

### ADR-004: Central Enterprise Identity (RS256 OIDC SSO) With Strict 3-Zone Isolation
- **Status:** Proposed (Awaiting Approval)
- **Decision:** Isolate **Zone A Customers** (`KapsonCustomerAuthDb`), **Zone B Enterprise Staff & Vendors** (`KapsonEnterpriseAuthDb`, §4.4 non-name `KPS-*` IDs, RS256 JWKS), and **Zone C Job Candidates** (`VisplHRManagement` `Portal=Candidate`, `Permissions=[]`). Replace shared HMAC keys across services with asymmetric RS256 JWKS so downstream services verify tokens locally without forgery risk.

### ADR-005: Native `kapson.com/careers` BFF Over Existing HRMS Headless Public API
- **Status:** Proposed (Awaiting Approval)
- **Code Evidence:** `PublicApplyController.cs` already implements `GET /api/public/v1/openings/{slug}` and `POST /api/public/v1/openings/{slug}/apply` (including `ICandidateInvitation.InviteAsync`), and `CandidateOnboarding.razor` (1,381 LOC) already handles tracking/offers/joining. Only `GET /api/public/v1/openings` (~15 lines) is missing.
- **Decision:** Add the 15-line list endpoint in HRMS; build native `ks-*` `/careers`, `/careers/{slug}`, `/careers/{slug}/apply` in `Commerce` proxying to HRMS behind `IAppCache` with graceful fallback; hand off post-apply tracking to HRMS `/onboarding?tenant=kapson`. Never duplicate ATS or candidate tables in `KapsonStoreDb`.

### ADR-006: Non-Circular FinSys Integration via Leaf Contract Package & Idempotent Outbox/Inbox
- **Status:** Proposed (Awaiting Approval)
- **Code Evidence:** `PayrollLineEntity` currently lacks `LocationCode` and `CostCentreCode` snapshots; `BrandPurchaseBillVO` already calculates Auto TCS 0.1%.
- **Decision:** Publish zero-dependency `Vispl.Finance.Integration.Contracts` (`JournalBatchEnvelope`, logical `NaturalAccountKey`s, deterministic `IdempotencyKey`). Snapshot `LocationCode` + `CostCentreCode` on `PayrollLineEntity` at payroll generation. Aggregate payroll journals by `(Store, Dept, CostCentre)` to protect individual salary confidentiality.

### ADR-007: Replace Process-Local Stock Holds With Authoritative SQL Reservations (+ Optional Redis Pre-Filter)
- **Status:** Proposed (Awaiting Approval)
- **Code Evidence:** `InMemoryStockHoldStore` (`CachingAndDataExtensions.cs:L42-86`) uses a single-node `ConcurrentDictionary` that oversells across ≥ 2 instances.
- **Decision:** Make `inv.StockReservations` inside `RetailCore` (`KapsonErpDb`) the authoritative reservation ledger (`UPDLOCK, ROWLOCK`), adding Redis Lua pre-filtering only when flash-sale checkout bursts exceed 100 req/min on hot SKUs.

### ADR-008: Defer Kubernetes (AKS), Kafka, and RabbitMQ — Use Azure App Service → ACA + SQL Outbox → Azure Service Bus
- **Status:** Proposed (Awaiting Approval)
- **Decision:** Start on Azure App Service + SQL Outbox (`UPDLOCK, READPAST`) + `sp_getapplock` workers + Azure Blob Storage (`AzureBlobMediaStorage`). Adopt **Azure Service Bus Standard** (~\$10/mo) when FinSys joins (3+ services), **Redis** when Commerce scales ≥ 2 instances, and **Azure Container Apps** at 50–100+ stores. Defer AKS until ≥ 300–500 stores with dedicated SRE staff.

### ADR-009: Store Offline POS Edge Agent for Uninterrupted Retail Counter Billing
- **Status:** Proposed (Awaiting Approval)
- **Decision:** Pair central `RetailCore` with a lightweight store-local `.NET/SQLite` POS Edge cache synced every 5 min (active SKUs, active FIFO lots/MRPs, Core/Fashion promo rules) so stores never halt checkout during ISP outages, uploading offline bills idempotently on reconnect with negative-stock exception alerts if online stock raced during the outage.

### ADR-010: Preserve Existing MAUI HR & Employee Mobile Apps Unchanged on Dedicated `hr.kapson.com`
- **Status:** Proposed (Awaiting Approval)
- **Code Evidence:** `MobileApiClient.cs:L15` hardcodes `trycloudflare.com`; `MauiProgram.cs` enforces `AllowedPortals` (`["Hr"]` and `["Employee","Candidate","Hr"]`) against `/api/mobile/v1/*` and SignalR `/hubs/hr`.
- **Decision:** Keep HRMS `/api/mobile/v1/*` and `/hubs/hr` contracts 100% intact on permanent domain `https://hr.kapson.com`, while future Kapson Retail/Customer mobile apps consume `/api/retail/v1/*` and `/api/store/v1/*`.
