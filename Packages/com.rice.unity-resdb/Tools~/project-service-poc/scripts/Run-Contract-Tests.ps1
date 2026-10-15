[CmdletBinding()]
param(
    [string] $ProjectRoot,
    [string] $ValidationRoot,
    [string] $RunId,
    [ValidateSet(
        'all',
        'focused-validation-storage-lifecycle',
        'focused-source-epoch-worker-gate',
        'focused-fast-route-integration',
        'focused-fast-full-rebuild-integration',
        'focused-full-rebuild-v1',
        'focused-full-rebuild-meta-coverage',
        'focused-full-rebuild-import-queue',
        'focused-full-rebuild-v2-activation',
        'focused-rebuild-diagnostics',
        'focused-rebuild-run-control-closure',
        'focused-full-rebuild-failure-attribution',
        'focused-worker-memory-policy',
        'focused-memory-incident-evidence',
        'focused-project-binding-admission',
        'focused-coverage-exclusion',
        'focused-manifest-projection-reuse',
        'focused-incremental-completion',
        'focused-fast-production-activation',
        'focused-fast-production-progress-repair',
        'focused-fast-terminal-repair',
        'focused-coverage-timing-closure',
        'focused-representative-v1-advisory',
        'focused-rebuild-projection-input',
        'focused-rebuild-projection-gate',
        'focused-rebuild-projection-execution',
        'focused-projection-route-evidence',
        'focused-integrated-dataset-route-capture',
        'focused-global-capacity-governor',
        'focused-worker-terminal-convergence',
        'focused-aggregator-batch-window',
        'focused-aggregator-producer-batching',
        'focused-aggregator-producer-closure',
        'focused-producer-metrics-closure',
        'focused-tail-barrier-attribution',
        'focused-candidate-cost-diagnostics',
        'focused-candidate-phase-attribution',
        'focused-manifest-preparation-cost',
        'focused-candidate-write-cost',
        'focused-yaml-resource-cost',
        'focused-aggregator-timeout-diagnostics')]
    [string] $Selector = 'all',
    [ValidateRange(30, 1800)]
    [int] $HardTimeoutSeconds = 300
)

. (Join-Path $PSScriptRoot 'ProjectService.Common.ps1')
if (-not [string]::IsNullOrWhiteSpace($ProjectRoot)) {
    throw 'External ProjectRoot is not accepted by the bounded validation runner.'
}
if ([string]::IsNullOrWhiteSpace($RunId)) {
    $RunId = [DateTime]::UtcNow.ToString(
        'yyyyMMddTHHmmssfffZ',
        [Globalization.CultureInfo]::InvariantCulture)
}
if ($RunId -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]{0,79}$') {
    throw 'RunId contains unsupported characters.'
}

$stateArguments = @{ RunId = $RunId }
if ($PSBoundParameters.ContainsKey('ValidationRoot')) {
    $stateArguments.ValidationRoot = $ValidationRoot
}
$sourceDigest = Get-ProjectServiceValidationSourceDigest
$lockDigests = Get-ProjectServiceValidationLockDigests
$state = New-ProjectServiceValidationToolchain @stateArguments
$state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_SOURCE_SHA256'] = $sourceDigest
$state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY'] =
    $state.Context.RootState.RepositoryIdentity
$state.ProductionEnvironment['PROJECT_SERVICE_VALIDATION_SOURCE_SHA256'] = $sourceDigest
$stopwatch = [Diagnostics.Stopwatch]::StartNew()
$status = 'success'
$originalError = $null
$pendingError = $null
$completion = $null
$logTail = 'none'
$process = $null
$preserveRun = $false
$producerCostStagingPath = $null
$producerCostArtifact = $null
$candidateWriteCostStagingPath = $null
$validationChildSucceeded = $false
$persistentEnvironmentBefore = Get-ResDBPersistentEnvironmentSnapshot
$memoryTranscript = $null

