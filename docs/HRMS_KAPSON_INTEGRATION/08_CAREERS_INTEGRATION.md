# 08 — Native `kapson.com` Careers Integration Plan

## 1. Code-Verified Audit of Existing HRMS Recruitment Surface `[VERIFIED]`

All 9 requested recruitment source files were inspected directly inside `F:\projects\deploymentadvancekapson\kapson\kapson`:

| File | Verified Status | Exact Capabilities & Gaps Found |
|---|---|---|
| `Vispl.HRManagement.BM.ITF\Recruitment\IJobOpeningService.cs` | `[VERIFIED]` | Exposes `GetPublishedAsync(tenantKey)`, `GetAllAsync(tenantKey)`, `GetPublishedBySlugAsync(tenantKey, slug)`, `GetByIdAsync(id)`, `SaveAsync(opening)`, `SetPublishedAsync(id, isPublished)`. |
| `Vispl.HRManagement.BM\Recruitment\JobOpeningService.cs` | `[VERIFIED]` | Computes calendar expiry dynamically (`EffectiveStatus`: if `ExpiresOn < today` → `"Expired"`), normalizes `tenantKey`/`slug`, deserializes `ResponsibilitiesJson` & `RequirementsJson`. **Note:** `GetPublishedAsync` returns `JobOpeningDto` which includes `SalaryMinimum`/`SalaryMaximum` — public list DTO must omit internal salary bounds unless explicitly flagged public! |
| `Vispl.HRManagement.Api\Recruitment\Controllers\PublicApplyController.cs` | `[VERIFIED + 1 GAP]` | `[AllowAnonymous] [Route("api/public/v1")]`. **Has:** `GET openings/{slug}?tenant=...` (returns `PublicOpeningDto` including `ScreeningQuestions`, `RequiredDocuments`, `ExpiresOn`) AND `POST openings/{slug}/apply?tenant=...` (`multipart/form-data` with `"payload"` JSON + file parts per document category, capped at `ApplicationDocumentRules.MaximumSubmissionBytes`, validates & submits via `IApplicationService.SubmitAsync`, **and triggers `ICandidateInvitation.InviteAsync`**). **CONFIRMED MISSING GAP:** No `GET /api/public/v1/openings?tenant=...` public list endpoint exists yet! |
| `Vispl.HRManagement.Api\Recruitment\Controllers\CandidateActivationController.cs` | `[VERIFIED]` | `[AllowAnonymous] [Route("api/public/v1/candidate")]`. `POST activation-link` (always returns `202 Accepted` to prevent email enumeration) and `POST activate` (sets 10+ char password from emailed token). |
| `Vispl.HRManagement.Api\Recruitment\Controllers\CandidateOnboardingController.cs` | `[VERIFIED]` | `[Route("api/candidate/v1")]`. Authorized via `candidate_id` JWT claim (`Permissions=[]`): `GET me` (`CandidateProgressDto`), `POST applications/{id}/offer` (accept/decline), `GET onboarding/{id}`, `POST onboarding/{id}/tasks/{taskId}/form`, `POST onboarding/{id}/tasks/{taskId}/document` (10 MB cap). |
| `Vispl.HRManagement.UI\...\Pages\Careers.razor` | `[VERIFIED]` | `/kapson/careers` & `/career/{TenantKey}/careers` — calls `IJobOpeningService.GetPublishedAsync(TenantKey)`. (Note: Filter chips on L21 are static spans, not wired to interactive filters yet.) |
| `Vispl.HRManagement.UI\...\Pages\JobDetails.razor` | `[VERIFIED]` | `/kapson/careers/{Slug}` — renders responsibilities, requirements, experience, and CTA to `ApplyToJob`. |
| `Vispl.HRManagement.UI\...\Pages\ApplyToJob.razor` | `[VERIFIED]` | `/kapson/careers/{Slug}/apply` — Interactive Server form supporting dynamic `ScreeningQuestions` (dropdown/text), `RequiredDocuments`, résumé upload (10 MB), consent checkbox, calls `IApplicationService.SubmitAsync` + `ICandidateInvitation.InviteAsync`, returns reference number + link to `/onboarding?tenant=kapson`. |
| `Vispl.HRManagement.UI\...\Pages\CandidateOnboarding.razor` | `[VERIFIED]` | `/onboarding` & `/career/{TenantKey}/onboarding` (1,381 LOC) — complete candidate sign-in, password activation, application tracker, offer response, and multi-section joining formalities & document upload portal. |

---

## 2. Target Native `kapson.com` Careers Architecture `[PROPOSED]`

**Rule:** `kapson.com` (`Vispl_Kapson.UI`) owns the luxury-brand candidate discovery, job detail, and application UX. **`Vispl.HRManagement` remains 100% authoritative for job openings, applications, documents, candidate accounts, and onboarding.** Zero candidate rows or résumés are stored in `KapsonStoreDb` or `KapsonCustomerAuthDb`.

