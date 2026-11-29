# 05 — KAPSONS Mobile Apps (channels, not separate portals)

> Scope Doc §2.2 #9 Mobile Reporting, #10 Mobile & Touch POS, §2.4 KAPSONS mobile apps, §2.4 Online (future app & KAPSONS NOW), Table 5 channels, Table 16 Usability (*mobile and touch-friendly; reports reachable from mobile*).
>
> Mobile apps are **front-ends on the same APIs** as the web portals. No separate data, no separate rules.

---

| # | App | Users | Built on (web portal) | Status today | Key screens |
|---|---|---|---|---|---|
| A1 | **Touch POS App** (tablet / mobile) | Cashiers, store staff | 06 Store & Touch POS | ❌ not built | Scan/tap billing, FIFO lot, two-MRP pop-up, returns with verification, promotions, loyalty, tender, receipt, offline queue |
| A2 | **KAPSONS Mobile Reporting App** | Store managers, Ops, Director | 07 Store Ops, 02 Executive | ❌ not built (pattern exists in HRMS apps) | KPI tiles (daily / weekly / yearly targets), store scorecard, push & pull alerts, photo upload & approvals (VM mannequins, project checkpoints), replenishment approvals |
| A3 | **HR Mobile App** | HR managers | 13 HRMS | ✅ built (`Vispl.HRManagement.MobileApp`) | Dashboard, attendance, leave approvals, people, jobs, applicants, interviews, notifications, masters |
| A4 | **Employee App** | All employees | 13 HRMS | ✅ built (`Vispl.HRManagement.EmployeeApp`) | Punch in/out, leave, payslips, gate pass QR, change password |
| A5 | **Customer App / KAPSONS NOW** (future) | Customers | 15 kapson.com | 🔜 future (§2.4) | Browse, nearby store stock, click & collect, 30-minute dark-store delivery |

## Rules
- Each app is enabled/disabled per tenant from Platform Administration › Channels & Apps (existing DB switches for customer mobile, enterprise mobile, POS APIs).
- Enterprise apps use the same KAPSONS login and opaque user IDs (§4.4); device registration and minimum app version already exist.
- Every dashboard tile in an app opens the same drill-down list as the web (18 §3), simplified for mobile.
- Push alerts come from the same alert rules as the web bell (07).

## Acceptance
1. A store manager sees the same "Sales vs Target" figure on the mobile app and the web scorecard.
2. A VM mannequin photo uploaded on mobile appears in the web approval queue.
3. Touch POS bill posted offline syncs and deducts the correct FIFO lot when back online.
