# 13 — Technology Evaluation, Infrastructure & Azure Cost Analysis (10 to 500 Stores)

## 1. Honest Technology Evaluation Matrix (Zero Resume-Driven Overengineering)

| Technology | Purpose in Kapson | Necessity Now (10–25 Stores) | Monthly Cost Impact (Azure Central India) | Operational Complexity | Adoption Threshold (When to Turn On) |
|---|---|---|---|---|---|
| **Docker & Docker Compose** | Reproducible container builds (`infra/docker/Dockerfile.host` exists) & local multi-service dev (`Identity` + `Commerce` + `RetailCore` + `HRMS` + `Gateway`) | **Recommended (Dev/CI)** | \$0 (local) + ~\$5/mo ACR Basic | Low | **Adopt immediately** for local dev parity & CI builds. |
| **Azure App Service (Linux)** | Managed PaaS web/API hosting (already live: `app-kapson-dev-um4u7q` B1) with slots, Managed Identity, HTTPS, Auto-scale | **YES — Primary Host (10–100 Stores)** | B1 ~\$13/mo · P1v3 ~\$85–\$115/mo per plan | Very Low | **Active today** — cheapest & simplest PaaS up to ~100 stores. |
| **Azure Container Apps (ACA)** | Serverless/managed container microservices with KEDA HTTP/queue autoscaling, internal VNet DNS, zero K8s control-plane ops | **Optional now · Ideal at 50–500 Stores** | Pay-per-vCPU-second (~+\$20–\$150/mo vs App Service) | Low-Medium | **Adopt at Phase 2–3 (50+ stores)** when running 5+ separate microservices + bursty workers! |
| **Kubernetes (AKS)** | Full container orchestrator (`infra/azure/modules/scale-aks.bicep` & Helm charts already prepped) | **NO — Defer** | Minimum ~\$220–\$450/mo (2–3 system/user nodes + LB + ACR) | **High** (upgrades, CNI, ingress, RBAC, cert-manager) | **Only at 300–500+ stores** OR >15 services OR dedicated DevOps team (2+ SREs). Prefer **Azure Container Apps** below that! |
| **Azure SQL Database** | ACID relational store (already live: 4 Basic DBs) | **YES — Mandatory Core** | Basic ~\$5/DB · S1 ~\$30/DB · Elastic Pool / Gen Purpose ~\$180–\$800/mo | Very Low | **Active today** — scale from Basic → Standard/Elastic Pool → General Purpose + Read Replica. |
| **Azure Blob Storage** | Product images, VM/Project photos, **HRMS private résumés/docs** (replaces `LocalMediaStorage`!), backups (`stkapsondevum4u7q` live) | **YES — Mandatory Now** | ~\$2–\$25/mo | Very Low | **Adopt immediately** for HRMS `IMediaStorage` before 2nd instance! |
| **YARP API Gateway** | .NET-native reverse proxy (`Vispl.Gateway.Host`) unifying `kapson.com`, `/kapmanage`, `/onboarding`, `/api/*` | **YES — Phase 2** | \$0 software (runs on shared App Service / ACA ~\$13–\$40/mo) | Low | **Adopt as soon as Commerce & RetailCore split** into separate hosts. |
| **Redis (Azure Cache for Redis)** | Distributed `IAppCache`, multi-instance Blazor/session cache, flash-sale stock-hold pre-filter (`scale-redis.bicep` ready) | **NO on 1 instance · YES at 2+ Commerce instances** | Basic C0 ~\$16/mo · Standard C1 ~\$105/mo | Low | **Turn on when Commerce scales ≥ 2 instances** (or >100 concurrent flash-sale checkouts/min). |
| **Azure Service Bus** | Managed enterprise pub/sub topics, DLQ, ordered sessions for Outbox → FinSys / HRMS / Identity / Analytics | **NO at Phase 0 · YES when FinSys joins (3+ services)** | Standard ~\$10/mo (+ \$0.05/million ops) | Very Low | **Adopt at Phase 2–3** once 3+ services exchange events (replaces raw HTTP Outbox webhooks). |
| **RabbitMQ** | Self-managed AMQP broker | **NO** | VM/Container hosting + ops time (>\$60/mo) | Medium-High | **Skip** — Azure Service Bus is cheaper & fully managed on Azure. |
| **Apache Kafka** | High-throughput partitioned event streaming | **NO** | Event Hubs Standard ~\$25+/mo or Managed Kafka \$400+/mo | **Very High** | **Skip for ERP/HRMS/FinSys.** Consider Azure Event Hubs **only** if AI CCTV footfall cameras emit >1,000 events/sec at 200+ stores. |
| **OpenTelemetry** | Vendor-neutral distributed tracing (`TraceId`), metrics & logs exported to existing Azure Application Insights | **YES — Phase 1** | \$0 OSS SDK (Log Analytics ingestion ~\$5–\$40/mo) | Very Low | **Adopt immediately** before splitting services so cross-service bugs stay traceable! |

