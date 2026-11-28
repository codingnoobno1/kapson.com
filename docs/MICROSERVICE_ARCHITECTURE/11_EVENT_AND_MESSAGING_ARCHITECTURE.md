# 11 — Event, Messaging & Background Job Architecture

## 1. Pragmatic Messaging Progression (No Premature Kafka or RabbitMQ!)

| Scale Stage | Store Count & Event Rate | Recommended Transport | Why |
|---|---|---|---|
| **Stage 1 (Day 1 — Pilot & 10–50 Stores)** | <5,000 integration events/day | **SQL Transactional Outbox + Signed HTTP Push + SQL Idempotency Inbox** | Zero new broker cost or ops overhead; `integration.OutboxMessages` & `OutboxAndAlertsWorker` ALREADY exist in `Vispl_Kapson`! Guaranteed atomic commit with business data. |
| **Stage 2 (50–250 Stores / FinSys + Multi-Consumer Fan-Out)** | 5,000–250,000 events/day | **SQL Transactional Outbox → Azure Service Bus (Standard Tier, ~\$10/mo)** | Managed Azure PaaS with native dead-letter queues (DLQ), topics/subscriptions (1 event → FinSys + Analytics + Notifications), scheduled retries, zero VM patching. |
| **Stage 3 (500+ Stores / High-Frequency AI Footfall & Clickstream)** | >1M telemetry events/day | **Azure Service Bus (Business Events) + Event Hubs / Kafka ONLY for IoT/AI Vision telemetry** | Keep business accounting/inventory events on Service Bus; never force Kafka ops burden onto core ERP unless real-time stream analytics demands it. |

*Verdict on **RabbitMQ** & **Kafka**: Neither is justified for Kapson on Day 1. Self-hosting RabbitMQ or Kafka on VMs/AKS introduces cluster-patching, ZooKeeper/KRaft/Quorum-queue operations, and backup burden that **Azure Service Bus** eliminates completely inside Kapson's existing Azure ecosystem.*

---

## 2. Transactional Outbox & Inbox Standard (Required Upgrade Over Current Code)

### Current Code Audit `[VERIFIED]`
- `Vispl_Kapson.DL/Enterprise/ErpDbContext.cs:L29-36` defines `ErpOutboxMessageEntity` (`Id`, `EventType`, `PayloadJson`, `CreatedUtc`, `ProcessedUtc`).
- `Vispl_Kapson.Worker/OutboxAndAlertsWorker.cs` polls every 45s without locking or retry/dead-letter columns.
- `Vispl.HRManagement.Worker` (`AttendanceDayCloseWorker.cs`, `OverdueMovementWorker.cs`) runs on fixed `Task.Delay` loops with zero distributed lock.

### Target Production Outbox & Inbox Schema `[PROPOSED]`
Every publishing database (`KapsonErpDb`, `VisplHRManagement`, `KapsonEnterpriseAuthDb`) implements an identical `integration.OutboxMessages` table:
- Columns: `Id` (bigint), `EventId` (uniqueidentifier), `IdempotencyKey` (nvarchar(200), UNIQUE), `EventType` (nvarchar(120)), `SchemaVersion` (int), `TenantKey`, `CorrelationId`, `PayloadJson`, `OccurredUtc`, `NextAttemptUtc`, `AttemptCount`, `LockedUntilUtc`, `ProcessedUtc`, `DeadLetterReason`.
- **Safe Multi-Instance Claiming (Zero Duplicate Dispatch):** Worker claims batches using SQL Server `UPDATE TOP (25) ... WITH (UPDLOCK, READPAST)` setting `LockedUntilUtc = DATEADD(second, 60, SYSUTCDATETIME())`.
- **Exponential Backoff + DLQ:** Retries at `10s → 30s → 2m → 10m → 1h` (max 8 attempts), then flags `DeadLetterReason` and raises an Application Insights + `/kapmanage/admin/infra` alert!
- **Consumer Inbox (`integration.InboxMessages`):** Every receiving service records `(TenantKey, IdempotencyKey)` with a `UNIQUE` index inside the **same SQL transaction** as the domain mutation — making duplicate deliveries mathematically harmless.

---

## 3. Canonical Domain Event Catalog

| Event Type | Publisher | Consumer(s) | Delivery SLA | Consistency |
|---|---|---|---|---|
| `catalog.product.published.v1` | Retail Core | Commerce (`KapsonStoreDb`) | <5 seconds | Eventual |
| `inventory.stock.projected.v1` | Retail Core | Commerce (`StoreInventory` display count) | <5 seconds | Eventual *(checkout always validates strongly!)* |
| `store.location.upserted.v1` | Retail Core | Commerce, HRMS (`Location`), FinSys (`Branch`) | <30 seconds | Eventual |
| `org.tenant-policy.updated.v1` | Enterprise Identity | HRMS (`HrPortalEnabled`), Retail Core, Commerce | <5 seconds | Near-real-time |
| `hrms.employee.hired.v1` | VISPL HRMS | Enterprise Identity (auto-create §4.4 `KPS-EMP-*`) | <60 seconds | Eventual |
| `hrms.employee.transferred.v1` | VISPL HRMS | Enterprise Identity (`AllowedStoreCodes` update) | <30 seconds | Near-real-time |
| `hrms.employee.terminated.v1` | VISPL HRMS | Enterprise Identity (disable + revoke tokens) | **<5 seconds** *(Sync call + Outbox fallback)* | Immediate |
| `finsys.journal.pos-settlement.v1` | Retail Core | VISPL FinSys | Minutes (shift close) | Eventual + Idempotent |
| `finsys.journal.purchase-bill.v1` | Retail Core | VISPL FinSys (includes Auto TCS 0.1%) | Minutes (PI post) | Eventual + Idempotent |
| `finsys.journal.payroll-accrual.v1` | VISPL HRMS | VISPL FinSys | Minutes (payroll approval) | Eventual + Idempotent |
| `finsys.journal.loan-disbursed.v1` | VISPL HRMS | VISPL FinSys | Minutes (loan approval) | Eventual + Idempotent |
| `notify.email.requested.v1` | Any Service | `Vispl.MailSender` relay | <30 seconds | Eventual |

---

## 4. Background Job Processing Strategy
- **Do NOT add Hangfire or Quartz clusters on Day 1.** Standard .NET `BackgroundService` hosted workers (`Vispl_Kapson.Worker`, `Vispl.HRManagement.Worker`) protected by SQL Server **`sp_getapplock`** (session-scoped mutex per job name, e.g., `'HRMS:AttendanceDayClose'`) solve multi-instance duplicate execution with **zero extra infrastructure**.
- **Scheduled Jobs Inventory:**
  - `HRMS`: `AttendanceDayCloseWorker` (hourly), `OverdueMovementWorker` (10m), `HrmsOutboxDispatcher` (5s), `OrphanBlobSweepWorker` (daily).
  - `RetailCore`: `RetailOutboxDispatcher` (5s), `ReplenishmentAndIstScreenerWorker` (nightly/configurable — `RP-01..07`), `BrandFtpSoIngestionWorker` (15m — `PR-05`), `ExpiredStockReservationReaper` (1m).
  - `Commerce`: `CareersCacheWarmupWorker` (optional 3m refresh).
