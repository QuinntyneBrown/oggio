# Create or update production. Run in PowerShell 7 after `az login` and `gh auth login`.
# The first run needs an image published by the main branch. Later runs keep the live release.
param([string]$Name = 'prod', [string]$Location = 'canadacentral', [string]$Image, [string]$Commit)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$repo = gh repo view --json nameWithOwner --jq .nameWithOwner
$trusted = gh api "repos/$repo" --jq '"\(.owner.login)@\(.owner.id)/\(.name)@\(.id)"'
$group = "rg-oggio-$Name"
$login = az ad signed-in-user show --query userPrincipalName -o tsv
$principal = az ad signed-in-user show --query id -o tsv
$revision = ''
$start = Get-Date -Format 'yyyy-MM-01'
if ((az group exists -n $group) -eq 'true') {
  $app = az containerapp list -g $group -o json | ConvertFrom-Json | Select-Object -First 1
  if ($app) {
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
$result = az deployment sub create -n "oggio-$Name" -l $Location -f "$PSScriptRoot/main.bicep" -o json --query properties.outputs `
  -p environmentName=$Name location=$Location administrator=$login administratorId=$principal image=$Image commit=$Commit `
  liveRevision=$revision repository=$trusted budgetStart=$start | ConvertFrom-Json
$server = $result.AZURE_SQL_SERVER.value
$serverName = $server.Split('.')[0]
$suffix = $serverName.Substring('oggio-'.Length)

function Invoke-Permissions {
  $token = az account get-access-token --resource https://database.windows.net/ --query accessToken -o tsv
  $text = (Get-Content "$PSScriptRoot/permissions.sql" -Raw).
    Replace('$(ApiClientId)', $result.API_CLIENT_ID.value).Replace('$(JobClientId)', $result.JOB_CLIENT_ID.value).
    Replace('$(MigrateClientId)', $result.MIGRATE_CLIENT_ID.value) -replace '(?m)^GO\s*$', ''
  for ($try = 1; ; $try++) {
    $db = [System.Data.SqlClient.SqlConnection]::new("Server=tcp:$server,1433;Database=oggio;Encrypt=True;Connection Timeout=30")
    $db.AccessToken = $token
    try { $db.Open(); $run = $db.CreateCommand(); $run.CommandText = $text; [void]$run.ExecuteNonQuery(); return }
    # A new firewall rule can take a minute to apply.
    catch { if ($try -ge 12) { throw }; Start-Sleep 10 }
    finally { $db.Dispose() }
  }
}
function Start-Job-AndWait([string]$job, [int]$minutes) {
  $run = az containerapp job start -g $group -n $job --query name -o tsv
  $end = (Get-Date).AddMinutes($minutes)
  do {
    Start-Sleep 5
    $state = az containerapp job execution show -g $group -n $job --job-execution-name $run --query properties.status -o tsv
  } while ($state -notin 'Succeeded', 'Failed', 'Stopped', 'Degraded' -and (Get-Date) -lt $end)
  return $state
}

$ip = (Invoke-RestMethod https://api.ipify.org).Trim()
az sql server firewall-rule create -g $group -s $serverName -n setup --start-ip-address $ip --end-ip-address $ip -o none
try {
  Write-Host 'Setting up the database…'
  Invoke-Permissions
  $state = Start-Job-AndWait "migrate-$suffix" 6
  if ($state -ne 'Succeeded') { throw "Migration $state" }
  Invoke-Permissions
}
finally { az sql server firewall-rule delete -g $group -s $serverName -n setup -o none }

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

Write-Host 'Loading public calendars…'
Write-Host "Discovery: $(Start-Job-AndWait "discover-$suffix" 10)"
Write-Host "Ready: $($result.OGGIO_ORIGIN.value)"
