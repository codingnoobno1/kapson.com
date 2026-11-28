# 07 — Central Enterprise Identity, SSO & Security-Zone Architecture

Solves every authentication conflict identified in `docs/HRMS_KAPSON_INTEGRATION/05_AUTHENTICATION_AND_IDENTITY.md` while enforcing strict isolation across **Customers**, **Candidates**, and **Enterprise Staff**.

---

## 1. Three Strictly Isolated Identity Security Zones

| Identity Zone | Principal Types | Authoritative Store | Auth Mechanisms | Permitted Surfaces |
|---|---|---|---|---|
| **Zone A — Customers** | Online shoppers & retail loyalty members (`shopper@kapson.com`) | `KapsonCustomerAuthDb` (owned by **Commerce**) | Cookie `Kapson.Store.Customer.v1` + JWT `CustomerBearer` (`auth_zone=customer`, dedicated `CustomerSigningKey`) | `kapson.com/account`, `/bag`, `/api/store/v1/mobile/*`, POS loyalty lookup only. **Blocked from all Zone B & Zone C endpoints.** |
| **Zone B — Enterprise & Brand Partners** | Platform Admins, Directors, Store Staff, Cashiers, HR Managers, Employees, Vendors (`KPS-ADM-0001`, `KPS-EMP-1501`, `KPS-VND-0401` — §4.4 non-name IDs) | `KapsonEnterpriseAuthDb` (owned by **Enterprise Identity Service**) | Central OIDC / OAuth2 SSO (`Kapson.Manage.Auth.v1`) + asymmetric RS256 JWT (`EnterpriseBearer`, JWKS endpoint `/.well-known/jwks.json`) | `/kapmanage/*` (16 portals), **Retail Core**, **HR Web Portal (`/hr`)**, **FinSys**, **Retail Mobile Apps**, and federated **HRMS Mobile Apps**. |
| **Zone C — Job Candidates** | External job applicants | `VisplHRManagement` (`identity.Users` where `Portal=Candidate`, `CandidateId=long`) | Password activation token + HRMS Candidate JWT (`candidate_id`, `Permissions=[]`) | `/onboarding?tenant=kapson`, `/api/public/v1/candidate/*`, `/api/candidate/v1/*`. **Zero enterprise permissions; blocked from Zone A & Zone B.** |

---

## 2. Central Enterprise SSO Flow (OpenIddict / OIDC on `Vispl.Identity.Host`) `[PROPOSED]`

```mermaid
sequenceDiagram
    actor Staff as "Kapson Staff / HR Manager"
    participant Manage as "/kapmanage (RetailCore)"
    participant IdP as "Vispl.Identity.Host\n(Enterprise OIDC IdP · RS256 JWKS)"
    participant HRMS as "Vispl.HRManagement.Host\n(Auth:Mode = Federated)"
    participant FinSys as "Vispl.FinSys.Host"

    Staff->>Manage: Visit /kapmanage/hr
    Manage->>IdP: OIDC Authorization Code + PKCE (if no session)
    Staff->>IdP: Sign in once with KPS-HR-0601 (§4.4 non-name ID)
    IdP-->>Manage: Signed RS256 ID Token + Access Token\n(sub, tenant_key, employee_number, account_portal, roles, permissions, allowed_stores)
    Staff->>HRMS: Click "Launch HR Web Portal" (hr.kapson.com/hr)
    HRMS->>IdP: Silent OIDC check (existing SSO cookie on IdP!)
    IdP-->>HRMS: Signed OIDC Token (zero second password prompt!)
    HRMS->>HRMS: Map employee_number -> local EmployeeId & HrPortalCaller
    HRMS-->>Staff: Authenticated HR Dashboard
    Note over FinSys: Future FinSys validates exact same RS256 JWKS — zero shared DB!
```

### Why Asymmetric RS256 JWKS Replaces Shared Symmetric Keys
- Today both `Vispl_Kapson.Identity` and `Vispl.HRManagement.Identity` sign JWTs with symmetric HMAC (`SymmetricSecurityKey`). Sharing an HMAC secret across 5 microservices means any compromised service can **forge** admin tokens!
- Moving `Vispl.Identity.Host` to **RS256 (private key inside Azure Key Vault, public keys published at `/.well-known/jwks.json`)** allows RetailCore, Commerce, HRMS, FinSys, and YARP Gateway to **verify tokens locally in <1 ms with zero DB calls and zero ability to forge tokens**.

