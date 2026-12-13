targetScope = 'subscription'

@minLength(1)
@maxLength(32)
param environmentName string
param location string
param administrator string
param administratorId string
param image string = 'disabled'

var tags = { 'azd-env-name': environmentName }

resource group 'Microsoft.Resources/resourceGroups@2024-03-01' = {
  name: 'rg-oggio-${environmentName}'
  location: location
  tags: tags
}

module platform 'platform.bicep' = {
  scope: group
  name: 'oggio-platform'
  params: {
    location: location
    tags: tags
    image: image
    administrator: administrator
    administratorId: administratorId
  }
}

output AZURE_RESOURCE_GROUP string = group.name
output AZURE_SQL_SERVER string = platform.outputs.sqlServer
output API_CLIENT_ID string = platform.outputs.apiId
output JOB_CLIENT_ID string = platform.outputs.jobId
output OGGIO_ORIGIN string = platform.outputs.origin
