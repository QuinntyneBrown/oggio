targetScope = 'subscription'

@minLength(1)
@maxLength(32)
param environmentName string
param location string
param administrator string
param administratorId string
// An immutable image reference. 'disabled' creates everything except the app and its jobs.
param image string = 'disabled'
param commit string = ''
// Keep the live revision's traffic when applying the template again.
param liveRevision string = ''
// The registrar and the managed certificate are set up after the first deployment.
param customDomains array = []
@secure()
param adminConfig object = {}
@secure()
param scoringConfig object = {}
// GitHub's OIDC subject includes permanent owner and repository IDs, so a reused name is not trusted.
param repository string = 'QuinntyneBrown@1749159/oggio@1495361467'
param budgetStart string = utcNow('yyyy-MM-01')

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
    commit: commit
    liveRevision: liveRevision
    customDomains: customDomains
    adminConfig: adminConfig
    scoringConfig: scoringConfig
    repository: repository
    budgetStart: budgetStart
    administrator: administrator
    administratorId: administratorId
  }
}

output AZURE_RESOURCE_GROUP string = group.name
output AZURE_SQL_SERVER string = platform.outputs.sqlServer
output API_CLIENT_ID string = platform.outputs.apiId
output JOB_CLIENT_ID string = platform.outputs.jobId
output MIGRATE_CLIENT_ID string = platform.outputs.migrateId
output GITHUB_CLIENT_ID string = platform.outputs.githubId
output OGGIO_ORIGIN string = platform.outputs.origin
