# 13 — HR & Payroll: the **Original VISPL HRMS** (client-locked) + HR App + Employee App

> Scope Doc §2.2 #3 *Payroll — HR and payroll functions.* Already built and client-approved in `kapson/kapson` (`Vispl.HRManagement.*`).
> **Rule: the HRMS UI is frozen by the client. We do not redesign it. We connect to it and add only what its own spec already requires (Excel export, W-55).**

---

## 1. Why you cannot see the original HRMS dashboard today

The original dashboard **still exists and is deployed** — it was never deleted:

| What | Where | Verified |
|---|---|---|
| Original HR dashboard | `https://app-kapson-hrms-dev-um4u7q.azurewebsites.net/hr/kapson/dashboard` | ✅ live (redirects to `/hr/kapson` sign-in when not logged in) |
| Code | `kapson/kapson/Vispl.HRManagement.UI/Components/Hr/Pages/HrPortalDashboard.razor` (1,448 lines) | ✅ untouched |
| SSO from Kapson | `/identity/hr/sso/login?tenant=kapson&returnUrl=/hr/kapson/dashboard` → Kapson `/connect/authorize` (PKCE) → back to HRMS | ✅ 302 chain verified live |

**The cause is on the Kapson side, not in HRMS:**

1. Clicking **HR** in `/kapmanage` opens Kapson's own `/kapmanage/hr` *stub page* (4 KPI tiles, 3 cards, a store-sync list) built inside the Kapson app — **not** the HRMS dashboard.
2. The real dashboard is only reachable through a small **"Launch HR Web Portal (Single Sign-On) ↗"** button that opens a **new browser tab** — easy to miss, and blocked by some pop-up settings.
3. The Kapson VISPL redesign restyled that stub, which made it look like "the HR portal", hiding that the original one is behind it.

### Fix (planned)
| # | Change | Where |
|---|---|---|
| H-1 | HR users (`AccountPortal.Hr`) land **directly** on the original HRMS dashboard after Kapson login — same tab, via the existing SSO hop. No stub page. | Kapson `PortalLandingResolver` |
| H-2 | Sidebar item **HR & Payroll** for Platform Admin / Director opens the original HRMS in the same tab (SSO). | Kapson `VisplShellChrome` |
| H-3 | `/kapmanage/hr` stub is retired; its only unique feature ("Sync Stores, Company & Cost Centres → HRMS") moves to **Admin › Locations** (it already runs automatically on store save). | Kapson |
| H-4 | HRMS gets a small **"← Back to KAPSON ERP"** link in its top bar (only when the session came from Kapson SSO). This is the only visual change to HRMS. | HRMS `HrNav.razor` |
| H-5 | Confirm which Kapson accounts may SSO into HRMS (HR portal accounts + Platform Admin) and that each maps to an HRMS role; show a clear message instead of a blank page if not. | Both |

---

## 2. Purpose & users

| User | Uses |
|---|---|
| HR team | Employee master (8 sections), recruitment ATS, onboarding, attendance, shifts, leave, gate pass, loans, payroll, bank transfer, reports |
| Department heads | Approvals (leave, gate pass, change requests) |
| All employees | Employee App (attendance punch, leave, payslips, gate pass QR) |
| HR managers on the move | HR Mobile App (dashboard, approvals, jobs, applicants, interviews) |

---

## 3. The original HRMS web portal (as built — do not change)

### 3.1 Shell (client-locked "phase D, D-3")
- Blue left sidebar (collapsible icon rail) + blue top bar: `HR Management, Dashboard — Employee Leave Status, Attendance & Milestone Tracking System`, `CURRENT: <date>`, `LAST LOGIN: <time>`, bell with unread count, profile menu.
- ☰ **App menu** mega-overlay with 4 tabs: `⚙️ APP Configuration` (26-card master catalogue) · `👤 Employee` · `💰 Salary Management` · `👥 Employee Report` (refs S01–S04).

### 3.2 Sidebar (locked)
| Group | Items → route |
|---|---|
| Dashboard | Dashboard → `/hr/kapson/dashboard` |
| Employee | New Employee → `employees/new` · Birthday → `dashboard#birthdays` · Anniversaries → `dashboard#anniversaries` |
| Attendance | Late Coming → `attendance#late` · Miss Punch → `attendance#miss-punch` · Attendance Overview → `reports/attendance-monthly` |
| Leave Management | Pending Approval → `leave` · Leave Balance → `leave#balances` |
| Out & Pass | Going Out → `attendance#movement` · Gate Pass → `attendance#gate-pass` |
| Calendar | Events & Holidays → `dashboard#events` |
| Reports | Analytics → `attendance` |
| More | People · Recruitment · Settings |

### 3.3 Main dashboard — clickable KPI tiles (W01)
Scope filter bar: **Company · Unit · As of · Apply filters**. Historical banner when As-of ≠ today.

| ID | Tile | Formula (spec `01-kpis.md`) | Click opens |
|---|---|---|---|
| K-A-01 | Total Employees | Active employees in scope on as-of date | `/hr/kapson/dashboard/kpi/total-employees` (filtered people list) |
| K-A-02 | Present Today | Attendance status Present/Partial, % of total | `/dashboard/kpi/present-today` |
| K-A-03 | On Leave | Approved leave covering as-of date | `/dashboard/kpi/on-leave` |
| K-A-04 | Not In Yet / Absent | Expected, no punch, no approved leave | `/dashboard/kpi/absent` |
| K-A-05 | Late Coming | First punch > shift start + grace | `/dashboard/kpi/late-coming` |
| K-A-06 | Pending Approval | Leave requests the caller can decide — "View All ›" | `/dashboard/kpi/pending-approval` |

Every drill-down page (`HrDashboardKpi.razor`) keeps company / unit / as-of in the query string and has a search box.

