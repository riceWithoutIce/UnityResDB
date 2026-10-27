[CmdletBinding()]
param(
    [string] $ProjectRoot,
    [string] $ValidationRoot,
    [string] $RunId,
    [ValidateSet(
        'all',
        'focused-startup-prefix-diagnostics',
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
        'focused-manifest-observation-reuse',
        'focused-paired-path-observation-ab', 'focused-worker-input-preparation-attribution', 'focused-inplace-result-storage', 'focused-preparation-parser-overlap', 'focused-source-identity-parser-mode', 'focused-manifest-preparation-concurrency',
        'focused-yaml-fact-lifecycle',
        'focused-yaml-event-paths', 'focused-yaml-parser-modes', 'focused-yaml-event-boundary', 'focused-compact-parser-poc', 'focused-yaml-resource-profiles', 'focused-animation-subtree-policy', 'focused-animation-sample-diagnostic', 'focused-yaml-parser-cost',
        'focused-inspection-cost-attribution',
        'focused-hash-validation-publisher-attribution',
        'focused-summary-critical-path-reassessment',
        'focused-summary-degradation-projection', 'focused-direct-candidate-summary',
        'focused-preparation-writer',
        'focused-preparation-writer-matrix',
        'focused-parse-preparation-cost',
        'focused-preparation-attribution', 'focused-ordinary-route-concurrency', 'focused-provider-scaling-diagnostic', 'focused-provider-cost-attribution', 'focused-provider-cost-ownership', 'focused-provider-fact-sizing', 'focused-provider-temporary-state', 'focused-validation-frame-reuse', 'focused-provider-container-reuse', 'focused-provider-combined-cost',
        'focused-yaml-fact-v4-repair',
        'focused-candidate-write-cost',
        'focused-yaml-resource-cost',
        'focused-aggregator-timeout-diagnostics')]
    [string] $Selector = 'all',
    [ValidateSet('CollectBaseline', 'Accept')]
    [string] $ParsePreparationOperation = 'Accept',
    [ValidateSet('CollectBaseline', 'Accept')]
    [string] $PreparationAttributionOperation = 'Accept',
    [ValidateSet('Evaluate', 'Accept')]
    [string] $ProviderFactSizingPhase = 'Evaluate',
    [ValidateSet('CollectBaseline', 'Accept')]
    [string] $ProviderTemporaryStatePhase,
    [ValidateSet('CollectBaseline', 'Accept')]
    [string] $ProviderContainerReusePhase,
    [string] $YamlEventBoundaryBaseline,
    [ValidateRange(30, 1800)]
    [int] $HardTimeoutSeconds = 300
)

$inspectionAttemptClock = if ($Selector -in @('focused-inspection-cost-attribution',
        'focused-hash-validation-publisher-attribution',
        'focused-summary-critical-path-reassessment',
        'focused-summary-degradation-projection', 'focused-direct-candidate-summary', 'focused-yaml-event-paths', 'focused-yaml-parser-modes', 'focused-yaml-event-boundary', 'focused-compact-parser-poc', 'focused-yaml-resource-profiles', 'focused-animation-subtree-policy', 'focused-animation-sample-diagnostic', 'focused-yaml-parser-cost', 'focused-source-identity-parser-mode', 'focused-worker-input-preparation-attribution', 'focused-paired-path-observation-ab')) { [Diagnostics.Stopwatch]::StartNew() } else { $null }
