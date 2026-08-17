[CmdletBinding()]
param(
    [string] $ProjectRoot,
    [string] $RunId,
    [ValidateSet(
        'Provider',
        'DocumentRange',
        'DocumentRangeV2',
        'DocumentRangeV3',
        'DocumentRangeV4Profile',
        'DocumentRangeV4Admission',
        'DocumentRangeV4Planning',
        'DocumentRangeV4Capacity',
        'DocumentRangeV4Rollback',
        'DocumentRangeV4IntegrityReduction',
        'DocumentRangeV4Calibration',
        'DocumentRangeV4SceneProfileV2Calibration',
        'DocumentRangeV4SceneProfileV2GeneratedCalibration',
        'DocumentRangeV4SceneProfileV3Replacement',
        'DocumentRangeV4SceneProfileV3GeneratedCalibration',
        'DocumentRangeV4CrossoverMeasurementContract',
        'DocumentRangeV4CrossoverMeasurement',
        'DocumentRangeV4FourToFiveLaneMeasurementContract',
        'DocumentRangeV4FourToFiveLaneMeasurement',
        'DocumentRangeV4RealSample',
        'DocumentRangeV3Closure',
        'DocumentRangeV2RealSample',
        'DocumentRangeV3RealSample')]
    [string] $Suite = 'Provider',
    [ValidateRange(30, 14400)]
    [int] $HardTimeoutSeconds = 300
)

. (Join-Path $PSScriptRoot 'Provider.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    Set-ProviderProject -ProjectRoot $ProjectRoot
}

if ([string]::IsNullOrWhiteSpace($RunId)) {
    $RunId = [DateTime]::UtcNow.ToString(
        'yyyyMMddTHHmmssfffZ',
        [System.Globalization.CultureInfo]::InvariantCulture)
}
if ($RunId -notmatch '^[0-9]{8}T[0-9]{9}Z$') {
    throw 'RunId must use yyyyMMddTHHmmssfffZ.'
}
if ($Suite -in @(
        'DocumentRangeV4CrossoverMeasurement',
        'DocumentRangeV4FourToFiveLaneMeasurement') -and
    -not $PSBoundParameters.ContainsKey('HardTimeoutSeconds')) {
    $HardTimeoutSeconds = 14400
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
    throw "Unity YAML Provider validation harness is missing: $assembly"
}
$runtimeAssembly = Join-Path $state.Layout.RuntimeRoot 'UnityResDB.UnityYamlProvider.Poc.dll'
if (-not (Test-Path -LiteralPath $runtimeAssembly -PathType Leaf)) {
    throw "Unity YAML Provider production runtime is missing: $runtimeAssembly"
}
$legacyExecutable = Join-Path $state.Layout.RuntimeRoot 'UnityResDB.UnityYamlProvider.Poc.exe'
if (Test-Path -LiteralPath $legacyExecutable) {
    throw "Unity YAML Provider production runtime unexpectedly contains a CLI executable."
}

$arguments = [System.Collections.Generic.List[string]]::new()
$arguments.Add(('"' + $assembly + '"'))
if ($Suite -eq 'DocumentRange') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-contract')
} elseif ($Suite -eq 'DocumentRangeV2') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v2-contract')
} elseif ($Suite -eq 'DocumentRangeV3') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v3-contract')
} elseif ($Suite -eq 'DocumentRangeV4Profile') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v4-profile-contract')
} elseif ($Suite -eq 'DocumentRangeV4Admission') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v4-admission-contract')
} elseif ($Suite -eq 'DocumentRangeV4Planning') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v4-planning-contract')
} elseif ($Suite -eq 'DocumentRangeV4Capacity') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v4-capacity-contract')
} elseif ($Suite -eq 'DocumentRangeV4Rollback') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v4-rollback-contract')
} elseif ($Suite -eq 'DocumentRangeV4IntegrityReduction') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v4-integrity-reduction-contract')
} elseif ($Suite -eq 'DocumentRangeV4Calibration') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v4-generated-calibration')
} elseif ($Suite -eq 'DocumentRangeV4SceneProfileV2Calibration') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v4-scene-profile-v2-calibration-contract')
} elseif ($Suite -eq 'DocumentRangeV4SceneProfileV2GeneratedCalibration') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v4-scene-profile-v2-generated-calibration')
} elseif ($Suite -eq 'DocumentRangeV4SceneProfileV3Replacement') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v4-scene-profile-v3-replacement-contract')
} elseif ($Suite -eq 'DocumentRangeV4SceneProfileV3GeneratedCalibration') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v4-scene-profile-v3-generated-calibration')
} elseif ($Suite -eq 'DocumentRangeV4CrossoverMeasurementContract') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v4-crossover-measurement-contract')
} elseif ($Suite -eq 'DocumentRangeV4CrossoverMeasurement') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v4-crossover-measurement')
} elseif ($Suite -eq 'DocumentRangeV4FourToFiveLaneMeasurementContract') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v4-four-to-five-lane-measurement-contract')
} elseif ($Suite -eq 'DocumentRangeV4FourToFiveLaneMeasurement') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v4-four-to-five-lane-measurement')
} elseif ($Suite -eq 'DocumentRangeV4RealSample') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v4-real-sample-contract')
} elseif ($Suite -eq 'DocumentRangeV3Closure') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v3-four-worker-closure')
} elseif ($Suite -eq 'DocumentRangeV2RealSample') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v2-real-sample-contract')
} elseif ($Suite -eq 'DocumentRangeV3RealSample') {
    $arguments.Add('--mode')
    $arguments.Add('document-range-v3-real-sample-contract')
}
$arguments.Add('--project-root')
$arguments.Add(('"' + $script:ProviderProjectRoot + '"'))
$arguments.Add('--run-id')
$arguments.Add($RunId)
if ($Suite -eq 'DocumentRangeV4RealSample') {
    $profilePath = Join-Path $script:ProviderRepositoryRoot (
        'docs\contracts\profiles\unity-yaml-document-range-v4-scene-review-v2.json')
    if (-not (Test-Path -LiteralPath $profilePath -PathType Leaf)) {
        throw "The locked document-range v4 Scene profile is missing: $profilePath"
    }
    $arguments.Add('--profile-path')
    $arguments.Add(('"' + $profilePath + '"'))
}

