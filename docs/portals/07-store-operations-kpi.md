# 07 — Store Operations & Mobile KPIs

> Scope Doc Table 8 (Store Operations: KPI updates — "currently manual; the business runs on it"; targets daily / weekly / yearly; push & pull alerts; auto replenishment control only with KAPSONS; AI alerting that identifies flaws), §2.2 #9 Mobile Reporting, RP-07, Table 15.

---

## 1. Purpose & users
Replace the manual store KPI Excel with live numbers per store against daily/weekly/yearly targets, with alerts, on web and mobile.

**Users:** Regional managers, Ops team, store managers (own store), Director (read).

## 2. What exists today
`/kapmanage/ops`: a static replenishment table. **No KPIs, no targets, no alerts, no mobile view.**

## 3. Navigation
Sidebar **STORE OPS** › `Ops Dashboard` · `Store Scorecard` · `Targets` · `Alerts` · `Replenishment Control` (links to 04 screener, KAPSONS-only execute) · `Store Requests` (14).

## 4. Ops dashboard KPIs (clickable)
Filter: Location / group · Period (Today · Week · Month · Year).

| ID | Tile | Formula | Click |
|---|---|---|---|
| O-01 | Sales vs Target | Actual ÷ target | Scorecard by store |
| O-02 | Stores Below Target | Count of stores < 90% | Scorecard filtered |
| O-03 | Conversion % | Bills ÷ footfall (footfall from 14 security feed) | Store detail |
| O-04 | ATV / UPT | Avg transaction value / units per transaction | Store detail |
| O-05 | Stock Cover (weeks) | PL-01 | Cover by store |
| O-06 | Open Alerts | Unresolved alerts | Alerts list |
| O-07 | Staff Present (from HRMS) | Present ÷ rostered | Original HRMS attendance (SSO) |

## 5. Charts
| ID | Chart | Click |
|---|---|---|
| OC-01 | Store ranking: actual vs target | HorizontalProgress → store |
| OC-02 | Daily sales trend vs target line | Trend → day |
| OC-03 | Region / group comparison | GroupedBar → group |
| OC-04 | Alert types this week | Donut → alerts |

## 6. Screens
- **Store scorecard:** one row per store — target, actual, achievement %, LY, growth %, conversion, ATV, UPT, cover, alerts; colour bands configurable.
- **Targets:** grid by store × period; import I-07.
- **Alerts (push & pull):** rules such as *sales < 70% of target by 6 pm*, *stock-out on top-20 SKU*, *footfall spike with low conversion*, *AI flaw flag* (from 14). Delivered to the bell, e-mail, and mobile push. Acknowledge / resolve with comment.
- **Mobile view:** same tiles and scorecard, read-first, ≤1024px layout.

## 7. Excel
Exports: scorecard, targets, alerts history. Import: **I-07 store targets**. Scheduled: daily KPI flash at 22:00.

## 8. Connections
← 06 POS (sales), ← 15 kapson.com (click & collect), ← 03 FinSys (stock-outs) & 04 (week cover), ← 14 (footfall, AI alerts), ← 13 HRMS (staff present), → 02 Executive, → 04 replenishment execute.

## 9. Data model
`StoreTargets`, `DailyStoreSnapshot` (sales, bills, units, footfall, profit), `AlertRules`, `Alerts`.

## 10. Acceptance
1. Import targets for 6 stores → scorecard shows achievement live as bills post.
2. Rule "below 70% by 18:00" fires a bell + e-mail alert.
