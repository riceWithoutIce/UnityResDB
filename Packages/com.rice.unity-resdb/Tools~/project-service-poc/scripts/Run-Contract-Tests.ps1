[CmdletBinding()]
param(
    [string] $ProjectRoot,
    [string] $RunId,
    [switch] $PreflightOnly,
    [ValidateRange(30, 1800)]
    [int] $HardTimeoutSeconds = 300
)

. (Join-Path $PSScriptRoot 'ProjectService.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ProjectServiceProject -ProjectRoot $ProjectRoot
}

if ([string]::IsNullOrWhiteSpace($RunId)) {
    $RunId = [DateTime]::UtcNow.ToString(
        'yyyyMMddTHHmmssfffZ',
        [System.Globalization.CultureInfo]::InvariantCulture)
}
if ($RunId -notmatch '^[0-9]{8}T[0-9]{9}Z$') {
    throw 'RunId must use yyyyMMddTHHmmssfffZ.'
}

$preflight = Invoke-ProjectServiceCapabilityPreflight
$preflightExitCode = Get-ResDBCapabilityPreflightExitCode -Status $preflight.Status
Write-Host (
    'Capability preflight: ' +
    ($preflight | ConvertTo-Json -Depth 6 -Compress))
if ($PreflightOnly) {
    exit $preflightExitCode
}
if ($preflightExitCode -ne 0) {
    Write-Error (
        "Capability preflight $($preflight.Status); Project Service contract tests were not started.")
    exit $preflightExitCode
}

& (Join-Path $PSScriptRoot 'Restore.ps1') -ProjectRoot $script:ProjectServiceProjectRoot
if ($LASTEXITCODE -ne 0) {
    throw "Restore.ps1 failed with exit code $LASTEXITCODE."
}

$state = Initialize-ProjectServiceToolchain
Remove-ProjectServiceOwnedDirectory -Path $state.Layout.RuntimeRoot
New-Item -ItemType Directory -Force -Path $state.Layout.RuntimeRoot | Out-Null
Invoke-ProjectServiceDotNet -Arguments @(
    'publish',
    $script:ProjectServiceProject,
    '--configuration', 'Release',
    '--runtime', 'win-x64',
    '--self-contained', 'false',
    '--no-restore',
    '--output', $state.Layout.RuntimeRoot,
    '-p:ResDBProductionRuntime=true',
    '-p:ResDBProductionHostExecutable=true',
    '-p:ResDBValidationHarness=true',
    "-p:ProjectServiceArtifactsRoot=$($state.Layout.ArtifactsRoot)"
) -ToolchainState $state

$assembly = Join-Path $state.Layout.RuntimeRoot 'UnityResDB.ProjectService.Poc.dll'
if (-not (Test-Path -LiteralPath $assembly -PathType Leaf)) {
    throw "Project Service assembly is missing: $assembly"
}

$arguments = @(
    ('"' + $assembly + '"'),
    '--project-root', ('"' + $script:ProjectServiceProjectRoot + '"'),
    '--run-id', $RunId
)
$stdoutPath = Assert-ProjectServiceOwnedPath -Path (
    (Join-Path $state.Layout.LogsRoot "$RunId.stdout.log"))
$stderrPath = Assert-ProjectServiceOwnedPath -Path (
    (Join-Path $state.Layout.LogsRoot "$RunId.stderr.log"))
$baseCommit = (& git -C $script:ProjectServiceRepositoryRoot rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0) {
    $baseCommit = 'unknown'
}
$sourceStatus = @(& git -C $script:ProjectServiceRepositoryRoot status --porcelain -- (
    'Packages/com.rice.unity-resdb/Tools~/project-service-poc'))
$sourceState = if ($LASTEXITCODE -eq 0 -and $sourceStatus.Count -eq 0) {
    'clean'
} else {
    'dirty'
}

$previousCommit = $env:PROJECT_SERVICE_RESDB_COMMIT
$previousSourceState = $env:PROJECT_SERVICE_SOURCE_STATE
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
    $env:PROJECT_SERVICE_RESDB_COMMIT = $baseCommit
    $env:PROJECT_SERVICE_SOURCE_STATE = $sourceState
    $process = Start-Process `
        -FilePath 'dotnet' `
        -ArgumentList $arguments `
        -RedirectStandardOutput $stdoutPath `
        -RedirectStandardError $stderrPath `
        -WindowStyle Hidden `
        -PassThru
    $null = $process.Handle
} finally {
    $env:PROJECT_SERVICE_RESDB_COMMIT = $previousCommit
    $env:PROJECT_SERVICE_SOURCE_STATE = $previousSourceState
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
    throw "Project Service tests exceeded the $HardTimeoutSeconds-second liveness limit."
}
$process.WaitForExit()
$process.Refresh()
$exitCode = $process.ExitCode
if ($null -eq $exitCode) {
    throw 'Project Service tests exited, but the exit code was unavailable.'
}

if (Test-Path -LiteralPath $stdoutPath) {
    Get-Content -LiteralPath $stdoutPath -Encoding UTF8 | Write-Host
}
if ($exitCode -ne 0) {
    if (Test-Path -LiteralPath $stderrPath) {
        Get-Content -LiteralPath $stderrPath -Encoding UTF8 | Write-Error
    }
    throw "Project Service tests failed with exit code $exitCode."
}

$reportRoot = Assert-ProjectServiceOwnedPath -Path (
    (Join-Path $state.Layout.ReportsRoot "runs\$RunId"))
Write-Host "Project Service contract tests complete: $reportRoot"