$logSuffix = switch ($Suite) {
    'DocumentRange' { '.document-range' }
    'DocumentRangeV2' { '.document-range-v2' }
    'DocumentRangeV3' { '.document-range-v3' }
    'DocumentRangeV4Profile' { '.document-range-v4-profile' }
    'DocumentRangeV4Admission' { '.document-range-v4-admission' }
    'DocumentRangeV4Planning' { '.document-range-v4-planning' }
    'DocumentRangeV4Capacity' { '.document-range-v4-capacity' }
    'DocumentRangeV4Rollback' { '.document-range-v4-rollback' }
    'DocumentRangeV4IntegrityReduction' { '.document-range-v4-integrity-reduction' }
    'DocumentRangeV4Calibration' { '.document-range-v4-generated-calibration' }
    'DocumentRangeV4SceneProfileV2Calibration' {
        '.document-range-v4-scene-profile-v2-calibration-contract'
    }
    'DocumentRangeV4SceneProfileV2GeneratedCalibration' {
        '.document-range-v4-scene-profile-v2-generated-calibration'
    }
    'DocumentRangeV4SceneProfileV3Replacement' {
        '.document-range-v4-scene-profile-v3-replacement-contract'
    }
    'DocumentRangeV4SceneProfileV3GeneratedCalibration' {
        '.document-range-v4-scene-profile-v3-generated-calibration'
    }
    'DocumentRangeV4CrossoverMeasurementContract' {
        '.document-range-v4-crossover-measurement-contract'
    }
    'DocumentRangeV4CrossoverMeasurement' {
        '.document-range-v4-crossover-measurement'
    }
    'DocumentRangeV4FourToFiveLaneMeasurementContract' {
        '.document-range-v4-four-to-five-lane-measurement-contract'
    }
    'DocumentRangeV4FourToFiveLaneMeasurement' {
        '.document-range-v4-four-to-five-lane-measurement'
    }
    'DocumentRangeV4RealSample' { '.document-range-v4-real-sample-contract' }
    'DocumentRangeV3Closure' { '.document-range-v3-four-worker-closure' }
    'DocumentRangeV2RealSample' { '.document-range-v2-real-sample-contract' }
    'DocumentRangeV3RealSample' { '.document-range-v3-real-sample-contract' }
    default { '' }
}
$stdoutPath = Assert-ProviderOwnedPath -Path (
    (Join-Path $state.Layout.LogsRoot "$RunId$logSuffix.stdout.log"))
$stderrPath = Assert-ProviderOwnedPath -Path (
    (Join-Path $state.Layout.LogsRoot "$RunId$logSuffix.stderr.log"))
$baseCommit = (& git -C $script:ProviderRepositoryRoot rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0) {
    $baseCommit = 'unknown'
}
$sourceScope = @('Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc')
if ($Suite -eq 'DocumentRangeV4RealSample') {
    $sourceScope += 'Packages/com.rice.unity-resdb/Tools~/stable-reader-poc'
    $sourceScope +=
        'docs/contracts/profiles/unity-yaml-document-range-v4-scene-review-v1.json'
    $sourceScope +=
        'docs/contracts/profiles/unity-yaml-document-range-v4-scene-review-v2.json'
}
$sourceStatus = @(& git -C $script:ProviderRepositoryRoot status --porcelain -- $sourceScope)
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

