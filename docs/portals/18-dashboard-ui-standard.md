# 18 — Dashboard & UI Standard (applies to every portal)

> Visual grammar is taken 1-to-1 from the VISPL FinSys reference screens (`docs2/images refferenced`).
> **Exception:** the HRMS portal keeps its own client-locked design (see [13-hr-payroll-hrms.md](13-hr-payroll-hrms.md)).

---

## 1. Shell (identical on every ERP screen)

| Region | Spec | Reference |
|---|---|---|
| Top bar 56px | Deep navy; logo + `KAPSON ERP`; **Search pages…**; context pills `Company`, `Branch / Location` (filter), **gold `FY 2026-27`**, `Currency ₹ INR`, `Language`; help `?`; notification bell with count; theme; settings; avatar + name + role | `012502`, `012549` |
| Left sidebar 232px | Grouped uppercase captions, icon + label, active row = sky tint + blue left bar; collapsible groups; role-filtered | `012502`, `012641`, `013015` |
| MDI tab strip 40px | `⌂ DASHBOARD` pinned + one tab per open screen with `×`; `Close others` / `Close all` at right | `013054` |
| Canvas | `#EEF2F7` background, white cards | all |

---

## 2. Universal screen anatomy (4 bands)

Every register / master / report screen has exactly these bands, top to bottom:

1. **Header card** — breadcrumb (`INVENTORY › MASTERS`), serif title, one-line subtitle, count pills (`89 items · 89 active · 36 shown`), action bar on the right:
   `[✓ New …]` (navy) `[↑ Import]` `[Excel]` `[CSV]` `[?]`
2. **KPI tiles** — 2–6 top-bordered cards (see §3).
3. **Filter strip** — `FILTER` label + segmented status pills with counts (`All 89 | Active 89`) + dropdown filters + search box.
4. **Grid** — navy header row, `ACTIONS` column first (edit / copy / delete), status chips, `LAST UPDATED` (avatar + name + timestamp) last; pagination footer `Showing 1–10 of 36 · Rows per page · « ‹ 1 2 … 4 › »`.

Document screens (GRN, Opening Stock, Vouchers) use the **navy document header** + barcode scan line + item grid with navy total row + **Accounting effect on posting** panel + `Back to list · Save draft · ✓ Post` (ref `013027`, `013201`).

Master create/edit uses the **sectioned modal wizard** with a left section list showing per-section counters, `Previous · Next · Cancel · Save & new · Save (Ctrl+↵)` (ref `012730`–`012831`).

---

## 3. KPI tile standard

```
┌───────────────────────── 3px coloured top border
│ ICON  LABEL (uppercase, muted)
│ 4,05,26,816.50          ← big tabular number, Indian grouping
│ ▲ 14.3% vs PY           ← delta chip (green up-good / red up-bad)
│ sub-caption (source / denominator)
└─────────────────────────
```

| Rule | Detail |
|---|---|
| **Every tile is clickable** | Click opens a filtered list (drill-down) in a new MDI tab. Tile label + filter are carried as breadcrumb chips the user can remove. |
| Denominator stated | If a % is shown, the sub-caption says "% of X" |
| Colour = meaning | Blue neutral · Green good · Amber attention · Red action required · Cyan informational |
| No stored KPIs | Always computed from transactions at read time for the selected Company / Location / Period |
| Historical banner | If period ≠ today, an amber banner says "Figures as of …" |
| Skeleton + error per tile | One failing tile never blanks the dashboard |

### Drill-down contract
`/kapmanage/{portal}/drill/{kpiKey}?location=&from=&to=&brand=&season=` → generic drill page with the 4-band anatomy, the same filters pre-applied, and `[Excel] [CSV]` export of exactly the rows that make up the number.

---

## 4. Chart kit (server-rendered SVG, no external JS)

| Component | Use | Click behaviour |
|---|---|---|
| `BarLineCombo` | Revenue vs Expense bars + Net Profit line on secondary axis (ref `012528`) | Click a month → drill to that month |
| `Donut` with value legend | Revenue breakdown, stock value by category | Click a slice → drill filtered by that slice |
| `GroupedBar` | Store vs store, used vs available | Click a bar → drill |
| `StackedBar` | Sales by brand per day | Click a segment → drill |
| `TrendArea` | 6/12-month trend | Click a point → drill |
| `HorizontalProgress` | Target vs actual, used/entitled | Click → drill |
| `Heatmap` | PSPD store × brand grid | Click a cell → drill |
| `Sparkline` | Inside KPI tiles | — |

All charts: toggleable legend, tooltip, empty state ≠ "not configured" state, segmented `Bar | Line` switch where both make sense, `Export Grid →` link that downloads the chart's data table.

Every chart sits above or beside its **data table** (ref `012528` monthly table with green/red variance cells), and the table has `[Excel]`.

---

## 5. Number & date formatting

- INR with Indian grouping: `₹4,05,26,816.50`; large values in tiles may use `₹4.05 Cr` with full value in tooltip.
- Dates `27 Nov 2026`; datetimes `27 Nov 2026, 01:24 am`.
- Codes in monospace (`GRN/GH/26-27/0003`).

---

## 6. Interaction rules

- `Ctrl+S` save, `Esc` close modal, `Ctrl+K` page search.
- Every destructive action has a confirmation; every reject needs a reason.
- Bulk select + bulk action toolbar on approval queues.
- Toasts for success; inline validation for forms.
- Mobile ≤1024px: sidebar becomes a drawer; tiles wrap 2-up; grids scroll horizontally inside their card only.

---

## 7. Shared components to build once

`KpiTile`, `KpiStrip`, `FilterStrip`, `DataGrid` (sort, page, column chooser, export), `ExcelToolbar`, `ImportWizard`, `DocumentForm`, `AccountingEffectPanel`, `SectionWizardModal`, `ChartCard` + the chart kit above, `DrillPage`, `AlertStrip`, `NotificationBell`.
