# 11 — Vendor / B2B Brand Portal

> Scope Doc §2.2 #11 (sales data & chart dashboard, ranking report with automatic e-mails, links & notifications, PO/SO exchange), PL-04, RP-06, PR-04..06, §7.3 (brand informed of IST/supplier orders; recipients per category).
> Visual reference: VISPL login *"Sign in to Vendor / B2B Portal"* (`012422`), Administration › Vendor / B2B Portal.

---

## 1. Purpose & users
A self-service portal for each brand to see its own POs, send its SO, see how its products sell across KAPSONS stores, and receive ranking reports — replacing e-mail/FTP back-and-forth.

**Users:** External brand accounts (row-level isolated to their brand), KAPSONS buyers (admin view).

## 2. What exists today
`/kapmanage/vendor`: list of POs filtered by allowed brand. No SO upload, no sell-through, no ranking, no notifications.

## 3. Navigation (brand user)
**Entry (ref `012422`):** from the KAPSONS / VISPL FinSys login → *"Vendor or B2B partner?"* → **Sign in to Vendor / B2B Portal** · **Register as a new vendor** · **Track application**. New vendor registrations are approved by KAPSONS buyers (FinSys › Administration › Vendor / B2B Portal) before an account is issued.

`Dashboard` · `My Purchase Orders` · `Upload Sales Order` · `Deliveries & GRN Status` · `Sell-through` · `Stock at KAPSONS` · `Ranking Reports` · `Contacts & Notifications` · `My Company Profile`.

## 4. Brand dashboard KPIs (clickable, own brand only)
| ID | Tile | Click |
|---|---|---|
| B-01 | Open POs (units, value) | PO list |
| B-02 | POs awaiting your SO | PO list filtered |
| B-03 | Received this season (units) | GRN status |
| B-04 | Sell-through % (season) | Sell-through by style |
| B-05 | Stock at KAPSONS (units) | Stock by store |
| B-06 | Rank in category | Ranking report |

Charts: weekly units sold (trend → week), sell-through by style (bar → style), stock vs sales by store (grouped bar → store).

## 5. Screens
- **My POs:** download PO (Excel/PDF), acknowledge.
- **Upload SO:** Excel/CSV template or form → SO lines with basic rate & MRP (PR-04..06); differences vs PO shown before submit. FTP/e-mail parser feeds the same record.
- **Deliveries:** GRN posted / blocked (with reason: tolerance, rate, MRP).
- **Sell-through & stock:** by style, colour, size, store (brand data only).
- **Ranking:** brand vs category peers (anonymised peers), weekly.
- **Contacts:** brand defines category contacts (denim / shirts / t-shirts …) who receive which notifications (§7.3).

## 6. Excel
Exports: POs, deliveries, sell-through, stock, ranking. Import: **SO upload**. Scheduled: **weekly ranking + sell-through `.xlsx` e-mailed to category contacts** (RP-06).

## 7. Connections
↔ 04 (PO out, SO in), ← 03 FinSys (GRN / Purchase Inward status), ← 06/15 sales, ← 03 FinSys stock & IST notices (§7.3 "information only"), ← 03 FinSys AP payment status (optional).

## 8. Data model
`BrandContacts` (BrandCode, Category, Email, NotificationTypes), `BrandSalesOrders` (04), `VendorNotifications`. Brand accounts already exist (`AccountPortal.Vendor` with `AllowedBrandCodes`).

## 9. Acceptance
1. A Levi's user never sees Tommy data in any list, chart, or export.
2. Uploading an SO with a different MRP shows the difference and updates the PO for GRN matching.
3. Weekly ranking e-mail arrives for the denim contact only.
