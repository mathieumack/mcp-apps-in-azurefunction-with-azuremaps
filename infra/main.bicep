targetScope = 'subscription'

@minLength(1)
@maxLength(64)
@description('Name of the environment — used to generate a short unique hash for all resources.')
param environmentName string

@minLength(1)
@description('Primary Azure region for all resources.')
@allowed([
  'australiaeast'
  'australiasoutheast'
  'brazilsouth'
  'canadacentral'
  'centralindia'
  'centralus'
  'eastasia'
  'eastus'
  'eastus2'
  'eastus2euap'
  'francecentral'
  'germanywestcentral'
  'italynorth'
  'japaneast'
  'koreacentral'
  'northcentralus'
  'northeurope'
  'norwayeast'
  'southafricanorth'
  'southcentralus'
  'southeastasia'
  'southindia'
  'spaincentral'
  'swedencentral'
  'uaenorth'
  'uksouth'
  'ukwest'
  'westcentralus'
  'westeurope'
  'westus'
  'westus2'
  'westus3'
])
@metadata({
  azd: {
    type: 'location'
  }
})
param location string

@description('Optional: override the Azure Maps account name.')
param mapsAccountName string = ''

@description('Optional: override the Function App name.')
param serviceName string = ''

@description('Optional: override the resource group name.')
param resourceGroupName string = ''

@description('Optional: override the storage account name.')
param storageAccountName string = ''

@description('Optional: override the Application Insights name.')
param applicationInsightsName string = ''

@description('Optional: override the App Service Plan name.')
param appServicePlanName string = ''

@description('Optional: override the Log Analytics workspace name.')
param logAnalyticsName string = ''

@description('Optional: override the user-assigned managed identity name.')
param userAssignedIdentityName string = ''

@description('Object ID of the deploying principal — grants storage access for local testing.')
param principalId string = deployer().objectId

var abbrs = loadJsonContent('./abbreviations.json')
var resourceToken = toLower(uniqueString(subscription().id, environmentName, location))
var tags = { 'azd-env-name': environmentName }
var functionAppName = !empty(serviceName) ? serviceName : '${abbrs.webSitesFunctions}${resourceToken}'
var deploymentStorageContainerName = 'app-package-${take(functionAppName, 32)}-${take(toLower(uniqueString(functionAppName, resourceToken)), 7)}'

// ─── Resource Group ───────────────────────────────────────────────────────────
resource rg 'Microsoft.Resources/resourceGroups@2021-04-01' = {
  name: !empty(resourceGroupName) ? resourceGroupName : '${abbrs.resourcesResourceGroups}${environmentName}'
  location: location
  tags: tags
}

// ─── User-Assigned Managed Identity ──────────────────────────────────────────
module userAssignedIdentity 'br/public:avm/res/managed-identity/user-assigned-identity:0.4.1' = {
  name: 'userAssignedIdentity'
  scope: rg
  params: {
    location: location
    tags: tags
    name: !empty(userAssignedIdentityName) ? userAssignedIdentityName : '${abbrs.managedIdentityUserAssignedIdentities}${resourceToken}'
  }
}

// ─── App Service Plan (Flex Consumption) ─────────────────────────────────────
module appServicePlan 'br/public:avm/res/web/serverfarm:0.1.1' = {
  name: 'appserviceplan'
  scope: rg
  params: {
    name: !empty(appServicePlanName) ? appServicePlanName : '${abbrs.webServerFarms}${resourceToken}'
    sku: {
      name: 'FC1'
      tier: 'FlexConsumption'
    }
    reserved: true
    location: location
    tags: tags
  }
}

// ─── Storage Account ──────────────────────────────────────────────────────────
module storage 'br/public:avm/res/storage/storage-account:0.8.3' = {
  name: 'storage'
  scope: rg
  params: {
    name: !empty(storageAccountName) ? storageAccountName : '${abbrs.storageStorageAccounts}${resourceToken}'
    allowBlobPublicAccess: false
    allowSharedKeyAccess: false
    dnsEndpointType: 'Standard'
    publicNetworkAccess: 'Enabled'
    networkAcls: {
      defaultAction: 'Allow'
      bypass: 'AzureServices'
    }
    blobServices: {
      containers: [
        { name: deploymentStorageContainerName }
      ]
    }
    minimumTlsVersion: 'TLS1_2'
    location: location
    tags: tags
    skuName: 'Standard_LRS'
  }
}

