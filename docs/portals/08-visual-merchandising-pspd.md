# 08 — Visual Merchandising & PSPD

> Scope Doc §5.2 (PSPD), VM-01..06, Table 8 Studio/VM, Table 15 VM/Studio.
> Worked example (§5.2): US Polo 700 sq ft earns ₹100/day → ₹0.14; Tommy Hilfiger 2,000 sq ft earns ₹110/day → ₹0.055 → US Polo uses space better.

---

## 1. Purpose & users
Automate PSPD (profit per sq ft per day) by store, category, sub-category, product and brand; define store layouts; route mannequin and window approvals in-system instead of WhatsApp.

**Users:** VM / Studio team, Director (approvals), Ops (read).

## 2. What exists today
`/kapmanage/vm`: PSPD table where **daily profit is typed by hand**; mannequin approval table. No layouts, no photos, no grading, no store/category/sub-category roll-ups.

## 3. Navigation
Sidebar **VM & STUDIO** › `PSPD Dashboard` · `PSPD Matrix` · `Store Layouts` · `Mannequin Approvals` · `Window Layouts (AI compare)` · `Grading Rules`.

## 4. PSPD dashboard KPIs (clickable)
| ID | Tile | Formula | Click |
|---|---|---|---|
| V-01 | Chain PSPD (₹/sq ft/day) | Σ daily profit ÷ Σ allotted sq ft, period avg | Matrix |
| V-02 | Best Brand PSPD | Max brand PSPD | Brand detail |
| V-03 | Worst Brand PSPD | Min brand PSPD | Brand detail |
| V-04 | Under-performing Space (sq ft) | Area with grade C/D | Matrix filtered |
| V-05 | Pending Mannequin Approvals | Submissions pending | Approval queue |
| V-06 | Window Layouts Flagged by AI | Low match score | Window queue |

## 5. Charts
| ID | Chart | Click |
|---|---|---|
| VC-01 | **Heatmap** store × brand PSPD | Cell → brand-in-store detail |
| VC-02 | Brand PSPD ranking | HorizontalBar → brand |
| VC-03 | PSPD trend (12 weeks) | Trend → week |
| VC-04 | Space share vs profit share by brand | GroupedBar → brand |

## 6. Screens
- **PSPD Matrix (VM-01..03):** dimension switch **Store · Category · Sub-category · Product · Brand** (VM-02). Columns: allotted sq ft · daily profit (auto from POS day close, 06) · PSPD · grade · rank · recommendation (expand / hold / shrink). Grading thresholds configurable (VM-03).
- **Store Layouts (VM-04):** zones per store with sq ft per brand/category, effective-from dates (history kept so PSPD uses the area valid on each day). Import I-08.
- **Mannequin Approvals (VM-05):** upload outfit photos, select SKUs worn, submit → approver (VM lead / Director) approves or requests revision with comments; full history replaces WhatsApp.
- **Window Layouts (VM-06):** capture photo → AI comparison score against approved reference → flag below threshold.

## 7. Excel
Exports: PSPD matrix (multi-sheet by dimension), layouts, approvals history. Import: **I-08 floor space**.

## 8. Connections
← 06 POS daily profit by store × brand × category (removes manual entry), ← 03 brands/categories, ← 01 locations, → 02 approvals inbox, → 07 Ops (layout issues), ← 14 AI window scores.

## 9. Data model
`StoreLayoutZones` (LocationCode, BrandCode, Category, SqFt, EffectiveFrom/To), `DailyProfitSnapshot` (from POS), `PspdGradeRules`, `MannequinSubmissions` + `MannequinPhotos`, `WindowCaptures`. Existing `PspdAllocations`, `MannequinApprovals` migrated.

## 10. Acceptance
1. With the §5.2 example data, US Polo PSPD = 0.14, Tommy = 0.055 and US Polo ranks higher.
2. After a POS day close, PSPD changes without anyone typing profit.
3. A mannequin submission can be approved from the Director's inbox.
