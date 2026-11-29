# 19 — Phase 2 Modules (#12–#17) — where each one plugs in

> Scope Doc §2.3 Table 2: *"Phase 2 modules reuse the same masters and data model"* (§12.1). Not built in Phase 1, but every Phase 1 portal is designed so these plug in without rework.

| # | Phase 2 module | Scope note | Plugs into portal | What Phase 1 already prepares | What Phase 2 adds |
|---|---|---|---|---|---|
| 12 | **Order Processing** | To be detailed in Phase 2 discovery | 15 kapson.com + 04 Procurement + 03 FinSys (Sales Invoice) | Online orders with reservation by location; B2B customers in FinSys Customer/Supplier | Unified order desk for online, B2B/wholesale and store orders; order routing rules; backorders; order-to-invoice |
| 13 | **Logistics & Warehouse Management** | Beyond the Phase 1 grouping of warehouses and stores | 03 FinSys (Locations, Stock Transfer) + 04 Supply Chain | Warehouse locations, location groups, stock transfers with in-transit, inbound tracker | Bin/rack locations, put-away, pick-pack-ship, carrier/AWB, dispatch planning, dark-store replenishment waves |
| 14 | **Budgets Management** | Linked to forecasting and buying plans | 03 FinSys Budget + 04 Buying Plan | Budget Setup (GL × cost centre × month), buying budget by brand × season, Budget vs Actual | Multi-version budgets, approval workflow, forecast re-baselining, open-to-buy controls that block POs over budget |
| 15 | **Automatic Purchase Order System** | Automated PO generation from demand; boundary with Phase 1 Replenishment **to be confirmed** (Open Point, Risk table) | 04 Replenishment | Screener already raises replenishment POs in the fresh window without approval (RP-04) | Demand-driven POs for **new** buys (not only replenishment), brand-wise auto-release schedules, supplier lead-time learning |
| 16 | **Quotation Management** | To be detailed | 04 Procurement + 11 Vendor portal | Brands, suppliers, vendor portal accounts, PO workflow | RFQ to multiple suppliers (own-brand fabric, trims, store fit-out), quote comparison, award → PO |
| 17 | **Production Planning** | In-house manufacturing of own brands | 04 Own-Brand Production + 03 FinSys (Material Issue, PI) | Production batch, auto SKU/EAN (AU-03), direct manufacturer bill without PO (AU-05), trims via Material Issue | Production orders, BOM (fabric, trims), capacity & job-work tracking, WIP stock, cost roll-up |

## Open boundary to close before design (Scope §12.2, Table 17)
- **Phase 1 Stock Replenishment vs Phase 2 Automatic PO** — the docs assume Phase 1 = replenishment of existing articles in the fresh window; Phase 2 = demand-generated new buying. KAPSONS to confirm (Open Point #5 is blank in Table 18).
