# 08 — API Gateway, Service Discovery & Service-to-Service Connectivity

## 1. Edge & API Gateway Architecture (YARP + Optional Azure Front Door)

A lightweight **YARP (`Yarp.ReverseProxy`)** ASP.NET Core gateway (`Vispl.Gateway.Host`) — paired with **Azure Front Door** when scaling across regions or needing WAF/CDN (`infra/azure/modules/scale-frontdoor.bicep` is already authored) — gives Kapson a clean unified domain facade while preserving independent backend hosts.

### 1.1 Public & Enterprise Route Table

| Incoming Host / Path Pattern | Target Backend Service | Auth / Edge Behavior |
|---|---|---|
| `kapson.com/` · `/shop` · `/search` · `/brands` · `/b/*` · `/product/*` · `/bag` · `/stores` · `/account` | **Commerce Service** (`Vispl_Kapson.Commerce.Host`) | Public + Zone A `CustomerCookie`; CDN cache static `_content/Vispl_Kapson.UI/images/*` |
| `kapson.com/careers` · `/careers/{slug}` · `/careers/{slug}/apply` | **Commerce Service** (Native `ks-*` Careers BFF) | Public; rate-limited on `POST /apply`; proxies server-to-server to HRMS `/api/public/v1/*` |
| `kapson.com/onboarding*` · `/api/public/v1/candidate/*` · `/api/candidate/v1/*` | **VISPL HRMS Service** (`Vispl.HRManagement.Host`) | Zone C Candidate Onboarding proxied under `kapson.com` (Phase 4 single-domain UX) |
| `kapson.com/api/store/v1/*` | **Commerce Service** | Public catalog + Zone A Customer Mobile API (`MobileChannelGateMiddleware`) |
| `kapson.com/kapmanage/login` · `/identity/*` · `/.well-known/*` · `/connect/*` | **Enterprise Identity Service** (`Vispl.Identity.Host`) | Zone B Central OIDC IdP & Platform Admin (`/kapmanage/admin/accounts`, `/roles`, `/tenants`, `/audit`) |
| `kapson.com/kapmanage/*` *(or `manage.kapson.com/*`)* | **Retail Core Service** (`Vispl_Kapson.RetailCore.Host`) | Zone B Enterprise portals (`/director`, `/erp`, `/scm`, `/ops`, `/vm`, `/projects`, `/pos`, `/marketing`, `/vendor`, `/assets`, `/security`, `/compliance`) |
| `kapson.com/kapmanage/finance*` · `/api/finsys/v1/*` | **VISPL FinSys Service** (`Vispl.FinSys.Host`) | Zone B FinSys Web & API (once FinSys launches) |
| `hr.kapson.com/hr*` · `hr.kapson.com/api/mobile/v1/*` · `hr.kapson.com/hubs/hr` | **VISPL HRMS Service** (`Vispl.HRManagement.Host`) | Zone B HR Web Portal + **100% preserved MAUI HR & Employee Mobile APIs + SignalR WebSockets** |
| `api.kapson.com/api/retail/v1/*` | **Retail Core Service** | Zone B POS, Store Ops, Director Mobile APIs (strictly separated from HRMS `/api/mobile/v1/*` — zero collision!) |

### 1.2 Gateway Cross-Cutting Responsibilities
- **Correlation ID Propagation:** Generates/propagates `X-Correlation-Id` and W3C `traceparent` headers into every downstream service and logs them in Application Insights / OpenTelemetry.
- **Per-Surface Rate Limiting:** Stricter IP/sliding-window limits on `/identity/kapmanage/login`, `/api/public/v1/openings/*/apply` (anti-spam résumé flood), and `/api/store/v1/mobile/auth/token`, while giving Store POS (`/api/retail/v1/pos/*`) high-priority dedicated throughput quotas!
- **Zero Business Logic in Gateway:** YARP ONLY routes, terminates TLS, enforces coarse rate limits, and forwards headers (`X-Forwarded-For`, `X-Forwarded-Proto`). Authorization policies always remain enforced inside each target microservice (Defense in Depth).

---

