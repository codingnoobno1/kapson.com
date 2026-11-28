# 14 — Recommended Target Architecture Blueprint

## 1. High-Level Federated Modular Architecture

The recommended architecture combines **runtime host isolation (Option A)** with **versioned reusable .NET library packaging (Option C)** so that:
1. All **4 required Kapson interfaces** operate seamlessly (`kapson.com`, `/kapmanage`, HR Web Portal, and existing HR/Employee Mobile Apps).
2. **VISPL HRMS remains 100% sellable as a standalone multi-tenant product** for non-Kapson clients.
3. **VISPL FinSys** plugs into both Retail ERP and HRMS via clean, non-circular contracts.

```mermaid
flowchart TB
    subgraph Clients["Four User-Facing Interfaces"]
        WebShop["1. kapson.com\nStorefront + Brand Houses +\nNative Editorial Careers"]
        WebManage["2. /kapmanage (manage.kapson.com)\n16 Retail Portals + Enterprise Admin\n(Accounts, Roles, Tenants, Org Masters)"]
        WebHR["3. HR Web Portal (hr.kapson.com/hr)\nRecruitment, 8-Sec Employee Master,\nAttendance, Leave, Payroll, Loans"]
        MobHR["4. Existing MAUI Mobile Apps\nEmployeeApp (ESS) + Mobile (HR)\n(Unchanged /api/mobile/v1 & /hubs/hr)"]
    end

    subgraph Edge["Edge / Reverse Proxy (Optional Phase 4: Azure Front Door)"]
        AFD["Path Routing:\n/ , /careers* -> Kapson Host\n/onboarding* , /hr* , /api/mobile/v1* , /hubs/hr -> HRMS Host"]
    end

    subgraph SharedLibs["Versioned VISPL Shared Libraries (Option C — Zero Circular Deps)"]
        LibHRCon["Vispl.HRManagement.Contracts\n+ Public.Client"]
        LibAuth["Vispl.Platform.Auth.Contracts\n(Canonical Claims & §4.4 Policy)"]
        LibFin["Vispl.Finance.Integration.Contracts\n(JournalBatchEnvelope + Idempotency)"]
    end

    subgraph HostK["Host 1: Vispl_Kapson.Host (Retail Commerce + Enterprise Control Plane)"]
        KUI["Vispl_Kapson.UI + API + BM + DL"]
        KIdP["Vispl_Kapson.Identity\n(Zone A CustAuth + Zone B Enterprise IdP)"]
        KWrk["Vispl_Kapson.Worker\n(Outbox Dispatcher)"]
    end

    subgraph HostH["Host 2: Vispl.HRManagement.Host (Standalone-Capable HRMS)"]
        HUI["Vispl.HRManagement.UI (HR + Onboarding)\n+ Api (/api/public/v1, /api/mobile/v1, /hubs/hr)"]
        HCore["Vispl.HRManagement.BM + DL\n(Modular Core + AzureBlobMediaStorage)"]
        HId["Vispl.HRManagement.Identity\n(Standalone OR Federated OIDC + Candidate Auth)"]
        HWrk["Vispl.HRManagement.Worker\n(SQL-Locked Attendance/Movement + Outbox)"]
    end

    subgraph HostF["Host 3 (Future): VISPL FinSys Host"]
        Fin["GL, CoA, Vouchers, TCS, Budgets,\nPayroll & Loan Reconciliation"]
    end

    subgraph DBs["Physically Isolated SQL Databases + Blob Storage"]
        DBCust[("Zone A\nKapsonCustomerAuthDb\n+ KapsonStoreDb")]
        DBEnt[("Zone B\nKapsonEnterpriseAuthDb\n+ KapsonErpDb")]
        DBHR[("Zone B (HRMS)\nVisplHRManagement\n+ Private hr-media Blob")]
        DBFin[("Zone B (Future)\nVisplFinSysDb")]
    end

    WebShop --> Edge
    WebManage --> Edge
    WebHR --> Edge
    MobHR --> HostH

    Edge --> HostK
    Edge --> HostH

    HostK --> LibHRCon
    HostK --> LibAuth
    HostK --> LibFin
    HostH --> LibHRCon
    HostH --> LibAuth
    HostH --> LibFin
    HostF --> LibFin

    HostK -->|"BFF HTTPS (Cached)\n/api/public/v1/openings*"| HostH
    HostK -->|"Signed Org/Account Sync\n& OIDC SSO"| HostH
    HostH -->|"Outbox: Hire / Transfer / Exit"| HostK
    HostH -->|"Outbox: Payroll & Loan Journals"| HostF
    HostK -->|"Outbox: POS/GRN/TCS Journals"| HostF

    HostK --- DBCust
    HostK --- DBEnt
    HostH --- DBHR
    HostF --- DBFin
```

