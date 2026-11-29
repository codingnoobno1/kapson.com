# 03 — VISPL FinSys (one complete portal)

> **This is one portal.** It is the VISPL International Financial System exactly as shown in the 28 reference screens (`kapson/docs2/images refferenced`), extended with the KAPSONS rules from the Scope Document.
> It owns the **shared masters, inventory, stock transactions, accounts, budgets, financial reports and finance administration**. Every other KAPSONS portal reads its masters and posts into its stock and ledger.
>
> Scope Doc coverage: §2.2 #1 (merchandise & inventory part), #2 (warehouses), #4 Accounts & Finance, Phase 2 #14 Budgets; §4.1 PM-01..08; §4.3; §6.2; §6.3; §7.1; PR-07..09 (receipt side); AU-01..04; Table 16 audit / configurability.

---

## 1. Purpose & users

| User | Uses FinSys for |
|---|---|
| Accounts team, CFO | Chart of accounts, vouchers, ledgers, statements, TCS/GST, bank reco, year-end |
| Merchandise / master team | Item master (garment styles × colour × size), brands, seasons, sizes, colours, HSN, mappings |
| Warehouse & store inventory staff | GRN, material issue, stock transfer, adjustments, opening stock, stock summary |
| Management | Executive financial dashboard, trade dashboards, budget vs actual |
| Brands / suppliers | Enter via **"Sign in to Vendor / B2B Portal"** on the FinSys login (portal 11) |

---

## 2. What exists today (honest audit)

| Reference screen | Current Kapson code |
|---|---|
| Executive Financial Dashboard | ❌ — only a 4-tile finance page |
| Masters (13 screens) | ❌ — none (only seeded `Companies`, `FinSysAccountMappings`) |
| Inventory masters (14 screens) | ❌ — none (brands seed-only, no seasons/sizes/colours/HSN/warehouses) |
| Stock (6 screens) | ❌ — no stock lots; "Post GRN" button on a PO table only |
| Trade reports (6) | ❌ |
| Budget setup | ❌ |
| Vouchers | ⚠️ one simple "post voucher" form + auto-journals from GRN/POS/online/HRMS (these work) |
| Financial reports (13) | ❌ — only a journal reconciliation list |
| Administration (8) | ⚠️ users/roles/audit exist in Kapson Platform Admin; year-end close/carry forward/reopen ❌ |

---

## 3. Login & shell (exact reference)

### 3.1 Login (ref `012422`)
Reference fields: Company / Organisation · Financial Year · Language · Username · Password · Remember me · Forgot password · **Sign In** · *"Vendor or B2B partner?"* → **Sign in to Vendor / B2B Portal** · Register as a new vendor · Track application. Left panel lists: voice-guided voucher entry (VVA), real-time P&L / Balance Sheet / Cash Flow, GST · TDS · TCS · IFRS built-in, multi-entity consolidation.

**KAPSONS decision (already agreed):** one KAPSONS login for all portals (User ID + Password + Remember me + Forgot password + Vendor sign-in link). **Company and FY are chosen in the top bar after login**, not at login. Usernames are opaque, never a person's name (§4.4).

### 3.2 Top bar (ref `012502`)
Logo · Search pages… · **Company** · **Branch** (= KAPSONS location/store) · **Financial Year** (gold) · **Currency** · **Language** · Help (?) · Notifications (count) · Theme · Settings · User (name, role).

### 3.3 MDI tabs (ref `013054`)
`DASHBOARD` pinned · open screens as tabs with `×` · `Close others` · `Close all`.

### 3.4 Approval toast (ref `012641`, `012754`)
Bottom-right card: *"PV/26-27/0213 needs your approval · Payment to AWS India Pvt Ltd · ₹2,86,400 · Submitted by …"* with **View / Dismiss** → voucher approval workflow (§6.6).

---

## 4. Complete sidebar (from the reference images) + KAPSONS additions

`★` = KAPSONS addition required by the Scope Document. Everything else is exactly as in the reference sidebar.

