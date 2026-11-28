# 05 — Azure Cloud Architecture & Scale-Out IaC (`infra/azure/`)

> **Subscription:** `Azure subscription 1` (`69c3129e-7042-4dd1-9603-a2a8070380f9`)  
> **Resource Group:** `rg-kapson-platform-dev` (`centralindia`)  
> **IaC Entry Point:** [infra/azure/main.bicep](../infra/azure/main.bicep) · [infra/azure/deploy-azure.ps1](../infra/azure/deploy-azure.ps1)

---

## 1. Deployed Architecture vs. Scale-Out Prep Modules

```mermaid
flowchart TB
    subgraph Edge["Edge & Global Routing"]
        AFD["Azure Front Door CDN + WAF\n(scale-frontdoor.bicep · enableFrontDoor=false Day 1)"]
        HTTPS["HTTPS TLS 1.2 + WebSockets\n(kapson.com · /kapmanage · /api/*)"]
    end

    subgraph Core["Deployed Day-1 Core (rg-kapson-platform-dev · centralindia)"]
        APP["Azure App Service Linux (.NET 9 · B1)\n• System-Assigned Managed Identity\n• /health/live & /health/ready\n• Persistent DP Keys (/home/kapson-dp-keys)\n• Blazor Server + REST APIs + DB Mobile Gate"]
        KV["Azure Key Vault (RBAC)\n• EnterpriseAuth-SigningKey\n• CustomerAuth-SigningKey\n• BootstrapAdmin-Password\n• Sql-AdminPassword"]
        ST["Azure Storage Account (Standard_LRS)\n• media (private blob)\n• dataprotection (private blob)"]
        MON["Log Analytics + Application Insights\n(30-day retention, live telemetry)"]
    end

    subgraph Data4["4 Physically Separated Azure SQL Databases (TLS 1.2)"]
        DB1[("Zone B · KapsonEnterpriseAuthDb")]
        DB2[("Zone A · KapsonCustomerAuthDb")]
        DB3[("Zone A · KapsonStoreDb")]
        DB4[("Zone B · KapsonErpDb")]
    end

    subgraph ScalePrep["Scale-Out Prep Bicep Modules (Compiled & Ready, Off by Default)"]
        VNET["Hub VNet 10.20.0.0/16\n(scale-network.bicep)"]
        REDIS["Azure Cache for Redis\n(scale-redis.bicep · enableRedis=false)"]
        AKS["Azure Kubernetes Service (2..20 nodes)\n(scale-aks.bicep · enableAks=false)"]
        VMSS["Azure VM Scale Set (2..20 VMs)\n(scale-vmss.bicep · enableVmss=false)"]
    end

    AFD -.-> HTTPS
    HTTPS --> APP
    APP --> KV
    APP --> ST
    APP --> MON
    APP --> DB1
    APP --> DB2
    APP --> DB3
    APP --> DB4
    APP -.->|"Flip enableRedis=true"| REDIS
    VNET -.-> AKS
    VNET -.-> VMSS
    VNET -.-> REDIS
```

---

## 2. Resource Inventory & Cost-Optimization Profile

| Resource | Module | Day-1 Dev Tier | Millions-Scale Prod Tier (`parameters.prod-scale.json`) |
|---|---|---|---|
| **App Service Plan + Web App** | `modules/appservice.bicep` | Linux `B1` (.NET 9, AlwaysOn, WebSockets) | `P1v3` autoscale OR `AKS` / `VMSS` |
| **4 Separated Azure SQL DBs** | `modules/sql.bicep` | 4× `Basic` (2 GB each, 5 DTU) on `sql-kapson-dev-*` | Separate SQL servers + `Standard S2` / `GeneralPurpose` + Read Replicas |
| **Key Vault** | `modules/keyvault.bicep` | Standard (RBAC + Soft Delete) | Standard / Premium HSM |
| **Storage Account** | `modules/storage.bicep` | `Standard_LRS` (`media`, `dataprotection`) | `Standard_ZRS` + Front Door CDN |
| **Observability** | `modules/monitoring.bicep` | Log Analytics + Application Insights | Same + Alerts & Autoscale metrics |
| **Redis Layer** | `modules/scale-redis.bicep` | **Disabled (`enableRedis=false`)** — uses `InMemoryAppCache` | `enableRedis=true` → Standard C1 / Premium Cluster |
| **Kubernetes (AKS)** | `modules/scale-aks.bicep` | **Disabled (`enableAks=false`)** | `enableAks=true` → 2..20 autoscale nodes + `infra/k8s/helm/` |
| **VM Scale Set (VMSS)** | `modules/scale-vmss.bicep` | **Disabled (`enableVmss=false`)** | `enableVmss=true` → 2..20 instances on CPU > 65% |
| **Azure Front Door** | `modules/scale-frontdoor.bicep` | **Disabled (`enableFrontDoor=false`)** | `enableFrontDoor=true` → Global CDN + WAF |

---

## 3. Activating Millions-Scale Mode Later

Zero application rewrite is required — flip the Bicep switches and deploy:

```powershell
# Activate Redis + AKS + Azure Front Door for production scale-out:
az deployment group create `
  -g rg-kapson-platform-prod `
  -f infra/azure/main.bicep `
  -p @infra/azure/parameters.prod-scale.json
```

---

## 4. Live Deployed Environment (`rg-kapson-platform-dev`)

- **Region:** `centralindia`
- **Live HTTPS URL:** https://app-kapson-dev-um4u7q.azurewebsites.net
- **App Service Plan:** `asp-kapson-dev-um4u7q` (Linux `B1`, .NET 9)
- **Web App:** `app-kapson-dev-um4u7q` (Managed Identity + `Key Vault Secrets User`, HTTPS Only, WebSockets enabled, `/health/ready`)
- **Azure SQL Server:** `sql-kapson-dev-um4u7q.database.windows.net` (TLS 1.2)
  - `KapsonEnterpriseAuthDb` (`Basic`)
  - `KapsonCustomerAuthDb` (`Basic`)
  - `KapsonStoreDb` (`Basic`)
  - `KapsonErpDb` (`Basic`)
- **Azure Key Vault:** `kv-kps-dev-um4u7q` (RBAC enabled; stores `EnterpriseAuth-SigningKey`, `CustomerAuth-SigningKey`, `BootstrapAdmin-Password`, `Sql-AdminPassword`)
- **Storage Account:** `stkapsondevum4u7q` (`Standard_LRS`, private containers `media` & `dataprotection`)
- **Observability:** `log-kapson-dev-um4u7q` + `appi-kapson-dev-um4u7q`
- **Scale-Out Flags:** `enableRedis=false`, `enableAks=false`, `enableVmss=false`, `enableFrontDoor=false` (Bicep modules compiled & ready)
