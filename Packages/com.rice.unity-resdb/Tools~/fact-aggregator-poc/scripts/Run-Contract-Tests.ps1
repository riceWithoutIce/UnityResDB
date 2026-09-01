[CmdletBinding()]
param(
    [string] $ProjectRoot,
    [string] $RunId,
    [switch] $PreflightOnly,
    [ValidateRange(30, 1800)]
    [int] $HardTimeoutSeconds = 300
)

. (Join-Path $PSScriptRoot 'Aggregator.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-AggregatorProject -ProjectRoot $ProjectRoot
}

if ([string]::IsNullOrWhiteSpace($RunId)) {
    $RunId = [DateTime]::UtcNow.ToString(
        'yyyyMMddTHHmmssfffZ',
        [System.Globalization.CultureInfo]::InvariantCulture)
}
if ($RunId -notmatch '^[0-9]{8}T[0-9]{9}Z$') {
    throw 'RunId must use yyyyMMddTHHmmssfffZ.'
}

$preflight = Invoke-AggregatorCapabilityPreflight
$preflightExitCode = Get-ResDBCapabilityPreflightExitCode -Status $preflight.Status
Write-Host (
    'Capability preflight: ' +
    ($preflight | ConvertTo-Json -Depth 6 -Compress))
if ($PreflightOnly) {
    exit $preflightExitCode
}
if ($preflightExitCode -ne 0) {
    Write-Error (
        "Capability preflight $($preflight.Status); Fact Aggregator contract tests were not started.")
    exit $preflightExitCode
}

& (Join-Path $PSScriptRoot 'Restore.ps1') -ProjectRoot $script:AggregatorProjectRoot
if ($LASTEXITCODE -ne 0) {
    throw "Restore.ps1 failed with exit code $LASTEXITCODE."
}

$state = Initialize-AggregatorToolchain
Remove-AggregatorOwnedDirectory -Path $state.Layout.RuntimeRoot
New-Item -ItemType Directory -Force -Path $state.Layout.RuntimeRoot | Out-Null
Invoke-AggregatorDotNet -Arguments @(
    'publish',
    $script:AggregatorProject,
    '--configuration', 'Release',
    '--runtime', 'win-x64',
    '--self-contained', 'false',
    '--no-restore',
    '-p:ResDBValidationHarness=true',
    '--output', $state.Layout.RuntimeRoot,
    "-p:AggregatorArtifactsRoot=$($state.Layout.ArtifactsRoot)"
) -ToolchainState $state

$assembly = Join-Path $state.Layout.RuntimeRoot 'UnityResDB.FactAggregator.Poc.dll'
if (-not (Test-Path -LiteralPath $assembly -PathType Leaf)) {
    throw "Fact Aggregator assembly is missing: $assembly"
}

$arguments = @(
    ('"' + $assembly + '"'),
    '--project-root', ('"' + $script:AggregatorProjectRoot + '"'),
    '--run-id', $RunId
)
$stdoutPath = Assert-AggregatorOwnedPath -Path (
    (Join-Path $state.Layout.LogsRoot "$RunId.stdout.log"))
$stderrPath = Assert-AggregatorOwnedPath -Path (
    (Join-Path $state.Layout.LogsRoot "$RunId.stderr.log"))
$baseCommit = (& git -C $script:AggregatorRepositoryRoot rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0) {
    $baseCommit = 'unknown'
}
$sourceStatus = @(& git -C $script:AggregatorRepositoryRoot status --porcelain -- (
    'Packages/com.rice.unity-resdb/Tools~/fact-aggregator-poc'))
$sourceState = if ($LASTEXITCODE -eq 0 -and $sourceStatus.Count -eq 0) {
    'clean'
} else {
    'dirty'
}

$previousCommit = $env:FACT_AGGREGATOR_RESDB_COMMIT
$previousSourceState = $env:FACT_AGGREGATOR_SOURCE_STATE
$previousEnvironment = @{}
try {
    foreach ($name in $state.Environment.Keys) {
        $previousEnvironment[$name] = [System.Environment]::GetEnvironmentVariable(
            $name,
            [System.EnvironmentVariableTarget]::Process)
        [System.Environment]::SetEnvironmentVariable(
            $name,
            [string]$state.Environment[$name],
            [System.EnvironmentVariableTarget]::Process)
    }
    $env:FACT_AGGREGATOR_RESDB_COMMIT = $baseCommit
    $env:FACT_AGGREGATOR_SOURCE_STATE = $sourceState
    $process = Start-Process `
        -FilePath 'dotnet' `
        -ArgumentList $arguments `
        -RedirectStandardOutput $stdoutPath `
        -RedirectStandardError $stderrPath `
        -WindowStyle Hidden `
        -PassThru
    $null = $process.Handle
} finally {
    $env:FACT_AGGREGATOR_RESDB_COMMIT = $previousCommit
    $env:FACT_AGGREGATOR_SOURCE_STATE = $previousSourceState
    foreach ($name in $previousEnvironment.Keys) {
        [System.Environment]::SetEnvironmentVariable(
            $name,
            $previousEnvironment[$name],
            [System.EnvironmentVariableTarget]::Process)
    }
}

$exited = $process.WaitForExit($HardTimeoutSeconds * 1000)
if (-not $exited) {
    $process.Kill()
    $process.WaitForExit()
    throw "Fact Aggregator tests exceeded the $HardTimeoutSeconds-second liveness limit."
}
$process.WaitForExit()
$process.Refresh()
$exitCode = $process.ExitCode
if ($null -eq $exitCode) {
    throw 'Fact Aggregator tests exited, but the exit code was unavailable.'
}

if (Test-Path -LiteralPath $stdoutPath) {
    Get-Content -LiteralPath $stdoutPath -Encoding UTF8 | Write-Host
}
if ($exitCode -ne 0) {
    if (Test-Path -LiteralPath $stderrPath) {
        Get-Content -LiteralPath $stderrPath -Encoding UTF8 | Write-Error
    }
    throw "Fact Aggregator tests failed with exit code $exitCode."
}

$reportRoot = Assert-AggregatorOwnedPath -Path (
    (Join-Path $state.Layout.ReportsRoot "runs\$RunId"))
Write-Host "Fact Aggregator contract tests complete: $reportRoot"
