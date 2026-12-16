# Runs one command and reports its exit code, output and peak working set as JSON.
# Windows drops the counter when a process ends, so it is sampled while the command runs. The counter is
# itself a peak, so a late sample still holds the highest value so far.
param([Parameter(Mandatory)][string] $Command)
$info = [System.Diagnostics.ProcessStartInfo]::new($Command)
foreach ($argument in (ConvertFrom-Json $env:OG_ARGUMENTS)) { $info.ArgumentList.Add($argument) }
$info.RedirectStandardOutput = $true
$info.RedirectStandardError = $true
$process = [System.Diagnostics.Process]::Start($info)
$output = $process.StandardOutput.ReadToEndAsync()
$errors = $process.StandardError.ReadToEndAsync()
$peak = 0L
while (-not $process.WaitForExit(20)) {
    $process.Refresh()
    try { $peak = [Math]::Max($peak, $process.PeakWorkingSet64) } catch {}
}
$process.WaitForExit()
@{ status = $process.ExitCode; stdout = $output.Result; stderr = $errors.Result; peak = $peak } | ConvertTo-Json -Compress