function Read-BoundedDiagnosticTail {
    param([string[]] $Paths)
    $parts = @()
    foreach ($path in $Paths) {
        if (Test-Path -LiteralPath $path -PathType Leaf) {
            $parts += Get-Content -LiteralPath $path -Encoding UTF8 -Tail 80
        }
    }
    if ($parts.Count -eq 0) { return 'diagnostic_tail=none;last_durable_phase=unknown' }
    $tail = $parts -join [Environment]::NewLine
    $matches = [regex]::Matches($tail, 'AGGREGATOR_DIAGNOSTIC\|[^\r\n]*phase=([^|\r\n]+)')
    $phase = if ($matches.Count -eq 0) { 'unknown' } else { $matches[$matches.Count - 1].Groups[1].Value }
    return ($tail + [Environment]::NewLine + 'last_durable_phase=' + $phase)
}

function Publish-CandidateWriteCostArtifact {
    param([string] $StagingPath, $Context, [string] $SourceSnapshotDigest,
        [bool] $RequireComplete)
    if (-not (Test-ValidationPathDescendant -Path $StagingPath -Root $Context.RunRoot)) {
        throw 'candidate_write_cost_artifact_escape'
    }
    if (-not (Test-Path -LiteralPath $StagingPath -PathType Leaf)) {
        if ($RequireComplete) { throw 'candidate_write_cost_artifact_missing' }
        return $null
    }
    $null = Assert-ValidationNoReparsePath -Path $StagingPath
    if ((Get-Item -LiteralPath $StagingPath).Length -gt 262144) {
        throw 'candidate_write_cost_artifact_too_large'
    }
    $record = Get-Content -Raw -LiteralPath $StagingPath -Encoding UTF8 |
        ConvertFrom-Json -Depth 30
    if ($record.schema -cne 'unity-resdb-candidate-write-cost-v1' -or
        $record.repository_identity -cne $Context.RootState.RepositoryIdentity -or
        $record.run_id -cne $Context.RunId -or
        $record.source_snapshot_sha256 -cne $SourceSnapshotDigest -or
        $record.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
        $record.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
        $record.expected_sample_count -ne 12 -or
        $record.completed_sample_count -ne @($record.samples).Count) {
        throw 'candidate_write_cost_artifact_identity_invalid'
    }
    $modes = @('A', 'B', 'B', 'A', 'A', 'C', 'C', 'A', 'A', 'D', 'D', 'A')
    $canonical = $null
    for ($index = 0; $index -lt @($record.samples).Count; $index++) {
        if ($index -ge 12) { throw 'candidate_write_cost_artifact_sample_count' }
        $sample = @($record.samples)[$index]
        $fast = $modes[$index] -in @('B', 'D')
        $original = $modes[$index] -in @('A', 'B')
        if ($sample.ordinal -ne ($index + 1) -or
            $sample.mode -cne $modes[$index] -or
            [bool]$sample.original_sql -ne $original -or
            $sample.journal_mode -cne 'delete' -or
            $sample.synchronous -ne $(if ($fast) { 0 } else { 2 }) -or
            $sample.evidence_count -ne 512 -or
            $sample.completed_attempt_count -ne 512 -or
            $sample.provisional_fact_count -ne 0 -or
            $sample.candidate_status -cne 'valid_complete' -or
            $sample.sample.asset_count -ne 576 -or $sample.sample.edge_count -ne 512 -or
            $sample.sample.ordinary_route_count -ne 512 -or $sample.sample.identity_route_count -ne 64 -or
            $sample.sample.producer.enabled -or $sample.sample.grouped -or
            $null -eq $sample.sample.resources -or $null -eq $sample.sample.batches) {
            throw 'candidate_write_cost_artifact_sample_invalid'
        }
        if ($null -eq $canonical) { $canonical = $sample.sample.logical_content_sha256 }
        if ($sample.sample.logical_content_sha256 -cne $canonical) {
            throw 'candidate_write_cost_artifact_canonical_drift'
        }
    }
    if ($RequireComplete -and ($record.status -cne 'complete' -or
        $record.partial_reason -cne 'none' -or @($record.samples).Count -ne 12)) {
        throw 'candidate_write_cost_artifact_incomplete'
    }
    $path = Join-Path $Context.EvidenceRoot 'candidate-write-cost.json'
    Write-ValidationAtomicJson -Path $path -Value $record -MaximumBytes 262144
    return [pscustomobject]@{
        Sha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()
        CompletedSampleCount = $record.completed_sample_count
        Status = $record.status
    }
}

