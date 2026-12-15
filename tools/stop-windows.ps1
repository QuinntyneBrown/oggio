# Called with the checkout root as the working directory. Match the absolute
# arguments supplied by local.mjs, including the dedicated Chrome profile.
$ErrorActionPreference = 'Stop'
$root = (Get-Location).Path
$api = Join-Path $root 'backend\src\Oggio.Api\bin\Debug\net10.0\Oggio.Api.dll'
$calendar = Join-Path $root 'backend\src\Oggio.Discovery\bin\Debug\net10.0\Oggio.Discovery.dll'
$angular = Join-Path $root 'frontend\node_modules\@angular\cli\bin\ng.js'
$proxy = Join-Path $root '.oggio\proxy.json'
$launcher = Join-Path $root 'tools\local.mjs'
$profile = '--user-data-dir=' + (Join-Path $root '.oggio\chrome')
$user = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value

$filter = "Name='dotnet.exe' OR Name='node.exe' OR Name='chrome.exe' OR Name='chromium.exe'"
$services = @()
$browsers = @()
foreach ($entry in Get-CimInstance Win32_Process -Filter $filter) {
    if (!$entry.CommandLine -or $entry.CommandLine.IndexOf($root, [StringComparison]::OrdinalIgnoreCase) -lt 0) {
        continue
    }
    # Node quotes the entire argument when a path contains spaces.
    $argv = @([regex]::Matches($entry.CommandLine, '"[^"]*"|\S+') | ForEach-Object { $_.Value.Trim('"') })
    $browser = $entry.Name -in 'chrome.exe','chromium.exe' -and $argv -contains $profile -and !($argv -match '^--type=')
    $hostProcess = $entry.Name -eq 'node.exe' -and $argv[1] -eq $launcher -and $argv[2] -eq 'browser'
    $frontend = $entry.Name -eq 'node.exe' -and $argv[1] -eq $angular -and $argv[2] -eq 'serve' -and
        $argv[3] -eq 'oggio' -and $argv -contains $proxy
    $backend = $entry.Name -eq 'dotnet.exe' -and $argv[1] -eq $api -and $argv -contains '--LocalCalendarRefresh'
    $watch = $entry.Name -eq 'dotnet.exe' -and $argv[1] -eq $calendar -and $argv[2] -eq '--watch'
    if (!($browser -or $hostProcess -or $frontend -or $backend -or $watch)) { continue }

    # Keep a handle to this process so a recycled PID cannot target another app.
    $process = Get-Process -Id $entry.ProcessId -ErrorAction SilentlyContinue
    if (!$process -or $process.HasExited) { continue }
    $null = $process.Handle
    if ($process.StartTime -gt $entry.CreationDate.AddMilliseconds(1)) { continue }
    if ((Invoke-CimMethod -InputObject $entry -MethodName GetOwnerSid).Sid -ne $user) { continue }
    if ($browser) { $browsers += $process }
    else { $services += $process }
}

# SIGTERM on Windows terminates the Playwright host immediately. Let Chrome
# flush its profile and disconnect the host before stopping any survivors.
foreach ($app in $browsers) {
    if (!$app.HasExited -and $app.CloseMainWindow()) { $null = $app.WaitForExit(4000) }
}
foreach ($app in ($browsers + $services)) {
    if ($app.HasExited) { continue }
    $app.Kill()
    if (!$app.WaitForExit(5000)) { throw "Oggio process $($app.Id) did not stop." }
}
