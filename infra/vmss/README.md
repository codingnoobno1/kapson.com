# Azure VM Scale Set (VMSS) Prep Guide

This repository is stateless-first so it can deploy either to Kubernetes (`infra/k8s/`) or to Windows/Linux **VM Scale Sets (VMSS)** behind Azure Application Gateway / Cloudflare CDN.

## Scale-Out Checklist (Activate When Traffic Grows)
1. **Two Separate Scale Sets:**
   - `vmss-kapson-storefront` (`kapson.com`, dynamic brands, `/api/store/v1/*`) — Autoscale 2 → 20 instances on CPU > 65%.
   - `vmss-kapson-manage` (`/kapmanage` or `manage.kapson.com`, `/admin`, `/erp`, `/api/mobile/v1/*`) — 2 → 4 instances with sticky affinity for Blazor Server circuits.
2. **Externalized State (Zero Local Disk):**
   - Set `Caching__Provider=Redis` and `Caching__RedisConnectionString=<Azure Redis>`.
   - Persist ASP.NET Core Data Protection keys to Redis or Azure Blob Storage (`DataProtection__Storage=Redis`).
   - Supply signing keys via Azure Key Vault (`EnterpriseAuth__SigningKey`, `CustomerAuth__SigningKey`).
3. **Database Initialization:**
   - Set `Database__InitializeOnStartup=false` on all VMSS instances; execute migrations once from the CI/CD release pipeline before swapping instances.
4. **Health Probes:**
   - Configure Application Gateway / Load Balancer backend health probe on `GET /health/ready`.
