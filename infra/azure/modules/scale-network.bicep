// Scale-Out Prep Module: Hub VNet with isolated subnets for App, AKS, VMSS, Data & App Gateway.
// Provisioned automatically when enableAks, enableVmss, or enableRedis is set to true.
param location string
param namePrefix string
param tags object

resource vnet 'Microsoft.Network/virtualNetworks@2023-11-01' = {
  name: 'vnet-${namePrefix}'
  location: location
  tags: tags
  properties: {
    addressSpace: {
      addressPrefixes: ['10.20.0.0/16']
    }
    subnets: [
      {
        name: 'snet-app'
        properties: { addressPrefix: '10.20.1.0/24' }
      }
      {
        name: 'snet-aks'
        properties: { addressPrefix: '10.20.4.0/22' }
      }
      {
        name: 'snet-vmss'
        properties: { addressPrefix: '10.20.8.0/24' }
      }
      {
        name: 'snet-data'
        properties: { addressPrefix: '10.20.16.0/24' }
      }
      {
        name: 'snet-agw'
        properties: { addressPrefix: '10.20.24.0/24' }
      }
    ]
  }
}

output vnetId string = vnet.id
output aksSubnetId string = vnet.properties.subnets[1].id
output vmssSubnetId string = vnet.properties.subnets[2].id
output dataSubnetId string = vnet.properties.subnets[3].id
