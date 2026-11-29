# 06 — Store & Touch POS

> Scope Doc §4.2 (SL-01..04), §6.3 (FIFO, two-MRP pop-up), §2.2 #5 POS and #10 Mobile & Touch POS, Table 5 channel.

---

## 1. Purpose & users
Fast, touch-friendly billing at the store counter that always sells the **oldest lot first**, asks which MRP when two exist, verifies returns, applies promotions/loyalty, and posts stock + accounts automatically.

**Users:** Cashiers, store managers. Channels: counter PC, touch tablet, mobile (same API).

## 2. What exists today
`/kapmanage/pos`: pick a catalog item, a demo "Dual-MRP" prompt with two hard-coded lots, add to cart, issue bill → journal to FinSys. **No real lots, no stock deduction, returns not implemented, no promotions, no day close, no receipt print.**

## 3. Navigation
Sidebar **SALES & POS** › `Counter (New Bill)` · `Bills Today` · `Returns & Exchanges` · `Day Close (Z-Report)` · `Store Stock` · `Customer Lookup`.

## 4. Store POS dashboard KPIs (clickable; scoped to the user's store)
| ID | Tile | Click |
|---|---|---|
| S-01 | Sales Today (₹, bills, units) | Bills today |
| S-02 | Avg Bill Value / Units per Bill | Bills today sorted |
| S-03 | Returns & Exchanges Today | Returns register |
| S-04 | vs Today's Target (from 07) | Store scorecard |
| S-05 | Low Stock in Store | Store stock filtered reorder |
| S-06 | Active Promotions | Campaigns active at this store |

Charts: hourly sales (bar → bills in hour), sales by brand today (donut → bills filtered).

## 5. Counter workflow
1. Scan EAN / SKU (or search, or tap category tiles on touch).
2. System picks **oldest lot (FIFO)** at this store with stock.
3. **Two-MRP pop-up** (SL-04): if the store holds lots of the same article at different MRPs, show both lots (MRP, bill date, qty) — oldest pre-selected.
4. Customer: phone lookup → loyalty balance (10).
5. Promotions auto-applied (10); Core/Fashion cap enforced.
6. Tender: cash / card / UPI / split; print or SMS/WhatsApp receipt.
7. **Post** → stock movement (−lot), bill saved, loyalty earned.

### Returns (SL-02, SL-03)
Types: **Normal return · Exchange · Damaged return**. Must scan the original bill or EAN → system verifies the article, lot and MRP match the original sale (SL-03); damaged returns go to a `Damaged` stock bucket, not sellable stock.

### Day close
Z-report by tender; cash count variance; locks the day; posts the consolidated sales voucher (03 FinSys) and the daily store/brand profit snapshot (07, 08).

## 6. Excel
Exports: bills register, returns register, Z-report, store stock. No imports.

## 7. Connections
| Direction | With | What |
|---|---|---|
| ← | 03 VISPL FinSys | Items, EAN, MRP, lots per store (FIFO) |
| → | 03 VISPL FinSys | Stock movements (sale, return, damaged) |
| ← | 10 Campaigns | Active promotions, loyalty rules |
| → | 10 CRM | Customer purchase history, points |
| → | 03 VISPL FinSys | Day-close sales voucher incl. COGS at lot cost |
| → | 07 Store Ops | Daily sales vs target |
| → | 08 VM | Daily profit by brand × category × store (PSPD) |
| ← | 15 kapson.com | Click & Collect orders to hand over at counter |

## 8. Data model
`PosBills`, `PosBillLines` (SKU, LotId, Mrp, Price, Discount, Gst), `PosPayments`, `PosReturns` (OriginalBillLineId, Type, Reason), `PosDayClose`, `Customers`/`LoyaltyLedger` (10).

## 9. Acceptance
1. Store holds lot A (MRP 1,999, Aug) and lot B (MRP 2,299, Oct) → pop-up shows both, A default; bill reduces lot A.
2. Return without matching bill/lot is refused.
3. Day close posts one balanced journal; PSPD daily profit for that store updates.
