[CmdletBinding()]
param(
    [string] $ProjectRoot,
    [string] $RunId,
    [ValidateRange(1, 64)]
    [int] $LargeFileMiB = 8,
    [ValidateRange(1, 5000)]
    [int] $QuietWindowMilliseconds = 15,
    [ValidateRange(0, 8)]
    [int] $MaxRetries = 2,
    [ValidateRange(30, 1800)]
    [int] $HardTimeoutSeconds = 600
)

. (Join-Path $PSScriptRoot 'StableReader.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-StableReaderProject -ProjectRoot $ProjectRoot
}

if ([string]::IsNullOrWhiteSpace($RunId)) {
    $RunId = [DateTime]::UtcNow.ToString(
        'yyyyMMddTHHmmssfffZ',
        [System.Globalization.CultureInfo]::InvariantCulture)
}
if ($RunId -notmatch '^[0-9]{8}T[0-9]{9}Z$') {
    throw 'RunId must use yyyyMMddTHHmmssfffZ.'
}

& (Join-Path $PSScriptRoot 'Restore.ps1') -ProjectRoot $script:StableReaderProjectRoot
if ($LASTEXITCODE -ne 0) {
    throw "Restore.ps1 failed with exit code $LASTEXITCODE."
}

$state = Initialize-StableReaderToolchain
Remove-StableReaderOwnedDirectory -Path $state.Layout.RuntimeRoot
New-Item -ItemType Directory -Force -Path $state.Layout.RuntimeRoot | Out-Null
Invoke-StableReaderDotNet -Arguments @(
    'publish',
    $script:StableReaderHarnessProject,
    '--configuration', 'Release',
    '--runtime', 'win-x64',
    '--self-contained', 'false',
    '--no-restore',
    '--output', $state.Layout.RuntimeRoot,
    "-p:StableReaderArtifactsRoot=$($state.Layout.ArtifactsRoot)"
) -ToolchainState $state

$executable = Join-Path $state.Layout.RuntimeRoot 'UnityResDB.StableReader.Harness.exe'
if (-not (Test-Path -LiteralPath $executable -PathType Leaf)) {
    throw "Stable Reader validation harness is missing: $executable"
}

$runtimeAssembly = Join-Path $state.Layout.RuntimeRoot 'UnityResDB.StableReader.Poc.dll'
if (-not (Test-Path -LiteralPath $runtimeAssembly -PathType Leaf)) {
    throw "Stable Reader production runtime is missing: $runtimeAssembly"
}

$legacyExecutable = Join-Path $state.Layout.RuntimeRoot 'UnityResDB.StableReader.Poc.exe'
if (Test-Path -LiteralPath $legacyExecutable) {
    throw "Stable Reader production runtime unexpectedly contains a CLI executable: $legacyExecutable"
}

$arguments = @(
    '--project-root', ('"' + $script:StableReaderProjectRoot + '"'),
    '--run-id', $RunId,
    '--large-file-mib', $LargeFileMiB.ToString([System.Globalization.CultureInfo]::InvariantCulture),
    '--quiet-window-ms', $QuietWindowMilliseconds.ToString([System.Globalization.CultureInfo]::InvariantCulture),
    '--max-retries', $MaxRetries.ToString([System.Globalization.CultureInfo]::InvariantCulture)
)

$stdoutPath = Assert-StableReaderOwnedPath -Path (Join-Path $state.Layout.LogsRoot "$RunId.stdout.log")
$stderrPath = Assert-StableReaderOwnedPath -Path (Join-Path $state.Layout.LogsRoot "$RunId.stderr.log")
$baseCommit = (& git -C $script:StableReaderRepositoryRoot rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0) {
    $baseCommit = 'unknown'
}
$sourceStatus = @(& git -C $script:StableReaderRepositoryRoot status --porcelain -- (
    'Packages/com.rice.unity-resdb/Tools~/stable-reader-poc'))
$sourceState = if ($LASTEXITCODE -eq 0 -and $sourceStatus.Count -eq 0) {
    'clean'
} else {
    'dirty'
}

$previousCommit = $env:STABLE_READER_RESDB_COMMIT
$previousSourceState = $env:STABLE_READER_SOURCE_STATE
try {
    $env:STABLE_READER_RESDB_COMMIT = $baseCommit
    $env:STABLE_READER_SOURCE_STATE = $sourceState
    $process = Start-Process `
        -FilePath $executable `
        -ArgumentList $arguments `
        -RedirectStandardOutput $stdoutPath `
        -RedirectStandardError $stderrPath `
        -WindowStyle Hidden `
        -PassThru
    $null = $process.Handle
} finally {
    $env:STABLE_READER_RESDB_COMMIT = $previousCommit
    $env:STABLE_READER_SOURCE_STATE = $previousSourceState
}

$exited = $process.WaitForExit($HardTimeoutSeconds * 1000)
if (-not $exited) {
    $process.Kill()
    $process.WaitForExit()
    throw "Stable Reader POC exceeded the $HardTimeoutSeconds-second liveness limit."
}
$process.WaitForExit()
$process.Refresh()
$exitCode = $process.ExitCode
if ($null -eq $exitCode) {
    throw 'Stable Reader POC exited, but its exit code was unavailable.'
}

if (Test-Path -LiteralPath $stdoutPath) {
    Get-Content -LiteralPath $stdoutPath -Encoding UTF8 | Write-Host
}
if ($exitCode -ne 0) {
    if (Test-Path -LiteralPath $stderrPath) {
        Get-Content -LiteralPath $stderrPath -Encoding UTF8 | Write-Error
    }
    throw "Stable Reader POC failed with exit code $exitCode."
}

$reportRoot = Assert-StableReaderOwnedPath -Path (
    (Join-Path $state.Layout.ReportsRoot "runs\$RunId"))
Write-Host "Stable Reader discovery complete: $reportRoot"
