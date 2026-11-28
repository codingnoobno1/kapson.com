# 02 — Complete Project Dependency Graph (Direct & Transitive)

All edges below were extracted directly from every `.csproj` file in both solutions (`F:\projects\deploymentadvancekapson\kapson\kapson` and `F:\projects\deploymentadvancekapson\kapson.com`).

---

## 1. VISPL HRMS (`Kapson.HRManagement.sln`) — 24 Projects

### 1.1 Direct & Transitive Dependency Matrix `[VERIFIED]`

| Project | SDK / TFM | Files | Direct Project Refs | Transitive-Only Project Refs | Key NuGet / Framework Refs |
|---|---|---:|---|---|---|
| `Vispl.HRManagement.Contracts` | `Sdk` / `net9.0` | 46 | *(none)* | *(none)* | Pure .NET |
| `Vispl.HRManagement.Resx` | `Sdk` / `net9.0` | 0 | *(none)* | *(none)* | Empty shell |
| `Vispl.HRManagement.VO` | `Sdk` / `net9.0` | 23 | `Contracts` | *(none)* | Pure .NET |
| `Vispl.HRManagement.DL.ITF` | `Sdk` / `net9.0` | 25 | `Contracts`, `VO` | *(none)* | Pure .NET |
| `Vispl.HRManagement.BM.ITF` | `Sdk` / `net9.0` | 49 | `Contracts`, `VO` | *(none)* | Pure .NET |
| `Vispl.HRManagement.UIVM` | `Sdk` / `net9.0` | 0 | `BM.ITF`, `Contracts`, `VO` | *(none)* | Empty shell |
| `Vispl.HRManagement.DL` | `Sdk` / `net9.0` | 116 | `DL.ITF`, `Contracts`, `VO` | *(none)* | `EFCore.SqlServer@9.0.14`, `EFCore.Design@9.0.14` |
| `Vispl.HRManagement.BM` | `Sdk` / `net9.0` | 60 | `BM.ITF`, `DL.ITF`, `Contracts`, `VO` | *(none)* | **`Syncfusion.XlsIO.Net.Core@34.2.7`** |
| `Vispl.HRManagement.Mail` | `Sdk` / `net9.0` | 6 | `BM.ITF` | `Contracts`, `VO` | `Microsoft.Extensions.Http` |
| `Vispl.HRManagement.Identity` | `Sdk` / `net9.0` | 36 | `Contracts`, `BM.ITF`, `Mail` | `VO` | `Identity.EFCore@9.0.14`, `EFCore.SqlServer@9.0.14` |
| `Vispl.HRManagement.Worker` | `Sdk` / `net9.0` | 3 | `BM.ITF`, `Contracts`, `VO` | *(none)* | `Microsoft.Extensions.Hosting` |
| `Vispl.HRManagement.UI` | `Sdk.Razor` / `net9.0` | 81 | `UIVM`, `BM.ITF`, `Contracts`, `VO`, `Resx` | *(none)* | ASP.NET Core Blazor RCL |
| `Vispl.HRManagement.Api` | `Sdk` / `net9.0` | 31 | `BM.ITF`, `Contracts`, `Identity`, `Mail` | `VO` | `AspNetCore.App`, `JwtBearer@9.0.14` |
| `Vispl.HRManagement.Composition` | `Sdk` / `net9.0` | 6 | `UI`, `Identity`, `Worker`, `BM`, `DL`, `Contracts`, `Mail` | `BM.ITF`, `DL.ITF`, `Resx`, `UIVM`, `VO` | Pulls **12 projects** (entire app!) |
| `Vispl.HRManagement.Host` | `Sdk.Web` / `net9.0` | 1 | `Api`, `Composition`, `UI` | 11 projects (`BM`, `BM.ITF`, `Contracts`, `DL`, `DL.ITF`, `Identity`, `Mail`, `Resx`, `UIVM`, `VO`, `Worker`) | `EFCore.Design@9.0.14` |
| `Vispl.HRManagement.Mobile.Client` | `Sdk` / `net9.0` | 8 | `Contracts` | *(none)* | `Http@9.0.14`, `Options@9.0.14`, `SignalR.Client@9.0.14` |
| `Vispl.HRManagement.Mobile` | `Sdk` / MAUI `net9.0-*` | 51 | `Contracts`, `Mobile.Client` | *(none)* | `Microsoft.Maui.Controls` |
| `Vispl.HRManagement.EmployeeApp` | `Sdk` / MAUI `net9.0-*` | 43 | `Mobile.Client` | `Contracts` | `MAUI`, `QRCoder@1.8.0`, **`Syncfusion.Maui.*@34.2.7`** |
| `Vispl.HRManagement.MailSender` | `Sdk.Web` / `net9.0` | 4 | *(none)* | *(none)* | Standalone HTTP → SMTP relay |
| `Vispl.HRManagement.MailReceiver` | `Sdk.Web` / `net9.0` | 11 | *(none)* | *(none)* | Standalone test SMTP/IMAP/POP3 inbox |
| `Vispl.HRManagement.SeedExport` | `Sdk` / `net9.0` Exe | 1 | `DL`, `Contracts` | `DL.ITF`, `VO` | Seed export CLI tool |
| `Vispl.HRManagement.Tests` | `Sdk` / `net9.0` | 14 | `Api`, `BM`, `BM.ITF` | `Contracts`, `DL.ITF`, `Identity`, `Mail`, `VO` | `xUnit@2.9.2` |
| `tools/DemoDataRefresh` | `Sdk` / `net9.0` Exe | 2 | `Composition`, `BM.ITF`, `Contracts`, `Identity` | 9 projects | `AspNetCore.App` |
| `tools/OnboardEmployee` | `Sdk` / `net9.0` Exe | 1 | `Composition`, `BM.ITF`, `Contracts` | 10 projects | `AspNetCore.App` |

