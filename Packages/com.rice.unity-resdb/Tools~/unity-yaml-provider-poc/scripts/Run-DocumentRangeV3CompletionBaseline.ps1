[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $SourceProjectRoot,
    [Parameter(Mandatory = $true)]
    [string] $ManifestPath,
    [Parameter(Mandatory = $true)]
    [string] $VerificationPath,
    [Parameter(Mandatory = $true)]
    [string] $ComparisonAddendumPath,
    [switch] $ConfirmCompletionBaseline,
    [string] $OutputProjectRoot,
    [string] $RunId
)

if (-not $ConfirmCompletionBaseline) {
    throw 'The v3 four-Parser completion baseline requires -ConfirmCompletionBaseline.'
}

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

foreach ($inputPath in @($ManifestPath, $VerificationPath, $ComparisonAddendumPath)) {
    if (-not (Test-Path -LiteralPath $inputPath -PathType Leaf)) {
        throw "A required locked evidence input is missing: $inputPath"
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
$arguments.Add('--mode')
$arguments.Add('document-range-v3-completion-baseline')
$arguments.Add('--source-project-root')
$arguments.Add(('"' + $SourceProjectRoot + '"'))
$arguments.Add('--output-project-root')
$arguments.Add(('"' + $script:ProviderProjectRoot + '"'))
$arguments.Add('--run-id')
$arguments.Add($RunId)
$arguments.Add('--manifest-path')
$arguments.Add(('"' + [System.IO.Path]::GetFullPath($ManifestPath) + '"'))
$arguments.Add('--verification-path')
$arguments.Add(('"' + [System.IO.Path]::GetFullPath($VerificationPath) + '"'))
$arguments.Add('--comparison-addendum-path')
$arguments.Add(('"' + [System.IO.Path]::GetFullPath($ComparisonAddendumPath) + '"'))
$arguments.Add('--acknowledgement')
$arguments.Add('run_v3_four_parser_completion_baseline_once')

$stdoutPath = Assert-ProviderOwnedPath -Path (
    (Join-Path $state.Layout.LogsRoot "$RunId.document-range-v3-completion-baseline.stdout.log"))
$stderrPath = Assert-ProviderOwnedPath -Path (
    (Join-Path $state.Layout.LogsRoot "$RunId.document-range-v3-completion-baseline.stderr.log"))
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

$maximumWorkingSetBytes = 1GB
$hardTimeoutSeconds = 660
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
        $guardFailure = 'cleanup_timeout_guard'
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
    throw "Document-range v3 completion baseline stopped by $guardFailure. Peak Working Set: $peakWorkingSetBytes bytes."
}
if ($exitCode -ne 0) {
    if (Test-Path -LiteralPath $stderrPath) {
        Get-Content -LiteralPath $stderrPath -Encoding UTF8 | Write-Error
    }
    throw "Document-range v3 completion baseline failed with exit code $exitCode. Peak Working Set: $peakWorkingSetBytes bytes."
}

$reportRoot = Assert-ProviderOwnedPath -Path (
    (Join-Path $state.Layout.ReportsRoot "document-range-v3\completion-baseline\runs\$RunId"))
Write-Host "Document-range v3 completion baseline complete: $reportRoot"
Write-Host "External peak Working Set: $peakWorkingSetBytes bytes"
