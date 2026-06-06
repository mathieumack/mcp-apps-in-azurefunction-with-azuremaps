param name string

@description('Primary location for all resources.')
param location string = resourceGroup().location

param tags object = {}

resource mapsAccount 'Microsoft.Maps/accounts@2025-10-01-preview' = {
  name: name
  location: location
  tags: tags
  sku: {
    name: 'G2'
    tier: 'Standard'
  }
  kind: 'Gen2'
  identity: {
    type: 'None'
  }
  properties: {
    disableLocalAuth: false
    cors: {
      corsRules: [
        {
          allowedOrigins: [
            '*'
          ]
        }
      ]
    }
    publicNetworkAccess: 'enabled'
    locations: []
  }
}

output mapsAccountName string = mapsAccount.name
@secure()
output primaryKey string = mapsAccount.listKeys().primaryKey
