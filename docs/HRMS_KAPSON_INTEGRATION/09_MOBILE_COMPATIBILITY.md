# 09 — HR & Employee Mobile Application Compatibility Audit

## 1. Audited Mobile Architecture `[VERIFIED]`

| Project | Target Platforms | Files | Key Dependencies | Allowed Portals (`MauiProgram.cs`) |
|---|---|---:|---|---|
| `Vispl.HRManagement.Mobile.Client` | `net9.0` shared SDK | 8 | `Contracts`, `Microsoft.Extensions.Http@9.0.14`, `SignalR.Client@9.0.14` | Default `["Employee", "Candidate"]` (overridden per app head) |
| `Vispl.HRManagement.Mobile` (HR App) | .NET MAUI (Android/iOS/Windows/Mac) | 51 | `Mobile.Client`, `Contracts`, MAUI | **`["Hr"]`** (`MauiProgram.cs:L77`) |
| `Vispl.HRManagement.EmployeeApp` (ESS App) | .NET MAUI (Android/iOS/Windows/Mac) | 43 | `Mobile.Client`, `QRCoder@1.8.0`, **`Syncfusion.Maui.*@34.2.7`** | **`["Employee", "Candidate", "Hr"]`** (`MauiProgram.cs:L72`) |

### 1.1 Hardwired Runtime Contract Expected by Deployed APKs `[VERIFIED]`
Both MAUI apps communicate exclusively through `Vispl.HRManagement.Mobile.Client` (`MobileAuthenticator.cs`, `MobileApiClient.cs`, `MobileRealtimeClient.cs`, `EmployeeApiClients.cs`):
1. **Default Server Base URL:** `MobileApiOptions.DefaultBaseAddress = "https://arnold-notes-relief-net.trycloudflare.com"` (`MobileApiClient.cs:L15`) — users can override on sign-in screen (`Preferences "kapsons.api.base_url"`), and both `MauiProgram.cs` files auto-reset stale `.trycloudflare.com` / `.ngrok` URLs on app upgrade.
2. **Authentication Endpoints:**
   - `POST {Base}/api/mobile/v1/auth/token` (`{ userName, password, deviceId }` → `TokenResponse` containing `accessToken`, `refreshToken`, `expiresIn`, `mustChangePassword`, `displayName`, `tenantKey`, `portal`, `permissions[]`)
   - `POST {Base}/api/mobile/v1/auth/refresh` (automatic single-flight refresh via `SemaphoreSlim refreshLock` on `401`)
   - `POST {Base}/api/mobile/v1/auth/revoke`
   - `POST {Base}/api/mobile/v1/auth/change-password`
3. **Portal Gate Inside Mobile Apps:** `MobileAuthenticator.cs:L84-89` validates `issued.Portal` against `options.AllowedPortals`:
   - If Kapson returns `"Platform"`, `"Pos"`, `"Operations"`, etc., the HR app rejects sign-in (`"This is a X account. It does not sign in to this app."`).
   - `EmployeeApp` strictly expects `Portal` ∈ `{"Employee", "Candidate", "Hr"}`!
4. **Domain APIs & `ApiEnvelope<T>` Contract:** All feature controllers under `/api/mobile/v1/*` return `ApiEnvelope<T>` (data + meta warnings + correlationId) and `ProblemDetails` on error (`403 MOBILE_ACCESS_NOT_GRANTED`, `423 ACCOUNT_LOCKED`, `501 FEATURE_NOT_READY`).
5. **Realtime Push Channel:** `MobileRealtimeClient.cs:L31` opens a SignalR WebSocket to `{Base}/hubs/hr` passing JWT via `access_token` query parameter (handled by `JwtBearerEvents.OnMessageReceived` in `MobileApiServiceCollectionExtensions.cs:L38-46`), listening for `"DataChanged"` events (`Topic`, `Path`, `ChangedUtc`).

---

## 2. Implemented vs. `NotReadyProxy` Mobile API Surface `[VERIFIED vs. INCOMPLETE]`

Cross-referencing `BusinessServiceCollectionExtensions.cs` (registered before `AddMobileBusiness()`) against `MobileBusinessServiceCollectionExtensions.cs`:

