using System.Diagnostics;
using System.Text.Json.Serialization;
using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal sealed record FastFullRebuildWorkerResult(
    [property: JsonRequired] string Schema,
    [property: JsonRequired] string CommandIdentity,
    [property: JsonRequired] string ProfileIdentity,
    [property: JsonRequired] string ResultIdentity,
    [property: JsonRequired] string JobId,
    [property: JsonRequired] string WorkerLaunchId,
    [property: JsonRequired] string Generation,
    [property: JsonRequired] string Outcome,
    [property: JsonRequired] string Reason,
    bool Published,
    bool Recovered,
    string ActiveGenerationBefore,
    string ActiveGenerationAfter,
    string CandidateStatus,
    string HandoffSha256,
    string ReceiptSha256,
    long ProcessedRecords,
    long TotalRecords,
    long IdentityCount,
    long FactCount,
    long DatabaseBytes,
    long ElapsedMilliseconds,
    long PeakWorkingSetBytes,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? CoveragePolicyIdentity = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? ConflictedMetaSkippedCount = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<string>? ConflictedMetaPaths = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? ConflictedMetaPathsTruncated = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    FullRebuildFailureAttribution? FailureAttribution = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? MetaProjectionOverflowSkippedCount = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<string>? MetaProjectionOverflowPaths = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? MetaProjectionOverflowPathsTruncated = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public WorkerMemorySummary? MemorySummary { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ObservedCancellation? FirstObservedCancellation { get; init; }
    public const string MemorySchema = "full_rebuild_result_v4";
    public const string ExpectedSchema = "fast_full_rebuild_result_v1";
    public const string ScopedSchema = "full_rebuild_result_v2";
    public const string MetaCoverageSchema = "full_rebuild_result_v3";

    public static string SchemaFor(SourceEpochWorkerFastHandoff handoff) =>
        handoff.MemoryBudget != null ? MemorySchema :
        handoff.CoveragePolicyIdentity switch
        {
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity => MetaCoverageSchema,
            SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity => ScopedSchema,
            _ => ExpectedSchema
        };

    public void Validate(SourceEpochWorkerFastHandoff handoff)
    {
        ArgumentNullException.ThrowIfNull(handoff);
        MemorySummary?.Validate();
        MemorySummary?.ValidateTerminalReason(Reason);
        if (handoff.MemoryBudget != null && MemorySummary == null && Reason is
            "resource_available_memory" or "resource_working_set" or "resource_memory_budget_insufficient" or "resource_memory_probe")
            throw WorkerMemoryPolicy.Invalid("Memory failure has no numeric trigger evidence.");
        if (MemorySummary != null && (MemorySummary.Budget != handoff.MemoryBudget ||
            MemorySummary.Budget.JobId != JobId || MemorySummary.Budget.WorkerLaunchId != WorkerLaunchId))
            throw WorkerMemoryPolicy.Invalid("Terminal memory evidence is not bound to the handoff.");
        if (Published && handoff.MemoryBudget != null && MemorySummary == null)
            throw WorkerMemoryPolicy.Invalid("Published memory-policy run has no memory evidence.");
        FailureAttribution?.Validate();
        if (FailureAttribution != null &&
            (FailureAttribution.SourceIdentity != handoff.BindingIdentity ||
             FailureAttribution.AttemptIdentity != handoff.JobId ||
             FailureAttribution.Initiating != null &&
                FailureAttribution.Initiating.Code != Reason))
            throw Invalid("Failure attribution is not bound to its terminal result.");
        if (Schema != SchemaFor(handoff) ||
            CoveragePolicyIdentity != handoff.CoveragePolicyIdentity ||
            CommandIdentity != handoff.CommandIdentity ||
            ProfileIdentity != handoff.ProfileIdentity || ResultIdentity != handoff.ResultIdentity ||
            ResultIdentity != (handoff.CoveragePolicyIdentity switch
            {
                SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity =>
                    SourceEpochWorkerFastHandoff.MetaCoverageResultIdentity,
                SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity =>
                    SourceEpochWorkerFastHandoff.ScopedResultIdentity,
                _ => SourceEpochWorkerFastHandoff.ExpectedResultIdentity
            }) ||
            JobId != handoff.JobId || WorkerLaunchId != handoff.WorkerLaunchId ||
            Generation != handoff.Generation ||
            Outcome is not (SourceEpochOutcome.Converged or SourceEpochOutcome.Failed or
                SourceEpochOutcome.Cancelled or SourceEpochOutcome.Blocked) ||
            Published != (Outcome == SourceEpochOutcome.Converged) ||
            ProcessedRecords < 0 || TotalRecords < 0 || ProcessedRecords > TotalRecords ||
            IdentityCount < 0 || FactCount < 0 || DatabaseBytes < 0 ||
            ElapsedMilliseconds < 0 || PeakWorkingSetBytes < 0)
        {
            throw new ProjectServiceContractException(
                "fast_full_rebuild_result_invalid",
                "Fast Full Rebuild result violates its frozen identity or terminal shape.");
        }

        ExternalControlProtocol.RequireUuidV4(WorkerLaunchId, "fast_result.worker_launch_id");
        Aggregator.GenerationControlDocument.RequireGeneration(Generation);
        ExternalControlProtocol.RequireSha256(HandoffSha256, "fast_result.handoff_sha256");
        if (Published)
        {
            if (Reason != SourceEpochReason.None || ActiveGenerationAfter != Generation ||
                CandidateStatus != "valid_complete")
            {
                throw Invalid("Published Fast result is not a complete matching generation.");
            }
            ExternalControlProtocol.RequireSha256(ReceiptSha256, "fast_result.receipt_sha256");
            if (handoff.CoveragePolicyIdentity ==
                SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity)
            {
                if (ConflictedMetaSkippedCount is not int conflictedMetaSkippedCount ||
                    ConflictedMetaPaths is not { } conflictedMetaPaths ||
                    ConflictedMetaPathsTruncated is not bool conflictedMetaPathsTruncated)
                {
                    throw Invalid(
                        "Published Fast result is missing required meta coverage diagnostics.");
                }
                _ = new MetaCoverageDiagnostics(
                    conflictedMetaSkippedCount,
                    conflictedMetaPaths,
                    conflictedMetaPathsTruncated,
                    MetaProjectionOverflowSkippedCount ?? -1,
                    MetaProjectionOverflowPaths ?? Array.Empty<string>(),
                    MetaProjectionOverflowPathsTruncated ?? false).Validate();
            }
            else if (ConflictedMetaSkippedCount != null || ConflictedMetaPaths != null ||
                     ConflictedMetaPathsTruncated != null || MetaProjectionOverflowSkippedCount != null ||
                     MetaProjectionOverflowPaths != null || MetaProjectionOverflowPathsTruncated != null)
            {
                throw Invalid("Legacy Fast result carries v2 meta coverage evidence.");
            }
        }
        else
        {
            if (Reason.Length == 0 || ActiveGenerationBefore != ActiveGenerationAfter ||
                ReceiptSha256.Length != 0 || CandidateStatus.Length != 0)
            {
                throw Invalid("Non-published Fast result changed the active generation or retained publication fields.");
            }
            if (ConflictedMetaSkippedCount != null || ConflictedMetaPaths != null ||
                ConflictedMetaPathsTruncated != null || MetaProjectionOverflowSkippedCount != null ||
                     MetaProjectionOverflowPaths != null || MetaProjectionOverflowPathsTruncated != null)
            {
                throw Invalid("Non-published Fast result carries publication diagnostics.");
            }
        }

        foreach (var generation in new[] { ActiveGenerationBefore, ActiveGenerationAfter })
        {
            if (generation.Length != 0)
            {
                Aggregator.GenerationControlDocument.RequireGeneration(generation);
            }
        }
    }

    private static ProjectServiceContractException Invalid(string message) =>
        new("fast_full_rebuild_result_invalid", message);
}

internal sealed record FastCandidateCleanupEvidence(string JobId, string WorkerLaunchId,
    long? WorkerProcessId, long? WorkerProcessStartUtcTicks, bool WorkerExitConfirmed,
    bool WorkerLockAcquired, bool PublicationGuardsChecked, bool OwnershipVerified,
    bool CandidateDeleted, string Reason);

internal static partial class IndexWorkerProtocol
{
    internal static void WriteFastCleanupEvidence(ProjectServicePaths paths, string path,
        FastCandidateCleanupEvidence evidence) => WriteCanonical(paths, path, evidence, replace: true);

    public static void WriteFastResult(
        ProjectServicePaths paths,
        string path,
        FastFullRebuildWorkerResult result,
        SourceEpochWorkerFastHandoff handoff)
    {
        result.Validate(handoff);
        WriteCanonical(paths, path, result);
    }

    public static FastFullRebuildWorkerResult ReadFastResult(
        ProjectServicePaths paths,
        string path,
        SourceEpochWorkerFastHandoff handoff)
    {
        var result = ReadCanonical<FastFullRebuildWorkerResult>(
            paths,
            path,
            "Fast Full Rebuild result");
        result.Validate(handoff);
        return result;
    }

    public static bool FastResultContentEquals(
        FastFullRebuildWorkerResult left,
        FastFullRebuildWorkerResult right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return SerializeCanonical(left).AsSpan().SequenceEqual(SerializeCanonical(right));
    }

    public static string FastResultSha256(FastFullRebuildWorkerResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return Convert.ToHexString(
                System.Security.Cryptography.SHA256.HashData(SerializeCanonical(result)))
            .ToLowerInvariant();
    }
}

internal sealed class FastFullRebuildProgressObserver :
    ISourceEpochProductionObserver, ISourceEpochWorkerPhaseObserver
{
    private readonly object sync = new();
    private string phase = "reconciling";
    private long processedRecords;
    private long totalRecords;
    private readonly Action<FastWorkerStatusSnapshot>? publish;
    private DateTimeOffset? cancellationObservedUtc;
    private string? cancellationObservedPhase;
    private bool terminal;
    private bool statusWriteFailed;
    private readonly StartupPrefixDiagnostics? diagnostics;

    public FastFullRebuildProgressObserver(
        Action<FastWorkerStatusSnapshot>? publish = null,
        StartupPrefixDiagnostics? diagnostics = null)
    {
        this.publish = publish;
        this.diagnostics = diagnostics;
    }

    public bool StatusWriteFailed { get { lock (sync) return statusWriteFailed; } }

    public void Observe(SourceEpochProductionObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        EnterSync(diagnostics == null ? "observation" : "observation." + observation.Phase);
        try
        {
            if (terminal) return;
            var previous = phase;
            phase = observation.Phase switch
            {
                SourceEpochProductionPhases.InventoryCapture => "validating_manifest",
                SourceEpochProductionPhases.ManifestScan or
                    SourceEpochProductionPhases.ManifestReady or
                    SourceEpochProductionPhases.RouteStarting or
                    SourceEpochProductionPhases.RouteCompleted or
                    SourceEpochProductionPhases.Progress or
                    SourceEpochProductionPhases.AggregatorStarted => "building_candidate",
                SourceEpochProductionPhases.AggregatorCompleted => "candidate_validation_completed",
                SourceEpochProductionPhases.CandidateFinalization => "candidate_finalization",
                SourceEpochProductionPhases.CandidateValidation => "candidate_validation",
                SourceEpochProductionPhases.CandidateValidationCompleted => "candidate_validation_completed",
                SourceEpochProductionPhases.CandidateDispose => "candidate_dispose",
                SourceEpochProductionPhases.CandidateDisposeCompleted => "candidate_dispose_completed",
                SourceEpochProductionPhases.SessionDisposed => "candidate_dispose_completed",
                SourceEpochProductionPhases.CandidateOwnership => "candidate_ownership",
                SourceEpochProductionPhases.CandidateReceipt => "candidate_receipt",
                SourceEpochProductionPhases.CandidatePublication => "candidate_publication",
                _ => phase
            };
            processedRecords = Math.Max(processedRecords, observation.ProcessedRecords);
            totalRecords = Math.Max(totalRecords, observation.TotalRecords);
            if (previous != phase) PublishNoLock();
        }
        finally { Monitor.Exit(sync); }
    }

    public void Observe(string nextPhase)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nextPhase);
        EnterSync("phase");
        try
        {
            if (terminal) return;
            phase = nextPhase;
            PublishNoLock();
        }
        finally { Monitor.Exit(sync); }
    }

    public void AcknowledgeCancellation()
    {
        EnterSync("cancellation");
        try
        {
            if (terminal || cancellationObservedUtc != null) return;
            cancellationObservedUtc = DateTimeOffset.UtcNow;
            cancellationObservedPhase = phase;
            PublishNoLock();
        }
        finally { Monitor.Exit(sync); }
    }

    public void PublishHeartbeat()
    {
        EnterSync("heartbeat");
        try { if (!terminal) PublishNoLock(); }
        finally { Monitor.Exit(sync); }
    }

    public void PublishTerminal(FastFullRebuildWorkerResult result)
    {
        EnterSync("terminal");
        try
        {
            terminal = true;
            phase = result.Outcome switch
            {
                SourceEpochOutcome.Converged => "completed",
                SourceEpochOutcome.Cancelled => "cancelled",
                SourceEpochOutcome.Blocked => "blocked",
                _ => "failed"
            };
            processedRecords = result.ProcessedRecords;
            totalRecords = result.TotalRecords;
            PublishNoLock();
        }
        finally { Monitor.Exit(sync); }
    }

    private void PublishNoLock()
    {
        try
        {
            FastWorkerStatusSnapshot snapshot;
            using (var measured = diagnostics?.Measure("status.snapshot", cpu: false))
            {
                snapshot = new(phase, processedRecords, Math.Max(processedRecords, totalRecords),
                    cancellationObservedUtc, cancellationObservedPhase);
                measured?.Complete();
            }
            publish?.Invoke(snapshot);
        }
        catch { statusWriteFailed = true; } // Diagnostic I/O must not replace the initiating failure.
    }

    public (string Phase, long ProcessedRecords, long TotalRecords) Capture()
    {
        EnterSync("capture");
        try { return (phase, processedRecords, totalRecords); }
        finally { Monitor.Exit(sync); }
    }

    private void EnterSync(string callbackKind)
    {
        var started = diagnostics != null ? Stopwatch.GetTimestamp() : 0;
        Monitor.Enter(sync);
        if (diagnostics != null)
            diagnostics.RecordStatusLockWait(callbackKind, Stopwatch.GetTimestamp() - started);
    }
}

