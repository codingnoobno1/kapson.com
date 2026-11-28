# 02 — Retail Scope-to-Service Mapping

Complete traceability from every module and functional area in `Kapsons_Retail_ERP_Scope_Document.docx` (v0.1, 25 Nov 2026) and all 16 `/kapmanage` portals to the **recommended coarse-grained microservice topology**.

---

## 1. Phase 1 Modules (11 Modules — Scope Doc §2.2)

| # | Scope Module | Key Requirement IDs & Business Rules | Current Implementation State | Recommended Owning Service |
|---|---|---|---|---|
| 1 | **Procurement, Merchandise & Inventory Management** | `PM-01..08`, `PR-01..10`, `AU-01..05`, `PL-01..03`: Brand grading, store-wise order lists + MOQ, PO→SO exchange via FTP/e-mail, ±10–15% tolerance, brand size/colour mapping, gate-pass GRN, PI rate/MRP match, **bill-wise unique Lot code**, **FIFO ageing**, own-brand Auto EAN/SKU without PO. | `[PHASE-1 SLICE]` in `Vispl_Kapson.DL/Enterprise/ErpDbContext.cs` (`proc.PurchaseOrders`, `proc.BrandBills`) + `Vispl_Kapson.VO/RetailDomainModels.cs` | **Retail Core & Store Ops Service** (`Vispl_Kapson.RetailCore.Host`) |
| 2 | **Supply Chain Management** | §2.2 & §4.4: Inbound flow from brands to warehouses & stores; grouping of warehouses & stores together. | `[PHASE-1 SLICE]` in `/kapmanage/scm` | **Retail Core & Store Ops Service** *(extractable to Logistics/WMS service at 100+ stores)* |
| 3 | **Payroll (and HR)** | §2.2 & §5: Full HR, Employee Master, Attendance, Leave, Shifts, Loans/Advances, Payroll runs & bank batches. | **`[VERIFIED PRODUCTION]`** in `Vispl.HRManagement` (`HrPayrollGenerate`, `HrLoans`, 35 EF migrations) + bridge at `/kapmanage/hr` | **VISPL HRMS Service** (`Vispl.HRManagement.Host` — Independent Domain Service #1) |
| 4 | **Accounts & Finance** | §2.2 & §6.3: General Ledger, Chart of Accounts, Vouchers, **Automatic TCS (0.1%)** on brand purchase bills, Payroll/Loan accounting, reconciliation. | `[PHASE-1 SLICE]` in `Vispl_Kapson.VO` (`BrandPurchaseBillVO` TCS calc) & `/kapmanage/finance`; full FinSys upcoming `[PROPOSED]` | **VISPL FinSys Service** (`Vispl.FinSys.Host` — Upcoming Independent Domain Service) |
| 5 | **Point of Sale (POS)** | `SL-01..04`: Retail sale, normal return, exchange, damaged return with item verification; **FIFO selling**; **Dual-MRP pop-up** when two MRPs exist for same article. | `[PHASE-1 SLICE]` interactive POS + Dual-MRP modal in `PortalWorkspace.razor` (`/kapmanage/pos`) | **Retail Core & Store Ops Service** + **Store Offline POS Edge Agent** `[PROPOSED]` |
| 6 | **CRM – Loyalty Management** | §2.2: Customer profiles, loyalty tiers & points earned/redeemed across `kapson.com` and Store POS. | `[PHASE-1 SLICE]` `CustomerUser` (`LoyaltyTier`, `LoyaltyPoints`) in `KapsonCustomerAuthDb` + `/kapmanage/marketing` | **Commerce & Customer Service** *(Customer Profile & Loyalty)* integrated with POS |
| 7 | **Discount / Promotion / Scheme Campaign Management** | `PM-04`: Core vs. Fashion classification (Core evergreen ≤15%, Fashion seasonal ≤45%), festival campaigns, schemes. | `[PHASE-1 SLICE]` `DiscountRuleCheckVO` + `mkt.CampaignSchemes` (`/kapmanage/marketing`) | **Retail Core & Store Ops Service** *(Pricing & Promotion Engine — co-located with POS & Catalog)* |
| 8 | **Stock Replenishment** | `RP-01..07`, `AU-06..07`: Min/Max stock per SKU+Store, fresh-period auto replenishment PO (no approval step), 10–15 day window → IST fallback, **45-day location IST eligibility screener**, control **only with KAPSONS**. | `[PHASE-1 SLICE]` `ReplenishmentDecisionVO` + `ops.ReplenishmentRules` (`/kapmanage/ops`) | **Retail Core & Store Ops Service** *(Worker job inside Retail Core)* |
| 9 | **Mobile Reporting** | §2.2 & §10: KPI updates, daily/weekly/yearly targets, push & pull alerts for Store Ops, VM, Projects, Directors. | `[PHASE-1 SLICE]` `/kapmanage/ops` & `/kapmanage/director`; mobile app `[PROPOSED]` | **Retail Core API** + **Reporting Read Model** |
| 10 | **Mobile and Touch POS** | §2.2 & §3.2: Store selling and billing on mobile & touch devices. | `[PHASE-1 SLICE]` responsive Touch POS UI (`/kapmanage/pos`) | **Retail Core & Store Ops Service** (same POS APIs) |
| 11 | **Vendor / B2B Portal** | `PL-04`, `PR-05`, `RP-06`: Brand-scoped (`AllowedBrandCodes`) sales dashboards, ranking reports, automated category-contact emails, PO/SO FTP & e-mail exchange. | `[PHASE-1 SLICE]` row-level brand-scoped `/kapmanage/vendor` (`KPS-VND-0401`) | **Retail Core & Store Ops Service** *(B2B Portal + FTP/Email Ingestion Worker)* |

---

## 2. Phase 2 Modules (6 Modules — Scope Doc §2.3)

| # | Scope Module | Scope Notes | Current State | Recommended Owning Service |
|---|---|---|---|---|
| 12 | **Order Processing** | Omnichannel B2C/B2B order routing, split fulfillment, click-and-collect & dark-store dispatch. | `[PHASE-1 SLICE]` `store.StoreOrders` + `/kapmanage/scm` | **Commerce Service** (Order Capture) → **Retail Core** (Allocation & Fulfillment) |
| 13 | **Logistic and Warehouse Management (WMS)** | Full DC bin/putaway/picking/dispatch beyond Phase-1 warehouse grouping. | `[PHASE-1 SLICE]` `/kapmanage/scm` | **Retail Core** initially → **Extractable Supply Chain / WMS Service** at 100+ stores |
| 14 | **Budgets Management** | Store/brand/department budgets linked to forecasting & buying plans. | `[PHASE-1 SLICE]` `fin.StoreBudgets` (`/kapmanage/finance`) | **VISPL FinSys Service** *(read-synced to Retail Core buying plans)* |
| 15 | **Automatic Purchase Order System** | `AU-01..07`: Automated PO generation from week cover & fit-wise forecast (boundary with Module #8 to confirm). | `[PHASE-1 SLICE]` `ReplenishmentDecisionVO` + `/kapmanage/scm` | **Retail Core & Store Ops Service** |
| 16 | **Quotation Management** | Supplier quotations for consumables, assets, and private-label fabric/trims. | `[PROPOSED]` | **Retail Core & Store Ops Service** *(Procurement sub-domain)* |
| 17 | **Production Planning** | `AU-03`, `AU-05`: In-house own-brand manufacturing (Kap Men, KapKids), Auto EAN/SKU generation, manufacturer direct billing without PO. | `[PHASE-1 SLICE]` `prod.ProductionBatches` (`/kapmanage/scm`) | **Retail Core & Store Ops Service** |

---

## 3. Additional Functional Areas (12 Areas — Scope Doc §2.4 & §5)

| Functional Area | Scope Requirements | Portal Route | Recommended Owning Service |
|---|---|---|---|
| **Visual Merchandising (VM)** | `VM-01..06`: Automated PSPD (`DailyProfit / FloorSqFt`), store layouts, mannequin approvals (replacing WhatsApp), AI window comparison. | `/kapmanage/vm` | **Retail Core & Store Ops** *(media in Azure Blob)* |
| **Asset Management & Admin** | Fixed assets (ACs, POS terminals, PCs) & preventive maintenance in a separate portal. | `/kapmanage/assets` | **Retail Core & Store Ops** *(Fixed Asset sub-module; depreciates to FinSys)* |
| **Marketing** | Festival campaigns, promo schemes (`Core ≤15%` / `Fashion ≤45%`). | `/kapmanage/marketing` | **Retail Core** *(Pricing rules)* + **Commerce** *(customer banners/emails)* |
| **Projects & Business Development (BD)** | §5.1: 3-stage store opening lifecycle (`BD Research → Projects 12-week checkpoints → Operations handover`) with AI location scoring & photo approvals. | `/kapmanage/projects` | **Retail Core & Store Ops** *(Store Lifecycle sub-module)* |
| **Operations** | KPI tracking, targets, auto-replenishment control, AI flaw alerts. | `/kapmanage/ops` | **Retail Core & Store Ops** |
| **Online (`KAPSONS.com` & KAPSONS NOW)** | Dynamic multi-brand storefronts, Store Nearby selector, Click & Collect, **native Careers**, Director analytics, future 30-min dark-store delivery. | `/`, `/b/{slug}`, `/careers`, `/kapmanage/director` | **Commerce & Storefront Service** (`Vispl_Kapson.Commerce.Host`) |
| **KAPSONS Mobile Apps** | Store managers, ops, Director reporting; separate from existing HR/Employee MAUI apps. | REST `/api/retail/v1/*` & `/api/store/v1/*` | **API Gateway → Retail Core / Commerce** *(HR apps stay on HRMS)* |
| **IT & Security** | Footfall/AI vision alerts, customer positioning, **Agent-based Department Request Router** (§5). | `/kapmanage/security` | **Retail Core & Store Ops** *(Security/IT sub-module)* |
| **CS + Filing & Quality (QC)** | §4.4 & §5: Company Secretarial statutory calendar + garment QC inspection logs. | `/kapmanage/compliance` | **Retail Core & Store Ops** *(Governance & QC sub-module)* |
| **Enterprise Identity & RBAC Control** | §4.4 Non-name usernames (`KPS-*`), strict 16-portal RBAC, tenant channel gates, audit trail. | `/kapmanage/admin/*` | **Enterprise Identity & Access Service** (`Vispl.Identity.Host`) |
| **Notifications & Media** | Automated category-wise brand emails, alerts, candidate invites, product/VM/HR documents. | Cross-cutting | **Shared Mail Relay (`MailSender`) + Azure Blob Storage** *(NOT a bloated microservice on Day 1)* |