### 1.2 HRMS Dependency Graph (Mermaid)

```mermaid
flowchart TD
    Contracts["Vispl.HRManagement.Contracts (Leaf)"]
    Resx["Vispl.HRManagement.Resx (Empty)"]
    VO["Vispl.HRManagement.VO"]
    DLITF["Vispl.HRManagement.DL.ITF"]
    BMITF["Vispl.HRManagement.BM.ITF"]
    UIVM["Vispl.HRManagement.UIVM (Empty)"]
    DL["Vispl.HRManagement.DL (EF Core SQL)"]
    BM["Vispl.HRManagement.BM (+Syncfusion XlsIO)"]
    Mail["Vispl.HRManagement.Mail"]
    Identity["Vispl.HRManagement.Identity (Admin+Cand+JWT)"]
    Worker["Vispl.HRManagement.Worker"]
    UI["Vispl.HRManagement.UI (81 Razor files)"]
    Api["Vispl.HRManagement.Api (Controllers+SignalR)"]
    Comp["Vispl.HRManagement.Composition (Pulls 12 projects)"]
    Host["Vispl.HRManagement.Host"]

    MobClient["Vispl.HRManagement.Mobile.Client"]
    MobHR["Vispl.HRManagement.Mobile (MAUI HR)"]
    MobEmp["Vispl.HRManagement.EmployeeApp (MAUI + Syncfusion)"]
    MailS["MailSender (Standalone Web)"]
    MailR["MailReceiver (Standalone Web)"]

    VO --> Contracts
    DLITF --> VO
    DLITF --> Contracts
    BMITF --> VO
    BMITF --> Contracts
    UIVM --> BMITF
    UIVM --> VO
    UIVM --> Contracts

    DL --> DLITF
    BM --> BMITF
    BM --> DLITF
    Mail --> BMITF
    Identity --> BMITF
    Identity --> Mail
    Identity --> Contracts
    Worker --> BMITF
    UI --> UIVM
    UI --> BMITF
    UI --> Resx
    Api --> BMITF
    Api --> Identity
    Api --> Mail

    Comp --> UI
    Comp --> Identity
    Comp --> Worker
    Comp --> BM
    Comp --> DL
    Comp --> Mail
    Comp --> Contracts

    Host --> Api
    Host --> Comp
    Host --> UI

    MobClient --> Contracts
    MobHR --> MobClient
    MobHR --> Contracts
    MobEmp --> MobClient
```

---

## 2. Kapson Retail ERP (`Vispl_Kapson.sln`) — 16 Projects

### 2.1 Direct & Transitive Dependency Matrix `[VERIFIED]`

| Project | SDK / TFM | Files | Direct Project Refs | Transitive-Only Refs | Key Packages |
|---|---|---:|---|---|---|
| `Vispl_Kapson.VO` | `Sdk` / `net9.0` | 1 | *(none)* | *(none)* | Pure .NET |
| `Vispl_Kapson.Resx` | `Sdk` / `net9.0` | 1 | *(none)* | *(none)* | Pure .NET |
| `Vispl_Kapson.Contracts` | `Sdk` / `net9.0` | 8 | `VO` | *(none)* | Pure .NET |
| `Vispl_Kapson.DL.ITF` | `Sdk` / `net9.0` | 2 | `VO`, `Contracts` | *(none)* | Pure .NET |
| `Vispl_Kapson.BM.ITF` | `Sdk` / `net9.0` | 3 | `VO`, `Contracts` | *(none)* | Pure .NET |
| `Vispl_Kapson.DL` | `Sdk` / `net9.0` | 6 | `VO`, `Contracts`, `DL.ITF` | *(none)* | `EFCore.SqlServer@9.0.14` |
| `Vispl_Kapson.BM` | `Sdk` / `net9.0` | 2 | `VO`, `Contracts`, `BM.ITF`, `DL.ITF` | *(none)* | Pure .NET |
| `Vispl_Kapson.Identity` | `Sdk` / `net9.0` | 11 | `VO`, `Contracts`, `BM.ITF` | *(none)* | `Identity.EFCore`, `SqlServer`, `JwtBearer@9.0.14` |
| `Vispl_Kapson.UIVM` | `Sdk` / `net9.0` | 1 | `VO`, `Contracts`, `BM.ITF`, `Resx` | *(none)* | Pure .NET |
| `Vispl_Kapson.UI` | `Sdk.Razor` / `net9.0` | 33 | `VO`, `Contracts`, `BM.ITF`, `UIVM`, `Identity`, `Resx` | *(none)* | Blazor RCL (`Zero DbContext`) |
| `Vispl_Kapson.Api` | `Sdk` / `net9.0` | 2 | `Contracts`, `BM.ITF`, `Identity` | `VO` | `AspNetCore.App` |
| `Vispl_Kapson.Worker` | `Sdk` / `net9.0` | 1 | `Contracts`, `BM.ITF`, `DL.ITF` | `VO` | `AspNetCore.App` |
| `Vispl_Kapson.Mobile.Client` | `Sdk` / `net9.0` | 1 | `Contracts` | `VO` | Pure .NET |
| `Vispl_Kapson.Composition` | `Sdk` / `net9.0` | 1 | All 12 core layers | *(none)* | Composition Root |
| `Vispl_Kapson.Host` | `Sdk.Web` / `net9.0` | 1 | `Composition`, `UI`, `Api`, `Identity` | 9 layers | Thin ASP.NET Core Host |
| `Vispl_Kapson.Tests` | `Sdk` / `net9.0` | 1 | 10 projects | `Resx`, `UI`, `UIVM`, `Worker` | `xUnit@2.9.2` |

