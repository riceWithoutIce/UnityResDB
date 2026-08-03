[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $SourceProjectRoot,
    [string] $OutputProjectRoot,
    [string] $RunId,
    [string] $VerifyManifestPath,
    [switch] $CompareParsers,
    [string] $ComparisonAttemptId,
    [ValidateRange(16, 64)]
    [int] $MaxSamples = 64,
    [ValidateRange(1, 64)]
    [int] $MaxYamlScanMiB = 32,
    [ValidateRange(30, 3600)]
    [int] $HardTimeoutSeconds = 1800
)

. (Join-Path $PSScriptRoot 'ParserSelection.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($OutputProjectRoot)) {
    Set-ParserSelectionProject -ProjectRoot $OutputProjectRoot
}

$sourceRoot = [System.IO.Path]::GetFullPath($SourceProjectRoot).TrimEnd('\', '/')
foreach ($directory in @('Assets', 'Packages', 'ProjectSettings')) {
    if (-not (Test-Path -LiteralPath (Join-Path $sourceRoot $directory) -PathType Container)) {
        throw "SourceProjectRoot is not a Unity project. Missing: $directory"
    }
}

if ([string]::IsNullOrWhiteSpace($RunId) -and
    -not [string]::IsNullOrWhiteSpace($VerifyManifestPath)) {
    $RunId = Split-Path -Leaf (Split-Path -Parent (
        [System.IO.Path]::GetFullPath($VerifyManifestPath)))
}
if ($CompareParsers -and [string]::IsNullOrWhiteSpace($VerifyManifestPath)) {
    throw 'CompareParsers requires VerifyManifestPath.'
}
if (-not $CompareParsers -and -not [string]::IsNullOrWhiteSpace($ComparisonAttemptId)) {
    throw 'ComparisonAttemptId is valid only with CompareParsers.'
}
if ([string]::IsNullOrWhiteSpace($RunId)) {
    $RunId = [DateTime]::UtcNow.ToString(
        'yyyyMMddTHHmmssfffZ',
        [System.Globalization.CultureInfo]::InvariantCulture)
}
if ($RunId -notmatch '^[0-9]{8}T[0-9]{9}Z$') {
    throw 'RunId must use yyyyMMddTHHmmssfffZ.'
}
if ($CompareParsers -and [string]::IsNullOrWhiteSpace($ComparisonAttemptId)) {
    $ComparisonAttemptId = [DateTime]::UtcNow.ToString(
        'yyyyMMddTHHmmssfffZ',
        [System.Globalization.CultureInfo]::InvariantCulture)
}
if (-not [string]::IsNullOrWhiteSpace($ComparisonAttemptId) -and
    $ComparisonAttemptId -notmatch '^[0-9]{8}T[0-9]{9}Z$') {
    throw 'ComparisonAttemptId must use yyyyMMddTHHmmssfffZ.'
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
    '--mode',
    $(if ([string]::IsNullOrWhiteSpace($VerifyManifestPath)) {
        'real-sample-create'
    } elseif ($CompareParsers) {
        'real-sample-compare'
    } else {
        'real-sample-verify'
    }),
    '--source-project-root', ('"' + $sourceRoot + '"'),
    '--output-project-root', ('"' + $script:ParserSelectionProjectRoot + '"'),
    '--run-id', $RunId
)
if ([string]::IsNullOrWhiteSpace($VerifyManifestPath)) {
    $arguments += @(
        '--max-samples', $MaxSamples.ToString(
            [System.Globalization.CultureInfo]::InvariantCulture),
        '--max-yaml-scan-mib', $MaxYamlScanMiB.ToString(
            [System.Globalization.CultureInfo]::InvariantCulture)
    )
} else {
    $manifestPath = [System.IO.Path]::GetFullPath($VerifyManifestPath)
    $arguments += @('--manifest-path', ('"' + $manifestPath + '"'))
    if ($CompareParsers) {
        $arguments += @('--attempt-id', $ComparisonAttemptId)
    }
}

$logsRoot = Assert-ParserSelectionOwnedPath -Path (Join-Path $state.Layout.PocRoot 'logs')
New-Item -ItemType Directory -Force -Path $logsRoot | Out-Null
$modeName = if ([string]::IsNullOrWhiteSpace($VerifyManifestPath)) {
    'create'
} elseif ($CompareParsers) {
    'compare'
} else {
    'verify'
}
$logName = if ($CompareParsers) {
    "$RunId.real-sample-$modeName.$ComparisonAttemptId"
} else {
    "$RunId.real-sample-$modeName"
}
$stdoutPath = Assert-ParserSelectionOwnedPath -Path (
    Join-Path $logsRoot "$logName.stdout.log")
$stderrPath = Assert-ParserSelectionOwnedPath -Path (
    Join-Path $logsRoot "$logName.stderr.log")
if ($CompareParsers -and
    ((Test-Path -LiteralPath $stdoutPath) -or (Test-Path -LiteralPath $stderrPath))) {
    throw 'Comparison attempt logs already exist and will not be overwritten.'
}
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
$startInfo = New-Object System.Diagnostics.ProcessStartInfo
$startInfo.FileName = $executable
$startInfo.Arguments = $arguments -join ' '
$startInfo.UseShellExecute = $false
$startInfo.RedirectStandardOutput = $true
$startInfo.RedirectStandardError = $true
$startInfo.CreateNoWindow = $true
$process = New-Object System.Diagnostics.Process
$process.StartInfo = $startInfo
try {
    $env:PARSER_SELECTION_RESDB_COMMIT = $baseCommit
    $env:PARSER_SELECTION_SOURCE_STATE = $sourceState
    $null = $process.Start()
    $stdoutTask = $process.StandardOutput.ReadToEndAsync()
    $stderrTask = $process.StandardError.ReadToEndAsync()
} finally {
    $env:PARSER_SELECTION_RESDB_COMMIT = $previousCommit
    $env:PARSER_SELECTION_SOURCE_STATE = $previousSourceState
}

$exited = $process.WaitForExit($HardTimeoutSeconds * 1000)
if (-not $exited) {
    $process.Kill()
    $process.WaitForExit()
    $stdout = $stdoutTask.GetAwaiter().GetResult()
    $stderr = $stderrTask.GetAwaiter().GetResult()
    [System.IO.File]::WriteAllText($stdoutPath, $stdout, [System.Text.UTF8Encoding]::new($false))
    [System.IO.File]::WriteAllText($stderrPath, $stderr, [System.Text.UTF8Encoding]::new($false))
    $process.Dispose()
    throw "Real-sample POC exceeded the $HardTimeoutSeconds-second liveness limit."
}

$process.WaitForExit()
$stdout = $stdoutTask.GetAwaiter().GetResult()
$stderr = $stderrTask.GetAwaiter().GetResult()
[System.IO.File]::WriteAllText($stdoutPath, $stdout, [System.Text.UTF8Encoding]::new($false))
[System.IO.File]::WriteAllText($stderrPath, $stderr, [System.Text.UTF8Encoding]::new($false))
$exitCode = $process.ExitCode
$process.Dispose()
if (Test-Path -LiteralPath $stdoutPath) {
    Get-Content -LiteralPath $stdoutPath -Encoding UTF8 | Write-Host
}
if ($exitCode -ne 0) {
    if (Test-Path -LiteralPath $stderrPath) {
        Get-Content -LiteralPath $stderrPath -Encoding UTF8 | Write-Error
    }
    throw "Real-sample POC failed with exit code $exitCode."
}

$reportRelativePath = if ($CompareParsers) {
    "runs\$RunId\comparison-attempts\$($baseCommit.ToLowerInvariant())\$ComparisonAttemptId"
} else {
    "runs\$RunId"
}
$reportRoot = Assert-ParserSelectionOwnedPath -Path (
    Join-Path $state.Layout.ReportsRoot $reportRelativePath)
Write-Host "Real-sample $modeName complete: $reportRoot"
