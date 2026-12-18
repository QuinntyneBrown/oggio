# Create or update production. Run in PowerShell 7 after `az login` and `gh auth login`.
# The first run needs an image published by the main branch. Later runs keep the live release.
param([string]$Name = 'prod', [string]$Location = 'canadacentral', [string]$Image, [string]$Commit, [switch]$PermissionsOnly)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$group = "rg-oggio-$Name"
if ($PermissionsOnly) {
  $result = az deployment sub show -n "oggio-$Name" -o json --query properties.outputs | ConvertFrom-Json
  if ($result.AZURE_RESOURCE_GROUP.value -ne $group) { throw 'Unexpected deployment. Check the subscription and environment name.' }
} else {
  $repo = gh repo view --json nameWithOwner --jq .nameWithOwner
  $trusted = gh api "repos/$repo" --jq '"\(.owner.login)@\(.owner.id)/\(.name)@\(.id)"'
  $login = az ad signed-in-user show --query userPrincipalName -o tsv
  $principal = az ad signed-in-user show --query id -o tsv
  $revision = ''
  $domains = @()
  $admin = @{ env = @(); secrets = @() }
  $start = Get-Date -Format 'yyyy-MM-01'
  if ((az group exists -n $group) -eq 'true') {
    $app = az containerapp list -g $group -o json | ConvertFrom-Json | Select-Object -First 1
    if ($app) {
      # Certificate bindings and the optional login configuration are added after initial setup.
      $domains = @($app.properties.configuration.ingress.customDomains | Where-Object name)
      # These features are configured on the live app, not in the template. Keep every one of them.
      $admin.env = @($app.properties.template.containers[0].env |
        Where-Object { $_.name -match '^(Admin|Accounts|Email|Export|Images|Push|Share)__' })
      foreach ($setting in $admin.env) {
        if ($setting.name -in 'Admin__Google__ClientSecret', 'Admin__Smtp__Password', 'Accounts__Google__ClientSecret', 'Email__Smtp__Password', 'Email__UnsubscribeKey', 'Images__Gemini__ApiKey', 'Push__PrivateKey' -and !$setting.secretRef) {
          throw "Use a Key Vault reference for $($setting.name)."
        }
        if (!$setting.secretRef) { continue }
        $secret = $app.properties.configuration.secrets | Where-Object name -eq $setting.secretRef
        if (!$secret.keyVaultUrl) { throw "Missing Key Vault reference for $($setting.name)." }
        if ($secret.name -notin $admin.secrets.name) {
          $admin.secrets += @{ name = $secret.name; keyVaultUrl = $secret.keyVaultUrl }
        }
      }
      $route = $app.properties.configuration.ingress.traffic | Where-Object weight -eq 100
      $revision = $route.revisionName ?? $app.properties.latestReadyRevisionName
      $live = (az containerapp revision show -g $group -n $app.name --revision $revision -o json | ConvertFrom-Json).properties.template.containers[0]
      $Image = $live.image
      $Commit = ($live.env | Where-Object name -eq 'OGGIO_COMMIT').value
    }
    # Azure does not allow a budget's start date to change.
    $budget = az rest --method get --url "https://management.azure.com/subscriptions/$(az account show --query id -o tsv)/resourceGroups/$group/providers/Microsoft.Consumption/budgets?api-version=2023-11-01" -o json | ConvertFrom-Json
    if ($budget.value) { $start = ([datetime]$budget.value[0].properties.timePeriod.startDate).ToUniversalTime().ToString('yyyy-MM-01') }
  }
  if (-not $Image -or -not $Commit) { throw 'Give -Image and -Commit for the first setup.' }

  Write-Host 'Creating Azure resources…'
  $params = New-TemporaryFile
  try {
    @{ customDomains = @{ value = $domains }; adminConfig = @{ value = $admin } } |
      ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $params.FullName -Encoding utf8
    $result = az deployment sub create -n "oggio-$Name" -l $Location -f "$PSScriptRoot/main.bicep" -o json --query properties.outputs `
      -p "@$($params.FullName)" environmentName=$Name location=$Location administrator=$login administratorId=$principal `
      image=$Image commit=$Commit liveRevision=$revision repository=$trusted budgetStart=$start | ConvertFrom-Json
  }
  finally { Remove-Item -LiteralPath $params.FullName }
}
$server = $result.AZURE_SQL_SERVER.value
$serverName = $server.Split('.')[0]
$suffix = $serverName.Substring('oggio-'.Length)