internal sealed record FastWorkerStatusSnapshot(string Phase, long ProcessedRecords, long TotalRecords,
    DateTimeOffset? CancellationObservedUtc, string? CancellationObservedPhase);

internal sealed class FastWorkerPhaseBoundaries
{
    private readonly object gate = new();
    private readonly IndexJobPhaseTimer? timer;
    private int current;
    private bool terminal;

    public FastWorkerPhaseBoundaries(IndexJobPhaseTimer? timer)
    {
        this.timer = timer;
    }

    public void Observe(string phase)
    {
        var target = phase switch
        {
            SourceEpochProductionPhases.InventoryCapture => 1,
            SourceEpochProductionPhases.ManifestScan => 2,
            SourceEpochProductionPhases.AggregatorCompleted => 3,
            "publication_started" => 4,
            _ => -1
        };
        if (target < 0)
        {
            return;
        }

        lock (gate)
        {
            if (terminal || target <= current || target != current + 1)
            {
                return;
            }

            timer?.MoveTo(IndexJobPhaseTimingContract.WorkerPhases[target]);
            current = target;
        }
    }

    public void EnterTerminalWriteCleanup()
    {
        lock (gate)
        {
            if (terminal)
            {
                return;
            }

            if (current == 4)
            {
                timer?.EnterTerminal(completedCurrentPhase: true);
            }
            else
            {
                timer?.EnterTerminal(completedCurrentPhase: false);
            }

            terminal = true;
        }
    }

    public void EnterTerminal(bool completedCurrentPhase)
    {
        lock (gate)
        {
            if (terminal)
            {
                return;
            }

            timer?.EnterTerminal(completedCurrentPhase);
            terminal = true;
        }
    }
}

internal sealed class FastWorkerProductionPhaseObserver :
    ISourceEpochProductionObserver, ISourceEpochWorkerPhaseObserver
{
    private readonly ISourceEpochProductionObserver inner;
    private readonly FastWorkerPhaseBoundaries boundaries;

    public FastWorkerProductionPhaseObserver(
        ISourceEpochProductionObserver inner,
        FastWorkerPhaseBoundaries boundaries)
    {
        this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
        this.boundaries = boundaries ?? throw new ArgumentNullException(nameof(boundaries));
    }

    public void Observe(SourceEpochProductionObservation observation)
    {
        boundaries.Observe(observation.Phase);
        inner.Observe(observation);
    }

    public void Observe(string phase)
    {
        if (inner is ISourceEpochWorkerPhaseObserver phaseObserver)
            phaseObserver.Observe(phase);
    }
}

internal sealed class FastWorkerPublicationPhaseObserver : ISourceEpochWorkerPublicationObserver
{
    private readonly FastWorkerPhaseBoundaries boundaries;

    public FastWorkerPublicationPhaseObserver(FastWorkerPhaseBoundaries boundaries)
    {
        this.boundaries = boundaries ?? throw new ArgumentNullException(nameof(boundaries));
    }

