# 01 — Connectivity & Shared Masters (kapson.com ↔ Brands ↔ Stores ↔ Warehouses ↔ All Portals)

> The foundation every other portal depends on. Scope Doc §3: *"Common masters (SKU, brand, size, colour, store groups) and role-based access are shared by every module so that a change is made once."*

---

## 1. Purpose

One place where a **brand, store, warehouse, product/SKU, and stock lot** is created once and every portal — ERP, POS, kapson.com, Vendor portal, HRMS, FinSys — reads the same record.

---

## 2. What exists today (audit of current code)

### 2.1 Where each master lives right now

| Master | Table today | Database | Who edits it | Problem |
|---|---|---|---|---|
| Brand (storefront look) | `BrandStorefronts` | Storefront DB | Admin › Brands | Has slug, colours, hero copy |
| Brand (ERP) | `Brands` (`ErpBrandMasterEntity`) | ERP DB | Nobody (seed only) | **Separate record, no link to storefront brand** (matched only by name/slug text) |
| Store | `StoreLocations` | Storefront DB | Admin › Stores | ERP tables store `StoreCode` as free text — no foreign key |
| **Warehouse** | **does not exist** | — | — | Only a text field `StoreGroup = "NORTH_RETAIL"` on the store |
| Company | `Companies` (`ErpCompanyEntity`) | ERP DB | Seed only | OK |
| Product / SKU | `CatalogProducts` | Storefront DB | Seed only | One row per colour; sizes as a comma string; **no size/colour master, no EAN** |
| Stock | `CatalogProducts.GlobalAvailableQty` | Storefront DB | Seed only | **One number for the whole chain — no per-store, no per-warehouse, no lots** |
| PO / GRN | `ProcurementOrders` | ERP DB | ERP portal | GRN posting does **not** add stock anywhere |
| Replenishment | `ReplenishmentRules` | ERP DB | Seed | `CurrentStock` is a static number, not read from stock |
| PSPD | `PspdAllocations` | ERP DB | VM portal | `DailyProfitInr` typed by hand, not from POS |

### 2.2 Connections that already work

| From | To | Mechanism | Status |
|---|---|---|---|
| Admin › Stores (save) | VISPL HRMS locations + cost centres | Org-master sync API | ✅ Works |
| kapson.com order | FinSys journal | ERP outbox → FinSys | ✅ Works |
| GRN post / POS bill / own-brand batch | FinSys journal | ERP outbox → FinSys | ✅ Works (accounting only) |
| HRMS payroll & loans | FinSys journal | HRMS accounting outbox | ✅ Works |
| HRMS job openings | kapson.com/careers | Careers API | ✅ Works |
| Kapson login | HRMS | OIDC single sign-on | ✅ Works (redirect chain verified) |
| HRMS joiner/leaver | Kapson enterprise accounts | Lifecycle inbox | ✅ Works |

### 2.3 Connections that are missing (the reason the system feels disconnected)

| # | Missing link | Business effect today |
|---|---|---|
| G1 | Brand ERP ↔ Brand storefront | A brand added in Admin never appears in ERP PO dropdowns, Vendor portal, PSPD |
| G2 | Warehouse master | Cannot receive goods into a warehouse, cannot transfer warehouse → store |
| G3 | Per-location stock + FIFO lots | Nearby-store stock on kapson.com is fake; POS cannot pick oldest lot; IST impossible |
| G4 | GRN → stock | Posting a GRN changes nothing the store or website can see |
| G5 | POS bill → stock | Selling never reduces stock; reorder alerts never fire |
| G6 | Online order → reserve/deduct stock at fulfilling store | Website can oversell |
| G7 | POS daily profit → PSPD | PSPD remains a manual Excel exercise |
| G8 | Stock → replenishment engine | Replenishment screener shows static demo numbers |
| G9 | Item master (size groups, colour master, brand mapping) | Brand sizes/colours enter as raw text (Scope §6.2 risk) |
| G10 | Excel import/export | Every manual Excel process still manual |

---

## 3. Target master hierarchy (single source of truth)

