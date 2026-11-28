# 04 — Recommended Microservice Architecture (Coarse-Grained Domain Model)

Based on code evidence from `Vispl_Kapson` and `Vispl.HRManagement`, the Kapsons Retail ERP Scope Document, and VISPL's multi-product strategy (Retail ERP + HRMS + FinSys), the recommended target architecture is **Model B: 5 Coarse-Grained Domain Services + Lightweight Edge Gateway + Shared Mail Utility** — reached incrementally from today's 2-host baseline.

---

## 1. Recommended Target Topology (5 Domain Services + Edge Gateway)

```mermaid
flowchart TB
    subgraph Channels["User & Device Channels"]
        Shoppers["kapson.com Shoppers\n& Job Applicants"]
        StaffWeb["Kapmanage (16 Portals)\n& HR Web Portal"]
        StorePOS["Store Touch POS\n(+ Offline Store Edge)"]
        MobileHR["Existing MAUI Apps\n(HR App + Employee App)"]
        Vendors["Brand Partners\n(Vendor Portal + FTP/Email)"]
    end

    subgraph Edge["Edge Layer — YARP API Gateway / Azure Front Door"]
        GW["Vispl.Gateway (YARP)\nTLS · Correlation ID · Rate Limits · Path Routing"]
    end

    subgraph Services["5 Coarse-Grained Domain Services (+ Shared Mail Relay)"]
        S1["1. Enterprise Identity & Access\nVispl.Identity.Host\n(Zone B IdP · OIDC SSO · RBAC · Org Masters)"]
        S2["2. Commerce & Customer Storefront\nVispl_Kapson.Commerce.Host\n(Zone A · kapson.com · Brands · Cart · Loyalty · Careers BFF)"]
        S3["3. Retail Core & Store Operations\nVispl_Kapson.RetailCore.Host + Worker\n(Zone B · Catalog/FIFO/POS/Pricing/Proc/WMS/IST/VM/Projects/Assets)"]
        S4["4. VISPL HRMS & Recruitment\nVispl.HRManagement.Host + Worker\n(Zone B · HR Web · Recruitment · Onboarding · Payroll · MAUI API)"]
        S5["5. VISPL FinSys (Upcoming)\nVispl.FinSys.Host\n(Zone B · GL · CoA · Vouchers · TCS · Store Budgets · Recon)"]
        Mail["Shared Mail Relay\nVispl.MailSender\n(Existing 0-Ref Utility)"]
    end

    subgraph Data["Physically Isolated Data Stores (Strict 1-Owner-Per-DB)"]
        DB1[("KapsonEnterpriseAuthDb")]
        DB2A[("KapsonCustomerAuthDb")]
        DB2B[("KapsonStoreDb")]
        DB3[("KapsonErpDb\n(+ Read Replica @ Scale)")]
        DB4[("VisplHRManagement\n+ Private hr-media Blob")]
        DB5[("VisplFinSysDb")]
    end

    Shoppers --> GW
    StaffWeb --> GW
    StorePOS --> GW
    Vendors --> GW
    MobileHR -->|"Direct or via Gateway\n/api/mobile/v1/* & /hubs/hr"| S4

    GW --> S1
    GW --> S2
    GW --> S3
    GW --> S4
    GW --> S5

    S1 --- DB1
    S2 --- DB2A
    S2 --- DB2B
    S3 --- DB3
    S4 --- DB4
    S5 --- DB5

    S2 -.->|"Sync HTTPS (Cached)\n/api/public/v1/openings*"| S4
    S2 -->|"Sync Reserve/Checkout\nHTTP + Idempotency Key"| S3
    S3 -.->|"Async Outbox\nCatalog/Stock Projections"| S2
    S3 -.->|"Async Outbox\nPOS/GRN/TCS Journals"| S5
    S4 -.->|"Async Outbox\nPayroll/Loan Journals"| S5
    S4 -.->|"Async Outbox\nHire/Transfer/Exit"| S1
    S1 -.->|"Signed Org/Tenant/User Sync"| S4
    S1 -.->|"Signed Org/Tenant Sync"| S3
    S2 -.-> Mail
    S3 -.-> Mail
    S4 -.-> Mail
    S5 -.-> Mail
```

---

## 2. Responsibility Contract of Each Service

