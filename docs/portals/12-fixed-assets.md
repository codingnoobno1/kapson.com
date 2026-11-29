# 12 — Fixed Assets & Maintenance

> Scope Doc §2.4 (Asset Management — air conditioners, computers and other fixed assets, with maintenance, **through a separate portal**), Table 8 Admin.

---

## 1. Purpose & users
Register every store and HQ asset, track AMC and breakdowns, and keep finance in step (capitalisation, depreciation).

**Users:** Admin / facilities team, store managers (raise tickets), Accounts (depreciation).

## 2. What exists today
`/kapmanage/assets`: asset table with "Log ticket / Mark resolved". No AMC calendar, no costs, no depreciation, no ticket history.

## 3. Navigation
`Assets Dashboard` · `Asset Register` · `AMC Calendar` · `Maintenance Tickets` · `Asset Transfers` · `Depreciation`.

## 4. KPIs (clickable)
| ID | Tile | Click |
|---|---|---|
| A-01 | Total Assets (count, cost) | Register |
| A-02 | Under Breakdown | Tickets open |
| A-03 | AMC Expiring in 30 days | AMC calendar |
| A-04 | Avg Resolution Time (days) | Ticket report |
| A-05 | Net Book Value | Depreciation schedule |

Charts: assets by category (donut → register), open tickets by store (bar → tickets), AMC expiry by month (bar → AMCs).

## 5. Screens
Register (tag, category, name, serial, location, purchase date/cost, vendor, warranty, AMC, status, photos), tickets (raised by store, priority, assigned vendor, cost, resolution), transfers between locations, depreciation schedule (SLM/WDV).

## 6. Excel
Exports: register, AMC calendar, tickets, depreciation. Import: **I-09 asset register**.

## 7. Connections
← 01 Locations, ← 09 handover (asset checklist for new store), → 03 FinSys capitalisation & depreciation journals, ← 14 request router (asset-type requests become tickets).

## 8. Data model
Existing `FixedAssets` extended; new `AssetTickets`, `AmcContracts`, `AssetTransfers`, `DepreciationRuns`.

## 9. Acceptance
1. AMC expiring in 20 days appears in A-03 and in the daily alert.
2. A store request "AC not cooling" from 14 becomes an asset ticket.