// ─── Log Analytics Workspace ──────────────────────────────────────────────────
module logAnalytics 'br/public:avm/res/operational-insights/workspace:0.11.1' = {
  name: '${uniqueString(deployment().name, location)}-loganalytics'
  scope: rg
  params: {
    name: !empty(logAnalyticsName) ? logAnalyticsName : '${abbrs.operationalInsightsWorkspaces}${resourceToken}'
    location: location
    tags: tags
    dataRetention: 30
  }
}

// ─── Application Insights ────────────────────────────────────────────────────
module monitoring 'br/public:avm/res/insights/component:0.6.0' = {
  name: '${uniqueString(deployment().name, location)}-appinsights'
  scope: rg
  params: {
    name: !empty(applicationInsightsName) ? applicationInsightsName : '${abbrs.insightsComponents}${resourceToken}'
    location: location
    tags: tags
    workspaceResourceId: logAnalytics.outputs.resourceId
    disableLocalAuth: true
  }
}

// ─── RBAC Role Assignments ───────────────────────────────────────────────────
module rbac 'app/rbac.bicep' = {
  name: 'rbacAssignments'
  scope: rg
  params: {
    storageAccountName: storage.outputs.name
    appInsightsName: monitoring.outputs.name
    managedIdentityPrincipalId: userAssignedIdentity.outputs.principalId
    userIdentityPrincipalId: principalId
    enableBlob: true
    enableQueue: true
    enableTable: false
    allowUserIdentityPrincipal: true
  }
}

// ─── Azure Maps Account ──────────────────────────────────────────────────────
module maps 'app/maps.bicep' = {
  name: 'azureMaps'
  scope: rg
  params: {
    name: !empty(mapsAccountName) ? mapsAccountName : '${abbrs.mapsAccounts}${resourceToken}'
    location: 'westeurope' // Azure Maps is only available in these regions : 'westcentralus,global,westus2,eastus,westeurope,northeurope'
    tags: tags
  }
}

// ─── Function App ─────────────────────────────────────────────────────────────
module functionApp 'app/api.bicep' = {
  name: 'functionApp'
  scope: rg
  params: {
    name: functionAppName
    serviceName: 'mcp'
    location: location
    tags: tags
    applicationInsightsName: monitoring.outputs.name
    appServicePlanId: appServicePlan.outputs.resourceId
    runtimeName: 'dotnet-isolated'
    runtimeVersion: '10.0'
    storageAccountName: storage.outputs.name
    deploymentStorageContainerName: deploymentStorageContainerName
    identityId: userAssignedIdentity.outputs.resourceId
    identityClientId: userAssignedIdentity.outputs.clientId
    enableBlob: true
    enableQueue: true
    enableTable: false
    appSettings: {
      AzureMaps__ApiKey: maps.outputs.primaryKey
    }
  }
}

// ─── Outputs ──────────────────────────────────────────────────────────────────
output APPLICATIONINSIGHTS_CONNECTION_STRING string = monitoring.outputs.connectionString
output AZURE_LOCATION string = location
output AZURE_TENANT_ID string = tenant().tenantId
output AZURE_FUNCTION_NAME string = functionApp.outputs.SERVICE_API_NAME
output SERVICE_MCP_NAME string = functionApp.outputs.SERVICE_API_NAME
output SERVICE_MCP_DEFAULT_HOSTNAME string = functionApp.outputs.SERVICE_MCP_DEFAULT_HOSTNAME
output SERVICE_MCP_ENDPOINT_URL string = 'https://${functionApp.outputs.SERVICE_MCP_DEFAULT_HOSTNAME}/runtime/webhooks/mcp'
output AZURE_MAPS_ACCOUNT_NAME string = maps.outputs.mapsAccountName
