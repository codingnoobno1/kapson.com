# 05 — Authentication, Identity & Security Boundary Audit

## 1. Side-by-Side Identity Pipeline Audit `[VERIFIED]`

Inspected `Vispl.HRManagement.Identity\Shared\HrIdentityExtensions.cs`, `AdminClaimsPrincipalFactory.cs`, `MobileTokenService.cs`, `Vispl.HRManagement.Api\Shared\MobileApiServiceCollectionExtensions.cs`, and `Vispl_Kapson.Identity\Shared\PlatformIdentityExtensions.cs`.

### 1.1 Exact Conflict Matrix (Why Dual Registration in One Host Fails)

| Identity Dimension | VISPL HRMS (`Vispl.HRManagement.Identity`) | Kapson ERP (`Vispl_Kapson.Identity`) | Conflict Severity & Exact Evidence |
|---|---|---|---|
| **Default Auth Scheme** | `IdentityConstants.ApplicationScheme` (`"Identity.Application"`) | `PlatformAuthSchemes.EnterpriseCookie` (`"Identity.Application"`) | **CRITICAL (Startup Crash):** Calling both `AddHrIdentity()` and `AddPlatformIdentity()` throws `InvalidOperationException: Scheme already exists: Identity.Application`. |
| **Auth Cookie Name & Paths** | `Vispl.HR.Admin.Auth.v1`, `LoginPath="/admin"`, `AccessDeniedPath="/admin/access-denied"`, special `/hr/{client}` redirect parser (`HrIdentityExtensions.cs:L152-180`) | `Kapson.Manage.Auth.v1`, `LoginPath="/kapmanage/login"`, `AccessDeniedPath="/kapmanage/access-denied"` + separate `Kapson.Store.Customer.v1` (`/account`) | **HIGH:** Cookie settings, login paths, and `OnValidatePrincipal` DB lookups conflict completely. |
| **ASP.NET Core Identity User/Role** | `AddIdentityCore<AdminUser>()` + `AddRoles<HrRole>()` backed by `AdminIdentityDbContext` (`VisplHRManagement` DB, schema `identity`) | `AddIdentityCore<EnterpriseUser>()` + `AddRoles<EnterpriseRole>()` backed by `EnterpriseIdentityDbContext` (`KapsonEnterpriseAuthDb`, schema `identity`) | **CRITICAL:** Two separate `UserManager`/`SignInManager` stacks writing to two physically separate databases with identical table names (`identity.Users`, `identity.Roles`). |
| **JWT Bearer Schemes** | `MobileAuthenticationDefaults.BearerScheme` (`"MobileBearer"`), `ValidIssuer="vispl.hr"`, `MapInboundClaims=false`, SignalR query-string `access_token` on `/hubs/hr` (`MobileApiServiceCollectionExtensions.cs:L31-46`) | `EnterpriseBearer` + `CustomerBearer` with two distinct `SymmetricSecurityKey` providers (`EnterpriseSigningKeyProvider`, `CustomerSigningKeyProvider`) | **MODERATE (Co-existable if names stay distinct), BUT** HRMS calls `services.BuildServiceProvider()` inside `ConfigureServices` (`L58`) and registers a global `IAuthorizationPolicyProvider` (`L80`) that intercepts policies app-wide! |
| **Mobile Token Routes** | `POST /api/mobile/v1/auth/token`, `/refresh`, `/revoke`, `/change-password` (`MobileAuthController.cs:L102`) | `POST /api/mobile/v1/auth/token` (`EnterpriseMobileController`) | **CRITICAL (500 AmbiguousMatchException):** Exact duplicate route path if hosted together! |
| **Authorization Policy Names** | `"AdminAuthenticated"`, `"AdminPortal"`, `"HrAuthenticated"`, **`"HrPortal"`** (requires ONLY `account_portal=Hr` — explicitly rejects `Platform` admins!) | `"PlatformAdmin"`, **`"HrPortal"`** (permits `account_portal=Hr` **OR** `Platform`, plus requires `auth_zone=enterprise`), plus 14 other portal policies | **HIGH:** Silent overwrite of `"HrPortal"` policy with opposite semantics (`Platform` admin access denied vs. allowed). |
| **Tenant Resolution & Claim Names** | Cookie emits **`tenant_key`** (`AdminClaimsPrincipalFactory.cs:L39`); Mobile JWT emits **`tenant_id`** (`MobileTokenService.cs:L326`) — internal drift inside HRMS itself! HR URLs also embed `/hr/{TenantKey}/...`. | Emits `tenant_key`, `auth_zone="enterprise"`, `allowed_companies`, `allowed_stores`, `allowed_brands`, `allowed_fys`. | **HIGH:** HRMS API controllers read `tenant_id` from JWT while Blazor `HrPortalCaller` reads `tenant_key` from Cookie. |
| **Employee Identity Mapping** | `AdminUser.EmployeeNumber` (`"EMP-1001"`) linked bidirectionally to `employee.Employees.AccountId = AdminUser.Id` via `LinkHrAccountsToEmployeesAsync` (`HrManagementComposition.cs:L225-236`). | `EnterpriseUser` has `AllowedStoreCodes` (e.g., `STR-CHD-02`) and `UserName` (`KPS-EMP-1501`), but **no `EmployeeNumber` FK** to HRMS yet. | **HIGH:** Employee SSO and termination revocation require a canonical immutable link (`EmployeeNumber` + `ExternalIdentityId`) between `KapsonEnterpriseAuthDb` and `VisplHRManagement`. |
| **Username Policy (§4.4)** | Dev seeders create human-name logins (`mgr.vikram`, `emp.rohan`, `hrdev`); `AdminUser` has no non-name validator. | Strictly enforces opaque non-name User IDs (`KPS-ADM-0001`, `KPS-EMP-1501`) via `NonNameUsernamePolicy` (`§4.4`). | **MODERATE:** Kapson enterprise logins must follow §4.4 non-name IDs while standalone VISPL HRMS remains flexible for other clients. |
| **Candidate Authentication** | **Stored inside `identity.Users` (`AdminUser` with `Portal = AccountPortal.Candidate`, `CandidateId = long?`)**; signs in via `{ tenant, email, password }` on `/api/mobile/v1/auth/token`, gets JWT with `candidate_id` and `Permissions = []`. | Not stored in Kapson DBs. | **HIGH (Isolation Rule):** Candidate identities must stay inside HRMS (never leaked into `KapsonEnterpriseAuthDb` or `KapsonCustomerAuthDb`). |
| **Customer Authentication** | Does not exist in HRMS. | Physically isolated **`KapsonCustomerAuthDb`** (`CustomerIdentityDbContext`), separate cookie `Kapson.Store.Customer.v1`, separate JWT `CustomerBearer`, `auth_zone="customer"`. | **CLEAN:** Zero overlap; must remain strictly isolated forever. |
| **Mobile Sessions & Refresh Rotation** | `identity.RefreshTokens` table with SHA-256 hash, rotation family replay detection (`RevokeFamilyAsync`), `MobileAccessEnabled` flag checked on every refresh (`MobileTokenService.cs:L146-175`). | `EnterpriseTokenService` issues short-lived Enterprise JWTs gated by `TenantChannelPolicies.EnterpriseMobileApiEnabled` + `EnterpriseUser.MobileAccessEnabled`. | **HIGH:** Preserving HRMS's refresh-token rotation family and `MobileAccessEnabled` enforcement is mandatory for both existing MAUI apps. |
| **Data Protection Keys** | `ApplicationName = "Vispl.HRManagement"`, `KeysPath = ".data-protection-keys"`, encrypts **SQL PII columns** (`EmployeeStatutory.AadhaarProtected`, `MailSettings.ProtectedApiKey`) via `DataProtectionSensitiveValueProtector` (`RootPurpose = "Vispl.HRManagement.SensitiveValues.v1"`). | `ApplicationName = "Vispl_Kapson"`, `KeysPath = "/home/kapson-dp-keys"` on Azure. | **CRITICAL:** Cookies AND database-encrypted PII (`AadhaarProtected`) cannot be read across hosts with different `ApplicationName` or key rings. |

