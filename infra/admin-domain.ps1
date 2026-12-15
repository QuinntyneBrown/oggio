# List the DNS records first. Use -Bind after both records have propagated.
param([switch]$Bind)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$group = 'rg-oggio-prod'
$domain = 'admin.oggio.ca'
$apps = @(az containerapp list -g $group -o json | ConvertFrom-Json | Where-Object {
  $_.properties.configuration.ingress.customDomains.name -contains 'oggio.ca'
})
if ($apps.Count -ne 1) { throw 'Expected one production Container App serving oggio.ca.' }
$app = $apps[0]
$ingress = $app.properties.configuration.ingress
$binding = $ingress.customDomains | Where-Object name -eq $domain
if ($binding.bindingType -eq 'SniEnabled') {
  Write-Host "HTTPS is already bound to $domain."
  return
}
if (!$ingress.fqdn -or !$app.properties.customDomainVerificationId) { throw 'Missing public DNS targets.' }
Write-Host "CNAME  admin        $($ingress.fqdn)"
Write-Host "TXT    asuid.admin  $($app.properties.customDomainVerificationId)"
if (!$Bind) { return }

if (!$binding) {
  az containerapp hostname add -g $group -n $app.name --hostname $domain -o none
}
az containerapp hostname bind -g $group -n $app.name --hostname $domain `
  --environment $app.properties.environmentId --validation-method CNAME -o none
$state = az containerapp show -g $group -n $app.name `
  --query "properties.configuration.ingress.customDomains[?name=='$domain'].bindingType" -o tsv
if ($state -ne 'SniEnabled') { throw "HTTPS binding incomplete for $domain." }
Write-Host "HTTPS is bound to $domain."