    public void BeforePublish(string receiptPath, string receiptSha256)
    {
        _ = receiptPath;
        _ = receiptSha256;
        boundaries.Observe("publication_started");
    }

    public void AfterCommit(Aggregator.PublishedGeneration published)
    {
        _ = published;
    }
}

internal static class FastFullRebuildWorkerProcess
{
    public static async Task<int> RunAsync(ProjectServicePaths paths, string handoffPath,
        IWorkerMemoryProbe? memoryProbe = null, IIndexJobMonotonicClock? memoryClock = null,
        IIndexWorkerHeartbeatTimerFactory? memoryTimerFactory = null,
        ISourceEpochProductionObserver? observer = null)
    {
        var handoffEvidence = IndexWorkerProtocol.ReadFastHandoff(paths, handoffPath);
        var handoff = handoffEvidence.Handoff;
        var sourceEpochPaths = new SourceEpochWorkerPaths(paths, handoff.JobId);
        var workerPaths = new IndexWorkerPaths(paths, handoff.JobId);
        using var startupDiagnostics = StartupPrefixDiagnostics.TryCreate(
            handoff.JobId,
            handoff.WorkerLaunchId,
            handoffEvidence.Sha256,
            workerPaths.StartupPrefixDiagnosticsPath);
        startupDiagnostics?.Bind(handoff);
        using var workerLock = new FileStream(
            workerPaths.WorkerLockPath,
            FileMode.OpenOrCreate,
            FileAccess.ReadWrite,
            FileShare.None);
        using var process = Process.GetCurrentProcess();
        var processStartUtcTicks = process.StartTime.ToUniversalTime().Ticks;
        var heartbeatSequence = 0L;
        var progress = new FastFullRebuildProgressObserver(PublishStatus, startupDiagnostics);
        var cancellationEvidence = new FirstObservedCancellation("worker:" + handoff.WorkerLaunchId);
        using var cancellation = new CancellationTokenSource();
        using var budgetCancellation = new CancellationTokenSource();
        using var budgetObservation = budgetCancellation.Token.Register(() =>
        {
            cancellationEvidence.Observe("run_budget_expired", progress.Capture().Phase);
            progress.AcknowledgeCancellation();
        });
        if (handoff.RunBudget != null)
        {
            var remaining = handoff.RunBudget.RemainingMilliseconds(DateTimeOffset.UtcNow);
            if (remaining == 0)
                budgetCancellation.Cancel();
            else
                budgetCancellation.CancelAfter(remaining);
        }
        using var operationCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            cancellation.Token,
            budgetCancellation.Token);
        var phaseTimer = IndexJobPhaseTimer.TryStart(IndexJobPhaseTimingContract.WorkerPhases);
        var phaseBoundaries = new FastWorkerPhaseBoundaries(phaseTimer);
        var stopwatch = Stopwatch.StartNew();
        var phaseTerminalEntered = false;
        IndexWorkerRuntimeMetricsSnapshot? diagnosticMetrics = null;
        GlobalCapacityTelemetrySnapshot? diagnosticCapacity = null;
        var monitor = MonitorCancellationAsync(
            workerPaths.CancelPath,
            cancellation,
            cancellationEvidence,
            progress,
            progress.AcknowledgeCancellation);
        var heartbeat = PublishHeartbeatAsync();
        FastFullRebuildWorkerResult result;
        try
        {
            var publisher = new Aggregator.ImmutableGenerationPublisher(
                paths.RunRoot,
                paths.PublicationRoot);
            var activeBefore = publisher.ReadActive()?.Generation ?? "";
            var run = await new FastFullRebuildCoordinator(
                    paths,
                    publisher,
                    productionObserver: new FastWorkerProductionPhaseObserver(
                        new CompositeMemoryProductionObserver(progress, observer),
                        phaseBoundaries),
                    publicationObserver: new FastWorkerPublicationPhaseObserver(
                        phaseBoundaries), memoryProbe: memoryProbe,
                    memoryClock: memoryClock, memoryTimerFactory: memoryTimerFactory,
                    startupDiagnostics: startupDiagnostics,
                    resourceCancellationObserver: code =>
                    {
                        cancellationEvidence.Observe("resource_guard:" + code, progress.Capture().Phase);
                        progress.AcknowledgeCancellation();
                    })
                .RunAsync(handoffPath, operationCancellation.Token)
                .ConfigureAwait(false);
            var activeAfter = publisher.ReadActive()?.Generation ?? "";
            var publishedGeneration = run.Published ? publisher.ReadActive() : null;
            var metrics = run.WorkerMetrics;
            diagnosticMetrics = metrics;
            diagnosticCapacity = run.Capacity;
            var processed = metrics?.ProcessedRecordCount ?? progress.Capture().ProcessedRecords;
            var total = Math.Max(processed, progress.Capture().TotalRecords);
            result = new FastFullRebuildWorkerResult(
                FastFullRebuildWorkerResult.SchemaFor(handoff),
                handoff.CommandIdentity,
                handoff.ProfileIdentity,
                handoff.ResultIdentity,
                handoff.JobId,
                handoff.WorkerLaunchId,
                handoff.Generation,
                run.Outcome,
                budgetCancellation.IsCancellationRequested && !run.Published
                    ? "stop_budget_expired"
                    : run.Reason,
                run.Published,
                run.Recovered,
                activeBefore,
                activeAfter,
                run.Published ? run.CandidateStatus ?? "" : "",
                run.HandoffSha256 ?? handoffEvidence.Sha256,
                run.Published ? run.ReceiptSha256 ?? "" : "",
                processed,
                total,
                metrics?.IdentityCount ?? 0,
                metrics?.Aggregator.FactCount ?? 0,
                publishedGeneration?.DatabaseBytes ?? 0,
                stopwatch.ElapsedMilliseconds,
                process.PeakWorkingSet64,
                handoff.CoveragePolicyIdentity,
                handoff.CoveragePolicyIdentity == SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity
                    ? publishedGeneration?.ConflictedMetaSkippedCount : null,
                handoff.CoveragePolicyIdentity == SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity
                    ? publishedGeneration?.ConflictedMetaPaths : null,
                handoff.CoveragePolicyIdentity == SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity
                    ? publishedGeneration?.ConflictedMetaPathsTruncated : null,
                MetaProjectionOverflowSkippedCount: handoff.CoveragePolicyIdentity == SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity
                    ? publishedGeneration?.MetaProjectionOverflowSkippedCount : null,
                MetaProjectionOverflowPaths: handoff.CoveragePolicyIdentity == SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity
                    ? publishedGeneration?.MetaProjectionOverflowPaths : null,
                MetaProjectionOverflowPathsTruncated: handoff.CoveragePolicyIdentity == SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity
                    ? publishedGeneration?.MetaProjectionOverflowPathsTruncated : null);
            result = WithRunFailureAttribution(result, run, handoff);
        }
        catch (OperationCanceledException) when (
            cancellation.IsCancellationRequested || budgetCancellation.IsCancellationRequested)
        {
            phaseBoundaries.EnterTerminal(completedCurrentPhase: false);
            phaseTerminalEntered = true;
            var active = new Aggregator.ImmutableGenerationPublisher(
                paths.RunRoot,
                paths.PublicationRoot).ReadActive()?.Generation ?? "";
            var observed = progress.Capture();
            result = new FastFullRebuildWorkerResult(
                FastFullRebuildWorkerResult.SchemaFor(handoff),
                handoff.CommandIdentity,
                handoff.ProfileIdentity,
                handoff.ResultIdentity,
                handoff.JobId,
                handoff.WorkerLaunchId,
                handoff.Generation,
                SourceEpochOutcome.Cancelled,
                budgetCancellation.IsCancellationRequested
                    ? "stop_budget_expired"
                    : SourceEpochReason.Cancelled,
                Published: false,
                Recovered: false,
                active,
                active,
                "",
                handoffEvidence.Sha256,
                "",
                observed.ProcessedRecords,
                Math.Max(observed.ProcessedRecords, observed.TotalRecords),
                0,
                0,
                0,
                stopwatch.ElapsedMilliseconds,
                process.PeakWorkingSet64,
                handoff.CoveragePolicyIdentity);
            result = result with
            {
                FailureAttribution = FullRebuildFailureDiagnostics.Create(
                    FullRebuildFailureDiagnostics.FromReason(result.Reason,
                        FastFullRebuildStageNames.FromWorkerPhase(observed.Phase)),
                    Array.Empty<FullRebuildFailureDetail>(), handoff)
            };
        }
        catch
        {
            phaseTimer?.EnterTerminal(completedCurrentPhase: false);
            throw;
        }
        finally
        {
            cancellation.Cancel();
            await IgnoreCancellationAsync(monitor).ConfigureAwait(false);
            await IgnoreCancellationAsync(heartbeat).ConfigureAwait(false);
        }