---

## 3. Canonical Enterprise JWT & Cookie Claim Schema (`Vispl.Platform.Auth.Contracts`)

Fixes the verified claim drift (`tenant_key` in HRMS cookies vs. `tenant_id` in HRMS mobile JWTs):

| Claim Name | Example Value | Issued By | Consumed By |
|---|---|---|---|
| `sub` | `8c4f...` (immutable GUID) | Enterprise IdP | All services (audit `ActorUserId`) |
| `preferred_username` | `KPS-POS-0301` *(§4.4 non-name)* | Enterprise IdP | UI display & audit |
| `auth_zone` | `"enterprise"` | Enterprise IdP | Every Zone B policy (rejects `"customer"` / `"candidate"`) |
| `tenant_key` | `"kapson"` *(emit `tenant_id` alias for HRMS backward compatibility!)* | Enterprise IdP | Multi-tenant DB filtering |
| `employee_number` | `"EMP-1004"` *(nullable for Vendors/System Admins)* | Enterprise IdP | HRMS `HrPortalCaller`, Employee self-service, POS cashier log |
| `account_portal` | `"Pos"` / `"Hr"` / `"Employee"` / `"Platform"` | Enterprise IdP | Portal routing & policy enforcement |
| `allowed_companies` | `"KAPSON-RETAIL"` | Enterprise IdP | RetailCore & FinSys legal-entity scoping |
| `allowed_stores` | `"STR-CHD-01"` or `"*"` | Enterprise IdP | POS, Inventory, IST & Store Ops row-level security |
| `allowed_brands` | `"tommy-hilfiger"` or `"*"` | Enterprise IdP | Vendor B2B row-level security |
| `permission` | `"RECRUITMENT.VIEW"`, `"POS.BILL"`, `"FIN.VOUCHER.POST"` | Enterprise IdP | Fine-grained RBAC across all services |
| `sec_stamp` | `v42` | Enterprise IdP | Fast revocation check on termination/role change |

---

## 4. Resolving Every Conflict from the Previous Audit

1. **No `Identity.Application` Scheme Collision:** Each deployable host (`Identity`, `Commerce`, `RetailCore`, `HRMS`, `FinSys`) runs in its own ASP.NET Core process with its own uniquely named cookie (`Kapson.IdP.v1`, `Kapson.Store.Customer.v1`, `Kapson.Retail.v1`, `Vispl.HR.Auth.v1`, `Vispl.FinSys.v1`).
2. **No Data Protection PII Conflict:** Each host uses its own `DataProtection:ApplicationName` and Azure Key Vault/Blob key ring; `Vispl.HRManagement.Host` retains `"Vispl.HRManagement"` so existing encrypted `AadhaarProtected` and `MailSettings.ProtectedApiKey` columns continue decrypting seamlessly.
3. **Standalone VISPL HRMS Compatibility (`Auth:Mode` Toggle):**
   - `Auth:Mode = "Standalone"` → HRMS uses existing `AddHrStandaloneIdentity()` (built-in `/admin`, `/hr`, `MobileTokenService`). Zero Kapson dependency for external VISPL buyers.
   - `Auth:Mode = "Federated"` → HRMS trusts `Vispl.Identity.Host` OIDC (`ExternalAuthority`) for `/hr` web SSO and validates `EnterpriseBearer` tokens alongside preserving `MobileTokenService` (or delegating token issuance transparently so deployed MAUI APKs keep calling `/api/mobile/v1/auth/token` without breaking!).
4. **Service-to-Service Authentication (M2M):** Internal APIs (e.g., RetailCore → FinSys Outbox delivery, Identity → HRMS user revocation) authenticate via **OAuth2 Client Credentials (`client_credentials` RS256 JWTs with explicit scopes like `hrms.provisioning.write`, `finsys.journals.post`)** or **Azure Managed Identity** — never static shared passwords!
5. **Instant Employee Termination & Revocation:** Termination in HRMS or deactivation in `/kapmanage` sets `IsActive=false` in both `KapsonEnterpriseAuthDb` and HRMS `identity.Users`, revokes all refresh token families, increments `sec_stamp`, and rejects active cookies immediately via `OnValidatePrincipal` (already proven live in both codebases!).
