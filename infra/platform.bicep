param location string
param tags object
param image string
param commit string
param liveRevision string
param customDomains array
@secure()
param adminConfig object
// Licensed feeds and the rating service. The nightly score job exists only once they are supplied.
@secure()
param scoringConfig object = {}
param repository string
param budgetStart string
param administrator string
param administratorId string
var suffix = uniqueString(resourceGroup().id)
var deployCode = image != 'disabled' && !empty(image)
var dbName = 'oggio'

resource sql 'Microsoft.Sql/servers@2023-08-01' = {
  name: 'oggio-${suffix}'
  location: location
  tags: tags
  properties: {
    version: '12.0'
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
    administrators: {
      administratorType: 'ActiveDirectory'
      principalType: 'User'
      azureADOnlyAuthentication: true
      tenantId: tenant().tenantId
      login: administrator
      sid: administratorId
    }
  }
}

resource firewall 'Microsoft.Sql/servers/firewallRules@2023-08-01' = {
  parent: sql
  name: 'AllowAzureServices'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

resource database 'Microsoft.Sql/servers/databases@2023-08-01' = {
  parent: sql
  name: dbName
  location: location
  tags: tags
  sku: {
    name: 'S0'
    tier: 'Standard'
  }
  properties: {
    createMode: 'Default'
    maxSizeBytes: 268435456000
    requestedBackupStorageRedundancy: 'Local'
  }
}

resource backups 'Microsoft.Sql/servers/databases/backupShortTermRetentionPolicies@2023-08-01' = {
  parent: database
  name: 'default'
  properties: { retentionDays: 14 }
}

resource apiIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: 'oggio-api-${suffix}'
  location: location
  tags: tags
}
resource jobIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: 'oggio-job-${suffix}'
  location: location
  tags: tags
}
resource migrateIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: 'oggio-migrate-${suffix}'
  location: location
  tags: tags
}
resource githubIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: 'oggio-github-${suffix}'
  location: location
  tags: tags
}
// Only jobs in this repository's production environment can sign in. GitHub limits it to main.
resource githubTrust 'Microsoft.ManagedIdentity/userAssignedIdentities/federatedIdentityCredentials@2023-01-31' = {
  parent: githubIdentity
  name: 'production'
  properties: {
    issuer: 'https://token.actions.githubusercontent.com'
    subject: 'repo:${repository}:environment:production'
    audiences: ['api://AzureADTokenExchange']
  }
}

resource logs 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: 'logs-${suffix}'
  location: location
  tags: tags
  properties: {
    sku: { name: 'PerGB2018' }
    retentionInDays: 30
  }
}

resource insights 'Microsoft.Insights/components@2020-02-02' = {
  name: 'oggio-${suffix}'
  location: location
  tags: tags
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logs.id
    IngestionMode: 'LogAnalytics'
  }
}

resource vault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: 'oggio-${suffix}'
  location: location
  tags: tags
  properties: {
    sku: { name: 'standard', family: 'A' }
    tenantId: tenant().tenantId
    enableRbacAuthorization: true
    enableSoftDelete: true
  }
}

