[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('CaptureComparisonAddendum', 'Adjudicate')]
    [string] $Mode,
    [Parameter(Mandatory = $true)]
    [string] $SourceProjectRoot,
    [string] $OutputProjectRoot,
    [string] $RunId,
    [string] $ManifestPath,
    [string] $VerificationPath,
    [string] $ComparisonRequestPath,
    [string] $ComparisonAddendumPath,
    [ValidateRange(1, 2047)]
    [int] $MaxSourceMiB = 128,
    [ValidateRange(1, 2047)]
    [int] $LargeSourceMiB = 16,
    [ValidateRange(1, 120)]
    [int] $PerFileTimeoutSeconds = 30,
    [ValidateRange(10, 600)]
    [int] $StageTimeoutSeconds = 600,
    [ValidateRange(64, 4096)]
    [int] $MaxWorkingSetMiB = 512
)

. (Join-Path $PSScriptRoot 'Provider.Common.ps1')
if ([string]::IsNullOrWhiteSpace($OutputProjectRoot)) {
    $OutputProjectRoot = $script:ProviderProjectRoot
}
Set-ProviderProject -ProjectRoot $OutputProjectRoot
$SourceProjectRoot = [System.IO.Path]::GetFullPath($SourceProjectRoot).TrimEnd('\', '/')
foreach ($directory in @('Assets', 'Packages', 'ProjectSettings')) {
    if (-not (Test-Path -LiteralPath (Join-Path $SourceProjectRoot $directory) -PathType Container)) {
        throw "SourceProjectRoot is not a Unity project. Missing: $directory"
    }
}

if ([string]::IsNullOrWhiteSpace($RunId)) {
    $RunId = [DateTime]::UtcNow.ToString(
        'yyyyMMddTHHmmssfffZ',
        [System.Globalization.CultureInfo]::InvariantCulture)
}
if ($RunId -notmatch '^[0-9]{8}T[0-9]{9}Z$') {
    throw 'RunId must use yyyyMMddTHHmmssfffZ.'
}

if ($Mode -eq 'CaptureComparisonAddendum' -and
    [string]::IsNullOrWhiteSpace($ComparisonRequestPath)) {
    throw 'ComparisonRequestPath is required in CaptureComparisonAddendum mode.'
}
if ($Mode -eq 'Adjudicate' -and
    ([string]::IsNullOrWhiteSpace($ManifestPath) -or
     [string]::IsNullOrWhiteSpace($VerificationPath) -or
     [string]::IsNullOrWhiteSpace($ComparisonAddendumPath))) {
    throw 'ManifestPath, VerificationPath, and ComparisonAddendumPath are required in Adjudicate mode.'
}

& (Join-Path $PSScriptRoot 'Restore.ps1') -ProjectRoot $script:ProviderProjectRoot
if ($LASTEXITCODE -ne 0) {
    throw "Restore.ps1 failed with exit code $LASTEXITCODE."
}

$state = Initialize-ProviderToolchain
Remove-ProviderOwnedDirectory -Path $state.Layout.RuntimeRoot
New-Item -ItemType Directory -Force -Path $state.Layout.RuntimeRoot | Out-Null
Invoke-ProviderDotNet -Arguments @(
    'publish',
    $script:ProviderProject,
    '--configuration', 'Release',
    '--self-contained', 'false',
    '--no-restore',
    '--output', $state.Layout.RuntimeRoot,
    "-p:ProviderArtifactsRoot=$($state.Layout.ArtifactsRoot)"
) -ToolchainState $state

$assembly = Join-Path $state.Layout.RuntimeRoot 'UnityResDB.UnityYamlProvider.Harness.dll'
if (-not (Test-Path -LiteralPath $assembly -PathType Leaf)) {
    throw "Unity YAML Provider assembly is missing: $assembly"
}

$arguments = [System.Collections.Generic.List[string]]::new()
$arguments.Add(('"' + $assembly + '"'))
if ($Mode -eq 'CaptureComparisonAddendum') {
    $arguments.Add('--mode')
    $arguments.Add('comparison-addendum-create')
    $arguments.Add('--comparison-request-path')
    $arguments.Add(('"' + [System.IO.Path]::GetFullPath($ComparisonRequestPath) + '"'))
} else {
    $arguments.Add('--mode')
    $arguments.Add('real-sample-adjudicate')
    $arguments.Add('--manifest-path')
    $arguments.Add(('"' + [System.IO.Path]::GetFullPath($ManifestPath) + '"'))
    $arguments.Add('--verification-path')
    $arguments.Add(('"' + [System.IO.Path]::GetFullPath($VerificationPath) + '"'))
    $arguments.Add('--comparison-addendum-path')
    $arguments.Add(('"' + [System.IO.Path]::GetFullPath($ComparisonAddendumPath) + '"'))
    $arguments.Add('--max-source-mib')
    $arguments.Add([string]$MaxSourceMiB)
    $arguments.Add('--large-source-mib')
    $arguments.Add([string]$LargeSourceMiB)
}
$arguments.Add('--source-project-root')
$arguments.Add(('"' + $SourceProjectRoot + '"'))
$arguments.Add('--output-project-root')
$arguments.Add(('"' + $script:ProviderProjectRoot + '"'))
$arguments.Add('--run-id')
$arguments.Add($RunId)
$arguments.Add('--per-file-timeout-seconds')
$arguments.Add([string]$PerFileTimeoutSeconds)
$arguments.Add('--stage-timeout-seconds')
$arguments.Add([string]$StageTimeoutSeconds)
$arguments.Add('--max-working-set-mib')
$arguments.Add([string]$MaxWorkingSetMiB)

$stdoutPath = Assert-ProviderOwnedPath -Path (
    (Join-Path $state.Layout.LogsRoot "$RunId.real-sample.stdout.log"))
$stderrPath = Assert-ProviderOwnedPath -Path (
    (Join-Path $state.Layout.LogsRoot "$RunId.real-sample.stderr.log"))
$baseCommit = (& git -C $script:ProviderRepositoryRoot rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0) {
    $baseCommit = 'unknown'
}
$sourceStatus = @(& git -C $script:ProviderRepositoryRoot status --porcelain -- @(
    'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc',
    'Packages/com.rice.unity-resdb/Tools~/stable-reader-poc'))
$sourceState = if ($LASTEXITCODE -eq 0 -and $sourceStatus.Count -eq 0) {
    'clean'
} else {
    'dirty'
}

$previousCommit = $env:UNITY_YAML_PROVIDER_RESDB_COMMIT
$previousSourceState = $env:UNITY_YAML_PROVIDER_SOURCE_STATE
try {
    $env:UNITY_YAML_PROVIDER_RESDB_COMMIT = $baseCommit
    $env:UNITY_YAML_PROVIDER_SOURCE_STATE = $sourceState
    Normalize-ProviderProcessPathEnvironment
    $process = Start-Process `
        -FilePath 'dotnet' `
        -ArgumentList $arguments `
        -RedirectStandardOutput $stdoutPath `
        -RedirectStandardError $stderrPath `
        -WindowStyle Hidden `
        -PassThru
    $null = $process.Handle
} finally {
    $env:UNITY_YAML_PROVIDER_RESDB_COMMIT = $previousCommit
    $env:UNITY_YAML_PROVIDER_SOURCE_STATE = $previousSourceState
}

$maximumWorkingSetBytes = $MaxWorkingSetMiB * 1MB
$hardTimeoutSeconds = $StageTimeoutSeconds + 15
$guardFailure = $null
$peakWorkingSetBytes = 0L
$stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
while (-not $process.WaitForExit(250)) {
    $process.Refresh()
    $peakWorkingSetBytes = [Math]::Max($peakWorkingSetBytes, $process.WorkingSet64)
    if ($process.WorkingSet64 -gt $maximumWorkingSetBytes) {
        $guardFailure = 'working_set_guard'
        $process.Kill()
        break
    }
    if ($stopwatch.Elapsed.TotalSeconds -gt $hardTimeoutSeconds) {
        $guardFailure = 'stage_timeout_guard'
        $process.Kill()
        break
    }
}
$process.WaitForExit()
$process.Refresh()
$peakWorkingSetBytes = [Math]::Max($peakWorkingSetBytes, $process.PeakWorkingSet64)
$exitCode = $process.ExitCode

if (Test-Path -LiteralPath $stdoutPath) {
    Get-Content -LiteralPath $stdoutPath -Encoding UTF8 | Write-Host
}
if ($null -ne $guardFailure) {
    throw "Unity YAML Provider real-sample process stopped by $guardFailure. Peak Working Set: $peakWorkingSetBytes bytes."
}
if ($exitCode -ne 0) {
    if (Test-Path -LiteralPath $stderrPath) {
        Get-Content -LiteralPath $stderrPath -Encoding UTF8 | Write-Error
    }
    throw "Unity YAML Provider real-sample mode failed with exit code $exitCode. Peak Working Set: $peakWorkingSetBytes bytes."
}

$reportRoot = Assert-ProviderOwnedPath -Path (
    (Join-Path $state.Layout.ReportsRoot "runs\$RunId"))
Write-Host "Unity YAML Provider real-sample mode complete: $reportRoot"
Write-Host "External peak Working Set: $peakWorkingSetBytes bytes"