| Group | Menu items |
|---|---|
| **OVERVIEW** | Dashboard · Notifications |
| **MASTERS** (13) | Account Master · Chart of Accounts · P&L Groups · Balance Sheet Groups · Currency Master · Company / Branch · Financial Year · Company / FY Mapping · Tax Code Master · Cost Centre · Bank / Cash Account · Customer / Supplier · Narration Master |
| **INVENTORY** (14 + ★4) | Item Master · Item Categories · Item Groups · Brands · ★Sub-brands · Seasons · Colours · Size Sets · Sizes · ★Brand Size Mapping · ★Brand Colour Mapping · ★Grades · Fabrics & Materials · Units of Measure · HSN / SAC Codes · Item Tax Categories · Warehouses (= all **Locations**: warehouses, stores, dark stores + groups) · Price Lists |
| **STOCK** (6 + ★2) | Goods Receipt Note · ★Purchase Inward (PI) · Material Issue · Stock Transfer · Stock Adjustment · Opening Stock · Stock Summary · ★Stock Lot Ledger & Ageing |
| **TRADE REPORTS** (6) | Inventory Dashboard · Sales Dashboard · Purchase Dashboard · Stock Reports · Sales Reports · Purchase Reports |
| **BUDGET** | Budget Setup |
| **VOUCHERS** | Opening Entry · Journal Voucher · Payment Voucher · *(continuing below the visible area in the reference — to confirm with VISPL:)* Receipt Voucher · Contra Voucher · Purchase Invoice (★auto TCS) · Sales Invoice · Debit Note · Credit Note |
| **FINANCIAL REPORTS** | Trial Balance · Balance Sheet · Profit & Loss · Cash Flow · General Ledger · Day Book · Cash & Bank Book · AR Ageing · AP Ageing · Budget vs Actual · Tax Reports (★TCS register, GST) · Bank Reconciliation · Year-End Audit Report |
| **ADMINISTRATION** (8) | User Management · Role Management · Audit Log · Year-End Close · Carry Forward · Reopen Year · System Settings · Vendor / B2B Portal |
| **SUPPORT** | Help & Support |

> User Management, Role Management and Audit Log open the **shared KAPSONS identity screens** (portal 16) filtered to FinSys — one user store for all portals.

---

## 5. Dashboards & KPIs (all clickable)

### 5.1 Executive Financial Dashboard — FinSys landing (ref `012502`, `012528`)
Filter bar: **Entity · Period (YTD FY 2026-27 …) · Currency · Compare vs (Prior year) · Auto (Manual / refresh interval)**. Status line: entity · period · currency · data status (Actual Posted) · FX rate date. Header: `PDF · Excel · Refresh · ?`.

**Alert strips:** AR overdue (>30 days) · AP payment due (7 days) · Budget variance.

| ID | Tile (ref) | KAPSONS formula | Click → |
|---|---|---|---|
| FD-01 | Revenue YTD (▲ vs PY) | POS + online + B2B sales, net of returns | Sales register / P&L revenue |
| FD-02 | Expenses YTD | Σ expense GL | P&L expenses |
| FD-03 | Net Profit (net margin, EBITDA) | Revenue − expenses | P&L |
| FD-04 | Cash & Bank (accounts consolidated, liquidity ratio) | Σ cash/bank GL | Cash & bank book |
| FD-05 | AR Overdue > 30 days (invoices, avg days) | B2B/wholesale receivables | AR ageing |
| FD-06 | AP Due this week (vendors) | Brand & supplier payables due | AP ageing |

**Charts:** Revenue vs Expenses — Monthly (bars + Net profit line, `Bar | Line` toggle) → month P&L. **Revenue Breakdown** donut with tabs (reference: Segment · Geography · Product · Top Customers → **KAPSONS: Store · Brand · Category · Channel**) → filtered sales. Below: monthly table (Month · Revenue · Expenses · Net profit · Margin % · vs Budget Rev · vs Budget Exp · YoY %) with green/red cells, YTD total, `Export Grid`.