## 2. Internal Service-to-Service Connectivity Matrix

| Caller Service | Callee Service | Style | Endpoint / Channel | Timeout / Resilience Policy |
|---|---|---|---|---|
| **Commerce** | **HRMS** | Sync HTTPS (Cached Read) | `GET /api/public/v1/openings?tenant=kapson` & `GET /openings/{slug}` | 3s timeout, 2 retries (`Polly`), `IAppCache` 3-min TTL + fallback to `KapsonStoreDb` |
| **Commerce** | **HRMS** | Sync HTTPS (Stream Write) | `POST /api/public/v1/openings/{slug}/apply?tenant=kapson` | 20s timeout (10 MB upload), no blind retry on 4xx, surfaces HRMS `ProblemDetails` |
| **Commerce** | **Retail Core** | Sync HTTPS (Write) | `POST /api/internal/v1/inventory/reservations` & `POST /orders` | 5s timeout, mandatory `Idempotency-Key` header, circuit breaker |
| **Retail Core** | **Commerce** | Async Outbox Event | `CatalogUpdated`, `PriceChanged`, `StoreStockProjected` | At-least-once delivery via Outbox worker; eventual consistency (<5s) |
| **Retail Core** | **Commerce** | Sync HTTPS (Read) | `GET /api/internal/v1/customers/lookup?phone=...` (POS loyalty) | 2s timeout; POS billing NEVER blocks if loyalty lookup times out (graceful skip + offline earn queue!) |
| **Retail Core** | **FinSys** | Async Outbox Event | `PosDayCloseJournal`, `PurchaseBillTcsJournal`, `InventoryValuationJournal` | Guaranteed delivery via Outbox + FinSys SQL `IdempotencyKey` Inbox |
| **HRMS** | **FinSys** | Async Outbox Event | `PayrollAccrualJournal`, `PayrollDisbursementJournal`, `LoanDisbursementJournal` | Guaranteed delivery via Outbox + FinSys SQL `IdempotencyKey` Inbox |
| **HRMS** | **Enterprise Identity** | Sync Revoke + Async Outbox | `POST /api/internal/v1/users/revoke` (on Termination) + Outbox (`EmployeeHired`, `Transferred`, `Terminated`) | 3s sync revoke + Outbox retry guarantee |
| **Enterprise Identity** | **HRMS / Retail Core** | Async Outbox / Signed Push | `TenantPolicyUpdated` (`HrPortalEnabled`), `OrgMasterUpdated` (`Store`, `Dept`) | Idempotent upsert endpoints authenticated with M2M RS256 client-credentials JWT |
| **All Services** | **Shared Mail Relay** | Async Outbox → HTTP | `POST {MailSender}/api/send` | Outbox-backed retry so SMTP outages never fail checkout or applications |

---

## 3. Service Discovery & Configuration Management (Pragmatic Azure Pattern)
- **No Consul / Eureka Needed:** On Azure App Service or Azure Container Apps, **private DNS / internal FQDNs + Configuration (`ServiceEndpoints:*` stored in Azure App Configuration / Key Vault)** provide zero-ops service discovery (`https://retailcore-internal.kapson.internal`, `https://hrms-internal.kapson.internal`).
- **Secrets Management:** All SQL connection strings, RS256 signing certificates, Syncfusion license key (`SYNCFUSION_LICENSE_KEY`), MailSender API keys, and FTP vendor credentials live exclusively in **Azure Key Vault (`kv-kps-*`)** accessed via each service's **System-Assigned Managed Identity** (`Key Vault Secrets User` RBAC — already proven in `infra/azure/modules/appservice.bicep:L107-115`!).
- **Distributed Tracing & Central Monitoring:** Instrument every host with **OpenTelemetry (.NET `OpenTelemetry.Exporter.OpenTelemetryProtocol` + `Azure.Monitor.OpenTelemetry.AspNetCore`)** flowing into the existing **Log Analytics + Application Insights** workspace (`infra/azure/modules/monitoring.bicep`), correlating a single user action across Gateway → Commerce → RetailCore → FinSys with one `TraceId`.