---

## 2. Explicit Workload Benchmarks (Store Count ≠ Workload Alone!)

To ground cost and scaling rigorously, each store tier maps to explicit transaction assumptions:

| Tier | Stores (+ Dark Stores) | Staff / HRMS Users | Avg POS Bills / Day | Peak POS Bills / Min (Weekend/Festival) | Online `kapson.com` Peak Req / Sec | Monthly Payroll Lines | Monthly Accounting Journals |
|---|---:|---:|---:|---:|---:|---:|---:|
| **Tier S — 10 Stores** | 10 (+1 DS) | ~250 | 800 | 15/min | 10–30 req/s | 250 | ~1,200 |
| **Tier M — 50 Stores** | 50 (+5 DS) | ~1,200 | 4,500 | 80/min | 50–150 req/s | 1,200 | ~6,000 |
| **Tier L — 100 Stores** | 100 (+10 DS) | ~2,500 | 10,000 | 200/min | 150–400 req/s | 2,500 | ~14,000 |
| **Tier XL — 500 Stores** | 500 (+40 DS) | ~12,000 | 55,000 | 1,100/min | 800–2,000 req/s | 12,000 | ~70,000 |

---

## 3. Comparison of Three Deployment Models (A vs. B vs. C)

### Model Definitions
- **Model A — Modular Monolith + Independent HRMS:** 2 hosts (`Vispl_Kapson.Host` serving Storefront + Kapmanage + RetailCore + Identity, plus `Vispl.HRManagement.Host`), adding `Vispl.FinSys.Host` later (3 hosts total).
- **Model B — Coarse-Grained Domain Microservices *(Recommended Target)*:** 5 domain hosts (`Gateway`, `Identity`, `Commerce`, `RetailCore + Worker`, `HRMS + Worker`, `FinSys`) + `MailSender`.
- **Model C — Fine-Grained Microservices (15+ Services):** Separate deployed host & DB for every candidate domain (POS, Inventory, Procurement, Pricing, Replenishment, Catalog, Loyalty, VM, Projects, Assets, Vendor, Reporting, HRMS, FinSys, Identity, Notifications).

### 3.1 Estimated Monthly Azure Production Costs (Central India, USD/month, Illustrative Pay-As-You-Go)