$inspectionDeadline = if ($null -ne $inspectionAttemptClock) { [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds() + ($HardTimeoutSeconds * 1000L) } else { 0L }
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
if ($Selector -ceq 'focused-provider-combined-cost') {
    if (-not $PSBoundParameters.ContainsKey('HardTimeoutSeconds')) {
        throw 'combined_requires_explicit_new_attempt_budget'
    }
    $combinedArguments = @{ RunId = $RunId; HardTimeoutSeconds = $HardTimeoutSeconds }
    if ($PSBoundParameters.ContainsKey('ValidationRoot')) {
        $combinedArguments.ValidationRoot = $ValidationRoot
    }
    & (Join-Path $PSScriptRoot 'Run-ProviderCombinedCost.ps1') @combinedArguments
    return
}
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
$stopwatch = if ($null -ne $inspectionAttemptClock) { $inspectionAttemptClock } else { [Diagnostics.Stopwatch]::StartNew() }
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
$workerInputEvidence = $null
$pairedEvidence = $null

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
    if ($Selector -ceq 'focused-yaml-event-boundary' -and -not [string]::IsNullOrWhiteSpace($YamlEventBoundaryBaseline)) {
        $baselineFile = [IO.Path]::GetFullPath($YamlEventBoundaryBaseline)
        if (-not (Test-ValidationPathDescendant -Path $baselineFile -Root $script:ProjectServiceRepositoryRoot)) { throw 'yaml_boundary_baseline_escape' }
        $null = Assert-ValidationNoReparsePath -Path $baselineFile
        if ((Get-Item -LiteralPath $baselineFile).Length -gt 2097152) { throw 'yaml_boundary_baseline_bound' }
        $state.HarnessEnvironment['RESDB_YAML_EVENT_BOUNDARY_BASELINE'] = $baselineFile
        $state.HarnessEnvironment['RESDB_YAML_EVENT_BOUNDARY_BASELINE_SHA256'] = (Get-FileHash -LiteralPath $baselineFile -Algorithm SHA256).Hash.ToLowerInvariant()
    }
    if (($Selector -in @('focused-inspection-cost-attribution',
        'focused-hash-validation-publisher-attribution',
        'focused-summary-critical-path-reassessment', 'focused-summary-degradation-projection', 'focused-direct-candidate-summary', 'focused-yaml-event-paths', 'focused-yaml-parser-modes', 'focused-yaml-event-boundary', 'focused-compact-parser-poc', 'focused-yaml-resource-profiles', 'focused-animation-subtree-policy', 'focused-animation-sample-diagnostic', 'focused-yaml-parser-cost'))) {
        $state.HarnessEnvironment['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS'] = [string]$inspectionDeadline
        $state.ProductionEnvironment['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS'] = [string]$inspectionDeadline
        $sdkLedger = Join-Path $state.Context.EvidenceRoot 'sdk-command-ledger.jsonl'
        $state.HarnessEnvironment['RESDB_TEMPORARY_STATE_SDK_LEDGER'] = $sdkLedger
        $state.ProductionEnvironment['RESDB_TEMPORARY_STATE_SDK_LEDGER'] = $sdkLedger
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'source-inputs.json') -Value ([pscustomobject]@{
            source_snapshot_sha256 = $sourceDigest; locks = $lockDigests; files = @(Get-ProjectServiceValidationSourcePaths | ForEach-Object {
                [pscustomobject]@{ path = $_; sha256 = (Get-FileHash -LiteralPath (Join-Path $script:ProjectServiceRepositoryRoot $_) -Algorithm SHA256).Hash.ToLowerInvariant() }
            })
        }) -MaximumBytes 2097152
    }
    if ($Selector -ceq 'focused-validation-frame-reuse') {
        $phase = [Environment]::GetEnvironmentVariable('RESDB_FRAME_REUSE_PHASE', 'Process')
        if ($phase -notin @('CollectBaseline', 'Accept', 'Repair')) { throw 'frame_reuse_explicit_phase' }
        $state.HarnessEnvironment['RESDB_FRAME_REUSE_PHASE'] = $phase
        $state.HarnessEnvironment['RESDB_FRAME_REUSE_EVIDENCE'] = $state.Context.EvidenceRoot
        $state.HarnessEnvironment['RESDB_FRAME_REUSE_HELPER'] = Join-Path $script:ProjectServiceToolRoot 'src/UnityResDB.ProjectService.Poc/ValidationFrameReuseScreening.cs'
        $state.HarnessEnvironment['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS'] = [string]([DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds() + ($HardTimeoutSeconds * 1000L) - 10000)
        if ($phase -ceq 'Accept') {
            $baseline = Join-Path (Split-Path -Parent $state.Context.EvidenceRoot) 'task168-baseline-b/validation-frame-reuse.json'
            $null = Assert-ValidationNoReparsePath -Path $baseline
            $receipt = Get-Content -Raw -LiteralPath (Join-Path (Split-Path -Parent $baseline) 'result.json') | ConvertFrom-Json
            if ($receipt.status -cne 'success') { throw 'frame_reuse_baseline_receipt' }
            $state.HarnessEnvironment['RESDB_FRAME_REUSE_BASELINE'] = $baseline
        }
    }
    if ($Selector -ceq 'focused-provider-container-reuse') {
        if ([string]::IsNullOrWhiteSpace($ProviderContainerReusePhase)) { throw 'container_reuse_explicit_phase_required' }
        $deadline = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds() + ($HardTimeoutSeconds * 1000L) - 10000
        $state.HarnessEnvironment['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS'] = [string]$deadline
        $state.ProductionEnvironment['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS'] = [string]$deadline
        $state.HarnessEnvironment['RESDB_CONTAINER_REUSE_PHASE'] = $ProviderContainerReusePhase
        $temporaryHelperPath = Join-Path $script:ProjectServiceToolRoot 'src/UnityResDB.ProjectService.Poc/ProviderContainerReuseContractTests.cs'
        $state.HarnessEnvironment['RESDB_CONTAINER_REUSE_HARNESS_SHA256'] = (Get-FileHash -LiteralPath $temporaryHelperPath -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($ProviderContainerReusePhase -ceq 'Accept') {
            $baseline = Join-Path (Split-Path -Parent $state.Context.EvidenceRoot) 'task118-a2-baseline-001/provider-container-reuse.json'
            $null = Assert-ValidationNoReparsePath -Path $baseline
            $baselineReceipt = Get-Content -Raw -LiteralPath (Join-Path (Split-Path -Parent $baseline) 'result.json') | ConvertFrom-Json
            if ($baselineReceipt.status -cne 'success') { throw 'container_reuse_baseline_receipt' }
            $state.HarnessEnvironment['RESDB_CONTAINER_REUSE_BASELINE'] = $baseline
        }
    }
    if ($Selector -ceq 'focused-provider-temporary-state') {
        if ([string]::IsNullOrWhiteSpace($ProviderTemporaryStatePhase)) { throw 'temporary_state_explicit_phase_required' }
        $deadline = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds() + ($HardTimeoutSeconds * 1000L) - 10000
        $state.HarnessEnvironment['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS'] = [string]$deadline
        $state.ProductionEnvironment['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS'] = [string]$deadline
        $state.HarnessEnvironment['RESDB_TEMPORARY_STATE_PHASE'] = $ProviderTemporaryStatePhase
        $temporaryHelperPath = Join-Path $script:ProjectServiceToolRoot 'src/UnityResDB.ProjectService.Poc/ProviderTemporaryStateContractTests.cs'
        $state.HarnessEnvironment['RESDB_TEMPORARY_STATE_HARNESS_SHA256'] = (Get-FileHash -LiteralPath $temporaryHelperPath -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($ProviderTemporaryStatePhase -ceq 'Accept') {
            $baseline = Join-Path (Split-Path -Parent $state.Context.EvidenceRoot) 'task117-baseline/provider-temporary-state.json'
            $null = Assert-ValidationNoReparsePath -Path $baseline
            $baselineReceipt = Get-Content -Raw -LiteralPath (Join-Path (Split-Path -Parent $baseline) 'result.json') | ConvertFrom-Json
            if ($baselineReceipt.status -cne 'success') { throw 'temporary_state_baseline_receipt' }
            $state.HarnessEnvironment['RESDB_TEMPORARY_STATE_BASELINE'] = $baseline
        }
    }
    if ($Selector -ceq 'focused-provider-fact-sizing') {
        $deadline = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds() +
            [long](($HardTimeoutSeconds - $stopwatch.Elapsed.TotalSeconds) * 1000)
        $state.HarnessEnvironment['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS'] = [string]$deadline
        $state.ProductionEnvironment['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS'] = [string]$deadline
        $state.HarnessEnvironment['RESDB_FACT_SIZING_PHASE'] = $ProviderFactSizingPhase
        $helperPath = Join-Path $script:ProjectServiceRepositoryRoot 'Packages/com.rice.unity-resdb/Tools~/unity-yaml-provider-poc/src/UnityResDB.UnityYamlProvider.Poc/ProviderFactByteCounter.cs'
        $state.HarnessEnvironment['RESDB_FACT_SIZING_HELPER_SHA256'] = (Get-FileHash -LiteralPath $helperPath -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($ProviderFactSizingPhase -ceq 'Accept') {
            $evaluationPath = [Environment]::GetEnvironmentVariable('RESDB_FACT_SIZING_EVALUATION', 'Process')
            $evaluationRoot = Join-Path (Split-Path -Parent $state.Context.EvidenceRoot) 'task116-evaluate'
            if (-not (Test-ValidationPathDescendant -Path $evaluationPath -Root $evaluationRoot)) { throw 'fact_sizing_evaluation_ownership' }
            $null = Assert-ValidationNoReparsePath -Path $evaluationPath
            $state.HarnessEnvironment['RESDB_FACT_SIZING_EVALUATION'] = $evaluationPath
        }
    }
    if ($Selector -ceq 'focused-provider-cost-ownership') {
        $deadline = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds() +
            [long](($HardTimeoutSeconds - $stopwatch.Elapsed.TotalSeconds) * 1000)
        $state.HarnessEnvironment['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS'] = [string]$deadline
        $state.ProductionEnvironment['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS'] = [string]$deadline
    }
    if ($Selector -ceq 'focused-provider-cost-attribution') {
        $costEvidence = Join-Path $state.Context.EvidenceRoot 'provider-cost'
        $null = New-Item -ItemType Directory -Path $costEvidence -ErrorAction Stop
        $deadline = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds() +
            [long](($HardTimeoutSeconds - $stopwatch.Elapsed.TotalSeconds) * 1000)
        $state.HarnessEnvironment['RESDB_COST_EVIDENCE_ROOT'] = $costEvidence
        $state.HarnessEnvironment['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS'] = [string]$deadline
        $state.ProductionEnvironment['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS'] = [string]$deadline
        foreach ($name in @('RESDB_COST_COLLECTOR','RESDB_COST_READER','RESDB_COST_CAPABILITY')) {
            $path = [Environment]::GetEnvironmentVariable($name, 'Process')
            $taskRoot = Join-Path $script:ProjectServiceRepositoryRoot '.codex-artifacts/task115-development'
            if (-not (Test-ValidationPathDescendant -Path $path -Root $taskRoot) -or
                -not (Test-Path -LiteralPath $path -PathType Leaf)) { throw 'cost_tool_path_ownership' }
            $null = Assert-ValidationNoReparsePath -Path $path
            $state.HarnessEnvironment[$name] = $path
        }
        $state.HarnessEnvironment['RESDB_COST_CAPABILITY_SHA256'] =
            (Get-FileHash -LiteralPath $state.HarnessEnvironment['RESDB_COST_CAPABILITY'] -Algorithm SHA256).Hash.ToLowerInvariant()
    }
    if ($Selector -ceq 'focused-provider-scaling-diagnostic') {
        $scalingEvidence = Join-Path $state.Context.EvidenceRoot 'provider-scaling'
        $null = New-Item -ItemType Directory -Path $scalingEvidence -ErrorAction Stop
        $deadline = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds() +
            [long](($HardTimeoutSeconds - $stopwatch.Elapsed.TotalSeconds) * 1000)
        $state.HarnessEnvironment['RESDB_PROVIDER_SCALING_EVIDENCE_ROOT'] = $scalingEvidence
        $state.HarnessEnvironment['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS'] = [string]$deadline
        $state.ProductionEnvironment['RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS'] = [string]$deadline
        if ($env:RESDB_PROVIDER_SCALING_DEVELOPMENT -eq 'wiring') {
            $state.HarnessEnvironment['RESDB_PROVIDER_SCALING_DEVELOPMENT'] = 'wiring'
        }
    }
    if ($Selector -ceq 'focused-preparation-attribution') {
        $state.HarnessEnvironment['RESDB_PREPARATION_ATTRIBUTION_OPERATION'] = $PreparationAttributionOperation
        if ($PreparationAttributionOperation -ceq 'Accept') {
            $baselineRoot = Join-Path (Split-Path -Parent $state.Context.EvidenceRoot) 'task111-baseline'
            $baselinePath = Join-Path $baselineRoot 'preparation-attribution-primary.json'
            $null = Assert-ValidationNoReparsePath -Path $baselineRoot
            $baselineReceipt = Get-Content -Raw -LiteralPath (Join-Path $baselineRoot 'result.json') | ConvertFrom-Json
            if ($baselineReceipt.status -cne 'success' -or $baselineReceipt.cleanup_outcome -cne 'removed') { throw 'preparation_attribution_baseline_receipt' }
            $state.HarnessEnvironment['RESDB_PREPARATION_ATTRIBUTION_BASELINE_PATH'] = $baselinePath
            $state.HarnessEnvironment['RESDB_PREPARATION_ATTRIBUTION_BASELINE_SHA256'] = (Get-FileHash -LiteralPath $baselinePath -Algorithm SHA256).Hash.ToLowerInvariant()
        }
        $definition = @(Get-ProjectServiceValidationSourcePaths | ForEach-Object {
            [pscustomobject]@{ path = $_; sha256 = (Get-FileHash -LiteralPath (Join-Path $script:ProjectServiceRepositoryRoot $_) -Algorithm SHA256).Hash.ToLowerInvariant() }
        })
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'source-inputs.json') -Value ([pscustomobject]@{
            source_snapshot_sha256 = $sourceDigest; files = $definition; locks = $lockDigests
        }) -MaximumBytes 2097152
    }
    if ($Selector -in @('focused-ordinary-route-concurrency', 'focused-provider-scaling-diagnostic', 'focused-provider-cost-attribution', 'focused-provider-cost-ownership', 'focused-provider-fact-sizing', 'focused-provider-temporary-state', 'focused-validation-frame-reuse', 'focused-provider-container-reuse')) {
        $definition = @(Get-ProjectServiceValidationSourcePaths | ForEach-Object {
            [pscustomobject]@{ path = $_; sha256 = (Get-FileHash -LiteralPath (Join-Path $script:ProjectServiceRepositoryRoot $_) -Algorithm SHA256).Hash.ToLowerInvariant() }
        })
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'source-inputs.json') -Value ([pscustomobject]@{
            source_snapshot_sha256 = $sourceDigest; files = $definition; locks = $lockDigests
        }) -MaximumBytes 2097152
    }
    if ($Selector -ceq 'focused-parse-preparation-cost') {
        $state.HarnessEnvironment['RESDB_PARSE_PREPARATION_OPERATION'] = $ParsePreparationOperation
        if ($ParsePreparationOperation -ceq 'Accept') {
            $baselineRoot = Join-Path (Split-Path -Parent $state.Context.EvidenceRoot) 'task109-baseline'
            $baselinePath = Join-Path $baselineRoot 'parse-preparation-cost-primary.json'
            $null = Assert-ValidationNoReparsePath -Path $baselineRoot
            $baselineReceipt = Get-Content -Raw -LiteralPath (Join-Path $baselineRoot 'result.json') | ConvertFrom-Json
            if ($baselineReceipt.status -cne 'success' -or $baselineReceipt.cleanup_outcome -cne 'removed') { throw 'parse_preparation_baseline_receipt' }
            $state.HarnessEnvironment['RESDB_PARSE_PREPARATION_BASELINE_PATH'] = $baselinePath
            $state.HarnessEnvironment['RESDB_PARSE_PREPARATION_BASELINE_SHA256'] = (Get-FileHash -LiteralPath $baselinePath -Algorithm SHA256).Hash.ToLowerInvariant()
        }
        $definition = @(Get-ProjectServiceValidationSourcePaths | ForEach-Object {
            [pscustomobject]@{ path = $_; sha256 = (Get-FileHash -LiteralPath (Join-Path $script:ProjectServiceRepositoryRoot $_) -Algorithm SHA256).Hash.ToLowerInvariant() }
        })
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'source-inputs.json') -Value ([pscustomobject]@{
            source_snapshot_sha256 = $sourceDigest; files = $definition; locks = $lockDigests
        }) -MaximumBytes 2097152
    }
    if ($Selector -in @('focused-paired-path-observation-ab', 'focused-worker-input-preparation-attribution', 'focused-inplace-result-storage', 'focused-preparation-parser-overlap', 'focused-source-identity-parser-mode', 'focused-manifest-preparation-concurrency', 'focused-startup-prefix-diagnostics', 'focused-inspection-cost-attribution',
        'focused-hash-validation-publisher-attribution',
        'focused-summary-critical-path-reassessment',
        'focused-summary-degradation-projection', 'focused-direct-candidate-summary', 'focused-worker-memory-policy', 'focused-yaml-fact-lifecycle', 'focused-yaml-fact-v4-repair', 'focused-yaml-event-paths', 'focused-yaml-parser-modes', 'focused-yaml-event-boundary', 'focused-compact-parser-poc', 'focused-yaml-resource-profiles', 'focused-animation-subtree-policy', 'focused-animation-sample-diagnostic', 'focused-yaml-parser-cost', 'focused-preparation-writer', 'focused-preparation-writer-matrix', 'focused-parse-preparation-cost', 'focused-preparation-attribution', 'focused-ordinary-route-concurrency', 'focused-provider-scaling-diagnostic', 'focused-provider-cost-attribution', 'focused-provider-cost-ownership', 'focused-provider-fact-sizing', 'focused-provider-temporary-state', 'focused-validation-frame-reuse', 'focused-provider-container-reuse')) {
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
            'focused-startup-prefix-diagnostics',
            'focused-inspection-cost-attribution',
        'focused-hash-validation-publisher-attribution',
        'focused-summary-critical-path-reassessment',
        'focused-summary-degradation-projection', 'focused-direct-candidate-summary',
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
            'focused-manifest-observation-reuse',
        'focused-paired-path-observation-ab', 'focused-worker-input-preparation-attribution', 'focused-inplace-result-storage', 'focused-preparation-parser-overlap', 'focused-source-identity-parser-mode', 'focused-manifest-preparation-concurrency',
            'focused-yaml-fact-lifecycle',
            'focused-yaml-event-paths', 'focused-yaml-parser-modes', 'focused-yaml-event-boundary', 'focused-compact-parser-poc', 'focused-yaml-resource-profiles', 'focused-animation-subtree-policy', 'focused-animation-sample-diagnostic', 'focused-yaml-parser-cost',
            'focused-preparation-writer',
            'focused-preparation-writer-matrix',
            'focused-parse-preparation-cost',
        'focused-preparation-attribution', 'focused-ordinary-route-concurrency', 'focused-provider-scaling-diagnostic', 'focused-provider-cost-attribution', 'focused-provider-cost-ownership', 'focused-provider-fact-sizing', 'focused-provider-temporary-state', 'focused-validation-frame-reuse', 'focused-provider-container-reuse',
            'focused-yaml-fact-v4-repair',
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
    if ($Selector -in @('focused-paired-path-observation-ab', 'focused-worker-input-preparation-attribution', 'focused-inplace-result-storage', 'focused-preparation-parser-overlap', 'focused-source-identity-parser-mode', 'focused-yaml-event-boundary', 'focused-inspection-cost-attribution',
        'focused-hash-validation-publisher-attribution',
        'focused-summary-critical-path-reassessment',
        'focused-summary-degradation-projection', 'focused-direct-candidate-summary', 'focused-candidate-write-cost', 'focused-yaml-fact-lifecycle', 'focused-yaml-event-paths', 'focused-yaml-parser-modes', 'focused-yaml-event-boundary', 'focused-compact-parser-poc', 'focused-yaml-resource-profiles', 'focused-animation-subtree-policy', 'focused-animation-sample-diagnostic', 'focused-yaml-parser-cost', 'focused-preparation-writer', 'focused-preparation-writer-matrix', 'focused-parse-preparation-cost', 'focused-preparation-attribution', 'focused-ordinary-route-concurrency', 'focused-provider-scaling-diagnostic', 'focused-provider-cost-attribution', 'focused-provider-cost-ownership', 'focused-provider-fact-sizing', 'focused-provider-temporary-state', 'focused-validation-frame-reuse', 'focused-provider-container-reuse')) {
        $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] =
            (Get-FileHash -LiteralPath $assembly -Algorithm SHA256).Hash.ToLowerInvariant()
        $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] =
            (Get-FileHash -LiteralPath $productionSidecarPath -Algorithm SHA256).Hash.ToLowerInvariant()
    }
    if ($Selector -in @('focused-paired-path-observation-ab', 'focused-worker-input-preparation-attribution', 'focused-inplace-result-storage', 'focused-preparation-parser-overlap', 'focused-source-identity-parser-mode', 'focused-yaml-event-boundary', 'focused-inspection-cost-attribution',
        'focused-hash-validation-publisher-attribution',
        'focused-summary-critical-path-reassessment',
        'focused-summary-degradation-projection', 'focused-direct-candidate-summary', 'focused-parse-preparation-cost', 'focused-preparation-attribution', 'focused-ordinary-route-concurrency', 'focused-provider-scaling-diagnostic', 'focused-provider-cost-attribution', 'focused-provider-cost-ownership', 'focused-provider-fact-sizing', 'focused-provider-temporary-state', 'focused-validation-frame-reuse', 'focused-provider-container-reuse')) {
        $builds = [ordered]@{}
        foreach ($graph in @('Harness', 'Production')) {
            $graphRoot = if ($graph -ceq 'Harness') { $state.Layout.HarnessGraphRoot } else { $state.Layout.ProductionGraphRoot }
            $files = @(Get-ChildItem -LiteralPath $graphRoot -Recurse -File | Where-Object {
                $_.FullName.Contains('\bin\') -and $_.Extension -in @('.dll', '.exe', '.json')
            } | Sort-Object FullName | ForEach-Object {
                [pscustomobject]@{ path = [IO.Path]::GetRelativePath($graphRoot, $_.FullName).Replace('\', '/'); sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant() }
            })
            $canonical = ($files | ForEach-Object { $_.path + "`0" + $_.sha256 }) -join "`n"
            $graphDigest = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($canonical))).ToLowerInvariant()
            $builds[$graph] = [pscustomobject]@{ sha256 = $graphDigest; files = $files; configuration = 'Release'; runtime = 'win-x64'; no_restore = $true; no_incremental = $true; build_references = $true; max_cpu_count = 1 }
            $state.HarnessEnvironment['RESDB_PARSE_PREPARATION_' + $graph.ToUpperInvariant() + '_GRAPH_SHA256'] = $graphDigest
        }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'build-outputs.json') -Value $builds -MaximumBytes 2097152
    }
    if ($Selector -ceq 'focused-yaml-parser-cost') {
        . (Join-Path $PSScriptRoot 'YamlParserCost.Common.ps1')
        Build-YamlParserCostReader -State $state
    }
    if ($Selector -in @('focused-animation-sample-diagnostic', 'focused-yaml-parser-cost')) {
        $archiveRoot = Join-Path $state.Context.EvidenceRoot 'frozen-build'
        $null = New-Item -ItemType Directory -Path $archiveRoot
        Copy-Item -Path (Join-Path (Split-Path -Parent $assembly) '*') -Destination $archiveRoot -Recurse
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'real-launch-environment.json') -Value $state.HarnessEnvironment -MaximumBytes 131072
        $codeFiles = @(Get-ChildItem -LiteralPath $archiveRoot -File -Recurse | Sort-Object FullName | ForEach-Object {
            [pscustomobject]@{ path = [IO.Path]::GetRelativePath($archiveRoot, $_.FullName); sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant() }
        })
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'frozen-build-manifest.json') -Value $codeFiles -MaximumBytes 1048576
    }
    if ($Selector -ceq 'focused-validation-frame-reuse') {
        $archiveRoot = Join-Path $state.Context.EvidenceRoot 'frozen-build'
        $null = New-Item -ItemType Directory -Path $archiveRoot
        foreach ($graph in @('Harness', 'Production')) {
            $graphRoot = if ($graph -ceq 'Harness') { $state.Layout.HarnessGraphRoot } else { $state.Layout.ProductionGraphRoot }
            foreach ($file in @(Get-ChildItem -LiteralPath $graphRoot -Recurse -File | Where-Object { $_.FullName.Contains('\bin\') })) {
                $target = Join-Path $archiveRoot ($graph + '/' + [IO.Path]::GetRelativePath($graphRoot, $file.FullName))
                $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
                Copy-Item -LiteralPath $file.FullName -Destination $target
            }
        }
    }
    if ($Selector -ceq 'focused-provider-container-reuse') {
        $archiveRoot = Join-Path $script:ProjectServiceRepositoryRoot ('.codex-artifacts/task118-attempt2/' + $RunId + '/builds')
        if (Test-Path -LiteralPath $archiveRoot) { throw 'container_reuse_build_archive_exists' }
        foreach ($graph in @('Harness', 'Production')) {
            $graphRoot = if ($graph -ceq 'Harness') { $state.Layout.HarnessGraphRoot } else { $state.Layout.ProductionGraphRoot }
            foreach ($file in @(Get-ChildItem -LiteralPath $graphRoot -Recurse -File | Where-Object { $_.FullName.Contains('\bin\') })) {
                $relative = [IO.Path]::GetRelativePath($graphRoot, $file.FullName)
                $target = Join-Path $archiveRoot ($graph + '/' + $relative)
                $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
                Copy-Item -LiteralPath $file.FullName -Destination $target
            }
        }
    }
    if ($Selector -ceq 'focused-provider-temporary-state') {
        $archiveRoot = Join-Path $script:ProjectServiceRepositoryRoot ('.codex-artifacts/task117-development/' + $ProviderTemporaryStatePhase + '/builds')
        if (Test-Path -LiteralPath $archiveRoot) { throw 'temporary_state_build_archive_exists' }
        foreach ($graph in @('Harness', 'Production')) {
            $graphRoot = if ($graph -ceq 'Harness') { $state.Layout.HarnessGraphRoot } else { $state.Layout.ProductionGraphRoot }
            foreach ($file in @(Get-ChildItem -LiteralPath $graphRoot -Recurse -File | Where-Object { $_.FullName.Contains('\bin\') })) {
                $relative = [IO.Path]::GetRelativePath($graphRoot, $file.FullName)
                $target = Join-Path $archiveRoot ($graph + '/' + $relative)
                $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
                Copy-Item -LiteralPath $file.FullName -Destination $target
            }
        }
    }
    if ($Selector -ceq 'focused-provider-fact-sizing') {
        $candidateAssembly = Join-Path $state.Layout.HarnessUnityYamlProviderArtifactsRoot 'bin/UnityResDB.UnityYamlProvider.Poc/Release/net10.0/UnityResDB.UnityYamlProvider.Poc.dll'
        $state.HarnessEnvironment['RESDB_FACT_SIZING_PROVIDER_SHA256'] = (Get-FileHash -LiteralPath $candidateAssembly -Algorithm SHA256).Hash.ToLowerInvariant()
        Copy-Item -LiteralPath $candidateAssembly -Destination (Join-Path $state.Context.EvidenceRoot 'candidate-provider.dll')
        Copy-Item -LiteralPath $helperPath -Destination (Join-Path $state.Context.EvidenceRoot 'candidate-helper.cs')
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

    if ($Selector -ceq 'focused-inplace-result-storage') {
        $inplaceEvidence = Join-Path $state.Context.EvidenceRoot 'inplace'
        $null = New-Item -ItemType Directory -Path $inplaceEvidence -ErrorAction Stop
        $null = Assert-ValidationNoReparsePath -Path $inplaceEvidence
        $state.HarnessEnvironment['RESDB_INPLACE_EVIDENCE'] = $inplaceEvidence
        $state.HarnessEnvironment['RESDB_INPLACE_WORK'] = $state.Context.WorkRoot
        $definition = @(Get-ProjectServiceValidationSourcePaths | ForEach-Object {
            [pscustomobject]@{ path = $_; sha256 = (Get-FileHash -LiteralPath (Join-Path $script:ProjectServiceRepositoryRoot $_) -Algorithm SHA256).Hash.ToLowerInvariant() }
        })
        Write-ValidationAtomicJson -Path (Join-Path $inplaceEvidence 'source-inputs.json') -Value ([pscustomobject]@{
            source_snapshot_sha256 = $sourceDigest; files = $definition; locks = $lockDigests
        }) -MaximumBytes 2097152
    }
    if ($Selector -ceq 'focused-source-identity-parser-mode') {
        $indexEvidence = Join-Path $state.Context.EvidenceRoot 'source-identity-parser-mode'
        $null = New-Item -ItemType Directory -Path $indexEvidence -ErrorAction Stop
        $null = Assert-ValidationNoReparsePath -Path $indexEvidence
        $state.HarnessEnvironment['RESDB_SOURCE_IDENTITY_INDEX_EVIDENCE'] = $indexEvidence
        $definition = @(Get-ProjectServiceValidationSourcePaths | ForEach-Object {
            [pscustomobject]@{ path = $_; sha256 = (Get-FileHash -LiteralPath (Join-Path $script:ProjectServiceRepositoryRoot $_) -Algorithm SHA256).Hash.ToLowerInvariant() }
        })
        Write-ValidationAtomicJson -Path (Join-Path $indexEvidence 'source-inputs.json') -Value ([pscustomobject]@{
            source_snapshot_sha256 = $sourceDigest; files = $definition; locks = $lockDigests
        }) -MaximumBytes 2097152
    }
    if ($Selector -ceq 'focused-preparation-parser-overlap') {
        $overlapEvidence = Join-Path $state.Context.EvidenceRoot 'overlap'
        $null = New-Item -ItemType Directory -Path $overlapEvidence -ErrorAction Stop
        $null = Assert-ValidationNoReparsePath -Path $overlapEvidence
        $state.HarnessEnvironment['RESDB_OVERLAP_EVIDENCE'] = $overlapEvidence
        $state.HarnessEnvironment['RESDB_OVERLAP_WORK'] = $state.Context.WorkRoot
        $definition = @(Get-ProjectServiceValidationSourcePaths | ForEach-Object {
            [pscustomobject]@{ path = $_; sha256 = (Get-FileHash -LiteralPath (Join-Path $script:ProjectServiceRepositoryRoot $_) -Algorithm SHA256).Hash.ToLowerInvariant() }
        })
        Write-ValidationAtomicJson -Path (Join-Path $overlapEvidence 'source-inputs.json') -Value ([pscustomobject]@{
            source_snapshot_sha256 = $sourceDigest; files = $definition; locks = $lockDigests
        }) -MaximumBytes 2097152
    }
    if ($Selector -ceq 'focused-paired-path-observation-ab') {
        $pairedEvidence = Join-Path $state.Context.EvidenceRoot 'paired-path-observation'
        $null = New-Item -ItemType Directory -Path $pairedEvidence -ErrorAction Stop
        $null = Assert-ValidationNoReparsePath -Path $pairedEvidence
        $state.HarnessEnvironment['RESDB_PAIRED_PATH_EVIDENCE'] = $pairedEvidence
        $definition = @(Get-ProjectServiceValidationSourcePaths | ForEach-Object {
            [pscustomobject]@{ path = $_; sha256 = (Get-FileHash -LiteralPath (Join-Path $script:ProjectServiceRepositoryRoot $_) -Algorithm SHA256).Hash.ToLowerInvariant() }
        })
        Write-ValidationAtomicJson -Path (Join-Path $pairedEvidence 'source-inputs.json') -Value ([pscustomobject]@{ source_snapshot_sha256=$sourceDigest; files=$definition; locks=$lockDigests }) -MaximumBytes 2097152
    }
    if ($Selector -ceq 'focused-paired-path-observation-ab') {
        $state.HarnessEnvironment['RESDB_PAIRED_PATH_REMAINING_MS'] = [string][Math]::Max(1L, ($HardTimeoutSeconds * 1000L) - $stopwatch.ElapsedMilliseconds)
    }
    if ($Selector -ceq 'focused-worker-input-preparation-attribution') {
        $workerInputEvidence = Join-Path $state.Context.EvidenceRoot 'worker-input-preparation'
        $null = New-Item -ItemType Directory -Path $workerInputEvidence -ErrorAction Stop
        $null = Assert-ValidationNoReparsePath -Path $workerInputEvidence
        $state.HarnessEnvironment['RESDB_WORKER_INPUT_PREPARATION_EVIDENCE'] = $workerInputEvidence
        $state.HarnessEnvironment['RESDB_WORKER_INPUT_PREPARATION_REMAINING_MS'] = [string][Math]::Max(1L, ($HardTimeoutSeconds * 1000L) - $stopwatch.ElapsedMilliseconds)
        $definition = @(Get-ProjectServiceValidationSourcePaths | ForEach-Object {
            [pscustomobject]@{ path = $_; sha256 = (Get-FileHash -LiteralPath (Join-Path $script:ProjectServiceRepositoryRoot $_) -Algorithm SHA256).Hash.ToLowerInvariant() }
        })
        Write-ValidationAtomicJson -Path (Join-Path $workerInputEvidence 'source-inputs.json') -Value ([pscustomobject]@{
            source_snapshot_sha256 = $sourceDigest; files = $definition; locks = $lockDigests
        }) -MaximumBytes 2097152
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
            $previousValue = if ($null -eq $previousEnvironment[$name]) {
                [System.Management.Automation.Language.NullString]::Value
            } else { $previousEnvironment[$name] }
            [Environment]::SetEnvironmentVariable(
                $name,
                $previousValue,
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
    if ($Selector -ceq 'focused-preparation-parser-overlap') {
        $artifactPath = Join-Path $overlapEvidence 'comparison.json'
        $null = Assert-ValidationNoReparsePath -Path $artifactPath
        if ((Get-Item -LiteralPath $artifactPath).Length -gt 1048576) { throw 'overlap_artifact_cap' }
        $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 30
        if ($artifact.schema -cne 'unity-resdb-preparation-parser-overlap-v1' -or
            $artifact.status -cne 'complete' -or $artifact.functional_verdict -cne 'PASS' -or
            $artifact.source_snapshot -cne $sourceDigest -or
            $artifact.harness_hash -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $artifact.production_hash -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
            @($artifact.cells).Count -ne 6 -or -not $artifact.all_caller_outputs_closed -or
            -not $artifact.input_tree_removed -or -not $artifact.no_active_publication -or
            $artifact.comparison_elapsed_seconds -ge 600) { throw 'overlap_artifact_binding_or_completion' }
    }
    if ($Selector -ceq 'focused-inplace-result-storage') {
        $artifactPath = Join-Path $inplaceEvidence 'comparison.json'
        $null = Assert-ValidationNoReparsePath -Path $artifactPath
        if ((Get-Item -LiteralPath $artifactPath).Length -gt 2097152) { throw 'inplace_artifact_cap' }
        $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 40
        if ($artifact.schema -cne 'unity-resdb-inplace-result-storage-v1' -or
            $artifact.status -cne 'complete' -or $artifact.functional_verdict -cne 'PASS' -or
            $artifact.source_snapshot -cne $sourceDigest -or
            $artifact.harness_hash -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $artifact.production_hash -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
            @($artifact.cells).Count -ne 12 -or -not $artifact.all_caller_outputs_closed -or
            -not $artifact.all_cell_databases_removed -or -not $artifact.no_active_publication -or
            $artifact.comparison_elapsed_seconds -ge 600) { throw 'inplace_artifact_binding_or_completion' }
    }
    if ($Selector -ceq 'focused-source-identity-parser-mode') {
        $artifactPath = Join-Path $indexEvidence 'source-identity-parser-mode.json'
        $null = Assert-ValidationNoReparsePath -Path $artifactPath
        if ((Get-Item -LiteralPath $artifactPath).Length -gt 2097152) { throw 'source_identity_index_artifact_cap' }
        $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 40
        if ($artifact.schema -cne 'unity-resdb-source-identity-parser-mode-v1' -or
            $artifact.complete -ne $true -or $artifact.source_snapshot_sha256 -cne $sourceDigest -or
            $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
            $artifact.fixture_count -ne 5 -or $artifact.case_count -ne 33 -or
            $artifact.passed_case_count -ne 33) { throw 'source_identity_index_artifact_binding_or_completion' }
    }
    if ($Selector -ceq 'focused-worker-input-preparation-attribution') {
        $artifactPath = Join-Path $workerInputEvidence 'attribution.json'
        $recipePath = Join-Path $workerInputEvidence 'recipe.json'
        $mechanismPath = Join-Path $workerInputEvidence 'mechanisms.json'
        foreach ($path in @($artifactPath, $recipePath, $mechanismPath)) {
            $null = Assert-ValidationNoReparsePath -Path $path
            if ((Get-Item -LiteralPath $path).Length -gt 2097152) { throw 'task166_artifact_cap' }
        }
        $a = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 40
        $r = Get-Content -Raw -LiteralPath $recipePath -Encoding UTF8 | ConvertFrom-Json -Depth 40
        $m = Get-Content -Raw -LiteralPath $mechanismPath -Encoding UTF8 | ConvertFrom-Json -Depth 40
        $recipeHash = (Get-FileHash -LiteralPath $recipePath -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($a.schema -cne 'unity-resdb-worker-input-preparation-v1' -or -not $a.complete -or
            $a.run_id -cne $RunId -or $r.run_id -cne $RunId -or $m.run_id -cne $RunId -or
            $a.source_snapshot_sha256 -cne $sourceDigest -or $m.source_snapshot_sha256 -cne $sourceDigest -or
            $a.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $a.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
            $a.recipe_sha256 -cne $recipeHash -or $m.recipe_sha256 -cne $recipeHash -or
            $a.input_sha256 -cne $r.input_sha256 -or $m.input_sha256 -cne $r.input_sha256 -or
            @($r.files).Count -ne 864 -or @($m.results).Count -ne 5 -or @($m.results | Where-Object { -not $_.Passed }).Count -ne 0 -or
            $a.mechanism_count -ne 5 -or @($a.cells).Count -ne 18 -or @($a.observations).Count -ne 2592 -or
            $a.measured_attempts -ne 2592 -or $a.warmup_attempts -ne 864) { throw 'task166_artifact_binding_or_completion' }
        $expected = @('0:2:32','1:2:256','2:8:32','3:8:256','4:16:32','5:16:256')
        $seen = @{}
        foreach ($cell in $a.cells) {
            if ($cell.Group -lt 0 -or $cell.Group -gt 5 -or
                ($cell.Group.ToString() + ':' + $cell.Depth + ':' + $cell.Count) -cne $expected[$cell.Group] -or
                $cell.Repetition -lt 1 -or $cell.Repetition -gt 3) { throw 'task166_cell_identity' }
            $key = $cell.Group.ToString() + ':' + $cell.Repetition
            if ($seen.ContainsKey($key)) { throw 'task166_duplicate_cell' }
            $seen[$key] = $true
        }
        $closed = [Diagnostics.Stopwatch]::GetTimestamp()
        $closedSeconds = ($closed - $a.main_started_stopwatch_ticks) / [double][Diagnostics.Stopwatch]::Frequency
        if ($a.main_started_stopwatch_ticks -le 0 -or $closedSeconds -ge 600 -or $stopwatch.Elapsed.TotalSeconds -ge $HardTimeoutSeconds) { throw 'task166_closed_budget' }
        Write-ValidationAtomicJson -Path (Join-Path $workerInputEvidence 'caller-output-closure.json') -Value ([pscustomobject]@{
            run_id=$RunId; child_pid=$process.Id; child_exit_code=$process.ExitCode; child_has_exited=$process.HasExited
            closed_stopwatch_ticks=$closed; stopwatch_frequency=[Diagnostics.Stopwatch]::Frequency
            main_start_to_caller_closed_seconds=$closedSeconds; runner_seconds_at_closure=$stopwatch.Elapsed.TotalSeconds
            source_snapshot_sha256=$sourceDigest; recipe_sha256=$recipeHash
        }) -MaximumBytes 2097152
    }
    if ($Selector -ceq 'focused-paired-path-observation-ab') {
        $artifactPath = Join-Path $pairedEvidence 'comparison.json'
        $null = Assert-ValidationNoReparsePath -Path $artifactPath
        if ((Get-Item -LiteralPath $artifactPath).Length -gt 2097152) { throw 'paired_path_artifact_cap' }
        $a = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 40
        if ($a.schema -cne 'unity-resdb-paired-path-observation-v1' -or -not $a.complete -or
            $a.run_id -cne $RunId -or $a.source_snapshot_sha256 -cne $sourceDigest -or
            $a.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $a.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
            $a.measured_cells -ne 72 -or $a.warmup_cells -ne 24 -or $a.measured_attempts -ne 10368 -or
            $a.warmup_attempts -ne 3456 -or @($a.cells).Count -ne 72 -or $a.mechanism_count -ne 7 -or
            $a.main_started_stopwatch_ticks -le 0 -or $a.main_last_measurement_stopwatch_ticks -le $a.main_started_stopwatch_ticks) {
            throw 'paired_path_artifact_binding_or_completion'
        }
        Write-ValidationAtomicJson -Path (Join-Path $pairedEvidence 'caller-output-closure.json') -Value ([pscustomobject]@{
            run_id=$RunId; child_pid=$process.Id; child_exit_code=$process.ExitCode; child_has_exited=$process.HasExited
            source_snapshot_sha256=$sourceDigest; harness_build_sha256=$state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256']
            production_build_sha256=$state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']
        }) -MaximumBytes 2097152
    }
    $validationChildSucceeded = $true
    if ($Selector -ceq 'focused-validation-frame-reuse') {
        $artifactPath = Join-Path $state.Context.EvidenceRoot 'validation-frame-reuse.json'
        $null = Assert-ValidationNoReparsePath -Path $artifactPath
        $artifact = Get-Content -Raw -LiteralPath $artifactPath | ConvertFrom-Json -Depth 50
        if (-not $artifact.complete -or $artifact.phase -cne $state.HarnessEnvironment['RESDB_FRAME_REUSE_PHASE'] -or
            @($artifact.checks).Count -ne 11 -or
            $artifact.source -cne $sourceDigest -or
            $artifact.harness_build -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $artifact.production_build -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'frame_reuse_result_binding' }
        if ($artifact.phase -ceq 'Repair') {
            if (@($artifact.cells).Count -ne 0 -or $null -ne $artifact.comparison -or
                @($artifact.conformance).Count -ne 15 -or @($artifact.capacity_boundaries).Count -ne 2 -or
                @($artifact.adjacent).Count -ne 9 -or @($artifact.adjacent | Where-Object { -not $_.Passed }).Count -ne 0) { throw 'frame_reuse_repair_completeness' }
            $lowerBoundary = $artifact.capacity_boundaries[0]
            $upperBoundary = $artifact.capacity_boundaries[1]
            if ($lowerBoundary.DistinctKeys -ne 431 -or $lowerBoundary.Capacity -ne 431 -or
                $lowerBoundary.MaximumIdleKeyCapacity -ne 431 -or $lowerBoundary.MaximumDiscardedKeyCapacity -ne 0 -or
                $lowerBoundary.Discarded -ne 0 -or $lowerBoundary.Created -ne 3 -or $lowerBoundary.Reused -ne 2 -or
                $lowerBoundary.ClearedFrames -ne 5 -or -not $lowerBoundary.Cleared -or
                $upperBoundary.DistinctKeys -ne 432 -or $upperBoundary.Capacity -ne 919 -or
                $upperBoundary.MaximumIdleKeyCapacity -ne 3 -or $upperBoundary.MaximumDiscardedKeyCapacity -ne 919 -or
                $upperBoundary.Discarded -ne 1 -or $upperBoundary.Created -ne 4 -or $upperBoundary.Reused -ne 1 -or
                $upperBoundary.ClearedFrames -ne 5 -or -not $upperBoundary.Cleared) { throw 'frame_reuse_repair_boundary' }
            foreach ($boundary in @($lowerBoundary, $upperBoundary)) {
                $boundaryPath = Join-Path $state.Context.EvidenceRoot ('boundary-' + $boundary.DistinctKeys + '.yaml')
                $null = Assert-ValidationNoReparsePath -Path $boundaryPath
                if ((Get-FileHash -LiteralPath $boundaryPath -Algorithm SHA256).Hash.ToLowerInvariant() -cne $boundary.Utf8Sha256) { throw 'frame_reuse_repair_input_binding' }
            }
            $primaryPath = Join-Path $state.Context.EvidenceRoot 'repair-primary.json'
            $null = Assert-ValidationNoReparsePath -Path $primaryPath
            $primary = Get-Content -Raw -LiteralPath $primaryPath | ConvertFrom-Json -Depth 50
            if ($primary.status -cne 'primary_complete' -or $primary.phase -cne 'Repair' -or $primary.complete -or
                $null -ne $primary.adjacent -or $null -ne $primary.comparison -or @($primary.cells).Count -ne 0 -or
                @($primary.conformance).Count -ne 15 -or @($primary.checks).Count -ne 11 -or
                ($primary.capacity_boundaries | ConvertTo-Json -Depth 20 -Compress) -cne ($artifact.capacity_boundaries | ConvertTo-Json -Depth 20 -Compress) -or
                $primary.source -cne $artifact.source -or $primary.harness_build -cne $artifact.harness_build -or
                $primary.production_build -cne $artifact.production_build) { throw 'frame_reuse_repair_primary_binding' }
        } elseif (@($artifact.cells).Count -ne 12) { throw 'frame_reuse_result_binding' }
        if ($artifact.phase -ceq 'Accept' -and (@($artifact.adjacent).Count -ne 9 -or @($artifact.adjacent | Where-Object { -not $_.Passed }).Count -ne 0)) { throw 'frame_reuse_adjacent_count' }
    }
    if ($Selector -ceq 'focused-provider-container-reuse') {
        $artifactPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/provider-container-reuse.json')
        $null = Assert-ValidationNoReparsePath -Path $artifactPath
        $artifact = Get-Content -Raw -LiteralPath $artifactPath | ConvertFrom-Json -Depth 40
        if ($artifact.complete -ne $true -or $artifact.phase -cne $ProviderContainerReusePhase -or @($artifact.cells).Count -ne 12 -or
            $artifact.source_snapshot_sha256 -cne $sourceDigest -or
            $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'container_reuse_artifact_identity_or_completion' }
        if ($ProviderContainerReusePhase -ceq 'Accept' -and (@($artifact.checks).Count -ne 12 -or @($artifact.adjacent).Count -ne 9 -or @($artifact.adjacent | Where-Object { -not $_.Passed }).Count -ne 0)) { throw 'container_reuse_checks_incomplete' }
    }
    if ($Selector -ceq 'focused-provider-temporary-state') {
        $artifactPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/provider-temporary-state.json')
        $null = Assert-ValidationNoReparsePath -Path $artifactPath
        $artifact = Get-Content -Raw -LiteralPath $artifactPath | ConvertFrom-Json -Depth 40
        if ($artifact.complete -ne $true -or $artifact.phase -cne $ProviderTemporaryStatePhase -or @($artifact.cells).Count -ne 9 -or
            $artifact.source_snapshot_sha256 -cne $sourceDigest -or
            $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'temporary_state_artifact_identity_or_completion' }
        if ($ProviderTemporaryStatePhase -ceq 'Accept' -and (@($artifact.checks).Count -ne 10 -or @($artifact.adjacent).Count -ne 9 -or @($artifact.adjacent | Where-Object { -not $_.Passed }).Count -ne 0)) { throw 'temporary_state_checks_incomplete' }
    }
    if ($Selector -ceq 'focused-provider-fact-sizing') {
        $artifactPath = Join-Path $syntheticProject ('Library\ResDB\poc\project-service-v1\runs\' + $RunId + '\provider-fact-sizing.json')
        if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'fact_sizing_artifact_escape' }
        $null = Assert-ValidationNoReparsePath -Path $artifactPath
        if ((Get-Item -LiteralPath $artifactPath).Length -gt 2097152) { throw 'fact_sizing_artifact_bound' }
        $artifact = Get-Content -Raw -LiteralPath $artifactPath | ConvertFrom-Json -Depth 40
        if ($artifact.schema -cne 'provider-fact-sizing-v1' -or -not $artifact.complete -or $artifact.status -cne 'complete' -or
            $artifact.phase -cne $ProviderFactSizingPhase -or @($artifact.checks).Count -ne 5 -or @($artifact.adjacent.completed).Count -ne 10 -or
            $artifact.source_snapshot_sha256 -cne $sourceDigest -or
            $artifact.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
            $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
            $artifact.helper_source_sha256 -cne $state.HarnessEnvironment['RESDB_FACT_SIZING_HELPER_SHA256'] -or
            @($artifact.cells).Count -ne $(if ($ProviderFactSizingPhase -ceq 'Evaluate') {18} else {0})) { throw 'fact_sizing_artifact_identity_or_completion' }
    }
    if ($Selector -ceq 'focused-provider-cost-ownership') {
        $artifactPath = Join-Path $syntheticProject ('Library\ResDB\poc\project-service-v1\runs\' + $RunId + '\provider-cost-ownership.json')
        if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'cost_ownership_artifact_escape' }
        $null = Assert-ValidationNoReparsePath -Path $artifactPath
        if ((Get-Item -LiteralPath $artifactPath).Length -gt 1048576) { throw 'cost_ownership_artifact_bound' }
        $artifact = Get-Content -Raw -LiteralPath $artifactPath | ConvertFrom-Json -Depth 30
        if ($artifact.schema -cne 'provider-cost-ownership-v1' -or -not $artifact.complete -or
            $artifact.expected_count -ne 9 -or $artifact.passed_count -ne 9 -or
            @($artifact.results).Count -ne 9 -or @($artifact.results | Where-Object { -not $_.passed }).Count -ne 0 -or
            $artifact.source_snapshot_sha256 -cne $sourceDigest -or
            $artifact.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
            $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'cost_ownership_artifact_identity_or_completion' }
        Copy-Item -LiteralPath $artifactPath -Destination (Join-Path $state.Context.EvidenceRoot 'provider-cost-ownership.json')
    }
    if ($Selector -ceq 'focused-provider-cost-attribution') {
        $path = Join-Path $costEvidence 'comparison.json'
        if ((Get-Item -LiteralPath $path).Length -gt 33554432) { throw 'cost_comparison_bound' }
        $artifact = Get-Content -Raw -LiteralPath $path | ConvertFrom-Json -Depth 70
        if ($artifact.schema -cne 'provider-cost-attribution-v1' -or -not $artifact.complete -or
            $artifact.functional_verdict -cne 'PASS' -or @($artifact.observations).Count -ne 8 -or
            @($artifact.trace_analyses).Count -ne 2) { throw 'cost_artifact_completion' }
        foreach ($sample in $artifact.observations) {
            if ($sample.SourceSha256 -cne $sourceDigest -or
                $sample.HarnessSha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                $sample.ProductionSha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
                @($sample.Traversals).Count -ne 16 -or -not $sample.Joined) { throw 'cost_artifact_binding' }
        }
        foreach ($analysis in $artifact.trace_analyses) {
            if (-not $analysis.useful -or -not $analysis.events_lost_available) { throw 'cost_trace_analysis_completion' }
        }
    }
    if ($Selector -ceq 'focused-provider-scaling-diagnostic') {
        $artifact = Get-Content -Raw -LiteralPath (Join-Path $scalingEvidence 'comparison.json') | ConvertFrom-Json -Depth 60
        $development = $env:RESDB_PROVIDER_SCALING_DEVELOPMENT -eq 'wiring'
        if ($artifact.schema -cne 'provider-scaling-comparison-v1' -or
            $artifact.functional_verdict -cne 'PASS' -or
            [bool]$artifact.development_only -ne $development -or
            @($artifact.observations).Count -ne $(if ($development) { 2 } else { 12 })) {
            throw 'provider_scaling_artifact_completion'
        }
        foreach ($sample in $artifact.observations) {
            if ($sample.SourceSha256 -cne $sourceDigest -or
                $sample.HarnessSha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                $sample.ProductionSha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) {
                throw 'provider_scaling_artifact_binding'
            }
        }
    }
    if ($Selector -ceq 'focused-ordinary-route-concurrency') {
        $artifactPath = Join-Path $syntheticProject ('Library\ResDB\poc\project-service-v1\runs\' + $RunId + '\ordinary-route-concurrency.json')
        if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'ordinary_concurrency_artifact_escape' }
        $null = Assert-ValidationNoReparsePath -Path $artifactPath
        if ((Get-Item -LiteralPath $artifactPath).Length -gt 1048576) { throw 'ordinary_concurrency_artifact_bound' }
        $artifact = Get-Content -Raw -LiteralPath $artifactPath | ConvertFrom-Json -Depth 30
        if ($artifact.schema -cne 'unity-resdb-ordinary-route-concurrency-v1' -or -not $artifact.complete -or
            $artifact.source_snapshot_sha256 -cne $sourceDigest -or
            $artifact.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
            $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'ordinary_concurrency_artifact_identity' }
        foreach ($group in @(@('primary', 19), @('governor', 12), @('meta_coverage', 3), @('ordinary_single_stream', 9))) {
            $cases = @($artifact.groups.($group[0]))
            if ($cases.Count -ne $group[1] -or @($cases | Where-Object { -not $_.Passed }).Count -ne 0) { throw 'ordinary_concurrency_artifact_counts' }
        }
        if ($artifact.generatedPairs -gt 256 -or $artifact.generatedBytes -gt 16777216) { throw 'ordinary_concurrency_corpus_bound' }
        Copy-Item -LiteralPath $artifactPath -Destination (Join-Path $state.Context.EvidenceRoot 'ordinary-route-concurrency.json')
    }
    if ($Selector -ceq 'focused-yaml-fact-lifecycle') {
        $artifactPath = Join-Path $syntheticProject (
            'Library\ResDB\poc\project-service-v1\runs\' + $RunId + '\yaml-fact-lifecycle.json')
        if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) {
            throw 'yaml_fact_lifecycle_artifact_escape'
        }
        $null = Assert-ValidationNoReparsePath -Path $artifactPath
        if ((Get-Item -LiteralPath $artifactPath).Length -gt 65536) {
            throw 'yaml_fact_lifecycle_artifact_too_large'
        }
        $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 20
        if ($artifact.schema -cne 'unity-resdb-yaml-fact-lifecycle-v1' -or
            $artifact.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
            $artifact.source_snapshot_sha256 -cne $sourceDigest -or
            $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
            $artifact.expected_primary_count -ne 16 -or
            @($artifact.completed_primary_names).Count -ne 16 -or
            @($artifact.adjacent_names).Count -ne 9 -or
            $null -eq $artifact.allocation_evidence -or $null -eq $artifact.serialization_evidence) {
            throw 'yaml_fact_lifecycle_artifact_invalid'
        }
        $retainedArtifact = Join-Path $state.Context.EvidenceRoot 'yaml-fact-lifecycle.json'
        Write-ValidationAtomicJson -Path $retainedArtifact -Value $artifact
        $logTail += "`nyaml_fact_lifecycle_artifact=yaml-fact-lifecycle.json;sha256=" +
            (Get-FileHash -LiteralPath $retainedArtifact -Algorithm SHA256).Hash.ToLowerInvariant()
    }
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
    if ($Selector -ceq 'focused-yaml-event-boundary' -and $null -ne $process) {
        try {
            $artifactPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/yaml-event-boundary.json')
            if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'yaml_boundary_artifact_escape' }
            if (Test-Path -LiteralPath $artifactPath -PathType Leaf) {
                $null = Assert-ValidationNoReparsePath -Path $artifactPath
                if ((Get-Item -LiteralPath $artifactPath).Length -gt 2097152) { throw 'yaml_boundary_artifact_bound' }
                $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 30
                Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'yaml-event-boundary.json') -Value $artifact -MaximumBytes 2097152
                if ($artifact.schema -cne 'unity-resdb-yaml-event-boundary-v1' -or
                    $artifact.source_snapshot_sha256 -cne $sourceDigest -or
                    $artifact.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
                    $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                    $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'yaml_boundary_artifact_identity' }
                if ($validationChildSucceeded -and ($artifact.status -cne 'PASS' -or
                    $artifact.completed_count -ne $artifact.planned_count)) { throw 'yaml_boundary_artifact_incomplete' }
            } elseif ($validationChildSucceeded) { throw 'yaml_boundary_artifact_missing' }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) {
                $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_
            } else { $logTail += "`nyaml_boundary_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-yaml-parser-modes' -and $null -ne $process) {
        try {
            $artifactPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/yaml-parser-modes-primary.json')
            if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'yaml_parser_modes_artifact_escape' }
            if (Test-Path -LiteralPath $artifactPath -PathType Leaf) {
                $null = Assert-ValidationNoReparsePath -Path $artifactPath
                if ((Get-Item -LiteralPath $artifactPath).Length -gt 65536) { throw 'yaml_parser_modes_artifact_bound' }
                $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 20
                if ($artifact.schema -cne 'unity-resdb-yaml-parser-modes-primary-v1' -or
                    $artifact.source_snapshot_sha256 -cne $sourceDigest -or
                    $artifact.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
                    $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                    $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
                    $artifact.expected_primary_count -ne 8 -or @($artifact.completed_primary_names).Count -ne 8 -or
                    @($artifact.completed_primary_names | Sort-Object -Unique).Count -ne 8 -or
                    $null -eq $artifact.eliminated_work) { throw 'yaml_parser_modes_artifact_identity_or_count' }
                Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'yaml-parser-modes-primary.json') -Value $artifact
            } elseif ($validationChildSucceeded) { throw 'yaml_parser_modes_artifact_missing' }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) {
                $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_
            } else { $logTail += "`nyaml_parser_modes_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-compact-parser-poc' -and $null -ne $process) {
        try {
            $artifactPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/compact-parser-poc.json')
            if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'compact_parser_poc_artifact_escape' }
            if (-not (Test-Path -LiteralPath $artifactPath -PathType Leaf)) {
                if ($validationChildSucceeded) { throw 'compact_parser_poc_artifact_missing' }
            } else {
                $null = Assert-ValidationNoReparsePath -Path $artifactPath
                if ((Get-Item -LiteralPath $artifactPath).Length -gt 1048576) { throw 'compact_parser_poc_artifact_bound' }
                $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 40
                if ($artifact.schema -cne 'unity-resdb-compact-parser-poc-v1' -or
                    $artifact.run_id -cne $RunId -or $artifact.status -cne 'complete' -or
                    $artifact.functional_verdict -cne 'PASS' -or $artifact.fixture_count -ne 17 -or
                    $artifact.passed_fixture_count -ne 17 -or @($artifact.results).Count -ne 17 -or
                    @($artifact.samples).Count -ne 40 -or $artifact.no_production_routing_change -ne $true -or
                    $artifact.no_fallback -ne $true) { throw 'compact_parser_poc_artifact_identity_or_count' }
                Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'compact-parser-poc.json') -Value $artifact -MaximumBytes 1048576
            }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_ }
            else { $logTail += "`ncompact_parser_poc_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-yaml-resource-profiles' -and $null -ne $process) {
        try {
            $artifactPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/yaml-resource-profiles.json')
            if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'yaml_resource_profiles_artifact_escape' }
            if (Test-Path -LiteralPath $artifactPath -PathType Leaf) {
                $null = Assert-ValidationNoReparsePath -Path $artifactPath
                if ((Get-Item -LiteralPath $artifactPath).Length -gt 65536) { throw 'yaml_resource_profiles_artifact_bound' }
                $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 20
                if ($artifact.schema -cne 'unity-resdb-yaml-resource-profiles-v1' -or
                    $artifact.source_snapshot_sha256 -cne $sourceDigest -or
                    $artifact.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
                    $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                    $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
                    $artifact.expected_fixture_count -ne 8 -or @($artifact.completed_fixture_names).Count -ne 8 -or
                    @($artifact.completed_fixture_names | Sort-Object -Unique).Count -ne 8) { throw 'yaml_resource_profiles_artifact_identity_or_count' }
                Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'yaml-resource-profiles.json') -Value $artifact
            } elseif ($validationChildSucceeded) { throw 'yaml_resource_profiles_artifact_missing' }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) {
                $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_
            } else { $logTail += "`nyaml_resource_profiles_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -in @('focused-animation-sample-diagnostic', 'focused-yaml-parser-cost') -and $null -ne $process) {
        try {
            $artifactPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/' + $(if ($Selector -ceq 'focused-yaml-parser-cost') { 'yaml-parser-cost-generated.json' } else { 'animation-sample-generated.json' }))
            if (Test-Path -LiteralPath $artifactPath -PathType Leaf) {
                $null = Assert-ValidationNoReparsePath -Path $artifactPath
                if ((Get-Item -LiteralPath $artifactPath).Length -gt 65536) { throw 'animation_sample_artifact_bound' }
                $a = Get-Content -Raw -LiteralPath $artifactPath | ConvertFrom-Json -Depth 20
                if ($a.schema -cne $(if ($Selector -ceq 'focused-yaml-parser-cost') { 'task155-generated-v1' } else { 'animation-sample-generated-v1' }) -or -not $a.complete -or $a.expected_count -ne $(if ($Selector -ceq 'focused-yaml-parser-cost') { 17 } else { 6 }) -or @($a.completed_names | Sort-Object -Unique).Count -ne $a.expected_count -or
                    $a.provenance.source_snapshot_sha256 -cne $sourceDigest -or $a.provenance.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
                    $a.provenance.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                    $a.provenance.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'animation_sample_artifact_identity' }
                Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot $(if ($Selector -ceq 'focused-yaml-parser-cost') { 'yaml-parser-cost-generated.json' } else { 'animation-sample-generated.json' })) -Value $a
                if ($Selector -ceq 'focused-yaml-parser-cost') {
                    foreach ($name in @('mismatch-preserved.json', 'original-provider-fields.failure.json')) {
                        Copy-Item -LiteralPath (Join-Path (Split-Path -Parent $artifactPath) $name) -Destination (Join-Path $state.Context.EvidenceRoot $name)
                    }
                }
            } elseif ($validationChildSucceeded) { throw 'animation_sample_artifact_missing' }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_ }
            else { $logTail += "`nanimation_sample_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-animation-subtree-policy' -and $null -ne $process) {
        try {
            $artifactPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/animation-subtree-policy.json')
            if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'animation_subtree_policy_artifact_escape' }
            if (Test-Path -LiteralPath $artifactPath -PathType Leaf) {
                $null = Assert-ValidationNoReparsePath -Path $artifactPath
                if ((Get-Item -LiteralPath $artifactPath).Length -gt 65536) { throw 'animation_subtree_policy_artifact_bound' }
                $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 20
                if ($artifact.schema -cne 'unity-resdb-animation-subtree-policy-v1' -or
                    $artifact.source_snapshot_sha256 -cne $sourceDigest -or
                    $artifact.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
                    $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                    $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
                    $artifact.expected_fixture_count -ne 8 -or @($artifact.completed_fixture_names).Count -ne 8 -or
                    @($artifact.completed_fixture_names | Sort-Object -Unique).Count -ne 8) { throw 'animation_subtree_policy_artifact_identity_or_count' }
                Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'animation-subtree-policy.json') -Value $artifact
            } elseif ($validationChildSucceeded) { throw 'animation_subtree_policy_artifact_missing' }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) {
                $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_
            } else { $logTail += "`nanimation_subtree_policy_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-yaml-event-paths' -and $null -ne $process) {
        try {
            foreach ($kind in @('primary', 'adjacent')) {
                $artifactPath = Join-Path $syntheticProject (
                    'Library\ResDB\poc\project-service-v1\runs\' + $RunId + '\yaml-event-paths-' + $kind + '.json')
                if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) {
                    throw 'yaml_event_paths_artifact_escape'
                }
                if (-not (Test-Path -LiteralPath $artifactPath -PathType Leaf)) {
                    if ($validationChildSucceeded) { throw 'yaml_event_paths_artifact_missing' }
                    continue
                }
                $null = Assert-ValidationNoReparsePath -Path $artifactPath
                if ((Get-Item -LiteralPath $artifactPath).Length -gt 65536) { throw 'yaml_event_paths_artifact_too_large' }
                $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 20
                if ($artifact.schema -cne ('unity-resdb-yaml-event-paths-' + $kind + '-v1') -or
                    $artifact.source_snapshot_sha256 -cne $sourceDigest) { throw 'yaml_event_paths_artifact_identity' }
                if ($kind -ceq 'primary') {
                    if ($artifact.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
                        $artifact.harness_build_sha256 -cnotmatch '^[0-9a-f]{64}$' -or
                        $artifact.production_build_sha256 -cnotmatch '^[0-9a-f]{64}$' -or
                        $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                        $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
                        $artifact.expected_primary_count -ne 14 -or @($artifact.completed_primary_names).Count -ne 14 -or
                        @($artifact.completed_primary_names | Sort-Object -Unique).Count -ne 14 -or
                        $null -eq $artifact.reduction_evidence) { throw 'yaml_event_paths_primary_incomplete' }
                } elseif ($validationChildSucceeded -and
                    (@($artifact.results).Count -ne 9 -or @($artifact.results | Where-Object { -not $_.passed }).Count -ne 0)) {
                    throw 'yaml_event_paths_adjacent_incomplete'
                }
                $retainedArtifact = Join-Path $state.Context.EvidenceRoot ('yaml-event-paths-' + $kind + '.json')
                Write-ValidationAtomicJson -Path $retainedArtifact -Value $artifact
                $logTail += "`nyaml_event_paths_" + $kind + '_artifact_sha256=' +
                    (Get-FileHash -LiteralPath $retainedArtifact -Algorithm SHA256).Hash.ToLowerInvariant()
            }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) {
                $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_
            } else { $logTail += "`nyaml_event_paths_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -in @('focused-summary-degradation-projection', 'focused-direct-candidate-summary') -and $null -ne $process) {
        try {
            $artifactPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/summary-degradation-projection.json')
            if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'summary_projection_artifact_escape' }
            if (Test-Path -LiteralPath $artifactPath -PathType Leaf) {
                $null = Assert-ValidationNoReparsePath -Path $artifactPath
                if ((Get-Item -LiteralPath $artifactPath).Length -gt 131072) { throw 'summary_projection_artifact_bound' }
                $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 40
                if ($artifact.schema -cne 'unity-resdb-summary-degradation-projection-v1' -or $artifact.run_id -cne $RunId -or
                    $artifact.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
                    $artifact.source_snapshot_sha256 -cne $sourceDigest -or
                    $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                    $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'summary_projection_artifact_identity' }
                if ($validationChildSucceeded -and (-not $artifact.complete -or $artifact.expected_primary_count -ne 11 -or
                    @($artifact.primary).Count -ne 11 -or @($artifact.primary | Where-Object { -not $_.passed }).Count -ne 0 -or
                    @($artifact.adjacent).Count -ne $(if ($Selector -ceq 'focused-direct-candidate-summary') { 0 } else { 9 }) -or @($artifact.adjacent | Where-Object { -not $_.passed }).Count -ne 0)) { throw 'summary_projection_artifact_incomplete' }
                Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'summary-degradation-projection.json') -Value $artifact -MaximumBytes 131072
            } elseif ($validationChildSucceeded) { throw 'summary_projection_artifact_missing' }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_ }
            else { $logTail += "`nsummary_projection_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-direct-candidate-summary' -and $null -ne $process) {
        try {
            $artifactPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/direct-candidate-summary.json')
            if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'direct_summary_artifact_escape' }
            if (Test-Path -LiteralPath $artifactPath -PathType Leaf) {
                $null = Assert-ValidationNoReparsePath -Path $artifactPath
                if ((Get-Item -LiteralPath $artifactPath).Length -gt 1048576) { throw 'direct_summary_artifact_bound' }
                $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 50
                if ($artifact.schema -cne 'unity-resdb-direct-candidate-summary-v1' -or $artifact.run_id -cne $RunId -or
                    $artifact.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
                    $artifact.source_snapshot_sha256 -cne $sourceDigest -or
                    $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                    $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'direct_summary_artifact_identity' }
                if ($validationChildSucceeded -and (-not $artifact.complete -or @($artifact.primary).Count -ne $artifact.expected_primary_count -or
                    @($artifact.primary | Where-Object { -not $_.passed }).Count -ne 0 -or
                    @($artifact.adjacent).Count -ne 9 -or @($artifact.adjacent | Where-Object { -not $_.passed }).Count -ne 0 -or
                    $artifact.ordinary_summary_observations -lt 1)) { throw 'direct_summary_artifact_incomplete' }
                Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'direct-candidate-summary.json') -Value $artifact -MaximumBytes 1048576
            } elseif ($validationChildSucceeded) { throw 'direct_summary_artifact_missing' }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_ }
            else { $logTail += "`ndirect_summary_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-summary-critical-path-reassessment' -and $null -ne $process) {
        try {
            $artifactPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/summary-critical-path-reassessment.json')
            if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'critical_path_artifact_escape' }
            if (Test-Path -LiteralPath $artifactPath -PathType Leaf) {
                $null = Assert-ValidationNoReparsePath -Path $artifactPath
                if ((Get-Item -LiteralPath $artifactPath).Length -gt 2097152) { throw 'critical_path_artifact_bound' }
                $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 60
                if ($artifact.schema -cne 'unity-resdb-summary-critical-path-reassessment-v1' -or $artifact.run_id -cne $RunId -or
                    $artifact.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
                    $artifact.source_snapshot_sha256 -cne $sourceDigest -or
                    $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                    $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'critical_path_artifact_identity' }
                if ($validationChildSucceeded -and (-not $artifact.complete -or @($artifact.cases).Count -ne 2 -or
                    @($artifact.publications).Count -ne 1 -or @($artifact.checks).Count -ne 7)) { throw 'critical_path_artifact_incomplete' }
                Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'summary-critical-path-reassessment.json') -Value $artifact -MaximumBytes 2097152
            } elseif ($validationChildSucceeded) { throw 'critical_path_artifact_missing' }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_ }
            else { $logTail += "`ncritical_path_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-inspection-cost-attribution' -and $null -ne $process) {
        try {
            $artifactPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/inspection-cost-attribution.json')
            if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'inspection_artifact_escape' }
            if (Test-Path -LiteralPath $artifactPath -PathType Leaf) {
                $null = Assert-ValidationNoReparsePath -Path $artifactPath
                if ((Get-Item -LiteralPath $artifactPath).Length -gt 1048576) { throw 'inspection_artifact_bound' }
                $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 40
                if ($artifact.schema -cne 'unity-resdb-inspection-cost-attribution-v1' -or $artifact.run_id -cne $RunId -or
                    $artifact.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
                    $artifact.source_snapshot_sha256 -cne $sourceDigest -or
                    $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                    $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'inspection_artifact_identity' }
                if ($validationChildSucceeded -and (-not $artifact.complete -or @($artifact.cases).Count -ne 4 -or
                    @($artifact.publications).Count -ne 3 -or @($artifact.checks).Count -ne 8 -or
                    @($artifact.adjacent).Count -ne 9 -or @($artifact.adjacent | Where-Object { -not $_.passed }).Count -ne 0)) { throw 'inspection_artifact_incomplete' }
                Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'inspection-cost-attribution.json') -Value $artifact -MaximumBytes 1048576
            } elseif ($validationChildSucceeded) { throw 'inspection_artifact_missing' }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_ }
            else { $logTail += "`ninspection_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-hash-validation-publisher-attribution' -and $null -ne $process) {
        try {
            $artifactPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/hash-validation-publisher-attribution.json')
            if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'hash_validation_attribution_artifact_escape' }
            if (Test-Path -LiteralPath $artifactPath -PathType Leaf) {
                $null = Assert-ValidationNoReparsePath -Path $artifactPath
                if ((Get-Item -LiteralPath $artifactPath).Length -gt 2097152) { throw 'hash_validation_attribution_artifact_bound' }
                $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 60
                if ($artifact.schema -cne 'unity-resdb-hash-validation-publisher-attribution-v1' -or $artifact.run_id -cne $RunId -or
                    $artifact.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
                    $artifact.source_snapshot_sha256 -cne $sourceDigest -or
                    $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                    $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'hash_validation_attribution_artifact_identity' }
                if ($validationChildSucceeded -and (-not $artifact.complete -or @($artifact.cases).Count -ne 2 -or
                    @($artifact.publications).Count -ne 3 -or @($artifact.checks).Count -ne 5)) { throw 'hash_validation_attribution_artifact_incomplete' }
                Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'hash-validation-publisher-attribution.json') -Value $artifact -MaximumBytes 2097152
            } elseif ($validationChildSucceeded) { throw 'hash_validation_attribution_artifact_missing' }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_ }
            else { $logTail += "`nhash_validation_attribution_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -in @('focused-preparation-writer', 'focused-preparation-writer-matrix') -and $null -ne $process) {
        try {
            $kinds = if ($Selector -ceq 'focused-preparation-writer') { @('writer-progress', 'primary', 'adjacent') } else { @('writer-progress') }
            foreach ($kind in $kinds) {
                $artifactPath = Join-Path $syntheticProject (
                    'Library\ResDB\poc\project-service-v1\runs\' + $RunId + '\preparation-writer-' + $kind + '.json')
                if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'preparation_writer_artifact_escape' }
                if (-not (Test-Path -LiteralPath $artifactPath -PathType Leaf)) {
                    if ($validationChildSucceeded) { throw 'preparation_writer_artifact_missing' }
                    continue
                }
                $null = Assert-ValidationNoReparsePath -Path $artifactPath
                if ((Get-Item -LiteralPath $artifactPath).Length -gt 131072) { throw 'preparation_writer_artifact_bound' }
                $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 30
                if ($artifact.schema -cne ('unity-resdb-preparation-writer-' + $kind + '-v1') -or
                    $artifact.run_id -cne $RunId -or $artifact.source_snapshot_sha256 -cne $sourceDigest -or
                    $artifact.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
                    $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                    $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'preparation_writer_artifact_identity' }
                $expected = switch ($kind) { 'primary' { 22 } 'adjacent' { 9 } default { 10 } }
                if ($artifact.expected_count -ne $expected -or @($artifact.results).Count -gt $expected -or
                    @($artifact.results.name | Sort-Object -Unique).Count -ne @($artifact.results).Count) { throw 'preparation_writer_artifact_counts' }
                if ($validationChildSucceeded -and (-not $artifact.complete -or @($artifact.results).Count -ne $expected -or
                    @($artifact.results | Where-Object { -not $_.passed }).Count -ne 0)) { throw 'preparation_writer_artifact_incomplete' }
                if ($validationChildSucceeded -and $kind -ceq 'primary' -and ($null -eq $artifact.observed.s1_work -or
                    $null -eq $artifact.observed.s3_canonical -or $null -eq $artifact.observed.blocked_failure)) { throw 'preparation_writer_observed_evidence_missing' }
                $retained = Join-Path $state.Context.EvidenceRoot ('preparation-writer-' + $kind + '.json')
                Write-ValidationAtomicJson -Path $retained -Value $artifact -MaximumBytes 131072
                $logTail += "`npreparation_writer_" + $kind + '_sha256=' + (Get-FileHash -LiteralPath $retained -Algorithm SHA256).Hash.ToLowerInvariant()
            }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_ }
            else { $logTail += "`npreparation_writer_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-parse-preparation-cost' -and $null -ne $process) {
        try {
            $kinds = if ($ParsePreparationOperation -ceq 'CollectBaseline') { @('primary') } else { @('primary', 'adjacent') }
            foreach ($kind in $kinds) {
                $artifactPath = Join-Path $syntheticProject ('Library\ResDB\poc\project-service-v1\runs\' + $RunId + '\parse-preparation-cost-' + $kind + '.json')
                if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'parse_preparation_artifact_escape' }
                if (-not (Test-Path -LiteralPath $artifactPath -PathType Leaf)) {
                    if ($validationChildSucceeded) { throw 'parse_preparation_artifact_missing' }
                    continue
                }
                $null = Assert-ValidationNoReparsePath -Path $artifactPath
                if ((Get-Item -LiteralPath $artifactPath).Length -gt 2097152) { throw 'parse_preparation_artifact_bound' }
                $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 40
                if ($artifact.schema -cne ('unity-resdb-parse-preparation-cost-' + $kind + '-v1')) { throw 'parse_preparation_artifact_schema' }
                if ($kind -ceq 'primary') {
                    if ($artifact.source_snapshot_sha256 -cne $sourceDigest -or
                        $artifact.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
                        $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                        $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
                        $artifact.operation -cne $ParsePreparationOperation) { throw 'parse_preparation_artifact_identity' }
                    if ($validationChildSucceeded -and (@($artifact.results).Count -ne 13 -or @($artifact.samples).Count -ne 108 -or
                        @($artifact.manifest).Count -ne 56 -or @($artifact.envelope_work).Count -ne 4)) { throw 'parse_preparation_artifact_counts' }
                } elseif ($validationChildSucceeded -and @($artifact.results).Count -ne 9) { throw 'parse_preparation_adjacent_counts' }
                if ($validationChildSucceeded -and -not $artifact.complete) { throw 'parse_preparation_incomplete' }
                $retained = Join-Path $state.Context.EvidenceRoot ('parse-preparation-cost-' + $kind + '.json')
                $null = Assert-ValidationNoReparsePath -Path $state.Context.EvidenceRoot
                Copy-Item -LiteralPath $artifactPath -Destination $retained
                $logTail += "`nparse_preparation_" + $kind + '_sha256=' + (Get-FileHash -LiteralPath $retained -Algorithm SHA256).Hash.ToLowerInvariant()
            }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_ }
            else { $logTail += "`nparse_preparation_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-preparation-attribution' -and $null -ne $process) {
        try {
            $kinds = if ($PreparationAttributionOperation -ceq 'CollectBaseline') { @('primary') } else { @('primary', 'adjacent') }
            foreach ($kind in $kinds) {
                $artifactPath = Join-Path $syntheticProject ('Library\ResDB\poc\project-service-v1\runs\' + $RunId + '\preparation-attribution-' + $kind + '.json')
                if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'preparation_attribution_artifact_escape' }
                if (-not (Test-Path -LiteralPath $artifactPath -PathType Leaf)) {
                    if ($validationChildSucceeded) { throw 'preparation_attribution_artifact_missing' }
                    continue
                }
                $null = Assert-ValidationNoReparsePath -Path $artifactPath
                if ((Get-Item -LiteralPath $artifactPath).Length -gt 2097152) { throw 'preparation_attribution_artifact_bound' }
                $artifact = Get-Content -Raw -LiteralPath $artifactPath -Encoding UTF8 | ConvertFrom-Json -Depth 40
                if ($artifact.schema -cne ('unity-resdb-preparation-attribution-' + $kind + '-v1')) { throw 'preparation_attribution_artifact_schema' }
                if ($kind -ceq 'primary') {
                    if ($artifact.source_snapshot_sha256 -cne $sourceDigest -or
                        $artifact.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
                        $artifact.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                        $artifact.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
                        $artifact.operation -cne $PreparationAttributionOperation) { throw 'preparation_attribution_artifact_identity' }
                    if ($validationChildSucceeded -and (@($artifact.results).Count -ne 18 -or @($artifact.samples).Count -ne 100 -or
                        @($artifact.manifest).Count -ne 40)) { throw 'preparation_attribution_artifact_counts' }
                } elseif ($validationChildSucceeded -and @($artifact.results).Count -ne 9) { throw 'preparation_attribution_adjacent_counts' }
                if ($validationChildSucceeded -and -not $artifact.complete) { throw 'preparation_attribution_incomplete' }
                $retained = Join-Path $state.Context.EvidenceRoot ('preparation-attribution-' + $kind + '.json')
                $null = Assert-ValidationNoReparsePath -Path $state.Context.EvidenceRoot
                Copy-Item -LiteralPath $artifactPath -Destination $retained
                $logTail += "`npreparation_attribution_" + $kind + '_sha256=' + (Get-FileHash -LiteralPath $retained -Algorithm SHA256).Hash.ToLowerInvariant()
            }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_ }
            else { $logTail += "`npreparation_attribution_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-ordinary-route-concurrency' -and $null -ne $process) {
        try {
            $artifactPath = Join-Path $syntheticProject ('Library\ResDB\poc\project-service-v1\runs\' + $RunId + '\ordinary-route-concurrency.json')
            if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'ordinary_concurrency_artifact_escape' }
            if (Test-Path -LiteralPath $artifactPath -PathType Leaf) {
                $null = Assert-ValidationNoReparsePath -Path $artifactPath
                if ((Get-Item -LiteralPath $artifactPath).Length -gt 1048576) { throw 'ordinary_concurrency_artifact_bound' }
                $artifact = Get-Content -Raw -LiteralPath $artifactPath | ConvertFrom-Json -Depth 30
                if ($artifact.source_snapshot_sha256 -cne $sourceDigest) { throw 'ordinary_concurrency_artifact_source' }
                Copy-Item -LiteralPath $artifactPath -Destination (Join-Path $state.Context.EvidenceRoot 'ordinary-route-concurrency.json') -Force
            } elseif ($validationChildSucceeded) { throw 'ordinary_concurrency_artifact_missing' }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_ }
            else { $logTail += "`nordinary_concurrency_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-provider-container-reuse' -and $null -ne $process) {
        try {
            foreach ($name in @('provider-container-reuse.json', 'provider-container-reuse-primary.json')) {
                $artifactPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/' + $name)
                if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'container_reuse_artifact_escape' }
                if (Test-Path -LiteralPath $artifactPath -PathType Leaf) {
                    $null = Assert-ValidationNoReparsePath -Path $artifactPath
                    if ((Get-Item -LiteralPath $artifactPath).Length -gt 4194304) { throw 'container_reuse_artifact_bound' }
                    Copy-Item -LiteralPath $artifactPath -Destination (Join-Path $state.Context.EvidenceRoot $name)
                } elseif ($validationChildSucceeded -and ($name -ceq 'provider-container-reuse.json' -or $ProviderContainerReusePhase -ceq 'Accept')) { throw 'container_reuse_artifact_missing' }
            }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_ }
            else { $logTail += "`ncontainer_reuse_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-provider-temporary-state' -and $null -ne $process) {
        try {
            foreach ($name in @('provider-temporary-state.json', 'provider-temporary-state-primary.json')) {
                $artifactPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/' + $name)
                if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'temporary_state_artifact_escape' }
                if (Test-Path -LiteralPath $artifactPath -PathType Leaf) {
                    $null = Assert-ValidationNoReparsePath -Path $artifactPath
                    if ((Get-Item -LiteralPath $artifactPath).Length -gt 4194304) { throw 'temporary_state_artifact_bound' }
                    Copy-Item -LiteralPath $artifactPath -Destination (Join-Path $state.Context.EvidenceRoot $name)
                } elseif ($validationChildSucceeded -and ($name -ceq 'provider-temporary-state.json' -or $ProviderTemporaryStatePhase -ceq 'Accept')) { throw 'temporary_state_artifact_missing' }
            }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_ }
            else { $logTail += "`ntemporary_state_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-provider-fact-sizing' -and $null -ne $process) {
        try {
            $artifactPath = Join-Path $syntheticProject ('Library\ResDB\poc\project-service-v1\runs\' + $RunId + '\provider-fact-sizing.json')
            if (-not (Test-ValidationPathDescendant -Path $artifactPath -Root $state.Context.RunRoot)) { throw 'fact_sizing_artifact_escape' }
            if (Test-Path -LiteralPath $artifactPath -PathType Leaf) {
                $null = Assert-ValidationNoReparsePath -Path $artifactPath
                if ((Get-Item -LiteralPath $artifactPath).Length -gt 2097152) { throw 'fact_sizing_artifact_bound' }
                Copy-Item -LiteralPath $artifactPath -Destination (Join-Path $state.Context.EvidenceRoot 'provider-fact-sizing.json')
            } elseif ($validationChildSucceeded) { throw 'fact_sizing_artifact_missing' }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status = 'failure'; $originalError = $_.Exception.Message; $pendingError = $_ }
            else { $logTail += "`nfact_sizing_artifact_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-validation-frame-reuse') {
        foreach ($path in @($stdoutPath, $stderrPath)) {
            if ($null -ne $path -and (Test-Path -LiteralPath $path -PathType Leaf)) {
                Copy-Item -LiteralPath $path -Destination (Join-Path $state.Context.EvidenceRoot ([IO.Path]::GetFileName($path)))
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
    if ($Selector -ceq 'focused-paired-path-observation-ab' -and $null -ne $pairedEvidence) {
        foreach ($path in @($stdoutPath, $stderrPath)) {
            if (Test-Path -LiteralPath $path -PathType Leaf) { Copy-Item -LiteralPath $path -Destination (Join-Path $pairedEvidence ([IO.Path]::GetFileName($path))) }
        }
    }
    if ($Selector -ceq 'focused-worker-input-preparation-attribution' -and $null -ne $workerInputEvidence) {
        try {
            foreach ($path in @($stdoutPath, $stderrPath)) {
                if ($null -ne $path -and (Test-Path -LiteralPath $path -PathType Leaf)) {
                    Copy-Item -LiteralPath $path -Destination (Join-Path $workerInputEvidence ([IO.Path]::GetFileName($path)))
                }
            }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status='failure'; $originalError=$_.Exception.Message; $pendingError=$_ }
            else { $logTail += "`ntask166_log_copy_error=" + $_.Exception.Message }
        }
    }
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