$exited = $process.WaitForExit($HardTimeoutSeconds * 1000)
if (-not $exited) {
    $process.Kill()
    $process.WaitForExit()
    if ($Suite -eq 'DocumentRangeV4SceneProfileV2GeneratedCalibration') {
        $timedOutCorpus = Assert-ProviderOwnedPath -Path (
            (Join-Path $state.Layout.PocRoot (
                "document-range-v4\scene-profile-v2-generated-calibration\runs\$RunId")))
        Remove-ProviderOwnedDirectory -Path $timedOutCorpus
        $corpusReleased = -not (Test-Path -LiteralPath $timedOutCorpus)
        $timedOutReport = Assert-ProviderOwnedPath -Path (
            (Join-Path $state.Layout.ReportsRoot (
                "document-range-v4\scene-profile-v2-generated-calibration\runs\$RunId")))
        New-Item -ItemType Directory -Force -Path $timedOutReport | Out-Null
        [ordered]@{
            schema = 'unity-yaml-document-range-v4-scene-profile-v2-external-timeout-v1'
            run_id = $RunId
            run_status = 'blocked'
            error_code = 'external_hard_timeout'
            hard_timeout_seconds = $HardTimeoutSeconds
            generated_corpus_released = $corpusReleased
            representative_source_executed = $false
            unity_executed = $false
        } | ConvertTo-Json | Set-Content -LiteralPath (
            (Join-Path $timedOutReport 'external-timeout-receipt.json')) -Encoding UTF8
    } elseif ($Suite -eq 'DocumentRangeV4SceneProfileV3GeneratedCalibration') {
        $timedOutCorpus = Assert-ProviderOwnedPath -Path (
            (Join-Path $state.Layout.PocRoot (
                "document-range-v4\scene-profile-v3-generated-calibration\runs\$RunId")))
        Remove-ProviderOwnedDirectory -Path $timedOutCorpus
        $corpusReleased = -not (Test-Path -LiteralPath $timedOutCorpus)
        $timedOutReport = Assert-ProviderOwnedPath -Path (
            (Join-Path $state.Layout.ReportsRoot (
                "document-range-v4\scene-profile-v3-generated-calibration\runs\$RunId")))
        New-Item -ItemType Directory -Force -Path $timedOutReport | Out-Null
        [ordered]@{
            schema = 'unity-yaml-document-range-v4-scene-profile-v3-external-timeout-v1'
            run_id = $RunId
            run_status = 'blocked'
            error_code = 'external_hard_timeout'
            hard_timeout_seconds = $HardTimeoutSeconds
            generated_corpus_released = $corpusReleased
            representative_source_executed = $false
            unity_executed = $false
        } | ConvertTo-Json | Set-Content -LiteralPath (
            (Join-Path $timedOutReport 'external-timeout-receipt.json')) -Encoding UTF8
    } elseif ($Suite -eq 'DocumentRangeV4CrossoverMeasurement') {
        $timedOutCorpus = Assert-ProviderOwnedPath -Path (
            (Join-Path $state.Layout.PocRoot (
                "document-range-v4\crossover-measurement\runs\$RunId")))
        Remove-ProviderOwnedDirectory -Path $timedOutCorpus
        $corpusReleased = -not (Test-Path -LiteralPath $timedOutCorpus)
        $timedOutReport = Assert-ProviderOwnedPath -Path (
            (Join-Path $state.Layout.ReportsRoot (
                "document-range-v4\crossover-measurement\runs\$RunId")))
        New-Item -ItemType Directory -Force -Path $timedOutReport | Out-Null
        [ordered]@{
            schema = 'unity-yaml-document-range-v4-crossover-external-timeout-v1'
            run_id = $RunId
            run_status = 'measurement_aborted_by_safety_guard'
            error_code = 'external_hard_timeout'
            hard_timeout_seconds = $HardTimeoutSeconds
            generated_corpus_released = $corpusReleased
            representative_source_executed = $false
            unity_executed = $false
            profile_candidate_emitted = $false
        } | ConvertTo-Json | Set-Content -LiteralPath (
            (Join-Path $timedOutReport 'external-timeout-receipt.json')) -Encoding UTF8
    } elseif ($Suite -eq 'DocumentRangeV4FourToFiveLaneMeasurement') {
        $timedOutCorpus = Assert-ProviderOwnedPath -Path (
            (Join-Path $state.Layout.PocRoot (
                "document-range-v4\four-to-five-lane-measurement\runs\$RunId")))
        Remove-ProviderOwnedDirectory -Path $timedOutCorpus
        $corpusReleased = -not (Test-Path -LiteralPath $timedOutCorpus)
        $timedOutReport = Assert-ProviderOwnedPath -Path (
            (Join-Path $state.Layout.ReportsRoot (
                "document-range-v4\four-to-five-lane-measurement\runs\$RunId")))
        New-Item -ItemType Directory -Force -Path $timedOutReport | Out-Null
        [ordered]@{
            schema = 'unity-yaml-document-range-v4-four-to-five-lane-external-timeout-v1'
            run_id = $RunId
            run_status = 'measurement_aborted_by_safety_guard'
            error_code = 'external_hard_timeout'
            hard_timeout_seconds = $HardTimeoutSeconds
            generated_corpus_released = $corpusReleased
            representative_source_executed = $false
            unity_executed = $false
            profile_candidate_emitted = $false
        } | ConvertTo-Json | Set-Content -LiteralPath (
            (Join-Path $timedOutReport 'external-timeout-receipt.json')) -Encoding UTF8
    }
    throw "Unity YAML Provider contract tests exceeded the $HardTimeoutSeconds-second liveness limit."
}
$process.WaitForExit()
$process.Refresh()
$exitCode = $process.ExitCode
if ($null -eq $exitCode) {
    throw 'Unity YAML Provider contract tests exited, but the exit code was unavailable.'
}