resource telemetry 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  name: 'telemetry'
  parent: vault
  properties: { value: insights.properties.ConnectionString }
}
var reader = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '4633458b-17de-408a-b874-0445c86b69e6')
resource readVault 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(vault.id, apiIdentity.id, reader)
  scope: vault
  properties: {
    roleDefinitionId: reader
    principalId: apiIdentity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

// The score job reads the rating credential from the same vault.
resource jobReadsVault 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (!empty(scoringConfig)) {
  name: guid(vault.id, jobIdentity.id, reader)
  scope: vault
  properties: {
    roleDefinitionId: reader
    principalId: jobIdentity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

// L2-318: vectors of public event text for "You may also like". Keys are off: the API and the jobs sign in with
// their own identities. Only event text is ever sent (L2-323).
resource openai 'Microsoft.CognitiveServices/accounts@2024-10-01' = {
  name: 'oai-${suffix}'
  location: location
  tags: tags
  kind: 'OpenAI'
  sku: { name: 'S0' }
  properties: {
    customSubDomainName: 'oai-${suffix}'
    disableLocalAuth: true
    publicNetworkAccess: 'Enabled'
  }
}

// Capacity is thousands of tokens a minute. A run embeds at most a few thousand short texts.
// Canada Central sells this model only as GlobalStandard: the account and its data stay in the region, and Azure
// may process a request in another one. Only public event text is sent (L2-323).
resource embeddingModel 'Microsoft.CognitiveServices/accounts/deployments@2024-10-01' = {
  parent: openai
  name: 'text-embedding-3-small'
  sku: { name: 'GlobalStandard', capacity: 120 }
  properties: {
    model: { format: 'OpenAI', name: 'text-embedding-3-small', version: '1' }
  }
}

var openAiUser = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '5e0bd9bd-7b93-4f28-af87-19fc36ad61bd')
// The API embeds an event that has no vector yet, such as one more than 30 days away.
resource apiEmbeds 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(openai.id, apiIdentity.id, openAiUser)
  scope: openai
  properties: {
    roleDefinitionId: openAiUser
    principalId: apiIdentity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

resource jobEmbeds 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(openai.id, jobIdentity.id, openAiUser)
  scope: openai
  properties: {
    roleDefinitionId: openAiUser
    principalId: jobIdentity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

var embeddings = [
  { name: 'Embeddings__Endpoint', value: openai.properties.endpoint }
  { name: 'Embeddings__Deployment', value: embeddingModel.name }
]

resource environment 'Microsoft.App/managedEnvironments@2025-01-01' = {
  name: 'cae-${suffix}'
  location: location
  tags: tags
  properties: {
    workloadProfiles: [{ name: 'Consumption', workloadProfileType: 'Consumption' }]
  }
}

var connection = 'Server=tcp:${sql.properties.fullyQualifiedDomainName},1433;Database=${dbName};Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;Authentication=Active Directory Managed Identity;User Id='
var sizing = { cpu: json('0.25'), memory: '0.5Gi' }
var discoveryCron = '0 10,12,16,21 * * *'
var scoringCron = '0 8 * * *'
resource api 'Microsoft.App/containerApps@2025-01-01' = if (deployCode) {
  name: 'oggio-${suffix}'
  location: location
  tags: tags
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${apiIdentity.id}': {} }
  }
  properties: {
    environmentId: environment.id
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: 'Multiple'
      ingress: {
        external: true
        targetPort: 8080
        allowInsecure: false
        transport: 'auto'
        customDomains: customDomains
        traffic: [empty(liveRevision) ? { latestRevision: true, weight: 100 } : { revisionName: liveRevision, weight: 100 }]
      }
      secrets: concat([
        {
          name: 'telemetry'
          keyVaultUrl: '${vault.properties.vaultUri}secrets/${telemetry.name}'
          identity: apiIdentity.id
        }
      // Admin's "Re-score now" reads the same scoring settings as the nightly job.
      ], map(concat(adminConfig.?secrets ?? [], scoringConfig.?secrets ?? []), secret => {
        name: secret.name
        keyVaultUrl: secret.keyVaultUrl
        identity: apiIdentity.id
      }))
    }
    template: {
      scale: { minReplicas: 1, maxReplicas: 2 }
      containers: [
        {
          name: 'api'
          image: image
          resources: sizing
          env: concat([
            { name: 'ConnectionStrings__Sql', value: '${connection}${apiIdentity.properties.clientId}' }
            { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', secretRef: 'telemetry' }
            { name: 'OGGIO_COMMIT', value: commit }
            { name: 'Jobs__Discovery', value: discovery.id }
            { name: 'Jobs__Identity', value: apiIdentity.properties.clientId }
            { name: 'Jobs__Schedule', value: discoveryCron }
            { name: 'Jobs__Scoring', value: empty(scoringConfig) ? '' : scoringCron }
            { name: 'Embeddings__ClientId', value: apiIdentity.properties.clientId }
            { name: 'Collections__Enabled', value: 'true' }
          ], embeddings, adminConfig.?env ?? [], scoringConfig.?env ?? [])
          probes: [
            { type: 'Startup', httpGet: { path: '/health', port: 8080 }, periodSeconds: 2, failureThreshold: 10 }
            { type: 'Liveness', httpGet: { path: '/health', port: 8080 }, periodSeconds: 30 }
            { type: 'Readiness', httpGet: { path: '/health', port: 8080 }, periodSeconds: 10 }
          ]
        }
      ]
    }
  }
  dependsOn: [database, firewall, readVault, apiEmbeds]
}

resource discovery 'Microsoft.App/jobs@2025-01-01' = if (deployCode) {
  name: 'discover-${suffix}'
  location: location
  tags: tags
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${jobIdentity.id}': {} }
  }
  properties: {
    environmentId: environment.id
    workloadProfileName: 'Consumption'
    configuration: {
      triggerType: 'Schedule'
      replicaTimeout: 480
      replicaRetryLimit: 0
      scheduleTriggerConfig: {
        cronExpression: discoveryCron
        parallelism: 1
        replicaCompletionCount: 1
      }
    }
    template: {
      containers: [
        {
          name: 'discovery'
          image: image
          command: ['dotnet']
          args: ['/job/Oggio.Discovery.dll']
          resources: sizing
          env: concat([
            { name: 'OGGIO_COMMIT', value: commit }
            { name: 'ConnectionStrings__Sql', value: '${connection}${jobIdentity.properties.clientId}' }
            { name: 'Embeddings__ClientId', value: jobIdentity.properties.clientId }
          ], embeddings)
        }
      ]
    }
  }
  dependsOn: [database, firewall, jobEmbeds]
}

// Re-score every upcoming event once a night, apart from the web application (L2-124). 08:00 UTC is before dawn in Toronto.
resource score 'Microsoft.App/jobs@2025-01-01' = if (deployCode && !empty(scoringConfig)) {
  name: 'score-${suffix}'
  location: location
  tags: tags
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${jobIdentity.id}': {} }
  }
  properties: {
    environmentId: environment.id
    workloadProfileName: 'Consumption'
    configuration: {
      triggerType: 'Schedule'
      replicaTimeout: 480
      replicaRetryLimit: 0
      scheduleTriggerConfig: {
        cronExpression: scoringCron
        parallelism: 1
        replicaCompletionCount: 1
      }
      secrets: map(scoringConfig.?secrets ?? [], secret => {
        name: secret.name
        keyVaultUrl: secret.keyVaultUrl
        identity: jobIdentity.id
      })
    }
    template: {
      containers: [
        {
          name: 'score'
          image: image
          command: ['dotnet']
          args: ['/job/Oggio.Discovery.dll', '--score-events']
          resources: sizing
          env: concat([
            { name: 'OGGIO_COMMIT', value: commit }
            { name: 'ConnectionStrings__Sql', value: '${connection}${jobIdentity.properties.clientId}' }
            { name: 'Embeddings__ClientId', value: jobIdentity.properties.clientId }
          ], embeddings, scoringConfig.?env ?? [])
        }
      ]
    }
  }
  dependsOn: [database, firewall, jobReadsVault, jobEmbeds]
}

resource startDiscovery 'Microsoft.Authorization/roleDefinitions@2022-04-01' = {
  name: guid(resourceGroup().id, 'oggio-start-discovery')
  properties: {
    roleName: 'Oggio discovery operator ${suffix}'
    type: 'CustomRole'
    assignableScopes: [resourceGroup().id]
    permissions: [
      {
        actions: [
          'Microsoft.App/jobs/read'
          'Microsoft.App/jobs/executions/read'
          'Microsoft.App/jobs/start/action'
        ]
      }
    ]
  }
}
resource discoveryOperator 'Microsoft.Authorization/roleAssignments@2022-04-01' = if (deployCode) {
  name: guid(discovery.id, apiIdentity.id, startDiscovery.id)
  scope: discovery
  properties: {
    roleDefinitionId: startDiscovery.id
    principalId: apiIdentity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

resource migrate 'Microsoft.App/jobs@2025-01-01' = if (deployCode) {
  name: 'migrate-${suffix}'
  location: location
  tags: tags
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: { '${migrateIdentity.id}': {} }
  }
  properties: {
    environmentId: environment.id
    workloadProfileName: 'Consumption'
    configuration: {
      triggerType: 'Manual'
      replicaTimeout: 300
      replicaRetryLimit: 0
      manualTriggerConfig: { parallelism: 1, replicaCompletionCount: 1 }
    }
    template: {
      containers: [
        {
          name: 'migrate'
          image: image
          command: ['dotnet']
          args: ['/job/Oggio.Discovery.dll', '--migrate']
          resources: sizing
          env: [
            { name: 'ConnectionStrings__Sql', value: '${connection}${migrateIdentity.properties.clientId}' }
          ]
        }
      ]
    }
  }
  dependsOn: [database, firewall]
}

// Releases change images and traffic only. Starting the migration job also lends its schema access.
resource releaser 'Microsoft.Authorization/roleDefinitions@2022-04-01' = {
  name: guid(resourceGroup().id, 'oggio-releaser')
  properties: {
    roleName: 'Oggio releaser ${suffix}'
    description: 'Release an Oggio image to its existing app and jobs.'
    type: 'CustomRole'
    assignableScopes: [resourceGroup().id]
    permissions: [
      {
        actions: [
          'Microsoft.App/containerApps/read'
          'Microsoft.App/containerApps/write'
          'Microsoft.App/containerApps/revisions/read'
          'Microsoft.App/containerApps/revisions/deactivate/action'
          'Microsoft.App/jobs/read'
          'Microsoft.App/jobs/write'
          'Microsoft.App/jobs/start/action'
          'Microsoft.App/jobs/execution/read'
          'Microsoft.App/jobs/executions/read'
          'Microsoft.App/managedEnvironments/read'
          'Microsoft.App/managedEnvironments/join/action'
          'Microsoft.ManagedIdentity/userAssignedIdentities/read'
          'Microsoft.ManagedIdentity/userAssignedIdentities/assign/action'
        ]
      }
    ]
  }
}
resource release 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(resourceGroup().id, githubIdentity.id, releaser.id)
  properties: {
    roleDefinitionId: releaser.id
    principalId: githubIdentity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

// Notify subscription owners without storing an address in this repository.
resource owners 'Microsoft.Insights/actionGroups@2023-01-01' = {
  name: 'oggio-owners-${suffix}'
  location: 'global'
  tags: tags
  properties: {
    groupShortName: 'oggio'
    enabled: true
    armRoleReceivers: [
      { name: 'owners', roleId: '8e3af657-a8ff-443c-a75c-2fe8c4bcb635', useCommonAlertSchema: true }
    ]
  }
}
resource busyDatabase 'Microsoft.Insights/metricAlerts@2018-03-01' = {
  name: 'oggio-sql-load-${suffix}'
  location: 'global'
  tags: tags
  properties: {
    description: 'SQL has used over 80% of its capacity for 15 minutes. Consider S1.'
    severity: 2
    enabled: true
    scopes: [database.id]
    evaluationFrequency: 'PT5M'
    windowSize: 'PT15M'
    criteria: {
      'odata.type': 'Microsoft.Azure.Monitor.SingleResourceMultipleMetricCriteria'
      allOf: [
        {
          criterionType: 'StaticThresholdCriterion'
          name: 'dtu'
          metricName: 'dtu_consumption_percent'
          operator: 'GreaterThan'
          threshold: 80
          timeAggregation: 'Average'
        }
      ]
    }
    actions: [{ actionGroupId: owners.id }]
  }
}
resource budget 'Microsoft.Consumption/budgets@2023-11-01' = {
  name: 'oggio-monthly'
  properties: {
    category: 'Cost'
    amount: 40
    timeGrain: 'Monthly'
    timePeriod: { startDate: budgetStart }
    notifications: {
      half: { enabled: true, operator: 'GreaterThan', threshold: 60, thresholdType: 'Actual', contactEmails: [], contactRoles: ['Owner'] }
      forecast: { enabled: true, operator: 'GreaterThan', threshold: 100, thresholdType: 'Forecasted', contactEmails: [], contactRoles: ['Owner'] }
    }
  }
}

output migrateId string = migrateIdentity.properties.clientId
output githubId string = githubIdentity.properties.clientId
output sqlServer string = sql.properties.fullyQualifiedDomainName
output apiId string = apiIdentity.properties.clientId
output jobId string = jobIdentity.properties.clientId
output origin string = deployCode ? 'https://${api!.properties.configuration.ingress.fqdn}' : ''