        if (result.Outcome == SourceEpochOutcome.Cancelled && cancellationEvidence.Capture() == null)
            cancellationEvidence.Observe("unknown", progress.Capture().Phase);
        result = result with { FirstObservedCancellation = cancellationEvidence.Capture() };
        progress.PublishTerminal(result);
        if (progress.StatusWriteFailed)
        {
            result = result with { FailureAttribution = FullRebuildFailureDiagnostics.Create(
                result.FailureAttribution?.Initiating,
                (result.FailureAttribution?.Secondary ?? Array.Empty<FullRebuildFailureDetail>())
                    .Append(FullRebuildFailureDiagnostics.FromReason("worker_status_diagnostics_failed",
                        FastFullRebuildStageNames.CleanupRecovery)).ToArray(), handoff) };
        }
        WriteTerminalResultAndCandidateDiagnostics(
            paths,
            handoff,
            result,
            diagnosticMetrics,
            diagnosticCapacity);
        _ = startupDiagnostics?.TryWriteTerminal(paths, result, diagnosticMetrics, diagnosticCapacity);
        if (!phaseTerminalEntered)
        {
            phaseBoundaries.EnterTerminalWriteCleanup();
        }
        var phaseSnapshot = phaseTimer?.Stop();
        _ = TryPublishWorkerTiming(paths, handoff, result, phaseSnapshot);
        return result.Published ? 0 : result.Outcome == SourceEpochOutcome.Cancelled ? 2 : 1;

        async Task PublishHeartbeatAsync()
        {
            while (!cancellation.IsCancellationRequested)
            {
                progress.PublishHeartbeat();
                await Task.Delay(
                    handoff.ExecutionProfile.Limits.HeartbeatIntervalMilliseconds,
                    cancellation.Token).ConfigureAwait(false);
            }
        }

        void PublishStatus(FastWorkerStatusSnapshot observed)
        {
            IndexWorkerProtocol.WriteStatus(
                paths,
                workerPaths.StatusPath,
                new IndexWorkerStatus(
                    IndexWorkerStatus.ExpectedSchema,
                    handoff.JobId,
                    handoff.WorkerLaunchId,
                    process.Id,
                    processStartUtcTicks,
                    observed.Phase,
                    ++heartbeatSequence,
                    DateTimeOffset.UtcNow,
                    observed.ProcessedRecords,
                    Math.Max(observed.ProcessedRecords, observed.TotalRecords),
                    observed.CancellationObservedUtc != null)
                {
                    CancellationObservedUtc = observed.CancellationObservedUtc,
                    CancellationObservedPhase = observed.CancellationObservedPhase
                }, startupDiagnostics == null
                    ? null
                    : new Action<StartupPrefixStatusWriteTiming>(startupDiagnostics.RecordStatusWrite));
        }
    }

    internal static bool TryPublishWorkerTiming(
        ProjectServicePaths paths,
        SourceEpochWorkerFastHandoff handoff,
        FastFullRebuildWorkerResult result,
        IndexJobTimingSnapshot? snapshot)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(handoff);
        ArgumentNullException.ThrowIfNull(result);
        var workerPaths = new SourceEpochWorkerPaths(paths, handoff.JobId);
        return IndexJobPhaseTimingDiagnostics.TryPublish(() =>
        {
            var receipt = IndexJobPhaseTimingDiagnostics.TryCreateWorkerReceipt(
                handoff,
                result,
                snapshot,
                IndexWorkerProtocol.ComputeSha256(workerPaths.HandoffPath),
                IndexWorkerProtocol.ComputeSha256(workerPaths.ResultPath));
            if (receipt != null)
            {
                new IndexJobTimingStore(paths, handoff.JobId).PublishWorker(receipt);
            }
        });
    }

    internal static bool TryPublishCandidateCostDiagnostics(
        ProjectServicePaths paths,
        SourceEpochWorkerFastHandoff handoff,
        FastFullRebuildWorkerResult result,
        IndexWorkerRuntimeMetricsSnapshot? metrics,
        GlobalCapacityTelemetrySnapshot? capacity,
        string resultSha256)
    {
        var workerPaths = new SourceEpochWorkerPaths(paths, handoff.JobId);
        var receipt = CandidateCostDiagnosticsFactory.Create(
            handoff,
            result,
            metrics,
            capacity,
            resultSha256);
        return CandidateCostDiagnosticsStore.TryPublish(
            paths,
            workerPaths.CostDiagnosticsPath,
            receipt,
            handoff);
    }

    internal static bool WriteTerminalResultAndCandidateDiagnostics(
        ProjectServicePaths paths,
        SourceEpochWorkerFastHandoff handoff,
        FastFullRebuildWorkerResult result,
        IndexWorkerRuntimeMetricsSnapshot? metrics,
        GlobalCapacityTelemetrySnapshot? capacity)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(handoff);
        ArgumentNullException.ThrowIfNull(result);
        var workerPaths = new SourceEpochWorkerPaths(paths, handoff.JobId);
        var resultSha256 = IndexWorkerProtocol.FastResultSha256(result);
        var diagnosticsPublished = false;
        try
        {
            diagnosticsPublished = TryPublishCandidateCostDiagnostics(
                paths,
                handoff,
                result,
                metrics,
                capacity,
                resultSha256);
            if (!diagnosticsPublished)
                RetainSecondaryDiagnosticFailure(FullRebuildFailureDiagnostics.FromReason(
                    "candidate_cost_diagnostics_failed", FastFullRebuildStageNames.CleanupRecovery));
        }
        catch (Exception exception)
        {
            // The terminal remains authoritative; append a separate, bounded diagnostic failure.
            RetainSecondaryDiagnosticFailure(FullRebuildFailureDiagnostics.Capture(exception,
                "candidate_cost_diagnostics_failed", FastFullRebuildStageNames.CleanupRecovery));
        }

        void RetainSecondaryDiagnosticFailure(FullRebuildFailureDetail detail)
        {
            var secondary = (result.FailureAttribution?.Secondary ??
                Array.Empty<FullRebuildFailureDetail>()).Concat(new[]
                {
                    detail
                }).ToArray();
            var updated = result with
            {
                FailureAttribution = FullRebuildFailureDiagnostics.Create(
                    result.FailureAttribution?.Initiating, secondary, handoff)
            };
            result = updated;
        }

        IndexWorkerProtocol.WriteFastResult(paths, workerPaths.ResultPath, result, handoff);
        return diagnosticsPublished;
    }

    internal static FastFullRebuildWorkerResult WithRunFailureAttribution(
        FastFullRebuildWorkerResult result, FastFullRebuildRunResult run,
        SourceEpochWorkerFastHandoff handoff)
    {
        var initiating = run.FailureAttribution?.Initiating;
        if (!result.Published && result.Reason == "stop_budget_expired")
            initiating = FullRebuildFailureDiagnostics.FromReason(result.Reason,
                initiating?.Stage ?? FastFullRebuildStageNames.SourceEpochConvergence);
        else if (initiating != null)
            initiating = initiating with { Code = result.Reason };
        return result with
        {
            MemorySummary = run.MemorySummary,
            FailureAttribution = FullRebuildFailureDiagnostics.Create(initiating,
                run.FailureAttribution?.Secondary ?? Array.Empty<FullRebuildFailureDetail>(), handoff)
        };
    }

    private sealed class CompositeMemoryProductionObserver(ISourceEpochProductionObserver progress,
        ISourceEpochProductionObserver? observer) :
        ISourceEpochProductionObserver, ISourceEpochWorkerPhaseObserver
    {
        public void Observe(SourceEpochProductionObservation observation)
        { progress.Observe(observation); observer?.Observe(observation); }

        public void Observe(string phase)
        {
            if (progress is ISourceEpochWorkerPhaseObserver progressPhase)
                progressPhase.Observe(phase);
            if (observer is ISourceEpochWorkerPhaseObserver observerPhase)
                observerPhase.Observe(phase);
        }
    }

    private static async Task MonitorCancellationAsync(
        string cancelPath,
        CancellationTokenSource cancellation,
        FirstObservedCancellation evidence,
        FastFullRebuildProgressObserver progress,
        Action cancellationAcknowledged)
    {
        while (!cancellation.IsCancellationRequested)
        {
            if (File.Exists(cancelPath))
            {
                evidence.Observe("service_signal_observed", progress.Capture().Phase);
                cancellationAcknowledged();
                cancellation.Cancel();
                return;
            }
            await Task.Delay(50, cancellation.Token).ConfigureAwait(false);
        }
    }

    private static async Task IgnoreCancellationAsync(Task task)
    {
        try
        {
            await task.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
    }
}