function Read-Names($command) {
  $reader = $command.ExecuteReader()
  try { while ($reader.Read()) { $reader.GetString(0) } }
  finally { $reader.Dispose() }
}
# -Check fails when a table was left out: by a missing migration, a missing grant or an old checkout.
function Invoke-Permissions([switch]$Check) {
  $token = az account get-access-token --resource https://database.windows.net/ --query accessToken -o tsv
  $roles = Get-Content "$PSScriptRoot/transfer-roles.sql" -Raw
  $text = ((Get-Content "$PSScriptRoot/permissions.sql" -Raw) + "`nGO`n" + $roles).
    Replace('$(ApiClientId)', $result.API_CLIENT_ID.value).Replace('$(JobClientId)', $result.JOB_CLIENT_ID.value).
    Replace('$(MigrateClientId)', $result.MIGRATE_CLIENT_ID.value)
  for ($try = 1; ; $try++) {
    $db = [System.Data.SqlClient.SqlConnection]::new("Server=tcp:$server,1433;Database=oggio;Encrypt=True;Connection Timeout=30")
    $db.AccessToken = $token
    try {
      $db.Open()
      $run = $db.CreateCommand()
      foreach ($batch in ($text -split '(?m)^GO\s*$')) {
        if ($batch.Trim()) { $run.CommandText = $batch; [void]$run.ExecuteNonQuery() }
      }
      if (!$Check) { return }
      $run.CommandText = Get-Content "$PSScriptRoot/tables-without-grants.sql" -Raw
      $ungranted = Read-Names $run
      $run.CommandText = 'SELECT name FROM sys.objects'
      $present = Read-Names $run
    }
    # A new firewall rule can take a minute to apply.
    catch { if ($try -ge 12) { throw }; Start-Sleep 10; continue }
    finally { $db.Dispose() }
    $absent = @([regex]::Matches($text, "OBJECT_ID\('dbo\.(\w+)'\) IS NOT NULL") | ForEach-Object { $_.Groups[1].Value } |
      Where-Object { $_ -notin $present })
    if ($absent) { throw "Not in the database yet: $($absent -join ', '). Release the migration, then run this again." }
    if ($ungranted) { throw "No grant for: $($ungranted -join ', '). Pull main, then run this again." }
    Write-Host 'Every table has its grants.'
    return
  }
}
# $arguments replaces the container's arguments for one run. The start API replaces the whole container, so the
# override carries the job's own image, command and settings, or the run would start without its database.
function Start-Job-AndWait([string]$job, [int]$minutes, [string[]]$arguments = @()) {
  $url = "https://management.azure.com/subscriptions/$(az account show --query id -o tsv)/resourceGroups/$group/providers/Microsoft.App/jobs/$job"
  $body = New-TemporaryFile
  try {
    $start = @{}
    if ($arguments) {
      $container = az rest --method get --url "$url`?api-version=2024-03-01" --query 'properties.template.containers[0]' -o json | ConvertFrom-Json
      $container.args = $arguments
      $start = @{ containers = @($container) }
    }
    $start | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $body.FullName -Encoding utf8
    $run = az rest --method post --url "$url/start?api-version=2024-03-01" --body "@$($body.FullName)" --query name -o tsv
  }
  finally { Remove-Item -LiteralPath $body.FullName }
  $end = (Get-Date).AddMinutes($minutes)
  do {
    Start-Sleep 5
    $state = az containerapp job execution show -g $group -n $job --job-execution-name $run --query properties.status -o tsv
  } while ($state -notin 'Succeeded', 'Failed', 'Stopped', 'Degraded' -and (Get-Date) -lt $end)
  return $state
}

$ip = (Invoke-RestMethod https://api.ipify.org).Trim()
$rule = 'setup-' + [guid]::NewGuid().ToString('N')
az sql server firewall-rule create -g $group -s $serverName -n $rule --start-ip-address $ip --end-ip-address $ip -o none
try {
  Write-Host 'Setting up the database…'
  Invoke-Permissions -Check:$PermissionsOnly
  if ($PermissionsOnly) { return }
  $state = Start-Job-AndWait "migrate-$suffix" 6
  if ($state -ne 'Succeeded') { throw "Migration $state" }
  Invoke-Permissions -Check
}
finally { az sql server firewall-rule delete -g $group -s $serverName -n $rule -o none }

Write-Host 'Connecting GitHub…'
'{"deployment_branch_policy":{"protected_branches":false,"custom_branch_policies":true}}' | gh api -X PUT "repos/$repo/environments/production" --input - --silent
$branches = gh api "repos/$repo/environments/production/deployment-branch-policies" --jq '.branch_policies[].name'
if ($branches -notcontains 'main') { gh api "repos/$repo/environments/production/deployment-branch-policies" -f name=main --silent }
gh variable set AZURE_TENANT_ID --body (az account show --query tenantId -o tsv)
gh variable set AZURE_SUBSCRIPTION_ID --body (az account show --query id -o tsv)
gh variable set AZURE_RESOURCE_GROUP --body $group
gh variable set OGGIO_SUFFIX --body $suffix
gh variable set OGGIO_ORIGIN --body $result.OGGIO_ORIGIN.value
# This turns on automatic releases.
gh variable set AZURE_CLIENT_ID --body $result.GITHUB_CLIENT_ID.value

Write-Host 'Loading events from public sources…'
Write-Host "Discovery: $(Start-Job-AndWait "discover-$suffix" 10)"
# L2-318: a one-off pass that embeds every stored event, so "You may also like" has them all at once.
# Each scheduled discovery run then embeds only what changed.
Write-Host 'Embedding events for recommendations…'
Write-Host "Embeddings: $(Start-Job-AndWait "discover-$suffix" 10 @('/job/Oggio.Discovery.dll', '--embed-events'))"
Write-Host "Ready: $($result.OGGIO_ORIGIN.value)"
