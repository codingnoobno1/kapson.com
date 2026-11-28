# 14 — Security, Compliance & Failure Isolation Architecture

## 1. Zero-Trust Network & Identity Controls

1. **Three Non-Overlapping Security Zones:**
   - **Zone A (Public Internet — `Commerce`):** Terminates public customer & job-applicant traffic; holds zero enterprise credentials, zero SQL access to `KapsonErpDb`/`VisplHRManagement`/`VisplFinSysDb`, and zero HR PII.
   - **Zone B (Enterprise & Vendor — `Identity`, `RetailCore`, `HRMS`, `FinSys`):** Strictly gated by `auth_zone="enterprise"` RS256 JWTs/cookies, §4.4 non-name usernames (`KPS-*`), row-level store/brand claims (`allowed_stores`, `allowed_brands`), and live `TenantChannelPolicies` switches.
   - **Zone C (Job Candidates — inside `HRMS`):** Scoped strictly to `candidate_id` with `Permissions = []`; physically incapable of reaching Zone A customer orders or Zone B enterprise APIs.
2. **Least-Privilege SQL Credentials Per Microservice:**
   - Each deployable host authenticates to Azure SQL using its own **Managed Identity** (or dedicated contained SQL user) granted `db_datareader`/`db_datawriter` **exclusively on its own database(s)**. Even a full SQL injection in `Commerce` cannot read `VisplHRManagement` payroll or `VisplFinSysDb` ledgers!
3. **Private Internal Networking & M2M Auth:**
   - Internal endpoints (`/api/internal/v1/*`) are never exposed on the public YARP Gateway routes; they sit on private VNet/ACA internal ingress and require **OAuth2 Client Credentials RS256 JWTs** with least-privilege scopes (`hrms.sync.write`, `finsys.journals.post`, `retail.inventory.reserve`).
4. **PII & Statutory Encryption Isolation:**
   - HRMS keeps its own Data Protection key ring (`ApplicationName="Vispl.HRManagement"`) in Azure Key Vault + private Blob for encrypting `EmployeeStatutory.AadhaarProtected` and `MailSettings.ProtectedApiKey`.
   - Candidate résumés, offer letters, and employee statutory scans store in private Azure Blob container `hr-documents` accessed exclusively via short-lived (2-minute) signed SAS URLs or authenticated HRMS proxy streams (never public container URLs!).
5. **Centralized Tamper-Evident Audit Logging:**
   - Every service emits structured security/financial audit events (`ActorUserId`, `TenantKey`, `Action`, `EntityType`, `EntityId`, `Before/After Hash`, `CorrelationId`, `ClientIp`, `OccurredUtc`) into its own immutable audit table + streams centrally to Azure **Log Analytics Workspace** (`infra/azure/modules/monitoring.bicep`) with 365-day retention for statutory/CS audits (`§4.4`).

---

## 2. Failure Isolation & Graceful Degradation Matrix

| Failed Component | Store Touch POS | `kapson.com` Shopping | `kapson.com/careers` | HR Web & Mobile Apps | VISPL FinSys | Recovery Pattern |
|---|---|---|---|---|---|---|
| **VISPL HRMS Down** | **100% Operational** | **100% Operational** | **Degraded Read-Only** *(cached jobs shown; apply shows friendly retry banner)* | Offline | **100% Operational** *(payroll journals queued in HRMS Outbox)* | 3s timeout + `IAppCache` fallback |
| **VISPL FinSys Down** | **100% Operational** | **100% Operational** | **100% Operational** | **100% Operational** *(payroll approves locally)* | Offline | Outbox queues journals; drains cleanly on recovery |
| **Commerce (`kapson.com`) Down** | **100% Operational** *(skips loyalty lookup gracefully)* | Offline | Offline | **100% Operational** | **100% Operational** | POS skips online loyalty call after 2s timeout |
| **Retail Core Down** | **Local Store Offline POS Edge continues billing!** | Catalog browsing works (`KapsonStoreDb`); Checkout paused | **100% Operational** | **100% Operational** | **100% Operational** | Offline POS Edge syncs bills on reconnect |
| **Enterprise Identity (IdP) Down** | Existing active JWTs & Offline POS continue until TTL | **100% Operational** *(Zone A Customer Auth independent!)* | **100% Operational** | Existing active mobile/web sessions continue until refresh | Existing active sessions continue | High-availability 2-instance IdP + cached JWKS public keys |
| **MailSender Relay Down** | **100% Operational** | **100% Operational** | Application succeeds; email queued | **100% Operational** | **100% Operational** | Outbox retries email delivery automatically |
| **Redis Down (when enabled)** | **100% Operational** *(SQL holds authoritative)* | Falls back to `IMemoryCache` / SQL | Falls back to SQL | **100% Operational** | **100% Operational** | Automatic fallback adapter in `IAppCache` |

---

## 3. Protection Against Common Enterprise Attack Vectors
- **Brand Partner (Vendor B2B) Isolation:** `KPS-VND-0401` carries `allowed_brands="tommy-hilfiger"` enforced server-side in `EnterprisePortalManager` / SQL `WHERE BrandSlug IN (@allowed)` — never trusting client query strings.
- **Brute-Force & Account Enumeration:** Preserves existing 5-attempt / 15-minute lockout across Identity, CustomerAuth, and HRMS, uniform error responses (`401 INVALID_CREDENTIALS`, `202 Accepted` on `activation-link`), and strict CSRF antiforgery tokens on all web POST forms.
- **Malicious Résumé / Image Uploads:** Gateway enforces max request body cap (`10 MB`), HRMS validates file magic bytes (`ApplicationDocumentRules`), stores files with randomized GUID names outside webroot in private Azure Blob Storage, and serves with `Content-Disposition: attachment` + `X-Content-Type-Options: nosniff`.
