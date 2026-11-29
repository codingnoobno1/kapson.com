# 15 — kapson.com Storefront & Dedicated Storefront Admin Portal

> **Phase 1 Locked Portal.** Scope Doc §2.4 Online (KAPSONS.com: website analytics, multi-brand boutiques, Click & Collect, dark stores, 30-minute delivery **KAPSONS NOW**), Table 5 channel, Table 8 Website/Digital.

---

## 1. Purpose & users
Two tightly connected layers:
1. **Customer-facing `kapson.com` Storefront:** multi-brand boutiques (`/b/{slug}`), store-aware catalog & nearby-store availability, Click & Collect, KAPSONS NOW 30-minute delivery, bag/checkout, customer account, store locator, careers.
2. **Dedicated `kapson.com` Storefront Admin Portal (separate Phase 1 portal):** used daily by the **E-Commerce / Digital Merchandising Manager** to control what goes live on `kapson.com` — **without** touching FinSys Chart of Accounts, ERP POs, or Platform Admin RBAC.

**Users:** E-Commerce / Digital Merchandising Manager (Admin Portal); Store / Dark-Store Staff (fulfilment queue); Customers (storefront); Director (analytics).

**Clean Ownership Boundary:**
- **VISPL FinSys (03)** = Source of Truth (Brand Master, Location Master, Item/SKU Master, FIFO Stock Lots, MRP, Accounts).
- **CRM & Campaigns (10)** = Promotion, coupon, and loyalty rules (`Core ≤ 15%`, `Fashion ≤ 45%`).
- **`kapson.com` Storefront Admin (15)** = Online channel curation, store visibility, Store × Brand publishing, per-store availability & safety buffers, online & KAPSONS NOW store-specific pricing/markdowns, Brand Boutique CMS, and online order fulfilment.

## 2. What exists today (Code Audit)
Live: home, `/b/{slug}` brand boutiques, search, product page, bag/checkout, customer account, store locator, careers (from HRMS). Basic Admin screens: Brands (look & feel), Stores.

**Exact gaps found in `StorefrontDbContext.cs` & `StorefrontRepository.cs` (see 01 §2.3):**
1. **Store visibility conflated:** `StoreLocationEntity.IsActive` mixes *"store exists in ERP"* with *"show on website"*; no warehouse vs retail vs dark-store separation.
2. **Store × Brand is a raw string:** `StoreLocationEntity.StockedBrandSlugs` is a manually typed comma-separated string (`"kapson,kapkids,tommy-hilfiger"`).
3. **Fake per-store stock:** `CatalogProductEntity` only holds one `GlobalAvailableQty`, and `StorefrontRepository.cs:340` splits it via `Math.Max(2, GlobalAvailableQty / eligibleStores.Count)`! Reservations deduct from global qty, not store stock.
4. **Hard-coded promo & static price:** `StorefrontRepository.cs:437` hard-codes `"KAPSON10"` as the only promo code; no link to CRM Campaigns, no effective-dated online markdowns, and no per-store/KAPSONS NOW price override.
5. **No online order fulfilment queue or website analytics.**

## 3. Back-office navigation (`kapson.com` Storefront Admin)
Sidebar **ONLINE (`kapson.com` Admin)** ›
- `Online Dashboard`
- `Store Online Visibility` (show/hide stores, Click & Collect, KAPSONS NOW, pincodes, cutoff)
- `Store × Brand Matrix` (which brands each store displays online)
- `Catalog & Per-Store Availability` (publish SKUs, safety stock buffers, per-store hide overrides)
- `Online Pricing & Discounts` (chain-wide & store-specific/KAPSONS NOW selling prices, active CRM promos)
- `Brand Boutiques & Banners` (CMS hero, theme, custom domains, homepage slots)
- `Orders & Fulfilment Queue` (by store / dark store, Click & Collect, KAPSONS NOW SLA)
- `Website Analytics`

## 4. Online dashboard KPIs (clickable)
| ID | Tile | Click |
|---|---|---|
| W-01 | Orders today / revenue | Orders list |
| W-02 | Conversion % (sessions → orders) | Analytics funnel |
| W-03 | Avg order value | Orders sorted |
| W-04 | Orders awaiting fulfilment (by store) | Fulfilment queue |
| W-05 | Click & Collect ready for pickup | Fulfilment filtered |
| W-06 | KAPSONS NOW orders & on-time % (≤30 min) | Dark-store fulfilment |
| W-07 | Out-of-stock published SKUs | Catalog & Availability filtered |
| W-08 | Online-enabled stores / active brands | Store Online Visibility / Matrix |

Charts: orders & revenue trend (→ day), revenue by brand boutique (donut → orders), funnel sessions → product views → bag → checkout → paid (→ step), orders by fulfilling store (bar → queue).

## 5. Core Admin Screens & Controls (6 Pillars)
1. **Store Online Visibility & Fulfilment Rules:**
   - Reads `Locations` from FinSys (`Type = Store` or `DarkStore`; `Warehouse` is **never** eligible for `kapson.com`).
   - Independent toggles: **`ShowOnWebsite`** (separate from ERP `IsActive` — e.g. a store under renovation stays active in ERP/HR/Assets but toggles OFF online), **`AllowClickAndCollect`**, **`AllowKapsonsNow30Min`**.
   - Controls: serviceable pincodes, daily order cutoff time, KAPSONS NOW radius/SLA, store display sort order.
