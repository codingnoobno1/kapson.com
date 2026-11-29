# 04 — Retail Procurement, Planning & Replenishment

> Scope Doc §6.1 (ordering from brands, PR-01..06, PR-10 rule), §7.2 Planning (PL-01..03), §7.3, §8 IST & Replenishment (RP-01..07), §9 Automation (AU-05..07), §2.2 #1 (procurement part), #2 Supply Chain, #8 Stock Replenishment; Phase 2 #15 Automatic PO, #17 Production Planning (own brands).
>
> **Boundary with VISPL FinSys (03):** this portal decides **what to buy, where to put it, and when to move it**. FinSys records it: masters, GRN / Purchase Inward, stock lots, stock transfers and accounts all live in FinSys.

---

## 1. Purpose & users
Plan buying six months ahead (§6.1), raise binding store-wise POs to brands, exchange PO/SO, keep every store between min and max by choosing **replenishment PO vs IST vs buyer review** automatically, and plan own-brand production.

**Users:** Buyers / merchandise planners, purchase team, SCM, Ops (replenishment **control only with KAPSONS** — RP-07).

## 2. What exists today
`/kapmanage/erp`: PO table (3 seed rows, PO/SO/tolerance/lot fields). `/kapmanage/ops`: static replenishment rules (stock typed in). `/kapmanage/scm`: own-brand batch generator. No planning, no store × brand requirements, no engine reading real stock.

## 3. Navigation
Sidebar **BUYING & PLANNING** › `Procurement Dashboard` · `Product Selection (Brand files)` · `Buying Plan & Forecast` · `Purchase Orders` · `Brand Sales Orders` · `PO Exceptions`.
**REPLENISHMENT** › `Store × Brand Requirements` · `Min / Max Levels` · `Replenishment Screener` · `IST Planner` · `Season Replenishment POs`.
**SUPPLY CHAIN** › `Location Groups & Clusters` · `Inbound Tracker` · `Own-Brand Production`.

## 4. Dashboard KPIs (clickable)
| ID | Tile | Formula | Click |
|---|---|---|---|
| P-01 | Open POs (units, ₹) | POs not fully received | PO register |
| P-02 | Awaiting Brand SO | Released, no SO | PO register filtered |
| P-03 | Over-tolerance / mismatch receipts | Blocked GRN lines in FinSys | PO exceptions |
| P-04 | Buying Plan vs Ordered (season) | Ordered ₹ ÷ plan ₹ | Buying plan |
| P-05 | Stores below Min | SKU-locations < min | Screener |
| P-06 | Auto-PO recommendations | Fresh-window lines | Screener filtered PO |
| P-07 | IST opportunities (≥45 days surplus) | | IST planner |
| P-08 | Avg Week Cover | PL-01 | Cover by store/brand |

## 5. Charts
| ID | Chart | Click |
|---|---|---|
| PC-01 | Plan vs ordered vs received by brand | GroupedBar → brand POs |
| PC-02 | Week cover by store (target band shaded) | Bar → store |
| PC-03 | Recommendations by type (PO / IST / review) | Donut → screener |
| PC-04 | Inbound pipeline by week (expected vs received) | Trend → week |

## 6. Screens & workflows

### 6.1 Product selection (PR-01..03)
Import the brand's Excel product file (I-01 → creates/updates styles in FinSys item master); mark selected styles; **grade** each (A+ etc., PR-02); enter **store-wise quantities**; MOQ check per style; cancel low-selling styles (PR-03). About six months before season (§6.1).

