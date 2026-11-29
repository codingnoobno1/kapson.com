# 17 — Excel Automation Standard (applies to every portal)

> Scope Doc §3.1 *"Excel file from the brand with MRP, fabric and other details"*, Table 16 *"Brand data (Excel, e-mail) validated on import"*, §1.2 manual KPI / PSPD / code-generation work.
> **Today: zero Excel import or export exists in Kapson or HRMS.**

---

## 1. One button bar everywhere

Every register, report, drill-down and dashboard data table shows:

`[↑ Import]` (only where import makes sense) · `[Excel]` · `[CSV]` · `[PDF]` (statements & documents)

Exports always contain **exactly the rows currently filtered**, with a header block:
`Kapsons Retail Pvt. Ltd. · <Report name> · Location: <filter> · Period: <from–to> · Generated <timestamp> by <user>`.

---

## 2. Export engine

| Format | Implementation | Notes |
|---|---|---|
| `.xlsx` | OpenXML (no Office on server) | Real Excel: frozen header row, auto-filter, column widths, `₹` number format `#,##,##0.00`, dates as real dates, totals row with `SUM` formulas |
| `.csv` | UTF-8 with BOM | Opens correctly in Excel with ₹ and Hindi text |
| `.pdf` | Print stylesheet / server PDF | Financial statements, GRN, POS bill, salary preview |

Multi-sheet exports where natural (e.g. Balance Sheet = Summary + Detailed; PSPD = Store × Brand + Store × Category).

---

## 3. Import engine (Import Wizard)

```mermaid
flowchart LR
    A["1. Download template<br/>(.xlsx with headers,<br/>dropdown lists, sample row)"] --> B["2. Upload .xlsx / .csv"]
    B --> C["3. Map columns<br/>(auto-matched by header)"]
    C --> D["4. Validate & preview<br/>green = ok · amber = warning · red = error<br/>per cell, with reason"]
    D --> E["5. Commit valid rows<br/>(errors downloadable as .xlsx)"]
    E --> F["6. Import log<br/>who · when · rows ok / failed"]
```

Rules:
- Nothing is written until the user clicks **Commit**.
- Every import is **idempotent by business key** (re-uploading the same file updates, never duplicates).
- Validation uses the same masters as the screens (unknown brand, unmapped size, unknown store → red).
- Error rows are downloadable as an `.xlsx` with an extra `Error` column so the user fixes and re-uploads.
- Every import writes an audit entry.

---

## 4. Master list of imports (templates)

| # | Template | Portal | Key columns | Replaces manual process |
|---|---|---|---|---|
| I-01 | **Brand Product File** | 03 FinSys / 04 | `BrandCode, StyleCode, ProductName, Category, SubCategory, Season, Gender, Fit, Fabric, Colour(brand), Size(brand), BasicRate, MRP, HSN, Core/Fashion, Grade` | PR-01 brand Excel |
| I-02 | Store-wise Buying Sheet (PO) | 04 Procurement | `BrandCode, StyleCode, Colour, Size, LocationCode, Qty, BasicRate, MRP, TolerancePct` | PR-03 store-wise order list |
| I-03 | Opening Stock | 03 FinSys | `LocationCode, SKU, Qty, Rate, MRP, BillNo/LotCode, BillDate` | Data migration (§14) |
| I-04 | Brand Size Map | 03 | `BrandCode, BrandSize, KapsonSizeGroup, KapsonSize` | §6.2 |
| I-05 | Brand Colour Map | 03 | `BrandCode, BrandColour, KapsonColour` | §6.2 |
| I-06 | Min / Max Levels | 04 Replenishment | `LocationCode, SKU or StyleCode, MinQty, MaxQty` | RP-01, Open Point #3 |
| I-07 | Store Targets | 07 Store Ops | `LocationCode, Period(Day/Week/Year), Date, SalesTarget, UnitsTarget, FootfallTarget` | Table 8 KPI targets |
| I-08 | Floor Space | 08 VM | `LocationCode, BrandCode, Category, FloorSqFt, EffectiveFrom` | VM-01, VM-04 |
| I-09 | Fixed Assets | 12 Assets | `AssetTag, Category, Name, Serial, LocationCode, PurchaseDate, Cost, AmcVendor, AmcExpiry` | Manual asset registers |
| I-10 | Opening Balances (GL) | 03 FinSys | `AccountCode, Debit, Credit, AsOfDate` | Data migration |
| I-11 | Locations | 01 / 16 | see 01 §7 | — |
| I-12 | Brands | 01 / 16 | see 01 §7 | — |
| I-13 | Campaign SKU list | 10 Marketing | `CampaignCode, SKU or StyleCode, DiscountPct` | Manual promo lists |

---

## 5. Master list of exports (minimum)

Every grid in every portal. Highlighted business reports:

| Report | Portal |
|---|---|
| Executive monthly performance (revenue, expense, margin, budget variance) | 02 |
| Item master with SKUs, MRP, HSN, GST | 03 |
| PO register & tolerance exceptions (04), GRN register (03) | 04 / 03 |
| Stock summary by location with ageing buckets and reorder status | 03 |
| IST & replenishment recommendations | 04 |
| Trial balance, P&L, Balance sheet, GL, TCS register, AR/AP ageing | 03 |
| Daily sales register, returns register, Z-report | 06 |
| Store KPI scorecard (target vs actual) | 07 |
| PSPD matrix | 08 |
| Project checkpoints | 09 |
| Campaign performance | 10 |
| Brand sell-through & ranking (also auto-emailed) | 11 |
| Asset register, AMC calendar | 12 |
| HRMS: salary register, attendance monthly, employee detail, loans, leave balance (see 13) | 13 |

---

## 6. Scheduled Excel (automation)

| Job | Schedule | Recipient | Scope ref |
|---|---|---|---|
| Brand sell-through & ranking `.xlsx` | Weekly, Monday 09:00 | Brand category contacts (denim/shirts/t-shirts…) | RP-06, §7.3 |
| Store KPI daily flash | Daily 22:00 | Store managers, Ops, Director | Table 8 |
| Reorder / IST recommendations | Daily 07:00 | Ops, buyers | RP-03 |
| Month-end financial pack | 1st of month | Accounts, Director | #4 |

Recipients are configurable per brand/category (§7.3 *"define who receives the notification / e-mail"*).
