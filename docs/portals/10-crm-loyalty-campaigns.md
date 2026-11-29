# 10 — CRM, Loyalty & Campaigns

> Scope Doc §2.2 #6 CRM – Loyalty (rules to be gathered), #7 Discount / Promotion / Scheme Campaigns (*higher discounts for Fashion, lower for Core*), PM-04, §2.4 Marketing.

---

## 1. Purpose & users
Run promotions and loyalty consistently across POS and kapson.com, with the Core vs Fashion discount guardrail enforced automatically.

**Users:** Marketing team, store managers (view), Director (approve over-cap).

## 2. What exists today
`/kapmanage/marketing`: campaign list + create form that validates Core ≤ 15% / Fashion ≤ 45%. **Not connected to POS or kapson.com checkout; no loyalty, no customers, no performance.**

## 3. Navigation
Sidebar **MARKETING** › `Campaigns` · `Promotions Calendar` · `Loyalty Rules` · `Customers` · `Campaign Performance`.

## 4. Dashboard KPIs (clickable)
| ID | Tile | Click |
|---|---|---|
| C-01 | Active Campaigns | Campaign list active |
| C-02 | Discount Given (period, ₹ and % of gross) | Discount register |
| C-03 | Campaign Sales Uplift | Performance report |
| C-04 | Loyalty Members / Active (90 days) | Customers |
| C-05 | Points Liability (₹) | Loyalty ledger |
| C-06 | Over-cap Requests Pending | Approvals inbox |

Charts: sales during campaign vs baseline (trend → day); discount by class Core/Fashion (donut → lines); member tier mix (donut → customers).

## 5. Screens
- **Campaign:** name, type (% off, flat, buy-x-get-y, bill-value), channel (POS / web / both), stores, brands, categories or SKU list (I-13), dates, promo code; **cap check by Core/Fashion class from item master**; over-cap → approval.
- **Loyalty rules** (to be finalised with KAPSONS): earn rate, burn rate, tiers, expiry; one wallet across POS and kapson.com.
- **Customers:** phone/e-mail, purchases across channels, points, consent.

## 6. Excel
Exports: campaigns, discount register, performance, customers (consent-filtered), loyalty ledger. Import: **I-13 campaign SKU list**.

## 7. Connections
→ 06 POS and → 15 kapson.com checkout (active promotions, loyalty), ← 03 FinSys item class (Core/Fashion), ← 06/15 sales for uplift, → 03 FinSys discount & points liability journals, → 02 approvals.

## 8. Data model
Existing `Campaigns` extended with targets/SKU lists; new `Customers`, `LoyaltyRules`, `LoyaltyLedger`, `CampaignSkus`.

## 9. Acceptance
1. A Core item at 20% off is blocked unless approved.
2. The same campaign applies at POS and kapson.com checkout.
