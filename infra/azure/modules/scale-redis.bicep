// Scale-Out Prep Module: Azure Cache for Redis (Catalog cache, Carts, Flash-Sale Stock Holds, SignalR Backplane)
// Disabled on Day-1 Dev; enable via enableRedis=true when scaling to millions of users & orders.
param location string
param redisName string
param keyVaultName string
param skuName string = 'Standard'
param skuFamily string = 'C'
param skuCapacity int = 1
param tags object

resource existingKv 'Microsoft.KeyVault/vaults@2023-07-01' existing = {
  name: keyVaultName
}

resource redis 'Microsoft.Cache/redis@2024-03-01' = {
  name: redisName
  location: location
  tags: tags
  properties: {
    sku: {
      name: skuName
      family: skuFamily
      capacity: skuCapacity
    }
    enableNonSslPort: false
    minimumTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
  }
}

resource redisConnSecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: existingKv
  name: 'Redis-ConnectionString'
  properties: {
    value: '${redis.properties.hostName}:${redis.properties.sslPort},password=${redis.listKeys().primaryKey},ssl=True,abortConnect=False'
  }
}

output redisHostName string = redis.properties.hostName
output redisSslPort int = redis.properties.sslPort
output redisSecretRef string = '@Microsoft.KeyVault(SecretUri=${redisConnSecret.properties.secretUri})'
