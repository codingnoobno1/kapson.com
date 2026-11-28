# 16 — Scalability & Performance Plan (10 to 500 Stores)

## 1. Target Performance SLOs by Workload

| Surface / Operation | P95 Latency Target | Availability SLO | Scaling Pattern |
|---|---|---|---|
| **`kapson.com` Storefront Pages (`/`, `/b/{slug}`, `/product/{sku}`, `/careers`)** | <250 ms (cached) / <600 ms (uncached) | 99.95% | Horizontal Stateless + CDN (`Azure Front Door`) + `Redis` |
| **Store Touch POS Barcode Scan + Dual-MRP Check + Bill Commit** | **<150 ms** (online) / <50 ms (Offline Edge) | **99.99%** (with Offline Edge) | Retail Core OLTP SQL + Row-Level Locks (zero cross-service hops!) |
| **`kapson.com` Checkout Stock Reservation (`inv.StoreSkuStock`)** | <300 ms | 99.95% | Atomic SQL `UPDLOCK, ROWLOCK` (+ Redis Lua pre-filter @ flash scale) |
| **HRMS Mobile Attendance Punch / Leave / Home (`/api/mobile/v1/*`)** | <300 ms | 99.9% | Stateless RS256/Bearer JWT + Independent HRMS App Service |
| **Director / Vendor / VM PSPD Analytics Dashboards** | <1.5 s | 99.5% | `ApplicationIntent=ReadOnly` SQL Read Replica + pre-aggregated daily rollups |
| **FinSys Payroll & POS Journal Ingestion (Async Outbox)** | <5 min end-to-end | 99.9% (zero data loss) | Outbox Worker + Azure Service Bus |

---

## 2. Addressing Specific Scaling Bottlenecks Identified in Current Code `[VERIFIED]`

### 2.1 Blazor Interactive Server Circuit Memory on `kapson.com` Public Storefront
- **Code Finding:** `Vispl_Kapson.UI/Components/App.razor:L17` currently sets `<Routes @rendermode="InteractiveServer" />` globally — meaning **every anonymous browser tab on `kapson.com` opens a persistent SignalR WebSocket circuit** holding server RAM! At 10,000 concurrent festival shoppers, Interactive Server alone consumes ~4–6 GB RAM per node.
- **Optimization (`Phase 2`, when scaling Commerce):**
  - Keep **Static SSR (zero WebSocket circuit)** for public SEO/browsing pages (`/`, `/shop`, `/search`, `/brands`, `/b/{slug}`, `/product/{sku}`, `/stores`, `/careers`, `/careers/{slug}`), enabling interactive mode **only** on stateful islands (Shopping Bag drawer, Account checkout, `/careers/{slug}/apply`, and `/kapmanage/*` enterprise portals!).
  - Result: **10×–20× higher public storefront concurrency per vCPU** on the exact same Blazor .NET 9 codebase!

### 2.2 Multi-Instance Stock Holds (`InMemoryStockHoldStore`)
- **Code Finding:** `CachingAndDataExtensions.cs:L42-86` uses process-local `ConcurrentDictionary`.
- **Optimization:** Replace with SQL transactional `inv.StockReservations` inside `RetailCore` (accurate across N instances immediately!) + flip `Caching:Provider=Redis` (`scale-redis.bicep`) with atomic Lua decrement when flash-sale traffic exceeds 100 checkouts/min on hot SKUs.

### 2.3 HRMS Single-Instance Storage & SignalR Scaling
- **Code Findings:** `LocalMediaStorage.cs` uses local disk; `MobileRealtimeHub` (`/hubs/hr`) uses in-process SignalR; `AttendanceDayCloseWorker` & `OverdueMovementWorker` lack locks.
- **Optimization:** (1) Swap `IMediaStorage` → `AzureBlobMediaStorage` immediately; (2) Add SQL `sp_getapplock` on workers; (3) Enable **Azure SignalR Service** (`Standard`, ~\$50/mo) ONLY when HRMS scales to ≥ 2 instances or >1,000 concurrent mobile sockets.

### 2.4 SQL Indexing & Read/Write Separation
- **Mandatory Covering Indexes Before 50 Stores:**
  - `inv.InventoryLots (StoreCode, SkuCode, Mrp, ReceivedUtc) INCLUDE (RemainingQty, BasicRate)` — guarantees single index seek for FIFO & Dual-MRP POS billing!
  - `inv.StockReservations (StoreCode, SkuCode, Status, ExpiresUtc)` — sub-millisecond active hold checks & reaper sweeps.
  - `payroll.PayrollLines (TenantKey, RunId, LocationCode, DepartmentCode, CostCentreCode)` — instant FinSys store-wise cost aggregation.
  - `integration.OutboxMessages (ProcessedUtc, NextAttemptUtc) WHERE ProcessedUtc IS NULL` — filtered index so polling stays O(pending rows), never scanning historical millions!
- **Read Replica Cutover (100+ Stores):** Enable Azure SQL General Purpose / Business Critical **Read Scale-Out** (`ApplicationIntent=ReadOnly` connection string) exclusively for Director Analytics, Vendor Ranking Reports (`PL-04`, `RP-06`), VM PSPD (`VM-02`), and HR Reports so heavy `GROUP BY` queries never contend with POS checkout locks.

---

## 3. Scaling Triggers & Load-Testing Gate
Before each tier expansion (10 → 50 → 100 → 500 stores), execute an automated **k6 / Azure Load Testing** benchmark simulating:
1. **Peak POS Burst:** 2× target peak bills/min with simultaneous Dual-MRP scans + returns.
2. **Last-Unit Contention Test:** 50 concurrent checkout requests (25 POS + 25 `kapson.com`) racing for 1 remaining garment — assert **exactly 1 succeeds and 49 fail cleanly (`0` oversells)**.
3. **10:00 AM Shift Punch Storm:** 1,000 concurrent HRMS mobile attendance punches over 60 seconds while POS billing runs unaffected.
4. **HRMS & FinSys Chaos Kill Test:** Shut down HRMS and FinSys mid-load; assert `0` POS billing errors and `100%` Outbox recovery upon restart.
