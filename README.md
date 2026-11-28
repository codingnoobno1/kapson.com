# Vispl_Kapson Unified Retail Platform (`kapson.com` + `/kapmanage`)

Built on the canonical VISPL N-tier modular architecture (`Vispl_Kapson.*`, matching `Vispl.HRManagement.*` from `kapson_hrms` `11734cf`) to deliver the full **Kapsons Retail ERP Scope Document** alongside a minimalist editorial `kapson.com` storefront and a 16-portal RBAC-isolated `/kapmanage` control center.

## Canonical `Vispl_Kapson` 16-Project Architecture
Strictly enforces `UI -> UIVM -> BM.ITF <- BM -> DL.ITF <- DL` with zero `DbContext` access in `Vispl_Kapson.UI`:

| Layer | Project | Responsibility |
|---|---|---|
| **Auth Layer (2-DB)** | `Vispl_Kapson.Identity` | Dedicated Enterprise (`KapsonEnterpriseAuthDb`) + Customer (`KapsonCustomerAuthDb`) ASP.NET Core Identity, JWT, RBAC permissions, Tenant Channel Policies & Non-Name §4.4 policy |
| **Domain VOs** | `Vispl_Kapson.VO` | Pure domain value objects & retail business rules (PSPD, 45-Day IST/Replenishment, Auto TCS 0.1%, Core ≤15% vs Fashion ≤45%) |
| **Resources** | `Vispl_Kapson.Resx` | Centralized platform & storefront string resources |
| **Contracts** | `Vispl_Kapson.Contracts` | Shared DTOs, `AccountPortal` (16 portals), `PermissionCatalog`, channel policies, caching interfaces |
| **Data Access** | `Vispl_Kapson.DL.ITF` / `Vispl_Kapson.DL` | `StorefrontDbContext` (`KapsonStoreDb`), `ErpDbContext` (`KapsonErpDb`), repositories, idempotent seeders & Redis/Memory `IAppCache` + `IStockHoldStore` |
| **Business Logic** | `Vispl_Kapson.BM.ITF` / `Vispl_Kapson.BM` | Storefront & Enterprise ERP managers enforcing scope document calculations & validations |
| **Presentation** | `Vispl_Kapson.UIVM` / `Vispl_Kapson.UI` | ViewModels + Blazor Interactive Server storefront (`/`, `/search`, `/shop`, `/brands`, `/b/{slug}`, `/product/{sku}`, `/bag`, `/stores`, `/careers`, `/account`) and `/kapmanage` 16-portal RBAC suite |
| **API & Mobile SDK** | `Vispl_Kapson.Api` / `Vispl_Kapson.Mobile.Client` | Versioned REST endpoints + DB-gated `MobileChannelGateMiddleware` + typed mobile HTTP client SDK |
| **Background Worker** | `Vispl_Kapson.Worker` | `OutboxAndAlertsWorker` (`BackgroundService`) processing `integration.OutboxMessages` |
| **Composition & Host** | `Vispl_Kapson.Composition` / `Vispl_Kapson.Host` | Single DI Composition Root & thin ASP.NET Core Host |
| **Tests** | `Vispl_Kapson.Tests` | Security, 16-portal RBAC isolation, stock-hold, PSPD, IST, TCS & Core/Fashion rule tests |

## 2-Zone / 4-DB Physical Separation
- **Zone A (Public Commerce):** `KapsonCustomerAuthDb` + `KapsonStoreDb`
- **Zone B (Enterprise):** `KapsonEnterpriseAuthDb` + `KapsonErpDb` *(existing `VisplHRManagement` untouched)*

## 16 RBAC-Isolated Management Portals (`/kapmanage`)
1. **Platform Admin** (`/kapmanage/admin/dashboard`) — `KPS-ADM-0001` / `Admin@1234`
2. **Director / CXO & Ecommerce** (`/kapmanage/director`) — `KPS-DIR-0701`
3. **Retail ERP & Procurement** (`/kapmanage/erp`) — `KPS-ERP-0101`
4. **Finance & VISPL FinSys** (`/kapmanage/finance`) — `KPS-FIN-0801`
5. **Warehouse, Supply Chain & Production** (`/kapmanage/scm`) — `KPS-SCM-0901`
6. **Store Ops & Replenishment** (`/kapmanage/ops`) — `KPS-OPS-0201`
7. **Visual Merchandising & PSPD** (`/kapmanage/vm`) — `KPS-VM-1001`
8. **Store Projects & BD Lifecycle** (`/kapmanage/projects`) — `KPS-PRJ-1101`
9. **Touch POS & Billing** (`/kapmanage/pos`) — `KPS-POS-0301`
10. **Marketing, CRM & Loyalty** (`/kapmanage/marketing`) — `KPS-MKT-1201`
11. **Brand Partner / Vendor Portal** (`/kapmanage/vendor`) — `KPS-VND-0401`
12. **Fixed Asset Admin** (`/kapmanage/assets`) — `KPS-AST-0501`
13. **Security, Surveillance & IT Desk** (`/kapmanage/security`) — `KPS-SEC-1301`
14. **Compliance, CS & Garment QC** (`/kapmanage/compliance`) — `KPS-CMP-1401`
15. **HR & Payroll (`kapson_hrms`)** (`/kapmanage/hr`) — `KPS-HR-0601`
16. **Employee Self-Service (ESS)** (`/kapmanage/ess`) — `KPS-EMP-1501`

*(Dev password for all 15 non-admin portal accounts when `Seed:DemoAccounts=true`: `Kapson@2026!`. Customer account on `/account`: `shopper@kapson.com` / `Shopper@2026!`)*

## Build, Test & Run Locally (`http://localhost:7100`)
```powershell
dotnet build Vispl_Kapson.sln
dotnet test Vispl_Kapson.Tests\Vispl_Kapson.Tests.csproj
dotnet run --project Vispl_Kapson.Host
```

## Architecture & Scope Documentation
- [docs/README.md](docs/README.md)
- [docs/01-database-architecture.md](docs/01-database-architecture.md)
- [docs/02-scalability-and-infra-prep.md](docs/02-scalability-and-infra-prep.md)
- [docs/03-admin-kapmanage-and-storefront.md](docs/03-admin-kapmanage-and-storefront.md)
- [docs/04-scope-and-finsys-mapping.md](docs/04-scope-and-finsys-mapping.md)
