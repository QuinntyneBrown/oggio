# Builds this checkout's og tool and installs it for the current user (L2-254).
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$package = 'Oggio.Cli'

function Stop-Install([string]$step, [string]$fix) {
    [Console]::Error.WriteLine("install-og: $step")
    [Console]::Error.WriteLine("$fix Then run ./install-og.ps1 again.")
    exit 1
}

if (-not (Get-Command dotnet -CommandType Application -ErrorAction SilentlyContinue)) {
    Stop-Install 'The .NET SDK was not found.' "Install the .NET SDK named in $root\global.json and put dotnet on PATH."
}

$home_ = if ($env:DOTNET_CLI_HOME) { $env:DOTNET_CLI_HOME } else { [Environment]::GetFolderPath('UserProfile') }
$tools = Join-Path $home_ '.dotnet\tools'
$launcher = Join-Path $tools 'og.exe'
$work = Join-Path ([IO.Path]::GetTempPath()) ("og-install-" + [Guid]::NewGuid().ToString('N'))
$savedPackages = $env:NUGET_PACKAGES
Push-Location $root
try {
    dotnet --version *> $null
    if ($LASTEXITCODE -ne 0) { Stop-Install 'The .NET SDK this repository needs was not found.' "Install the .NET SDK version named in $root\global.json." }

    # Never replace a command that belongs to someone else.
    $listed = @(dotnet tool list --global)
    if ($LASTEXITCODE -ne 0) { Stop-Install 'Listing your .NET tools failed.' 'Run dotnet tool list --global and fix what it reports.' }
    $installed = $null
    foreach ($line in $listed) {
        $columns = -split $line
        if ($columns.Count -lt 3) { continue }
        if ($columns[0] -eq $package) { $installed = $columns[1] }
        elseif (($columns[2..($columns.Count - 1)] -join '' -split ',') -contains 'og') {
            Stop-Install "Another og command is installed by the .NET tool $($columns[0])." "Run dotnet tool uninstall --global $($columns[0]) if you no longer need it."
        }
    }
    foreach ($command in @(Get-Command og -All -ErrorAction SilentlyContinue)) {
        if (-not ($installed -and $command.Source -eq $launcher)) {
            $where = if ($command.Source) { $command.Source } else { "$($command.CommandType) $($command.Name)" }
            Stop-Install "Another og command exists: $where." 'Remove or rename it, or take it off PATH.'
        }
    }

    New-Item -ItemType Directory -Path $work | Out-Null
    $feed = Join-Path $work 'feed'
    dotnet pack backend/src/Oggio.Cli -c Release -o $feed -p:RestoreLockedMode=true --nologo
    if ($LASTEXITCODE -ne 0) { Stop-Install 'Packing failed. Your installed og is unchanged.' 'Fix the build errors above.' }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $nupkg = @(Get-ChildItem $feed -Filter *.nupkg)[0].FullName
    $zip = [IO.Compression.ZipFile]::OpenRead($nupkg)
    try {
        $entry = $zip.Entries | Where-Object { $_.FullName -like '*.nuspec' } | Select-Object -First 1
        $reader = New-Object IO.StreamReader($entry.Open())
        try { $version = ([xml]$reader.ReadToEnd()).package.metadata.version } finally { $reader.Dispose() }
    } finally { $zip.Dispose() }

    # Only the new package is a source, and a private cache keeps an older build of the same version out.
    $config = Join-Path $work 'nuget.config'
    Set-Content $config '<configuration><packageSources><clear /><add key="og" value="feed" /></packageSources></configuration>'
    $env:NUGET_PACKAGES = Join-Path $work 'packages'
    # The SDK skips an update to the same version. Check the new build before removing ours.
    if ($installed -eq $version) {
        $check = Join-Path $work 'check'
        dotnet tool install $package --tool-path $check --version $version --configfile $config
        if ($LASTEXITCODE -ne 0) { Stop-Install 'Staging the replacement og failed.' 'Check the error above.' }
        $staged = (& (Join-Path $check 'og.exe') --version | Out-String).Trim()
        if ($LASTEXITCODE -ne 0 -or $staged -ne $version) { Stop-Install 'The replacement og could not be verified. Your installed og is unchanged.' 'Check the package and .NET runtime.' }
        dotnet tool uninstall --global $package
        if ($LASTEXITCODE -ne 0) { Stop-Install 'Removing the previous og failed.' 'Close any running og and check the error above.' }
    }
    dotnet tool update --global $package --version $version --allow-downgrade --configfile $config
    if ($LASTEXITCODE -ne 0) { Stop-Install 'Installing the tool failed.' 'Close any running og and check the error above.' }

    if (-not (Test-Path $launcher)) { Stop-Install "The og launcher is missing from $tools." 'Run dotnet tool list --global and check the error above.' }
    $reported = (& $launcher --version | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or $reported -ne $version) { Stop-Install "og reports version '$reported' instead of $version." 'Run dotnet tool uninstall --global Oggio.Cli.' }

    Write-Host "Installed og $version."
    if (($env:PATH -split ';' | ForEach-Object { $_.TrimEnd('\') }) -notcontains $tools) {
        Write-Host "Add $tools to PATH, then open a new terminal:"
        Write-Host "  [Environment]::SetEnvironmentVariable('Path', [Environment]::GetEnvironmentVariable('Path', 'User') + ';$tools', 'User')"
    }
}
finally {
    $env:NUGET_PACKAGES = $savedPackages
    Pop-Location
    if (Test-Path $work) { Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue }
}