2. **Store × Brand Publishing Matrix:**
   - Grid: rows = online-enabled stores, columns = published brands (from single FinSys Brand Master).
   - Each cell shows **live in-stock SKU count** at that store + checkbox to enable/disable showing that brand for that store on `kapson.com`. Completely replaces `StockedBrandSlugs` CSV string.
3. **Catalog Publishing & Per-Store Item Availability:**
   - Choose styles/SKUs from FinSys Item Master (03) to toggle **`PublishOnWebsite`**, manage web images, descriptions, and badges.
   - Live per-store, size-level availability computed from FinSys FIFO `StockLots`:
     `OnlineAvailableQty = OnHand - Reserved - SafetyBuffer`
   - **Online Safety Buffer** (default per brand/store or SKU, e.g. hold back last 1–2 pcs for walk-in store shoppers so online never steals the last piece on the rack).
   - **Per-store hide override** (hide a specific SKU at a specific store if damaged/display-only). Auto-marks Out of Stock when `OnlineAvailableQty <= 0`.
4. **Online Rate, Store-Specific Pricing (KAPSONS NOW) & Discount Control:**
   - Reads **FinSys FIFO lot MRP** as the strict upper ceiling (`OnlineSellingPrice <= MRP` enforced).
   - **Chain-wide online selling price** per SKU as default, PLUS **per-store online selling price / markdown override** (explicitly enabled for store-specific / **KAPSONS NOW** pricing) with `EffectiveFrom` / `EffectiveTo` windows.
   - Enforces Scope Doc discount guardrails from Item Master: **Core ≤ 15%**, **Fashion ≤ 45%** (requires approval override above cap).
   - **Live CRM Campaigns & Promos link (10):** displays active `Online` / `Omnichannel` campaigns, promo codes, brand/category discounts, free-shipping thresholds, and Click & Collect / KAPSONS NOW delivery fees — **deletes hard-coded `"KAPSON10"`**.
5. **Brand Boutique CMS & Homepage Banners:**
   - Storefront look-and-feel tab linked 1-to-1 to the single FinSys Brand Master (01): hero imagery, colour theme, custom domain/slug, sort order, homepage carousel & campaign banners.
6. **Orders, Fulfilment Queue & Analytics:**
   - Orders lifecycle: `Placed → Reserved → Picked → Shipped / Ready for pickup → Delivered / Collected → Returned`.
   - Per-location fulfilment queue: pick list, pack, hand over; triggers FinSys stock movement on ship/collect (01 C-06).
   - Analytics: traffic, funnel, top products, search terms (Director rollup in 02).

## 6. Excel
- **Exports:** Orders, Fulfilment Queue, Store × Brand Matrix, Online Catalog & Per-Store Availability, Online Price & Markdown Sheet, Website Analytics.
- **Imports:** Bulk Online Price / Store-Specific Markdown sheet (validated against MRP & Core ≤ 15% / Fashion ≤ 45% caps), bulk Catalog web metadata (images/descriptions/badges).

## 7. Connections
← 03 FinSys (Brands, Locations, Item Master, FIFO Stock Lots & MRP), ← 10 CRM & Campaigns (promos, loyalty, caps), ← 13 HRMS (careers), → 03 FinSys (stock reservations/deductions & online sales vouchers), → 06 Store POS (Click & Collect / KAPSONS NOW handover), → 02 Executive (website analytics).

## 8. Data model
- `StoreChannelConfigs` (`LocationCode`, `ShowOnWebsite`, `AllowClickAndCollect`, `AllowKapsonsNow`, `ServiceablePincodes`, `CutoffTime`, `DisplayOrder`)
- `StoreBrandOnlineRules` (`LocationCode`, `BrandCode`, `IsEnabledOnline`) — replaces `StockedBrandSlugs`
- `CatalogProducts` becomes a web-metadata projection linked to FinSys `StyleId`/`SkuId` (`PublishOnWebsite`, `DefaultSafetyBuffer`, images, descriptions, badges)
- `StoreSkuOnlineOverrides` (`LocationCode`, `SkuId`, `IsHiddenOnline`, `SafetyBufferOverride`)
- `OnlinePriceRules` (`SkuId`, `LocationCode?` nullable for chain-wide or set for store/KAPSONS NOW override, `OnlineSellingPrice`, `EffectiveFrom`, `EffectiveTo`, `IsActive`)
- `StoreOrders` gains `FulfillingLocationCode`, `FulfilmentMode` (`Ship` / `ClickAndCollect` / `KapsonsNow`), status history, FinSys reservation link, applied `CampaignId`
- `WebSessionsDaily` (analytics aggregates)

## 9. Acceptance
1. Toggling `ShowOnWebsite = false` hides a store on `kapson.com` immediately while keeping it active in FinSys, POS, and HRMS; warehouses never appear on `kapson.com`.
2. Unchecking a brand for Store A in the Store × Brand Matrix hides that brand's items for Store A online without affecting Store B or ERP stock.
3. A style with `OnHand <= SafetyBuffer` in online-enabled stores shows "Out of stock"; after IST to an online store, it shows "Available at `<store>`" with real size-level qty.
4. Setting a store-specific KAPSONS NOW online price applies only to that store, is blocked if `> MRP` or exceeding Core 15% / Fashion 45% cap without approval, and promos resolve from CRM Campaigns (no hard-coded `"KAPSON10"`).
5. Placing a Click & Collect or KAPSONS NOW order reserves real stock at that fulfilling store and appears in its fulfilment queue.
6. Adding a brand in FinSys automatically enables its boutique entry without creating a second brand record.
