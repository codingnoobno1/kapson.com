# 18 — Development Effort Estimation (Architecture Redesign & Extraction)

Estimates are in **working days (8h/day)** including engineering, unit/integration testing, Bicep/CI updates, and staging UAT — distinguishing **Model A (Monolith + HRMS)**, **Model B (Recommended Coarse-Grained 5 Services)**, and **Model C (Fine-Grained 15+ Services)**.

---

## 1. Phase-by-Phase Effort for Recommended Model B (Coarse-Grained Domain Services)

*Team profiles: **1 Dev** (full-stack senior), **3 Devs** (1 Architect/Backend + 1 Blazor/API + 1 Mobile/DevOps/QA, ~2.3× effective throughput), **5 Devs** (2 Backend + 1 Frontend/Blazor + 1 HRMS/Mobile + 1 DevOps/QA, ~3.4× effective throughput).*

| Phase | Scope Summary | 1 Developer | 3-Developer Team | 5-Developer Team |
|---|---|---:|---:|---:|
| **Phase 0: Careers PoC** | HRMS `GET /api/public/v1/openings` + native `kapson.com/careers/{slug}` & `/apply` BFF + `IAppCache` fallback | **4–6 d** (~1 wk) | **3–4 d** | **2–3 d** |
| **Phase 1: HRMS Hardening & Shared Contracts** | Dedicated `hr.kapson.com` App Service, `AzureBlobMediaStorage`, SQL `sp_getapplock` workers, `Composition` cleanup, `PayrollLines` snapshot migration, MAUI URL cutover, `vispl-platform-shared` NuGets | **14–19 d** (~3–4 wks) | **7–10 d** (~1.5–2 wks) | **5–7 d** (~1–1.5 wks) |
| **Phase 2: Commerce / RetailCore Split + Gateway** | EF Core migrations cutover for `Vispl_Kapson`, SQL `inv.StockReservations`, split `Commerce.Host` (Static SSR + islands) vs `RetailCore.Host`, `Vispl.Gateway.Host` (YARP), Outbox catalog projection | **18–25 d** (~4–5 wks) | **9–13 d** (~2–2.5 wks) | **6–9 d** (~1.5–2 wks) |
| **Phase 3: Enterprise Identity (OIDC SSO) & Sync** | Extract `Vispl.Identity.Host` (OpenIddict RS256 JWKS), `EmployeeNumber` link, Kapmanage→HRMS org/account/`HrPortalEnabled` sync, HRMS→Identity Hire/Transfer/Exit revocation | **16–22 d** (~3.5–4.5 wks) | **8–11 d** (~2 wks) | **6–8 d** (~1.5 wks) |
| **Phase 4: Consistency, Service Bus & Offline POS Edge** | Production FIFO lot/Dual-MRP/IST/GRN tolerance hardening, Store Offline POS Edge sync service, Azure Service Bus upgrade, OpenTelemetry + k6 load & failover testing | **22–30 d** (~4.5–6 wks) | **11–15 d** (~2.5–3 wks) | **8–11 d** (~2 wks) |
| **Phase 5: FinSys Integration Adapters** *(FinSys core build estimated separately!)* | Wire `RetailCore` & `HRMS` Outbox publishers to `Vispl.Finance.Integration.Contracts` + idempotency & reconciliation test harness | **8–12 d** (~2 wks) | **4–6 d** (~1 wk) | **3–5 d** (~1 wk) |
| **TOTAL — Architecture Redesign & Integration (Phases 0–5)** | Complete 5-Service Coarse-Grained Platform Ready for 100–500 Stores | **82–114 days** *(~16–23 wks)* | **42–59 days** *(~8.5–12 wks)* | **30–43 days** *(~6–8.5 wks)* |

---

## 2. Deployment Model Effort Comparison (Architectural Foundation Only)

| Deployment Model | 1 Developer | 3-Developer Team | 5-Developer Team | Ongoing Monthly Maintenance |
|---|---:|---:|---:|---|
| **Model A — Modular Monolith + Independent HRMS** *(Phases 0, 1, partial 3)* | 35–50 days (~7–10 wks) | 20–28 days (~4–5.5 wks) | 15–21 days (~3–4 wks) | Low (1–2 devs) |
| **Model B — Coarse-Grained 5 Services *(Recommended)*** *(Phases 0–5)* | **82–114 days (~16–23 wks)** | **42–59 days (~8.5–12 wks)** | **30–43 days (~6–8.5 wks)** | **Balanced (2–4 devs)** |
| **Model C — Fine-Grained 15+ Microservices + AKS** | 190–260+ days *(Not viable for 1 dev)* | 95–135 days (~19–27 wks) | 65–95 days (~13–19 wks) | High (8+ devs + 2 SREs) |

---

## 3. Scope Exclusions, Assumptions & Critical Path Risks
- **Excluded from Totals Above:** Full greenfield implementation of **VISPL FinSys** internal accounting screens/statutory GST filing (estimated separately as an independent product track), full Phase-2 ERP discovery modules (`Quotation Management`, AI Computer Vision CCTV hardware integration), and custom brand-specific ERP data migration from Kapsons' legacy system.
- **Key Schedule Risks:**
  1. Unresolved **Scope Document Open Points §13** (especially **Open Point #1: SKU behaviour on MRP change**, **#2: Replenishment window**, **#4: 45-day IST rule interaction**) can cause rework in Phase 4 if not confirmed before FIFO schema freeze.
  2. Delay in provisioning a permanent DNS domain (`hr.kapson.com`, `kapson.com`) delays Phase 1 mobile APK cutover and Phase 3 OIDC callback URLs.
  3. Delay in acquiring production `SYNCFUSION_LICENSE_KEY` leaves trial watermarks on HRMS Excel exports and EmployeeApp charts.