---

## 2. Explicit Ownership & Non-Negotiable Boundaries

1. **Database Ownership (Zero Cross-DB Direct Access):**
   - `Vispl_Kapson.Host` ONLY connects to `KapsonCustomerAuthDb`, `KapsonStoreDb`, `KapsonEnterpriseAuthDb`, and `KapsonErpDb`.
   - `Vispl.HRManagement.Host` ONLY connects to `VisplHRManagement` (plus its own Azure Blob container and Data Protection key ring).
   - `VISPL FinSys` ONLY connects to `VisplFinSysDb`.
2. **Identity Zone Isolation:**
   - **Customers** (`KapsonCustomerAuthDb`) — shopping & loyalty only.
   - **Candidates** (`VisplHRManagement` `Portal=Candidate`) — applications, offers, onboarding only.
   - **Enterprise Staff** (`KapsonEnterpriseAuthDb` canonical IdP → OIDC/sync to HRMS) — `/kapmanage`, `/hr`, and employee mobile apps, governed by §4.4 non-name IDs and instant termination revocation.
3. **Standalone VISPL Product Toggle:**
   - Setting `Auth:Mode=Standalone` and `Integration:KapsonEnabled=false` in `Vispl.HRManagement.Host` runs the complete standalone VISPL HRMS (with its own `/admin`, `/kapson_home`, and local Identity) for any external VISPL customer with **zero code changes**.
4. **Shared Mail Microservice Reuse:**
   - Both `Vispl.HRManagement.MailSender` (HTTP→SMTP relay) and `Vispl.HRManagement.MailReceiver` (staging/dev inbox) already have **0 project references** and can serve Kapson Storefront order emails, Kapmanage security alerts, HRMS candidate invites, and FinSys voucher notices as a single shared utility service.

---

## 3. Approval Gate Checklist (Before Any Code Implementation Begins)

This audit is strictly **read-only / planning-only** (created on branch `audit/hrms-kapson-integration` in `kapson.com`; zero source files, databases, mobile apps, or Azure resources modified).

Please review and confirm approval on the following decisions before Phase 0 implementation starts:

- [ ] **Architecture Selection:** Approve **Federated Modular Platform (Option A Runtime Isolation + Selective Option C Shared Libraries)** and reject Option B single-process monolith merge.
- [ ] **Phase 0 Proof of Concept:** Approve adding the ~15-line `GET /api/public/v1/openings?tenant=kapson` endpoint in `kapson_hrms` (on a dedicated feature branch) + wiring native `/careers`, `/careers/{slug}`, and `/careers/{slug}/apply` in `kapson.com`.
- [ ] **HRMS Permanent Domain:** Confirm target production/staging domain for `Vispl.HRManagement.Host` (e.g., `hr.kapson.com` or a dedicated Azure App Service under `rg-kapson-platform-dev`) to replace the ephemeral `trycloudflare.com` tunnel.
- [ ] **Canonical Store & CostCentre Codes:** Confirm that HRMS `LocationCode` for Kapson will align to Retail ERP `StoreCode` (`STR-CHD-01`, `STR-CHD-02`, `HQ-CHD-01`, `DC-LDH-01`) and that `PayrollLineEntity` will snapshot `LocationCode` and `CostCentreCode` for FinSys costing.
- [ ] **Admin Feature Boundary:** Confirm the split in `07_ADMIN_FEATURE_MIGRATION.md` (Accounts, Roles, Tenants, Org Masters, Audit → Kapmanage; Leave Policies, Holidays, Shifts, Company Policies, Job Authoring, HR Masters → HR Web Portal).