### 3.4 Dashboard widgets & charts (W01–W08)
| Widget | Type |
|---|---|
| Company Policies & Leave Rules | Policy cards + modal with read acknowledgement |
| 🎂 Birthdays / 🎉 Anniversaries | Tabbed lists Today / Belated / Upcoming |
| ⏰ Late Coming List (Today) | Table with delay & cumulative late (as-on / month / week) |
| 📅 Upcoming Events & Holidays | Table |
| ⏳ Leaves Pending Verification & Approval | Table with inline ✓ / × / view |
| 📊 Leave Balance (Employee-wise) / 🏭 (Department-wise) | Tables, one column per active leave policy, utilisation bar |
| 📈 Leave Category Distribution | **Donut** (G-01) |
| 📊 Department-wise Leave Usage | **Grouped bar** (G-02) |
| 📉 Monthly Leave Trend (6 months) | **Trend line** (G-03) |
| 🎯 Leave Status Overview | **Pie** (G-04) |
| 📋 Pending Leave Year-End (Dept-wise) | Summary cards (G-09) |
| 📊 Leaves by Type (Monthly) + Usage by Date | Progress bars (G-05) + **stacked bar** per working day (G-06) |
| Missing punches · Out of office (personal / official) · Gate pass approvals · Applicants by open position · Employee app access | Tables |

### 3.5 Other HRMS screens (built)
People / employee master (8 sections, card + list view), org hierarchy, change requests, recruitment, attendance, leave, loans, payroll generate (division / department / individual), salary preview, mark-paid, transfer-to-bank, bank accounts, grade salary, designations, masters catalogue, employee-app settings, reports: **Attendance Monthly, Employee Detail, Loans, Salary Register**. Public: `/kapson/careers`, job detail, apply, candidate onboarding.

### 3.6 HRMS admin (`/admin/*`)
Tenants, accounts, roles, masters, holidays, leave policies, shifts, policies, job openings, career site, mail, media.

---

## 4. The two mobile apps (built)

| App | Project | Screens | Design ref |
|---|---|---|---|
| **HR Mobile App** (Blazor Hybrid / MAUI) | `Vispl.HRManagement.MobileApp` | Sign-in, Dashboard (KPI row, interviews, analytics), Attendance, Leave Approvals, People, Manage Jobs, Applicants, Interviews, Notifications, Masters, Modules, Settings, Connect | `scopedocs/screen-references/01–09`, `hr-mobile-visual-map.md` |
| **Employee App** (MAUI) | `Vispl.HRManagement.EmployeeApp` (+ `Vispl.HRManagement.Mobile*`) | Sign-in, change password, attendance punch, leave, payslips, gate pass QR (per `docs/employee-app/*`) | `scopedocs/app2/1–7` |

Both call the same HRMS API (`Vispl.HRManagement.Api`) hosted at the permanent Azure URL. No Kapson change needed beyond making sure enterprise accounts that are also employees resolve correctly (lifecycle inbox already maps joiners/leavers).

---

## 5. What is genuinely missing in HRMS (from its own spec, not new design)

| Item | Spec ref | Plan |
|---|---|---|
| **Excel / CSV / PDF export on every table** | `03-charts-and-widgets.md` W-55 | Add the shared export toolbar (see [17](17-excel-automation-standard.md)) to: salary register, attendance monthly, employee detail, loans, leave balance (both), late coming, pending approvals, missing punches, gate passes, people list, KPI drill-downs |
| Bulk approve | W-61 | Checkbox column + bulk toolbar on pending leave / gate pass |
| Sortable headers, pagination, column chooser | W-22..24 | In `HrDataTable` once, applies everywhere |
| Chart tooltip & legend toggle | W-40, W-42 | In `HrDonutChart`, `HrBarChart`, `HrTrendChart` |

These are additions inside existing components; **layout, colours, and navigation stay exactly as locked.**

---

## 6. Connections (HRMS ↔ Kapson)

| Direction | Data | Mechanism | Status |
|---|---|---|---|
| Kapson → HRMS | Login (SSO) | OIDC + PKCE (Kapson is the identity provider) | ✅ |
| Kapson → HRMS | Company, stores (locations), cost centres | Org-master sync on store save | ✅ |
| HRMS → Kapson | Job openings → kapson.com/careers; applications back | Careers API | ✅ |
| HRMS → Kapson | Joiner / mover / leaver → enterprise account create/disable | Lifecycle inbox | ✅ |
| HRMS → FinSys | Payroll & loan journals by **store cost centre** | Accounting outbox | ✅ |
| HRMS → Kapson | Headcount, present %, pending approvals for **Executive dashboard** tile | Summary API | ✅ (used by stub today; reuse in portal 02) |
| Kapson → HRMS | New store handed over (portal 09) → new location + cost centre | Org-master sync | 🔜 wire to handover |
| HRMS → Kapson Store Ops | Store staff present today vs roster → Store KPI "staffing" tile | Summary API (per location) | 🔜 new endpoint |

---

## 7. Acceptance checks

1. HR user `KPS-HR-0601` signs in at `/kapmanage/login` → lands on **`/hr/kapson/dashboard`** (blue locked UI) in the same tab, no stub page.
2. Platform Admin clicks **HR & Payroll** in the Kapson sidebar → same original dashboard; "← Back to KAPSON ERP" returns to the Executive dashboard.
3. Each of the 6 KPI tiles opens its drill-down list with the same company/unit/as-of filters.
4. Salary Register, Attendance Monthly, and Leave Balance each export a correct `.xlsx` with totals.
5. Saving a store in Kapson Admin creates/updates the HRMS location and cost centre.
6. HR mobile app and Employee app sign in against the live HRMS API.