### 2.2 Kapson ERP Dependency Graph (Mermaid)

```mermaid
flowchart TD
    KVO["Vispl_Kapson.VO (Leaf)"]
    KResx["Vispl_Kapson.Resx (Leaf)"]
    KCon["Vispl_Kapson.Contracts"]
    KDLITF["Vispl_Kapson.DL.ITF"]
    KBMITF["Vispl_Kapson.BM.ITF"]
    KDL["Vispl_Kapson.DL (StoreDb + ErpDb)"]
    KBM["Vispl_Kapson.BM"]
    KId["Vispl_Kapson.Identity (EntAuthDb + CustAuthDb)"]
    KUIVM["Vispl_Kapson.UIVM"]
    KUI["Vispl_Kapson.UI (Storefront + 16 Portals)"]
    KApi["Vispl_Kapson.Api"]
    KWrk["Vispl_Kapson.Worker"]
    KMob["Vispl_Kapson.Mobile.Client"]
    KComp["Vispl_Kapson.Composition"]
    KHost["Vispl_Kapson.Host"]

    KCon --> KVO
    KDLITF --> KCon
    KBMITF --> KCon
    KDL --> KDLITF
    KBM --> KBMITF
    KBM --> KDLITF
    KId --> KBMITF
    KUIVM --> KBMITF
    KUIVM --> KResx
    KUI --> KUIVM
    KUI --> KId
    KApi --> KBMITF
    KApi --> KId
    KWrk --> KBMITF
    KWrk --> KDLITF
    KMob --> KCon
    KComp --> KDL
    KComp --> KBM
    KComp --> KId
    KComp --> KUI
    KComp --> KApi
    KComp --> KWrk
    KHost --> KComp
```

---

## 3. Critical Graph Findings (Why "Module" Names Can Mislead)

1. **`Vispl.HRManagement.Composition` Is an All-or-Nothing Monolith Knot:** Referencing `Composition` forces transitive inclusion of `UI` (81 Razor pages), `Identity` (with `AdminIdentityDbContext`), `Worker` (2 background loops), `BM` (Syncfusion XlsIO), `DL` (`HrManagementDbContext`), and `Mail`. It **cannot** be referenced merely to wire Recruitment or Admin services.
2. **HRMS `Identity` Depends Upward on `BM.ITF` and `Mail`:** Unlike a standalone auth library, `Vispl.HRManagement.Identity` directly consumes `ITenantService` (`BM.ITF.Admin`) during cookie validation (`HrIdentityExtensions.cs:L111`) and `IEmailSender`/`CandidateMail` (`Vispl.HRManagement.Mail`) during candidate invitation (`CandidateInvitation.cs`).
3. **`Vispl.HRManagement.UI` Does NOT Depend on `Identity` (Good) — But Hardcodes Its Routes (Bad):** `UI` references `BM.ITF`, `Contracts`, `VO`, `UIVM`, `Resx` (no `Identity` project reference!), yet embeds hardcoded `<form action="/identity/admin/logout">`, `/admin/...` links, and `[Authorize(Policy = "AdminPortal")]` strings.
4. **Inverted Bottom Leaf Order Between Solutions:** HRMS has `VO → Contracts`; Kapson has `Contracts → VO`. Shared integration contracts must be zero-dependency leaf packages (`*.Contracts`) with no reference to either solution's `VO`.
5. **`Syncfusion.XlsIO.Net.Core` Contaminates `BM`:** Any host referencing `Vispl.HRManagement.BM` inherits Syncfusion licensing obligations (`SyncfusionLicenseProvider.RegisterLicense(...)`) and trial-watermark risk unless `IExcelExporter` is split into an optional adapter library.
