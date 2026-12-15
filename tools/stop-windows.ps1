# Use the same absolute path as the launching Node process, even if
# PowerShell resolves the working directory differently.
$ErrorActionPreference = 'Stop'
$root = $env:OGGIO_CHECKOUT
if (!$root -or ![IO.Path]::IsPathRooted($root)) { throw 'Missing Oggio checkout path.' }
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

    # Pin the process, then recheck its identity using the same clock and
    # precision as the first CIM snapshot. Never rely on a PID alone.
    $process = Get-Process -Id $entry.ProcessId -ErrorAction SilentlyContinue
    if (!$process -or $process.HasExited) { continue }
    $null = $process.Handle
    $current = Get-CimInstance Win32_Process -Filter "ProcessId=$($entry.ProcessId)"
    if (!$current -or $current.CreationDate -ne $entry.CreationDate -or $current.CommandLine -ne $entry.CommandLine) { continue }
    $owner = Invoke-CimMethod -InputObject $current -MethodName GetOwnerSid
    if ($owner.ReturnValue -ne 0) { throw "Could not verify the owner of Oggio process $($entry.ProcessId)." }
    if ($owner.Sid -ne $user) { continue }
    if ($browser) { $browsers += $process }
    else { $services += $process }
}

# SIGTERM on Windows terminates the Playwright host immediately. Let Chrome
# flush its profile and disconnect the host before stopping any survivors.
if ($env:GITHUB_ACTIONS) {
    Write-Output "Oggio found $($services.Count) services and $($browsers.Count) browsers for this checkout."
}
foreach ($app in $browsers) {
    if (!$app.HasExited -and $app.CloseMainWindow()) { $null = $app.WaitForExit(4000) }
}
foreach ($app in ($browsers + $services)) {
    if ($app.HasExited) { continue }
    $app.Kill()
    if (!$app.WaitForExit(5000)) { throw "Oggio process $($app.Id) did not stop." }
}
