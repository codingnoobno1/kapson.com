param location string
param keyVaultName string
param tags object

@secure()
param enterpriseSigningKey string

@secure()
param customerSigningKey string

@secure()
param bootstrapAdminPassword string

@secure()
param sqlAdminPassword string

resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: keyVaultName
  location: location
  tags: tags
  properties: {
    tenantId: subscription().tenantId
    sku: {
      family: 'A'
      name: 'standard'
    }
    enableRbacAuthorization: true
    enableSoftDelete: true
    softDeleteRetentionInDays: 7
    publicNetworkAccess: 'Enabled'
  }
}

resource secretEnterpriseKey 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: keyVault
  name: 'EnterpriseAuth-SigningKey'
  properties: {
    value: enterpriseSigningKey
  }
}

resource secretCustomerKey 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: keyVault
  name: 'CustomerAuth-SigningKey'
  properties: {
    value: customerSigningKey
  }
}

resource secretBootstrapPwd 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: keyVault
  name: 'BootstrapAdmin-Password'
  properties: {
    value: bootstrapAdminPassword
  }
}

resource secretSqlPwd 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: keyVault
  name: 'Sql-AdminPassword'
  properties: {
    value: sqlAdminPassword
  }
}

output keyVaultId string = keyVault.id
output keyVaultName string = keyVault.name
output keyVaultUri string = keyVault.properties.vaultUri
output enterpriseKeySecretUri string = secretEnterpriseKey.properties.secretUri
output customerKeySecretUri string = secretCustomerKey.properties.secretUri
output bootstrapPwdSecretUri string = secretBootstrapPwd.properties.secretUri