- **27 VERIFIED Implemented Services (HTTP 200 live today):**
  - `IMobileSessionService`, `IMobileHomeService`, `IMobileConfigurationService`, `IMobileNotificationService`, `IMobileSearchService`, `IMobileCalendarService`, `IMobileProfileService`, `IApprovalService`, `IRecruitmentDashboardService`, `IInterviewService`, `IMobileEmployeeService`, `IProbationService`, `IAttendanceService`, `IAttendanceAnalyticsService`, `IShiftScheduleService`, `IMobileLeaveService`, `ILeavePolicyService`, `IMovementService`, `IGatePassService`, `IOnDutyService`, `IEmployeeKpiService`, `IEmployeeSelfService`, `IEmployeeMobileAccessService`, `IHrDashboardService`, `IWorkforceReportService`, `IMobilePayrollService`.
- **18 INCOMPLETE `NotReadyProxy` Stubs (HTTP 501 today):**
  - `IMobileDeviceService` (push registration), `IMobileTaskService`, `IRequisitionService`, `IMobileJobService` (mobile draft/publish — note `JobsController` GET uses real `IJobOpeningService`!), `IMobileApplicationService`, `ICandidateService`, `ICandidateDocumentService`, `IOfferService`, `IEmployeeDocumentService`, `IMobileOnboardingService`, `IShiftService` (roster swap), `IOffboardingService`, `IReimbursementService`, `IBenefitService`, `IHrRequestService`, `IReportService`, `IExportService`, `ISyncService`, `IProtectedFileService`, `ISupportService`.

---

## 3. Compatibility Risks & Zero-Breakage Strategy `[PROPOSED]`

| Risk | Why It Would Break Mobile Apps | Mitigation Under Federated Architecture |
|---|---|---|
| **1. Route Collision on `/api/mobile/v1/auth/token`** | Both `Vispl.HRManagement.Api` and `Vispl_Kapson.Api` define `[Route("api/mobile/v1/auth")]`. Hosting both together causes HTTP 500 `AmbiguousMatchException`. | **Eliminated by Federated Hosts:** HRMS mobile apps connect to **`https://hr.kapson.com/api/mobile/v1/*`** + **`/hubs/hr`**, while future Retail/POS/Customer mobile apps connect to **`https://api.kapson.com/api/store/v1/*`** and **`https://api.kapson.com/api/retail/v1/*`**! |
| **2. Ephemeral `trycloudflare.com` Base URL** | Current APKs hardcode `arnold-notes-relief-net.trycloudflare.com`. If the tunnel restarts, installed APKs fail with `"No connection to the Kapsons server."` | Deploy `Vispl.HRManagement.Host` to a permanent Azure App Service custom domain (`https://hr.kapson.com`), update `MobileApiOptions.DefaultBaseAddress` once, and implement tenant discovery (`GET /api/mobile/v1/discovery` — controller `MobileDiscoveryController.cs` already exists!). |
| **3. `Portal` Claim Name Drift** | `MobileAuthenticator.cs:L85` checks `issued.Portal` ∈ `["Hr"]` or `["Employee", "Candidate", "Hr"]`. | Keep HRMS JWT `portal` values strictly `"Hr"`, `"Employee"`, `"Candidate"` — never alter to Kapson's 16-portal enum strings when authenticating HR/Employee mobile clients. |
| **4. SignalR `/hubs/hr` Behind Load Balancer** | Multiple HRMS App Service instances without sticky sessions or SignalR backplane drop WebSocket reconnects and cross-instance `DataChanged` broadcasts. | Enable App Service **ARR Affinity** for single/small scale immediately; add Azure SignalR Service or Redis backplane only when HRMS exceeds 1 instance (see Doc `11`). |
| **5. Enterprise Account Termination / Mobile Revoke** | If an employee is terminated in Kapmanage or HRMS, mobile refresh tokens could remain valid up to `RefreshTokenDays`. | HRMS `MobileTokenService.RefreshAsync` ALREADY checks `!user.MobileAccessEnabled` and `!user.IsActive` on every refresh (`L163-175`) and revokes the entire rotation family! Ensure Kapmanage deactivation immediately pushes `IsActive=false` + `RevokeAllTokens` to HRMS. |
| **6. Future Kapson Retail Mobile Apps vs. HR Mobile Apps** | Avoid bloating `EmployeeApp` (which has Syncfusion MAUI) with Customer shopping or Store POS code. | Keep **3 clean mobile app families**: (1) Existing `Vispl.HRManagement.EmployeeApp` (ESS), (2) Existing `Vispl.HRManagement.Mobile` (HR Recruiters), (3) Future `kapson.com` Customer & Store Ops/POS apps consuming `Vispl_Kapson.Mobile.Client`. |
