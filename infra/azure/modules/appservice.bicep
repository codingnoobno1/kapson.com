param location string
param appServicePlanName string
param webAppName string
param skuName string = 'B1'
param skuTier string = 'Basic'
param sqlServerFqdn string
param sqlAdminLogin string
@secure()
param sqlAdminPassword string
@secure()
param enterpriseSigningKey string
@secure()
param customerSigningKey string
@secure()
param bootstrapAdminPassword string
param appInsightsConnectionString string
param keyVaultName string
param cachingProvider string = 'Memory'
param redisConnectionString string = ''
param seedDemoAccounts bool = true
param tags object

var connSuffix = 'User ID=${sqlAdminLogin};Password=${sqlAdminPassword};Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;MultipleActiveResultSets=True;'

resource plan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: appServicePlanName
  location: location
  tags: tags
  kind: 'linux'
  sku: {
    name: skuName
    tier: skuTier
  }
  properties: {
    reserved: true
  }
}

resource webApp 'Microsoft.Web/sites@2023-12-01' = {
  name: webAppName
  location: location
  tags: tags
  kind: 'app,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    clientAffinityEnabled: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|9.0'
      alwaysOn: skuName != 'F1' && skuName != 'D1'
      webSocketsEnabled: true
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      http20Enabled: true
      healthCheckPath: '/health/ready'
      connectionStrings: [
        {
          name: 'EnterpriseAuth'
          connectionString: 'Server=tcp:${sqlServerFqdn},1433;Initial Catalog=KapsonEnterpriseAuthDb;${connSuffix}'
          type: 'SQLAzure'
        }
        {
          name: 'CustomerAuth'
          connectionString: 'Server=tcp:${sqlServerFqdn},1433;Initial Catalog=KapsonCustomerAuthDb;${connSuffix}'
          type: 'SQLAzure'
        }
        {
          name: 'Storefront'
          connectionString: 'Server=tcp:${sqlServerFqdn},1433;Initial Catalog=KapsonStoreDb;${connSuffix}'
          type: 'SQLAzure'
        }
        {
          name: 'EnterpriseErp'
          connectionString: 'Server=tcp:${sqlServerFqdn},1433;Initial Catalog=KapsonErpDb;${connSuffix}'
          type: 'SQLAzure'
        }
      ]
      appSettings: [
        { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
        { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: appInsightsConnectionString }
        { name: 'DataProtection__KeysPath', value: '/home/kapson-dp-keys' }
        { name: 'Database__InitializeOnStartup', value: 'true' }
        { name: 'Seed__DemoAccounts', value: string(seedDemoAccounts) }
        { name: 'BootstrapAdmin__UserName', value: 'KPS-ADM-0001' }
        { name: 'BootstrapAdmin__DisplayName', value: 'Vertex Platform Administrator' }
        { name: 'BootstrapAdmin__Password', value: bootstrapAdminPassword }
        { name: 'EnterpriseAuth__SigningKey', value: enterpriseSigningKey }
        { name: 'CustomerAuth__SigningKey', value: customerSigningKey }
        { name: 'Caching__Provider', value: cachingProvider }
        { name: 'Caching__RedisConnectionString', value: redisConnectionString }
        { name: 'PortalRouting__StorefrontBaseUrl', value: 'https://${webAppName}.azurewebsites.net' }
        { name: 'PortalRouting__ManagementBasePath', value: '/kapmanage' }
        { name: 'KeyVault__Name', value: keyVaultName }
      ]
    }
  }
}

// Grant Web App Managed Identity "Key Vault Secrets User" on Key Vault
resource existingKv 'Microsoft.KeyVault/vaults@2023-07-01' existing = {
  name: keyVaultName
}

resource kvRoleAssignment 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(existingKv.id, webApp.id, '4633458b-17de-408a-b874-0445c86b69e6')
  scope: existingKv
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '4633458b-17de-408a-b874-0445c86b69e6')
    principalId: webApp.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

output webAppName string = webApp.name
output defaultHostName string = webApp.properties.defaultHostName
output webAppUrl string = 'https://${webApp.properties.defaultHostName}'
output principalId string = webApp.identity.principalId
