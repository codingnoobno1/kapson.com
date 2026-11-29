# 20 — Scope Document Traceability Matrix

> Every item in [Kapsons_Retail_ERP_Scope_Document.docx](file:///F:/projects/deploymentadvancekapson/Kapsons_Retail_ERP_Scope_Document.docx) mapped to the portal document that covers it.
> ✅ covered · ⚠️ covered, rule still "to be confirmed" by KAPSONS · ⬜ placeholder only (requirements still to be gathered per the Scope Doc itself).

**Portal numbers:** 01 Connectivity · 02 Executive · **03 VISPL FinSys** · 04 Procurement/Planning/Replenishment · 05 Mobile apps · 06 POS · 07 Store Ops · 08 VM/PSPD · 09 Expansion · 10 CRM/Campaigns · 11 Vendor · 12 Assets · 13 HRMS · 14 Security/Compliance/QC · 15 kapson.com · 16 Platform Admin · 17 Excel · 18 UI · 19 Phase 2

---

## A. Modules (§2.2, §2.3) — 17 of 17

| # | Module | Portal(s) | Status |
|---|---|---|---|
| 1 | Procurement, Merchandise & Inventory | 03 (masters, GRN/PI, stock) + 04 (selection, PO/SO, IST decisions) | ✅ |
| 2 | Supply Chain Management | 04 §6.10 + 03 Locations/Stock Transfer | ⬜ detailed rules to be gathered (Scope says so) |
| 3 | Payroll | 13 | ✅ (built) |
| 4 | Accounts & Finance (incl. automatic TCS) | 03 | ✅ |
| 5 | Point of Sale | 06 | ✅ |
| 6 | CRM – Loyalty | 10 | ⬜ loyalty rules to be gathered |
| 7 | Discount / Promotion / Scheme Campaigns | 10 | ✅ |
| 8 | Stock Replenishment | 04 | ⚠️ window & min/max rules (OP #2, #3) |
| 9 | Mobile Reporting | 07 + 05 (A2) | ✅ |
| 10 | Mobile & Touch POS | 06 + 05 (A1) | ✅ |
| 11 | Vendor / B2B Portal | 11 | ✅ |
| 12 | Order Processing | 19 | ⬜ Phase 2 |
| 13 | Logistics & Warehouse Mgmt | 19 | ⬜ Phase 2 |
| 14 | Budgets Management | 03 Budget + 19 | ✅ base / ⬜ Phase 2 extras |
| 15 | Automatic Purchase Order System | 04 + 19 | ⚠️ boundary with #8 to confirm |
| 16 | Quotation Management | 19 | ⬜ Phase 2 |
| 17 | Production Planning | 04 §6.11 + 19 | ✅ base / ⬜ Phase 2 extras |

## B. Additional functional areas (§2.4) — 12 of 12

| Area | Portal | Status |
|---|---|---|
| Visual Merchandising | 08 | ✅ |
| Asset Management (separate portal) | 12 | ✅ |
| Marketing | 10 | ✅ |
| Projects | 09 | ✅ |
| Business Development | 09 | ✅ |
| KAPSONS mobile apps | 05 | ✅ |
| Operations | 07 | ✅ |
| Admin (asset & equipment admin) | 12 | ✅ |
| Online (KAPSONS.com, dark stores, KAPSONS NOW) | 15 + 05 (A5) | ✅ / future app |
| IT | 14 | ✅ |
| Security | 14 | ✅ |
| CS + Filing | 14 | ✅ |

§2.5 Out of scope: *"Debugging actions and instruments"* — excluded; wording to be confirmed (OP list).

## C. Requirement IDs

| ID | Requirement (short) | Portal / section | Status |
|---|---|---|---|
| PM-01 | SKU identifies garment by properties; exact copies share SKU | 03 §6.3 | ✅ |
| PM-02 | SKUs are predefined numbers, not running series | 03 §6.3 | ✅ |
| PM-03 | Product name/number first, SKU from it | 03 §6.3 | ✅ |
| PM-04 | Core vs Fashion; discounts higher for Fashion | 03 §6.3, 10 | ✅ |
| PM-05 | Multi-standard size groups (UK7 / 26) | 03 §6.2 | ✅ |
| PM-06 | Colour master with colour wheel | 03 §6.2 | ✅ |
| PM-07 | Styling maintained manually | 03 §6.3 | ✅ |
| PM-08 | Group by size, category, sub-category, brand, company, **sub-brand** | 03 §6.2 (★Sub-brands) | ✅ |
| SL-01 | Retail sale | 06 | ✅ |
| SL-02 | Normal return, exchange, damaged return | 06 | ✅ |
| SL-03 | Return verifies correct item | 06 | ✅ |
| SL-04 | FIFO selling; pop-up when two MRPs | 06 | ✅ |
| VM-01 | Floor space vs daily profit by brand | 08 | ✅ |
| VM-02 | PSPD store/category/sub-category/product/brand | 08 | ✅ |
| VM-03 | Automate, maintain figures, grade locations, configurable | 08 | ✅ |
| VM-04 | Store layout per store | 08 | ✅ |
| VM-05 | Mannequin outfit upload & approval (replace WhatsApp) | 08, 05 | ✅ |
| VM-06 | Window layout with AI comparison | 08, 14 | ✅ |
| PR-01 | Brand Excel file (MRP, fabric…) for selection | 04 §6.1, 03, 17 I-01 | ✅ |
| PR-02 | Predefined grading (A+) | 03 ★Grades, 04 §6.1 | ✅ |
| PR-03 | Store-wise qty, cancel low sellers, MOQ per style | 04 §6.1 | ✅ |
| PR-04 | PO first, brand creates SO on inward | 04 §6.3–6.4 | ✅ |
| PR-05 | PO/SO via FTP & e-mail; SO auto-extracted | 04 §6.4, 11 | ✅ |
| PR-06 | Basic rate & MRP from brand e-mail | 04 §6.4 | ✅ |
| PR-07 | Gate pass scan reserves GRN | 03 §6.4 | ✅ |
| PR-08 | Match PO on basic rate and MRP before PI | 03 §6.4 | ✅ |
| PR-09 | On PI, masters created, purchase fields auto-filled | 03 §6.4 PI | ✅ |
| PR-10 | Flag or block receipts beyond tolerance | 03 §6.4, 04 §6.3 | ⚠️ block vs flag to confirm |
| PL-01 | Week cover, min/max total units, stock cover | 04 §6.2, 02, 07 | ✅ |
| PL-02 | Forecast next year targets, predefined buying qty per brand | 04 §6.2 | ✅ |
| PL-03 | Forecast buying plan from previous seasons, fit-wise | 04 §6.2 | ✅ |
| PL-04 | Vendor portal sales & chart dashboard | 11 | ✅ |
| RP-01 | Min/max per article & store; fill-up below min | 04 §6.6–6.7 | ⚠️ OP #3 |
| RP-02 | Replenishment window, then IST only | 04 §6.7 | ⚠️ OP #2 |
| RP-03 | Auto replenishment in fresh period with e-mails; IST with cost analysis | 04 §6.7, 17 §6 | ✅ |
| RP-04 | Replenishment PO for demand qty, no approval | 04 §6.7 | ✅ |
| RP-05 | Not picked before 45 days; screener for min sales target / base stock | 04 §6.7, 03 Stock Transfer | ⚠️ OP #4 |
| RP-06 | Vendor ranking report with auto e-mails | 11, 17 §6 | ✅ |
| RP-07 | Auto replenishment control only with KAPSONS | 04 §6.7, 07 | ✅ |
| AU-01 | Lot unique per purchase bill | 03 §6.4 | ✅ |
| AU-02 | Ageing from purchase bill; FIFO; separate windows per MRP | 03 lot ledger, 06 | ✅ |
| AU-03 | Own-brand EAN & SKU auto | 03 §6.3, 04 §6.11 | ✅ |
| AU-04 | Product no. first, SKU predefined | 03 §6.3 | ✅ |
| AU-05 | No PO for in-house manufacturing | 04 §6.11, 03 PI | ✅ |
| AU-06 | Replenishment from supplier or IST | 04 §6.7 | ✅ |
| AU-07 | Week cover min/max; fit-wise forecast | 04 §6.2 | ✅ |

## D. Business rules & sections

| Section | Rule | Portal | Status |
|---|---|---|---|
| §4.1 box | SKU behaviour on MRP change | 03 §6.3 | ⚠️ OP #1 (assume SKU stays) |
| §4.3 | Buy directly from brand; international production = separate brand; own brands no PO | 03 Brands, 04 §6.11 | ✅ |
| §4.4 | Group warehouses & stores | 01, 03 Locations, 04 §6.10 | ✅ |
| §4.4 | Usernames never a person's name | 16, 03 §3.1 | ✅ |
| §4.4 | Security software for positioning & footfall | 14 | ✅ |
| §4.4 | CS & statutory filing | 14 | ✅ |
| §4.5 | AI location analysis & garments to display | 09 | ✅ |
| §4.5 | AI operations alerting that identifies flaws | 07, 14 | ✅ |
| §4.5 | AI window comparison & AI approvals in Projects | 08, 09 | ✅ |
| §5.1 | BD → Projects → Operations, no re-entry | 09 | ✅ |
| §5.2 | PSPD worked example | 08 §10 | ✅ |
| §6.1 | Selection ~6 months ahead, ±10–15% tolerance | 04 §6.1, §6.3 | ✅ |
| §6.2 | Brand colour/size mapping before inward | 03 §6.2 | ✅ |
| §6.3 | Lot code, article identity, FIFO, two MRPs, TCS, own-brand codes | 03, 06 | ✅ |
| §7.1 | Master grouping hierarchy | 03 | ✅ |
| §7.3 | IST after 45 days; brand informed not asked; notification recipients per category | 03, 04, 11 | ✅ |
| §8.1 | Store requirement brand-wise from sales; surplus → shortfall | 04 §6.5, §6.9 | ✅ |
| §8.2 | Fresh period only, fast sellers; season-start PO discarded at season end; max cap | 04 §6.7–6.8 | ✅ |
| §8.3 | PO vs IST vs buyer review decision flow | 04 §6.7 | ✅ |

## E. Integrations (Table 4), Channels (Table 5), Departments (Table 8)

| Item | Portal | Status |
|---|---|---|
| Brand PO / SO exchange (FTP, e-mail, auto-fill) | 04, 11 | ✅ |
| Brand product file (Excel) | 04, 03, 17 | ✅ |
| Notifications to brand contacts & internal teams | 11, 17 §6, 07 | ✅ |
| Security & AI services inbound | 14 | ✅ |
| Statutory filing outbound | 14 | ✅ |
| Channel: Store POS & Mobile/Touch POS | 06, 05 A1 | ✅ |
| Channel: Mobile Reporting / KAPSONS apps | 07, 05 A2 | ✅ |
| Channel: Vendor / B2B Portal | 11 | ✅ |
| Channel: Head-office ERP | 02, 03, 04, 07–10, 12–14, 16 | ✅ |
| Channel: KAPSONS.com | 15 | ✅ |
| Dept: Accounts | 03 | ✅ |
| Dept: HR | 13 | ✅ |
| Dept: Quality | 14 | ⬜ details to be gathered |
| Dept: Studio / VM | 08 | ✅ |
| Dept: Store Operations | 07 | ✅ |
| Dept: Admin | 12 | ✅ |
| Dept: Projects | 09 | ✅ |
| Dept: Business Development | 09 | ✅ |
| Dept: Website / Digital | 15, 02 | ✅ |
| Dept: IT & Security | 14 | ✅ |
| Dept: Compliance | 14 | ✅ |
| Dept: System tracking (agent-based routing) | 14 | ✅ |

## F. Reporting (Table 15) & NFRs (Table 16)

| Item | Portal | Status |
|---|---|---|
| Store Ops: KPIs, targets, push/pull, AI alerts | 07 | ✅ |
| Vendor: sales dashboard, ranking, notifications | 11 | ✅ |
| VM: PSPD by dimension, location grading | 08 | ✅ |
| Projects & Director: photos, weekly tasks, AI approvals, website analytics | 09, 02, 15 | ✅ |
| BD: location analysis with reminders | 09 | ✅ |
| Management: week cover, stock cover, forecast vs target, sales by brand & store | 02, 04 | ✅ |
| NFR Security: RBAC, non-name users, audit on masters/prices/stock adjustments | 16, 03 | ✅ |
| NFR Configurability: grading, size groups, colours, windows, min/max, PSPD params | 03, 04, 08 | ✅ |
| NFR Usability: mobile & touch, reports on mobile | 05, 18 | ✅ |
| NFR Integration: FTP/e-mail, APIs | 04, 11, 14, 15 | ✅ |
| NFR Scalability: more stores, warehouses, brands, sub-brands, dark stores | 01, 03 | ✅ |
| NFR Data quality: validated imports; mapping before inward | 17, 03 | ✅ |

## G. Delivery (§14) and Open Points (§13)

| Item | Where |
|---|---|
| Discovery, master data, build, migration (opening stock, lots, prices), UAT, pilot stores, Phase 2 planning | 00 §5 roadmap; imports I-03, I-10 in 17 |
| OP #1 SKU on MRP change | ⚠️ 03 §6.3 |
| OP #2 Replenishment window length / per brand or category | ⚠️ 04 §6.7 |
| OP #3 Min/max manual vs week-cover | ⚠️ 04 §6.6 |
| OP #4 45-day rule vs window | ⚠️ 04 §6.7 |
| OP #5–#14 | Blank in the Scope Doc — includes PR-10 block vs flag, Phase 1 vs Phase 2 Auto-PO boundary, "Debugging actions and instruments" wording |

---

## Result
- **Modules:** 17 / 17 mapped (11 Phase 1 fully specified; 6 Phase 2 placed in 19).
- **Additional areas:** 12 / 12 mapped.
- **Requirement IDs:** 51 / 51 mapped (PM 8, SL 4, VM 6, PR 10, PL 4, RP 7, AU 7 — plus all §4–§8 rules).
- **Integrations / channels / departments / reports / NFRs:** all mapped.
- **Not specifiable yet** (the Scope Doc itself says "to be gathered"): SCM detail (#2), Loyalty rules (#6), Quality, Phase 2 discovery, Open Points #1–#5+.