```mermaid
erDiagram
    COMPANY ||--o{ LOCATION : owns
    LOCATION_GROUP ||--o{ LOCATION : groups
    LOCATION {
        string LocationCode PK
        string Type "Store | Warehouse | DarkStore"
        string Name
        string City
        bool SellsOnline
        bool ClickAndCollect
    }
    BRAND ||--o{ STYLE : supplies
    BRAND ||--o| BRAND_STOREFRONT : "presented as"
    BRAND ||--o{ BRAND_SIZE_MAP : maps
    BRAND ||--o{ BRAND_COLOUR_MAP : maps
    STYLE ||--o{ SKU : "colour x size"
    SEASON ||--o{ STYLE : "sold in"
    SIZE_GROUP ||--o{ SIZE : contains
    SKU }o--|| SIZE : has
    SKU }o--|| COLOUR : has
    SKU ||--o{ STOCK_LOT : "stocked as"
    LOCATION ||--o{ STOCK_LOT : holds
    PURCHASE_BILL ||--o{ STOCK_LOT : "creates (1 lot per bill)"
    STOCK_LOT ||--o{ STOCK_MOVEMENT : moves
```

### Key rules
1. **Brand** has one master row (`BrandCode`). The storefront presentation (`slug`, colours, hero) is a 1-to-1 child of it — not a separate brand.
2. **Location** replaces "store" everywhere and has a `Type`: `Store`, `Warehouse`, `DarkStore`. `LocationGroup` implements Scope §4.4 *"group warehouses and stores together"*.
3. **SKU = Style × Colour × Size**, numeric product number first, SKU assigned from it (PM-02, PM-03, AU-04).
4. **Stock lot** = one per purchase bill per location (AU-01). Article identity = SKU + MRP + bill no. (§6.3).
5. **Every stock change is a `StockMovement` row** (GRN, Sale, Return, IST-out, IST-in, Adjustment, Online-reserve, Online-ship). Stock on hand is always the sum of movements — never typed.

---

## 4. End-to-end connection map (target)

```mermaid
flowchart TB
    subgraph M["Shared Masters (created once)"]
        BR["Brand + Storefront look"]
        LOC["Locations: Stores · Warehouses · Dark Stores"]
        SKU["Style → SKU (colour × size) · Season · HSN"]
    end

    subgraph ERP["Head-Office ERP"]
        PO["Purchase Order (store-wise qty, MOQ, ±tolerance)"]
        GRN["GRN / Purchase Inward (gate pass, 3-way match)"]
        LOT["Stock Lots & Movements (FIFO)"]
        IST["IST / Warehouse → Store Transfer"]
        REP["Replenishment Engine"]
        PSPD["VM PSPD"]
        FIN["FinSys Ledger"]
    end

    subgraph CH["Channels"]
        POS["Store & Touch POS"]
        WEB["kapson.com (catalog, nearby stock, orders)"]
        VEN["Vendor / B2B Portal"]
        HR["VISPL HRMS"]
    end

    BR --> PO
    BR --> WEB
    BR --> VEN
    LOC --> PO
    LOC --> POS
    LOC --> WEB
    LOC -->|"store save"| HR
    SKU --> PO
    SKU --> WEB
    PO <-->|"PO / SO"| VEN
    PO --> GRN
    GRN -->|"+ lot at warehouse/store"| LOT
    GRN -->|"purchase bill + 0.1% TCS"| FIN
    LOT -->|"stock by location"| WEB
    LOT -->|"available lots"| POS
    POS -->|"- oldest lot"| LOT
    POS -->|"sales + GST + COGS"| FIN
    POS -->|"daily profit by brand/store"| PSPD
    WEB -->|"reserve at fulfilling store"| LOT
    WEB -->|"online revenue"| FIN
    LOT -->|"below min"| REP
    REP -->|"fresh window"| PO
    REP -->|"≥45 days surplus"| IST
    IST --> LOT
    LOT -->|"sell-through by brand"| VEN
    HR -->|"payroll by store cost centre"| FIN
```

### Connection catalogue (what fires, when, and what changes)

| ID | Trigger (user action) | Immediate effect in | Visible where |
|---|---|---|---|
| C-01 | Admin saves a **Brand** | ERP brand master + storefront look in one save | PO brand dropdown, Vendor portal brand scope, kapson.com `/b/{slug}`, PSPD brand list |
| C-02 | Admin saves a **Location** (store/warehouse) | Location master | POS store list, kapson.com store locator (stores only), PO "deliver to", IST from/to, HRMS location + cost centre |
| C-03 | Buyer saves a **Style** (7-step item master) | Style + SKUs (colour × size), EAN for own brands | PO lines, POS scan, kapson.com catalog (when published) |
| C-04 | Warehouse **posts GRN** | `StockLot` (+qty, lot code, MRP, bill no.) at receiving location; PO status; purchase bill + TCS | Stock Summary, kapson.com availability, POS, FinSys GL, Vendor portal "received" |
| C-05 | Cashier **issues POS bill** | `StockMovement` (−qty from oldest lot at that store); bill | Stock Summary, reorder alerts, FinSys GL, PSPD daily profit, Store KPI |
| C-06 | Customer **places online order** | Reserve qty at fulfilling store/dark store; on ship → deduct | Stock Summary, store pick list, FinSys GL |
| C-07 | Ops **executes IST** | −qty at donor location, +qty at receiver (lot code preserved, ageing preserved) | Stock Summary both locations, kapson.com availability |
| C-08 | Engine detects **stock < min** | Recommendation row (PO vs IST vs buyer review per §8.3) | Replenishment screener, Ops dashboard alert, notification bell |
| C-09 | Brand **uploads SO** in Vendor portal | PO ← SO number, basic rate, MRP (PR-04..06) | ERP PO register, GRN 3-way match |
| C-10 | Store manager closes day | Daily store sales & profit snapshot | Store KPI scorecard, Executive dashboard, PSPD |
| C-11 | Projects hands over a **new store** | Creates Location (Type=Store), HRMS cost centre, asset checklist | Every location dropdown |
| C-12 | HRMS posts payroll | Journal by store cost centre | FinSys P&L by store |

