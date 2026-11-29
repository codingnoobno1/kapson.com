# KAPSONS Retail ERP — Portal Specifications (Index)

> **Sources:** [Kapsons_Retail_ERP_Scope_Document.docx](file:///F:/projects/deploymentadvancekapson/Kapsons_Retail_ERP_Scope_Document.docx) (v0.1, 25 Nov 2026) · VISPL FinSys reference screens (`kapson/docs2/images refferenced`, 28 screens) · client-locked HRMS design (`kapson/scopedocs/web-portal`, W01–W08, S01–S11).
> **Status:** **Phase 1 Scope Locked** (8 active Phase 1 portals + frozen HRMS via direct SSO; 5 additional portals deferred to Phase 1B).
> **Coverage proof:** [20-scope-traceability-matrix.md](20-scope-traceability-matrix.md) — 17/17 modules, 12/12 additional areas, 51/51 requirement IDs mapped.

---

## 1. How many portals?

The Scope Document (Table 5) defines **5 channels**. We deliver them as **14 portals + 5 mobile apps**, on one login:

| Scope channel (Table 5) | Portals / apps |
|---|---|
| Head-office ERP | 02 Executive · **03 VISPL FinSys** · 04 Procurement, Planning & Replenishment · 07 Store Ops · 08 VM & PSPD · 09 Expansion · 10 CRM & Campaigns · 12 Fixed Assets · 13 HR & Payroll (HRMS) · 14 Security, Compliance & QC · 16 Platform Admin |
| Store POS & Mobile / Touch POS | 06 Store & Touch POS · app A1 |
| Mobile Reporting / KAPSONS apps | (07 + 02 on mobile) app A2 · HRMS apps A3, A4 |
| Vendor / B2B Portal | 11 Vendor / B2B |
| KAPSONS.com | 15 kapson.com storefront & online ops · future app A5 |

### Phase 1 Locked Roster (8 Portals + Frozen HRMS via Direct SSO)

| # | File | Portal | Phase | Primary users | Scope ref |
|---|---|---|---|---|---|
| 03 | [03-vispl-finsys.md](03-vispl-finsys.md) | **VISPL FinSys (RBAC-split workspaces)** — one engine/codebase scoped per role (Accounts, Masters, Warehouse/Stock, Management), built group-by-group (`F1`–`F7`) | **Phase 1** | Accounts, master team, warehouse, management | #1, #2, #4, #14, §4.1, §6.2–6.3, §7.1 |
| 04 | [04-procurement-planning-replenishment.md](04-procurement-planning-replenishment.md) | Retail Procurement, Planning & Replenishment (brand selection, PO↔SO, buying plan, min/max, replenishment engine, IST planner, SCM, own-brand production) | **Phase 1** | Buyers, purchase, SCM, Ops | #1, #2, #8, §6.1, §7.2, §8, §9 |
| 06 | [06-store-touch-pos.md](06-store-touch-pos.md) | Store & Touch POS | **Phase 1** | Cashiers, store managers | #5, #10, SL-01..04 |
| 07 | [07-store-operations-kpi.md](07-store-operations-kpi.md) | Store Operations & Mobile Reporting | **Phase 1** | Regional / store ops | #9, Table 8 |
| 10 | [10-crm-loyalty-campaigns.md](10-crm-loyalty-campaigns.md) | CRM, Loyalty & Campaigns | **Phase 1** | Marketing | #6, #7 |
| 11 | [11-vendor-b2b-portal.md](11-vendor-b2b-portal.md) | Vendor / B2B Brand Portal | **Phase 1** | Brands (external) | #11, PL-04, RP-06 |
| 15 | [15-kapson-com-storefront.md](15-kapson-com-storefront.md) | **`kapson.com` Storefront & Dedicated Storefront Admin** (store visibility, Store×Brand matrix, per-store stock + safety buffer, online & KAPSONS NOW store-specific pricing/discounts, Boutique CMS, fulfilment) | **Phase 1** | E-Commerce Manager, Store Staff, Customers | §2.4 Online |
| 16 | [16-platform-administration.md](16-platform-administration.md) | Platform Administration (shared users, RBAC roles, audit logs, scheduled Excel jobs) | **Phase 1** | IT / Super Admin | §4.4, Table 16 |
| 13 | [13-hr-payroll-hrms.md](13-hr-payroll-hrms.md) | HR & Payroll — **original VISPL HRMS** (already built & client-locked; direct SSO wiring + Excel export W-55) | **Phase 1 (SSO)** | HR, all staff | #3 |

### Deferred to Phase 1B (Existing Pages Kept Untouched During Phase 1)

| # | File | Portal | Primary users | Scope ref |
|---|---|---|---|---|
| 02 | [02-executive-director.md](02-executive-director.md) | Executive & Director Desk (cross-business) | MD, leadership | Table 15, §2.4 |
| 08 | [08-visual-merchandising-pspd.md](08-visual-merchandising-pspd.md) | Visual Merchandising & PSPD | VM / Studio | §5.2, VM-01..06 |
| 09 | [09-store-expansion-bd-projects.md](09-store-expansion-bd-projects.md) | Store Expansion (BD → Projects → Ops) | BD, Projects, Director | §5.1 |
| 12 | [12-fixed-assets.md](12-fixed-assets.md) | Fixed Assets & Maintenance (separate portal per §2.4) | Admin / facilities | §2.4 |
| 14 | [14-security-compliance-quality.md](14-security-compliance-quality.md) | IT Security, CS Compliance, Quality & Request Routing | IT, CS, QC | §2.4, Table 8 |

### Supporting documents

| # | File | Purpose |
|---|---|---|
| 01 | [01-connectivity-master-data.md](01-connectivity-master-data.md) | How every portal connects: kapson.com ↔ brands ↔ stores ↔ warehouses ↔ stock ↔ FinSys ↔ HRMS; current gaps G1–G10; connections C-01..C-12 |
| 05 | [05-kapsons-mobile-apps.md](05-kapsons-mobile-apps.md) | 5 mobile apps (Touch POS, Mobile Reporting, HR app, Employee app, future Customer / KAPSONS NOW) |
| 17 | [17-excel-automation-standard.md](17-excel-automation-standard.md) | One Excel engine: exports everywhere, 13 import templates, scheduled e-mailed reports |
| 18 | [18-dashboard-ui-standard.md](18-dashboard-ui-standard.md) | VISPL FinSys visual grammar, clickable KPI tiles, chart kit, drill-down rule |
| 19 | [19-phase-2-modules.md](19-phase-2-modules.md) | Phase 2 modules #12–#17 and where each plugs in |
| 20 | [20-scope-traceability-matrix.md](20-scope-traceability-matrix.md) | Every Scope Doc item → portal |

---

## 2. How VISPL FinSys is structured (RBAC-Split)
The reference screens show one researched POC/blueprint (login, top bar, sidebar with Masters · Inventory · Stock · Trade Reports · Budget · Vouchers · Financial Reports · Administration). We keep **one FinSys engine/codebase** with strict client-required fields from the Scope Document and KAPSONS additions marked ★ (FIFO lot-per-bill, auto TCS, brand size/colour mapping, Core/Fashion, grades, sub-brands, gate pass + 3-way match, own-brand EAN, locations = warehouses + stores + dark stores), **split by RBAC into role-scoped workspaces** (Accounts, Masters, Warehouse/Stock, Finance Management) and built group-by-group (`F1`–`F7`).
All other portals **read FinSys masters and post into FinSys stock and ledger** — nothing is duplicated.

---

## 3. Template every portal file follows
1 Purpose & users · 2 What exists today · 3 Navigation · 4 Dashboard KPIs (formula + click target) · 5 Charts (click target) · 6 Screens & workflows · 7 Excel · 8 Connections · 9 Data model · 10 Acceptance checks.

---

## 4. One login, role-based landing

| Role | Lands on |
|---|---|
| Platform Admin / Director | 02 Executive Dashboard |
| Accounts / CFO | 03 FinSys — Executive Financial Dashboard |
| Master team / warehouse | 03 FinSys — Item Master / Stock Summary |
| Buyer / purchase / SCM | 04 Procurement Dashboard |
| Store manager / cashier | 06 POS |
| Ops / regional | 07 Ops Dashboard |
| VM / Studio | 08 PSPD Dashboard |
| BD / Projects | 09 Pipeline |
| Marketing | 10 Campaigns |
| E-Commerce / Digital Merchandising | 15 `kapson.com` Storefront Admin |
| HR | 13 **original HRMS dashboard** (same tab, SSO) |
| Brand partner | 11 Vendor portal |
| Facilities | 12 Assets |

Login = User ID + Password (+ Remember me, Forgot password, Vendor sign-in link). Company, Branch/Location and FY are switched in the top bar **after** login; portals are switched from the sidebar, top-bar switcher or MDI tabs.

---

## 5. Locked Phase 1 Build Sequence
1. **HRMS Direct SSO Wiring (Quick Win):** Route HR users & HR portal link directly to the frozen `/hr/kapson/dashboard` via SSO (retire `/kapmanage/hr` stub) + add `"← Back to KAPSON ERP"` in `HrNav.razor`.
2. **Foundation + FinSys Core (`F1`–`F3`):** Single Master Data (`Brand`, `Location`, `Style/SKU`, `StockLot`, `StockMovement`), unified Excel import/export engine, and RBAC-scoped FinSys Masters + Inventory/GRN/Transfers + Stock.
3. **Core Retail Flow:** Procurement/Replenishment + Store Touch POS + Store Ops KPI (real FIFO stock moving WH → Store → POS sale).
4. **CRM/Campaigns + Vendor Portal:** Real promo/discount rules (`Core ≤ 15%` / `Fashion ≤ 45%`) and vendor PO/ASN flow.
5. **`kapson.com` Storefront Admin + Live Website Cutover:** Store online visibility, Store×Brand matrix, real per-store FIFO stock + safety buffers, online & KAPSONS NOW store-specific pricing/markdowns, live CRM promos (removing hard-coded `"KAPSON10"`).
6. **FinSys Finance (`F4`–`F7`):** Trade Reports, Budget, Vouchers/TCS/Approvals, Financial Reports (TB/P&L/BS), and clickable KPI dashboards.
7. **Phase 1B & Phase 2:** Deferred portals (02, 08, 09, 12, 14) followed by Phase 2 modules ([19-phase-2-modules.md](19-phase-2-modules.md)).

---

## 6. Words never shown to business users
`4-DB`, `Zone A/B`, `RS256`, `M2M`, `Outbox`, `Idempotent`, `RBAC claims`, `Process ERP Outbox`, `Phase 3 & 4`, raw permission keys. These live only in Platform Admin › System Diagnostics.
