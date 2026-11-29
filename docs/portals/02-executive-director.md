# 02 — Executive & Director Desk

> Scope Doc §2.4 (Projects "mainly for Director use", Online "website analytics at Director level"), Table 15 (Management: week cover, stock cover, forecast vs target, sales by brand and store), Table 8 (Projects, Website/Digital).
> Visual reference: VISPL FinSys **Executive Financial Dashboard** (`012502`, `012528`).

---

## 1. Purpose & users
One screen where the MD sees the whole business — sales, margin, stock health, stores, online, people — and acts on what needs a decision. Replaces manual KPI decks and WhatsApp approvals.

**Users:** Managing Director, leadership, Platform Admin (default landing page).

## 2. What exists today
`/kapmanage/director`: 4 tiles (online orders, dark stores, brands, pending approvals) + project table + PSPD table. No charts, no period filter, no drill-down, no export.

## 3. Navigation
Sidebar **OVERVIEW** › `Executive Dashboard` · `Approvals Inbox` · `Online & KAPSONS NOW` · `Notifications`.

## 4. Main dashboard KPIs (all clickable)
Filter bar: **Company · Location (All / store / group) · Period (Today, MTD, QTD, YTD FY 2026-27, custom) · Compare vs (Prior year / Prior period / Budget)**.

| ID | Tile | Formula | Source | Click → drill-down |
|---|---|---|---|---|
| E-01 | Net Sales | POS + online net of returns, excl. GST | POS bills, online orders | Daily sales register by store & brand |
| E-02 | Gross Margin % | (Net sales − FIFO COGS) ÷ Net sales | Sales + stock lots | Margin by brand / category |
| E-03 | Stock Value (at cost) | Σ lot qty × lot cost, all locations | Stock lots | Stock summary by location |
| E-04 | Stock Cover (weeks) | Stock units ÷ avg weekly units sold (last 4 wks) — PL-01 | Stock + sales | Cover by brand / store (low cover first) |
| E-05 | Sell-through % (season) | Units sold ÷ units received, current season | GRN + sales | Sell-through by brand & style |
| E-06 | Online Revenue | kapson.com orders | Orders | Orders list |
| E-07 | Reorder Alerts | SKU-locations below min | Stock + min levels | Replenishment screener |
| E-08 | Pending Approvals | Items awaiting the MD (projects, VM, over-tolerance GRN, campaigns > cap) | All queues | Approvals inbox |
| E-09 | Store Target Achievement | Actual ÷ target, period | Store KPIs | Store scorecard |
| E-10 | People Today | Present ÷ headcount (from HRMS) | HRMS summary | Opens original HRMS dashboard (SSO) |

## 5. Charts (click-through)
| ID | Chart | Type | Click |
|---|---|---|---|
| EC-01 | Revenue vs Expenses — Monthly (+ Net Profit line) | BarLineCombo | Month → P&L for month |
| EC-02 | Revenue breakdown | Donut with tabs **Store · Brand · Category · Channel** | Slice → sales register filtered |
| EC-03 | Top 10 stores by sales vs target | Horizontal progress | Store → store scorecard |
| EC-04 | Sell-through by brand (season) | Grouped bar (received vs sold) | Brand → brand detail |
| EC-05 | Stock ageing | Stacked bar (0–30, 31–45, 46–90, 90+ days) by location | Bucket → lot list |
| EC-06 | Online orders trend | TrendArea (orders, revenue) | Day → orders |

Below EC-01: **Monthly performance table** (Month · Revenue · Expenses · Net profit · Margin % · vs Budget rev · vs Budget exp · YoY %) with green/red variance cells + `Export Grid`.

## 6. Alert strips (top of page, ref `012502`)
Red / amber / blue strips generated from rules, e.g.:
- **Over-tolerance receipts:** 2 GRNs blocked (Levi's +12%) — *Review*.
- **Reorder:** 8 SKUs below minimum at 3 stores — *Open screener*.
- **Budget variance:** Marketing 8.9% under budget.
- **Projects:** STR-AMR-01 checkpoint overdue 5 days.

Each strip links to the exact filtered list.

## 7. Approvals inbox
Single queue across modules: project stage sign-off (09), mannequin/window approvals (08), over-tolerance GRN override (03 FinSys GRN), campaign over cap (10), high-value vouchers (03 FinSys). Bulk approve, reject requires a reason, full audit.

## 8. Excel
- `[PDF] [Excel] [Refresh]` in the header (ref `012502`).
- Export: monthly performance table, every drill-down, approvals history.
- Scheduled: month-end pack (see 17 §6).

## 9. Connections
| Receives from | What |
|---|---|
| 03 VISPL FinSys | Stock value, ageing, reorder count; revenue, expenses, budget, P&L |
| 06 POS + 15 kapson.com | Sales, margin, online orders |
| 04 Procurement & Replenishment | Week cover, recommendations, buying plan vs ordered |
| 07 Store Ops | Targets vs actual |
| 08/09/10/04 | Approval items |
| 13 HRMS | Headcount, present % |

Pushes: approval decisions back to the originating portal.

## 10. Data model
No new transactional tables. Needs `Budgets` (03), `StoreTargets` (07), `ApprovalItems` (generic queue view over existing tables), `DailySalesSnapshot` (06/15, for fast charts).

## 11. Acceptance
1. Changing Location to `STR-CHD-01` changes every tile and chart.
2. Each tile opens a drill-down whose row total equals the tile value.
3. Approving a project stage in the inbox advances it in portal 09.
4. Excel export of the monthly table reproduces on-screen totals.
