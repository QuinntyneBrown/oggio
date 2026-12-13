param location string
param tags object
param image string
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
    name: 'GP_S_Gen5'
    tier: 'GeneralPurpose'
    family: 'Gen5'
    capacity: 2
  }
  properties: {
    createMode: 'Default'
    maxSizeBytes: 34359738368
    useFreeLimit: true
    freeLimitExhaustionBehavior: 'AutoPause'
    requestedBackupStorageRedundancy: 'Local'
  }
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
      activeRevisionsMode: 'Single'
      ingress: {
        external: true
        targetPort: 8080
        allowInsecure: false
        transport: 'auto'
      }
      secrets: [
        {
          name: 'telemetry'
          keyVaultUrl: '${vault.properties.vaultUri}secrets/${telemetry.name}'
          identity: apiIdentity.id
        }
      ]
    }
    template: {
      scale: { minReplicas: 0, maxReplicas: 2 }
      containers: [
        {
          name: 'api'
          image: image
          resources: sizing
          env: [
            { name: 'ConnectionStrings__Sql', value: '${connection}${apiIdentity.properties.clientId}' }
            { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', secretRef: 'telemetry' }
          ]
          probes: [
            { type: 'Liveness', httpGet: { path: '/health', port: 8080 }, periodSeconds: 30 }
            { type: 'Readiness', httpGet: { path: '/health', port: 8080 }, periodSeconds: 10 }
          ]
        }
      ]
    }
  }
  dependsOn: [database, firewall, readVault]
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
        cronExpression: '0 10,12,16,21 * * *'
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
          env: [
            { name: 'ConnectionStrings__Sql', value: '${connection}${jobIdentity.properties.clientId}' }
          ]
        }
      ]
    }
  }
  dependsOn: [database, firewall]
}
output sqlServer string = sql.properties.fullyQualifiedDomainName
output apiId string = apiIdentity.properties.clientId
output jobId string = jobIdentity.properties.clientId
output origin string = deployCode ? 'https://${api!.properties.configuration.ingress.fqdn}' : ''