| Store Tier | Model A: Modular Monolith + HRMS | Model B: Coarse-Grained (Recommended) | Model C: Fine-Grained (15+ Services on AKS) |
|---|---:|---:|---:|
| **Dev / Pilot (Current)** | **\$45 – \$70 / mo** *(2× App Service B1 + 5 Basic SQL DBs + Storage + KV)* | **\$75 – \$115 / mo** *(Shared B2/ACA + 5–6 Basic SQL DBs)* | \$350 – \$550 / mo *(AKS floor + 15 DBs)* |
| **10 Stores (Prod)** | **\$180 – \$260 / mo** *(2× P0v3/S1 + S1 SQL DBs + Blob + App Insights)* | **\$260 – \$380 / mo** *(2 App Plans / ACA + Elastic Pool 50–100 eDTU + Service Bus Std + Redis C0)* | \$750 – \$1,100 / mo *(AKS + 15 DB Elastic Pool + Redis + Bus)* |
| **50 Stores (Prod)** | **\$420 – \$600 / mo** *(2× P1v3 scaled + S2/S3 SQL + Redis C1)* | **\$550 – \$820 / mo** *(ACA / 3× P1v3 + 200 eDTU Pool + Redis C1 + Front Door + Service Bus)* | \$1,400 – \$2,100 / mo |
| **100 Stores (Prod)** | **\$850 – \$1,200 / mo** *(Starts hitting Storefront/POS blast-radius & circuit contention)* | **\$1,050 – \$1,550 / mo** *(ACA auto-scale + GP 4-vCore SQL + Read Replica + Redis C1/C2 + Azure SignalR + Front Door)* | \$2,400 – \$3,600 / mo |
| **500 Stores (Prod)** | **Not Recommended** *(Single POS+Storefront+ERP blast radius & deployment lock)* | **\$2,800 – \$4,400 / mo** *(ACA/AKS + Zone-Redundant GP/BC SQL + Read Replicas + Redis P1 + Front Door WAF + Service Bus Prem + Blob GRS)* | \$5,500 – \$8,500+ / mo *(Heavy DevOps team overhead)* |

### 3.2 Operational & Architectural Comparison

| Dimension | Model A (Monolith + HRMS) | Model B (Coarse-Grained — Recommended) | Model C (Fine-Grained 15+) |
|---|---|---|---|
| **Min Infrastructure** | 2 App Services, 1 SQL Server (5 DBs), Storage, Key Vault | App Service / ACA (5–6 apps), 1 SQL Elastic Pool (6 DBs), Blob, Key Vault, Service Bus Std | AKS cluster (3+ nodes), 15+ DBs, Redis, Service Bus/Kafka, Service Mesh, Dedicated SREs |
| **Development Complexity** | Low (fastest 0→1) | **Moderate & Sustainable** (clean N-tier libraries, zero distributed POS/FIFO sagas) | **Extreme** (distributed sagas across POS↔Inventory↔Pricing↔GRN) |
| **Deployment Pipelines** | 2–3 pipelines | 5–6 clean independent pipelines | 16+ pipelines + complex release matrix |
| **Independent Scalability** | HRMS independent; Storefront & POS coupled | **Storefront, POS/ERP, HRMS, FinSys & Identity all scale independently** | Over-fragmented; network chatter eats CPU gains |
| **Failure Isolation** | HRMS isolated; Storefront crash can hurt POS | **Strong per-domain isolation** (Storefront ≠ POS ≠ HRMS ≠ FinSys) | High theoretically, but cascading timeouts across 15 RPC hops reduce real uptime! |
| **Backup & DR** | Azure SQL PITR (7–35d) + geo-redundant backup; 2 app slots | Independent PITR per bounded-context DB (RPO <5 min, RTO <30 min with auto-failover group at 100+ stores) | Complex cross-15-DB point-in-time consistency recovery |
| **Maintenance Burden** | 1–2 developers | **2–4 developers** (fits Kapson/VISPL team!) | 10–15+ developers + 2 dedicated Platform/SRE engineers |

**Strategic Takeaway:** Start production at **10 stores** in **Model A+ (existing `Vispl_Kapson.Host` + independent `Vispl.HRManagement.Host`)**, then smoothly split `Commerce`, `Identity`, `Gateway`, and `FinSys` into **Model B (Coarse-Grained Domain Microservices)** as Kapson crosses 25–50 stores — **never** over-fragment into Model C!