function Publish-ProducerCostArtifact {
    param(
        [Parameter(Mandatory = $true)][string] $StagingPath,
        [Parameter(Mandatory = $true)] $Context,
        [Parameter(Mandatory = $true)][string] $SourceSnapshotDigest,
        [Parameter(Mandatory = $true)][bool] $RequireComplete
    )

    if (-not (Test-ValidationPathDescendant -Path $StagingPath -Root $Context.RunRoot)) {
        throw 'producer_cost_artifact_staging_escape'
    }
    if (-not (Test-Path -LiteralPath $StagingPath -PathType Leaf)) {
        if ($RequireComplete) { throw 'producer_cost_artifact_missing' }
        return $null
    }
    $null = Assert-ValidationNoReparsePath -Path $StagingPath
    if ((Get-Item -LiteralPath $StagingPath).Length -gt 65536) {
        throw 'producer_cost_artifact_too_large'
    }
    $record = Get-Content -Raw -LiteralPath $StagingPath -Encoding UTF8 |
        ConvertFrom-Json -Depth 20
    if ($record.schema -cne 'unity-resdb-producer-cost-attribution-v1' -or
        $record.repository_identity -cne $Context.RootState.RepositoryIdentity -or
        $record.run_id -cne $Context.RunId -or
        $record.source_snapshot_sha256 -cne $SourceSnapshotDigest -or
        $record.expected_sample_count -ne 4 -or
        $record.completed_sample_count -ne @($record.samples).Count) {
        throw 'producer_cost_artifact_identity_invalid'
    }
    $expectedLabels = @(
        'pair1-baseline',
        'pair1-grouped',
        'pair2-grouped',
        'pair2-baseline')
    $requiredSampleFields = @(
        'label', 'grouped', 'logical_content_sha256', 'asset_count', 'edge_count',
        'identity_route_count', 'ordinary_route_count',
        'candidate_build_inclusive_microseconds', 'end_to_end_inclusive_microseconds',
        'provider_execution_inclusive_microseconds',
        'provider_bridge_publication_inclusive_microseconds',
        'backpressure_wait_count', 'backpressure_wait_inclusive_microseconds',
        'drain_wait_count', 'drain_wait_inclusive_microseconds',
        'writer_inclusive_microseconds', 'transaction_count',
        'transaction_inclusive_microseconds', 'commit_count',
        'commit_inclusive_microseconds', 'batches', 'producer', 'resources',
        'critical_path')
    for ($index = 0; $index -lt @($record.samples).Count; $index++) {
        $sample = @($record.samples)[$index]
        if ($index -ge $expectedLabels.Count -or
            $sample.label -cne $expectedLabels[$index] -or
            (($index -in @(1, 2)) -ne [bool]$sample.grouped)) {
            throw 'producer_cost_artifact_order_invalid'
        }
        $fieldNames = @($sample.PSObject.Properties.Name)
        foreach ($field in $requiredSampleFields) {
            if ($field -notin $fieldNames) {
                throw 'producer_cost_artifact_sample_incomplete'
            }
        }
        if ($null -eq $sample.batches -or $null -eq $sample.producer -or
            $null -eq $sample.resources) {
            throw 'producer_cost_artifact_sample_incomplete'
        }
    }
    if ($RequireComplete) {
        if ($record.status -cne 'complete' -or
            $record.partial_reason -cne 'none' -or
            @($record.samples).Count -ne 4 -or
            $null -eq $record.aggregate -or
            $null -eq $record.critical_path) {
            throw 'producer_cost_artifact_not_complete'
        }
    } elseif ($record.status -cne 'partial' -and $record.status -cne 'complete') {
        throw 'producer_cost_artifact_status_invalid'
    }

    $artifactPath = Join-Path $Context.EvidenceRoot 'producer-cost-attribution.json'
    $null = Assert-ValidationNoReparsePath -Path $Context.EvidenceRoot
    Write-ValidationAtomicJson -Path $artifactPath -Value $record
    $artifactHash = (Get-FileHash -LiteralPath $artifactPath -Algorithm SHA256).
        Hash.ToLowerInvariant()
    return [pscustomobject]@{
        Path = $artifactPath
        Sha256 = $artifactHash
        Status = [string]$record.status
        CompletedSampleCount = [int]$record.completed_sample_count
    }
}