internal sealed record FastFullRebuildLaunchDiagnostic(
    string Phase,
    string Operation,
    string OwnedRelativePath,
    string ExceptionType,
    string ExceptionChain,
    string Stack,
    int? NativeErrorCode,
    int HResult,
    int WorkingDirectoryCharacterCount,
    int AssemblyPathCharacterCount,
    int HostPathCharacterCount,
    int HandoffPathCharacterCount);

internal sealed class FastFullRebuildLaunchDiagnosticState
{
    public string Phase { get; private set; } = "launcher_create";

    public void Enter(string phase)
    {
        Phase = phase;
    }
}

internal sealed class FastFullRebuildWorkerLauncher
{
    private readonly ProjectServicePaths paths;
    private readonly string assemblyPath;

    public FastFullRebuildWorkerLauncher(ProjectServicePaths paths, string assemblyPath)
    {
        this.paths = paths;
        this.assemblyPath = Path.GetFullPath(assemblyPath);
    }

    public async Task<FastFullRebuildWorkerResult> ExecuteAsync(
        SourceEpochWorkerFastHandoff handoff,
        CancellationToken cancellationToken,
        Action<IndexWorkerLaunchObservation>? launchObserver,
        Action? duplicateLaunchRejected,
        FastFullRebuildLaunchDiagnosticState? launchDiagnosticState = null,
        MemoryIncidentCollector? incident = null,
        FirstObservedCancellation? cancellationEvidence = null)
    {
        launchDiagnosticState?.Enter("worker_directory_prepare");
        var fastPaths = new SourceEpochWorkerPaths(paths, handoff.JobId);
        var workerPaths = new IndexWorkerPaths(paths, handoff.JobId);
        Directory.CreateDirectory(workerPaths.WorkerRoot);
        Directory.CreateDirectory(workerPaths.ControlRoot);
        FileStream launchLock;
        try
        {
            launchDiagnosticState?.Enter("launch_lock_acquire");
            launchLock = new FileStream(
                workerPaths.LaunchLockPath,
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None);
        }
        catch (IOException exception)
        {
            duplicateLaunchRejected?.Invoke();
            throw new IndexWorkerContractException(
                "index_worker_launch_locked",
                "Another Project Service launch already owns the one Index Worker slot.",
                exception);
        }

        using (launchLock)
        {
            launchDiagnosticState?.Enter("start_info_create");
            var startInfo = CreateStartInfo(fastPaths.HandoffPath);
            launchDiagnosticState?.Enter("process_start");
            using var process = Process.Start(startInfo) ?? throw new IndexWorkerContractException(
                "fast_full_rebuild_start_failed",
                "The Fast Full Rebuild Worker process could not be created.");
            launchDiagnosticState?.Enter("process_identity");
            var processStartUtcTicks = process.StartTime.ToUniversalTime().Ticks;
            incident?.BindWorker(new IndexWorkerLaunchObservation(handoff.WorkerLaunchId, process.Id, processStartUtcTicks));
            try
            {
                launchDiagnosticState?.Enter("launch_observer");
                launchObserver?.Invoke(new IndexWorkerLaunchObservation(
                    handoff.WorkerLaunchId,
                    process.Id,
                    processStartUtcTicks));
            }
            catch
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    process.WaitForExit();
                }
                throw;
            }
            var stopwatch = Stopwatch.StartNew();
            var runBudget = handoff.RunBudget == null
                ? null
                : new FullRebuildMonotonicBudget(handoff.RunBudget, DateTimeOffset.UtcNow);
            var cancellationDeadline = new IndexWorkerCancellationDeadline(
                handoff.ExecutionProfile.Limits.CancellationGraceMilliseconds);
            launchDiagnosticState?.Enter("worker_wait");
            while (!process.HasExited)
            {
                incident?.Sample();
                var elapsed = stopwatch.ElapsedMilliseconds;
                if (runBudget?.IsExpired == true) cancellationEvidence?.Observe("run_budget_expired", "worker_wait");
                if (cancellationToken.IsCancellationRequested) cancellationEvidence?.Observe("unknown", "worker_wait");
                if (cancellationDeadline.Observe(
                    cancellationToken.IsCancellationRequested,
                    runBudget?.IsExpired == true,
                    elapsed))
                {
                    launchDiagnosticState?.Enter("cancellation_signal");
                    WriteCancellationSignal(workerPaths.CancelPath);
                    launchDiagnosticState?.Enter("worker_wait");
                }
                if (cancellationDeadline.IsExpired(elapsed))
                {
                    launchDiagnosticState?.Enter("cancellation_kill");
                    process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync().ConfigureAwait(false);
                    throw new IndexWorkerContractException(
                        "index_worker_cancellation_grace_exceeded",
                        "Fast Full Rebuild Worker ignored cancellation beyond its profile grace period.");
                }
                await Task.Delay(25).ConfigureAwait(false);
                process.Refresh();
            }

            launchDiagnosticState?.Enter("worker_exit_wait");
            await process.WaitForExitAsync().ConfigureAwait(false);
            launchDiagnosticState?.Enter("result_presence");
            if (!File.Exists(fastPaths.ResultPath))
            {
                throw new IndexWorkerContractException(
                    "index_worker_result_missing_after_launch",
                    $"Fast Full Rebuild Worker exited with code {process.ExitCode} without a terminal result.");
            }
            launchDiagnosticState?.Enter("status_read");
            var status = IndexWorkerProtocol.ReadStatus(paths, workerPaths.StatusPath);
            if (status.JobId != handoff.JobId || status.LaunchId != handoff.WorkerLaunchId ||
                status.ProcessId != process.Id || status.ProcessStartUtcTicks != processStartUtcTicks)
            {
                throw new IndexWorkerContractException(
                    "index_worker_launch_identity_mismatch",
                    "Fast Full Rebuild Worker status does not match the launched process.");
            }
            launchDiagnosticState?.Enter("result_read");
            return IndexWorkerProtocol.ReadFastResult(paths, fastPaths.ResultPath, handoff);
        }
    }

    private ProcessStartInfo CreateStartInfo(string handoffPath)
    {
        var processPath = Environment.ProcessPath ?? throw new IndexWorkerContractException(
            "index_worker_host_missing",
            "The current .NET process host path is unavailable.");
        var startInfo = new ProcessStartInfo
        {
            FileName = processPath,
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
            WorkingDirectory = paths.ProjectRoot
        };
        if (string.Equals(Path.GetFileNameWithoutExtension(processPath), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            startInfo.ArgumentList.Add(assemblyPath);
        }
        startInfo.ArgumentList.Add("fast-worker");
        startInfo.ArgumentList.Add("--project-root");
        startInfo.ArgumentList.Add(paths.ProjectRoot);
        startInfo.ArgumentList.Add("--mode");
        startInfo.ArgumentList.Add(paths.IsProduction ? "production" : "poc");
        if (!paths.IsProduction)
        {
            startInfo.ArgumentList.Add("--run-id");
            startInfo.ArgumentList.Add(Path.GetFileName(paths.RunRoot));
        }
        startInfo.ArgumentList.Add("--handoff");
        startInfo.ArgumentList.Add(handoffPath);
        return startInfo;
    }

    private void WriteCancellationSignal(string path)
    {
        paths.AssertOwned(path);
        try
        {
            using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            stream.Write("cancel\n"u8);
            stream.Flush(flushToDisk: true);
        }
        catch (IOException) when (File.Exists(path))
        {
        }
    }
}

