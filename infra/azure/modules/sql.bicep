param location string
param sqlServerName string
param sqlAdminLogin string
@secure()
param sqlAdminPassword string
param databaseSkuName string = 'Basic'
param databaseSkuTier string = 'Basic'
param databaseMaxSizeBytes int = 2147483648 // 2 GB Basic tier (scale up to S3 / GP_Gen5 in prod)
param tags object

var databaseNames = [
  'KapsonEnterpriseAuthDb'
  'KapsonCustomerAuthDb'
  'KapsonStoreDb'
  'KapsonErpDb'
]

resource sqlServer 'Microsoft.Sql/servers@2023-08-01-preview' = {
  name: sqlServerName
  location: location
  tags: tags
  properties: {
    administratorLogin: sqlAdminLogin
    administratorLoginPassword: sqlAdminPassword
    version: '12.0'
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
  }
}

resource allowAzureServices 'Microsoft.Sql/servers/firewallRules@2023-08-01-preview' = {
  parent: sqlServer
  name: 'AllowAllWindowsAzureIps'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

resource databases 'Microsoft.Sql/servers/databases@2023-08-01-preview' = [for dbName in databaseNames: {
  parent: sqlServer
  name: dbName
  location: location
  tags: tags
  sku: {
    name: databaseSkuName
    tier: databaseSkuTier
  }
  properties: {
    collation: 'SQL_Latin1_General_CP1_CI_AS'
    maxSizeBytes: databaseMaxSizeBytes
    requestedBackupStorageRedundancy: 'Local'
  }
}]

output sqlServerFqdn string = sqlServer.properties.fullyQualifiedDomainName
output sqlServerName string = sqlServer.name
output databaseNames array = databaseNames