### 6.2 Buying plan & forecast (PL-02, PL-03, AU-07)
- Next-year targets from this year's sales; predefined buying quantity per brand (PL-02).
- Forecast buying plan from previous seasons, **fit-wise** (PL-03).
- Week cover with min/max total units (PL-01, AU-07).
- Open-to-buy against FinSys buying budget (Phase 2 #14).

### 6.3 Purchase Order (PR-04, PR-10)
PO first, sent to brand (e-mail / FTP / Vendor portal). Header: brand, season, delivery window, **tolerance (default ±10–15%)**. Lines: SKU × location qty, basic rate, MRP. Status `Draft → Released → SO received → Partly received → Closed / Cancelled`. Inventory team completes brand size/colour mapping before goods arrive (§6.2). PR-10 rule (block vs flag) is a setting.

### 6.4 Brand Sales Orders (PR-04..06)
SO created by the brand when stock moves inward; extracted automatically from e-mail / FTP or uploaded in the Vendor portal; basic rate & MRP taken from it (PR-06); differences vs PO highlighted. Used by FinSys GRN 3-way match.

### 6.5 Store × Brand requirements (§8.1)
Each store's requirement per brand from its sales (e.g. Store A sells 1 lakh US Polo / season, Store B 2 lakh). Basis for IST surplus/shortfall.

### 6.6 Min / Max levels (RP-01, Open Point #3)
Per SKU (or style) × location; manual or **calculated from week cover**; import I-06. Max is never exceeded by replenishment or IST (§8.2).

### 6.7 Replenishment screener (§8.3, RP-02..05)
```mermaid
flowchart TD
    A["Stock < Min at location"] --> B{"Fresh period of season?<br/>(FinSys season selling window)"}
    B -- Yes --> C{"Within replenishment window<br/>(10–15 days, per brand/category)?"}
    C -- Yes --> D["Replenishment PO to brand<br/>qty = demand, no approval (RP-04)<br/>auto e-mail (RP-03)"]
    C -- No --> E{"Surplus at another store<br/>aged ≥45 days?"}
    B -- No --> E
    E -- Yes --> F["IST from surplus store<br/>with cost analysis (RP-03)"]
    E -- No --> G["Buyer review"]
    D --> H["Cap at Max"]
    F --> H
```
RP-05 screener filters: min sales target achieved? base stock defined? days at location. Columns: location · SKU · on hand · min · max · week cover · days at location · fresh · in window · chain surplus · recommendation · est. cost · action. **Execute** (KAPSONS-only, RP-07) → creates PO (here) or **Stock Transfer draft in FinSys**.

### 6.8 Season replenishment POs (§8.2)
Raised at season start for fast sellers; stay pending until season end, then auto-discarded.

### 6.9 IST planner (§7.3, §8.1)
Donor/receiver pairs from requirements; only lots ≥45 days; brand informed (not approval); notification recipients per category (§7.3).

### 6.10 Supply chain (#2)
Location groups / clusters (warehouse ↔ stores, §4.4); inbound tracker (PO → SO → dispatch → gate → GRN). Detailed SCM rules to be gathered (Scope §2.2 #2).

### 6.11 Own-brand production (AU-03, AU-05, Phase 2 #17)
Production batch → **no PO**; manufacturer raises bill directly → FinSys PI with auto SKU series + EAN; trims issued via FinSys Material Issue.

## 7. Excel
Exports: buying plan, PO register, SO vs PO differences, PO exceptions, requirements, min/max, screener, IST plan.
Imports: **I-01 brand product file**, **I-02 store-wise buying sheet**, **I-06 min/max**.
Scheduled: daily replenishment/IST recommendations e-mail (RP-03).

## 8. Connections
← 03 FinSys (items, seasons, locations, stock lots, GRN status) · → 03 FinSys (POs for GRN match, Stock Transfer drafts, own-brand PI) · ↔ 11 Vendor portal (PO out, SO in, notifications) · ← 06 / 15 sales (week cover, requirements) · → 07 Ops & 02 Executive (alerts, recommendations).

## 9. Data model
`ProductSelections`, `BuyingPlans`, `PurchaseOrders`, `PurchaseOrderLines`, `BrandSalesOrders`, `StoreBrandRequirements`, `MinMaxLevels`, `ReplenishmentRecommendations`, `IstPlans`, `ProductionBatches`. Existing `ProcurementOrders`, `ReplenishmentRules`, `OwnBrandBatches` migrated.

## 10. Acceptance
1. Import Pepe file → select 20 styles, grade, store-wise qty, MOQ violations shown → PO released.
2. Brand SO with different MRP updates the PO and is used by the FinSys GRN match.
3. Store stock below min in fresh window → PO recommendation; after window → IST from a ≥45-day surplus store; neither exceeds max.
4. Season-end discards pending season replenishment POs.