internal static class ProductionFastFullRebuildJob
{
    public static async Task<FastFullRebuildWorkerResult> RunAsync(
        ProjectServicePaths paths,
        ExternalProjectConfiguration configuration,
        string commandId,
        string assemblyPath,
        CancellationToken cancellationToken,
        Action<IndexWorkerLaunchObservation>? launchObserver,
        Action? duplicateLaunchRejected,
        ServiceIndexJobTimingSession? timing,
        bool deferLargeYaml = false,
        bool requireCompleteCandidate = true,
        string? commandIdentity = null,
        string? coveragePolicyIdentity = null,
        Action<FastFullRebuildLaunchDiagnostic>? launchDiagnosticSink = null,
        FullRebuildRunBudget? runBudget = null,
        FirstObservedCancellation? cancellationEvidence = null,
        IMemoryIncidentProbe? incidentProbe = null,
        IIndexJobMonotonicClock? incidentClock = null,
        Action<bool>? incidentPublicationObserver = null)
    {
        var jobId = "job-" + Guid.Parse(commandId).ToString("N");
        var fastPaths = new SourceEpochWorkerPaths(paths, jobId);
        if (File.Exists(fastPaths.ResultPath))
        {
            return ReadRecoveredResult(paths, configuration, commandId);
        }
        if (File.Exists(fastPaths.HandoffPath))
        {
            return await RecoverInterruptedHandoffAsync(
                paths, configuration, commandId, cancellationToken).ConfigureAwait(false);
        }

        var effectiveBudget = ResolveRunBudget(
            paths,
            configuration,
            commandId,
            runBudget);

        timing?.EnterManifestBuild();
        var v2Queue = commandIdentity ==
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity
                ? new FullRebuildImportQueueV2(paths, configuration)
                : null;
        var fenceSha256 = v2Queue?.EstablishFence(jobId).Sha256;
        var roots = ProductionSourceRootResolver.Resolve(paths.ProjectRoot, configuration);
        var profile = ProductionIndexJob.ObserveExecutionProfile(paths);
        var handoff = SourceEpochWorkerFastHandoff.Create(
            paths,
            jobId,
            Guid.NewGuid().ToString("D"),
            Guid.NewGuid().ToString("D"),
            configuration.ProjectId,
            configuration.ConfigurationHash,
            roots.Select(value => value.Binding).ToArray(),
            configuration.Excludes,
            OperatingSystem.IsWindows()
                ? SourceEpochPathComparison.OrdinalIgnoreCase
                : SourceEpochPathComparison.Ordinal,
            new IndexWorkerAttemptSettingsStore(paths).LoadOrDefault(configuration.ProjectId),
            profile,
            quietWindowMilliseconds: 250,
            roundDeadlineMilliseconds: Math.Max(
                1,
                effectiveBudget?.RemainingMilliseconds(DateTimeOffset.UtcNow) ?? int.MaxValue),
            requireCompleteCandidate: requireCompleteCandidate,
            deferLargeYaml: deferLargeYaml,
            commandIdentity: commandIdentity,
            coveragePolicyIdentity: coveragePolicyIdentity,
            importQueueFenceSha256: fenceSha256,
            runBudget: effectiveBudget);
        IndexWorkerProtocol.WriteFastHandoff(paths, fastPaths.HandoffPath, handoff);
        MemoryIncidentCollector? incident = null;
        if (handoff.CommandIdentity == SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity)
        {
            try
            {
                using var service = Process.GetCurrentProcess();
                var editor = new ExternalControlStore(paths).ReadEditorSession(configuration);
                incident = new MemoryIncidentCollector(editor == null ? null : new("unity", checked((int)editor.EditorProcessId),
                    editor.EditorProcessStartUnixMs, "unix_ms"), new("service", service.Id,
                    service.StartTime.ToUniversalTime().Ticks, "utc_ticks"), editor?.SessionId ?? "unavailable", incidentProbe, incidentClock);
                incident.Sample("admission_prelaunch");
            }
            catch { /* Unavailable diagnostic admission never prevents launch. */ }
        }
        cancellationEvidence ??= new FirstObservedCancellation("service:" + handoff.WorkerLaunchId, incidentClock);
        timing?.EnterWorkerLaunchHandoff();
        var launchDiagnosticState = launchDiagnosticSink == null
            ? null
            : new FastFullRebuildLaunchDiagnosticState();
        IndexWorkerLaunchObservation? launchedWorker = null;
        try
        {
            return await new FastFullRebuildWorkerLauncher(paths, assemblyPath)
                .ExecuteAsync(
                    handoff,
                    cancellationToken,
                    observation =>
                    {
                        launchedWorker = observation;
                        launchObserver?.Invoke(observation);
                    },
                    duplicateLaunchRejected,
                    launchDiagnosticState, incident, cancellationEvidence)
                .ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            TryReportLaunchDiagnostic(
                launchDiagnosticSink,
                launchDiagnosticState,
                exception,
                paths,
                assemblyPath,
                fastPaths.HandoffPath);
            var active = new Aggregator.ImmutableGenerationPublisher(
                paths.RunRoot,
                paths.PublicationRoot).ReadActive()?.Generation ?? "";
            if (active == handoff.Generation)
            {
                throw new ProjectServiceContractException(
                    "index_worker_recovery_publication_mismatch",
                    "The Fast candidate became active without a terminal result.");
            }
            if (File.Exists(fastPaths.ResultPath))
            {
                return ReadRecoveredResult(paths, configuration, commandId);
            }
            var cancelled = exception is OperationCanceledException ||
                cancellationToken.IsCancellationRequested;
            var code = exception switch
            {
                ProjectServiceContractException contract => contract.Code,
                IndexWorkerContractException worker => worker.Code,
                _ => "fast_full_rebuild_launch_failure"
            };
            var lastProgress = ReadLastWorkerStatus(paths, handoff);
            var secondary = new List<FullRebuildFailureDetail>();
            if (!File.Exists(new IndexWorkerPaths(paths, handoff.JobId).WorkerPhaseTimingPath))
            {
                secondary.Add(FullRebuildFailureDiagnostics.FromReason(
                    "worker_timing_missing",
                    FastFullRebuildStageNames.FromWorkerPhase(lastProgress.Phase)));
            }
            if (!File.Exists(fastPaths.CostDiagnosticsPath))
            {
                secondary.Add(FullRebuildFailureDiagnostics.FromReason(
                    "candidate_cost_diagnostics_missing",
                    FastFullRebuildStageNames.FromWorkerPhase(lastProgress.Phase)));
            }
            TryCleanupOwnedCandidateAfterWorkerExit(
                paths,
                fastPaths,
                active,
                handoff,
                launchedWorker,
                secondary);
            var failed = new FastFullRebuildWorkerResult(
                FastFullRebuildWorkerResult.SchemaFor(handoff),
                handoff.CommandIdentity,
                handoff.ProfileIdentity,
                handoff.ResultIdentity,
                handoff.JobId,
                handoff.WorkerLaunchId,
                handoff.Generation,
                cancelled ? SourceEpochOutcome.Cancelled : SourceEpochOutcome.Blocked,
                cancelled ? SourceEpochReason.Cancelled : code,
                Published: false,
                Recovered: false,
                active,
                active,
                "",
                IndexWorkerProtocol.ComputeSha256(fastPaths.HandoffPath),
                "",
                lastProgress.ProcessedRecords,
                lastProgress.TotalRecords,
                0,
                0,
                0,
                0,
                0,
                handoff.CoveragePolicyIdentity);
            failed = failed with
            {
                FailureAttribution = FullRebuildFailureDiagnostics.Create(
                    FullRebuildFailureDiagnostics.Capture(exception, failed.Reason,
                        FastFullRebuildStageNames.FromWorkerPhase(lastProgress.Phase)),
                    secondary, handoff)
            };
            IndexWorkerProtocol.WriteFastResult(paths, fastPaths.ResultPath, failed, handoff);
            return failed;
        }
        finally
        {
            if (incident != null)
            {
                var written = false;
                try
                {
                    incident.Sample("terminal_postexit");
                    var terminal = IndexWorkerProtocol.ReadFastResult(paths, fastPaths.ResultPath, handoff);
                    var record = incident.Capture(handoff, IndexWorkerProtocol.ComputeSha256(fastPaths.HandoffPath),
                        IndexWorkerProtocol.ComputeSha256(fastPaths.ResultPath), cancellationEvidence.Capture(), terminal.FirstObservedCancellation);
                    written = MemoryIncidentEvidenceStore.TryPublish(paths, fastPaths, record);
                }
                catch { /* Immutable terminal result remains authoritative. */ }
                try { incidentPublicationObserver?.Invoke(written); } catch { }
            }
        }
    }

    private static void TryReportLaunchDiagnostic(
        Action<FastFullRebuildLaunchDiagnostic>? launchDiagnosticSink,
        FastFullRebuildLaunchDiagnosticState? launchDiagnosticState,
        Exception exception,
        ProjectServicePaths paths,
        string assemblyPath,
        string handoffPath)
    {
        if (launchDiagnosticSink == null)
        {
            return;
        }
        try
        {
            launchDiagnosticSink(CaptureLaunchDiagnostic(
                launchDiagnosticState?.Phase ?? "launcher_unclassified",
                exception,
                paths,
                assemblyPath,
                handoffPath));
        }
        catch
        {
            // Diagnostics must never replace the initiating launch failure.
        }
    }