---

## 5. kapson.com specifically — what it must read and write

| kapson.com feature | Reads from | Writes to |
|---|---|---|
| Brand boutiques `/b/{slug}` | Brand + storefront look | — |
| Catalog / search / product page | Published styles + SKUs + **available qty summed across online-enabled locations** | — |
| "Available at nearby store" | Stock by store location + store geo | — |
| Click & Collect | Store locations with `ClickAndCollect` + store stock | Reservation at chosen store |
| KAPSONS NOW (30-min) | Dark-store locations + their stock | Reservation at dark store |
| Checkout | Promotions engine (portal 10) | Order → stock reservation (C-06) → FinSys (existing) |
| Careers | HRMS openings (existing) | Applications → HRMS (existing) |
| Director website analytics | Orders, visits, conversion | — (read by portal 02) |

---

## 6. Data model changes (summary — detailed per portal)

| Table | Change |
|---|---|
| `Brands` (ERP) | Becomes the single brand master; add `Slug`, `ManufacturerName`, `IsOwnBrand`, `Website` |
| `BrandStorefronts` | Add `BrandCode` FK → `Brands`; stop being an independent brand |
| `Locations` (new, ERP) | `LocationCode`, `Type`, `GroupCode`, `CompanyCode`, address, geo, flags. Migrate `StoreLocations` rows into it |
| `LocationGroups` (new) | `GroupCode`, `Name` (e.g. NORTH_RETAIL, PUNJAB_WH_CLUSTER) |
| `Styles`, `Skus`, `SizeGroups`, `Sizes`, `Colours`, `Seasons`, `BrandSizeMaps`, `BrandColourMaps`, `HsnCodes` (new) | See portal 03 (VISPL FinSys) |
| `StockLots`, `StockMovements` (new) | See portal 03 (VISPL FinSys) |
| `CatalogProducts` | Becomes a **read projection** rebuilt from Styles/SKUs/StockLots (published items only) |

Migration principle: existing seed data (3 POs, catalog, stores, brands) is migrated, not discarded.

---

## 7. Excel at the master level

| Master | Export | Import template columns |
|---|---|---|
| Brands | ✅ | `BrandCode, BrandName, Manufacturer, CountryOfOrigin, OwnershipType, Slug, IsActive` |
| Locations | ✅ | `LocationCode, Type, Name, GroupCode, City, State, Pincode, Address, Lat, Lng, Phone, ClickAndCollect, DarkStore, SellsOnline, IsActive` |
| Brand size map | ✅ | `BrandCode, BrandSize, KapsonSizeGroup, KapsonSize` |
| Brand colour map | ✅ | `BrandCode, BrandColour, KapsonColour` |

---

## 8. Acceptance checks (end-to-end, must all pass before any portal is "done")

1. Add brand **US Polo** in Admin → appears in PO brand dropdown, Vendor portal, kapson.com `/b/us-polo`, PSPD brand list — without a second entry.
2. Add **Warehouse WH-LDH-01** → selectable as GRN receiving location and IST source; **not** shown in kapson.com store locator.
3. Post GRN of 100 pcs into WH-LDH-01 → Stock Summary shows 100 at WH-LDH-01 with lot code `= bill no.`.
4. IST 40 pcs WH-LDH-01 → STR-CHD-01 → 60 / 40; kapson.com product page shows "available at Elante, Chandigarh".
5. Sell 1 pc at STR-CHD-01 POS → 39 left; FinSys GL has sale + COGS; PSPD daily profit for that brand/store increases.
6. Stock falls below min → replenishment screener shows a recommendation without anyone typing a number.
