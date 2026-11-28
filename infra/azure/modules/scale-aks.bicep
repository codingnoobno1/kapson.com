// Scale-Out Prep Module: Azure Kubernetes Service (AKS) for containerized Storefront, Enterprise & Workers
// Disabled on Day-1 Dev; enable via enableAks=true when activating infra/k8s/helm/kapson-platform/.
param location string
param aksName string
param dnsPrefix string
param aksSubnetId string
param tags object

resource aks 'Microsoft.ContainerService/managedClusters@2024-02-01' = {
  name: aksName
  location: location
  tags: tags
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    dnsPrefix: dnsPrefix
    agentPoolProfiles: [
      {
        name: 'systempool'
        mode: 'System'
        count: 2
        minCount: 2
        maxCount: 6
        enableAutoScaling: true
        vmSize: 'Standard_D2s_v5'
        osType: 'Linux'
        vnetSubnetID: aksSubnetId
      }
      {
        name: 'storefront'
        mode: 'User'
        count: 2
        minCount: 2
        maxCount: 20
        enableAutoScaling: true
        vmSize: 'Standard_D4s_v5'
        osType: 'Linux'
        vnetSubnetID: aksSubnetId
      }
    ]
    networkProfile: {
      networkPlugin: 'azure'
      serviceCidr: '10.30.0.0/16'
      dnsServiceIP: '10.30.0.10'
    }
  }
}

output aksClusterName string = aks.name
output aksFqdn string = aks.properties.fqdn