    internal static FastFullRebuildLaunchDiagnostic CaptureLaunchDiagnostic(
        string phase,
        Exception exception,
        ProjectServicePaths paths,
        string assemblyPath,
        string handoffPath)
    {
        ArgumentNullException.ThrowIfNull(exception);
        ArgumentNullException.ThrowIfNull(paths);
        var chain = new List<string>();
        var original = exception;
        for (var depth = 0; depth < 8; depth++)
        {
            chain.Add(BoundedExceptionType(original.GetType()));
            if (original.InnerException == null)
                break;
            original = original.InnerException;
        }
        return new FastFullRebuildLaunchDiagnostic(
            BoundedText(phase, 96),
            BoundedText("fast_worker_launcher." + phase, 160),
            BoundedOwnedRelativePath(paths, handoffPath),
            BoundedExceptionType(original.GetType()),
            BoundedText(string.Join(" > ", chain), 1024),
            BoundedText(exception.StackTrace ?? original.StackTrace ?? "unavailable", 4096),
            original is System.ComponentModel.Win32Exception native
                ? native.NativeErrorCode
                : null,
            original.HResult,
            paths.ProjectRoot.Length,
            assemblyPath.Length,
            Environment.ProcessPath?.Length ?? 0,
            handoffPath.Length);
    }

    internal static (long ProcessedRecords, long TotalRecords) ReadLastWorkerProgress(
        ProjectServicePaths paths,
        SourceEpochWorkerFastHandoff handoff)
    {
        var status = ReadLastWorkerStatus(paths, handoff);
        return (status.ProcessedRecords, status.TotalRecords);
    }

    private static (long ProcessedRecords, long TotalRecords, string? Phase) ReadLastWorkerStatus(
        ProjectServicePaths paths,
        SourceEpochWorkerFastHandoff handoff)
    {
        try
        {
            var status = IndexWorkerProtocol.ReadStatus(
                paths,
                new IndexWorkerPaths(paths, handoff.JobId).StatusPath);
            if (status.JobId != handoff.JobId || status.LaunchId != handoff.WorkerLaunchId)
                return (0, 0, null);
            return (status.ProcessedRecords, Math.Max(status.ProcessedRecords, status.TotalRecords), status.Phase);
        }
        catch (Exception exception) when (
            exception is IOException or InvalidDataException or ProjectServiceContractException)
        {
            return (0, 0, null);
        }
    }

    internal static void TryCleanupOwnedCandidateAfterWorkerExit(
        ProjectServicePaths paths,
        SourceEpochWorkerPaths workerPaths,
        string activeGeneration,
        SourceEpochWorkerFastHandoff handoff,
        IndexWorkerLaunchObservation? workerIdentity,
        List<FullRebuildFailureDetail> secondary)
    {
        var evidence = new FastCandidateCleanupEvidence(handoff.JobId, handoff.WorkerLaunchId,
            workerIdentity?.ProcessId, workerIdentity?.ProcessStartUtcTicks,
            false, false, false, false, false, "source_epoch_candidate_exit_unproven");
        try
        {
            Cleanup();
        }
        catch (Exception exception)
        {
            evidence = evidence with { Reason = "source_epoch_candidate_cleanup_failed" };
            secondary.Add(FullRebuildFailureDiagnostics.Capture(
                exception,
                evidence.Reason,
                FastFullRebuildStageNames.CleanupRecovery));
        }
        if (evidence.Reason != "none" && evidence.Reason != "source_epoch_candidate_cleanup_failed")
            secondary.Add(FullRebuildFailureDiagnostics.FromReason(evidence.Reason,
                FastFullRebuildStageNames.CleanupRecovery));
        try
        {
            IndexWorkerProtocol.WriteFastCleanupEvidence(paths, workerPaths.ResultPath + ".cleanup.json", evidence);
        }
        catch (Exception exception)
        {
            secondary.Add(FullRebuildFailureDiagnostics.Capture(exception,
                "source_epoch_cleanup_diagnostics_failed", FastFullRebuildStageNames.CleanupRecovery));
        }

        void Cleanup()
        {
            if (workerIdentity == null || workerIdentity.LaunchId != handoff.WorkerLaunchId ||
                !ConfirmedWorkerExited(workerIdentity)) return;
            evidence = evidence with { WorkerExitConfirmed = true };
            var lockPath = new IndexWorkerPaths(paths, handoff.JobId).WorkerLockPath;
            paths.AssertOwned(lockPath);
            FileStream lease;
            try { lease = new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException)
            {
                evidence = evidence with { Reason = "source_epoch_candidate_worker_lock_unavailable" };
                return;
            }
            using (lease)
            {
                evidence = evidence with { WorkerLockAcquired = true };
                // Revalidate all publication/terminal guards while owning the worker slot.
                if (!ConfirmedWorkerExited(workerIdentity)) return;
                var current = new Aggregator.ImmutableGenerationPublisher(paths.RunRoot, paths.PublicationRoot)
                    .ObserveActiveControl()?.Generation ?? "";
                if (current == handoff.Generation || current != activeGeneration ||
                    ControlFileExists(workerPaths.ResultPath) || ControlFileExists(workerPaths.ReceiptPath))
                {
                    evidence = evidence with { Reason = "source_epoch_candidate_recovery_evidence_present" };
                    return;
                }
                evidence = evidence with { PublicationGuardsChecked = true };
                if (Directory.Exists(workerPaths.CandidateRoot))
                {
                    var storage = new SourceEpochWorkerCandidateStorage();
                    storage.VerifyOwnership(paths, workerPaths);
                    evidence = evidence with { OwnershipVerified = true };
                    storage.DeleteOwned(paths, workerPaths);
                    evidence = evidence with { CandidateDeleted = true };
                }
                evidence = evidence with { Reason = "none" };
            }
        }
    }

    private static bool ControlFileExists(string path)
    {
        try { _ = File.GetAttributes(path); return true; }
        catch (FileNotFoundException) { return false; }
        catch (DirectoryNotFoundException) { return false; }
    }

    private static bool ConfirmedWorkerExited(IndexWorkerLaunchObservation identity)
    {
        if (identity.ProcessId is <= 0 or > int.MaxValue || identity.ProcessStartUtcTicks <= 0) return false;
        try
        {
            using var process = Process.GetProcessById((int)identity.ProcessId);
            return process.HasExited || process.StartTime.ToUniversalTime().Ticks != identity.ProcessStartUtcTicks;
        }
        catch (ArgumentException) { return true; } // The exact PID no longer exists.
        catch { return false; } // Access/probe uncertainty is not an exit proof.
    }

    private static string BoundedOwnedRelativePath(ProjectServicePaths paths, string path)
    {
        try
        {
            var relative = Path.GetRelativePath(paths.ProjectRoot, Path.GetFullPath(path))
                .Replace('\\', '/');
            return relative == ".." || relative.StartsWith("../", StringComparison.Ordinal)
                ? "outside_project/" + BoundedText(Path.GetFileName(path), 160)
                : BoundedText(relative, 512);
        }
        catch
        {
            return "unavailable";
        }
    }

    private static string BoundedText(string value, int maximumCharacters)
    {
        var normalized = value.Replace('\r', ' ').Replace('\n', ' ').Replace('\0', ' ');
        return normalized.Length <= maximumCharacters
            ? normalized
            : normalized[..maximumCharacters];
    }

    private static string BoundedExceptionType(Type type)
    {
        const int maximumCharacters = 160;
        var name = type.FullName ?? type.Name;
        var length = Math.Min(name.Length, maximumCharacters);
        var characters = new char[length];
        for (var index = 0; index < length; index++)
        {
            var character = name[index];
            characters[index] = char.IsLetterOrDigit(character) ||
                character is '.' or '_' or '+' or '`'
                    ? character
                    : '_';
        }
        return new string(characters);
    }