### 5.2 Trade dashboards (TRADE REPORTS)
| Dashboard | Tiles (click → report) | Charts |
|---|---|---|
| **Inventory Dashboard** | Stock value · Items in stock · Locations holding stock · At/below reorder · Out of stock · Over max · Ageing > 45 days | Value by location, ageing buckets, value by category |
| **Sales Dashboard** | Net sales · Units · Bills · ATV · Returns % · Gross margin % | Daily sales, by brand, by store, by category |
| **Purchase Dashboard** | Purchases · Open POs · GRNs this month · Blocked receipts · TCS accrued | Purchases by brand, by month, PO vs received |

### 5.3 KPI tiles on every register (as in the references)
| Screen | Tiles (ref) |
|---|---|
| Currency Master | Active currencies · Base currency · Last rate sync · Rate alerts |
| Item Groups | Groups · Sub-groups · Empty groups |
| Brands | Brands · Countries of origin |
| Seasons | Seasons · Styles with a season |
| HSN / SAC | Codes (HSN · SAC) · At 18% · Unused |
| Item Master | Garment styles (brands · seasons) · SKUs (active colour × size) · With reorder levels · Missing HSN / tax / price |
| GRN · Material Issue · Opening Stock | Documents · Drafts · Quantity · Value · This month |
| Stock Summary | Stock value · Items in stock · Warehouses · At or below reorder · Out of stock |
| Balance Sheet | Total assets · Net worth · Working capital · Current ratio · Debt to equity |

Every tile filters the grid below it on click.

---

## 6. Screens (reference anatomy + KAPSONS deltas)

### 6.1 Masters — accounting
| Screen | Reference content | KAPSONS delta |
|---|---|---|
| Chart of Accounts (`012539`) | Filters Account type · Status · Search; columns Code · Account name · Type · Group · Level (1–3) · Nature (Dr/Cr) · Currency · Postable · Status · Actions; Export · Add account | Seed KAPSONS retail CoA: Inventory 1310, TCS input 1251, GRNI, Brand payables 2010, Output GST, Sales by channel, COGS, Discounts, Loyalty liability |
| Currency Master (`012549`) | ISO 4217 registry, base INR, auto-sync daily, rate alerts with Acknowledge; Sync rates · Export · Add currency | For international brand imports |
| Company / Branch | — | **Branch = KAPSONS Location** (store / warehouse / dark store) |
| Cost Centre | — | One per Location (auto-created; also synced to HRMS) |
| Customer / Supplier | — | Suppliers = brands & manufacturers (linked to Brand master); customers = B2B/wholesale |
| Tax Code Master | — | GST slabs, **TCS 0.1%** on brand purchases |
| P&L Groups · BS Groups · Financial Year · Company/FY Mapping · Bank/Cash · Narration | As VISPL | — |

### 6.2 Masters — inventory
| Screen | Reference content | KAPSONS delta (Scope) |
|---|---|---|
| **Item Master list** (`012601`) | Pills `89 items · 89 active · 36 shown`; New item · Import · Excel · CSV; filters All/Active + levels, kinds (Garment / Consumable / Other), categories, seasons, brands, groups; columns Actions · Code · Item · Kind · Colours·Sizes · SKUs · Unit · HSN · GST · MRP · On hand · Price · Cost · Status · Last updated | On hand = live from stock lots across locations |
| **New item wizard — 7 sections** | see §6.3 | see §6.3 |
| Item Categories | Category / sub-category tree | Sub-category sets HSN, GST rule, size set (as reference hint) |
| Item Groups (`012625`) | Code · Group · Parent · Nature (Capital goods / Consumables / Packing material / Finished goods) · Sales A/C · Purchase A/C · Items · Status | Add Garments by gender/category |
| Brands (`012641`, `012703`) | Code · Brand · Manufacturer · Origin · Website · Items · Status | **Single brand master** shared with kapson.com, Vendor portal, PO; ownership Third-party / Own / Flagship; *international brand made in another country = separate brand* (§4.3) |
| ★Sub-brands | — | PM-08 grouping by sub-brand (e.g. Kap Men → Kap Men Denim) |
| Seasons (`012713`) | Code · Season · Type (Autumn/Winter, Spring/Summer, **Core · never out of stock**, Festive) · Selling window · Styles · Status | Selling window = **fresh period** for replenishment (§8.2) |
| Colours · Size Sets · Sizes | Colour chips; size sets | **Multi-standard size groups** e.g. `UK7 / IN26` (PM-05); **colour wheel** (PM-06) |
| ★Brand Size / Colour Mapping | — | Brand value → KAPSONS value, e.g. brand size `06` → `Small` (§6.2). Unmapped values **block GRN** (Table 16) |
| ★Grades | — | Predefined grades e.g. `A+` (PR-02) |
| HSN / SAC (`012941`, `012951`) | Code · Kind · Description · Chapter · GST · Items · Status; form: code, kind, description, chapter, GST rate (India), compensation cess, status | Garment HSN chapters 61/62 with price-based GST slabs |
| Warehouses | — | **Locations master**: Type (Warehouse / Store / Dark store), Location group (§4.4 grouping), address, geo, flags (click & collect, sells online) — see [01](01-connectivity-master-data.md) |
| Fabrics & Materials · UoM · Item Tax Categories · Price Lists | As VISPL | Price lists: MRP, B2B/wholesale, staff |

