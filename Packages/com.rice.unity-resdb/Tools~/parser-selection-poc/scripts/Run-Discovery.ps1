[CmdletBinding()]
param(
    [string] $ProjectRoot,
    [string] $RunId,
    [ValidateRange(1, 64)]
    [int[]] $LargeScalarMiB = @(1, 8, 32),
    [ValidateRange(1, 64)]
    [int] $CancellationScalarMiB = 32,
    [ValidateRange(30, 1800)]
    [int] $HardTimeoutSeconds = 600
)

. (Join-Path $PSScriptRoot 'ParserSelection.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ParserSelectionProject -ProjectRoot $ProjectRoot
}

if ([string]::IsNullOrWhiteSpace($RunId)) {
    $RunId = [DateTime]::UtcNow.ToString(
        'yyyyMMddTHHmmssfffZ',
        [System.Globalization.CultureInfo]::InvariantCulture)
}
if ($RunId -notmatch '^[0-9]{8}T[0-9]{9}Z$') {
    throw 'RunId must use yyyyMMddTHHmmssfffZ.'
}

& (Join-Path $PSScriptRoot 'Restore.ps1') -ProjectRoot $script:ParserSelectionProjectRoot
if ($LASTEXITCODE -ne 0) {
    throw "Restore.ps1 failed with exit code $LASTEXITCODE."
}

$state = Initialize-ParserSelectionToolchain
Remove-ParserSelectionOwnedDirectory -Path $state.Layout.RuntimeRoot
New-Item -ItemType Directory -Force -Path $state.Layout.RuntimeRoot | Out-Null
Invoke-ParserSelectionDotNet -Arguments @(
    'publish',
    $script:ParserSelectionProject,
    '--configuration', 'Release',
    '--runtime', 'win-x64',
    '--self-contained', 'false',
    '--no-restore',
    '--output', $state.Layout.RuntimeRoot,
    "-p:ParserSelectionArtifactsRoot=$($state.Layout.ArtifactsRoot)"
) -ToolchainState $state

$executable = Join-Path $state.Layout.RuntimeRoot 'UnityResDB.ParserSelection.Poc.exe'
if (-not (Test-Path -LiteralPath $executable -PathType Leaf)) {
    throw "Parser selection executable is missing: $executable"
}

$arguments = @(
    '--project-root', ('"' + $script:ParserSelectionProjectRoot + '"'),
    '--run-id', $RunId,
    '--large-scalar-mib', ($LargeScalarMiB -join ','),
    '--cancellation-scalar-mib', $CancellationScalarMiB.ToString(
        [System.Globalization.CultureInfo]::InvariantCulture)
)

$logsRoot = Assert-ParserSelectionOwnedPath -Path (Join-Path $state.Layout.PocRoot 'logs')
New-Item -ItemType Directory -Force -Path $logsRoot | Out-Null
$stdoutPath = Assert-ParserSelectionOwnedPath -Path (Join-Path $logsRoot "$RunId.stdout.log")
$stderrPath = Assert-ParserSelectionOwnedPath -Path (Join-Path $logsRoot "$RunId.stderr.log")
$baseCommit = (& git -C $script:ParserSelectionRepositoryRoot rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0) {
    $baseCommit = 'unknown'
}
$sourceStatus = @(& git -C $script:ParserSelectionRepositoryRoot status --porcelain -- (
    'Packages/com.rice.unity-resdb/Tools~/parser-selection-poc'))
$sourceState = if ($LASTEXITCODE -eq 0 -and $sourceStatus.Count -eq 0) {
    'clean'
} else {
    'dirty'
}

$previousCommit = $env:PARSER_SELECTION_RESDB_COMMIT
$previousSourceState = $env:PARSER_SELECTION_SOURCE_STATE
try {
    $env:PARSER_SELECTION_RESDB_COMMIT = $baseCommit
    $env:PARSER_SELECTION_SOURCE_STATE = $sourceState
    $process = Start-Process `
        -FilePath $executable `
        -ArgumentList $arguments `
        -RedirectStandardOutput $stdoutPath `
        -RedirectStandardError $stderrPath `
        -WindowStyle Hidden `
        -PassThru
    # PowerShell 5.1 otherwise releases the native process handle when both
    # output streams are redirected, leaving ExitCode as null after exit.
    $null = $process.Handle
} finally {
    $env:PARSER_SELECTION_RESDB_COMMIT = $previousCommit
    $env:PARSER_SELECTION_SOURCE_STATE = $previousSourceState
}

$exited = $process.WaitForExit($HardTimeoutSeconds * 1000)
if (-not $exited) {
    $process.Kill()
    $process.WaitForExit()
    throw "Parser selection POC exceeded the $HardTimeoutSeconds-second liveness limit."
}

# The parameterless wait completes redirected stream handling before refresh.
$process.WaitForExit()
$process.Refresh()
$exitCode = $process.ExitCode
if ($null -eq $exitCode) {
    throw 'Parser selection POC exited, but its exit code was unavailable.'
}

if (Test-Path -LiteralPath $stdoutPath) {
    Get-Content -LiteralPath $stdoutPath -Encoding UTF8 | Write-Host
}
if ($exitCode -ne 0) {
    if (Test-Path -LiteralPath $stderrPath) {
        Get-Content -LiteralPath $stderrPath -Encoding UTF8 | Write-Error
    }
    throw "Parser selection POC failed with exit code $exitCode."
}

$reportRoot = Assert-ParserSelectionOwnedPath -Path (
    (Join-Path $state.Layout.ReportsRoot "runs\$RunId"))
Write-Host "Parser selection discovery complete: $reportRoot"
