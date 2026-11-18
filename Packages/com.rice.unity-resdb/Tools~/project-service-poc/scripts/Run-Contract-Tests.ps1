[CmdletBinding()]
param(
    [string] $ProjectRoot,
    [string] $ValidationRoot,
    [string] $RunId,
    [ValidateSet(
        'focused-editor-readiness', 'focused-reserved-command-submission',
        'focused-lifecycle',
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
        'focused-project-binding-admission', 'focused-project-binding-scope',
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
        'focused-task186-base-snapshot', # retired: accepted only for the early rejection below
        'focused-yaml-event-paths', 'focused-yaml-parser-modes', 'focused-yaml-event-boundary', 'focused-compact-parser-poc', 'focused-yaml-resource-profiles', 'focused-resource-strategy-registry', 'focused-provider-base-result-adapter', 'focused-task184-material-controls', 'focused-task186-c1-formal-base-storage', 'focused-task186-d2-producer-service', 'focused-task186-d3-query-contract', 'focused-task186-d4-real-input', 'focused-task186-p1-production-core', 'focused-task188-base-pages', 'focused-task189-formal-refresh', 'focused-task189-maintenance', 'focused-task189-host-lifecycle', 'focused-editor-readiness', 'focused-reserved-command-submission', 'focused-task189-observation-recovery', 'focused-task189-observation-diagnostics', 'focused-task186-p2-bounded-query', 'focused-task186-p3a-generated-pipe', 'focused-task186-p3b-actual-worker', 'focused-resource-semantic-boundary', 'focused-task186-draft-retirement', 'focused-task186-base-behavior-controls', 'focused-task186-base-publisher-faults', 'focused-task186-base-hash-controls', 'focused-task186-base-query-controls', 'focused-task186-base-query-remaining', 'focused-task186-base-cancellation', 'focused-task186-base-legacy-isolation', 'focused-task186-base-identity-controls', 'focused-task186-base-descriptor-controls', 'focused-task186-base-lifecycle-controls', 'focused-animation-shell', 'focused-task182-harness-controls', 'focused-task182-real-sample', 'focused-animation-subtree-policy', 'focused-animation-sample-diagnostic', 'focused-task182-real-sample', 'focused-yaml-parser-cost',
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

# Retire the draft before loading Common, allocating an owned run, or building.
if ($Selector -ceq 'focused-task186-base-snapshot') {
    throw 'task186_draft_entry_retired_use_focused_groups'
}

# TASK-182: this real-sample selector is admitted only from the pinned
# PowerShell 7/Core host. Reject before loading Common, allocating output,
# restoring packages, or building; do not probe or switch hosts here.
if ($Selector -in @('focused-task182-harness-controls', 'focused-task182-real-sample') -and
    ($PSVersionTable.PSEdition -cne 'Core' -or $PSVersionTable.PSVersion.Major -lt 7)) {
    throw 'task182_requires_powershell_core_7'
}
$task182Selected = $Selector -in @('focused-task182-harness-controls', 'focused-task182-real-sample')
if ($task182Selected) {
    if ($Selector -ceq 'focused-task182-real-sample' -and
        [Environment]::GetEnvironmentVariable('RESDB_TASK182_REAL_ADMISSION') -cne $RunId) {
        throw 'task182_real_sample_requires_explicit_current_admission'
    }
    if ($Selector -ceq 'focused-task182-harness-controls' -and
        [Environment]::GetEnvironmentVariable('RESDB_TASK182_MODE') -notin @('DEVELOPMENT', 'FORMAL')) {
        throw 'task182_requires_explicit_development_or_formal_mode'
    }
}

$inspectionAttemptClock = if ($Selector -in @('focused-inspection-cost-attribution',
        'focused-hash-validation-publisher-attribution',
        'focused-summary-critical-path-reassessment',
        'focused-summary-degradation-projection', 'focused-direct-candidate-summary', 'focused-yaml-event-paths', 'focused-yaml-parser-modes', 'focused-yaml-event-boundary', 'focused-compact-parser-poc', 'focused-yaml-resource-profiles', 'focused-resource-strategy-registry', 'focused-provider-base-result-adapter', 'focused-task184-material-controls', 'focused-task186-c1-formal-base-storage', 'focused-task186-d2-producer-service', 'focused-task186-d3-query-contract', 'focused-task186-d4-real-input', 'focused-task186-p1-production-core', 'focused-task188-base-pages', 'focused-task189-formal-refresh', 'focused-task189-maintenance', 'focused-task189-host-lifecycle', 'focused-editor-readiness', 'focused-reserved-command-submission', 'focused-task189-observation-recovery', 'focused-task186-p2-bounded-query', 'focused-task186-p3a-generated-pipe', 'focused-task186-p3b-actual-worker', 'focused-resource-semantic-boundary', 'focused-task186-draft-retirement', 'focused-task186-base-behavior-controls', 'focused-task186-base-publisher-faults', 'focused-task186-base-hash-controls', 'focused-task186-base-query-controls', 'focused-task186-base-query-remaining', 'focused-task186-base-cancellation', 'focused-task186-base-legacy-isolation', 'focused-task186-base-identity-controls', 'focused-task186-base-descriptor-controls', 'focused-task186-base-lifecycle-controls', 'focused-animation-shell', 'focused-task182-harness-controls', 'focused-task182-real-sample', 'focused-animation-subtree-policy', 'focused-animation-sample-diagnostic', 'focused-task182-real-sample', 'focused-yaml-parser-cost', 'focused-source-identity-parser-mode', 'focused-worker-input-preparation-attribution', 'focused-paired-path-observation-ab')) { [Diagnostics.Stopwatch]::StartNew() } else { $null }
$inspectionDeadline = if ($null -ne $inspectionAttemptClock) { [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds() + ($HardTimeoutSeconds * 1000L) } else { 0L }
if ($task182Selected) {
    $task182DevelopmentDeadline = [Environment]::GetEnvironmentVariable('RESDB_TASK182_DEVELOPMENT_DEADLINE_TICKS')
    if (-not [string]::IsNullOrWhiteSpace($task182DevelopmentDeadline)) {
        $task182RemainingMs = ([long]$task182DevelopmentDeadline - [Diagnostics.Stopwatch]::GetTimestamp()) * 1000L / [Diagnostics.Stopwatch]::Frequency
        if ($task182RemainingMs -le 30000) { throw 'task182_insufficient_development_budget' }
        $inspectionDeadline = [Math]::Min($inspectionDeadline, [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds() + $task182RemainingMs - 30000)
    }
}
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
        'focused-summary-critical-path-reassessment', 'focused-summary-degradation-projection', 'focused-direct-candidate-summary', 'focused-yaml-event-paths', 'focused-yaml-parser-modes', 'focused-yaml-event-boundary', 'focused-compact-parser-poc', 'focused-yaml-resource-profiles', 'focused-resource-strategy-registry', 'focused-provider-base-result-adapter', 'focused-task184-material-controls', 'focused-task186-c1-formal-base-storage', 'focused-task186-d2-producer-service', 'focused-task186-d3-query-contract', 'focused-task186-d4-real-input', 'focused-task186-p1-production-core', 'focused-task188-base-pages', 'focused-task189-formal-refresh', 'focused-task189-maintenance', 'focused-task189-host-lifecycle', 'focused-task189-observation-recovery', 'focused-task186-p2-bounded-query', 'focused-task186-p3a-generated-pipe', 'focused-task186-p3b-actual-worker', 'focused-resource-semantic-boundary', 'focused-task186-draft-retirement', 'focused-task186-base-behavior-controls', 'focused-task186-base-publisher-faults', 'focused-task186-base-hash-controls', 'focused-task186-base-query-controls', 'focused-task186-base-query-remaining', 'focused-task186-base-cancellation', 'focused-task186-base-legacy-isolation', 'focused-task186-base-identity-controls', 'focused-task186-base-descriptor-controls', 'focused-task186-base-lifecycle-controls', 'focused-animation-shell', 'focused-task182-harness-controls', 'focused-task182-real-sample', 'focused-animation-subtree-policy', 'focused-animation-sample-diagnostic', 'focused-task182-real-sample', 'focused-yaml-parser-cost'))) {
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
        'focused-summary-degradation-projection', 'focused-direct-candidate-summary', 'focused-worker-memory-policy', 'focused-yaml-fact-lifecycle', 'focused-yaml-fact-v4-repair', 'focused-yaml-event-paths', 'focused-yaml-parser-modes', 'focused-yaml-event-boundary', 'focused-compact-parser-poc', 'focused-yaml-resource-profiles', 'focused-resource-strategy-registry', 'focused-provider-base-result-adapter', 'focused-task184-material-controls', 'focused-task186-c1-formal-base-storage', 'focused-task186-d2-producer-service', 'focused-task186-d3-query-contract', 'focused-task186-d4-real-input', 'focused-task186-p1-production-core', 'focused-task188-base-pages', 'focused-task189-formal-refresh', 'focused-task189-maintenance', 'focused-task189-host-lifecycle', 'focused-task189-observation-recovery', 'focused-task186-p2-bounded-query', 'focused-task186-p3a-generated-pipe', 'focused-task186-p3b-actual-worker', 'focused-resource-semantic-boundary', 'focused-task186-draft-retirement', 'focused-task186-base-behavior-controls', 'focused-task186-base-publisher-faults', 'focused-task186-base-hash-controls', 'focused-task186-base-query-controls', 'focused-task186-base-query-remaining', 'focused-task186-base-cancellation', 'focused-task186-base-legacy-isolation', 'focused-task186-base-identity-controls', 'focused-task186-base-descriptor-controls', 'focused-task186-base-lifecycle-controls', 'focused-animation-shell', 'focused-task182-harness-controls', 'focused-task182-real-sample', 'focused-animation-subtree-policy', 'focused-animation-sample-diagnostic', 'focused-task182-real-sample', 'focused-yaml-parser-cost', 'focused-preparation-writer', 'focused-preparation-writer-matrix', 'focused-parse-preparation-cost', 'focused-preparation-attribution', 'focused-ordinary-route-concurrency', 'focused-provider-scaling-diagnostic', 'focused-provider-cost-attribution', 'focused-provider-cost-ownership', 'focused-provider-fact-sizing', 'focused-provider-temporary-state', 'focused-validation-frame-reuse', 'focused-provider-container-reuse')) {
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
            'focused-project-binding-admission', 'focused-project-binding-scope',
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
            'focused-yaml-event-paths', 'focused-yaml-parser-modes', 'focused-yaml-event-boundary', 'focused-compact-parser-poc', 'focused-yaml-resource-profiles', 'focused-resource-strategy-registry', 'focused-provider-base-result-adapter', 'focused-task184-material-controls', 'focused-task186-c1-formal-base-storage', 'focused-task186-d2-producer-service', 'focused-task186-d3-query-contract', 'focused-task186-d4-real-input', 'focused-task186-p1-production-core', 'focused-task188-base-pages', 'focused-task189-formal-refresh', 'focused-task189-maintenance', 'focused-task189-host-lifecycle', 'focused-task189-observation-recovery', 'focused-task186-p2-bounded-query', 'focused-task186-p3a-generated-pipe', 'focused-task186-p3b-actual-worker', 'focused-resource-semantic-boundary', 'focused-task186-draft-retirement', 'focused-task186-base-behavior-controls', 'focused-task186-base-publisher-faults', 'focused-task186-base-hash-controls', 'focused-task186-base-query-controls', 'focused-task186-base-query-remaining', 'focused-task186-base-cancellation', 'focused-task186-base-legacy-isolation', 'focused-task186-base-identity-controls', 'focused-task186-base-descriptor-controls', 'focused-task186-base-lifecycle-controls', 'focused-animation-shell', 'focused-task182-harness-controls', 'focused-task182-real-sample', 'focused-animation-subtree-policy', 'focused-animation-sample-diagnostic', 'focused-task182-real-sample', 'focused-yaml-parser-cost',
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
    if ($Selector -in @('focused-paired-path-observation-ab', 'focused-worker-input-preparation-attribution', 'focused-inplace-result-storage', 'focused-preparation-parser-overlap', 'focused-source-identity-parser-mode', 'focused-yaml-event-boundary', 'focused-task182-harness-controls', 'focused-task182-real-sample', 'focused-inspection-cost-attribution',
        'focused-hash-validation-publisher-attribution',
        'focused-summary-critical-path-reassessment',
        'focused-summary-degradation-projection', 'focused-direct-candidate-summary', 'focused-candidate-write-cost', 'focused-yaml-fact-lifecycle', 'focused-yaml-event-paths', 'focused-yaml-parser-modes', 'focused-yaml-event-boundary', 'focused-compact-parser-poc', 'focused-yaml-resource-profiles', 'focused-resource-strategy-registry', 'focused-provider-base-result-adapter', 'focused-task184-material-controls', 'focused-task186-c1-formal-base-storage', 'focused-task186-d2-producer-service', 'focused-task186-d3-query-contract', 'focused-task186-d4-real-input', 'focused-task186-p1-production-core', 'focused-task188-base-pages', 'focused-task189-formal-refresh', 'focused-task189-maintenance', 'focused-task189-host-lifecycle', 'focused-task189-observation-recovery', 'focused-task186-p2-bounded-query', 'focused-task186-p3a-generated-pipe', 'focused-task186-p3b-actual-worker', 'focused-resource-semantic-boundary', 'focused-task186-draft-retirement', 'focused-task186-base-behavior-controls', 'focused-task186-base-publisher-faults', 'focused-task186-base-hash-controls', 'focused-task186-base-query-controls', 'focused-task186-base-query-remaining', 'focused-task186-base-cancellation', 'focused-task186-base-legacy-isolation', 'focused-task186-base-identity-controls', 'focused-task186-base-descriptor-controls', 'focused-task186-base-lifecycle-controls', 'focused-animation-shell', 'focused-task182-real-sample', 'focused-animation-subtree-policy', 'focused-animation-sample-diagnostic', 'focused-task182-real-sample', 'focused-yaml-parser-cost', 'focused-preparation-writer', 'focused-preparation-writer-matrix', 'focused-parse-preparation-cost', 'focused-preparation-attribution', 'focused-ordinary-route-concurrency', 'focused-provider-scaling-diagnostic', 'focused-provider-cost-attribution', 'focused-provider-cost-ownership', 'focused-provider-fact-sizing', 'focused-provider-temporary-state', 'focused-validation-frame-reuse', 'focused-provider-container-reuse')) {
        $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] =
            (Get-FileHash -LiteralPath $assembly -Algorithm SHA256).Hash.ToLowerInvariant()
        $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] =
            (Get-FileHash -LiteralPath $productionSidecarPath -Algorithm SHA256).Hash.ToLowerInvariant()
    }
    if ($Selector -in @('focused-paired-path-observation-ab', 'focused-worker-input-preparation-attribution', 'focused-inplace-result-storage', 'focused-preparation-parser-overlap', 'focused-source-identity-parser-mode', 'focused-yaml-event-boundary', 'focused-task182-harness-controls', 'focused-task182-real-sample', 'focused-inspection-cost-attribution',
        'focused-hash-validation-publisher-attribution',
        'focused-summary-critical-path-reassessment',
        'focused-summary-degradation-projection', 'focused-direct-candidate-summary', 'focused-parse-preparation-cost', 'focused-task186-d2-producer-service', 'focused-preparation-attribution', 'focused-ordinary-route-concurrency', 'focused-provider-scaling-diagnostic', 'focused-provider-cost-attribution', 'focused-provider-cost-ownership', 'focused-provider-fact-sizing', 'focused-provider-temporary-state', 'focused-validation-frame-reuse', 'focused-provider-container-reuse')) {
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
    if ($task182Selected -or $Selector -in @('focused-task184-material-controls', 'focused-task186-c1-formal-base-storage', 'focused-task186-d2-producer-service', 'focused-task186-d3-query-contract', 'focused-task186-d4-real-input', 'focused-task186-p1-production-core', 'focused-task188-base-pages', 'focused-task189-formal-refresh', 'focused-task189-maintenance', 'focused-task189-host-lifecycle', 'focused-task189-observation-recovery', 'focused-task186-p2-bounded-query', 'focused-task186-p3a-generated-pipe', 'focused-task186-p3b-actual-worker', 'focused-animation-sample-diagnostic', 'focused-yaml-parser-cost')) {
        $archiveRoot = Join-Path $state.Context.EvidenceRoot 'frozen-build'
        $null = New-Item -ItemType Directory -Path $archiveRoot
        Copy-Item -Path (Join-Path (Split-Path -Parent $assembly) '*') -Destination $archiveRoot -Recurse
        if ($Selector -in @('focused-task184-material-controls', 'focused-task186-c1-formal-base-storage', 'focused-task186-d2-producer-service', 'focused-task186-d3-query-contract', 'focused-task186-d4-real-input', 'focused-task186-p1-production-core', 'focused-task188-base-pages', 'focused-task189-formal-refresh', 'focused-task189-maintenance', 'focused-task189-host-lifecycle', 'focused-task189-observation-recovery', 'focused-task186-p2-bounded-query', 'focused-task186-p3a-generated-pipe', 'focused-task186-p3b-actual-worker')) {
            $productionAssembly = Join-Path $state.Layout.ProductionProjectServiceArtifactsRoot (
                'bin\UnityResDB.ProjectService.Poc\Release\net10.0\win-x64\' +
                'UnityResDB.ProjectService.Poc.dll')
            if (-not (Test-Path -LiteralPath $productionAssembly -PathType Leaf)) { throw 'formal_base_production_assembly_missing' }
            $productionArchive = Join-Path $archiveRoot 'production'
            $null = New-Item -ItemType Directory -Path $productionArchive
            Copy-Item -Path (Join-Path (Split-Path -Parent $productionAssembly) '*') -Destination $productionArchive -Recurse
            if ($Selector -ceq 'focused-task186-d2-producer-service') {
                $sidecarArchive = Join-Path $archiveRoot 'production-sidecar'
                $null = New-Item -ItemType Directory -Path $sidecarArchive
                Copy-Item -LiteralPath $productionSidecarPath -Destination (Join-Path $sidecarArchive 'UnityResDB.Sidecar.exe')
            }
        }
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

    if ($task182Selected) {
        $task182WorkRoot = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task182')
        $task182ExportRoot = Join-Path $state.Context.EvidenceRoot 'task182'
        $state.HarnessEnvironment['RESDB_TASK182_DOTNET_PATH'] = (Get-Command dotnet -CommandType Application).Source
        $state.HarnessEnvironment['RESDB_TASK182_EXPORT_ROOT'] = $task182ExportRoot
        $state.HarnessEnvironment['RESDB_TASK182_MODE'] = [Environment]::GetEnvironmentVariable('RESDB_TASK182_MODE')
        $state.HarnessEnvironment['RESDB_TASK182_DEVELOPMENT_DEADLINE_TICKS'] = [Environment]::GetEnvironmentVariable('RESDB_TASK182_DEVELOPMENT_DEADLINE_TICKS')
        if ($Selector -ceq 'focused-task182-real-sample') {
            foreach ($name in @('RESDB_TASK182_INPUT_ASSET', 'RESDB_TASK182_INPUT_META', 'RESDB_TASK182_EXPECTED_INPUT', 'RESDB_TASK182_REAL_ADMISSION')) {
                $value = [Environment]::GetEnvironmentVariable($name)
                if ([string]::IsNullOrWhiteSpace($value)) { throw ('task182_required_real_binding:' + $name) }
                $state.HarnessEnvironment[$name] = $value
            }
            $state.HarnessEnvironment['RESDB_TASK182_BUILD_EPOCH'] = [Guid]::NewGuid().ToString('D')
        }
        $filePath = $state.HarnessEnvironment['RESDB_TASK182_DOTNET_PATH']
        $arguments = @(('"' + $assembly + '"'), 'task182-supervise', $Selector,
            '--project-root', ('"' + $syntheticProject + '"'), '--run-id', $RunId)
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task182-launch-environment.json') -Value $state.HarnessEnvironment -MaximumBytes 262144
    }
    if ($Selector -ceq 'focused-animation-shell') {
        $semanticEvidence = Join-Path $state.Context.EvidenceRoot 'semantic-detail'
        $null = New-Item -ItemType Directory -Path $semanticEvidence -ErrorAction Stop
        $null = Assert-ValidationNoReparsePath -Path $semanticEvidence
        $state.HarnessEnvironment['RESDB_SEMANTIC_EVIDENCE'] = $semanticEvidence
    }
    if ($Selector -in @('focused-task184-material-controls', 'focused-task186-c1-formal-base-storage', 'focused-task186-d2-producer-service', 'focused-task186-d3-query-contract', 'focused-task186-d4-real-input', 'focused-task186-p1-production-core', 'focused-task188-base-pages', 'focused-task189-formal-refresh', 'focused-task189-maintenance', 'focused-task189-host-lifecycle', 'focused-task189-observation-recovery', 'focused-task186-p2-bounded-query', 'focused-task186-p3a-generated-pipe', 'focused-task186-p3b-actual-worker', 'focused-resource-semantic-boundary')) {
        $semanticEvidence = Join-Path $state.Context.EvidenceRoot 'semantic-detail'
        $null = New-Item -ItemType Directory -Path $semanticEvidence -ErrorAction Stop
        $null = Assert-ValidationNoReparsePath -Path $semanticEvidence
        $state.HarnessEnvironment['RESDB_SEMANTIC_EVIDENCE'] = $semanticEvidence
    }
    if ($Selector -ceq 'focused-task186-p1-production-core') {
        $p1Inputs = Join-Path $script:ProjectServiceRepositoryRoot '.codex-artifacts/task186-p1-execution-20261102'
        $p1DriverRoot = Join-Path $state.Context.WorkRoot 'p1-driver'
        $null = New-Item -ItemType Directory -Path $p1DriverRoot
        $p1Dotnet = (Get-Command dotnet -ErrorAction Stop).Source
        $p1DotnetRoot = Split-Path -Parent $p1Dotnet
        $p1Compiler = Join-Path $p1DotnetRoot 'sdk/10.0.300/Roslyn/bincore/csc.dll'
        $p1References = Join-Path $p1DotnetRoot 'packs/Microsoft.NETCore.App.Ref/10.0.8/ref/net10.0'
        $p1Driver = Join-Path $p1DriverRoot 'P1ProductionDriver.dll'
        $p1Source = Join-Path $p1Inputs 'P1ProductionDriver.cs'
        $p1Oracle = Join-Path $p1Inputs 'oracle.json'
        foreach ($required in @($p1Compiler,$p1Source,$p1Oracle)) { if (-not (Test-Path -LiteralPath $required -PathType Leaf)) { throw 'p1_driver_input_missing' } }
        $p1Arguments = @('/nologo','/target:exe','/nullable:enable','/warnaserror+','/langversion:latest','/nostdlib+',('/out:"' + $p1Driver + '"'))
        $p1Arguments += @(Get-ChildItem -LiteralPath $p1References -File -Filter '*.dll' | Sort-Object FullName | ForEach-Object { '/reference:"' + $_.FullName + '"' })
        $p1Arguments += '"' + $p1Source + '"'
        $p1Response = Join-Path $p1DriverRoot 'compile.rsp'
        [IO.File]::WriteAllLines($p1Response,$p1Arguments,[Text.UTF8Encoding]::new($false))
        Invoke-ProjectServiceDotNet -Arguments @($p1Compiler,'/noconfig',('@' + $p1Response)) -ToolchainState $state -EnvironmentVariables $state.ProductionEnvironment
        [IO.File]::WriteAllText((Join-Path $p1DriverRoot 'P1ProductionDriver.runtimeconfig.json'),'{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.8"}}}',[Text.UTF8Encoding]::new($false))
        $state.HarnessEnvironment['RESDB_P1_DRIVER'] = $p1Driver
        $state.HarnessEnvironment['RESDB_P1_DOTNET'] = $p1Dotnet
        $state.HarnessEnvironment['RESDB_P1_PRODUCTION_DLL'] = $productionAssembly
        $state.HarnessEnvironment['RESDB_P1_ORACLE'] = $p1Oracle
        $p1EvidenceInputs = Join-Path $state.Context.EvidenceRoot 'p1-driver-inputs'
        $null = New-Item -ItemType Directory -Path $p1EvidenceInputs
        Copy-Item -LiteralPath $p1Source,$p1Oracle -Destination $p1EvidenceInputs
        Copy-Item -Path (Join-Path $p1DriverRoot '*') -Destination $p1EvidenceInputs
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'p1-launch-environment.json') -Value $state.HarnessEnvironment -MaximumBytes 131072
    }
    if ($Selector -ceq 'focused-task186-p2-bounded-query') {
        $p2Inputs = Join-Path $script:ProjectServiceRepositoryRoot '.codex-artifacts/task186-p2-execution-20261102'
        $p2DriverRoot = Join-Path $state.Context.WorkRoot 'p2-driver'
        $null = New-Item -ItemType Directory -Path $p2DriverRoot
        $p2Dotnet = (Get-Command dotnet -ErrorAction Stop).Source
        $p2DotnetRoot = Split-Path -Parent $p2Dotnet
        $p2Compiler = Join-Path $p2DotnetRoot 'sdk/10.0.300/Roslyn/bincore/csc.dll'
        $p2References = Join-Path $p2DotnetRoot 'packs/Microsoft.NETCore.App.Ref/10.0.8/ref/net10.0'
        $p2Driver = Join-Path $p2DriverRoot 'P2ProductionDriver.dll'
        $p2Source = Join-Path $p2Inputs 'P2ProductionDriver.cs'
        $p2Oracle = Join-Path $p2Inputs 'inputs/normal.json'
        foreach ($required in @($p2Compiler,$p2Source,$p2Oracle)) { if (-not (Test-Path -LiteralPath $required -PathType Leaf)) { throw 'p2_driver_input_missing' } }
        $p2Arguments = @('/nologo','/target:exe','/nullable:enable','/warnaserror+','/langversion:latest','/nostdlib+',('/out:"' + $p2Driver + '"'))
        $p2Arguments += @(Get-ChildItem -LiteralPath $p2References -File -Filter '*.dll' | Sort-Object FullName | ForEach-Object { '/reference:"' + $_.FullName + '"' })
        $p2Arguments += '"' + $p2Source + '"'
        $p2Response = Join-Path $p2DriverRoot 'compile.rsp'
        [IO.File]::WriteAllLines($p2Response,$p2Arguments,[Text.UTF8Encoding]::new($false))
        Invoke-ProjectServiceDotNet -Arguments @($p2Compiler,'/noconfig',('@' + $p2Response)) -ToolchainState $state -EnvironmentVariables $state.ProductionEnvironment
        [IO.File]::WriteAllText((Join-Path $p2DriverRoot 'P2ProductionDriver.runtimeconfig.json'),'{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.8"}}}',[Text.UTF8Encoding]::new($false))
        $state.HarnessEnvironment['RESDB_P2_DRIVER'] = $p2Driver
        $state.HarnessEnvironment['RESDB_P2_DOTNET'] = $p2Dotnet
        $state.HarnessEnvironment['RESDB_P2_PRODUCTION_DLL'] = $productionAssembly
        $state.HarnessEnvironment['RESDB_P2_INPUTS'] = Join-Path $p2Inputs 'inputs'
        $p2EvidenceInputs = Join-Path $state.Context.EvidenceRoot 'p2-driver-inputs'
        $null = New-Item -ItemType Directory -Path $p2EvidenceInputs
        Copy-Item -LiteralPath $p2Source,$p2Oracle -Destination $p2EvidenceInputs
        Copy-Item -Path (Join-Path $p2DriverRoot '*') -Destination $p2EvidenceInputs
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'p2-launch-environment.json') -Value $state.HarnessEnvironment -MaximumBytes 131072
    }
    if ($Selector -ceq 'focused-task186-p3a-generated-pipe') {
        $p3aInputs = Join-Path $script:ProjectServiceRepositoryRoot '.codex-artifacts/task186-p3a-execution-20261102/attempt-b'
        $p3aDriverRoot = Join-Path $state.Context.WorkRoot 'p3a-driver'
        $null = New-Item -ItemType Directory -Path $p3aDriverRoot
        $p3aDotnet = (Get-Command dotnet -ErrorAction Stop).Source
        $p3aDotnetRoot = Split-Path -Parent $p3aDotnet
        $p3aCompiler = Join-Path $p3aDotnetRoot 'sdk/10.0.300/Roslyn/bincore/csc.dll'
        $p3aReferences = Join-Path $p3aDotnetRoot 'packs/Microsoft.NETCore.App.Ref/10.0.8/ref/net10.0'
        $p3aDriver = Join-Path $p3aDriverRoot 'P3AProductionDriver.dll'
        $p3aSource = Join-Path $p3aInputs 'P3AProductionDriver.cs'
        $p3aOracle = Join-Path $p3aInputs 'inputs/normal.json'
        foreach ($required in @($p3aCompiler,$p3aSource,$p3aOracle)) { if (-not (Test-Path -LiteralPath $required -PathType Leaf)) { throw 'p3a_driver_input_missing' } }
        $p3aArguments = @('/nologo','/target:exe','/nullable:enable','/warnaserror+','/langversion:latest','/nostdlib+',('/out:"' + $p3aDriver + '"'))
        $p3aArguments += @(Get-ChildItem -LiteralPath $p3aReferences -File -Filter '*.dll' | Sort-Object FullName | ForEach-Object { '/reference:"' + $_.FullName + '"' })
        $p3aArguments += '"' + $p3aSource + '"'
        $p3aResponse = Join-Path $p3aDriverRoot 'compile.rsp'
        [IO.File]::WriteAllLines($p3aResponse,$p3aArguments,[Text.UTF8Encoding]::new($false))
        Invoke-ProjectServiceDotNet -Arguments @($p3aCompiler,'/noconfig',('@' + $p3aResponse)) -ToolchainState $state -EnvironmentVariables $state.ProductionEnvironment
        [IO.File]::WriteAllText((Join-Path $p3aDriverRoot 'P3AProductionDriver.runtimeconfig.json'),'{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.8"}}}',[Text.UTF8Encoding]::new($false))
        $state.HarnessEnvironment['RESDB_P3A_DRIVER'] = $p3aDriver
        $state.HarnessEnvironment['RESDB_P3A_DOTNET'] = $p3aDotnet
        $state.HarnessEnvironment['RESDB_P3A_PRODUCTION_DLL'] = $productionAssembly
        $state.HarnessEnvironment['RESDB_P3A_INPUTS'] = Join-Path $p3aInputs 'inputs'
        $p3aEvidenceInputs = Join-Path $state.Context.EvidenceRoot 'p3a-driver-inputs'
        $null = New-Item -ItemType Directory -Path $p3aEvidenceInputs
        Copy-Item -LiteralPath $p3aSource,$p3aOracle -Destination $p3aEvidenceInputs
        Copy-Item -Path (Join-Path $p3aDriverRoot '*') -Destination $p3aEvidenceInputs
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'p3a-launch-environment.json') -Value $state.HarnessEnvironment -MaximumBytes 131072
    }
    if ($Selector -ceq 'focused-task186-p3b-actual-worker') {
        $p3bInputs = Join-Path $script:ProjectServiceRepositoryRoot '.codex-artifacts/task186-p3b-execution-20261102/attempt-f'
        $p3bDriverRoot = Join-Path $state.Context.WorkRoot 'p3b-driver'
        $null = New-Item -ItemType Directory -Path $p3bDriverRoot
        $p3bDotnet = (Get-Command dotnet -ErrorAction Stop).Source
        $p3bDotnetRoot = Split-Path -Parent $p3bDotnet
        $p3bCompiler = Join-Path $p3bDotnetRoot 'sdk/10.0.300/Roslyn/bincore/csc.dll'
        $p3bReferences = Join-Path $p3bDotnetRoot 'packs/Microsoft.NETCore.App.Ref/10.0.8/ref/net10.0'
        $p3bDriver = Join-Path $p3bDriverRoot 'P3BProductionDriver.dll'
        $p3bSource = Join-Path $p3bInputs 'P3BProductionDriver.cs'
        $p3bOracle = Join-Path $p3bInputs 'inputs/oracle.json'
        foreach ($required in @($p3bCompiler,$p3bSource,$p3bOracle)) { if (-not (Test-Path -LiteralPath $required -PathType Leaf)) { throw 'p3b_driver_input_missing' } }
        $p3bArguments = @('/nologo','/target:exe','/nullable:enable','/warnaserror+','/langversion:latest','/nostdlib+',('/out:"' + $p3bDriver + '"'))
        $p3bArguments += @(Get-ChildItem -LiteralPath $p3bReferences -File -Filter '*.dll' | Sort-Object FullName | ForEach-Object { '/reference:"' + $_.FullName + '"' })
        $p3bArguments += '"' + $p3bSource + '"'
        $p3bResponse = Join-Path $p3bDriverRoot 'compile.rsp'
        [IO.File]::WriteAllLines($p3bResponse,$p3bArguments,[Text.UTF8Encoding]::new($false))
        Invoke-ProjectServiceDotNet -Arguments @($p3bCompiler,'/noconfig',('@' + $p3bResponse)) -ToolchainState $state -EnvironmentVariables $state.ProductionEnvironment
        [IO.File]::WriteAllText((Join-Path $p3bDriverRoot 'P3BProductionDriver.runtimeconfig.json'),'{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.8"}}}',[Text.UTF8Encoding]::new($false))
        $state.HarnessEnvironment['RESDB_P3B_DRIVER'] = $p3bDriver
        $state.HarnessEnvironment['RESDB_P3B_DOTNET'] = $p3bDotnet
        $state.HarnessEnvironment['RESDB_P3B_PRODUCTION_DLL'] = $productionAssembly
        $state.HarnessEnvironment['RESDB_P3B_INPUTS'] = Join-Path $p3bInputs 'inputs'
        $p3bEvidenceInputs = Join-Path $state.Context.EvidenceRoot 'p3b-driver-inputs'
        $null = New-Item -ItemType Directory -Path $p3bEvidenceInputs
        Copy-Item -LiteralPath $p3bSource,$p3bOracle -Destination $p3bEvidenceInputs
        Copy-Item -Path (Join-Path $p3bDriverRoot '*') -Destination $p3bEvidenceInputs
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'p3b-launch-environment.json') -Value $state.HarnessEnvironment -MaximumBytes 131072
    }
    if ($Selector -ceq 'focused-task186-d4-real-input') {
        $sealedMaterial = Join-Path $script:ProjectServiceRepositoryRoot '.codex-artifacts/task183-material-admission/task183-material-admission-20261029T090000Z/inputs'
        $sealedAnimation = Join-Path $script:ProjectServiceRepositoryRoot '.codex-artifacts/task185-binding-animation-admission/task185-admission-20261029T033030Z/inputs'
        $materialEvidence = Join-Path $script:ProjectServiceRepositoryRoot '.codex-artifacts/task184-material-comparison/task184materialcurrentreal20261030a'
        $animationEvidence = Join-Path $script:ProjectServiceRepositoryRoot '.codex-artifacts/task185-binding-animation-comparison/task185-comparison-20261029T065100Z'
        foreach ($required in @(
            (Join-Path $sealedMaterial 'kun_mat.mat'), (Join-Path $sealedMaterial 'kun_mat.mat.meta'),
            (Join-Path $sealedAnimation 'dadian_jiesuo1.anim'), (Join-Path $sealedAnimation 'dadian_jiesuo1.anim.meta'),
            (Join-Path $materialEvidence 'input-expectation.json'), (Join-Path $animationEvidence 'expected-input.json'))) {
            if (-not (Test-Path -LiteralPath $required -PathType Leaf)) { throw ('task186_d4_sealed_input_missing:' + $required) }
        }
        $state.HarnessEnvironment['RESDB_TASK186_MATERIAL_ADMISSION'] = $RunId
        $state.HarnessEnvironment['RESDB_TASK186_ANIMATION_ADMISSION'] = $RunId
        $state.HarnessEnvironment['RESDB_TASK184_INPUT_ASSET'] = Join-Path $sealedMaterial 'kun_mat.mat'
        $state.HarnessEnvironment['RESDB_TASK184_INPUT_META'] = Join-Path $sealedMaterial 'kun_mat.mat.meta'
        $state.HarnessEnvironment['RESDB_TASK184_EXPECTED_INPUT'] = Join-Path $materialEvidence 'input-expectation.json'
        $state.HarnessEnvironment['RESDB_TASK184_BUILD_EPOCH'] = 'c2142b05-5ec7-4ec9-bbe0-a5527ba782b9'
        $state.HarnessEnvironment['RESDB_TASK185_INPUT_ASSET'] = Join-Path $sealedAnimation 'dadian_jiesuo1.anim'
        $state.HarnessEnvironment['RESDB_TASK185_INPUT_META'] = Join-Path $sealedAnimation 'dadian_jiesuo1.anim.meta'
        $state.HarnessEnvironment['RESDB_TASK185_EXPECTED_INPUT'] = Join-Path $animationEvidence 'expected-input.json'
        $state.HarnessEnvironment['RESDB_TASK185_BUILD_EPOCH'] = 'c2142b05-5ec7-4ec9-bbe0-a5527ba782b9'
        $state.HarnessEnvironment['RESDB_TASK186_PROJECT_ID'] = '11111111-1111-4111-8111-111111111111'
        $state.HarnessEnvironment['RESDB_TASK186_INSTANCE_ID'] = '2222222222222222222222222222222222222222222222222222222222222222'
        $state.HarnessEnvironment['RESDB_TASK186_CONFIG_HASH'] = '3333333333333333333333333333333333333333333333333333333333333333'
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'd4-launch-environment.json') -Value $state.HarnessEnvironment -MaximumBytes 131072
    }
    if ($Selector -in @('focused-task186-draft-retirement', 'focused-task186-base-behavior-controls', 'focused-task186-base-publisher-faults', 'focused-task186-base-hash-controls', 'focused-task186-base-query-controls', 'focused-task186-base-query-remaining', 'focused-task186-base-cancellation', 'focused-task186-base-legacy-isolation', 'focused-task186-base-identity-controls', 'focused-task186-base-descriptor-controls', 'focused-task186-base-lifecycle-controls')) {
        $baseEvidence = Join-Path $state.Context.EvidenceRoot 'task186-base'
        $null = New-Item -ItemType Directory -Path $baseEvidence -ErrorAction Stop
        $null = Assert-ValidationNoReparsePath -Path $baseEvidence
        $state.HarnessEnvironment['RESDB_TASK186_BASE_EVIDENCE'] = $baseEvidence
    }
    if ($Selector -ceq 'focused-task186-base-legacy-isolation') {
        $state.HarnessEnvironment['RESDB_TASK186_SEALED_BASELINE'] =
            (Join-Path $script:ProjectServiceRepositoryRoot '.codex-artifacts/task196-environment-retirement-20261105/retained-task186/task186-baseline-20261029T083203Z-5e051053/preflight-baseline')
        $isolationGraphs = @()
        foreach ($graph in @('Harness','Production')) {
            $graphRoot = if ($graph -ceq 'Harness') { $state.Layout.HarnessGraphRoot } else { $state.Layout.ProductionGraphRoot }
            $null = Assert-ValidationNoReparsePath -Path $graphRoot
            $graphDirectories = @(Get-ChildItem -LiteralPath $graphRoot -Directory -Recurse | Where-Object { $_.Name -in @('bin','obj') } | ForEach-Object {
                $null = Assert-ValidationNoReparsePath -Path $_.FullName
                if (-not (Test-ValidationPathDescendant -Path $_.FullName -Root $graphRoot)) { throw 'task186_graph_output_escape' }
                [pscustomobject]@{ kind=$_.Name; path=$_.FullName }
            })
            if (@($graphDirectories | Where-Object { $_.kind -ceq 'bin' }).Count -eq 0 -or
                @($graphDirectories | Where-Object { $_.kind -ceq 'obj' }).Count -eq 0) { throw 'task186_graph_output_missing' }
            $isolationGraphs += [pscustomobject]@{ graph=$graph; root=$graphRoot; directories=$graphDirectories }
        }
        if ((Test-ValidationPathDescendant -Path $state.Layout.HarnessGraphRoot -Root $state.Layout.ProductionGraphRoot) -or
            (Test-ValidationPathDescendant -Path $state.Layout.ProductionGraphRoot -Root $state.Layout.HarnessGraphRoot) -or
            $state.Layout.HarnessGraphRoot -ieq $state.Layout.ProductionGraphRoot) { throw 'task186_graph_roots_overlap' }
        $isolationPath = Join-Path $baseEvidence 'l02-graph-isolation.json'
        Write-ValidationAtomicJson -Path $isolationPath -Value ([pscustomobject]@{
            schema='task186-graph-isolation-v1'; validated=$true; graphs=$isolationGraphs
            harness_assembly=$assembly; production_host=$state.HarnessEnvironment['UNITY_RESDB_PRODUCTION_SIDECAR_PATH']
            source_snapshot_sha256=$sourceDigest
            harness_build_sha256=$state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256']
            production_build_sha256=$state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']
        }) -MaximumBytes 65536
        $state.HarnessEnvironment['RESDB_TASK186_GRAPH_ISOLATION'] = $isolationPath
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
    if ($Selector -in @('focused-task189-formal-refresh', 'focused-task189-maintenance', 'focused-task189-host-lifecycle', 'focused-task189-observation-recovery')) {
        $state.HarnessEnvironment['RESDB_TASK189_PRODUCTION_DLL'] = Join-Path $productionArchive 'UnityResDB.ProjectService.Poc.dll'
    }
    $stdoutPath = Join-Path $state.Layout.LogsRoot "$RunId.stdout.log"
    $stderrPath = Join-Path $state.Layout.LogsRoot "$RunId.stderr.log"
    if ($task182Selected) {
        if ([DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds() -ge $inspectionDeadline) { throw 'task182_preparation_deadline' }
        $state.HarnessEnvironment['RESDB_TASK182_RUNNER_ORIGIN_TICKS'] = [string][Diagnostics.Stopwatch]::GetTimestamp()
    }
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
        if ($Selector -in @('focused-task186-p3a-generated-pipe', 'focused-task186-p3b-actual-worker')) { $p3aObservedStart = $process.StartTime.ToUniversalTime().Ticks }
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

    if ($task182Selected) {
        # The C# Task182 observer owns cancellation, sampling, exact PID identity,
        # cleanup and output closure. Its same implementation drives M/T helpers.
        # PowerShell never substitutes an unconditional process-tree kill.
        $task182Wait = 600000L
        if (-not [string]::IsNullOrWhiteSpace($task182DevelopmentDeadline)) {
            $task182Wait = [Math]::Min($task182Wait, ([long]$task182DevelopmentDeadline - [Diagnostics.Stopwatch]::GetTimestamp()) * 1000L / [Diagnostics.Stopwatch]::Frequency)
        }
        if ($task182Wait -le 0 -or -not $process.WaitForExit([int][Math]::Max(0, $task182Wait))) {
            $preserveRun = $true
            throw 'task182_supervisor_closure_unconfirmed_no_unsafe_cleanup'
        }
        $process.WaitForExit()
        $process.Refresh()
        if (-not (Test-Path -LiteralPath $task182ExportRoot -PathType Container)) {
            $preserveRun = $true
            throw 'task182_closed_export_missing_work_preserved'
        }
    } else {
    $remainingMilliseconds = ($HardTimeoutSeconds * 1000L) -
        $stopwatch.ElapsedMilliseconds
    if ($remainingMilliseconds -le 0) {
        $status = 'timeout'
        $logTail = Read-BoundedDiagnosticTail @($stdoutPath, $stderrPath)
        if ($Selector -in @('focused-task186-p3a-generated-pipe', 'focused-task186-p3b-actual-worker')) {
            $preserveRun=$true
            if ($process.StartTime.ToUniversalTime().Ticks -ne $p3aObservedStart) { throw 'p3a_outer_owner_changed' }
            $process.Kill($false)
        } else { $process.Kill($true) }
        $process.WaitForExit()
        throw "Project Service validation exceeded the $HardTimeoutSeconds-second limit."
    }
    if ($Selector -in @('focused-task186-p3a-generated-pipe', 'focused-task186-p3b-actual-worker')) {
        while (-not $process.WaitForExit(20)) {
            if ($stopwatch.ElapsedMilliseconds -ge ($HardTimeoutSeconds * 1000L)) { $preserveRun=$true; if ($process.StartTime.ToUniversalTime().Ticks -ne $p3aObservedStart) { throw 'p3a_outer_owner_changed' }; $process.Kill($false); $process.WaitForExit(); throw 'p3a_outer_timeout' }
            foreach ($p3aLog in @($stdoutPath,$stderrPath)) { if ((Test-Path -LiteralPath $p3aLog) -and (Get-Item -LiteralPath $p3aLog).Length -gt 4194304) { $preserveRun=$true; if ($process.StartTime.ToUniversalTime().Ticks -ne $p3aObservedStart) { throw 'p3a_outer_owner_changed' }; $process.Kill($false); $process.WaitForExit(); throw 'p3a_outer_log_bound' } }
        }
    }
    $exited = $process.WaitForExit([int][Math]::Min(
        [Math]::Min($remainingMilliseconds, $(if ($Selector -ceq 'focused-task182-real-sample') { 600000L } else { $remainingMilliseconds })),
        [int]::MaxValue))
    if (-not $exited) {
        $status = 'timeout'
        $logTail = Read-BoundedDiagnosticTail @($stdoutPath, $stderrPath)
        if ($Selector -in @('focused-task186-p3a-generated-pipe', 'focused-task186-p3b-actual-worker')) {
            $preserveRun=$true
            if ($process.StartTime.ToUniversalTime().Ticks -ne $p3aObservedStart) { throw 'p3a_outer_owner_changed' }
            $process.Kill($false)
        } else { $process.Kill($true) }
        $process.WaitForExit()
        throw "Project Service validation exceeded the $HardTimeoutSeconds-second limit."
    }
    $process.WaitForExit()
    }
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
    if ($task182Selected) {
        $task182Result = Get-Content -Raw -LiteralPath (Join-Path $task182ExportRoot 'receipt.json') | ConvertFrom-Json -Depth 30
        $task182ProcessResult = Get-Content -Raw -LiteralPath (Join-Path $task182ExportRoot 'process-receipt.json') | ConvertFrom-Json -Depth 20
        if ($task182Result.run_id -cne $RunId -or $task182Result.imported -ne 0 -or
            -not $task182ProcessResult.CanAdmit -or $task182ProcessResult.RunId -cne $RunId) {
            throw 'task182_export_identity_or_closure'
        }
        if ($Selector -ceq 'focused-task182-harness-controls' -and
            ($task182Result.executed -ne 50 -or $task182Result.passed -ne 50 -or $task182Result.owned_helper_launches -ne 10 -or
             $task182Result.provider_calls -ne 0 -or $task182Result.sealed_samples_read -ne 0 -or
             $task182Result.source_sha256 -cne $sourceDigest -or
             $task182Result.harness_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
             $task182Result.production_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'])) {
            throw 'task182_control_result_counts_or_build_binding'
        }
    }
    if ($Selector -ceq 'focused-task186-d2-producer-service') {
        $d2Evidence = Join-Path $state.Context.EvidenceRoot 'task186-d2-producer-service'
        $d2Root = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task186-d2-producer-service')
        if (-not (Test-ValidationPathDescendant -Path $d2Root -Root $state.Context.RunRoot) -or
            -not (Test-Path -LiteralPath $d2Root -PathType Container)) {
            throw 'task186_d2_export_root_missing_or_escape'
        }
        $null = New-Item -ItemType Directory -Path $d2Evidence -Force
        $null = Assert-ValidationNoReparsePath -Path $d2Root
        $d2Files = @(Get-ChildItem -LiteralPath $d2Root -Recurse -File | Sort-Object FullName)
        if ($d2Files.Count -eq 0 -or $d2Files.Count -gt 256) { throw 'task186_d2_export_file_count' }
        $d2TotalBytes = 0L
        foreach ($file in $d2Files) {
            $null = Assert-ValidationNoReparsePath -Path $file.FullName
            if ($file.Length -gt 4194304) { throw 'task186_d2_export_file_bound' }
            $d2TotalBytes += $file.Length
            if ($d2TotalBytes -gt 16777216) { throw 'task186_d2_export_total_bound' }
            $relative = [IO.Path]::GetRelativePath($d2Root, $file.FullName)
            $target = Join-Path $d2Evidence $relative
            $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
            Copy-Item -LiteralPath $file.FullName -Destination $target
        }
        $d2ReceiptPath = Join-Path $d2Evidence 'receipt.json'
        if (-not (Test-Path -LiteralPath $d2ReceiptPath -PathType Leaf)) { throw 'task186_d2_receipt_missing' }
        $d2Receipt = Get-Content -Raw -LiteralPath $d2ReceiptPath -Encoding UTF8 | ConvertFrom-Json -Depth 50
        $expectedD2Ids = @('D2-01','D2-02','D2-03','D2-04','D2-05','D2-06','D2-07','D2-08','D2-09','D2-10')
        if ($d2Receipt.status -cne 'PASS' -or $d2Receipt.run_id -cne $RunId -or
            $d2Receipt.passed -ne 10 -or ($d2Receipt.control_ids -join ',') -cne ($expectedD2Ids -join ',') -or
            $d2Receipt.provider_calls -ne 0 -or $d2Receipt.real_sample_reads -ne 0 -or
            $d2Receipt.source_snapshot_sha256 -cne $sourceDigest -or
            $d2Receipt.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            @($d2Receipt.controls).Count -ne 10 -or @($d2Receipt.controls | Where-Object { $_.status -cne 'PASS' }).Count -ne 0) {
            throw 'task186_d2_receipt_identity_or_completeness'
        }
        $d2Manifest = @($d2Files | ForEach-Object {
            $relative = [IO.Path]::GetRelativePath($d2Root, $_.FullName).Replace('\', '/')
            $exported = Join-Path $d2Evidence $relative
            [pscustomobject]@{ path=$relative; bytes=$_.Length; sha256=(Get-FileHash -LiteralPath $exported -Algorithm SHA256).Hash.ToLowerInvariant() }
        })
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task186-d2-producer-service-manifest.json') -Value ([pscustomobject]@{
            schema='task186-d2-producer-service-export-v1'; validated=$true; run_id=$RunId
            source_snapshot_sha256=$sourceDigest
            harness_build_sha256=$state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256']
            production_build_sha256=$state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']
            files=$d2Manifest
        }) -MaximumBytes 1048576
    }
    if ($Selector -ceq 'focused-task186-d3-query-contract') {
        $d3Evidence = Join-Path $state.Context.EvidenceRoot 'task186-d3-query-contract'
        $d3Root = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task186-d3-query-contract')
        if (-not (Test-ValidationPathDescendant -Path $d3Root -Root $state.Context.RunRoot) -or
            -not (Test-Path -LiteralPath $d3Root -PathType Container)) {
            throw 'task186_d3_export_root_missing_or_escape'
        }
        $null = New-Item -ItemType Directory -Path $d3Evidence -Force
        $null = Assert-ValidationNoReparsePath -Path $d3Root
        $d3Files = @(Get-ChildItem -LiteralPath $d3Root -Recurse -File | Sort-Object FullName)
        if ($d3Files.Count -eq 0 -or $d3Files.Count -gt 256) { throw 'task186_d3_export_file_count' }
        $d3TotalBytes = 0L
        foreach ($file in $d3Files) {
            $null = Assert-ValidationNoReparsePath -Path $file.FullName
            if ($file.Length -gt 4194304) { throw 'task186_d3_export_file_bound' }
            $d3TotalBytes += $file.Length
            if ($d3TotalBytes -gt 67108864) { throw 'task186_d3_export_total_bound' }
            $relative = [IO.Path]::GetRelativePath($d3Root, $file.FullName)
            $target = Join-Path $d3Evidence $relative
            $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
            Copy-Item -LiteralPath $file.FullName -Destination $target
        }
        $d3ReceiptPath = Join-Path $d3Evidence 'receipt.json'
        if (-not (Test-Path -LiteralPath $d3ReceiptPath -PathType Leaf)) { throw 'task186_d3_receipt_missing' }
        $d3Receipt = Get-Content -Raw -LiteralPath $d3ReceiptPath -Encoding UTF8 | ConvertFrom-Json -Depth 50
        $expectedD3Ids = @('D3-01','D3-02','D3-03','D3-04','D3-05','D3-06','D3-07','D3-08','D3-09','D3-10')
        if ($d3Receipt.status -cne 'PASS' -or $d3Receipt.run_id -cne $RunId -or
            $d3Receipt.passed -ne 10 -or ($d3Receipt.control_ids -join ',') -cne ($expectedD3Ids -join ',') -or
            $d3Receipt.query_schema -cne 'resdb-resource-base-query-v1' -or $d3Receipt.mode -cne 'BaseOnly' -or
            $d3Receipt.freshness -cne 'not_observed' -or $d3Receipt.response_limit_bytes -ne 8388608 -or
            $d3Receipt.provider_calls -ne 0 -or $d3Receipt.real_sample_reads -ne 0 -or
            $d3Receipt.source_snapshot_sha256 -cne $sourceDigest -or
            $d3Receipt.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            @($d3Receipt.controls).Count -ne 10 -or @($d3Receipt.controls | Where-Object { $_.status -cne 'PASS' }).Count -ne 0) {
            throw 'task186_d3_receipt_identity_or_completeness'
        }
        $d3Manifest = @($d3Files | ForEach-Object {
            $relative = [IO.Path]::GetRelativePath($d3Root, $_.FullName).Replace('\', '/')
            $exported = Join-Path $d3Evidence $relative
            [pscustomobject]@{ path=$relative; bytes=$_.Length; sha256=(Get-FileHash -LiteralPath $exported -Algorithm SHA256).Hash.ToLowerInvariant() }
        })
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task186-d3-query-contract-manifest.json') -Value ([pscustomobject]@{
            schema='task186-d3-query-contract-export-v1'; validated=$true; run_id=$RunId
            source_snapshot_sha256=$sourceDigest
            harness_build_sha256=$state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256']
            production_build_sha256=$state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']
            files=$d3Manifest
        }) -MaximumBytes 1048576
    }
    if ($Selector -ceq 'focused-task186-p1-production-core') {
        $p1Root = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task186-p1-production-core')
        $p1Evidence = Join-Path $state.Context.EvidenceRoot 'task186-p1-production-core'
        if (-not (Test-ValidationPathDescendant -Path $p1Root -Root $state.Context.RunRoot)) { throw 'p1_export_escape' }
        $null = Assert-ValidationNoReparsePath -Path $p1Root
        $p1Files = @(Get-ChildItem -LiteralPath $p1Root -Recurse -File | Sort-Object FullName)
        if ($p1Files.Count -eq 0 -or $p1Files.Count -gt 1024 -or ($p1Files | Measure-Object -Property Length -Sum).Sum -gt 134217728) { throw 'p1_export_bound' }
        $p1Manifest = @()
        foreach ($file in $p1Files) {
            $null = Assert-ValidationNoReparsePath -Path $file.FullName
            if ($file.Length -gt 4194304) { throw 'p1_export_file_bound' }
            $relative = [IO.Path]::GetRelativePath($p1Root,$file.FullName).Replace('\','/')
            $target = Join-Path $p1Evidence $relative
            $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
            Copy-Item -LiteralPath $file.FullName -Destination $target
            $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant() -cne $hash) { throw 'p1_export_copy_hash' }
            $p1Manifest += [pscustomobject]@{path=$relative;bytes=$file.Length;sha256=$hash}
        }
        $p1Receipt = Get-Content -Raw -LiteralPath (Join-Path $p1Evidence 'receipt.json') | ConvertFrom-Json -Depth 50
        if ($p1Receipt.status -cne 'PASS' -or $p1Receipt.run_id -cne $RunId -or $p1Receipt.passed -ne 8 -or
            ($p1Receipt.controls.id -join ',') -cne 'P1-01,P1-02,P1-03,P1-04,P1-05,P1-06,P1-07,P1-08' -or
            @($p1Receipt.controls | Where-Object { $_.status -cne 'PASS' }).Count -ne 0 -or $p1Receipt.provider_calls -ne 0 -or $p1Receipt.real_sample_reads -ne 0 -or
            $p1Receipt.source_snapshot_sha256 -cne $sourceDigest -or $p1Receipt.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256']) { throw 'p1_receipt_binding' }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task186-p1-export-manifest.json') -Value ([pscustomobject]@{schema='task186-p1-export-v1';run_id=$RunId;source_snapshot_sha256=$sourceDigest;files=$p1Manifest}) -MaximumBytes 2097152
    }
    if ($Selector -ceq 'focused-task188-base-pages') {
        $pageRoot = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task188-base-pages')
        $pageEvidence = Join-Path $state.Context.EvidenceRoot 'task188-base-pages'
        if (-not (Test-ValidationPathDescendant -Path $pageRoot -Root $state.Context.RunRoot)) { throw 'task188_export_escape' }
        $null = Assert-ValidationNoReparsePath -Path $pageRoot
        $pageFiles = @(Get-ChildItem -LiteralPath $pageRoot -Recurse -File)
        if ($pageFiles.Count -eq 0 -or $pageFiles.Count -gt 1024 -or ($pageFiles | Measure-Object -Property Length -Sum).Sum -gt 134217728) { throw 'task188_export_bound' }
        $pageManifest = @()
        foreach ($file in $pageFiles) {
            if ($file.Length -gt 33554432) { throw 'task188_export_file_bound' }
            $relative = [IO.Path]::GetRelativePath($pageRoot,$file.FullName)
            $target = Join-Path $pageEvidence $relative
            $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
            Copy-Item -LiteralPath $file.FullName -Destination $target
            $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant() -cne $hash) { throw 'task188_export_copy' }
            $pageManifest += [pscustomobject]@{path=$relative;bytes=$file.Length;sha256=$hash}
        }
        $pageReceipt = Get-Content -Raw -LiteralPath (Join-Path $pageEvidence 'receipt.json') | ConvertFrom-Json -Depth 50
        if ($pageReceipt.status -cne 'PASS' -or $pageReceipt.run_id -cne $RunId -or $pageReceipt.source_snapshot_sha256 -cne $sourceDigest -or $pageReceipt.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256']) { throw 'task188_receipt_binding' }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task188-export-manifest.json') -Value ([pscustomobject]@{schema='task188-export-v1';run_id=$RunId;source_snapshot_sha256=$sourceDigest;files=$pageManifest}) -MaximumBytes 2097152
    }
    if ($Selector -ceq 'focused-task189-observation-recovery') {
        $recoveryRoot = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/cases/task189-observation-recovery')
        if (-not (Test-ValidationPathDescendant -Path $recoveryRoot -Root $state.Context.RunRoot)) { throw 'task189_recovery_export_escape' }
        $null = Assert-ValidationNoReparsePath -Path $recoveryRoot
        $recoveryReport = Get-Content -Raw -LiteralPath (Join-Path $recoveryRoot 'result.json') | ConvertFrom-Json -Depth 50
        if ($recoveryReport.status -cne 'PASS' -or $recoveryReport.schema -cne 'task189-observation-recovery-controls-v1' -or
            $recoveryReport.run_id -cne $RunId -or $recoveryReport.passed -lt 40 -or
            $recoveryReport.passed -ne @($recoveryReport.cases).Count -or
            @($recoveryReport.cases | Sort-Object -Unique).Count -ne $recoveryReport.passed -or
            $recoveryReport.source_snapshot_sha256 -cne $sourceDigest -or
            $recoveryReport.harness_build_sha256 -cne (Get-FileHash -LiteralPath $assembly -Algorithm SHA256).Hash.ToLowerInvariant() -or
            $recoveryReport.actual_workers -ne 3 -or $recoveryReport.target_accesses -ne 0 -or
            $recoveryReport.live_tools -ne 0 -or $recoveryReport.unity_launches -ne 0) { throw 'task189_recovery_receipt_binding' }
        $recoveryFiles = @(Get-ChildItem -LiteralPath $recoveryRoot -Recurse -File)
        if ($recoveryFiles.Count -eq 0 -or $recoveryFiles.Count -gt 4096 -or
            ($recoveryFiles | Measure-Object -Property Length -Sum).Sum -gt 268435456) { throw 'task189_recovery_export_bound' }
        $recoveryManifest = @()
        foreach ($file in $recoveryFiles) {
            $null = Assert-ValidationNoReparsePath -Path $file.FullName
            if ($file.Length -gt 33554432) { throw 'task189_recovery_file_bound' }
            $relative = [IO.Path]::GetRelativePath($recoveryRoot, $file.FullName)
            if (-not (Test-ValidationPathDescendant -Path $file.FullName -Root $recoveryRoot)) { throw 'task189_recovery_file_escape' }
            $target = Join-Path $state.Context.EvidenceRoot ('task189-observation-recovery/' + $relative)
            $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
            Copy-Item -LiteralPath $file.FullName -Destination $target
            $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant() -cne $hash) { throw 'task189_recovery_export_copy' }
            $recoveryManifest += [pscustomobject]@{path=$relative;bytes=$file.Length;sha256=$hash}
        }
        $regressionPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/cases/task189-observation/result.json')
        $regression = Get-Content -Raw -LiteralPath $regressionPath | ConvertFrom-Json -Depth 20
        if ($regression.status -cne 'PASS' -or @($regression.cases).Count -ne 31) { throw 'task189_recovery_observation_regression' }
        $target = Join-Path $state.Context.EvidenceRoot 'task189-observation/result.json'
        $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
        Copy-Item -LiteralPath $regressionPath -Destination $target
        if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash -cne
            (Get-FileHash -LiteralPath $regressionPath -Algorithm SHA256).Hash) { throw 'task189_recovery_regression_copy' }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task189-recovery-export-manifest.json') -Value ([pscustomobject]@{
            schema='task189-recovery-export-v1';run_id=$RunId;source_snapshot_sha256=$sourceDigest;files=$recoveryManifest
        }) -MaximumBytes 2097152
    }
    if ($Selector -ceq 'focused-task189-observation-diagnostics') {
        $diagnosticRunRoot = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/cases')
        $diagnosticRoot = Join-Path $diagnosticRunRoot 'task189-observation-diagnostics'
        $diagnosticReport = Get-Content -Raw -LiteralPath (Join-Path $diagnosticRoot 'result.json') | ConvertFrom-Json -Depth 30
        $regressionReport = Get-Content -Raw -LiteralPath (Join-Path $diagnosticRunRoot 'task189-observation/result.json') | ConvertFrom-Json -Depth 30
        $producerRoot = Join-Path $diagnosticRunRoot 'task189-producer-diagnostics'
        $producerReport = Get-Content -Raw -LiteralPath (Join-Path $producerRoot 'result.json') | ConvertFrom-Json -Depth 30
        if ($producerReport.status -cne 'PASS' -or $producerReport.passed -ne @($producerReport.cases).Count -or
            @($producerReport.cases | Sort-Object -Unique).Count -ne $producerReport.passed -or
            $producerReport.source_snapshot_sha256 -cne $sourceDigest -or
            $producerReport.harness_build_sha256 -cne (Get-FileHash -LiteralPath $assembly -Algorithm SHA256).Hash.ToLowerInvariant() -or
            $producerReport.target_accesses -ne 0 -or $producerReport.live_tools -ne 0) { throw 'task189_producer_diagnostic_receipt_binding' }
        $producerFiles = @(Get-ChildItem -LiteralPath $producerRoot -Recurse -File)
        if ($producerFiles.Count -lt 2 -or $producerFiles.Count -gt 128 -or
            ($producerFiles | Measure-Object -Property Length -Sum).Sum -gt 2097152) { throw 'task189_producer_diagnostic_export_bound' }
        $producerManifest = @()
        foreach ($file in $producerFiles) {
            $null = Assert-ValidationNoReparsePath -Path $file.FullName
            if ($file.Length -gt 65536) { throw 'task189_producer_diagnostic_file_bound' }
            $relative = [IO.Path]::GetRelativePath($producerRoot, $file.FullName)
            if (-not (Test-ValidationPathDescendant -Path $file.FullName -Root $producerRoot)) { throw 'task189_producer_diagnostic_export_escape' }
            $target = Join-Path $state.Context.EvidenceRoot ('task189-producer-diagnostics/' + $relative)
            $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
            Copy-Item -LiteralPath $file.FullName -Destination $target
            $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant() -cne $hash) { throw 'task189_producer_diagnostic_export_copy' }
            $producerManifest += [pscustomobject]@{path=$relative;bytes=$file.Length;sha256=$hash}
        }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task189-producer-diagnostic-export-manifest.json') -Value ([pscustomobject]@{
            schema='task189-producer-diagnostic-export-v1';run_id=$RunId;source_snapshot_sha256=$sourceDigest;files=$producerManifest
        }) -MaximumBytes 131072
        if ($diagnosticReport.status -cne 'PASS' -or $diagnosticReport.passed -ne @($diagnosticReport.cases).Count -or
            @($diagnosticReport.cases | Sort-Object -Unique).Count -ne $diagnosticReport.passed -or
            $diagnosticReport.source_snapshot_sha256 -cne $sourceDigest -or
            $diagnosticReport.harness_build_sha256 -cne (Get-FileHash -LiteralPath $assembly -Algorithm SHA256).Hash.ToLowerInvariant() -or
            $diagnosticReport.target_accesses -ne 0 -or $diagnosticReport.live_tools -ne 0 -or $diagnosticReport.target_product_changes -ne 0 -or
            @($diagnosticReport.diagnostics).Count -ne 7 -or $regressionReport.status -cne 'PASS' -or @($regressionReport.cases).Count -ne 31) { throw 'task189_diagnostic_receipt_binding' }
        $diagnosticFiles = @('task189-observation/result.json', 'task189-observation-diagnostics/result.json')
        $diagnosticFiles += @($diagnosticReport.diagnostics | ForEach-Object { 'task189-observation-diagnostics/' + $_ })
        $diagnosticManifest = @()
        foreach ($relative in $diagnosticFiles) {
            $source = Join-Path $diagnosticRunRoot $relative
            if (-not (Test-ValidationPathDescendant -Path $source -Root $diagnosticRunRoot)) { throw 'task189_diagnostic_export_escape' }
            $null = Assert-ValidationNoReparsePath -Path $source
            if ((Get-Item -LiteralPath $source).Length -gt 131072) { throw 'task189_diagnostic_export_bound' }
            $target = Join-Path $state.Context.EvidenceRoot $relative
            $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
            Copy-Item -LiteralPath $source -Destination $target
            $hash = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash.ToLowerInvariant()
            if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant() -cne $hash) { throw 'task189_diagnostic_export_copy' }
            $diagnosticManifest += [pscustomobject]@{path=$relative;sha256=$hash}
        }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task189-diagnostic-export-manifest.json') -Value ([pscustomobject]@{
            schema='task189-diagnostic-export-v1';run_id=$RunId;source_snapshot_sha256=$sourceDigest;files=$diagnosticManifest
        }) -MaximumBytes 131072
    }
    if ($Selector -ceq 'focused-task189-host-lifecycle') {
        $hostRoot = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task189-host-lifecycle')
        $hostEvidence = Join-Path $state.Context.EvidenceRoot 'task189-host-lifecycle'
        if (-not (Test-ValidationPathDescendant -Path $hostRoot -Root $state.Context.RunRoot)) { throw 'task189_host_export_escape' }
        $null = Assert-ValidationNoReparsePath -Path $hostRoot
        $hostFiles = @(Get-ChildItem -LiteralPath $hostRoot -Recurse -File)
        if ($hostFiles.Count -eq 0 -or $hostFiles.Count -gt 4096 -or ($hostFiles | Measure-Object -Property Length -Sum).Sum -gt 268435456) { throw 'task189_host_export_bound' }
        $hostManifest = @()
        foreach ($file in $hostFiles) {
            $null = Assert-ValidationNoReparsePath -Path $file.FullName
            if ($file.Length -gt 33554432) { throw 'task189_host_file_bound' }
            $relative = [IO.Path]::GetRelativePath($hostRoot, $file.FullName)
            $target = Join-Path $hostEvidence $relative
            $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
            Copy-Item -LiteralPath $file.FullName -Destination $target
            $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant() -cne $hash) { throw 'task189_host_copy' }
            $hostManifest += [pscustomobject]@{path=$relative;sha256=$hash;bytes=$file.Length}
        }
        $hostReceipt = Get-Content -Raw -LiteralPath (Join-Path $hostEvidence 'receipt.json') | ConvertFrom-Json -Depth 50
        if ($hostReceipt.status -cne 'PASS' -or $hostReceipt.run_id -cne $RunId -or
            $hostReceipt.source_snapshot_sha256 -cne $sourceDigest -or
            $hostReceipt.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $hostReceipt.actual_workers -gt 12 -or $hostReceipt.host_launches -gt 3 -or
            $hostReceipt.actual_workers -lt 4 -or $hostReceipt.host_launches -lt 1 -or
            $hostReceipt.real_project_operations -ne 0) { throw 'task189_host_receipt' }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task189-host-export-manifest.json') -Value ([pscustomobject]@{
            schema='task189-host-export-v1';run_id=$RunId;source_snapshot_sha256=$sourceDigest;files=$hostManifest}) -MaximumBytes 2097152
    }
    if ($Selector -ceq 'focused-task189-maintenance') {
        $maintenanceRoot = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task189-maintenance')
        $maintenanceEvidence = Join-Path $state.Context.EvidenceRoot 'task189-maintenance'
        if (-not (Test-ValidationPathDescendant -Path $maintenanceRoot -Root $state.Context.RunRoot)) { throw 'task189_c_export_escape' }
        $maintenanceFiles = @(Get-ChildItem -LiteralPath $maintenanceRoot -Recurse -File)
        if ($maintenanceFiles.Count -eq 0 -or $maintenanceFiles.Count -gt 4096 -or ($maintenanceFiles | Measure-Object -Property Length -Sum).Sum -gt 268435456) { throw 'task189_c_export_bound' }
        $maintenanceManifest = @()
        foreach ($file in $maintenanceFiles) {
            if ($file.Length -gt 33554432) { throw 'task189_c_file_bound' }
            $relative = [IO.Path]::GetRelativePath($maintenanceRoot, $file.FullName)
            $target = Join-Path $maintenanceEvidence $relative
            $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
            Copy-Item -LiteralPath $file.FullName -Destination $target
            $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant() -cne $hash) { throw 'task189_c_copy' }
            $maintenanceManifest += [pscustomobject]@{path=$relative;sha256=$hash;bytes=$file.Length}
        }
        $maintenanceReceipt = Get-Content -Raw -LiteralPath (Join-Path $maintenanceEvidence 'receipt.json') | ConvertFrom-Json
        if ($maintenanceReceipt.status -cne 'PASS' -or $maintenanceReceipt.run_id -cne $RunId -or
            $maintenanceReceipt.source_snapshot_sha256 -cne $sourceDigest -or
            $maintenanceReceipt.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $maintenanceReceipt.actual_workers -ne 5 -or $maintenanceReceipt.successful_generations -ne 3 -or
            $maintenanceReceipt.real_project_operations -ne 0) { throw 'task189_c_receipt' }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task189-c-export-manifest.json') -Value ([pscustomobject]@{
            schema='task189-c-export-v1';run_id=$RunId;source_snapshot_sha256=$sourceDigest;files=$maintenanceManifest}) -MaximumBytes 2097152
    }
    if ($Selector -ceq 'focused-task189-formal-refresh') {
        $pageRoot = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task189-formal-refresh')
        $pageEvidence = Join-Path $state.Context.EvidenceRoot 'task189-formal-refresh'
        if (-not (Test-ValidationPathDescendant -Path $pageRoot -Root $state.Context.RunRoot)) { throw 'task189_export_escape' }
        $null = Assert-ValidationNoReparsePath -Path $pageRoot
        $pageFiles = @(Get-ChildItem -LiteralPath $pageRoot -Recurse -File)
        if ($pageFiles.Count -eq 0 -or $pageFiles.Count -gt 4096 -or ($pageFiles | Measure-Object -Property Length -Sum).Sum -gt 268435456) { throw 'task189_export_bound' }
        $pageManifest = @()
        foreach ($file in $pageFiles) {
            if ($file.Length -gt 33554432) { throw 'task189_export_file_bound' }
            $relative = [IO.Path]::GetRelativePath($pageRoot,$file.FullName)
            $target = Join-Path $pageEvidence $relative
            $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
            Copy-Item -LiteralPath $file.FullName -Destination $target
            $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant() -cne $hash) { throw 'task189_export_copy' }
            $pageManifest += [pscustomobject]@{path=$relative;bytes=$file.Length;sha256=$hash}
        }
        $pageReceipt = Get-Content -Raw -LiteralPath (Join-Path $pageEvidence 'receipt.json') | ConvertFrom-Json -Depth 50
        if ($pageReceipt.status -cne 'PASS' -or $pageReceipt.run_id -cne $RunId -or $pageReceipt.source_snapshot_sha256 -cne $sourceDigest -or $pageReceipt.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256']) { throw 'task189_receipt_binding' }
        if ($pageReceipt.passed -ne 10 -or $pageReceipt.actual_workers -ne 17 -or $pageReceipt.real_sample_reads -ne 0 -or $pageReceipt.queue_acknowledgements -ne 0 -or $pageReceipt.freshness_enabled -ne $false -or $pageReceipt.worker_binary_sha256 -cne (Get-FileHash -LiteralPath $state.HarnessEnvironment['RESDB_TASK189_PRODUCTION_DLL'] -Algorithm SHA256).Hash.ToLowerInvariant()) { throw 'task189_control_receipt_binding' }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task189-export-manifest.json') -Value ([pscustomobject]@{schema='task189-export-v1';run_id=$RunId;source_snapshot_sha256=$sourceDigest;files=$pageManifest}) -MaximumBytes 2097152
    }
    if ($Selector -ceq 'focused-task186-p2-bounded-query') {
        $p2Root = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task186-p2-bounded-query')
        $p2Evidence = Join-Path $state.Context.EvidenceRoot 'task186-p2-bounded-query'
        if (-not (Test-ValidationPathDescendant -Path $p2Root -Root $state.Context.RunRoot)) { throw 'p2_export_escape' }
        $null = Assert-ValidationNoReparsePath -Path $p2Root
        $p2Files = @(Get-ChildItem -LiteralPath $p2Root -Recurse -File | Sort-Object FullName)
        if ($p2Files.Count -eq 0 -or $p2Files.Count -gt 1024 -or ($p2Files | Measure-Object -Property Length -Sum).Sum -gt 201326592) { throw 'p2_export_bound' }
        $p2Manifest = @()
        foreach ($file in $p2Files) {
            $null = Assert-ValidationNoReparsePath -Path $file.FullName
            if ($file.Length -gt 33554432) { throw 'p2_export_file_bound' }
            $relative = [IO.Path]::GetRelativePath($p2Root,$file.FullName).Replace('\','/')
            $target = Join-Path $p2Evidence $relative
            $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
            Copy-Item -LiteralPath $file.FullName -Destination $target
            $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant() -cne $hash) { throw 'p2_export_copy_hash' }
            $p2Manifest += [pscustomobject]@{path=$relative;bytes=$file.Length;sha256=$hash}
        }
        $p2Receipt = Get-Content -Raw -LiteralPath (Join-Path $p2Evidence 'receipt.json') | ConvertFrom-Json -Depth 50
        if ($p2Receipt.status -cne 'PASS' -or $p2Receipt.run_id -cne $RunId -or $p2Receipt.passed -ne 9 -or
            ($p2Receipt.groups -join ',') -cne 'P2-01,P2-02,P2-03,P2-04,P2-05,P2-06,P2-07,P2-08,P2-09' -or
            $p2Receipt.provider_calls -ne 0 -or $p2Receipt.real_sample_reads -ne 0 -or
            $p2Receipt.source_snapshot_sha256 -cne $sourceDigest -or $p2Receipt.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256']) { throw 'p2_receipt_binding' }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task186-p2-export-manifest.json') -Value ([pscustomobject]@{schema='task186-p2-export-v1';run_id=$RunId;source_snapshot_sha256=$sourceDigest;files=$p2Manifest}) -MaximumBytes 2097152
    }
    if ($Selector -ceq 'focused-task186-p3a-generated-pipe') {
        $p3aRoot = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task186-p3a-generated-pipe')
        $p3aEvidence = Join-Path $state.Context.EvidenceRoot 'task186-p3a-generated-pipe'
        if (-not (Test-ValidationPathDescendant -Path $p3aRoot -Root $state.Context.RunRoot)) { throw 'p3a_export_escape' }
        $null = Assert-ValidationNoReparsePath -Path $p3aRoot
        $p3aFiles = @(Get-ChildItem -LiteralPath $p3aRoot -Recurse -File | Sort-Object FullName)
        if ($p3aFiles.Count -eq 0 -or $p3aFiles.Count -gt 1024 -or ($p3aFiles | Measure-Object -Property Length -Sum).Sum -gt 201326592) { throw 'p3a_export_bound' }
        $p3aManifest = @()
        foreach ($file in $p3aFiles) {
            $null = Assert-ValidationNoReparsePath -Path $file.FullName
            if ($file.Length -gt 33554432) { throw 'p3a_export_file_bound' }
            $relative = [IO.Path]::GetRelativePath($p3aRoot,$file.FullName).Replace('\','/')
            $target = Join-Path $p3aEvidence $relative
            $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
            Copy-Item -LiteralPath $file.FullName -Destination $target
            $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant() -cne $hash) { throw 'p3a_export_copy_hash' }
            $p3aManifest += [pscustomobject]@{path=$relative;bytes=$file.Length;sha256=$hash}
        }
        $p3aReceipt = Get-Content -Raw -LiteralPath (Join-Path $p3aEvidence 'receipt.json') | ConvertFrom-Json -Depth 50
        if ($p3aReceipt.status -cne 'PASS' -or $p3aReceipt.run_id -cne $RunId -or $p3aReceipt.passed -ne 9 -or
            ($p3aReceipt.groups -join ',') -cne 'P3A-01,P3A-02,P3A-03,P3A-04,P3A-05,P3A-06,P3A-07,P3A-08,P3A-09' -or
            $p3aReceipt.provider_calls -ne 0 -or $p3aReceipt.real_sample_reads -ne 0 -or
            $p3aReceipt.source_snapshot_sha256 -cne $sourceDigest -or $p3aReceipt.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256']) { throw 'p3a_receipt_binding' }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task186-p3a-export-manifest.json') -Value ([pscustomobject]@{schema='task186-p3a-export-v1';run_id=$RunId;source_snapshot_sha256=$sourceDigest;files=$p3aManifest}) -MaximumBytes 2097152
    }
    if ($Selector -ceq 'focused-task186-p3b-actual-worker') {
        $p3bRoot = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task186-p3b-actual-worker')
        $p3bEvidence = Join-Path $state.Context.EvidenceRoot 'task186-p3b-actual-worker'
        if (-not (Test-ValidationPathDescendant -Path $p3bRoot -Root $state.Context.RunRoot)) { throw 'p3b_export_escape' }
        $null = Assert-ValidationNoReparsePath -Path $p3bRoot
        $p3bFiles = @(Get-ChildItem -LiteralPath $p3bRoot -Recurse -File | Sort-Object FullName)
        if ($p3bFiles.Count -eq 0 -or $p3bFiles.Count -gt 1024 -or ($p3bFiles | Measure-Object -Property Length -Sum).Sum -gt 201326592) { throw 'p3b_export_bound' }
        $p3bManifest = @()
        foreach ($file in $p3bFiles) {
            $null = Assert-ValidationNoReparsePath -Path $file.FullName
            if ($file.Length -gt 33554432) { throw 'p3b_export_file_bound' }
            $relative = [IO.Path]::GetRelativePath($p3bRoot,$file.FullName).Replace('\','/')
            $target = Join-Path $p3bEvidence $relative
            $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
            Copy-Item -LiteralPath $file.FullName -Destination $target
            $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            if ((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant() -cne $hash) { throw 'p3b_export_copy_hash' }
            $p3bManifest += [pscustomobject]@{path=$relative;bytes=$file.Length;sha256=$hash}
        }
        $p3bReceipt = Get-Content -Raw -LiteralPath (Join-Path $p3bEvidence 'receipt.json') | ConvertFrom-Json -Depth 50
        if ($p3bReceipt.status -cne 'PASS' -or $p3bReceipt.run_id -cne $RunId -or $p3bReceipt.passed -ne 8 -or
            ($p3bReceipt.groups -join ',') -cne 'P3B-01,P3B-02,P3B-03,P3B-04,P3B-05,P3B-06,P3B-07,P3B-08' -or
            $p3bReceipt.provider_calls -ne 8 -or $p3bReceipt.real_sample_reads -ne 0 -or
            $p3bReceipt.source_snapshot_sha256 -cne $sourceDigest -or $p3bReceipt.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256']) { throw 'p3b_receipt_binding' }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task186-p3b-export-manifest.json') -Value ([pscustomobject]@{schema='task186-p3b-export-v1';run_id=$RunId;source_snapshot_sha256=$sourceDigest;files=$p3bManifest}) -MaximumBytes 2097152
    }
    if ($Selector -ceq 'focused-task186-d4-real-input') {
        $d4Evidence = Join-Path $state.Context.EvidenceRoot 'task186-d4-real-input'
        $d4Roots = @((Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task186-d4-real-input')))
        foreach ($d4Root in $d4Roots) {
            if (-not (Test-ValidationPathDescendant -Path $d4Root -Root $state.Context.RunRoot) -or
                -not (Test-Path -LiteralPath $d4Root -PathType Container)) { throw 'task186_d4_export_root_missing_or_escape' }
        }
        $d4SourceFiles = @(Get-ChildItem -LiteralPath $d4Roots[0] -Recurse -File)
        if ($d4SourceFiles.Count -eq 0 -or $d4SourceFiles.Count -gt 768 -or
            ($d4SourceFiles | Measure-Object -Property Length -Sum).Sum -gt 134217728) { throw 'task186_d4_export_preflight_bound' }
        $null = New-Item -ItemType Directory -Path $d4Evidence -Force
        $d4Files = @()
        foreach ($d4Root in $d4Roots) {
            foreach ($file in @(Get-ChildItem -LiteralPath $d4Root -Recurse -File | Sort-Object FullName)) {
                $null = Assert-ValidationNoReparsePath -Path $file.FullName
                if ($file.Length -gt 4194304) { throw 'task186_d4_export_file_bound' }
                $relative = [IO.Path]::GetRelativePath($d4Root, $file.FullName).Replace('\', '/')
                $target = Join-Path $d4Evidence $relative
                $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
                Copy-Item -LiteralPath $file.FullName -Destination $target
                $sourceHash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
                $targetHash = (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant()
                if ((Get-Item -LiteralPath $target).Length -ne $file.Length -or $targetHash -cne $sourceHash) { throw 'task186_d4_export_copy_mismatch' }
                $d4Files += [pscustomobject]@{ path=$relative; bytes=$file.Length; sha256=$targetHash }
            }
        }
        if ($d4Files.Count -eq 0 -or $d4Files.Count -gt 768) { throw 'task186_d4_export_file_count' }
        foreach ($required in @('material/default.json','material/candidate.json','material/comparison.json','material/query-first.json','material/query-reopened.json','material/response.json',
            'animation/default.json','animation/candidate.json','animation/comparison.json','animation/query-first.json','animation/query-reopened.json','animation/response.json',
            'input-before.json','input-after.json','publication/active-generation.json','publication/generations/g1/generation.json','publication/generations/g1/resdb.sqlite','candidate.sqlite')) {
            if (-not (Test-Path -LiteralPath (Join-Path $d4Evidence $required) -PathType Leaf)) { throw ('task186_d4_required_export_missing:' + $required) }
        }
        $d4ReceiptPath = Join-Path $d4Evidence 'receipt.json'
        if (-not (Test-Path -LiteralPath $d4ReceiptPath -PathType Leaf)) { throw 'task186_d4_receipt_missing' }
        $d4Receipt = Get-Content -Raw -LiteralPath $d4ReceiptPath -Encoding UTF8 | ConvertFrom-Json -Depth 50
        $expectedD4Ids = @('D4-01','D4-02','D4-03','D4-04','D4-05','D4-06')
        if (@($d4Receipt.controls).Count -ne 6 -or ($d4Receipt.controls.id -join ',') -cne ($expectedD4Ids -join ',') -or
            @($d4Receipt.controls | Where-Object { $_.status -cne 'PASS' }).Count -ne 0) { throw 'task186_d4_controls_incomplete' }
        if ($d4Receipt.status -cne 'PASS' -or $d4Receipt.run_id -cne $RunId -or
            $d4Receipt.passed -ne 6 -or ($d4Receipt.control_ids -join ',') -cne ($expectedD4Ids -join ',') -or
            $d4Receipt.query_schema -cne 'resdb-resource-base-query-v1' -or $d4Receipt.mode -cne 'BaseOnly' -or
            $d4Receipt.freshness -cne 'not_observed' -or $d4Receipt.provider_calls -ne 4 -or
            $d4Receipt.sealed_external_project_reads -ne 0 -or $d4Receipt.enrichment_job_created -ne $false -or
            $d4Receipt.legacy_fallback_used -ne $false -or $d4Receipt.event_object_reference_samples -cne 'DEFERRED_BY_USER' -or
            $d4Receipt.source_snapshot_sha256 -cne $sourceDigest -or
            $d4Receipt.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256']) {
            throw 'task186_d4_receipt_identity_or_completeness'
        }
        $d4Bytes = ($d4Files | Measure-Object -Property bytes -Sum).Sum
        if ($d4Bytes -gt 134217728) { throw 'task186_d4_export_total_bound' }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task186-d4-real-input-manifest.json') -Value ([pscustomobject]@{
            schema='task186-d4-real-input-export-v1'; validated=$true; run_id=$RunId
            source_snapshot_sha256=$sourceDigest
            harness_build_sha256=$state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256']
            production_build_sha256=$state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']
            files=$d4Files
        }) -MaximumBytes 2097152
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
    if ($Selector -ceq 'focused-task184-material-controls') {
        $materialControls = Get-Content -LiteralPath (Join-Path $semanticEvidence 'task184-controls.json') -Raw -Encoding UTF8 | ConvertFrom-Json -Depth 100
        if ($materialControls.status -cne 'PASS' -or $materialControls.passed -ne 6 -or
            $materialControls.provider_calls -ne 2 -or $materialControls.real_sample_reads -ne 0 -or
            @($materialControls.checks | Where-Object { -not $_.passed }).Count -ne 0) {
            throw 'task184_material_controls_incomplete'
        }
    }
    if ($Selector -ceq 'focused-resource-semantic-boundary') {
        $semanticPlanPath = Join-Path $semanticEvidence 'plan.json'
        $semanticDetailPath = Join-Path $semanticEvidence 'detail.json'
        $semanticPlan = Get-Content -LiteralPath $semanticPlanPath -Raw -Encoding UTF8 | ConvertFrom-Json -Depth 100
        $semanticDetail = Get-Content -LiteralPath $semanticDetailPath -Raw -Encoding UTF8 | ConvertFrom-Json -Depth 100
        $semanticCaseIds = @('A01','A02','A03','A04','A05','A06','A07','A08','A09','A10',
            'M01','M02','M03','M04','M05','M06','M07','M08','M09','M10','M11','M12',
            'M13','M14','M15','M16','M17',
            'I01','I02','I03','I04','I05','I06','I07','I08','D01','D02')
        if ($semanticPlan.schema -cne 'task179-plan-v1' -or $semanticPlan.expected_calls -ne 82 -or
            $semanticPlan.imported -ne 0 -or @($semanticPlan.fixtures).Count -ne 82 -or
            ($semanticPlan.expected_cases -join ',') -cne ($semanticCaseIds -join ',') -or
            $semanticDetail.schema -cne 'task179-semantic-detail-v2' -or -not $semanticDetail.complete -or
            $semanticDetail.expected_case_count -ne 37 -or $semanticDetail.expected_call_count -ne 82 -or
            $semanticDetail.executed -ne 82 -or $semanticDetail.imported -ne 0 -or @($semanticDetail.pending).Count -ne 0 -or
            @($semanticDetail.rows).Count -ne 82 -or
            $semanticDetail.source_snapshot_sha256 -cne $sourceDigest -or
            $semanticDetail.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
            $semanticDetail.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $semanticDetail.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) {
            throw 'semantic_detail_identity_or_completeness'
        }
        $semanticKeys = @()
        foreach ($semanticRow in $semanticDetail.rows) {
            $semanticKey = $semanticRow.case_id + '/' + $semanticRow.subcontrol
            $semanticKeys += $semanticKey
            $semanticFixture = @($semanticPlan.fixtures | Where-Object {
                $_.Case -ceq $semanticRow.case_id -and $_.Control -ceq $semanticRow.subcontrol
            })
            $semanticInputHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData(
                [Text.Encoding]::UTF8.GetBytes($semanticRow.fixture_text))).ToLowerInvariant()
            if ($semanticFixture.Count -ne 1 -or $semanticFixture[0].Yaml -cne $semanticRow.fixture_text -or
                $semanticInputHash -cne $semanticRow.fixture_sha256 -or $semanticRow.expected_identity.SourceHash -cne $semanticInputHash -or
                -not $semanticRow.passed -or $null -ne $semanticRow.error -or
                $semanticRow.actual.Status -cne $semanticRow.expected.Status -or
                $semanticRow.actual.Reason -cne $semanticRow.expected.Reason -or
                $semanticRow.actual.CanCommit -ne $semanticRow.expected.can_commit -or
                $semanticRow.actual.ProviderSuccess -ne $semanticRow.expected.can_commit -or
                $semanticRow.actual.Terminal -cne $(if ($semanticRow.expected.can_commit) { 'FileCompleted' } else { 'FileFailed' }) -or
                $semanticRow.actual.EnrichmentJobCreated -ne $false -or
                ($semanticRow.actual.ObservedFacts | ConvertTo-Json -Depth 80 -Compress) -cne ($semanticRow.expected.facts | ConvertTo-Json -Depth 80 -Compress) -or
                ($semanticRow.actual.DeferredFields | ConvertTo-Json -Depth 80 -Compress) -cne ($semanticRow.expected.deferred_fields | ConvertTo-Json -Depth 80 -Compress) -or
                ($semanticRow.actual.Identity | ConvertTo-Json -Depth 80 -Compress) -cne ($semanticRow.actual_identity | ConvertTo-Json -Depth 80 -Compress)) {
                throw ('semantic_row_binding_or_difference:' + $semanticKey)
            }
            if (($semanticRow.expected.can_commit -and
                ($semanticRow.actual.Facts | ConvertTo-Json -Depth 80 -Compress) -cne ($semanticRow.expected.facts | ConvertTo-Json -Depth 80 -Compress)) -or
                (-not $semanticRow.expected.can_commit -and @($semanticRow.actual.Facts).Count -ne 0)) {
                throw ('semantic_publishable_facts_difference:' + $semanticKey)
            }
            $semanticRawPath = Join-Path $semanticEvidence ($semanticRow.case_id + '-' + $semanticRow.subcontrol + '.raw.json')
            $null = Assert-ValidationNoReparsePath -Path $semanticRawPath
            $semanticRaw = Get-Content -LiteralPath $semanticRawPath -Raw -Encoding UTF8 | ConvertFrom-Json -Depth 100
            if ($null -ne $semanticRaw.raw_error -or
                ($semanticRaw.actual | ConvertTo-Json -Depth 80 -Compress) -cne ($semanticRow.actual | ConvertTo-Json -Depth 80 -Compress)) {
                throw ('semantic_raw_binding:' + $semanticKey)
            }
        }
        if (@($semanticKeys | Sort-Object -Unique).Count -ne 82 -or
            (($semanticPlan.fixtures | ForEach-Object { $_.Case + '/' + $_.Control }) -join ',') -cne ($semanticKeys -join ',')) {
            throw 'semantic_subcontrol_set'
        }
        $semanticHashes = @(Get-ChildItem -LiteralPath $semanticEvidence -File | Sort-Object Name | ForEach-Object {
            [pscustomobject]@{name=$_.Name;sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant();bytes=$_.Length}
        })
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'semantic-detail-manifest.json') -Value ([pscustomobject]@{
            schema='task179-export-validation-v1';validated=$true;executed=58;imported=0;files=$semanticHashes
        }) -MaximumBytes 1048576
    }
    if ($Selector -ceq 'focused-task186-base-behavior-controls') {
        $behaviorIds = @('B01','B02','B03','B04','B05','B06','B07','B08','B09','B10')
        $behaviorSubIds = @('B03-a','B03-b','B03-c','B05-guid','B05-path')
        $behaviorReportPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task186-base-behavior-controls.json')
        $behaviorPlanPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/behavior-plan.json')
        $behaviorExportPath = Join-Path $baseEvidence 'task186-base-behavior-controls.json'
        $behaviorPlanExport = Join-Path $baseEvidence 'behavior-plan.json'
        $behavior = Get-Content -LiteralPath $behaviorReportPath -Raw | ConvertFrom-Json -Depth 80
        $behaviorPlan = Get-Content -LiteralPath $behaviorPlanPath -Raw | ConvertFrom-Json -Depth 80
        if ($behavior.schema -cne 'task186-base-behavior-controls-v1' -or
            $behavior.total -ne 10 -or $behavior.passed -ne 10 -or $behavior.imported -ne 0 -or
            ($behavior.control_ids -join ',') -cne ($behaviorIds -join ',') -or
            (($behavior.controls | ForEach-Object { $_.id }) -join ',') -cne ($behaviorIds -join ',') -or
            @($behavior.controls).Count -ne 10 -or @($behavior.pending).Count -ne 0 -or $null -ne $behavior.first_failure -or
            ($behavior.subcontrol_ids -join ',') -cne ($behaviorSubIds -join ',') -or
            ($behavior.completed_subcontrol_ids -join ',') -cne ($behaviorSubIds -join ',') -or
            @($behavior.controls | Where-Object { $_.passed -ne $true }).Count -ne 0 -or
            $behaviorPlan.schema -cne 'task186-base-behavior-plan-v1' -or
            ($behaviorPlan.control_ids -join ',') -cne ($behaviorIds -join ',') -or
            ($behaviorPlan.subcontrol_ids -join ',') -cne ($behaviorSubIds -join ',') -or
            $behaviorPlan.child_process_count -ne 0 -or $behaviorPlan.imported -ne 0 -or
            $behaviorPlan.stop_on_first_unexpected_failure -ne $true -or
            $behaviorPlan.publication_rejection -cne 'resource_base_hash_missing' -or
            $behavior.plan_sha256 -cne (Get-FileHash -LiteralPath $behaviorPlanExport -Algorithm SHA256).Hash.ToLowerInvariant()) {
            throw 'task186_behavior_report_invalid'
        }
        foreach ($bound in @($behavior, $behaviorPlan)) {
            if ($bound.source_snapshot_sha256 -cne $sourceDigest -or
                $bound.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                $bound.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) {
                throw 'task186_behavior_build_binding_invalid'
            }
        }
        foreach ($pair in @(@($behaviorReportPath,$behaviorExportPath),@($behaviorPlanPath,$behaviorPlanExport))) {
            if ((Get-FileHash -LiteralPath $pair[0] -Algorithm SHA256).Hash -cne (Get-FileHash -LiteralPath $pair[1] -Algorithm SHA256).Hash) {
                throw 'task186_behavior_export_drift'
            }
        }
        function Assert-BehaviorJsonEqual($Actual, $Expected, [string] $Reason) {
            if ((ConvertTo-Json -InputObject $Actual -Depth 80 -Compress) -cne (ConvertTo-Json -InputObject $Expected -Depth 80 -Compress)) {
                throw ('task186_behavior_payload_' + $Reason)
            }
        }
        function Assert-BehaviorSnapshot($Snapshot, $Expected, $Messages) {
            if ($Snapshot.schema_version -ne 18602 -or $Snapshot.project_id -cne 'task186-generated-project' -or
                $Snapshot.instance_id -cne 'task186-generated-instance' -or $Snapshot.config_hash -cne ('0' * 64) -or
                $Snapshot.build_epoch -cne 'task186-build-epoch' -or $Snapshot.watermark_state -cne 'not_observed' -or
                $Snapshot.scope_kind -cne 'isolated_validation' -or $Snapshot.candidate_status -cne 'valid_complete' -or
                $Snapshot.logical_content_sha256 -cnotmatch '^[0-9a-f]{64}$') { throw 'task186_behavior_snapshot_header' }
            Assert-BehaviorJsonEqual @($Snapshot.expected) @($Expected | ForEach-Object { [pscustomobject]@{identity=$_.identity} }) 'expected_scope'
            Assert-BehaviorJsonEqual @($Snapshot.results) @($Messages | Where-Object { $_.type -ceq 'ResourceBaseResultMessage' } | ForEach-Object { $_.payload.value }) 'snapshot_results'
            Assert-BehaviorJsonEqual @($Snapshot.facts) @($Expected | ForEach-Object { $_.facts }) 'snapshot_facts'
            Assert-BehaviorJsonEqual @($Snapshot.diagnostics) @($Expected | ForEach-Object { $_.diagnostics }) 'snapshot_diagnostics'
            Assert-BehaviorJsonEqual @($Snapshot.deferred_fields) @($Expected | ForEach-Object { $_.deferred_fields }) 'snapshot_deferred'
        }
        function Assert-BehaviorIsolation($Isolation) {
            if ($Isolation.candidate_status -ceq 'valid_complete' -or $Isolation.hash_missing -ne $true -or
                $Isolation.empty_rejection -cne 'resource_base_hash_missing' -or $Isolation.active_rejection -cne 'resource_base_hash_missing' -or
                $Isolation.empty_active_unavailable -ne $true -or @($Isolation.empty_entries).Count -ne 0 -or
                $Isolation.active_before -cne 'g1' -or $Isolation.active_after -cne 'g1' -or @($Isolation.before_entries).Count -lt 4) {
                throw 'task186_behavior_isolation_invalid'
            }
            Assert-BehaviorJsonEqual @($Isolation.before_entries) @($Isolation.after_entries) 'publication_tree'
            Assert-BehaviorJsonEqual @($Isolation.expected) @($behaviorPlan.normal_expected) 'guard_plan'
            Assert-BehaviorJsonEqual @($Isolation.held_actual) @($behaviorPlan.normal_expected) 'guard_held'
            Assert-BehaviorJsonEqual @($Isolation.reopened_actual) @($behaviorPlan.normal_expected) 'guard_reopened'
            foreach ($file in @('active-generation.json','generations/g1/resdb.sqlite')) {
                $entry = @($Isolation.before_entries | Where-Object { $_.path -ceq $file })
                if ($entry.Count -ne 1 -or $entry[0].sha256 -cnotmatch '^[0-9a-f]{64}$') { throw 'task186_behavior_guard_hash_missing' }
            }
            if (@($Isolation.after_entries | Where-Object { $_.path -cmatch '(^|/)g2(/|$)' }).Count -ne 0) { throw 'task186_behavior_g2_visible' }
        }
        $normalExpected = @($behaviorPlan.normal_expected)
        $zeroExpected = @($behaviorPlan.zero_expected)
        if ($normalExpected.Count -ne 2 -or @($normalExpected[0].facts).Count -ne 3 -or @($normalExpected[1].facts).Count -ne 2 -or
            $normalExpected[0].facts[0].target_guid -cne $normalExpected[0].facts[1].target_guid -or
            $normalExpected[0].facts[0].ordinal -eq $normalExpected[0].facts[1].ordinal -or
            $normalExpected[0].facts[0].document_stripped -ne $false -or $normalExpected[0].facts[1].document_stripped -ne $true -or
            $null -ne $normalExpected[0].facts[2].document_stripped -or $null -ne $normalExpected[0].facts[2].serialized_type -or
            $normalExpected[0].facts[0].meta_first_name -cne '<NULL>' -or $zeroExpected.Count -ne 3 -or
            $null -ne $zeroExpected[0].descriptor_identity -or $null -eq $zeroExpected[1].descriptor_identity -or
            @($zeroExpected[1].deferred_fields).Count -ne 0 -or @($zeroExpected[2].deferred_fields).Count -ne 2 -or
            @($zeroExpected | Where-Object { @($_.facts).Count -ne 0 -or @($_.diagnostics).Count -ne 2 -or $_.status -cne 'Complete' }).Count -ne 0 -or
            @($normalExpected | Where-Object { @($_.diagnostics).Count -ne 2 -or @($_.deferred_fields).Count -ne 2 -or $null -eq $_.descriptor_identity }).Count -ne 0) {
            throw 'task186_behavior_fixture_dimensions'
        }
        $b01 = @($behavior.controls)[0].detail
        if ($b01.active_unavailable -ne $true -or @($b01.publication_entries).Count -ne 0) { throw 'task186_behavior_b01_invalid' }
        Assert-BehaviorJsonEqual @($b01.expected) $normalExpected 'b01_plan'
        Assert-BehaviorSnapshot $b01.snapshot $normalExpected $behaviorPlan.baseline_messages
        foreach ($index in @(1,2)) {
            $row = @($behavior.controls)[$index].detail
            $expected = if ($index -eq 1) { $normalExpected } else { $zeroExpected }
            $messages = if ($index -eq 1) { $behaviorPlan.baseline_messages } else { $behaviorPlan.zero_messages }
            Assert-BehaviorJsonEqual @($row.expected) @($expected) 'roundtrip_plan'
            Assert-BehaviorJsonEqual @($row.first_actual) @($expected) 'roundtrip_first'
            Assert-BehaviorJsonEqual @($row.reopened_actual) @($expected) 'roundtrip_reopened'
            Assert-BehaviorSnapshot $row.candidate_snapshot $expected $messages
            Assert-BehaviorSnapshot $row.published_snapshot $expected $messages
            if ($row.candidate_snapshot.logical_content_sha256 -cne $row.published_snapshot.logical_content_sha256) { throw 'task186_behavior_roundtrip_hash' }
        }
        $zeroSubs = @($behavior.controls)[2].detail.subcontrols
        if ((($zeroSubs | ForEach-Object { $_.id }) -join ',') -cne 'B03-a,B03-b,B03-c') { throw 'task186_behavior_zero_subcontrols' }
        for ($index=0; $index -lt 3; $index++) {
            if ($zeroSubs[$index].passed -ne $true) { throw 'task186_behavior_zero_failed' }
            Assert-BehaviorJsonEqual $zeroSubs[$index].expected $zeroExpected[$index] 'zero_plan'
            Assert-BehaviorJsonEqual $zeroSubs[$index].actual $zeroExpected[$index] 'zero_actual'
        }
        $uniqueSubs = @($behavior.controls)[4].detail.subcontrols
        if ((($uniqueSubs | ForEach-Object { $_.id }) -join ',') -cne 'B05-guid,B05-path' -or @($uniqueSubs).Count -ne 2) { throw 'task186_behavior_unique_subcontrols' }
        for ($index=0; $index -lt 2; $index++) {
            $row = $uniqueSubs[$index]; $planned = @($behaviorPlan.uniqueness_inputs)[$index]
            $column = @('resource_base_expected.resource_guid','resource_base_expected.logical_path')[$index]
            $extended = @(1555,2067)[$index]
            if ($row.passed -ne $true -or $row.sqlite_error_code -ne 19 -or $row.sqlite_extended_error_code -ne $extended -or
                $row.constraint_column -cne $column -or -not $row.rejection.Contains(('UNIQUE constraint failed: ' + $column)) -or
                $row.expected_count -ne 1 -or $row.completion_rejection -cne 'resource_base_not_valid_complete') { throw 'task186_behavior_uniqueness_invalid' }
            Assert-BehaviorJsonEqual $row.baseline $planned.baseline 'unique_baseline'
            Assert-BehaviorJsonEqual $row.incoming $planned.incoming 'unique_incoming'
            $changed = @($row.baseline.PSObject.Properties | Where-Object { $_.Value -cne $row.incoming.($_.Name) } | ForEach-Object { $_.Name })
            if (($changed -join ',') -cne @('logical_path','resource_guid')[$index]) { throw 'task186_behavior_uniqueness_not_independent' }
            Assert-BehaviorIsolation $row.isolation
        }
        $negativeIds = @('B04','B06','B07','B08','B09','B10')
        if ((($behaviorPlan.negatives | ForEach-Object { $_.id }) -join ',') -cne ($negativeIds -join ',')) { throw 'task186_behavior_negative_plan' }
        foreach ($id in $negativeIds) {
            $row = @($behavior.controls | Where-Object { $_.id -ceq $id })[0].detail
            $planned = @($behaviorPlan.negatives | Where-Object { $_.id -ceq $id })[0]
            $errorCode = if ($id -ceq 'B06') { 'resource_base_result_identity_mismatch' } else { 'resource_base_not_valid_complete' }
            if ($row.rejection -cne $errorCode -or $planned.expected_rejection -cne $errorCode -or $row.changed_field -cne $planned.changed_field) { throw ('task186_behavior_rejection_' + $id) }
            Assert-BehaviorJsonEqual $row.baseline_result $planned.baseline_result 'negative_baseline'
            Assert-BehaviorJsonEqual $row.incoming_result $planned.incoming_result 'negative_incoming'
            if ($id -cne 'B06') {
                Assert-BehaviorJsonEqual @($row.actual_results) @($planned.messages | Where-Object { $_.type -ceq 'ResourceBaseResultMessage' } | ForEach-Object { $_.payload.value }) 'negative_persisted_result'
                Assert-BehaviorJsonEqual @($row.observed_facts) @($normalExpected | ForEach-Object { $_.facts }) 'negative_observed_facts'
            }
            if ($id -in @('B07','B08','B09','B10')) {
                $field = if ($id -ceq 'B10') { 'can_commit' } else { 'status' }
                $declared = if ($id -ceq 'B10') { 'CanCommit' } else { 'Status' }
                $changed = @($row.baseline_result.PSObject.Properties | Where-Object {
                    (ConvertTo-Json -InputObject $_.Value -Depth 20 -Compress) -cne (ConvertTo-Json -InputObject $row.incoming_result.($_.Name) -Depth 20 -Compress)
                } | ForEach-Object { $_.Name })
                if (($changed -join ',') -cne $field -or ($row.changed_fields -join ',') -cne $declared -or
                    $row.baseline_result.status -cne 'Complete' -or $row.baseline_result.can_commit -ne $true -or
                    @($row.observed_facts).Count -ne 5) { throw ('task186_behavior_single_field_' + $id) }
                if ($id -ceq 'B10') {
                    if ($row.incoming_result.can_commit -ne $false -or $row.incoming_result.status -cne 'Complete') { throw 'task186_behavior_can_commit' }
                } elseif ($row.incoming_result.status -cne @{B07='Unsupported';B08='Incomplete';B09='Invalid'}[$id] -or $row.incoming_result.can_commit -ne $true) { throw 'task186_behavior_status' }
            }
            Assert-BehaviorIsolation $row.isolation
        }
        $behaviorHashes = @('behavior-plan.json','task186-base-behavior-controls.json') | ForEach-Object {
            [pscustomobject]@{ name=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $baseEvidence $_) -Algorithm SHA256).Hash.ToLowerInvariant() }
        }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task186-base-behavior-control-manifest.json') -Value ([pscustomobject]@{
            schema='task186-base-behavior-export-v1';control_ids=$behaviorIds;control_count=10;passed=10;imported=0;pending=0;first_failure=$null
            subcontrol_ids=$behaviorSubIds;subcontrol_count=5;subcontrol_passed=5;validated=$true;files=@($behaviorHashes)
            source_snapshot_sha256=$sourceDigest;harness_build_sha256=$behavior.harness_build_sha256;production_build_sha256=$behavior.production_build_sha256
        }) -MaximumBytes 65536
    }
    if ($Selector -ceq 'focused-task186-draft-retirement') {
        $retirementExport = Join-Path $baseEvidence 'task186-draft-retirement-controls.json'
        $retirementOriginal = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task186-draft-retirement-controls.json')
        $retirement = Get-Content -LiteralPath $retirementExport -Raw | ConvertFrom-Json -Depth 40
        $retirementPlan = Get-Content -LiteralPath (Join-Path $baseEvidence 'draft-retirement-plan.json') -Raw | ConvertFrom-Json -Depth 40
        $retirementCode = 'task186_draft_entry_retired_use_focused_groups'
        if ($retirement.schema -cne 'task186-draft-retirement-controls-v1' -or
            ($retirement.control_ids -join ',') -cne 'D01,D02' -or $retirement.total -ne 2 -or $retirement.passed -ne 2 -or
            $retirement.imported -ne 0 -or @($retirement.pending).Count -ne 0 -or $null -ne $retirement.first_failure -or
            (($retirement.controls | ForEach-Object {$_.id}) -join ',') -cne 'D01,D02' -or @($retirement.controls).Count -ne 2 -or
            $retirement.source_snapshot_sha256 -cne $sourceDigest -or
            $retirement.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $retirement.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
            $retirementPlan.schema -cne 'task186-draft-retirement-plan-v1' -or ($retirementPlan.control_ids -join ',') -cne 'D01,D02,D03' -or
            (($retirementPlan.program_inputs | ForEach-Object {$_.id}) -join ',') -cne 'D01,D02' -or
            $retirementPlan.expected_exit_code -ne 1 -or $retirementPlan.expected_rejection -cne $retirementCode -or
            $retirementPlan.launcher_control -cne 'D03' -or $retirementPlan.child_process_count -ne 0 -or $retirementPlan.imported -ne 0 -or
            $retirementPlan.stop_on_first_unexpected_failure -ne $true -or
            ($retirementPlan.excluded_base_control_ids -join ',') -cne 'B01,B02,B03,B04,B05,B06,B07,B08,B09,B10' -or
            (Get-FileHash -LiteralPath $retirementOriginal -Algorithm SHA256).Hash -cne (Get-FileHash -LiteralPath $retirementExport -Algorithm SHA256).Hash) {
            throw 'task186_retirement_report_invalid'
        }
        foreach ($retirementRow in $retirement.controls) {
            if ($retirementRow.passed -ne $true -or $retirementRow.exit_code -ne 1 -or $retirementRow.rejection -cne $retirementCode -or
                $retirementRow.probe_created -ne $false -or $retirementRow.legacy_report_count -ne 0 -or
                -not $retirementRow.error.StartsWith('System.InvalidOperationException: ' + $retirementCode,[StringComparison]::Ordinal)) {
                throw 'task186_retirement_program_rejection_invalid'
            }
        }
        $retirementProbe = Join-Path $state.Context.RunRoot 'retired-launcher-must-not-exist'
        $retirementLauncherPath = Join-Path $baseEvidence 'draft-launcher-retirement.json'
        $retirementLauncher = [ordered]@{
            schema='task186-draft-launcher-retirement-v1';id='D03';passed=$false;first_failure=$null
            retired_selector='focused-task186-base-snapshot';expected_rejection=$retirementCode;rejection=$null
            probe_created=$false;legacy_export_schema_absent=$false;draft_executor_absent=$false
            source_snapshot_sha256=$sourceDigest;child_process_count=0
        }
        Write-ValidationAtomicJson -Path $retirementLauncherPath -Value $retirementLauncher -MaximumBytes 65536
        try {
            if (Test-Path -LiteralPath $retirementProbe) { throw 'task186_retirement_launcher_probe_exists' }
            $retirementObserved = $null
            try {
                # Same-process invocation tests the actual pre-Common guard;
                # the rejected call must not allocate a second toolchain.
                & $PSCommandPath -Selector focused-task186-base-snapshot -ValidationRoot $retirementProbe -ProjectRoot $retirementProbe -RunId retired-probe
            } catch { $retirementObserved = $_.Exception.Message }
            if ($retirementObserved -cne $retirementCode -or (Test-Path -LiteralPath $retirementProbe)) {
                throw 'task186_retirement_launcher_rejection_invalid'
            }
            $retirementRunnerText = [IO.File]::ReadAllText($PSCommandPath)
            $retirementTestText = [IO.File]::ReadAllText((Join-Path $script:ProjectServiceRepositoryRoot 'Packages/com.rice.unity-resdb/Tools~/project-service-poc/src/UnityResDB.ProjectService.Poc/Task186BaseSnapshotContractTests.cs'))
            if ($retirementRunnerText.Contains('task186-base-' + 'control-export-v1') -or
                $retirementTestText.Contains('internal static int Run(ProjectServicePaths paths)') -or
                $retirementTestText.Contains('private static readonly string[] ControlIds')) {
                throw 'task186_retirement_old_gate_or_executor_remains'
            }
            $retirementLauncher.rejection=$retirementObserved
            $retirementLauncher.legacy_export_schema_absent=$true
            $retirementLauncher.draft_executor_absent=$true
            $retirementLauncher.passed=$true
        } catch {
            $retirementLauncher.first_failure=$_.Exception.Message
            Write-ValidationAtomicJson -Path $retirementLauncherPath -Value $retirementLauncher -MaximumBytes 65536
            throw
        }
        Write-ValidationAtomicJson -Path $retirementLauncherPath -Value $retirementLauncher -MaximumBytes 65536
        $retirementHashes = @('draft-retirement-plan.json','task186-draft-retirement-controls.json','draft-launcher-retirement.json') | ForEach-Object {
            [pscustomobject]@{name=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $baseEvidence $_) -Algorithm SHA256).Hash.ToLowerInvariant()}
        }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task186-draft-retirement-manifest.json') -Value ([pscustomobject]@{
            schema='task186-draft-retirement-export-v1';control_ids=@('D01','D02','D03');control_count=3;passed=3;imported=0;pending=0
            validated=$true;excluded_base_control_ids=@('B01','B02','B03','B04','B05','B06','B07','B08','B09','B10');files=@($retirementHashes)
        }) -MaximumBytes 65536
    }
    if ($Selector -ceq 'focused-task186-base-publisher-faults') {
        $publisherIds = @('P01','P02','P03','P04')
        $publisherPoints = @('AfterCandidateCopy','BeforeGenerationCommit','AfterGenerationCommit','AfterActivePointerTempWrite')
        $publisherOriginalRoot = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId)
        $publisherReport = Get-Content -LiteralPath (Join-Path $baseEvidence 'task186-base-publisher-controls.json') -Raw | ConvertFrom-Json -Depth 80
        $publisherPlan = Get-Content -LiteralPath (Join-Path $baseEvidence 'publisher-plan.json') -Raw | ConvertFrom-Json -Depth 80
        $publisherArtifacts = @($publisherIds | ForEach-Object {
            $prefix = $_.ToLowerInvariant()
            @('g1.sqlite','g2.sqlite','active-before.json','active-after.json','g2-manifest.json') | ForEach-Object { $prefix + '-' + $_ }
        }) + @('p04-active-temp.json')
        if ($publisherReport.schema -cne 'task186-base-publisher-controls-v2' -or $publisherPlan.schema -cne 'task186-base-publisher-plan-v2' -or
            $publisherReport.total -ne 4 -or $publisherReport.passed -ne 4 -or $publisherReport.imported -ne 0 -or
            @($publisherReport.pending).Count -ne 0 -or $null -ne $publisherReport.first_failure -or
            ($publisherReport.control_ids -join ',') -cne ($publisherIds -join ',') -or ($publisherPlan.control_ids -join ',') -cne ($publisherIds -join ',') -or
            (($publisherReport.controls | ForEach-Object { $_.id }) -join ',') -cne ($publisherIds -join ',') -or
            (($publisherPlan.controls | ForEach-Object { $_.id }) -join ',') -cne ($publisherIds -join ',') -or
            @($publisherReport.controls).Count -ne 4 -or @($publisherPlan.controls).Count -ne 4 -or
            $publisherPlan.child_process_count -ne 0 -or $publisherPlan.imported -ne 0 -or $publisherPlan.stop_on_first_unexpected_failure -ne $true -or
            ($publisherPlan.artifact_names -join ',') -cne ($publisherArtifacts -join ',') -or
            $publisherReport.plan_sha256 -cne (Get-FileHash -LiteralPath (Join-Path $baseEvidence 'publisher-plan.json') -Algorithm SHA256).Hash.ToLowerInvariant()) { throw 'task186_publisher_report_invalid' }
        foreach ($bound in @($publisherReport,$publisherPlan)) {
            if ($bound.source_snapshot_sha256 -cne $sourceDigest -or
                $bound.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                $bound.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'task186_publisher_build_binding' }
        }
        foreach ($name in @('publisher-plan.json','task186-base-publisher-controls.json') + $publisherArtifacts) {
            if ((Get-FileHash -LiteralPath (Join-Path $publisherOriginalRoot $name) -Algorithm SHA256).Hash -cne
                (Get-FileHash -LiteralPath (Join-Path $baseEvidence $name) -Algorithm SHA256).Hash) { throw 'task186_publisher_export_drift' }
        }
        function Assert-PublisherJsonEqual($Actual, $Expected, [string] $Reason) {
            if ((ConvertTo-Json -InputObject $Actual -Depth 80 -Compress) -cne (ConvertTo-Json -InputObject $Expected -Depth 80 -Compress)) {
                throw ('task186_publisher_payload_' + $Reason)
            }
        }
        function Assert-PublisherSnapshot($Snapshot, $Expected, $Messages) {
            if ($Snapshot.schema_version -ne 18602 -or $Snapshot.project_id -cne 'task186-generated-project' -or
                $Snapshot.instance_id -cne 'task186-generated-instance' -or $Snapshot.config_hash -cne ('0' * 64) -or
                $Snapshot.build_epoch -cne 'task186-build-epoch' -or $Snapshot.watermark_state -cne 'not_observed' -or
                $Snapshot.scope_kind -cne 'isolated_validation' -or $Snapshot.candidate_status -cne 'valid_complete' -or
                $Snapshot.logical_content_sha256 -cnotmatch '^[0-9a-f]{64}$') { throw 'task186_publisher_snapshot_header' }
            Assert-PublisherJsonEqual @($Snapshot.expected) @($Expected | ForEach-Object { [pscustomobject]@{identity=$_.identity} }) 'expected_scope'
            Assert-PublisherJsonEqual @($Snapshot.results) @($Messages | Where-Object { $_.type -ceq 'ResourceBaseResultMessage' } | ForEach-Object { $_.payload.value }) 'snapshot_results'
            foreach ($field in @('facts','diagnostics','deferred_fields')) {
                Assert-PublisherJsonEqual @($Snapshot.$field) @($Expected | ForEach-Object { $_.$field }) ('snapshot_' + $field)
            }
        }
        if (@($publisherPlan.expected_g1).Count -ne 2 -or @($publisherPlan.expected_g2).Count -ne 2) { throw 'task186_publisher_expected_count' }
        for ($resourceIndex=0; $resourceIndex -lt 2; $resourceIndex++) {
            $g1 = @($publisherPlan.expected_g1)[$resourceIndex]; $g2 = @($publisherPlan.expected_g2)[$resourceIndex]
            if ($g1.generation -cne 'g1' -or $g2.generation -cne 'g2' -or $g1.identity.resource_guid -cne $g2.identity.resource_guid -or
                $g1.identity.source_hash -ceq $g2.identity.source_hash -or $g1.facts[0].target_guid -ceq $g2.facts[0].target_guid -or
                @($g1.facts).Count -ne 1 -or @($g2.facts).Count -ne 1 -or @($g1.diagnostics).Count -ne 1 -or @($g2.diagnostics).Count -ne 1 -or
                @($g1.deferred_fields).Count -ne 1 -or @($g2.deferred_fields).Count -ne 1) { throw 'task186_publisher_fixture_dimensions' }
        }
        for ($index=0; $index -lt 4; $index++) {
            $row = @($publisherReport.controls)[$index]; $planned = @($publisherPlan.controls)[$index]; $visits = @($publisherPoints[0..$index])
            if ($planned.failure_point -cne $publisherPoints[$index] -or $row.failure_point -cne $planned.failure_point -or
                $planned.expected_exception -cne 'InjectedPublicationException' -or $row.exception_type -cne $planned.expected_exception -or
                $planned.expected_error -cne ('Injected publication failure at ' + $publisherPoints[$index] + '.') -or $row.rejection -cne $planned.expected_error -or
                ($planned.expected_visits -join ',') -cne ($visits -join ',') -or ($row.visits -join ',') -cne ($visits -join ',') -or
                $planned.expected_injection_count -ne 1 -or $row.injection_count -ne 1 -or $row.passed -ne $true -or
                $row.staging_count -ne @(1,1,0,0)[$index] -or $planned.expected_staging_count -ne $row.staging_count -or
                $row.g2_committed -ne ($index -ge 2) -or $planned.expected_g2_committed -ne $row.g2_committed -or
                $row.temp_count -ne @(0,0,0,1)[$index] -or $planned.expected_temp_count -ne $row.temp_count -or
                $row.active_before -cne 'g1' -or $row.active_after -cne 'g1' -or
                $row.active_before_sha256 -cnotmatch '^[0-9a-f]{64}$' -or $row.active_before_sha256 -cne $row.active_after_sha256 -or
                $row.g1_database_sha256 -cnotmatch '^[0-9a-f]{64}$' -or $row.g2_database_sha256 -cnotmatch '^[0-9a-f]{64}$' -or
                @($row.g2_identity_rejections).Count -ne 2 -or @($row.g2_identity_rejections | Where-Object { $_ -cne 'resource_identity_mismatch' }).Count -ne 0) { throw ('task186_publisher_control_' + $row.id) }
            Assert-PublisherJsonEqual @($row.expected_g1) @($publisherPlan.expected_g1) 'g1_plan'
            Assert-PublisherJsonEqual @($row.expected_g2) @($publisherPlan.expected_g2) 'g2_plan'
            foreach ($field in @('held_before','held_after','reopened_actual')) { Assert-PublisherJsonEqual @($row.$field) @($publisherPlan.expected_g1) $field }
            Assert-PublisherSnapshot $row.g1_snapshot $publisherPlan.expected_g1 $publisherPlan.g1_messages
            Assert-PublisherSnapshot $row.g2_snapshot $publisherPlan.expected_g2 $publisherPlan.g2_messages
            Assert-PublisherJsonEqual $row.persisted_g2_snapshot $row.g2_snapshot 'persisted_g2_snapshot'
            Assert-PublisherJsonEqual @($row.g1_tree_after) @($row.g1_tree_before) 'g1_tree'
            $prefix = $row.id.ToLowerInvariant()
            $expectedFiles = @('g1.sqlite','g2.sqlite','active-before.json','active-after.json','g2-manifest.json') | ForEach-Object { $prefix + '-' + $_ }
            if ($index -eq 3) { $expectedFiles += 'p04-active-temp.json' }
            if ((($row.files | ForEach-Object { $_.name }) -join ',') -cne ($expectedFiles -join ',')) { throw 'task186_publisher_row_files' }
            foreach ($file in $row.files) {
                $filePath = Join-Path $baseEvidence $file.name
                if ((Get-FileHash -LiteralPath $filePath -Algorithm SHA256).Hash.ToLowerInvariant() -cne $file.sha256 -or
                    (Get-Item -LiteralPath $filePath).Length -ne $file.bytes -or $file.bytes -gt 33554432) { throw 'task186_publisher_file_hash' }
            }
            foreach ($binding in @(@('g1.sqlite',$row.g1_database_sha256),@('g2.sqlite',$row.g2_database_sha256),
                @('active-before.json',$row.active_before_sha256),@('active-after.json',$row.active_after_sha256))) {
                if ((Get-FileHash -LiteralPath (Join-Path $baseEvidence ($prefix + '-' + $binding[0])) -Algorithm SHA256).Hash.ToLowerInvariant() -cne $binding[1]) { throw 'task186_publisher_artifact_binding' }
            }
            $active = Get-Content -LiteralPath (Join-Path $baseEvidence ($prefix + '-active-after.json')) -Raw | ConvertFrom-Json
            if ($active.generation -cne 'g1' -or $active.schema -cne 'task186-active-generation-dev-v2' -or
                $active.database_sha256 -cne $row.g1_database_sha256 -or $active.logical_content_sha256 -cne $row.g1_snapshot.logical_content_sha256) { throw 'task186_publisher_active_g1' }
            if (($index -lt 2 -and ($row.persisted_location -cne 'staging' -or $row.persisted_root_relative -cnotmatch '^staging/g2\.[a-f0-9]{32}$')) -or
                ($index -ge 2 -and ($row.persisted_location -cne 'generations/g2' -or $row.persisted_root_relative -cne 'generations/g2'))) { throw 'task186_publisher_persisted_location' }
            foreach ($suffix in @('resdb.sqlite','generation.json','.unity-resdb-publication-v1')) {
                $entry = @($row.publication_tree | Where-Object { $_.path -ceq ($row.persisted_root_relative + '/' + $suffix) })
                if ($entry.Count -ne 1 -or $entry[0].sha256 -cnotmatch '^[0-9a-f]{64}$') { throw 'task186_publisher_persisted_tree' }
                if ($suffix -ceq 'resdb.sqlite' -and $entry[0].sha256 -cne $row.g2_database_sha256) { throw 'task186_publisher_persisted_db' }
            }
            $manifest = Get-Content -LiteralPath (Join-Path $baseEvidence ($prefix + '-g2-manifest.json')) -Raw | ConvertFrom-Json
            Assert-PublisherJsonEqual $row.g2_manifest $manifest 'manifest_export'
            $controls = @($manifest)
            if ($manifest.schema -cne 'task186-generation-manifest-dev-v2') { throw 'task186_publisher_manifest_schema' }
            if ($index -eq 3) {
                $temporary = Get-Content -LiteralPath (Join-Path $baseEvidence 'p04-active-temp.json') -Raw | ConvertFrom-Json
                Assert-PublisherJsonEqual $row.temporary_pointer $temporary 'temp_export'
                if ($temporary.schema -cne 'task186-active-generation-dev-v2') { throw 'task186_publisher_temp_schema' }
                $controls += $temporary
            } elseif ($null -ne $row.temporary_pointer) { throw 'task186_publisher_extra_temp' }
            foreach ($control in $controls) {
                if ($control.generation -cne 'g2' -or $control.schema_version -ne 18602 -or
                    $control.database_file -cne 'resdb.sqlite' -or $control.database_sha256 -cne $row.g2_database_sha256 -or
                    $control.database_bytes -ne (Get-Item -LiteralPath (Join-Path $baseEvidence ($prefix + '-g2.sqlite'))).Length -or
                    $control.logical_content_sha256 -cne $row.g2_snapshot.logical_content_sha256 -or $control.scope_kind -cne 'isolated_validation' -or
                    $control.staging_schema -cne 'task186-resource-base-dev-v2' -or $control.coverage_schema -cne 'task186-resource-scope-dev-v2') { throw 'task186_publisher_g2_control' }
            }
        }
        $publisherFiles = @('publisher-plan.json','task186-base-publisher-controls.json') + $publisherArtifacts
        $publisherHashes = @($publisherFiles | ForEach-Object {
            $file = Get-Item -LiteralPath (Join-Path $baseEvidence $_)
            [pscustomobject]@{name=$_;sha256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant();bytes=$file.Length}
        })
        if (($publisherHashes | Measure-Object -Property bytes -Sum).Sum -gt 268435456) { throw 'task186_publisher_evidence_size_limit' }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task186-base-publisher-control-manifest.json') -Value ([pscustomobject]@{
            schema='task186-base-publisher-control-export-v2';control_ids=$publisherIds;control_count=4;passed=4;imported=0;pending=0;first_failure=$null;validated=$true
            source_snapshot_sha256=$sourceDigest;harness_build_sha256=$publisherReport.harness_build_sha256;production_build_sha256=$publisherReport.production_build_sha256;files=$publisherHashes
        }) -MaximumBytes 65536
    }
    if ($Selector -ceq 'focused-task186-base-hash-controls') {
        $hashIds = @('H01','H02','H03','H04')
        $hashSubIds = @('H04.candidate','H04.published-copy')
        $hashOriginalRoot = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId)
        $hashReport = Get-Content -LiteralPath (Join-Path $baseEvidence 'task186-base-hash-controls.json') -Raw | ConvertFrom-Json -Depth 80
        $hashPlan = Get-Content -LiteralPath (Join-Path $baseEvidence 'hash-plan.json') -Raw | ConvertFrom-Json -Depth 80
        if ($hashReport.schema -cne 'task186-base-hash-controls-v2' -or $hashPlan.schema -cne 'task186-base-hash-plan-v2' -or
            $hashReport.total -ne 4 -or $hashReport.passed -ne 4 -or $hashReport.imported -ne 0 -or
            @($hashReport.pending).Count -ne 0 -or $null -ne $hashReport.first_failure -or
            ($hashReport.control_ids -join ',') -cne ($hashIds -join ',') -or ($hashPlan.control_ids -join ',') -cne ($hashIds -join ',') -or
            (($hashReport.controls | ForEach-Object { $_.id }) -join ',') -cne ($hashIds -join ',') -or
            (($hashPlan.controls | ForEach-Object { $_.id }) -join ',') -cne ($hashIds -join ',') -or
            @($hashReport.controls).Count -ne 4 -or @($hashPlan.controls).Count -ne 4 -or
            ($hashReport.subcontrol_ids -join ',') -cne ($hashSubIds -join ',') -or ($hashPlan.subcontrol_ids -join ',') -cne ($hashSubIds -join ',') -or
            ($hashReport.completed_subcontrol_ids -join ',') -cne ($hashSubIds -join ',') -or
            $hashPlan.child_process_count -ne 0 -or $hashPlan.imported -ne 0 -or $hashPlan.stop_on_first_unexpected_failure -ne $true -or
            $hashPlan.expected_native_version -ne 5 -or $hashPlan.expected_base_version -ne 18602 -or
            $hashPlan.expected_logical_rejection -cne 'resource_base_logical_hash_invalid' -or
            $hashPlan.expected_active_rejection -cne 'resource_base_active_hash_invalid' -or
            $hashReport.plan_sha256 -cne (Get-FileHash -LiteralPath (Join-Path $baseEvidence 'hash-plan.json') -Algorithm SHA256).Hash.ToLowerInvariant()) {
            throw 'task186_hash_controls_incomplete'
        }
        foreach ($bound in @($hashReport,$hashPlan)) {
            if ($bound.source_snapshot_sha256 -cne $sourceDigest -or
                $bound.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                $bound.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'task186_hash_build_binding' }
        }
        foreach ($name in @('hash-plan.json','task186-base-hash-controls.json')) {
            if ((Get-FileHash -LiteralPath (Join-Path $hashOriginalRoot $name) -Algorithm SHA256).Hash -cne
                (Get-FileHash -LiteralPath (Join-Path $baseEvidence $name) -Algorithm SHA256).Hash) { throw 'task186_hash_export_drift' }
        }
        function Assert-HashJsonEqual($Actual, $Expected, [string] $Reason) {
            if ((ConvertTo-Json -InputObject $Actual -Depth 80 -Compress) -cne (ConvertTo-Json -InputObject $Expected -Depth 80 -Compress)) {
                throw ('task186_hash_payload_' + $Reason)
            }
        }
        function Get-HashCanonicalRows($Rows) {
            $items = [Collections.Generic.List[string]]::new()
            foreach ($row in $Rows) { $items.Add((ConvertTo-Json -InputObject @($row) -Depth 80 -Compress)) }
            $sorted = $items.ToArray(); [Array]::Sort($sorted, [StringComparer]::Ordinal)
            return $sorted
        }
        function Assert-HashExactMutation($Before, $After, $InputPlan) {
            if (@($Before).Count -eq 0 -or @($Before).Count -ne @($After).Count) { throw 'task186_hash_table_count' }
            $changedRows = 0
            for ($tableIndex=0; $tableIndex -lt @($Before).Count; $tableIndex++) {
                $oldTable = @($Before)[$tableIndex]; $newTable = @($After)[$tableIndex]
                if ($oldTable.name -cne $newTable.name) { throw 'task186_hash_table_name' }
                Assert-HashJsonEqual @($newTable.columns) @($oldTable.columns) 'table_columns'
                if ($oldTable.name -cne $InputPlan.table) {
                    Assert-HashJsonEqual @($newTable.rows) @($oldTable.rows) 'unchanged_table'
                    continue
                }
                $guidIndex = [Array]::IndexOf(@($oldTable.columns), 'resource_guid')
                $columnIndex = [Array]::IndexOf(@($oldTable.columns), $InputPlan.column)
                if ($guidIndex -lt 0 -or $columnIndex -lt 0) { throw 'task186_hash_mutation_column' }
                $expectedRows = [Collections.Generic.List[object]]::new()
                foreach ($oldRow in $oldTable.rows) {
                    $row = @($oldRow).Clone()
                    if ($row[$guidIndex] -ceq $InputPlan.expected[0].identity.resource_guid) {
                        $row[$columnIndex] = if ($InputPlan.id -ceq 'H04') { 1L - [long]$row[$columnIndex] } else { $InputPlan.new_value }
                        $changedRows++
                    }
                    $expectedRows.Add($row)
                }
                Assert-HashJsonEqual @(Get-HashCanonicalRows $newTable.rows) @(Get-HashCanonicalRows $expectedRows.ToArray()) 'exact_mutation'
            }
            if ($changedRows -ne $InputPlan.changed_rows) { throw 'task186_hash_mutation_count' }
        }
        function Assert-HashSnapshot($Snapshot, $InputPlan) {
            if ($Snapshot.schema_version -ne 18602 -or $Snapshot.project_id -cne 'task186-generated-project' -or
                $Snapshot.instance_id -cne 'task186-generated-instance' -or $Snapshot.config_hash -cne ('0' * 64) -or
                $Snapshot.build_epoch -cne 'task186-build-epoch' -or $Snapshot.watermark_state -cne 'not_observed' -or
                $Snapshot.scope_kind -cne 'isolated_validation' -or $Snapshot.candidate_status -cne 'valid_complete' -or
                $Snapshot.logical_content_sha256 -cnotmatch '^[0-9a-f]{64}$') { throw 'task186_hash_snapshot_header' }
            Assert-HashJsonEqual @($Snapshot.expected) @($InputPlan.expected | ForEach-Object { [pscustomobject]@{identity=$_.identity} }) 'expected_scope'
            Assert-HashJsonEqual @($Snapshot.results) @($InputPlan.messages | Where-Object { $_.type -ceq 'ResourceBaseResultMessage' } | ForEach-Object { $_.payload.value }) 'snapshot_results'
            foreach ($field in @('facts','diagnostics','deferred_fields')) {
                Assert-HashJsonEqual @($Snapshot.$field) @($InputPlan.expected | ForEach-Object { $_.$field }) ('snapshot_' + $field)
            }
        }
        for ($hashIndex=0; $hashIndex -lt 4; $hashIndex++) {
            $row = @($hashReport.controls)[$hashIndex]; $planned = @($hashPlan.controls)[$hashIndex]
            if ($row.passed -ne $true -or $row.rejection -cne 'resource_base_logical_hash_invalid' -or
                $row.publication_rejection -cne 'resource_base_logical_hash_invalid' -or $row.active_unavailable -ne $true -or
                @($row.publication_entries).Count -ne 0 -or $row.original_hash -cnotmatch '^[0-9a-f]{64}$' -or
                $row.mutated_hash -cnotmatch '^[0-9a-f]{64}$' -or $row.mutated_hash -ceq $row.original_hash -or
                $row.original_hash -cne $row.snapshot.logical_content_sha256 -or $row.versions.native_version -ne 5 -or $row.versions.base_version -ne 18602 -or
                $planned.table -cne @('resource_base_expected','resource_base_diagnostics','resource_base_deferred_fields','resource_base_facts')[$hashIndex] -or
                $planned.column -cne @('strategy_version','code','field_path','ordinal')[$hashIndex] -or
                $planned.new_value -cne @('mutated-strategy','mutated-diagnostic','mutated/deferred/path','swap-0-1')[$hashIndex] -or
                $planned.changed_rows -ne @(1,1,1,2)[$hashIndex] -or @($planned.expected).Count -ne 1) { throw ('task186_hash_control_' + $row.id) }
            Assert-HashJsonEqual @($row.expected) @($planned.expected) 'normal_plan'
            Assert-HashSnapshot $row.snapshot $planned
            Assert-HashExactMutation $row.before_tables $row.after_tables $planned
            if ($hashIndex -ne 3 -and $null -ne $row.published_copy) { throw 'task186_hash_extra_subcontrol' }
        }
        $copy = @($hashReport.controls)[3].published_copy; $h04 = @($hashPlan.controls)[3]
        if ($copy.id -cne 'H04.published-copy' -or $copy.passed -ne $true -or
            $copy.versions.native_version -ne 5 -or $copy.versions.base_version -ne 18602 -or
            $copy.logical_rejection -cne 'resource_base_logical_hash_invalid' -or $copy.active_rejection -cne 'resource_base_active_hash_invalid' -or
            $copy.original_hash -cne $copy.snapshot.logical_content_sha256 -or $copy.mutated_hash -cnotmatch '^[0-9a-f]{64}$' -or
            $copy.original_hash -ceq $copy.mutated_hash -or $copy.database_relative -cne 'generations/g1/resdb.sqlite' -or
            $copy.mutated_database_sha256 -cnotmatch '^[0-9a-f]{64}$' -or @($h04.expected[0].facts).Count -ne 2 -or
            $h04.expected[0].facts[0].ordinal -ne 0 -or $h04.expected[0].facts[1].ordinal -ne 1 -or
            $h04.expected[0].facts[0].target_guid -ceq $h04.expected[0].facts[1].target_guid) { throw 'task186_hash_published_copy_invalid' }
        Assert-HashJsonEqual @($copy.expected) @($h04.expected) 'copy_plan'
        Assert-HashJsonEqual @($copy.first_actual) @($h04.expected) 'original_first'
        Assert-HashJsonEqual @($copy.original_reopened_actual) @($h04.expected) 'original_reopened'
        Assert-HashSnapshot $copy.snapshot $h04
        Assert-HashExactMutation $copy.before_tables $copy.after_tables $h04
        Assert-HashJsonEqual @($copy.original_tree_before) @($copy.original_tree_after) 'original_tree'
        Assert-HashJsonEqual @($copy.copy_tree_before) @($copy.original_tree_before) 'copied_tree'
        if (@($copy.copy_tree_after).Count -ne @($copy.copy_tree_before).Count) { throw 'task186_hash_copy_tree_count' }
        $changedFiles = 0
        for ($entryIndex=0; $entryIndex -lt @($copy.copy_tree_before).Count; $entryIndex++) {
            $before = @($copy.copy_tree_before)[$entryIndex]; $after = @($copy.copy_tree_after)[$entryIndex]
            if ($before.path -cne $after.path) { throw 'task186_hash_copy_path_changed' }
            if ($before.path -ceq $copy.database_relative) {
                if ($before.sha256 -ceq $after.sha256 -or $after.sha256 -cne $copy.mutated_database_sha256) { throw 'task186_hash_copy_db_unchanged' }
                $changedFiles++
            } else { Assert-HashJsonEqual $after $before 'copy_other_file' }
        }
        if ($changedFiles -ne 1) { throw 'task186_hash_copy_mutation_files' }
        $hashFiles = @('hash-plan.json','task186-base-hash-controls.json') | ForEach-Object {
            [pscustomobject]@{name=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $baseEvidence $_) -Algorithm SHA256).Hash.ToLowerInvariant()}
        }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task186-base-hash-control-manifest.json') -Value ([pscustomobject]@{
            schema='task186-base-hash-control-export-v2';control_ids=$hashIds;control_count=4;passed=4;imported=0;pending=0;first_failure=$null
            subcontrol_ids=$hashSubIds;subcontrol_count=2;subcontrol_passed=2;validated=$true;files=@($hashFiles)
            source_snapshot_sha256=$sourceDigest;harness_build_sha256=$hashReport.harness_build_sha256;production_build_sha256=$hashReport.production_build_sha256
        }) -MaximumBytes 65536
    }
    if ($Selector -in @('focused-task186-base-query-controls', 'focused-task186-base-query-remaining')) {
        $queryExpectedIds = if ($Selector -ceq 'focused-task186-base-query-remaining') { @('Q02','Q03') } else { @('Q01','Q02','Q03') }
        $queryOriginalRoot = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId)
        $queryReport = Get-Content -LiteralPath (Join-Path $baseEvidence 'task186-base-query-controls.json') -Raw | ConvertFrom-Json -Depth 80
        $queryPlan = Get-Content -LiteralPath (Join-Path $baseEvidence 'query-plan.json') -Raw | ConvertFrom-Json -Depth 80
        $queryArtifacts = @()
        if ($queryExpectedIds -ccontains 'Q01') { $queryArtifacts += @('q01-active-before.json','q01-active-after.json') }
        $queryArtifacts += @('q02-child.stdout.log','q02-child.stderr.log','q02-child-result.json','q02-child-process.json')
        foreach ($mutation in @('manifest','database-hash')) {
            $queryArtifacts += @('manifest-before.json','manifest-after.json','active-before.json','active-after.json','database.sqlite') | ForEach-Object { 'q03-' + $mutation + '-' + $_ }
        }
        function Assert-QueryJsonEqual($Actual, $Expected, [string] $Reason) {
            if ((ConvertTo-Json -InputObject $Actual -Depth 80 -Compress) -cne (ConvertTo-Json -InputObject $Expected -Depth 80 -Compress)) {
                throw ('task186_query_payload_' + $Reason)
            }
        }
        function Get-QueryCanonicalRows($Rows) {
            $items = [Collections.Generic.List[string]]::new()
            foreach ($row in $Rows) { $items.Add((ConvertTo-Json -InputObject @($row) -Depth 80 -Compress)) }
            $sorted = $items.ToArray(); [Array]::Sort($sorted, [StringComparer]::Ordinal)
            return $sorted
        }
        if ($queryReport.schema -cne 'task186-base-query-controls-v2' -or $queryPlan.schema -cne 'task186-base-query-plan-v2' -or
            $queryReport.total -ne $queryExpectedIds.Count -or $queryReport.passed -ne $queryExpectedIds.Count -or
            $queryReport.imported -ne 0 -or ($queryReport.control_ids -join ',') -cne ($queryExpectedIds -join ',') -or
            $queryPlan.imported -ne 0 -or ($queryPlan.control_ids -join ',') -cne ($queryExpectedIds -join ',') -or
            (($queryPlan.controls | ForEach-Object { $_.id }) -join ',') -cne ($queryExpectedIds -join ',') -or
            @($queryPlan.controls).Count -ne $queryExpectedIds.Count -or @($queryReport.controls).Count -ne $queryExpectedIds.Count -or
            @($queryReport.pending).Count -ne 0 -or $null -ne $queryReport.first_failure -or
            (($queryReport.controls | ForEach-Object { $_.id }) -join ',') -cne ($queryExpectedIds -join ',') -or
            @($queryReport.controls | Where-Object { $_.passed -ne $true }).Count -ne 0 -or
            $queryPlan.resources_per_candidate -ne 2 -or $queryPlan.child_process_count -ne 1 -or
            $queryPlan.child_timeout_seconds -ne 30 -or $queryPlan.child_memory_limit_bytes -ne 1073741824 -or
            $queryPlan.stop_on_first_unexpected_failure -ne $true -or
            ($queryPlan.artifact_names -join ',') -cne ($queryArtifacts -join ',') -or
            $queryReport.plan_sha256 -cne (Get-FileHash -LiteralPath (Join-Path $baseEvidence 'query-plan.json') -Algorithm SHA256).Hash.ToLowerInvariant()) {
            throw 'task186_base_query_controls_incomplete'
        }
        $queryFiles = @('query-plan.json','task186-base-query-controls.json') + $queryArtifacts
        foreach ($name in $queryFiles) {
            if ((Get-FileHash -LiteralPath (Join-Path $queryOriginalRoot $name) -Algorithm SHA256).Hash -cne
                (Get-FileHash -LiteralPath (Join-Path $baseEvidence $name) -Algorithm SHA256).Hash) { throw 'task186_base_query_export_drift' }
        }
        foreach ($bound in @($queryPlan,$queryReport)) {
            if ($bound.source_snapshot_sha256 -cne $sourceDigest -or
                $bound.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                $bound.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'task186_query_build_binding' }
        }
        if (@($queryPlan.expected_g1).Count -ne 2 -or @($queryPlan.expected_g2).Count -ne 2) { throw 'task186_query_fixture_count' }
        for ($index=0; $index -lt 2; $index++) {
            $g1 = @($queryPlan.expected_g1)[$index]; $g2 = @($queryPlan.expected_g2)[$index]
            if ($g1.generation -cne 'g1' -or $g2.generation -cne 'g2' -or $g1.identity.resource_guid -cne $g2.identity.resource_guid -or
                $g1.identity.source_hash -ceq $g2.identity.source_hash -or $g1.facts[0].target_guid -ceq $g2.facts[0].target_guid) { throw 'task186_query_fixture_generations' }
            foreach ($value in @($g1,$g2)) {
                if ($value.query_schema -cne 'task186-base-query-dev-v2' -or $value.scope_kind -cne 'isolated_validation' -or
                    $value.status -cne 'Complete' -or $value.reason -cne 'complete' -or
                    @($value.facts).Count -ne 1 -or @($value.diagnostics).Count -ne 1 -or @($value.deferred_fields).Count -ne 1) { throw 'task186_query_fixture_payload' }
                Assert-QueryJsonEqual $value.descriptor_identity $value.identity 'descriptor_identity'
            }
        }
        if ($queryExpectedIds -ccontains 'Q01') {
            $fixed = @($queryReport.controls | Where-Object { $_.id -ceq 'Q01' })[0]
            foreach ($field in @('expected_g1','held_before_g1','actual_g1')) { Assert-QueryJsonEqual @($fixed.$field) @($queryPlan.expected_g1) $field }
            foreach ($field in @('expected_g2','actual_g2')) { Assert-QueryJsonEqual @($fixed.$field) @($queryPlan.expected_g2) $field }
            Assert-QueryJsonEqual @($fixed.g1_tree_after) @($fixed.g1_tree_before) 'fixed_g1_tree'
            if ($fixed.active_before -cne 'g1' -or $fixed.active_after -cne 'g2' -or
                $fixed.cross_generation_identity_rejection -cne 'resource_identity_mismatch' -or $fixed.active_before_sha256 -ceq $fixed.active_after_sha256) { throw 'task186_query_fixed_view' }
            foreach ($phase in @('before','after')) {
                $pointerPath = Join-Path $baseEvidence ('q01-active-' + $phase + '.json')
                $pointer = Get-Content -LiteralPath $pointerPath -Raw | ConvertFrom-Json
                if ($pointer.generation -cne $fixed.('active_' + $phase) -or
                    (Get-FileHash -LiteralPath $pointerPath -Algorithm SHA256).Hash.ToLowerInvariant() -cne $fixed.('active_' + $phase + '_sha256')) { throw 'task186_query_fixed_pointer' }
            }
        }
        $queryChildProcess = Get-Content -Raw -LiteralPath (Join-Path $baseEvidence 'q02-child-process.json') | ConvertFrom-Json
        $queryChildReceipt = Get-Content -Raw -LiteralPath (Join-Path $baseEvidence 'q02-child-result.json') | ConvertFrom-Json -Depth 80
        $queryReopen = @($queryReport.controls | Where-Object { $_.id -ceq 'Q02' })[0]
        if ($queryChildProcess.exit_code -ne 0 -or $queryChildProcess.budget_exceeded -ne $false -or
            $queryChildProcess.receipt_present -ne $true -or $queryChildReceipt.passed -ne $true -or
            $queryChildProcess.parent_process_id -le 0 -or $queryChildProcess.child_process_id -le 0 -or
            $queryChildProcess.child_process_id -eq $queryChildProcess.parent_process_id -or
            $queryChildProcess.parent_process_id -ne $queryReopen.parent_process_id -or
            $queryChildProcess.child_process_id -ne $queryReopen.child_process_id -or
            $queryChildReceipt.process_id -ne $queryReopen.child_process_id -or
            $queryReopen.child_exit_code -ne 0 -or $queryChildProcess.elapsed_milliseconds -lt 0 -or $queryChildProcess.elapsed_milliseconds -gt 30000 -or
            $queryReopen.elapsed_milliseconds -lt $queryChildProcess.elapsed_milliseconds -or $queryReopen.elapsed_milliseconds -gt 30000 -or
            $queryChildProcess.observed_peak_working_set_bytes -lt 0 -or $queryChildProcess.observed_peak_working_set_bytes -gt 1073741824 -or
            $queryChildProcess.observed_peak_working_set_bytes -ne $queryReopen.observed_peak_working_set_bytes -or
            $queryChildProcess.sample_count -lt 0 -or $queryChildProcess.sample_count -ne $queryReopen.sample_count -or
            $queryChildProcess.exit_during_sample -ne $queryReopen.exit_during_sample) {
            throw 'task186_base_query_child_export_invalid'
        }
        Assert-QueryJsonEqual $queryReopen.actual $queryChildReceipt 'child_receipt'
        Assert-QueryJsonEqual @($queryReopen.expected) @($queryPlan.expected_g2) 'child_expected'
        Assert-QueryJsonEqual @($queryChildReceipt.results) @($queryPlan.expected_g2) 'child_results'
        Assert-QueryJsonEqual @($queryReopen.publication_tree_after) @($queryReopen.publication_tree_before) 'child_publication_tree'
        foreach ($field in @('source_snapshot_sha256','harness_build_sha256','production_build_sha256')) {
            if ($queryChildReceipt.$field -cne $queryReport.$field) { throw 'task186_query_child_build_binding' }
        }
        if (@($queryPlan.child_rejections).Count -ne 4 -or @($queryChildReceipt.rejections).Count -ne 4 -or
            (($queryPlan.child_rejections | ForEach-Object { $_.id }) -join ',') -cne 'Q02.project,Q02.instance,Q02.config,Q02.scope') { throw 'task186_query_child_rejection_ids' }
        for ($index=0; $index -lt 4; $index++) {
            $inputPlan = @($queryPlan.child_rejections)[$index]; $observed = @($queryChildReceipt.rejections)[$index]
            $expectedProject = if ($index -eq 0) { 'wrong-project' } else { 'task186-generated-project' }
            $expectedInstance = if ($index -eq 1) { 'wrong-instance' } else { 'task186-generated-instance' }
            $expectedConfig = if ($index -eq 2) { '1' * 64 } else { '0' * 64 }
            $expectedGuid = if ($index -eq 3) { '6' * 32 } else { $queryPlan.expected_g2[0].identity.resource_guid }
            $expectedError = if ($index -eq 3) { 'resource_not_in_scope' } else { 'resource_base_project_identity_mismatch' }
            if ($inputPlan.project_id -cne $expectedProject -or $inputPlan.instance_id -cne $expectedInstance -or
                $inputPlan.config_hash -cne $expectedConfig -or $inputPlan.resource_guid -cne $expectedGuid -or $inputPlan.expected_rejection -cne $expectedError -or
                $observed.id -cne $inputPlan.id -or $observed.passed -ne $true -or $observed.rejection -cne $expectedError) { throw 'task186_query_child_rejection' }
            Assert-QueryJsonEqual $observed.input $inputPlan 'child_rejection_input'
        }
        $invalid = @($queryReport.controls | Where-Object { $_.id -ceq 'Q03' })[0]
        if ($invalid.candidate_file_rejection -cne 'IOException' -or $null -ne $invalid.unpublished_root_active -or
            @($invalid.corrupt_publications).Count -ne 2 -or @($queryPlan.q03_mutations).Count -ne 2) { throw 'task186_query_invalid_publication_count' }
        Assert-QueryJsonEqual @($invalid.candidate_tree_after) @($invalid.candidate_tree_before) 'candidate_tree'
        for ($index=0; $index -lt 2; $index++) {
            $row = @($invalid.corrupt_publications)[$index]; $inputPlan = @($queryPlan.q03_mutations)[$index]
            $mutation = @('manifest','database-hash')[$index]
            $target = if ($index -eq 0) { 'generations/g2/generation.json' } else { 'generations/g2/resdb.sqlite' }
            $expectedError = if ($index -eq 0) { 'resource_base_manifest_invalid' } else { 'resource_base_active_hash_invalid' }
            if ($inputPlan.id -cne $mutation -or $row.mutation -cne $mutation -or $inputPlan.relative_path -cne $target -or $row.relative_path -cne $target -or
                $inputPlan.expected_rejection -cne $expectedError -or $row.expected_rejection -cne $expectedError -or $row.actual_rejection -cne $expectedError -or
                $row.active_generation -cne 'g2' -or $row.fallback_returned -ne $false -or
                $row.active_before_sha256 -cne $row.active_after_sha256 -or $row.changed_diagnostic_rows -ne @(0,2)[$index]) { throw 'task186_query_invalid_publication' }
            Assert-QueryJsonEqual @($row.valid_g1) @($queryPlan.expected_g1) 'invalid_baseline_g1'
            Assert-QueryJsonEqual @($row.valid_g2) @($queryPlan.expected_g2) 'invalid_baseline_g2'
            Assert-QueryJsonEqual @($row.old_actual) @($queryPlan.expected_g1) 'invalid_old_query'
            Assert-QueryJsonEqual @($row.g1_tree_after) @($row.g1_tree_before) 'invalid_g1_tree'
            Assert-QueryJsonEqual @($row.tree_after) @($row.tree_mutated) 'rejection_tree'
            if (($row.tree_before.path -join ',') -cne ($row.tree_mutated.path -join ',')) { throw 'task186_query_tree_paths' }
            $changed = @()
            for ($treeIndex=0; $treeIndex -lt @($row.tree_before).Count; $treeIndex++) {
                $beforeEntry = @($row.tree_before)[$treeIndex]; $afterEntry = @($row.tree_mutated)[$treeIndex]
                if ($beforeEntry.sha256 -cne $afterEntry.sha256) { $changed += $beforeEntry.path }
            }
            if ($changed.Count -ne 1 -or $changed[0] -cne $target) { throw 'task186_query_tree_mutation' }
            $prefix = 'q03-' + $mutation + '-'
            foreach ($phase in @('before','after')) {
                $pointerPath = Join-Path $baseEvidence ($prefix + 'active-' + $phase + '.json')
                $pointer = Get-Content -LiteralPath $pointerPath -Raw | ConvertFrom-Json
                if ($pointer.generation -cne 'g2' -or $pointer.database_sha256 -cne $row.database_before_sha256 -or
                    (Get-FileHash -LiteralPath $pointerPath -Algorithm SHA256).Hash.ToLowerInvariant() -cne $row.('active_' + $phase + '_sha256')) { throw 'task186_query_invalid_pointer' }
                $manifest = Get-Content -LiteralPath (Join-Path $baseEvidence ($prefix + 'manifest-' + $phase + '.json')) -Raw | ConvertFrom-Json
                Assert-QueryJsonEqual $manifest $row.('manifest_' + $phase) 'invalid_manifest_export'
            }
            if ($row.manifest_before.generation -cne 'g2' -or $row.manifest_before.database_sha256 -cne $row.database_before_sha256) { throw 'task186_query_manifest_baseline' }
            $expectedManifest = ConvertTo-Json -InputObject $row.manifest_before -Depth 80 | ConvertFrom-Json -Depth 80
            if ($index -eq 0) { $expectedManifest.generation = 'wrong-generation' }
            Assert-QueryJsonEqual $row.manifest_after $expectedManifest 'exact_manifest_mutation'
            $databasePath = Join-Path $baseEvidence ($prefix + 'database.sqlite')
            if ((Get-FileHash -LiteralPath $databasePath -Algorithm SHA256).Hash.ToLowerInvariant() -cne $row.database_after_sha256 -or
                ($row.database_before_sha256 -ceq $row.database_after_sha256) -ne ($index -eq 0) -or
                @($row.tables_before).Count -ne 14 -or @($row.tables_after).Count -ne 14) { throw 'task186_query_database_artifact' }
            $changedRows = 0
            for ($tableIndex=0; $tableIndex -lt 14; $tableIndex++) {
                $oldTable = @($row.tables_before)[$tableIndex]; $newTable = @($row.tables_after)[$tableIndex]
                if ($oldTable.name -cne $newTable.name) { throw 'task186_query_table_name' }
                Assert-QueryJsonEqual @($newTable.columns) @($oldTable.columns) 'table_columns'
                if ($index -eq 0 -or $oldTable.name -cne 'resource_base_diagnostics') {
                    Assert-QueryJsonEqual @($newTable.rows) @($oldTable.rows) 'unchanged_table'
                    continue
                }
                $column = [Array]::IndexOf(@($oldTable.columns), 'code')
                if ($column -lt 0) { throw 'task186_query_mutation_column' }
                $expectedRows = [Collections.Generic.List[object]]::new()
                foreach ($oldRow in $oldTable.rows) {
                    $expectedRow = @($oldRow).Clone(); $expectedRow[$column] = 'tampered'; $changedRows++; $expectedRows.Add($expectedRow)
                }
                Assert-QueryJsonEqual @(Get-QueryCanonicalRows $newTable.rows) @(Get-QueryCanonicalRows $expectedRows.ToArray()) 'exact_diagnostic_mutation'
            }
            if ($changedRows -ne @(0,2)[$index]) { throw 'task186_query_mutation_rows' }
            foreach ($binding in @(@('generations/g2/resdb.sqlite',$row.database_after_sha256),@('active-generation.json',$row.active_after_sha256))) {
                $entry = @($row.tree_after | Where-Object { $_.path -ceq $binding[0] })
                if ($entry.Count -ne 1 -or $entry[0].sha256 -cne $binding[1]) { throw 'task186_query_tree_binding' }
            }
            $manifestEntry = @($row.tree_after | Where-Object { $_.path -ceq 'generations/g2/generation.json' })[0]
            if ($manifestEntry.sha256 -cne (Get-FileHash -LiteralPath (Join-Path $baseEvidence ($prefix + 'manifest-after.json')) -Algorithm SHA256).Hash.ToLowerInvariant()) { throw 'task186_query_manifest_tree_binding' }
        }
        $queryEvidenceHashes = @($queryFiles | ForEach-Object {
            $file = Get-Item -LiteralPath (Join-Path $baseEvidence $_)
            if ($file.Length -gt 33554432) { throw 'task186_query_evidence_file_limit' }
            [pscustomobject]@{name=$_;sha256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant();bytes=$file.Length}
        })
        if (($queryEvidenceHashes | Measure-Object -Property bytes -Sum).Sum -gt 268435456) { throw 'task186_query_evidence_size_limit' }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task186-base-query-control-manifest.json') -Value ([pscustomobject]@{
            schema='task186-base-query-control-export-v2';control_ids=$queryExpectedIds;control_count=$queryExpectedIds.Count;passed=$queryReport.passed;imported=0;pending=0;first_failure=$null;validated=$true
            source_snapshot_sha256=$sourceDigest;harness_build_sha256=$queryReport.harness_build_sha256;production_build_sha256=$queryReport.production_build_sha256;files=$queryEvidenceHashes
        }) -MaximumBytes 65536
    }
    if ($Selector -ceq 'focused-task186-base-cancellation') {
        $cancellationReportPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task186-base-cancellation-controls.json')
        $cancellationReport = Get-Content -Raw -LiteralPath $cancellationReportPath -Encoding UTF8 | ConvertFrom-Json -Depth 80
        $cancellationPlan = Get-Content -Raw -LiteralPath (Join-Path $baseEvidence 'cancellation-plan.json') | ConvertFrom-Json -Depth 80
        $cancellationArtifacts = @('c01-active-before.json','c01-active-after.json','c01-g1.sqlite','c01-g2.sqlite','c01-g2-manifest.json','c01-active-temp.json')
        $cancellationVisits = @('AfterCandidateCopy','BeforeGenerationCommit','AfterGenerationCommit','AfterActivePointerTempWrite')
        function Assert-CancellationJsonEqual($Actual, $Expected, [string] $Reason) {
            if ((ConvertTo-Json -InputObject $Actual -Depth 80 -Compress) -cne (ConvertTo-Json -InputObject $Expected -Depth 80 -Compress)) { throw ('task186_cancellation_payload_' + $Reason) }
        }
        if ($cancellationReport.schema -cne 'task186-base-cancellation-controls-v2' -or $cancellationPlan.schema -cne 'task186-base-cancellation-plan-v2' -or
            $cancellationReport.total -ne 1 -or $cancellationReport.passed -ne 1 -or $cancellationReport.imported -ne 0 -or
            ($cancellationReport.control_ids -join ',') -cne 'C01' -or @($cancellationReport.controls).Count -ne 1 -or
            @($cancellationReport.pending).Count -ne 0 -or $null -ne $cancellationReport.first_failure -or
            ($cancellationPlan.control_ids -join ',') -cne 'C01' -or $cancellationPlan.imported -ne 0 -or
            $cancellationPlan.child_process_count -ne 0 -or $cancellationPlan.stop_on_first_unexpected_failure -ne $true -or
            $cancellationPlan.cancellation_point -cne 'AfterActivePointerTempWrite' -or $cancellationPlan.expected_exception -cne 'System.OperationCanceledException' -or
            $cancellationPlan.expected_cancellation_count -ne 1 -or ($cancellationPlan.expected_visits -join ',') -cne ($cancellationVisits -join ',') -or
            $cancellationPlan.expected_staging_count -ne 0 -or $cancellationPlan.expected_g2_committed -ne $true -or $cancellationPlan.expected_pointer_temp_count -ne 1 -or
            ($cancellationPlan.artifact_names -join ',') -cne ($cancellationArtifacts -join ',') -or
            $cancellationReport.plan_sha256 -cne (Get-FileHash -LiteralPath (Join-Path $baseEvidence 'cancellation-plan.json') -Algorithm SHA256).Hash.ToLowerInvariant()) {
            throw 'task186_cancellation_report_invalid'
        }
        foreach ($bound in @($cancellationReport,$cancellationPlan)) {
            if ($bound.source_snapshot_sha256 -cne $sourceDigest -or
                $bound.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                $bound.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'task186_cancellation_build_binding' }
        }
        $cancellationFiles = @('cancellation-plan.json','task186-base-cancellation-controls.json') + $cancellationArtifacts
        foreach ($name in $cancellationFiles) {
            if ((Get-FileHash -LiteralPath (Join-Path (Split-Path $cancellationReportPath) $name) -Algorithm SHA256).Hash -cne
                (Get-FileHash -LiteralPath (Join-Path $baseEvidence $name) -Algorithm SHA256).Hash) { throw 'task186_cancellation_export_drift' }
        }
        $cancellationRow = @($cancellationReport.controls)[0]
        if ($cancellationRow.id -cne 'C01' -or $cancellationRow.passed -ne $true -or
            $cancellationRow.cancellation_point -cne $cancellationPlan.cancellation_point -or $cancellationRow.exception_type -cne $cancellationPlan.expected_exception -or
            $cancellationRow.cancellation_observed -ne $true -or $cancellationRow.cancellation_token_matched -ne $true -or
            $cancellationRow.exception_token_requested -ne $true -or $cancellationRow.exception_token_can_be_canceled -ne $true -or
            $cancellationRow.requested_before_cancel -ne $false -or $cancellationRow.requested_after_cancel -ne $true -or
            ($cancellationRow.visits -join ',') -cne ($cancellationVisits -join ',') -or
            $cancellationRow.cancellation_count -ne 1 -or $cancellationRow.active_before -cne 'g1' -or $cancellationRow.active_after -cne 'g1' -or
            $cancellationRow.active_bytes_unchanged -ne $true -or $cancellationRow.old_database_unchanged -ne $true -or
            $cancellationRow.committed_g2_not_active -ne $true -or $cancellationRow.staging_count -ne 0 -or $cancellationRow.pointer_temp_count -ne 1 -or
            $cancellationRow.temporary_pointer_relative -cnotmatch '^active-generation\.json\.tmp\.[0-9a-f]{32}$' -or
            @($cancellationRow.g2_identity_rejections).Count -ne 2 -or @($cancellationRow.g2_identity_rejections | Where-Object { $_ -cne 'resource_identity_mismatch' }).Count -ne 0) {
            throw 'task186_cancellation_control_invalid'
        }
        if (@($cancellationPlan.expected_g1).Count -ne 2 -or @($cancellationPlan.expected_g2).Count -ne 2) { throw 'task186_cancellation_fixture_count' }
        for ($index=0; $index -lt 2; $index++) {
            $g1 = @($cancellationPlan.expected_g1)[$index]; $g2 = @($cancellationPlan.expected_g2)[$index]
            if ($g1.generation -cne 'g1' -or $g2.generation -cne 'g2' -or $g1.identity.resource_guid -cne $g2.identity.resource_guid -or
                $g1.identity.source_hash -ceq $g2.identity.source_hash -or $g1.facts[0].target_guid -ceq $g2.facts[0].target_guid) { throw 'task186_cancellation_fixture_generations' }
            foreach ($value in @($g1,$g2)) {
                if ($value.query_schema -cne 'task186-base-query-dev-v2' -or $value.scope_kind -cne 'isolated_validation' -or
                    $value.status -cne 'Complete' -or $value.reason -cne 'complete' -or
                    @($value.facts).Count -ne 1 -or @($value.diagnostics).Count -ne 1 -or @($value.deferred_fields).Count -ne 1) { throw 'task186_cancellation_fixture_payload' }
                Assert-CancellationJsonEqual $value.descriptor_identity $value.identity 'descriptor_identity'
            }
        }
        foreach ($field in @('expected','held_before_actual','held_view_actual','reopened_actual')) { Assert-CancellationJsonEqual @($cancellationRow.$field) @($cancellationPlan.expected_g1) $field }
        Assert-CancellationJsonEqual @($cancellationRow.expected_g2) @($cancellationPlan.expected_g2) 'expected_g2'
        Assert-CancellationJsonEqual @($cancellationRow.g1_tree_after) @($cancellationRow.g1_tree_before) 'g1_tree'
        for ($version=1; $version -le 2; $version++) {
            $snapshot = $cancellationRow.('g' + $version + '_snapshot'); $expected = $cancellationPlan.('expected_g' + $version); $messages = $cancellationPlan.('g' + $version + '_messages')
            if ($snapshot.schema_version -ne 18602 -or $snapshot.project_id -cne 'task186-generated-project' -or $snapshot.instance_id -cne 'task186-generated-instance' -or
                $snapshot.config_hash -cne ('0'*64) -or $snapshot.build_epoch -cne 'task186-build-epoch' -or $snapshot.watermark_state -cne 'not_observed' -or
                $snapshot.scope_kind -cne 'isolated_validation' -or $snapshot.candidate_status -cne 'valid_complete' -or $snapshot.logical_content_sha256 -cnotmatch '^[0-9a-f]{64}$') { throw 'task186_cancellation_snapshot_header' }
            Assert-CancellationJsonEqual @($snapshot.expected) @($expected | ForEach-Object { [pscustomobject]@{identity=$_.identity} }) 'snapshot_scope'
            Assert-CancellationJsonEqual @($snapshot.results) @($messages | Where-Object { $_.type -ceq 'ResourceBaseResultMessage' } | ForEach-Object { $_.payload.value }) 'snapshot_results'
            foreach ($field in @('facts','diagnostics','deferred_fields')) { Assert-CancellationJsonEqual @($snapshot.$field) @($expected | ForEach-Object { $_.$field }) ('snapshot_' + $field) }
        }
        Assert-CancellationJsonEqual $cancellationRow.persisted_g2_snapshot $cancellationRow.g2_snapshot 'persisted_g2'
        if ($cancellationRow.active_before_sha256 -cne $cancellationRow.active_after_sha256) { throw 'task186_cancellation_active_changed' }
        foreach ($binding in @(@('c01-active-before.json',$cancellationRow.active_before_sha256),@('c01-active-after.json',$cancellationRow.active_after_sha256),
            @('c01-g1.sqlite',$cancellationRow.old_database_sha256),@('c01-g2.sqlite',$cancellationRow.g2_database_sha256))) {
            if ((Get-FileHash -LiteralPath (Join-Path $baseEvidence $binding[0]) -Algorithm SHA256).Hash.ToLowerInvariant() -cne $binding[1]) { throw 'task186_cancellation_artifact_binding' }
        }
        foreach ($phase in @('before','after')) {
            $active = Get-Content -Raw -LiteralPath (Join-Path $baseEvidence ('c01-active-' + $phase + '.json')) | ConvertFrom-Json
            if ($active.schema -cne 'task186-active-generation-dev-v2' -or $active.generation -cne 'g1' -or $active.schema_version -ne 18602 -or
                $active.database_sha256 -cne $cancellationRow.old_database_sha256 -or $active.logical_content_sha256 -cne $cancellationRow.g1_snapshot.logical_content_sha256 -or
                $active.database_bytes -ne (Get-Item -LiteralPath (Join-Path $baseEvidence 'c01-g1.sqlite')).Length) { throw 'task186_cancellation_active_g1' }
        }
        $manifest = Get-Content -Raw -LiteralPath (Join-Path $baseEvidence 'c01-g2-manifest.json') | ConvertFrom-Json
        $temporary = Get-Content -Raw -LiteralPath (Join-Path $baseEvidence 'c01-active-temp.json') | ConvertFrom-Json
        Assert-CancellationJsonEqual $manifest $cancellationRow.g2_manifest 'manifest_export'
        Assert-CancellationJsonEqual $temporary $cancellationRow.temporary_pointer 'temp_export'
        if ($manifest.schema -cne 'task186-generation-manifest-dev-v2' -or $temporary.schema -cne 'task186-active-generation-dev-v2') { throw 'task186_cancellation_g2_schema' }
        foreach ($control in @($manifest,$temporary)) {
            if ($control.generation -cne 'g2' -or $control.schema_version -ne 18602 -or $control.database_file -cne 'resdb.sqlite' -or
                $control.database_sha256 -cne $cancellationRow.g2_database_sha256 -or $control.logical_content_sha256 -cne $cancellationRow.g2_snapshot.logical_content_sha256 -or
                $control.database_bytes -ne (Get-Item -LiteralPath (Join-Path $baseEvidence 'c01-g2.sqlite')).Length -or $control.scope_kind -cne 'isolated_validation' -or
                $control.staging_schema -cne 'task186-resource-base-dev-v2' -or $control.coverage_schema -cne 'task186-resource-scope-dev-v2') { throw 'task186_cancellation_g2_control' }
        }
        if (@($cancellationRow.publication_tree | Where-Object { $_.path -clike 'staging/*' }).Count -ne 0 -or
            @($cancellationRow.publication_tree | Where-Object { $_.path -clike 'active-generation.json.tmp.*' }).Count -ne 1) { throw 'task186_cancellation_tree_layout' }
        foreach ($binding in @(@('active-generation.json','c01-active-after.json'),@('generations/g1/resdb.sqlite','c01-g1.sqlite'),
            @('generations/g2/resdb.sqlite','c01-g2.sqlite'),@('generations/g2/generation.json','c01-g2-manifest.json'),@($cancellationRow.temporary_pointer_relative,'c01-active-temp.json'))) {
            $entry = @($cancellationRow.publication_tree | Where-Object { $_.path -ceq $binding[0] })
            if ($entry.Count -ne 1 -or $entry[0].sha256 -cne (Get-FileHash -LiteralPath (Join-Path $baseEvidence $binding[1]) -Algorithm SHA256).Hash.ToLowerInvariant()) { throw 'task186_cancellation_tree_binding' }
        }
        $cancellationHashes = @($cancellationFiles | ForEach-Object {
            $file = Get-Item -LiteralPath (Join-Path $baseEvidence $_)
            if ($file.Length -gt 33554432) { throw 'task186_cancellation_evidence_file_limit' }
            [pscustomobject]@{name=$_;sha256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant();bytes=$file.Length}
        })
        if (($cancellationHashes | Measure-Object -Property bytes -Sum).Sum -gt 268435456) { throw 'task186_cancellation_evidence_size_limit' }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task186-base-cancellation-control-manifest.json') -Value ([pscustomobject]@{
            schema='task186-base-cancellation-control-export-v2';control_ids=@('C01');control_count=1;passed=1;imported=0;pending=0;first_failure=$null;validated=$true
            source_snapshot_sha256=$sourceDigest;harness_build_sha256=$cancellationReport.harness_build_sha256;production_build_sha256=$cancellationReport.production_build_sha256;files=$cancellationHashes
        }) -MaximumBytes 65536
    }
    if ($Selector -in @('focused-task186-base-identity-controls', 'focused-task186-base-descriptor-controls', 'focused-task186-base-lifecycle-controls')) {
        $identityIds = @('I01','I02','I03','I04','I05','I06')
        $identityFields = @('ResourceGuid','SourceHash','BuildEpoch','StrategyVersion','BaseSchemaVersion','EnrichmentSchemaVersion')
        $identityJsonFields = @('resource_guid','source_hash','build_epoch','strategy_version','base_schema_version','enrichment_schema_version')
        $identityReportPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task186-base-identity-controls.json')
        $identityReport = Get-Content -Raw -LiteralPath $identityReportPath -Encoding UTF8 | ConvertFrom-Json -Depth 60
        $identityExportPath = Join-Path $baseEvidence 'task186-base-identity-controls.json'
        $identityPlan = Get-Content -Raw -LiteralPath (Join-Path $baseEvidence 'identity-plan.json') | ConvertFrom-Json -Depth 60
        if ($identityReport.schema -cne 'task186-base-identity-controls-v1' -or
            $identityReport.total -ne 6 -or $identityReport.passed -ne 6 -or $identityReport.imported -ne 0 -or
            ($identityReport.control_ids -join ',') -cne ($identityIds -join ',') -or
            (($identityReport.controls | ForEach-Object { $_.id }) -join ',') -cne ($identityIds -join ',') -or
            @($identityReport.controls).Count -ne 6 -or @($identityReport.pending).Count -ne 0 -or $null -ne $identityReport.first_failure -or
            $identityReport.source_snapshot_sha256 -cne $sourceDigest -or
            $identityReport.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $identityReport.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
            $identityPlan.schema -cne 'task186-base-identity-plan-v1' -or @($identityPlan.controls).Count -ne 6 -or
            ($identityPlan.control_ids -join ',') -cne ($identityIds -join ',') -or
            $identityPlan.child_process_count -ne 0 -or $identityPlan.imported -ne 0 -or $identityPlan.stop_on_first_unexpected_failure -ne $true -or
            (Get-FileHash -LiteralPath $identityReportPath -Algorithm SHA256).Hash -cne (Get-FileHash -LiteralPath $identityExportPath -Algorithm SHA256).Hash) {
            throw 'task186_identity_report_invalid'
        }
        $identityRegression = $identityReport.regression
        if ($identityReport.regression_count -ne 1 -or $identityRegression.id -cne 'identity-normal-publish-reopen' -or
            $identityRegression.passed -ne $true -or
            ($identityRegression.expected | ConvertTo-Json -Depth 60 -Compress) -cne ($identityPlan.regression_expected | ConvertTo-Json -Depth 60 -Compress) -or
            ($identityRegression.expected | ConvertTo-Json -Depth 60 -Compress) -cne ($identityRegression.first_actual | ConvertTo-Json -Depth 60 -Compress) -or
            ($identityRegression.expected | ConvertTo-Json -Depth 60 -Compress) -cne ($identityRegression.reopened_actual | ConvertTo-Json -Depth 60 -Compress) -or
            ($identityRegression.expected.identity | ConvertTo-Json -Compress) -cne ($identityRegression.persisted_result_identity | ConvertTo-Json -Compress) -or
            $identityRegression.database_sha256 -cnotmatch '^[0-9a-f]{64}$' -or $identityRegression.active_sha256 -cnotmatch '^[0-9a-f]{64}$') {
            throw 'task186_identity_regression_invalid'
        }
        for ($identityIndex=0; $identityIndex -lt 6; $identityIndex++) {
            $identityRow = @($identityReport.controls)[$identityIndex]
            $identityPlanned = @($identityPlan.controls)[$identityIndex]
            $identityChanged = @($identityRow.expected_identity.PSObject.Properties | Where-Object {
                $_.Value -cne $identityRow.incoming_identity.($_.Name)
            } | ForEach-Object { $_.Name })
            if ($identityRow.id -cne $identityIds[$identityIndex] -or $identityPlanned.id -cne $identityIds[$identityIndex] -or
                $identityRow.passed -ne $true -or $identityRow.changed_field -cne $identityFields[$identityIndex] -or
                ($identityRow.changed_fields -join ',') -cne $identityFields[$identityIndex] -or
                ($identityChanged -join ',') -cne $identityJsonFields[$identityIndex] -or
                ($identityRow.expected_identity | ConvertTo-Json -Compress) -cne ($identityPlanned.baseline | ConvertTo-Json -Compress) -or
                ($identityRow.incoming_identity | ConvertTo-Json -Compress) -cne ($identityPlanned.incoming | ConvertTo-Json -Compress) -or
                $identityRow.write_rejection -cne 'resource_base_result_identity_mismatch' -or
                $identityRow.write_rejection -cne $identityPlanned.expected_write_rejection -or
                $identityRow.completion_rejection -cne 'resource_base_result_identity_mismatch' -or
                $identityRow.publication_rejection -cne 'resource_base_hash_missing' -or
                $identityRow.result_count_after_rejection -ne 0 -or $identityRow.invalid_state -cne 'invalid' -or $identityRow.published -ne $false -or
                $identityRow.query_resource_guid -cne $identityPlanned.baseline.resource_guid -or
                $identityRow.query_rejection -cne 'resource_identity_mismatch' -or $identityRow.query_rejection -cne $identityPlanned.expected_query_rejection -or
                $identityRow.published_database_unchanged -ne $true -or $identityRow.active_unchanged -ne $true -or
                ($identityRow.normal_query_after_rejection | ConvertTo-Json -Depth 60 -Compress) -cne ($identityRegression.expected | ConvertTo-Json -Depth 60 -Compress)) {
                throw ('task186_identity_control_invalid_' + $identityIds[$identityIndex])
            }
        }
        $identityHashes = @('identity-plan.json','task186-base-identity-controls.json') | ForEach-Object {
            [pscustomobject]@{name=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $baseEvidence $_) -Algorithm SHA256).Hash.ToLowerInvariant()}
        }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task186-base-identity-control-manifest.json') -Value ([pscustomobject]@{
            schema='task186-base-identity-export-v1';control_ids=$identityIds;control_count=6;passed=6;imported=0;pending=0
            regression_count=1;regression_passed=1;validated=$true;files=@($identityHashes)
        }) -MaximumBytes 65536
    }
    if ($Selector -in @('focused-task186-base-descriptor-controls','focused-task186-base-lifecycle-controls')) {
        $descriptorReportPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task186-base-descriptor-controls.json')
        $descriptorExportPath = Join-Path $baseEvidence 'task186-base-descriptor-controls.json'
        $descriptorReport = Get-Content -Raw -LiteralPath $descriptorReportPath | ConvertFrom-Json -Depth 60
        $descriptorPlan = Get-Content -Raw -LiteralPath (Join-Path $baseEvidence 'descriptor-plan.json') | ConvertFrom-Json -Depth 60
        $descriptorSubIds = @('I07.identity-ResourceGuid','I07.identity-LogicalPath','I07.identity-SourceHash','I07.identity-BuildEpoch',
            'I07.identity-StrategyVersion','I07.identity-BaseSchemaVersion','I07.identity-EnrichmentSchemaVersion','I07.placeholder-path','I07.missing-descriptor')
        $descriptorRegressionIds = @('descriptor-absent','descriptor-empty','descriptor-paths')
        if ($descriptorReport.schema -cne 'task186-base-descriptor-controls-v1' -or
            $descriptorReport.total -ne 1 -or $descriptorReport.passed -ne 1 -or $descriptorReport.imported -ne 0 -or
            ($descriptorReport.control_ids -join ',') -cne 'I07' -or @($descriptorReport.pending).Count -ne 0 -or $null -ne $descriptorReport.first_failure -or
            $descriptorReport.subcontrol_total -ne 9 -or $descriptorReport.subcontrol_passed -ne 9 -or
            ($descriptorReport.subcontrol_ids -join ',') -cne ($descriptorSubIds -join ',') -or
            (($descriptorReport.subcontrols | ForEach-Object { $_.id }) -join ',') -cne ($descriptorSubIds -join ',') -or
            @($descriptorReport.subcontrol_pending).Count -ne 0 -or @($descriptorReport.subcontrols).Count -ne 9 -or
            $descriptorReport.source_snapshot_sha256 -cne $sourceDigest -or
            $descriptorReport.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $descriptorReport.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
            $descriptorPlan.schema -cne 'task186-base-descriptor-plan-v1' -or @($descriptorPlan.negative_inputs).Count -ne 9 -or
            (($descriptorPlan.negative_inputs | ForEach-Object { $_.id }) -join ',') -cne ($descriptorSubIds -join ',') -or
            $descriptorPlan.child_process_count -ne 0 -or $descriptorPlan.imported -ne 0 -or $descriptorPlan.stop_on_first_unexpected_failure -ne $true -or
            $descriptorReport.regression_count -ne 3 -or
            (($descriptorReport.regressions | ForEach-Object { $_.id }) -join ',') -cne ($descriptorRegressionIds -join ',') -or
            ($descriptorPlan.regression_ids -join ',') -cne ($descriptorRegressionIds -join ',') -or
            (Get-FileHash -LiteralPath $descriptorReportPath -Algorithm SHA256).Hash -cne (Get-FileHash -LiteralPath $descriptorExportPath -Algorithm SHA256).Hash) {
            throw 'task186_descriptor_report_invalid'
        }
        for ($descriptorIndex=0; $descriptorIndex -lt 9; $descriptorIndex++) {
            $descriptorRow = @($descriptorReport.subcontrols)[$descriptorIndex]
            $descriptorInput = @($descriptorPlan.negative_inputs)[$descriptorIndex]
            if ($descriptorRow.passed -ne $true -or $descriptorRow.changed_field -cne $descriptorInput.changed_field -or
                $descriptorRow.expected_rejection -cne $descriptorInput.expected_rejection -or
                $descriptorRow.write_rejection -cne $descriptorInput.expected_rejection -or
                $descriptorRow.completion_rejection -cne $descriptorInput.expected_rejection -or
                $descriptorRow.persisted_rejection_code -cne $descriptorInput.expected_rejection -or $descriptorRow.invalid_state -cne 'invalid' -or
                $descriptorRow.publication_rejection -cne 'resource_base_hash_missing' -or $descriptorRow.published -ne $false -or
                $descriptorRow.normal_database_unchanged -ne $true -or $descriptorRow.normal_pointer_unchanged -ne $true) {
                throw ('task186_descriptor_subcontrol_invalid_' + $descriptorSubIds[$descriptorIndex])
            }
        }
        for ($descriptorIndex=0; $descriptorIndex -lt 3; $descriptorIndex++) {
            $descriptorRegression = @($descriptorReport.regressions)[$descriptorIndex]
            $descriptorExpected = @($descriptorPlan.regression_expected)[$descriptorIndex]
            if ($descriptorRegression.passed -ne $true -or $descriptorRegression.enrichment_job_created -ne $false -or
                ($descriptorRegression.expected | ConvertTo-Json -Depth 60 -Compress) -cne ($descriptorExpected | ConvertTo-Json -Depth 60 -Compress) -or
                ($descriptorRegression.first_actual | ConvertTo-Json -Depth 60 -Compress) -cne ($descriptorExpected | ConvertTo-Json -Depth 60 -Compress) -or
                ($descriptorRegression.reopened_actual | ConvertTo-Json -Depth 60 -Compress) -cne ($descriptorExpected | ConvertTo-Json -Depth 60 -Compress) -or
                ($descriptorRegression.persisted_descriptor_identity | ConvertTo-Json -Compress) -cne ($descriptorExpected.descriptor_identity | ConvertTo-Json -Compress)) {
                throw ('task186_descriptor_regression_invalid_' + $descriptorRegressionIds[$descriptorIndex])
            }
        }
        if (($descriptorReport.identity_regression.control_ids -join ',') -cne 'I01,I02,I03,I04,I05,I06' -or
            ($descriptorPlan.identity_regression_ids -join ',') -cne 'I01,I02,I03,I04,I05,I06' -or
            $descriptorReport.identity_regression.passed -ne 6 -or $descriptorReport.identity_regression.imported -ne 0 -or
            $descriptorReport.identity_regression.report_file -cne 'task186-base-identity-controls.json' -or
            $descriptorReport.identity_regression.report_sha256 -cne (Get-FileHash -LiteralPath (Join-Path $baseEvidence 'task186-base-identity-controls.json') -Algorithm SHA256).Hash.ToLowerInvariant()) {
            throw 'task186_descriptor_identity_regression_invalid'
        }
        $descriptorHashes = @('descriptor-plan.json','task186-base-descriptor-controls.json','identity-plan.json','task186-base-identity-controls.json') | ForEach-Object {
            [pscustomobject]@{name=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $baseEvidence $_) -Algorithm SHA256).Hash.ToLowerInvariant()}
        }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task186-base-descriptor-control-manifest.json') -Value ([pscustomobject]@{
            schema='task186-base-descriptor-export-v1';control_ids=@('I07');control_count=1;passed=1;imported=0;pending=0
            subcontrol_count=9;subcontrol_passed=9;regression_count=3;regression_passed=3;identity_regression_count=6;validated=$true;files=@($descriptorHashes)
        }) -MaximumBytes 65536
    }
    if ($Selector -ceq 'focused-task186-base-lifecycle-controls') {
        $lifecycleExport = Join-Path $baseEvidence 'task186-base-lifecycle-controls.json'
        $lifecycleOriginal = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task186-base-lifecycle-controls.json')
        $lifecycle = Get-Content -LiteralPath $lifecycleExport -Raw | ConvertFrom-Json -Depth 80
        $lifecyclePlan = Get-Content -LiteralPath (Join-Path $baseEvidence 'lifecycle-plan.json') -Raw | ConvertFrom-Json -Depth 80
        $lifecycleIds = @('I08.attempt-missing','I08.attempt-other-resource','I08.attempt-failed','I08.attempt-cancelled',
            'I08.attempt-state','I08.fact-field','I08.fact-order','I08.fact-count','I08.fact-cross-resource',
            'I08.diagnostic-count','I08.diagnostic-cross-resource','I08.terminal-diagnostic-count','I08.diagnostic-path',
            'I08.enrichment-job','I08.duplicate-result','I08.duplicate-terminal','I08.lifecycle-missing','I08.proof-missing-reopen')
        $lifecycleErrors = @('resource_base_attempt_missing','resource_base_attempt_identity_mismatch',
            'resource_base_attempt_not_completed','resource_base_attempt_not_completed','resource_base_attempt_state_invalid',
            'resource_base_attempt_facts_mismatch','resource_base_attempt_facts_mismatch','resource_base_fact_count_mismatch',
            'resource_base_fact_count_mismatch','resource_base_diagnostic_count_mismatch','resource_base_diagnostic_count_mismatch',
            'resource_base_attempt_diagnostic_count_mismatch','resource_base_diagnostic_identity_or_ordinal_mismatch',
            'resource_base_enrichment_job_forbidden','resource_base_duplicate_result','unknown_attempt',
            'resource_base_lifecycle_missing','resource_base_attempt_proof_missing')
        if ($lifecycle.schema -cne 'task186-base-lifecycle-controls-v1' -or $lifecycle.total -ne 1 -or $lifecycle.passed -ne 1 -or
            ($lifecycle.control_ids -join ',') -cne 'I08' -or $lifecycle.imported -ne 0 -or @($lifecycle.pending).Count -ne 0 -or
            $null -ne $lifecycle.first_failure -or $lifecycle.subcontrol_total -ne 18 -or $lifecycle.subcontrol_passed -ne 18 -or
            @($lifecycle.subcontrol_pending).Count -ne 0 -or @($lifecycle.subcontrols).Count -ne 18 -or
            ($lifecycle.subcontrol_ids -join ',') -cne ($lifecycleIds -join ',') -or
            (($lifecycle.subcontrols | ForEach-Object {$_.id}) -join ',') -cne ($lifecycleIds -join ',') -or
            $lifecycle.source_snapshot_sha256 -cne $sourceDigest -or
            $lifecycle.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $lifecycle.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256'] -or
            $lifecyclePlan.schema -cne 'task186-base-lifecycle-plan-v1' -or ($lifecyclePlan.control_ids -join ',') -cne 'I08' -or
            ($lifecyclePlan.subcontrol_ids -join ',') -cne ($lifecycleIds -join ',') -or @($lifecyclePlan.negative_inputs).Count -ne 16 -or
            @($lifecyclePlan.extra_inputs).Count -ne 2 -or $lifecyclePlan.child_process_count -ne 0 -or $lifecyclePlan.imported -ne 0 -or
            $lifecyclePlan.stop_on_first_unexpected_failure -ne $true -or
            (Get-FileHash -LiteralPath $lifecycleOriginal -Algorithm SHA256).Hash -cne (Get-FileHash -LiteralPath $lifecycleExport -Algorithm SHA256).Hash) {
            throw 'task186_lifecycle_report_invalid'
        }
        for ($lifecycleIndex=0; $lifecycleIndex -lt 18; $lifecycleIndex++) {
            $lifecycleRow = @($lifecycle.subcontrols)[$lifecycleIndex]
            $lifecycleInput = if ($lifecycleIndex -lt 16) { @($lifecyclePlan.negative_inputs)[$lifecycleIndex] } else { @($lifecyclePlan.extra_inputs)[$lifecycleIndex-16] }
            $publicationError = if ($lifecycleIndex -eq 17) {'resource_base_attempt_proof_missing'} else {'resource_base_hash_missing'}
            $expectedState = if ($lifecycleIndex -in @(14,15)) {'building'} elseif ($lifecycleIndex -eq 17) {'valid_complete'} else {'invalid'}
            if ($lifecycleRow.passed -ne $true -or $lifecycleInput.id -cne $lifecycleIds[$lifecycleIndex] -or
                $lifecycleInput.expected_rejection -cne $lifecycleErrors[$lifecycleIndex] -or
                $lifecycleRow.rejection -cne $lifecycleErrors[$lifecycleIndex] -or $lifecycleRow.publication_rejection -cne $publicationError -or
                $lifecycleRow.candidate_status -cne $expectedState -or $lifecycleRow.published -ne $false -or
                $lifecycleRow.normal_database_unchanged -ne $true -or $lifecycleRow.normal_pointer_unchanged -ne $true) {
                throw ('task186_lifecycle_subcontrol_invalid_' + $lifecycleIds[$lifecycleIndex])
            }
            if (($expectedState -ceq 'invalid' -and $lifecycleRow.persisted_rejection_code -cne $lifecycleErrors[$lifecycleIndex]) -or
                ($expectedState -cne 'invalid' -and $null -ne $lifecycleRow.persisted_rejection_code)) { throw 'task186_lifecycle_persisted_rejection_invalid' }
        }
        if ($lifecycle.normal.passed -ne $true -or $lifecycle.normal.id -cne 'lifecycle-normal-publish-reopen' -or
            @($lifecycle.normal.authority).Count -ne 2 -or @($lifecycle.normal.reopened_actual).Count -ne 2 -or
            ($lifecycle.normal.expected | ConvertTo-Json -Depth 80 -Compress) -cne ($lifecyclePlan.normal_expected | ConvertTo-Json -Depth 80 -Compress) -or
            ($lifecycle.normal.first_actual | ConvertTo-Json -Depth 80 -Compress) -cne ($lifecyclePlan.normal_expected | ConvertTo-Json -Depth 80 -Compress) -or
            ($lifecycle.normal.reopened_actual | ConvertTo-Json -Depth 80 -Compress) -cne ($lifecyclePlan.normal_expected | ConvertTo-Json -Depth 80 -Compress)) {
            throw 'task186_lifecycle_normal_invalid'
        }
        for ($lifecycleIndex=0; $lifecycleIndex -lt 2; $lifecycleIndex++) {
            $authority = @($lifecycle.normal.authority)[$lifecycleIndex]
            $expectedResource = @($lifecyclePlan.normal_expected)[$lifecycleIndex]
            if ($authority.attempt_id -cne ('attempt-' + $expectedResource.identity.resource_guid) -or
                $authority.resource_guid -cne $expectedResource.identity.resource_guid -or $authority.source_path -cne $expectedResource.identity.logical_path -or
                $authority.state -cne 'completed' -or $authority.fact_count -ne @($expectedResource.facts).Count -or
                $authority.batch_count -ne @($expectedResource.facts).Count -or $authority.diagnostic_count -ne @($expectedResource.diagnostics).Count -or
                $authority.fact_sha256 -cnotmatch '^[a-f0-9]{64}$') { throw 'task186_lifecycle_authority_invalid' }
        }
        if ($lifecycle.rollback.passed -ne $true -or $lifecycle.rollback.terminal_hook_reached -ne $true -or
            $lifecycle.rollback.attempt_count -ne 0 -or $lifecycle.rollback.proof_count -ne 0 -or
            $lifecycle.rollback.provisional_count -ne 0 -or $lifecycle.rollback.evidence_count -ne 0 -or $lifecycle.rollback.result_count -ne 0 -or
            ($lifecycle.adjacent.control_ids -join ',') -cne 'I01,I02,I03,I04,I05,I06,I07' -or $lifecycle.adjacent.passed -ne 7 -or
            ($lifecyclePlan.adjacent_control_ids -join ',') -cne 'I01,I02,I03,I04,I05,I06,I07' -or $lifecycle.adjacent.imported -ne 0 -or
            $lifecycle.adjacent.descriptor_report_sha256 -cne (Get-FileHash -LiteralPath (Join-Path $baseEvidence 'task186-base-descriptor-controls.json') -Algorithm SHA256).Hash.ToLowerInvariant() -or
            $lifecycle.adjacent.identity_report_sha256 -cne (Get-FileHash -LiteralPath (Join-Path $baseEvidence 'task186-base-identity-controls.json') -Algorithm SHA256).Hash.ToLowerInvariant()) {
            throw 'task186_lifecycle_adjacent_invalid'
        }
        $lifecycleHashes = @('lifecycle-plan.json','task186-base-lifecycle-controls.json','descriptor-plan.json','task186-base-descriptor-controls.json','identity-plan.json','task186-base-identity-controls.json') | ForEach-Object {
            [pscustomobject]@{name=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $baseEvidence $_) -Algorithm SHA256).Hash.ToLowerInvariant()}
        }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task186-base-lifecycle-control-manifest.json') -Value ([pscustomobject]@{
            schema='task186-base-lifecycle-export-v1';control_ids=@('I08');control_count=1;passed=1;imported=0;pending=0
            subcontrol_count=18;subcontrol_passed=18;regression_count=2;regression_passed=2;adjacent_control_count=7;validated=$true;files=@($lifecycleHashes)
        }) -MaximumBytes 65536
    }
    if ($Selector -ceq 'focused-task186-base-legacy-isolation') {
        $legacyReportPath = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task186-base-legacy-isolation-controls.json')
        $legacyReport = Get-Content -Raw -LiteralPath $legacyReportPath -Encoding UTF8 | ConvertFrom-Json -Depth 60
        $isolationPlan = Get-Content -Raw -LiteralPath (Join-Path $baseEvidence 'legacy-isolation-plan.json') | ConvertFrom-Json -Depth 60
        $isolationGraph = Get-Content -Raw -LiteralPath (Join-Path $baseEvidence 'l02-graph-isolation.json') | ConvertFrom-Json -Depth 60
        $legacyOriginalRoot = Split-Path $legacyReportPath
        $legacyArtifacts = @('l01-v5-snapshot.json','l01-v5.sqlite','l02-graph-isolation.json','l02-child.stdout.log','l02-child.stderr.log','l02-child-result.json','l02-child-process.json')
        $legacySelectors = @('focused-task186-base-snapshot','focused-task186-draft-retirement','focused-task186-base-behavior-controls','focused-task186-base-publisher-faults',
            'focused-task186-base-hash-controls','focused-task186-base-query-controls','focused-task186-base-query-remaining','focused-task186-base-cancellation',
            'focused-task186-base-legacy-isolation','focused-task186-base-identity-controls','focused-task186-base-descriptor-controls','focused-task186-base-lifecycle-controls',
            'task186-query-reopen-child','task186-production-isolation-child')
        function Assert-LegacyJsonEqual($Actual, $Expected, [string] $Reason) {
            if ((ConvertTo-Json -InputObject $Actual -Depth 80 -Compress) -cne (ConvertTo-Json -InputObject $Expected -Depth 80 -Compress)) {
                throw ('task186_legacy_payload_' + $Reason)
            }
        }
        if ($legacyReport.schema -cne 'task186-base-legacy-isolation-controls-v2' -or $isolationPlan.schema -cne 'task186-base-legacy-isolation-plan-v2' -or
            $legacyReport.total -ne 2 -or $legacyReport.passed -ne 2 -or $legacyReport.imported -ne 0 -or
            ($legacyReport.control_ids -join ',') -cne 'L01,L02' -or @($legacyReport.controls).Count -ne 2 -or
            ($isolationPlan.control_ids -join ',') -cne 'L01,L02' -or $isolationPlan.imported -ne 0 -or
            (($legacyReport.controls | ForEach-Object { $_.id }) -join ',') -cne 'L01,L02' -or
            @($legacyReport.controls | Where-Object { $_.passed -ne $true }).Count -ne 0 -or
            @($legacyReport.pending).Count -ne 0 -or $null -ne $legacyReport.first_failure -or
            $isolationPlan.child_process_count -ne 1 -or $isolationPlan.child_timeout_seconds -ne 30 -or $isolationPlan.child_memory_limit_bytes -ne 1073741824 -or
            $isolationPlan.stop_on_first_unexpected_failure -ne $true -or ($isolationPlan.selectors -join ',') -cne ($legacySelectors -join ',') -or
            ($isolationPlan.artifact_names -join ',') -cne ($legacyArtifacts -join ',') -or
            $legacyReport.plan_sha256 -cne (Get-FileHash -LiteralPath (Join-Path $baseEvidence 'legacy-isolation-plan.json') -Algorithm SHA256).Hash.ToLowerInvariant()) {
            throw 'task186_legacy_report_invalid'
        }
        foreach ($bound in @($legacyReport,$isolationPlan,$isolationGraph)) {
            if ($bound.source_snapshot_sha256 -cne $sourceDigest -or
                $bound.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
                $bound.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) { throw 'task186_legacy_build_binding' }
        }
        $legacyFiles = @('legacy-isolation-plan.json','task186-base-legacy-isolation-controls.json') + $legacyArtifacts
        foreach ($name in $legacyFiles) {
            if ((Get-FileHash -LiteralPath (Join-Path $legacyOriginalRoot $name) -Algorithm SHA256).Hash -cne
                (Get-FileHash -LiteralPath (Join-Path $baseEvidence $name) -Algorithm SHA256).Hash) { throw 'task186_legacy_export_drift' }
        }
        $legacyRow = @($legacyReport.controls)[0]
        $expectedBaselineHash = '2ae7c877da1e1d443ea1ca020c75c67ce1aa64230a4798d955ca6f6f079dea52'
        if ($isolationPlan.expected_baseline_logical_sha256 -cne $expectedBaselineHash -or $legacyRow.expected_logical_sha256 -cne $expectedBaselineHash -or
            $legacyRow.before_close_logical_sha256 -cne $expectedBaselineHash -or $legacyRow.reopened_logical_sha256 -cne $expectedBaselineHash -or
            $legacyRow.sealed_inputs_unchanged -ne $true -or @($legacyRow.legacy_rejections).Count -ne 2 -or
            ($legacyRow.legacy_rejections.branch -join ',') -cne 'coverage,staging' -or
            @($isolationPlan.legacy_inputs).Count -ne 2 -or $isolationPlan.legacy_expected_rejection -cne 'legacy_query_entry_retired_for_task186_base') {
            throw 'task186_legacy_baseline_invalid'
        }
        $expectedSeals = @(
            [pscustomobject]@{name='CollectBaseline.cs';sha256='5a0e1e007c395cccf94126b2661e778dcbf1dc6721439bc2179fe0d969a19145'},
            [pscustomobject]@{name='baseline.sqlite';sha256='0a0dc03bbf82dfb7af1915192c94cafd2f249157153d2beeb08ca2410401e7d5'},
            [pscustomobject]@{name='snapshot.json';sha256='a956f702caf8b278ebecddb649e3c93c786507db97c75a176ad4225fcb2e32c4'})
        Assert-LegacyJsonEqual @($isolationPlan.sealed_files) $expectedSeals 'plan_seals'
        Assert-LegacyJsonEqual @($legacyRow.sealed_files_before) $expectedSeals 'seals_before'
        Assert-LegacyJsonEqual @($legacyRow.sealed_files_after) $expectedSeals 'seals_after'
        foreach ($sealedFile in $expectedSeals) {
            $sealedPath = Join-Path $state.HarnessEnvironment['RESDB_TASK186_SEALED_BASELINE'] $sealedFile.name
            if ((Get-FileHash -LiteralPath $sealedPath -Algorithm SHA256).Hash.ToLowerInvariant() -cne $sealedFile.sha256) { throw 'task186_legacy_seal_drift' }
        }
        $sealedSnapshot = Get-Content -Raw -LiteralPath (Join-Path $state.HarnessEnvironment['RESDB_TASK186_SEALED_BASELINE'] 'snapshot.json') | ConvertFrom-Json -Depth 60
        $baselineSnapshot = Get-Content -Raw -LiteralPath (Join-Path $baseEvidence 'l01-v5-snapshot.json') | ConvertFrom-Json -Depth 60
        Assert-LegacyJsonEqual $isolationPlan.expected_baseline_snapshot $sealedSnapshot 'plan_snapshot'
        Assert-LegacyJsonEqual $baselineSnapshot $sealedSnapshot 'snapshot'
        Assert-LegacyJsonEqual $legacyRow.snapshot $baselineSnapshot 'reported_snapshot'
        Assert-LegacyJsonEqual @($legacyRow.tree_after) @($legacyRow.tree_before) 'legacy_tree'
        if ($baselineSnapshot.SchemaVersion -ne 5 -or $baselineSnapshot.SchemaIdentity -cne 'external-fact-staging-v5' -or
            $baselineSnapshot.CoverageSchema -cne 'external-source-coverage-v1' -or $baselineSnapshot.LogicalContentSha256 -cne $expectedBaselineHash -or
            $legacyRow.database_sha256 -cne (Get-FileHash -LiteralPath (Join-Path $baseEvidence 'l01-v5.sqlite') -Algorithm SHA256).Hash.ToLowerInvariant()) { throw 'task186_legacy_snapshot_binding' }
        for ($index=0; $index -lt 2; $index++) {
            $inputPlan = @($isolationPlan.legacy_inputs)[$index]; $observed = @($legacyRow.legacy_rejections)[$index]
            $expectedStaging = if ($index -eq 0) { 'external-fact-staging-v5' } else { 'task186-resource-base-dev-v2' }
            $expectedCoverage = if ($index -eq 0) { 'task186-resource-scope-dev-v2' } else { 'external-source-coverage-v1' }
            if ($inputPlan.branch -cne @('coverage','staging')[$index] -or $observed.branch -cne $inputPlan.branch -or
                $inputPlan.staging_schema -cne $expectedStaging -or $inputPlan.coverage_schema -cne $expectedCoverage -or
                $observed.generation.staging_schema -cne $expectedStaging -or $observed.generation.coverage_schema -cne $expectedCoverage -or
                $observed.generation.generation -cne 'g1' -or $observed.generation.logical_content_sha256 -cne $expectedBaselineHash -or
                $observed.database_absent_before -ne $true -or $observed.database_absent -ne $true -or
                (Test-Path -LiteralPath $observed.generation.database_path) -or
                $observed.rejection -cne $isolationPlan.legacy_expected_rejection) { throw 'task186_legacy_guard_input' }
        }
        $isolationRow = @($legacyReport.controls)[1]
        $isolationProcess = Get-Content -Raw -LiteralPath (Join-Path $baseEvidence 'l02-child-process.json') | ConvertFrom-Json
        $isolationReceipt = Get-Content -Raw -LiteralPath (Join-Path $baseEvidence 'l02-child-result.json') | ConvertFrom-Json -Depth 60
        if ($isolationReceipt.schema -cne 'task186-production-isolation-child-v2' -or $isolationReceipt.load_context -cne 'task186-ordinary-production' -or
            $isolationProcess.exit_code -ne 0 -or $isolationProcess.budget_exceeded -ne $false -or
            $isolationProcess.receipt_present -ne $true -or $isolationReceipt.passed -ne $true -or
            $isolationProcess.parent_process_id -le 0 -or $isolationProcess.child_process_id -le 0 -or
            $isolationProcess.child_process_id -eq $isolationProcess.parent_process_id -or
            $isolationProcess.parent_process_id -ne $isolationRow.parent_process_id -or
            $isolationProcess.child_process_id -ne $isolationRow.child_process_id -or $isolationReceipt.process_id -ne $isolationRow.child_process_id -or
            $isolationProcess.elapsed_milliseconds -lt 0 -or $isolationProcess.elapsed_milliseconds -gt 30000 -or
            $isolationProcess.observed_peak_working_set_bytes -lt 0 -or $isolationProcess.observed_peak_working_set_bytes -gt 1073741824 -or $isolationProcess.sample_count -lt 0 -or
            $isolationReceipt.dev_database_absent -ne $true -or @($isolationReceipt.positive_v5_controls).Count -ne 2 -or
            @($isolationReceipt.rejections).Count -ne 3 -or @($isolationReceipt.metadata).Count -ne 2 -or
            @($isolationReceipt.selector_rejections).Count -ne $legacySelectors.Count -or
            (($isolationReceipt.selector_rejections | ForEach-Object { $_.selector }) -join ',') -cne ($legacySelectors -join ',')) {
            throw 'task186_production_isolation_invalid'
        }
        Assert-LegacyJsonEqual $isolationReceipt $isolationRow.actual 'child_receipt'
        Assert-LegacyJsonEqual $isolationReceipt.graph_isolation $isolationGraph 'graph_receipt'
        foreach ($field in @('source_snapshot_sha256','harness_build_sha256','production_build_sha256')) {
            if ($isolationReceipt.$field -cne $legacyReport.$field) { throw 'task186_legacy_child_build_binding' }
        }
        foreach ($observed in $isolationReceipt.selector_rejections) {
            if ($observed.exit_code -ne 1 -or -not $observed.stderr.Contains('Unknown argument: ' + $observed.selector, [StringComparison]::Ordinal)) { throw 'task186_production_selector_invalid' }
        }
        if ($isolationPlan.coverage_input.coverage_schema -cne 'task186-resource-scope-dev-v2' -or $isolationPlan.coverage_input.policy -cne 'DurableDefault' -or
            $isolationPlan.coverage_input.expected_exception -cne 'Rice.UnityResDB.FactAggregator.AggregatorContractException' -or
            $isolationPlan.coverage_input.expected_rejection -cne 'coverage_policy_invalid' -or
            $isolationPlan.control_expected_exception -cne 'Rice.UnityResDB.FactAggregator.PublicationContractException' -or
            $isolationPlan.control_expected_rejection -cne 'publication_schema_mismatch' -or @($isolationPlan.control_inputs).Count -ne 2) { throw 'task186_legacy_plan_inputs' }
        $coverage = @($isolationReceipt.rejections)[0]
        if ($coverage.input -cne $isolationPlan.coverage_input.coverage_schema -or $coverage.input_details.coverage_schema -cne $coverage.input -or
            $coverage.input_details.policy -cne 'DurableDefault' -or $coverage.input_details.database_absent_before -ne $true -or
            $coverage.input_details.database_path -ine (Join-Path $isolationReceipt.child_root 'must-not-create.sqlite') -or
            (Test-Path -LiteralPath $coverage.input_details.database_path) -or
            $coverage.exception_type -cne $isolationPlan.coverage_input.expected_exception -or $coverage.code -cne $isolationPlan.coverage_input.expected_rejection) { throw 'task186_legacy_coverage_rejection' }
        for ($index=0; $index -lt 2; $index++) {
            $inputPlan = @($isolationPlan.control_inputs)[$index]; $positive = @($isolationReceipt.positive_v5_controls)[$index]; $negative = @($isolationReceipt.rejections)[$index+1]
            $expectedId = @('active','manifest')[$index]
            $expectedOrdinary = @('unity-resdb-external-active-v1','unity-resdb-external-generation-v1')[$index]
            $expectedDevelopment = @('task186-active-generation-dev-v2','task186-generation-manifest-dev-v2')[$index]
            if ($inputPlan.id -cne $expectedId -or $inputPlan.ordinary_schema -cne $expectedOrdinary -or $inputPlan.development_schema -cne $expectedDevelopment -or
                $positive.id -cne $expectedId -or $positive.passed -ne $true -or $positive.parsed_canonical_json -cne $inputPlan.ordinary_json -or
                $negative.input -cne $expectedDevelopment -or $negative.exception_type -cne $isolationPlan.control_expected_exception -or $negative.code -cne $isolationPlan.control_expected_rejection) { throw 'task186_legacy_control_outcome' }
            Assert-LegacyJsonEqual $positive.input $inputPlan 'positive_control_input'
            Assert-LegacyJsonEqual $negative.input_details $inputPlan 'negative_control_input'
            $ordinary = ConvertFrom-Json -InputObject $inputPlan.ordinary_json
            $development = ConvertFrom-Json -InputObject $inputPlan.development_json
            if ($ordinary.schema -cne $expectedOrdinary -or $development.schema -cne $expectedDevelopment -or
                $ordinary.staging_schema -cne 'external-fact-staging-v5' -or $ordinary.coverage_schema -cne 'external-source-coverage-v1') { throw 'task186_legacy_control_schema' }
            $ordinary.schema = $expectedDevelopment
            Assert-LegacyJsonEqual $development $ordinary 'only_control_schema_changed'
        }
        if ($isolationGraph.schema -cne 'task186-graph-isolation-v1' -or $isolationGraph.validated -ne $true -or
            @($isolationGraph.graphs).Count -ne 2 -or ($isolationGraph.graphs.graph -join ',') -cne 'Harness,Production' -or
            $isolationGraph.harness_assembly -ine $assembly -or $isolationGraph.production_host -ine $state.HarnessEnvironment['UNITY_RESDB_PRODUCTION_SIDECAR_PATH']) { throw 'task186_legacy_graph_header' }
        for ($index=0; $index -lt 2; $index++) {
            $graph = @($isolationGraph.graphs)[$index]
            $graphRoot = if ($index -eq 0) { $state.Layout.HarnessGraphRoot } else { $state.Layout.ProductionGraphRoot }
            $otherRoot = if ($index -eq 0) { $state.Layout.ProductionGraphRoot } else { $state.Layout.HarnessGraphRoot }
            $expectedCount = @(4,5)[$index]
            if ($graph.root -ine $graphRoot -or (Test-ValidationPathDescendant -Path $graphRoot -Root $otherRoot) -or
                $graphRoot -ieq $otherRoot -or @($graph.directories).Count -ne 2*$expectedCount -or
                @($graph.directories | Where-Object { $_.kind -ceq 'bin' }).Count -ne $expectedCount -or
                @($graph.directories | Where-Object { $_.kind -ceq 'obj' }).Count -ne $expectedCount) { throw 'task186_legacy_graph_layout' }
            $null = Assert-ValidationNoReparsePath -Path $graphRoot
            $actualDirectories = @(Get-ChildItem -LiteralPath $graphRoot -Directory -Recurse | Where-Object { $_.Name -in @('bin','obj') } | ForEach-Object { [pscustomobject]@{kind=$_.Name;path=$_.FullName} })
            Assert-LegacyJsonEqual @($graph.directories) $actualDirectories 'actual_graph_directories'
            foreach ($directory in $graph.directories) {
                $null = Assert-ValidationNoReparsePath -Path $directory.path
                if (-not (Test-ValidationPathDescendant -Path $directory.path -Root $graphRoot) -or (Test-ValidationPathDescendant -Path $directory.path -Root $otherRoot)) { throw 'task186_legacy_graph_directory' }
            }
        }
        if (($isolationPlan.metadata_assemblies -join ',') -cne 'UnityResDB.ProjectService.Poc.dll,UnityResDB.FactAggregator.Poc.dll' -or
            ($isolationPlan.forbidden_type_fragments -join ',') -cne 'ResourceBase,Task186' -or ($isolationPlan.forbidden_methods -join ',') -cne 'PublishBase,AttachResourceBaseStore') { throw 'task186_legacy_metadata_plan' }
        for ($index=0; $index -lt 2; $index++) {
            $metadataRow = @($isolationReceipt.metadata)[$index]
            $expectedPath = Join-Path (Split-Path $isolationGraph.production_host) (@($isolationPlan.metadata_assemblies)[$index])
            if ($metadataRow.path -ine $expectedPath -or $metadataRow.type_count -le 0 -or $metadataRow.method_count -le 0 -or
                @($metadataRow.forbidden_types).Count -ne 0 -or @($metadataRow.forbidden_methods).Count -ne 0 -or @($metadataRow.forbidden_selectors).Count -ne 0 -or
                -not (Test-ValidationPathDescendant -Path $metadataRow.path -Root $state.Layout.ProductionGraphRoot) -or
                (Test-ValidationPathDescendant -Path $metadataRow.path -Root $state.Layout.HarnessGraphRoot) -or
                (Get-FileHash -LiteralPath $metadataRow.path -Algorithm SHA256).Hash.ToLowerInvariant() -cne $metadataRow.sha256) { throw 'task186_production_metadata_invalid' }
        }
        $legacyHashes = @($legacyFiles | ForEach-Object {
            $file = Get-Item -LiteralPath (Join-Path $baseEvidence $_)
            if ($file.Length -gt 33554432) { throw 'task186_legacy_evidence_file_limit' }
            [pscustomobject]@{name=$_;sha256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant();bytes=$file.Length}
        })
        if (($legacyHashes | Measure-Object -Property bytes -Sum).Sum -gt 268435456) { throw 'task186_legacy_evidence_size_limit' }
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'task186-base-legacy-isolation-control-manifest.json') -Value ([pscustomobject]@{
            schema='task186-base-legacy-isolation-export-v2';control_ids=@('L01','L02');control_count=2;passed=2;imported=0;pending=0;first_failure=$null;validated=$true
            source_snapshot_sha256=$sourceDigest;harness_build_sha256=$legacyReport.harness_build_sha256;production_build_sha256=$legacyReport.production_build_sha256;files=$legacyHashes
        }) -MaximumBytes 65536
    }
    if ($Selector -ceq 'focused-animation-shell') {
        $semanticPlanPath = Join-Path $semanticEvidence 'plan.json'
        $semanticDetailPath = Join-Path $semanticEvidence 'detail.json'
        $semanticPlan = Get-Content -LiteralPath $semanticPlanPath -Raw -Encoding UTF8 | ConvertFrom-Json -Depth 100
        $semanticDetail = Get-Content -LiteralPath $semanticDetailPath -Raw -Encoding UTF8 | ConvertFrom-Json -Depth 100
        $semanticCaseIds = @('A01','A02','A03','A04','A05','A06','A07','A08','A09','A10','A11','A12','A13','A14','A15','A16')
        if ($semanticPlan.schema -cne 'task181-plan-v1' -or $semanticPlan.expected_calls -ne 48 -or
            $semanticPlan.imported -ne 0 -or @($semanticPlan.fixtures).Count -ne 48 -or
            ($semanticPlan.expected_cases -join ',') -cne ($semanticCaseIds -join ',') -or
            $semanticDetail.schema -cne 'task181-semantic-detail-v2' -or -not $semanticDetail.complete -or
            $semanticDetail.expected_case_count -ne 16 -or $semanticDetail.expected_call_count -ne 48 -or
            $semanticDetail.executed -ne 48 -or $semanticDetail.imported -ne 0 -or @($semanticDetail.pending).Count -ne 0 -or
            @($semanticDetail.rows).Count -ne 48 -or
            $semanticDetail.source_snapshot_sha256 -cne $sourceDigest -or
            $semanticDetail.repository_identity -cne $state.Context.RootState.RepositoryIdentity -or
            $semanticDetail.harness_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256'] -or
            $semanticDetail.production_build_sha256 -cne $state.HarnessEnvironment['PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256']) {
            throw 'semantic_detail_identity_or_completeness'
        }
        $semanticKeys = @()
        foreach ($semanticRow in $semanticDetail.rows) {
            $semanticKey = $semanticRow.case_id + '/' + $semanticRow.subcontrol
            $semanticKeys += $semanticKey
            $semanticFixture = @($semanticPlan.fixtures | Where-Object {
                $_.Case -ceq $semanticRow.case_id -and $_.Control -ceq $semanticRow.subcontrol
            })
            $semanticInputHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData(
                [Text.Encoding]::UTF8.GetBytes($semanticRow.fixture_text))).ToLowerInvariant()
            if ($semanticFixture.Count -ne 1 -or $semanticFixture[0].Yaml -cne $semanticRow.fixture_text -or
                $semanticInputHash -cne $semanticRow.fixture_sha256 -or $semanticRow.expected_identity.SourceHash -cne $semanticInputHash -or
                -not $semanticRow.passed -or $null -ne $semanticRow.error -or
                $semanticRow.actual.Status -cne $semanticRow.expected.Status -or
                $semanticRow.actual.Reason -cne $semanticRow.expected.Reason -or
                $semanticRow.actual.CanCommit -ne $semanticRow.expected.can_commit -or
                $semanticRow.actual.ProviderSuccess -ne $semanticRow.expected.can_commit -or
                $semanticRow.actual.Terminal -cne $(if ($semanticRow.expected.can_commit) { 'FileCompleted' } else { 'FileFailed' }) -or
                $semanticRow.actual.EnrichmentJobCreated -ne $false -or
                ($semanticRow.actual.ObservedFacts | ConvertTo-Json -Depth 80 -Compress) -cne ($semanticRow.expected.facts | ConvertTo-Json -Depth 80 -Compress) -or
                ($semanticRow.actual.DeferredFields | ConvertTo-Json -Depth 80 -Compress) -cne ($semanticRow.expected.deferred_fields | ConvertTo-Json -Depth 80 -Compress) -or
                ($semanticRow.actual.Identity | ConvertTo-Json -Depth 80 -Compress) -cne ($semanticRow.actual_identity | ConvertTo-Json -Depth 80 -Compress)) {
                throw ('semantic_row_binding_or_difference:' + $semanticKey)
            }
            if (($semanticRow.expected.can_commit -and
                ($semanticRow.actual.Facts | ConvertTo-Json -Depth 80 -Compress) -cne ($semanticRow.expected.facts | ConvertTo-Json -Depth 80 -Compress)) -or
                (-not $semanticRow.expected.can_commit -and @($semanticRow.actual.Facts).Count -ne 0)) {
                throw ('semantic_publishable_facts_difference:' + $semanticKey)
            }
            $semanticRawPath = Join-Path $semanticEvidence ($semanticRow.case_id + '-' + $semanticRow.subcontrol + '.raw.json')
            $null = Assert-ValidationNoReparsePath -Path $semanticRawPath
            $semanticRaw = Get-Content -LiteralPath $semanticRawPath -Raw -Encoding UTF8 | ConvertFrom-Json -Depth 100
            if ($null -ne $semanticRaw.raw_error -or
                ($semanticRaw.actual | ConvertTo-Json -Depth 80 -Compress) -cne ($semanticRow.actual | ConvertTo-Json -Depth 80 -Compress)) {
                throw ('semantic_raw_binding:' + $semanticKey)
            }
        }
        if (@($semanticKeys | Sort-Object -Unique).Count -ne 48 -or
            (($semanticPlan.fixtures | ForEach-Object { $_.Case + '/' + $_.Control }) -join ',') -cne ($semanticKeys -join ',')) {
            throw 'semantic_subcontrol_set'
        }
        $semanticHashes = @(Get-ChildItem -LiteralPath $semanticEvidence -File | Sort-Object Name | ForEach-Object {
            [pscustomobject]@{name=$_.Name;sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant();bytes=$_.Length}
        })
        Write-ValidationAtomicJson -Path (Join-Path $state.Context.EvidenceRoot 'semantic-detail-manifest.json') -Value ([pscustomobject]@{
            schema='task181-export-validation-v1';validated=$true;executed=48;imported=0;files=$semanticHashes
        }) -MaximumBytes 1048576
    }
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
                if ($Selector -in @('focused-task186-p3a-generated-pipe', 'focused-task186-p3b-actual-worker')) {
                    if ($process.StartTime.ToUniversalTime().Ticks -ne $p3aObservedStart) { throw 'p3a_outer_owner_changed' }
                    $process.Kill($false)
                } else { $process.Kill($true) }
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
    if ($Selector -ceq 'focused-task186-p3a-generated-pipe') {
        if ($status -cne 'success') { $preserveRun=$true }
        try {
            if ($null -ne $process -and -not $process.HasExited) { throw 'p3a_outer_closure_unconfirmed' }
            if (Test-Path Variable:syntheticProject) {
                $p3aOwnedRoot=Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task186-p3a-generated-pipe')
                if (-not (Test-ValidationPathDescendant -Path $p3aOwnedRoot -Root $state.Context.RunRoot)) { throw 'p3a_close_path_escape' }
                foreach ($p3aRole in @('server','client1','client2')) {
                    $p3aLaunch=Join-Path $p3aOwnedRoot ($p3aRole+'-launch.json')
                    if (-not (Test-Path -LiteralPath $p3aLaunch -PathType Leaf)) { continue }
                    $p3aOwner=Get-Content -Raw -LiteralPath $p3aLaunch | ConvertFrom-Json
                    if ($p3aOwner.role -cne $p3aRole) { throw 'p3a_child_role_binding' }
                    $p3aChild=Get-Process -Id $p3aOwner.pid -ErrorAction SilentlyContinue
                    if ($null -eq $p3aChild) { continue }
                    try {
                        if ($p3aChild.StartTime.ToUniversalTime().Ticks -ne $p3aOwner.start_ticks) { throw 'p3a_child_owner_changed_no_kill' }
                        $p3aCommand=(Get-CimInstance Win32_Process -Filter ('ProcessId = '+$p3aOwner.pid)).CommandLine
                        if ($null -eq $p3aCommand -or -not $p3aCommand.Contains($p3aDriver) -or -not $p3aCommand.Contains($p3aOwnedRoot)) { throw 'p3a_child_command_binding_no_kill' }
                        $p3aChild.Kill($false)
                        if (-not $p3aChild.WaitForExit(5000)) { throw 'p3a_child_closure_unconfirmed' }
                    } finally { $p3aChild.Dispose() }
                }
            }
            foreach ($p3aLog in @($stdoutPath,$stderrPath)) {
                if ($null -ne $p3aLog -and (Test-Path -LiteralPath $p3aLog -PathType Leaf)) {
                    if ((Get-Item -LiteralPath $p3aLog).Length -gt 4194304) { throw 'p3a_outer_log_bound_preserved' }
                    Copy-Item -LiteralPath $p3aLog -Destination (Join-Path $state.Context.EvidenceRoot ([IO.Path]::GetFileName($p3aLog)))
                }
            }
        } catch {
            $preserveRun=$true
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status='failure'; $originalError=$_.Exception.Message; $pendingError=$_ }
            else { $logTail += "`np3a_closure_error="+$_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-task186-p3b-actual-worker') {
        if ($status -cne 'success') { $preserveRun=$true }
        try {
            if ($null -ne $process -and -not $process.HasExited) { throw 'p3b_outer_closure_unconfirmed' }
            if (Test-Path Variable:syntheticProject) {
                $p3bOwnedRoot=Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/task186-p3b-actual-worker')
                if (-not (Test-ValidationPathDescendant -Path $p3bOwnedRoot -Root $state.Context.RunRoot)) { throw 'p3b_close_path_escape' }
                foreach ($p3bRole in @('coordinator','client','worker-1','worker-2','worker-3','worker-4','worker-5','worker-6','worker-7','worker-8')) {
                    $p3bLaunch=Join-Path $p3bOwnedRoot ($p3bRole+'-launch.json')
                    if (-not (Test-Path -LiteralPath $p3bLaunch -PathType Leaf)) { continue }
                    $p3bOwner=Get-Content -Raw -LiteralPath $p3bLaunch | ConvertFrom-Json
                    if ($p3bOwner.role -cne $p3bRole) { throw 'p3b_child_role_binding' }
                    $p3bChild=Get-Process -Id $p3bOwner.pid -ErrorAction SilentlyContinue
                    if ($null -eq $p3bChild) { continue }
                    try {
                        if ($p3bChild.StartTime.ToUniversalTime().Ticks -ne $p3bOwner.start_ticks) { throw 'p3b_child_owner_changed_no_kill' }
                        $p3bCommand=(Get-CimInstance Win32_Process -Filter ('ProcessId = '+$p3bOwner.pid)).CommandLine
                        if ($null -eq $p3bCommand -or -not $p3bCommand.Contains($p3bDriver) -or -not $p3bCommand.Contains($p3bOwnedRoot)) { throw 'p3b_child_command_binding_no_kill' }
                        $p3bChild.Kill($false)
                        if (-not $p3bChild.WaitForExit(5000)) { throw 'p3b_child_closure_unconfirmed' }
                    } finally { $p3bChild.Dispose() }
                }
            }
            foreach ($p3bLog in @($stdoutPath,$stderrPath)) {
                if ($null -ne $p3bLog -and (Test-Path -LiteralPath $p3bLog -PathType Leaf)) {
                    if ((Get-Item -LiteralPath $p3bLog).Length -gt 4194304) { throw 'p3b_outer_log_bound_preserved' }
                    Copy-Item -LiteralPath $p3bLog -Destination (Join-Path $state.Context.EvidenceRoot ([IO.Path]::GetFileName($p3bLog)))
                }
            }
        } catch {
            $preserveRun=$true
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status='failure'; $originalError=$_.Exception.Message; $pendingError=$_ }
            else { $logTail += "`np3b_closure_error="+$_.Exception.Message }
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
    if ($Selector -in @('focused-task189-formal-refresh', 'focused-task189-maintenance', 'focused-task189-host-lifecycle', 'focused-task189-observation-recovery') -and $null -ne $process) {
        try {
            $detailName = if ($Selector -ceq 'focused-task189-observation-recovery') { 'cases/task189-observation-recovery' } elseif ($Selector -ceq 'focused-task189-host-lifecycle') { 'task189-host-lifecycle' } elseif ($Selector -ceq 'focused-task189-maintenance') { 'task189-maintenance' } else { 'task189-formal-refresh' }
            $refreshRoot = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId + '/' + $detailName)
            $refreshEvidence = Join-Path $state.Context.EvidenceRoot 'task189-failure-detail'
            if ((Test-Path -LiteralPath $refreshRoot) -and $status -cne 'success') {
                if (-not (Test-ValidationPathDescendant -Path $refreshRoot -Root $state.Context.RunRoot)) { throw 'task189_failure_export_escape' }
                $null = Assert-ValidationNoReparsePath -Path $refreshRoot
                $refreshFiles = @(Get-ChildItem -LiteralPath $refreshRoot -Recurse -File)
                $refreshTotal = 0L
                foreach ($refreshFile in $refreshFiles) { $refreshTotal += $refreshFile.Length }
                if ($refreshFiles.Count -gt 4096 -or $refreshTotal -gt 268435456) { throw 'task189_failure_export_bound' }
                foreach ($file in $refreshFiles) {
                    $target = Join-Path $refreshEvidence ([IO.Path]::GetRelativePath($refreshRoot,$file.FullName))
                    $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
                    Copy-Item -LiteralPath $file.FullName -Destination $target
                }
            }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status='failure'; $originalError=$_.Exception.Message; $pendingError=$_ }
            else { $logTail += "`ntask189_failure_export_error=" + $_.Exception.Message }
        }
    }
    if ($Selector -ceq 'focused-reserved-command-submission') {
        try {
            $reservedRoot = Join-Path $syntheticProject ('Library/ResDB/poc/project-service-v1/runs/' + $RunId)
            if (Test-Path -LiteralPath $reservedRoot) {
                if (-not (Test-ValidationPathDescendant -Path $reservedRoot -Root $state.Context.RunRoot)) { throw 'reserved_export_escape' }
                $null = Assert-ValidationNoReparsePath -Path $reservedRoot
                $reservedFiles = @(Get-ChildItem -LiteralPath $reservedRoot -Recurse -File)
                if ($reservedFiles.Count -gt 512 -or ($reservedFiles | Measure-Object Length -Sum).Sum -gt 16777216) { throw 'reserved_export_bound' }
                foreach ($file in $reservedFiles) {
                    $target = Join-Path $state.Context.EvidenceRoot ('reserved-fixtures/' + [IO.Path]::GetRelativePath($reservedRoot, $file.FullName))
                    $null = New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force
                    Copy-Item -LiteralPath $file.FullName -Destination $target
                }
            }
        } catch {
            if ([string]::IsNullOrWhiteSpace($originalError)) { $status='failure'; $originalError=$_.Exception.Message; $pendingError=$_ }
            else { $logTail += "`nreserved_export_error=" + $_.Exception.Message }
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