    private static async Task<FastFullRebuildWorkerResult> RecoverInterruptedHandoffAsync(
        ProjectServicePaths paths,
        ExternalProjectConfiguration configuration,
        string commandId,
        CancellationToken cancellationToken)
    {
        var jobId = "job-" + Guid.Parse(commandId).ToString("N");
        var fastPaths = new SourceEpochWorkerPaths(paths, jobId);
        var handoffEvidence = IndexWorkerProtocol.ReadFastHandoff(paths, fastPaths.HandoffPath);
        var handoff = handoffEvidence.Handoff;
        if (handoff.JobId != jobId || handoff.ProjectId != configuration.ProjectId ||
            handoff.ConfigurationSha256 != configuration.ConfigurationHash)
        {
            throw new ProjectServiceContractException(
                "index_worker_recovery_configuration_mismatch",
                "Interrupted Fast handoff differs from the claimed project identity.");
        }
        var lifecycle = new IndexLifecycleReceiptStore(paths, jobId).Read(configuration)
            ?? throw new ProjectServiceContractException(
                "index_lifecycle_receipt_missing",
                "Interrupted Fast handoff has no durable lifecycle receipt.");
        if (lifecycle.Stage == "worker_launched")
        {
            if (lifecycle.SuccessfulLaunchCount != 1 ||
                lifecycle.WorkerLaunchId != handoff.WorkerLaunchId)
            {
                throw new ProjectServiceContractException(
                    "index_worker_launch_identity_mismatch",
                    "Interrupted Fast handoff differs from the durable Worker launch.");
            }
            var probe = new SystemExternalWorkerProcessProbe();
            var cancellationGrace = Stopwatch.StartNew();
            var cancellationSignalled = false;
            while (probe.Matches(
                lifecycle.WorkerProcessId, lifecycle.WorkerProcessStartUtcTicks))
            {
                if (File.Exists(fastPaths.ResultPath))
                {
                    return ReadRecoveredResult(paths, configuration, commandId);
                }
                if (handoff.RunBudget != null &&
                    handoff.RunBudget.RemainingMilliseconds(DateTimeOffset.UtcNow) == 0 &&
                    !cancellationSignalled)
                {
                    WriteCancellationSignal(paths, new IndexWorkerPaths(paths, jobId).CancelPath);
                    cancellationSignalled = true;
                    cancellationGrace.Restart();
                }
                if (cancellationSignalled && cancellationGrace.ElapsedMilliseconds >=
                    handoff.ExecutionProfile.Limits.CancellationGraceMilliseconds)
                {
                    throw new ProjectServiceContractException(
                        "index_worker_cancellation_grace_exceeded",
                        "The original owned Fast Worker remained live after budget cancellation grace.");
                }
                await Task.Delay(100, cancellationToken).ConfigureAwait(false);
            }
        }
        else if (lifecycle.Stage != "claimed" || lifecycle.SuccessfulLaunchCount != 0)
        {
            throw new ProjectServiceContractException(
                "index_lifecycle_receipt_recovery_incomplete",
                "Interrupted Fast handoff has an incompatible lifecycle stage.");
        }
        if (File.Exists(fastPaths.ResultPath))
        {
            return ReadRecoveredResult(paths, configuration, commandId);
        }
        var publisher = new Aggregator.ImmutableGenerationPublisher(
            paths.RunRoot, paths.PublicationRoot);
        var active = publisher.ObserveActiveControl()?.Generation ?? "";
        if (active == handoff.Generation)
        {
            throw new ProjectServiceContractException(
                "index_worker_recovery_publication_mismatch",
                "The Fast candidate became active without a terminal result; retirement is unsafe.");
        }
        var recoverySecondary = new List<FullRebuildFailureDetail>();
        if (!File.Exists(new IndexWorkerPaths(paths, handoff.JobId).WorkerPhaseTimingPath))
        {
            recoverySecondary.Add(FullRebuildFailureDiagnostics.FromReason(
                "worker_timing_missing",
                FastFullRebuildStageNames.FromWorkerPhase(
                    ReadLastWorkerStatus(paths, handoff).Phase)));
        }
        if (!File.Exists(fastPaths.CostDiagnosticsPath))
        {
            recoverySecondary.Add(FullRebuildFailureDiagnostics.FromReason(
                "candidate_cost_diagnostics_missing",
                FastFullRebuildStageNames.FromWorkerPhase(
                    ReadLastWorkerStatus(paths, handoff).Phase)));
        }
        TryCleanupOwnedCandidateAfterWorkerExit(
            paths,
            fastPaths,
            active,
            handoff,
            lifecycle.SuccessfulLaunchCount == 1
                ? new IndexWorkerLaunchObservation(lifecycle.WorkerLaunchId,
                    lifecycle.WorkerProcessId, lifecycle.WorkerProcessStartUtcTicks)
                : null,
            recoverySecondary);
        var blocked = new FastFullRebuildWorkerResult(
            FastFullRebuildWorkerResult.SchemaFor(handoff),
            handoff.CommandIdentity,
            handoff.ProfileIdentity,
            handoff.ResultIdentity,
            handoff.JobId,
            handoff.WorkerLaunchId,
            handoff.Generation,
            SourceEpochOutcome.Blocked,
            "index_worker_result_missing_after_handoff",
            Published: false,
            Recovered: true,
            active,
            active,
            "",
            handoffEvidence.Sha256,
            "",
            0, 0, 0, 0, 0, 0, 0,
            handoff.CoveragePolicyIdentity)
        {
            FailureAttribution = FullRebuildFailureDiagnostics.Create(
                FullRebuildFailureDiagnostics.FromReason(
                    "index_worker_result_missing_after_handoff",
                    FastFullRebuildStageNames.FromWorkerPhase(
                        ReadLastWorkerStatus(paths, handoff).Phase)),
                recoverySecondary,
                handoff)
        };
        IndexWorkerProtocol.WriteFastResult(paths, fastPaths.ResultPath, blocked, handoff);
        return blocked;
    }

    private static FullRebuildRunBudget? ResolveRunBudget(
        ProjectServicePaths paths,
        ExternalProjectConfiguration configuration,
        string commandId,
        FullRebuildRunBudget? runBudget)
    {
        if (runBudget != null)
        {
            runBudget.Validate();
            return runBudget;
        }
        if (!paths.IsProduction)
        {
            return null;
        }
        var store = new ExternalControlStore(paths);
        var claim = store.ReadClaimForTerminalRecovery(ExternalCommandSlot.Index, configuration);
        var jobId = "job-" + Guid.Parse(commandId).ToString("N");
        var lifecycle = new IndexLifecycleReceiptStore(paths, jobId).Read(configuration);
        if (claim == null || claim.CommandId != commandId || claim.StopBudgetMilliseconds <= 0 ||
            lifecycle == null || lifecycle.Stage is not ("claimed" or "worker_launched") ||
            lifecycle.ClaimUtc.Length == 0)
        {
            throw new ProjectServiceContractException(
                "full_rebuild_stop_budget_not_configured",
                "Full Rebuild admission has no matching explicit finite stop budget and durable claim origin.");
        }
        return FullRebuildRunBudget.Create(claim.StopBudgetMilliseconds, lifecycle.ClaimUtc);
    }

    private static void WriteCancellationSignal(ProjectServicePaths paths, string path)
    {
        paths.AssertOwned(path);
        try
        {
            using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            stream.Write("cancel\n"u8);
            stream.Flush(flushToDisk: true);
        }
        catch (IOException) when (File.Exists(path))
        {
        }
    }

    public static FastFullRebuildWorkerResult ReadRecoveredResult(
        ProjectServicePaths paths,
        ExternalProjectConfiguration configuration,
        string commandId)
    {
        configuration.Validate(paths.ProjectRoot);
        var jobId = "job-" + Guid.Parse(commandId).ToString("N");
        var fastPaths = new SourceEpochWorkerPaths(paths, jobId);
        var handoff = IndexWorkerProtocol.ReadFastHandoff(paths, fastPaths.HandoffPath).Handoff;
        var result = IndexWorkerProtocol.ReadFastResult(paths, fastPaths.ResultPath, handoff);
        if (handoff.ProjectId != configuration.ProjectId ||
            handoff.ConfigurationSha256 != configuration.ConfigurationHash ||
            result.HandoffSha256 != IndexWorkerProtocol.ComputeSha256(fastPaths.HandoffPath) ||
            result.Published &&
                (!File.Exists(fastPaths.ReceiptPath) ||
                 result.ReceiptSha256 != IndexWorkerProtocol.ComputeSha256(fastPaths.ReceiptPath)))
        {
            throw new ProjectServiceContractException(
                "index_worker_recovery_configuration_mismatch",
                "Recovered Fast Full Rebuild evidence does not match the active configuration.");
        }
        var lifecycle = new IndexLifecycleReceiptStore(paths, jobId).Read(configuration)
            ?? throw new ProjectServiceContractException(
                "index_lifecycle_receipt_missing",
                "Recovered Fast result has no durable lifecycle receipt.");
        if (lifecycle.Stage is not ("claimed" or "worker_launched" or "terminal") ||
            lifecycle.SuccessfulLaunchCount == 1 &&
                (lifecycle.Stage is not ("worker_launched" or "terminal") ||
                 lifecycle.WorkerLaunchId != handoff.WorkerLaunchId) ||
            lifecycle.SuccessfulLaunchCount == 0 && result.Published)
        {
            throw new ProjectServiceContractException(
                "index_worker_launch_identity_mismatch",
                "Recovered Fast result differs from the durable Worker launch.");
        }
        var active = new Aggregator.ImmutableGenerationPublisher(
            paths.RunRoot, paths.PublicationRoot).ObserveActiveControl();
        var activeGeneration = active?.Generation ?? "";
        if (activeGeneration != result.ActiveGenerationAfter ||
            result.Published && (active == null ||
                active.CandidateStatus != result.CandidateStatus))
        {
            throw new ProjectServiceContractException(
                result.Published
                    ? "index_worker_recovery_publication_mismatch"
                    : "index_worker_recovery_active_mismatch",
                "Recovered Fast result differs from the active publication.");
        }
        return result;
    }
}
