// ============================================================================
// Kapson Unified Retail Platform — Azure Architecture (Bicep Main Orchestrator)
// ============================================================================
// Core (Deployed Day 1):
//   • Azure App Service (Linux .NET 9, Managed Identity, HTTPS, WebSockets, /health/ready)
//   • Azure SQL Server + 4 Physically Separated Databases:
//       Zone A: KapsonCustomerAuthDb, KapsonStoreDb
//       Zone B: KapsonEnterpriseAuthDb, KapsonErpDb
//   • Azure Key Vault (RBAC, Secrets Storage)
//   • Azure Storage Account (Blob media + DataProtection)
//   • Log Analytics + Application Insights
//
// Scale-Out Prep (Built-in, Disabled by Default on Day 1):
//   • enableRedis      -> Azure Cache for Redis (Catalog, Carts, Stock Holds, SignalR)
//   • enableAks        -> Azure Kubernetes Service (Autoscaling 2..20 storefront nodes)
//   • enableVmss       -> Azure VM Scale Set + CPU Autoscale (2..20 instances)
//   • enableFrontDoor  -> Azure Front Door Standard CDN & Global Edge
// ============================================================================

targetScope = 'resourceGroup'

param environmentName string = 'dev'
param location string = resourceGroup().location
param sqlLocation string = location
param appServiceSkuName string = 'B1'
param appServiceSkuTier string = 'Basic'
param sqlDatabaseSkuName string = 'Basic'
param sqlDatabaseSkuTier string = 'Basic'
param sqlAdminLogin string = 'kapsonadmin'

@secure()
param sqlAdminPassword string

@secure()
param enterpriseSigningKey string

@secure()
param customerSigningKey string

@secure()
param bootstrapAdminPassword string

param seedDemoAccounts bool = true

// Scale-out toggles (flip to true when ramping to millions of users & orders)
param enableRedis bool = false
param enableAks bool = false
param enableVmss bool = false
param enableFrontDoor bool = false

var uniqueSuffix = take(uniqueString(resourceGroup().id, environmentName), 6)
var namePrefix = 'kapson-${environmentName}-${uniqueSuffix}'
var storageAccountName = toLower('stkapson${environmentName}${uniqueSuffix}')
var keyVaultName = toLower('kv-kps-${environmentName}-${uniqueSuffix}')
var sqlServerName = toLower('sql-kapson-${environmentName}-${uniqueSuffix}')
var appPlanName = 'asp-${namePrefix}'
var webAppName = toLower('app-kapson-${environmentName}-${uniqueSuffix}')
var redisName = toLower('redis-kapson-${environmentName}-${uniqueSuffix}')
var aksName = 'aks-${namePrefix}'
var vmssName = 'vmss-${namePrefix}'

var tags = {
  Project: 'Kapson-Unified-Retail-Platform'
  Environment: environmentName
  ManagedBy: 'Bicep'
  Architecture: '2-Zone-4-DB-Modular'
}

module monitoring 'modules/monitoring.bicep' = {
  name: 'deploy-monitoring'
  params: {
    location: location
    namePrefix: namePrefix
    tags: tags
  }
}

module storage 'modules/storage.bicep' = {
  name: 'deploy-storage'
  params: {
    location: location
    storageAccountName: storageAccountName
    tags: tags
  }
}

module keyVault 'modules/keyvault.bicep' = {
  name: 'deploy-keyvault'
  params: {
    location: location
    keyVaultName: keyVaultName
    enterpriseSigningKey: enterpriseSigningKey
    customerSigningKey: customerSigningKey
    bootstrapAdminPassword: bootstrapAdminPassword
    sqlAdminPassword: sqlAdminPassword
    tags: tags
  }
}

module sql 'modules/sql.bicep' = {
  name: 'deploy-sql-4db'
  params: {
    location: sqlLocation
    sqlServerName: sqlServerName
    sqlAdminLogin: sqlAdminLogin
    sqlAdminPassword: sqlAdminPassword
    databaseSkuName: sqlDatabaseSkuName
    databaseSkuTier: sqlDatabaseSkuTier
    tags: tags
  }
}

module scaleNetwork 'modules/scale-network.bicep' = if (enableAks || enableVmss || enableRedis) {
  name: 'deploy-scale-network'
  params: {
    location: location
    namePrefix: namePrefix
    tags: tags
  }
}

module scaleRedis 'modules/scale-redis.bicep' = if (enableRedis) {
  name: 'deploy-scale-redis'
  params: {
    location: location
    redisName: redisName
    keyVaultName: keyVault.outputs.keyVaultName
    tags: tags
  }
}

module appService 'modules/appservice.bicep' = {
  name: 'deploy-appservice'
  params: {
    location: location
    appServicePlanName: appPlanName
    webAppName: webAppName
    skuName: appServiceSkuName
    skuTier: appServiceSkuTier
    sqlServerFqdn: sql.outputs.sqlServerFqdn
    sqlAdminLogin: sqlAdminLogin
    sqlAdminPassword: sqlAdminPassword
    enterpriseSigningKey: enterpriseSigningKey
    customerSigningKey: customerSigningKey
    bootstrapAdminPassword: bootstrapAdminPassword
    appInsightsConnectionString: monitoring.outputs.appInsightsConnectionString
    keyVaultName: keyVault.outputs.keyVaultName
    cachingProvider: enableRedis ? 'Redis' : 'Memory'
    redisConnectionString: enableRedis ? scaleRedis!.outputs.redisSecretRef : ''
    seedDemoAccounts: seedDemoAccounts
    tags: tags
  }
}

module scaleAks 'modules/scale-aks.bicep' = if (enableAks) {
  name: 'deploy-scale-aks'
  params: {
    location: location
    aksName: aksName
    dnsPrefix: namePrefix
    aksSubnetId: scaleNetwork!.outputs.aksSubnetId
    tags: tags
  }
}

module scaleVmss 'modules/scale-vmss.bicep' = if (enableVmss) {
  name: 'deploy-scale-vmss'
  params: {
    location: location
    vmssName: vmssName
    vmssSubnetId: scaleNetwork!.outputs.vmssSubnetId
    adminPassword: sqlAdminPassword
    tags: tags
  }
}

module scaleFrontDoor 'modules/scale-frontdoor.bicep' = if (enableFrontDoor) {
  name: 'deploy-scale-frontdoor'
  params: {
    namePrefix: namePrefix
    originHostName: appService.outputs.defaultHostName
    tags: tags
  }
}

output webAppName string = appService.outputs.webAppName
output webAppUrl string = appService.outputs.webAppUrl
output sqlServerFqdn string = sql.outputs.sqlServerFqdn
output sqlDatabases array = sql.outputs.databaseNames
output keyVaultName string = keyVault.outputs.keyVaultName
output storageAccountName string = storage.outputs.storageAccountName
output scaleFlags object = {
  enableRedis: enableRedis
  enableAks: enableAks
  enableVmss: enableVmss
  enableFrontDoor: enableFrontDoor
}