---

## 2. Logical & Physical Isolation of the Three Identity Domains `[PROPOSED]`

```mermaid
flowchart LR
    subgraph ZoneA["Zone A — Public Retail Customers"]
        CustDB[("KapsonCustomerAuthDb")]
        CustAuth["CustomerCookie / CustomerBearer\n(auth_zone=customer)"]
    end

    subgraph ZoneC["Zone C — Recruitment Candidates (HRMS Owned)"]
        CandDB[("VisplHRManagement\nidentity.Users Portal=Candidate")]
        CandAuth["Candidate JWT (candidate_id)\nPermissions=[]"]
    end

    subgraph ZoneB["Zone B — Enterprise Staff, HR & Brand Partners"]
        EntDB[("KapsonEnterpriseAuthDb\nCanonical Enterprise IdP")]
        HRAuth["HRMS Identity Projection\n(AdminUser + EmployeeNumber)"]
        SSO["OIDC / Signed SSO Token\n(sub, emp_no, tenant_key, roles)"]
    end

    CustAuth --- CustDB
    CandAuth --- CandDB
    EntDB --> SSO
    SSO --> HRAuth
```

### Isolation Guarantees
1. **Customer (`KapsonCustomerAuthDb`)** can **never** authenticate to `/kapmanage`, `/hr`, `/onboarding`, or `/api/mobile/v1/*`.
2. **Candidate (`VisplHRManagement` `Portal=Candidate`)** lives strictly inside HRMS, receives `Permissions = []` (`MobileTokenService.cs:L394`), authenticates only via `{ tenant, email, password }` for `/api/candidate/v1/*`, and can **never** access `/kapmanage`, `/hr`, or `kapson.com/account`.
3. **Enterprise Staff (`KapsonEnterpriseAuthDb`)** becomes the **canonical Enterprise Identity Provider** for Kapson:
   - **Short-term (Phase 1–2):** Kapmanage owns Enterprise user lifecycle & RBAC for the 16 portals, and pushes user activation/deactivation/store-scope updates to HRMS (via signed internal provisioning API) keyed on immutable `EmployeeNumber` + `ExternalSubjectId`.
   - **Target State (Phase 3 — True SSO):** Enable OpenID Connect / signed JWT federation from Kapson Enterprise IdP (`KapsonEnterpriseAuthDb`) into `Vispl.HRManagement.Host` (configurable via `Authentication:ExternalAuthority` — already partially anticipated in `MobileApiServiceCollectionExtensions.cs:L49` where `if (!string.IsNullOrWhiteSpace(mobileOptions.Authority)) options.Authority = ...`!).
   - **Standalone VISPL Preservation:** When `Authentication:Mode = "Standalone"`, HRMS continues running its built-in `AddHrStandaloneIdentity()` with zero dependency on Kapson.

---

## 3. Immediate Security Fixes Required Before Production Federation
1. **Standardize Tenant Claim:** Emit `tenant_key` consistently alongside `tenant_id` (or read both in HRMS `MobileApiControllerBase`) so web cookies and JWTs never drift.
2. **Enforce §4.4 Non-Name Usernames for Kapson Tenant:** Remove hardcoded `mgr.vikram` / `emp.rohan` from `HrManagementComposition.cs:L120-130` (move to an optional dev-only tool) and map Kapson employees to opaque IDs (`KPS-EMP-XXXX`) while storing `EmployeeNumber` (`EMP-XXXX`) as an attribute claim.
3. **Immediate Termination Kill-Switch:** When an employee is terminated in HRMS or deactivated in `/kapmanage`, emit a `UserRevoked` event/call that immediately sets `IsActive = false`, revokes all `identity.RefreshTokens` in HRMS, and forces cookie rejection on next request (`OnValidatePrincipal` already enforces this live in BOTH apps!).
4. **Move Data Protection Keys to Azure Key Vault + Blob Storage** (separate key ring per host: `Vispl_Kapson` vs `Vispl.HRManagement`) so multi-instance scale-out works without coupling HRMS PII decryption to Kapson.