if (Test-Path -LiteralPath $stdoutPath) {
    Get-Content -LiteralPath $stdoutPath -Encoding UTF8 | Write-Host
}
if ($exitCode -ne 0) {
    if (Test-Path -LiteralPath $stderrPath) {
        Get-Content -LiteralPath $stderrPath -Encoding UTF8 | Write-Error
    }
    throw "Unity YAML Provider contract tests failed with exit code $exitCode."
}

$reportRelative = switch ($Suite) {
    'DocumentRange' { "document-range\runs\$RunId" }
    'DocumentRangeV2' { "document-range-v2\runs\$RunId" }
    'DocumentRangeV3' { "document-range-v3\runs\$RunId" }
    'DocumentRangeV4Profile' {
        "document-range-v4\profile-schema\runs\$RunId"
    }
    'DocumentRangeV4Admission' {
        "document-range-v4\provider-admission\runs\$RunId"
    }
    'DocumentRangeV4Planning' {
        "document-range-v4\automatic-planning\runs\$RunId"
    }
    'DocumentRangeV4Capacity' {
        "document-range-v4\capacity-admission\runs\$RunId"
    }
    'DocumentRangeV4Rollback' {
        "document-range-v4\rollback-admission-receipt\runs\$RunId"
    }
    'DocumentRangeV4IntegrityReduction' {
        "document-range-v4\integrity-reduction\runs\$RunId"
    }
    'DocumentRangeV4Calibration' {
        "document-range-v4\generated-calibration\runs\$RunId"
    }
    'DocumentRangeV4SceneProfileV2Calibration' {
        "document-range-v4\scene-profile-v2-calibration-contract\runs\$RunId"
    }
    'DocumentRangeV4SceneProfileV2GeneratedCalibration' {
        "document-range-v4\scene-profile-v2-generated-calibration\runs\$RunId"
    }
    'DocumentRangeV4SceneProfileV3Replacement' {
        "document-range-v4\scene-profile-v3-replacement-contract\runs\$RunId"
    }
    'DocumentRangeV4SceneProfileV3GeneratedCalibration' {
        "document-range-v4\scene-profile-v3-generated-calibration\runs\$RunId"
    }
    'DocumentRangeV4CrossoverMeasurementContract' {
        "document-range-v4\crossover-measurement-contract\runs\$RunId"
    }
    'DocumentRangeV4CrossoverMeasurement' {
        "document-range-v4\crossover-measurement\runs\$RunId"
    }
    'DocumentRangeV4FourToFiveLaneMeasurementContract' {
        "document-range-v4\four-to-five-lane-measurement-contract\runs\$RunId"
    }
    'DocumentRangeV4FourToFiveLaneMeasurement' {
        "document-range-v4\four-to-five-lane-measurement\runs\$RunId"
    }
    'DocumentRangeV4RealSample' {
        "document-range-v4\representative-scene-entry-contract\runs\$RunId"
    }
    'DocumentRangeV3Closure' {
        "document-range-v3\four-worker-closure\runs\$RunId"
    }
    'DocumentRangeV2RealSample' {
        "document-range-v2\real-sample-entry-contract\runs\$RunId"
    }
    'DocumentRangeV3RealSample' {
        "document-range-v3\real-sample-entry-contract\runs\$RunId"
    }
    default { "runs\$RunId" }
}
$reportRoot = Assert-ProviderOwnedPath -Path (
    (Join-Path $state.Layout.ReportsRoot $reportRelative))
Write-Host "Unity YAML Provider $Suite contract tests complete: $reportRoot"