### 6.3 Item Master — 7-section wizard (ref `012730`–`012831`) with KAPSONS rules
| § | Reference fields | KAPSONS additions |
|---|---|---|
| 1 Classification | Item kind (Garment · style with colour × size SKUs / Consumable / Other) · Style / item code (auto `GS-1007`) · Item name · Brand · Category · Sub category · Item group (accounts) · Item type (Style · stock kept per SKU) · Status · Description · Can be sold · Can be purchased | **Numeric Product No. first → SKU generated from it in a predefined manner** (PM-02, PM-03, AU-04) · **Core / Fashion** (PM-04) · **Grade** (PR-02) · **Sub-brand** (PM-08). PM-01: exact copies share one SKU |
| 2 Style details | Season* · Collection/story · Gender · Age group · Fabric · GSM · Fit · Pattern · Occasion · Neck/collar · Sleeve · Country of origin · Care instructions · Search tags | Styling maintained manually (PM-07); fit drives forecast (PL-03) |
| 3 Colours & sizes | Colour chips (Black, White, Navy, Olive, Maroon, Grey Melange, Grey, Beige, Sky Blue, Mustard, Bottle Green, Blush Pink, Indigo, Tan, Brown, Red, Blue, Teal, Cream, Lavender) · Size set · Sizes · SKU matrix | Brand colour/size shown next to mapped KAPSONS value |
| 4 Units & packing | Base unit (Pcs) · Purchase unit · Sales unit · Net weight · Pack dimensions · Minimum order quantity | MOQ per style (PR-03) · **Own brand: auto EAN series** (AU-03) |
| 5 Pricing & tax | MRP · Selling price · B2B/wholesale price · Standard cost · Margin (auto) · HSN/SAC · GST rate (from HSN) · Item tax category · Tax by company · Default price list | Basic rate from brand file (PR-06); **MRP history** (Open Point #1 — SKU stays, article = SKU + MRP + bill no.) |
| 6 Accounting | Sales account · Purchase/expense account · Inventory account · COGS account | Defaults from item group |
| 7 Inventory control | Valuation method (Weighted average) · Default warehouse · Reorder level · Reorder qty · Min stock · Max stock · Lead time · Track batches | **Valuation = FIFO, lot per purchase bill** (§6.3, AU-01) · Track batches **always on** for garments · Min/Max **per location** (RP-01, levels maintained in portal 04) |

Footer (reference): `Ctrl + S saves · Esc closes` · Previous · Next · Cancel · Save & new · **Save (Ctrl ↵)**; section list shows completion counters.

### 6.4 Stock transactions
| Screen | Reference | KAPSONS delta |
|---|---|---|
| **Goods Receipt Note** (`013015`, `013027`) | List: Number (`GRN/GH/26-27/0003`) · Date · Warehouse · Supplier · Reference (DC no. / PO no.) · Lines · Quantity · Value · Status (Draft/Posted/Cancelled) · Last updated; buttons New goods receipt · Stock Summary · Excel · CSV. Form: Date · Receiving warehouse · Supplier · Supplier delivery note · Purchase order; scan barcode; Item · Unit · Qty · Rate · Value; Total; Narration; **Accounting effect: Dr 1300 Inventory / Cr GRNI**; Back to list · Save draft · Post | ★**Gate pass no.** (scanned first, reserves the GRN — PR-07) · ★Brand SO ref · ★**MRP column** · ★**3-way match status per line** (PO qty ±tolerance, basic rate, MRP vs SO — PR-08) · ★over-tolerance **blocked / flagged** (PR-10) · ★receiving location can be warehouse **or store** · ★**lot code = purchase bill no.** (AU-01) · ★QC hold option (portal 14) |
| ★**Purchase Inward (PI)** | — | Completes receipt (PR-08/09): purchase invoice from GRN → **Dr GRNI, Dr 1251 TCS input (0.1%) / Cr Brand payable** (§6.3 automatic TCS); auto-fills purchase fields & creates masters (PR-09) |
| Material Issue (`013103`) | Number · Date · Warehouse · Purpose (Production / consumption / samples / scrap) · Reference · Lines · Qty · Value · Status | Uses: own-brand production issue (trims, labels), samples, store consumables, damaged write-off |
| Stock Transfer | — | Warehouse → store and **store → store IST**. IST eligibility **≥45 days at location** (§7.3) enforced here; lots, MRP and ageing travel with stock; brand informed (portal 11). Created manually or from portal 04 recommendations |
| Stock Adjustment | — | Reason codes; approval above threshold; audit (Table 16) |
| Opening Stock (`013150`, `013201`) | List + form: Date · Receiving warehouse · Reference · scan · items · **Accounting effect: Dr 1300 Inventory / Cr Opening balance equity** · Save draft · Post | Opening lots with bill no. & MRP for migration (§14) |
| **Stock Summary** (`013054`) | Header `As at … · ₹ value · 8 to reorder`; tiles; filters All / OK / Reorder / Out of stock / Over max + warehouses, groups, kinds, categories, seasons, colours, sizes, search; report title block; columns Ledger · Item · Warehouse · Unit · On hand · Reorder level · Average cost · Value · Status; buttons Goods Receipt · Material Issue · Excel | Min/Max per location; value at **FIFO lot cost**; ★ageing column; ledger icon → lot ledger |
| ★Stock Lot Ledger & Ageing | — | Per lot: lot code (bill no.), bill date, MRP, cost, qty in/out/on hand, location, age days, movements |

### 6.5 Budget
**Budget Setup:** budget by GL × cost centre (location) × month; ★buying budget (open-to-buy) by brand × season feeding portal 04 planning (Phase 2 #14).

### 6.6 Vouchers
All vouchers use the document anatomy (header, lines, **Accounting effect**, Save draft · Post) and an **approval workflow** (reference toast `PV/26-27/0213 needs your approval`): thresholds by voucher type and amount route to approvers; approve / reject with reason; notifications.
Auto-generated vouchers (no manual entry): Purchase invoice + TCS (from PI), Sales (POS day close, online orders), COGS (FIFO cost), payroll (HRMS, by cost centre), own-brand direct bill (AU-05), stock adjustments.

### 6.7 Financial reports
| Report | Reference anatomy |
|---|---|
| **Balance Sheet** (`013120`, `013131`) | Company · FY · As at date · Compare with · Generate · Reset; quick `Last month-end · Last quarter-end · Year-end`; tiles; `Summary | Detailed` · `Vertical | Side by side` · Hide nil lines; "Statement of Financial Position" with notes, expandable lines (`4 accounts`), **✓ Balanced** badge; Trial Balance · Print · Export CSV · Help |
| Trial Balance · P&L · Cash Flow · GL · Day Book · Cash & Bank Book · AR/AP Ageing · Budget vs Actual · Tax Reports (★TCS register, GST) · Bank Reconciliation · Year-End Audit Report | Same anatomy |

### 6.8 Administration
Year-End Close · Carry Forward · Reopen Year · System Settings (numbering series like `GRN/GH/26-27/####`, approval thresholds, TCS rate, tolerance default) · Vendor / B2B Portal (settings for portal 11: registration approval, brand-contact rules) · User / Role / Audit (shared identity, portal 16).

---

## 7. Excel (every screen shows the reference buttons)

| Area | Export | Import (template in [17](17-excel-automation-standard.md)) |
|---|---|---|
| Masters | CoA, currencies, cost centres, suppliers, all inventory masters | I-10 opening balances, CoA, I-12 brands, I-11 locations |
| Item Master | Style-level and SKU-level | **I-01 Brand Product File** (PR-01), I-04 size map, I-05 colour map |
| Stock | GRN, PI, issues, transfers, adjustments, stock summary, lot ledger, ageing | I-03 opening stock |
| Reports | Every statement (Balance sheet multi-sheet Summary + Detailed), dashboards' grids | — |
| Budget | Budget vs actual | Budget sheet |

---

## 8. Connections (FinSys is the hub)

| Other portal | Reads from FinSys | Writes into FinSys |
|---|---|---|
| 04 Procurement & Replenishment | Items, brands, locations, stock, min/max | POs referenced by GRN; IST recommendations → Stock Transfer drafts |
| 06 POS | Items, EAN, MRP, lots per store | Sales movements, returns, day-close sales + COGS vouchers |
| 15 kapson.com | Published items, brands, stock by location | Reservations, online sales vouchers |
| 11 Vendor portal | Brand's POs, GRN status, sell-through, AP status | SO details used in GRN 3-way match |
| 13 HRMS | Locations / cost centres (sync) | Payroll & loan vouchers by cost centre |
| 08 VM | Brands, categories, locations | — (reads profit from sales) |
| 12 Assets | Locations, CoA | Capitalisation & depreciation vouchers |
| 02 Executive | Revenue, margin, stock, budget | — |

---

## 9. Data model (new / changed, ERP DB)
Accounting: `ChartOfAccounts`, `AccountGroups` (P&L / BS), `Currencies`, `FxRates`, `FinancialYears`, `CompanyFyMap`, `TaxCodes`, `CostCentres`, `BankCashAccounts`, `Parties` (customer/supplier), `Narrations`, `Vouchers`, `VoucherLines`, `VoucherApprovals`, `Budgets`, `PeriodLocks`.
Inventory: `ItemCategories`, `ItemGroups`, `Brands` (single), `SubBrands`, `Seasons`, `Colours`, `SizeSets`, `Sizes`, `BrandSizeMaps`, `BrandColourMaps`, `Grades`, `Fabrics`, `Uoms`, `HsnCodes`, `ItemTaxCategories`, `Locations`, `LocationGroups`, `PriceLists`, `Styles`, `Skus`.
Stock: `Grns`, `GrnLines`, `PurchaseInwards`, `MaterialIssues`, `StockTransfers`, `StockAdjustments`, `OpeningStocks`, `StockLots`, `StockMovements`.
Existing `FinanceVouchers`, `FinSysJournalInbox/Lines`, `FinSysAccountMappings` are kept and migrated into `Vouchers`.

---

## 10. Acceptance
1. Sidebar matches §4 item-for-item; every screen has the reference header / tiles / filter strip / grid / Excel buttons.
2. Create a Pepe style with 3 colours × 5 sizes → 15 SKUs; brand size `06` unmapped → GRN blocked until mapped.
3. GRN 110 of PO 100 (tolerance 12%) posts; 115 is blocked. Posted GRN creates lot `= bill no.`; PI posts TCS 0.1%; Trial Balance stays **Balanced**.
4. Store→store transfer of a 30-day lot refused; 46-day lot allowed; ageing preserved.
5. Executive Financial Dashboard tiles each open a list whose total equals the tile.
6. Balance Sheet Excel export equals screen; "✓ Balanced".