| Service | Primary Host | Owned Database(s) | Core Capabilities | Standalone VISPL Product? |
|---|---|---|---|---|
| **0. Edge Gateway** | `Vispl.Gateway.Host` *(YARP)* / Azure Front Door | *(Stateless)* | Single domain (`kapson.com`, `manage.kapson.com`, `hr.kapson.com`), TLS termination, `X-Correlation-Id` injection, rate limiting, path routing (`/careers*`, `/onboarding*`, `/kapmanage*`, `/hr*`, `/api/*`). | Reusable platform gateway |
| **1. Enterprise Identity & Access** | `Vispl.Identity.Host` *(Phase 2 extraction from Kapson Host)* | `KapsonEnterpriseAuthDb` | Central Enterprise OIDC/SSO IdP, §4.4 non-name User IDs, 16-portal RBAC policies, Tenant Channel Switches, Platform Audit aggregator, **Enterprise Org Master SoR** (`Company`, `Store`, `Department`, `CostCentre`). | Reusable VISPL Platform IAM |
| **2. Commerce & Customer Storefront** | `Vispl_Kapson.Commerce.Host` *(Zone A)* | `KapsonCustomerAuthDb`, `KapsonStoreDb` | `kapson.com` editorial UI, dynamic Brand Houses (`Kap Men`, `KapKids`, `Tommy Hilfiger`, `Puma`, etc.), Store Locator & KAPSONS NOW dark-store discovery, Customer Auth/Loyalty/Wishlist, Shopping Bag/Checkout, **Native Careers BFF** over HRMS `/api/public/v1/*`. | Kapson B2C Commerce |
| **3. Retail Core & Store Operations** | `Vispl_Kapson.RetailCore.Host` + `RetailCore.Worker` *(Zone B)* | `KapsonErpDb` *(internal module schemas)* | **ACID Retail Engine:** SKU/Brand/Size/Colour Masters, PO/SO (FTP+Email), GRN/PI with ±10–15% tolerance, Bill-wise **FIFO Lots & Dual-MRP**, **Touch POS** (Sale/Return/Exchange/Damaged + Offline Edge sync), Promotions (`Core ≤15%` / `Fashion ≤45%`), Stock Replenishment & 45-Day IST, Own-Brand Production (Auto EAN/SKU without PO), Vendor B2B, VM/PSPD, BD→Projects, Fixed Assets, Security/IT Router, CS/QC. | Reusable VISPL Retail ERP |
| **4. VISPL HRMS & Recruitment** | `Vispl.HRManagement.Host` + `HRManagement.Worker` *(Zone B)* | `VisplHRManagement` + Private Azure Blob `hr-documents` | Full HR Web Portal (26 pages), 8-section Employee Master, Recruitment/ATS, Candidate Activation & Onboarding (`/onboarding`, `Portal=Candidate`), Attendance/Leave/Shifts/Movements/On-Duty, Payroll Runs & Bank Batches, Loans/Advances, **100% preserved MAUI HR & Employee Mobile APIs (`/api/mobile/v1/*`, `/hubs/hr`)**. | **Yes — 100% standalone multi-tenant product** |
| **5. VISPL FinSys** | `Vispl.FinSys.Host` *(Upcoming)* | `VisplFinSysDb` | Chart of Accounts, General Ledger, Automated Vouchers, Auto TCS (0.1%) & GST compliance, Store & Department Budgets, Inventory Valuation Journals, Payroll Liability & Loan Sub-Ledger Reconciliation, Financial Year Closing. | **Yes — 100% standalone multi-tenant product** |

---

## 3. Why 5 Coarse-Grained Services Beats Both Monolith and 15 Fine-Grained Services

| Architectural Question | Why This Topology Wins |
|---|---|
| **Can `kapson.com` survive a 20× Diwali flash sale without slowing store POS?** | **Yes:** `Commerce.Host` scales horizontally (App Service / Container Apps + Redis) independently of `RetailCore.Host`, serving catalog reads from `KapsonStoreDb` + cache. |
| **Can Store POS bill at 500 stores if HRMS is down for a payroll upgrade?** | **Yes:** `RetailCore.Host` has zero runtime dependency on `Vispl.HRManagement.Host`. |
| **Can a POS sale + Dual-MRP FIFO deduction + Return verification stay strictly ACID?** | **Yes:** POS, FIFO Inventory, Pricing/Promotions, and Returns share `KapsonErpDb` inside `RetailCore.Host` — zero distributed 2PC! |
| **Can VISPL still sell HRMS and FinSys independently to non-Kapson companies?** | **Yes:** Neither `Vispl.HRManagement` nor `Vispl.FinSys` references any `Vispl_Kapson.*` project; both integrate solely via zero-dependency shared contract packages and feature-flagged OIDC/Outbox adapters. |
| **Are all 446 files of HRMS and 79 files of `Vispl_Kapson` preserved?** | **Yes:** Zero rewrite — existing N-tier layers are modularized and extracted incrementally (see Doc `17`). |