try {
    if ($Selector -ceq 'focused-worker-memory-policy') {
        $memoryTranscript = Join-Path $state.Context.EvidenceRoot 'build-and-suite-transcript.log'
        $null = Assert-ValidationNoReparsePath -Path $state.Context.EvidenceRoot
        $null = Start-Transcript -LiteralPath $memoryTranscript -NoClobber
        $state | Add-Member -MemberType NoteProperty -Name OwnedBuildLogRoot -Value $state.Context.EvidenceRoot
        $state | Add-Member -MemberType NoteProperty -Name OwnedBuildLogCount -Value 0
    }
    $harnessGraphProperties = @(Get-ProjectServiceValidationGraphProperties `
        -ToolchainState $state `
        -Graph Harness)
    Invoke-ProjectServiceLockedRestore `
        -ToolchainState $state `
        -ExpectedLockDigests $lockDigests
    Assert-ProjectServiceValidationDigestsEqual `
        -Expected $lockDigests `
        -Actual (Get-ProjectServiceValidationLockDigests) `
        -FailureCode 'validation_workspace_lock_drift'
    if ((Get-ProjectServiceValidationSourceDigest) -cne $sourceDigest) {
        throw 'validation_workspace_source_drift'
    }
    if ($stopwatch.Elapsed.TotalSeconds -ge $HardTimeoutSeconds) {
        $status = 'timeout'
        throw "Project Service validation exceeded the $HardTimeoutSeconds-second limit."
    }

    Invoke-ProjectServiceDotNet -Arguments (@(
        'build',
        $script:ProjectServiceProject,
        '--configuration', 'Release',
        '--runtime', 'win-x64',
        '--no-restore',
        '--no-incremental',
        '--disable-build-servers',
        '-maxcpucount:1',
        '-p:UseSharedCompilation=false',
        '-p:BuildProjectReferences=true'
    ) + $harnessGraphProperties) `
        -ToolchainState $state `
        -EnvironmentVariables $state.HarnessEnvironment
    Assert-ProjectServiceGraphBuildOutputs `
        -ToolchainState $state `
        -Graph Harness
    Assert-ProjectServiceValidationDigestsEqual `
        -Expected $lockDigests `
        -Actual (Get-ProjectServiceValidationLockDigests) `
        -FailureCode 'validation_workspace_lock_drift'
    if ((Get-ProjectServiceValidationSourceDigest) -cne $sourceDigest) {
        throw 'validation_workspace_source_drift'
    }
    if ($stopwatch.Elapsed.TotalSeconds -ge $HardTimeoutSeconds) {
        $status = 'timeout'
        throw "Project Service validation exceeded the $HardTimeoutSeconds-second limit."
    }

    if ($Selector -in @(
            'focused-project-binding-admission',
            'focused-coverage-exclusion',
            'focused-manifest-projection-reuse',
            'focused-incremental-completion',
            'focused-rebuild-run-control-closure',
            'focused-full-rebuild-failure-attribution',
            'focused-worker-memory-policy',
            'focused-memory-incident-evidence',
            'focused-aggregator-batch-window',
            'focused-aggregator-producer-batching',
            'focused-aggregator-producer-closure',
            'focused-producer-metrics-closure',
            'focused-tail-barrier-attribution',
            'focused-candidate-cost-diagnostics',
            'focused-candidate-phase-attribution',
            'focused-manifest-preparation-cost',
            'focused-candidate-write-cost',
            'focused-yaml-resource-cost',
            'focused-aggregator-timeout-diagnostics')) {
        $productionGraphProperties = @(Get-ProjectServiceValidationGraphProperties `
            -ToolchainState $state `
            -Graph Production)
        Invoke-ProjectServiceSidecarProductionLockedRestore `
            -ToolchainState $state `
            -ExpectedLockDigests $lockDigests
        Assert-ProjectServiceValidationDigestsEqual `
            -Expected $lockDigests `
            -Actual (Get-ProjectServiceValidationLockDigests) `
            -FailureCode 'validation_workspace_lock_drift'
        if ((Get-ProjectServiceValidationSourceDigest) -cne $sourceDigest) {
            throw 'validation_workspace_source_drift'
        }
        if ($stopwatch.Elapsed.TotalSeconds -ge $HardTimeoutSeconds) {
            $status = 'timeout'
            throw "Project Service validation exceeded the $HardTimeoutSeconds-second limit."
        }

        Invoke-ProjectServiceDotNet -Arguments (@(
            'build',
            $script:ProjectServiceSidecarProject,
            '--configuration', 'Release',
            '--runtime', 'win-x64',
            '--no-restore',
            '--no-incremental',
            '--disable-build-servers',
            '-maxcpucount:1',
            '-p:UseSharedCompilation=false',
            '-p:BuildProjectReferences=true'
        ) + $productionGraphProperties) `
            -ToolchainState $state `
            -EnvironmentVariables $state.ProductionEnvironment
        Assert-ProjectServiceGraphBuildOutputs `
            -ToolchainState $state `
            -Graph Production
        $productionSidecarPath = Join-Path $state.Layout.ProductionSidecarArtifactsRoot (
            'bin\UnityResDB.Sidecar\Release\net10.0\win-x64\UnityResDB.Sidecar.exe')
        if (-not (Test-Path -LiteralPath $productionSidecarPath -PathType Leaf)) {
            throw 'validation_production_sidecar_executable_missing'
        }
        if (-not (Test-ValidationPathDescendant `
                -Path $productionSidecarPath `
                -Root $state.Layout.ProductionSidecarArtifactsRoot)) {
            throw 'validation_production_sidecar_executable_escape'
        }
        $state.HarnessEnvironment['UNITY_RESDB_PRODUCTION_SIDECAR_PATH'] =
            $productionSidecarPath
    }
    Assert-ProjectServiceValidationDigestsEqual `
        -Expected $lockDigests `
        -Actual (Get-ProjectServiceValidationLockDigests) `
        -FailureCode 'validation_workspace_lock_drift'
    if ((Get-ProjectServiceValidationSourceDigest) -cne $sourceDigest) {
        throw 'validation_workspace_source_drift'
    }
    if ($stopwatch.Elapsed.TotalSeconds -ge $HardTimeoutSeconds) {
        $status = 'timeout'
        throw "Project Service validation exceeded the $HardTimeoutSeconds-second limit."
    }

    $assembly = Join-Path $state.Layout.HarnessProjectServiceArtifactsRoot (
        'bin\UnityResDB.ProjectService.Poc\Release\net10.0\win-x64\' +
        'UnityResDB.ProjectService.Poc.dll')
    if (-not (Test-Path -LiteralPath $assembly -PathType Leaf)) {
        throw 'Project Service validation assembly is missing.'
    }
    if ($Selector -ceq 'focused-candidate-write-cost') {
        $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] =
            (Get-FileHash -LiteralPath $assembly -Algorithm SHA256).Hash.ToLowerInvariant()
        $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] =
            (Get-FileHash -LiteralPath $productionSidecarPath -Algorithm SHA256).Hash.ToLowerInvariant()
    }
    if ($Selector -ceq 'focused-validation-storage-lifecycle') {
        $focusedRoot = Join-Path $state.Context.WorkRoot 'focused-validation-root'
        $currentProcess = Get-ValidationCurrentProcessIdentity
        $filePath = 'pwsh'
        $arguments = @(
            '-NoLogo',
            '-NoProfile',
            '-NonInteractive',
            '-File', ('"' + (Join-Path $script:ProjectServiceToolRoot (
                '..\common\Test-ValidationWorkspace.ps1')) + '"'),
            '-ValidationRoot', ('"' + $focusedRoot + '"'),
            '-RepositoryRoot', ('"' + $script:ProjectServiceRepositoryRoot + '"'),
            '-LiveProcessId', $currentProcess.ProcessId,
            '-LiveProcessStartUtcTicks', $currentProcess.ProcessStartUtcTicks
        )
    } else {
        $syntheticProject = Join-Path $state.Context.WorkRoot 'synthetic-project'
        $null = New-Item -ItemType Directory -Force -Path $syntheticProject
        foreach ($directoryName in @('Assets', 'Packages', 'ProjectSettings')) {
            $null = New-Item -ItemType Directory -Force -Path (
                Join-Path $syntheticProject $directoryName)
        }
        $script:ProjectServiceProjectRoot = $syntheticProject
        if ($Selector -ceq 'focused-producer-metrics-closure') {
            $producerCostStagingPath = Join-Path $syntheticProject (
                'Library\ResDB\poc\project-service-v1\runs\' + $RunId +
                '\producer-cost-attribution.json')
        }
        $filePath = 'dotnet'
        if ($Selector -ceq 'focused-candidate-write-cost') {
            $candidateWriteCostStagingPath = Join-Path $syntheticProject (
                'Library\ResDB\poc\project-service-v1\runs\' + $RunId +
                '\candidate-write-cost.json')
        }
        $arguments = @(('"' + $assembly + '"'))
        if ($Selector -cne 'all') {
            $arguments += $Selector
        }
        $arguments += @(
            '--project-root', ('"' + $syntheticProject + '"'),
            '--run-id', $RunId)
    }

    $stdoutPath = Join-Path $state.Layout.LogsRoot "$RunId.stdout.log"
    $stderrPath = Join-Path $state.Layout.LogsRoot "$RunId.stderr.log"
    $previousEnvironment = @{}
    try {
        foreach ($name in $state.HarnessEnvironment.Keys) {
            $previousEnvironment[$name] = [Environment]::GetEnvironmentVariable(
                $name,
                [EnvironmentVariableTarget]::Process)
            [Environment]::SetEnvironmentVariable(
                $name,
                [string]$state.HarnessEnvironment[$name],
                [EnvironmentVariableTarget]::Process)
        }
        $process = Start-Process `
            -FilePath $filePath `
            -ArgumentList $arguments `
            -RedirectStandardOutput $stdoutPath `
            -RedirectStandardError $stderrPath `
            -WindowStyle Hidden `
            -PassThru
        $null = $process.Handle
    } finally {
        foreach ($name in $previousEnvironment.Keys) {
            [Environment]::SetEnvironmentVariable(
                $name,
                $previousEnvironment[$name],
                [EnvironmentVariableTarget]::Process)
        }
    }

    $remainingMilliseconds = ($HardTimeoutSeconds * 1000L) -
        $stopwatch.ElapsedMilliseconds
    if ($remainingMilliseconds -le 0) {
        $status = 'timeout'
        $logTail = Read-BoundedDiagnosticTail @($stdoutPath, $stderrPath)
        $process.Kill($true)
        $process.WaitForExit()
        throw "Project Service validation exceeded the $HardTimeoutSeconds-second limit."
    }
    $exited = $process.WaitForExit([int][Math]::Min(
        $remainingMilliseconds,
        [int]::MaxValue))
    if (-not $exited) {
        $status = 'timeout'
        $logTail = Read-BoundedDiagnosticTail @($stdoutPath, $stderrPath)
        $process.Kill($true)
        $process.WaitForExit()
        throw "Project Service validation exceeded the $HardTimeoutSeconds-second limit."
    }
    $process.WaitForExit()
    $process.Refresh()
    if (Test-Path -LiteralPath $stdoutPath -PathType Leaf) {
        Get-Content -LiteralPath $stdoutPath -Encoding UTF8 | Write-Host
    }
    $logTail = Read-BoundedDiagnosticTail @($stdoutPath, $stderrPath)
    if ($process.ExitCode -ne 0) {
        if (Test-Path -LiteralPath $stderrPath -PathType Leaf) {
            Get-Content -LiteralPath $stderrPath -Encoding UTF8 | Write-Error
        }
        throw "Project Service validation failed with exit code $($process.ExitCode)."
    }
    $validationChildSucceeded = $true
    Assert-ProjectServiceValidationDigestsEqual `
        -Expected $lockDigests `
        -Actual (Get-ProjectServiceValidationLockDigests) `
        -FailureCode 'validation_workspace_lock_drift'
    if ((Get-ProjectServiceValidationSourceDigest) -cne $sourceDigest) {
        throw 'validation_workspace_source_drift'
    }
} catch [System.Management.Automation.PipelineStoppedException] {
    $status = 'cancelled'
    $originalError = $_.Exception.Message
    $pendingError = $_
} catch [System.OperationCanceledException] {
    $status = 'cancelled'
    $originalError = $_.Exception.Message
    $pendingError = $_
} catch {
    if ($status -ceq 'success') {
        $status = 'failure'
    }
    $originalError = $_.Exception.Message
    $pendingError = $_
} finally {
    if ($null -ne $process) {
        try {
            $process.Refresh()
            if (-not $process.HasExited) {
                if ($status -ceq 'timeout') {
                    $logTail = Read-BoundedDiagnosticTail @($stdoutPath, $stderrPath)
                }
                $process.Kill($true)
                if (-not $process.WaitForExit(5000)) {
                    $preserveRun = $true
                }
            }
        } catch {
            $preserveRun = $true
            if ([string]::IsNullOrWhiteSpace($originalError)) {
                $status = 'failure'
                $originalError = $_.Exception.Message
                $pendingError = $_
            }
        }
    }
    if ($preserveRun -and [string]::IsNullOrWhiteSpace($originalError)) {
        $status = 'failure'
        $originalError = 'validation_workspace_child_process_still_live'
    }
    if ($Selector -ceq 'focused-producer-metrics-closure' -and
        $null -ne $producerCostStagingPath) {
        try {
            $producerCostArtifact = Publish-ProducerCostArtifact `
                -StagingPath $producerCostStagingPath `
                -Context $state.Context `
                -SourceSnapshotDigest $sourceDigest `
                -RequireComplete $validationChildSucceeded
            if ($null -eq $producerCostArtifact) {
                $logTail += "`nproducer_cost_artifact=none;completed_samples=0"
            } else {
                $logTail += "`nproducer_cost_artifact=producer-cost-attribution.json;" +
                    "sha256=$($producerCostArtifact.Sha256);" +
                    "status=$($producerCostArtifact.Status);" +
                    "completed_samples=$($producerCostArtifact.CompletedSampleCount)"
            }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) {
                $status = 'failure'
                $originalError = $_.Exception.Message
                $pendingError = $_
            } else {
                $logTail += "`nproducer_cost_artifact_error=" + $_.Exception.Message
                if ($null -ne $pendingError) {
                    $pendingError.Exception.Data['producer_cost_artifact_error'] =
                        $_.Exception.Message
                }
            }
        }
    }
    if ($Selector -ceq 'focused-candidate-write-cost' -and
        $null -ne $candidateWriteCostStagingPath) {
        try {
            $artifact = Publish-CandidateWriteCostArtifact `
                -StagingPath $candidateWriteCostStagingPath -Context $state.Context `
                -SourceSnapshotDigest $sourceDigest -RequireComplete $validationChildSucceeded
            if ($null -eq $artifact) {
                $logTail += "`ncandidate_write_cost_artifact=none;completed_samples=0"
            } else {
                $logTail += "`ncandidate_write_cost_artifact=candidate-write-cost.json;" +
                    "sha256=$($artifact.Sha256);status=$($artifact.Status);" +
                    "completed_samples=$($artifact.CompletedSampleCount)"
            }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) {
                $status = 'failure'
                $originalError = $_.Exception.Message
                $pendingError = $_
            } else {
                $logTail += "`ncandidate_write_cost_artifact_error=" + $_.Exception.Message
            }
        }
    }
    $environmentOutcome = 'unchanged'
    try {
        if ((Get-ResDBPersistentEnvironmentSnapshot) -cne $persistentEnvironmentBefore) {
            throw 'resdb_toolchain_persistent_environment_changed'
        }
    } catch {
        $environmentOutcome = 'verification_failed'
        if ([string]::IsNullOrWhiteSpace($originalError)) {
            $status = 'failure'
            $originalError = $_.Exception.Message
            $pendingError = $_
        } else {
            $logTail += "`npersistent_environment_error=" + $_.Exception.Message
            if ($null -ne $pendingError) {
                $pendingError.Exception.Data['persistent_environment_error'] = $_.Exception.Message
            }
        }
    }
    $logTail += "`npersistent_environment=" + $environmentOutcome
    if ($null -ne $memoryTranscript) {
        try {
            $null = Stop-Transcript
            if ((Get-Item -LiteralPath $memoryTranscript).Length -gt 4194304) {
                throw 'worker_memory_build_transcript_exceeded_bound'
            }
            $logTail += "`nowned_full_transcript=build-and-suite-transcript.log;sha256=" +
                (Get-FileHash -LiteralPath $memoryTranscript -Algorithm SHA256).Hash.ToLowerInvariant()
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) {
                $status = 'failure'
                $originalError = $_.Exception.Message
                $pendingError = $_
            } else { $logTail += "`ntranscript_error=" + $_.Exception.Message }
        }
    }
    $stopwatch.Stop()
    $completion = Complete-ValidationWorkspaceRun `
        -Context $state.Context `
        -Status $status `
        -CommandIdentity ('project-service-' + $Selector) `
        -SourceSnapshotDigest $sourceDigest `
        -ElapsedMilliseconds $stopwatch.ElapsedMilliseconds `
        -OriginalError $originalError `
        -RetainedLogTail $logTail `
        -PreserveRun:$preserveRun
}

if ($null -ne $pendingError) {
    if ($completion.CleanupOutcome -cne 'removed' -or
        -not [string]::IsNullOrWhiteSpace($completion.EvidenceError)) {
        Write-Warning 'Validation cleanup or evidence publication also failed; the original error remains authoritative.'
    }
    throw $pendingError
}
if ($completion.CleanupOutcome -cne 'removed') {
    throw "Validation workspace cleanup failed: $($completion.CleanupError)"
}
if (-not [string]::IsNullOrWhiteSpace($completion.EvidenceError)) {
    throw "Validation evidence publication failed: $($completion.EvidenceError)"
}
Write-Host "Project Service validation complete: $Selector"