```mermaid
sequenceDiagram
    actor Candidate
    participant KUI as "kapson.com (Vispl_Kapson.UI)"
    participant KBM as "Vispl_Kapson.BM + IAppCache"
    participant HRAPI as "HRMS Public API (/api/public/v1)"
    participant HRDB as "VisplHRManagement DB + Blob"

    Candidate->>KUI: GET /careers
    KUI->>KBM: GetPublishedCareersAsync()
    alt Cache Hit (2-5 min TTL)
        KBM-->>KUI: Cached PublicOpeningSummaryDto list
    else Cache Miss
        KBM->>HRAPI: GET /api/public/v1/openings?tenant=kapson
        HRAPI->>HRDB: IJobOpeningService.GetPublishedAsync("kapson")
        HRDB-->>HRAPI: Published & non-expired jobs
        HRAPI-->>KBM: 200 OK JSON
        KBM-->>KUI: Store in IAppCache + render ks-* UI
    end

    Candidate->>KUI: GET /careers/{slug}
    KUI->>HRAPI: GET /api/public/v1/openings/{slug}?tenant=kapson
    HRAPI-->>KUI: PublicOpeningDto (Responsibilities, ScreeningQuestions, RequiredDocs)

    Candidate->>KUI: Submit /careers/{slug}/apply (Form + Resume PDF)
    KUI->>HRAPI: POST /api/public/v1/openings/{slug}/apply?tenant=kapson (multipart/form-data)
    HRAPI->>HRDB: ApplicationService.SubmitAsync + CandidateInvitation.InviteAsync
    HRAPI-->>KUI: 201 Created (Reference ID, WasUpdate)
    KUI-->>Candidate: Branded Confirmation + Reference + Track Application Link
```

---

## 3. Exact Additions Required (Minimal & Clean)

### 3.1 In `Vispl.HRManagement` (One ~15-Line Endpoint Addition)
Add to `Vispl.HRManagement.Api\Recruitment\Controllers\PublicApplyController.cs`:
- `GET /api/public/v1/openings?tenant=kapson` (injecting existing `IJobOpeningService`) returning a sanitized `IReadOnlyList<PublicOpeningSummaryDto>` containing ONLY:
  - `Slug`, `Title`, `Department`, `Location`, `EmploymentType`, `WorkMode`, `Experience`, `Summary`, `ExpiresOn`, `PublishedUtc`
  - Filters out any job where `EffectiveStatus == "Expired"` or `!IsPublished`
  - **Excludes** `SalaryMinimum` / `SalaryMaximum` by default unless an explicit `PublishSalaryBand` flag is added later.
  - Emits `Cache-Control: public, max-age=120` and `ETag` for fast BFF revalidation.

### 3.2 Native Pages in `Vispl_Kapson.UI` (Using `ks-*` Editorial Design System)
1. **`/careers` (`CareersPage.razor` — Upgrade Existing):**
   - Replaces static `store.CareerOpenings` read with `IHrmsCareersGateway.GetPublishedOpeningsAsync("kapson")` behind `IAppCache` (3-min TTL + automatic fallback to last-known cached/DB openings if HRMS is temporarily unreachable!).
   - Interactive filters: Department, Location/Store, Work Mode, plus free-text search.
   - Store Locator cross-link: clicking a store location on `/stores` can link to `/careers?location=STR-CHD-01`.
2. **`/careers/{slug}` (`CareerDetailPage.razor` — New):**
   - Server-renders full `PublicOpeningDto` (`Summary`, `Responsibilities`, `Requirements`, `Location`, `EmploymentType`, `WorkMode`, `Experience`, `ExpiresOn`) in the `ks-*` editorial layout with JSON-LD `JobPosting` SEO schema.
   - Primary CTA: `Apply for this role →` (`/careers/{slug}/apply`).
3. **`/careers/{slug}/apply` (`CareerApplyPage.razor` — New):**
   - Renders personal fields (`FullName`, `Email`, `Phone`, `TotalExperienceYears`, `CurrentLocation`, `NoticePeriodDays`, `ExpectedCtc`), dynamically generated `Opening.ScreeningQuestions`, résumé (`<InputFile>` ≤ 10 MB), dynamic `Opening.RequiredDocuments`, and consent checkbox.
   - Streams `multipart/form-data` directly server-to-server from `Vispl_Kapson.BM` → HRMS `POST /api/public/v1/openings/{slug}/apply?tenant=kapson` (mapping HRMS `ProblemDetails` error codes like `RESUME_REQUIRED`, `FILE_TOO_LARGE`, `INVALID_FILE_TYPE` cleanly to inline validation messages).
4. **Confirmation & Candidate Tracking (`/careers/track`):**
   - On `201 Created`, renders native confirmation showing `result.Reference`, `"Updated earlier submission"` notice when `result.WasUpdate == true`, and clear instructions about the emailed activation link.
   - **Candidate Tracking & Onboarding (`1,381` LOC in HRMS — DO NOT REWRITE!):**
     - **Phase 1–2:** Button `"Track My Application ↗"` deep-links cleanly to `{HrmsPublicBaseUrl}/onboarding?tenant=kapson`.
     - **Phase 3 (Single-Domain UX):** Configure Azure Front Door / YARP path routing so `kapson.com/onboarding*`, `/api/public/v1/candidate/*`, and `/api/candidate/v1/*` proxy seamlessly to `Vispl.HRManagement.Host`, keeping the candidate on `kapson.com` end-to-end while HRMS remains the sole engine!

---

## 4. Handling HRMS Mail Links Correctly
In `Vispl.HRManagement.Mail\Shared\CandidateLinks.cs`, activation emails embed `MailSettings.PublicBaseUrl + "/onboarding?tenant=kapson&token=..."`.
- Ensure `MailSettings.PublicBaseUrl` is configured to the stable HRMS public domain (`https://hr.kapson.com`, or `https://kapson.com` once Front Door proxies `/onboarding`), never a rotating `*.trycloudflare.com` URL.
