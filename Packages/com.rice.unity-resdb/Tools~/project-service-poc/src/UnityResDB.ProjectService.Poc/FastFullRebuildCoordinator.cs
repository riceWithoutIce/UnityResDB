using System.Collections.ObjectModel;
using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class FastFullRebuildStageNames
{
    public const string AdmissionIdentity = "admission_identity";
    public const string ZeroContentInventory = "zero_content_inventory";
    public const string ManifestSourceRoutes = "manifest_source_routes";
    public const string ParsingProvider = "parsing_provider";
    public const string IntegrityReduction = "integrity_reduction";
    public const string AggregatorSqlitePublication = "aggregator_sqlite_publication";
    public const string SourceEpochConvergence = "source_epoch_convergence";
    public const string CleanupRecovery = "cleanup_recovery";

    public static readonly string[] Ordered =
    {
        AdmissionIdentity,
        ZeroContentInventory,
        ManifestSourceRoutes,
        ParsingProvider,
        IntegrityReduction,
        AggregatorSqlitePublication,
        SourceEpochConvergence,
        CleanupRecovery
    };

    public static bool IsKnown(string value) => Ordered.Contains(value, StringComparer.Ordinal);

    public static string FromWorkerPhase(string? phase)
    {
        return phase switch
        {
            "candidate_finalization" or "candidate_validation" or
                "candidate_validation_completed" => IntegrityReduction,
            "candidate_dispose" or "candidate_dispose_completed" or
                "candidate_ownership" => CleanupRecovery,
            "candidate_receipt" or "candidate_publication" or
                "publishing" => AggregatorSqlitePublication,
            "building_candidate" => ManifestSourceRoutes,
            "validating_manifest" => ZeroContentInventory,
            "reconciling" => SourceEpochConvergence,
            _ => AdmissionIdentity
        };
    }
}

internal sealed record FastFullRebuildStageTiming(
    string Name,
    bool Entered,
    bool Completed,
    bool OverlapsOtherStages,
    int IntervalCount,
    long InclusiveMicroseconds,
    long ExclusiveMicroseconds);

internal sealed record FastFullRebuildTimingSnapshot(
    long ClockFrequencyHz,
    long TotalInclusiveMicroseconds,
    long TotalExclusiveMicroseconds,
    IReadOnlyList<FastFullRebuildStageTiming> Stages)
{
    public FastFullRebuildStageTiming Stage(string name)
    {
        return Stages.Single(value => string.Equals(value.Name, name, StringComparison.Ordinal));
    }

    public void Validate()
    {
        if (ClockFrequencyHz < 1 || TotalInclusiveMicroseconds < 0 ||
            TotalExclusiveMicroseconds < 0 ||
            TotalExclusiveMicroseconds > TotalInclusiveMicroseconds ||
            Stages.Count != FastFullRebuildStageNames.Ordered.Length)
        {
            throw new ProjectServiceContractException(
                "fast_full_rebuild_timing_invalid",
                "Fast Full Rebuild timing totals are incomplete or invalid.");
        }

        for (var index = 0; index < Stages.Count; index++)
        {
            var stage = Stages[index];
            if (!string.Equals(
                    stage.Name,
                    FastFullRebuildStageNames.Ordered[index],
                    StringComparison.Ordinal) ||
                stage.IntervalCount < 0 ||
                stage.Entered != (stage.IntervalCount != 0) ||
                stage.Completed && !stage.Entered ||
                stage.InclusiveMicroseconds < 0 ||
                stage.ExclusiveMicroseconds < 0 ||
                stage.ExclusiveMicroseconds > stage.InclusiveMicroseconds ||
                stage.InclusiveMicroseconds > TotalInclusiveMicroseconds)
            {
                throw new ProjectServiceContractException(
                    "fast_full_rebuild_timing_invalid",
                    "Fast Full Rebuild timing stage order or bounds are invalid.");
            }
        }
    }
}

internal sealed record FastFullRebuildEpochEvidence(
    string Outcome,
    string Reason,
    int RoundCount,
    int InventoryCaptureCount,
    int RouteDispatchCount,
    long SourceInventoryContentBytesRead,
    long MetaInventoryContentBytesRead,
    string? ProofSha256);

internal sealed record FastFullRebuildSessionEvidence(
    int FactoryCreateCount,
    bool SessionCreated,
    SourceEpochWorkerCandidateState? CandidateState,
    bool SessionDisposed,
    bool WatcherDisposed,
    bool WriterClosed,
    bool RuntimeResourcesClosed);

internal sealed record FastFullRebuildRunResult(
    string Outcome,
    string Reason,
    bool Published,
    bool Recovered,
    string? CommandIdentity,
    string? ProfileIdentity,
    string? ResultIdentity,
    string? HandoffSha256,
    string? ReceiptSha256,
    string? ActiveLogicalContentBefore,
    string? ActiveLogicalContentAfter,
    string? CandidateStatus,
    string? CandidateLogicalContentSha256,
    string? CandidateDatabaseSha256,
    FastFullRebuildEpochEvidence? Epoch,
    SourceEpochWorkerCleanupEvidence? Cleanup,
    IndexWorkerRuntimeMetricsSnapshot? WorkerMetrics,
    GlobalCapacityTelemetrySnapshot? Capacity,
    FastFullRebuildSessionEvidence Session,
    FastFullRebuildTimingSnapshot Timing,
    FullRebuildFailureAttribution? FailureAttribution = null,
    WorkerMemorySummary? MemorySummary = null);

/// <summary>
/// Internal, single-run composition root for the production-shaped Fast Worker.
/// It adds source-bound admission and bounded diagnostics around the existing
/// Source Epoch, route, Governor, Aggregator, and publication implementations.
/// </summary>
internal sealed class FastFullRebuildCoordinator
{
    private readonly ProjectServicePaths paths;
    private readonly Aggregator.ImmutableGenerationPublisher publisher;
    private readonly ISourceEpochProductionObserver productionObserver;
    private readonly ISourceEpochWorkerPublicationObserver publicationObserver;
    private readonly ISourceEpochWorkerCandidateStorage candidateStorage;
    private readonly GlobalCapacityGovernor? capacityGovernor;
    private readonly FastFullRebuildTimingRecorder timing;
    private readonly bool diagnosticsCollectionEnabled;
    private readonly IWorkerMemoryProbe? memoryProbe;
    private readonly IIndexJobMonotonicClock? memoryClock;
    private readonly IIndexWorkerHeartbeatTimerFactory? memoryTimerFactory;
    private readonly StartupPrefixDiagnostics? startupDiagnostics;
    private readonly Action<string>? resourceCancellationObserver;
    private int started;

    public FastFullRebuildCoordinator(
        ProjectServicePaths paths,
        Aggregator.ImmutableGenerationPublisher publisher,
        ISourceEpochProductionObserver? productionObserver = null,
        ISourceEpochWorkerPublicationObserver? publicationObserver = null,
        ISourceEpochWorkerCandidateStorage? candidateStorage = null,
        GlobalCapacityGovernor? capacityGovernor = null,
        IIndexJobMonotonicClock? clock = null,
        bool diagnosticsCollectionEnabled = true,
        IWorkerMemoryProbe? memoryProbe = null,
        IIndexJobMonotonicClock? memoryClock = null,
        IIndexWorkerHeartbeatTimerFactory? memoryTimerFactory = null,
        StartupPrefixDiagnostics? startupDiagnostics = null,
        Action<string>? resourceCancellationObserver = null)
    {
        this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
        this.publisher = publisher ?? throw new ArgumentNullException(nameof(publisher));
        this.productionObserver = productionObserver ??
            NullSourceEpochProductionObserver.Instance;
        this.publicationObserver = publicationObserver ??
            NullSourceEpochWorkerPublicationObserver.Instance;
        this.candidateStorage = candidateStorage ?? new SourceEpochWorkerCandidateStorage();
        this.capacityGovernor = capacityGovernor;
        this.diagnosticsCollectionEnabled = diagnosticsCollectionEnabled;
        this.memoryProbe = memoryProbe;
        this.memoryClock = memoryClock;
        this.memoryTimerFactory = memoryTimerFactory;
        this.startupDiagnostics = startupDiagnostics;
        this.resourceCancellationObserver = resourceCancellationObserver;
        timing = new FastFullRebuildTimingRecorder(
            clock ?? SystemIndexJobMonotonicClock.Instance);
    }

    internal SourceEpochProductionWorkerSessionFactory? SessionFactory { get; private set; }

    internal SourceEpochProductionWorkerSession? LastSession => SessionFactory?.LastSession;

    public async Task<FastFullRebuildRunResult> RunAsync(
        string handoffPath,
        CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref started, 1) != 0)
        {
            throw new InvalidOperationException(
                "A Fast Full Rebuild coordinator represents exactly one execution.");
        }

        timing.StartRun();
        SourceEpochWorkerFastHandoff? handoff = null;
        SourceEpochWorkerGateResult? gateResult = null;
        Aggregator.PublishedGeneration? activeBefore = null;
        Aggregator.PublishedGeneration? activeAfter = null;
        string? handoffSha256 = null;
        string? failureOutcome = null;
        string? failureReason = null;
        FullRebuildFailureDetail? initiatingFailure = null;
        var secondaryFailures = new List<FullRebuildFailureDetail>();
        SourceEpochWorkerGate? workerGate = null;
        GlobalCapacityGovernor? runGovernor = null;
        var ownsGovernor = false;
        try
        {
            using (var admission = timing.Begin(FastFullRebuildStageNames.AdmissionIdentity))
            {
                activeBefore = publisher.ReadActive();
                var evidence = IndexWorkerProtocol.ReadFastHandoff(paths, handoffPath);
                handoff = evidence.Handoff;
                handoffSha256 = evidence.Sha256;
                var canonicalPaths = new SourceEpochWorkerPaths(paths, handoff.JobId);
                if (!string.Equals(
                        Path.GetFullPath(handoffPath),
                        Path.GetFullPath(canonicalPaths.HandoffPath),
                        StringComparison.OrdinalIgnoreCase))
                {
                    throw new ProjectServiceContractException(
                        "source_epoch_fast_handoff_path_mismatch",
                        "Fast Worker handoff is not at its canonical per-job path.");
                }

                _ = handoff.Validate(paths);
                _ = handoff.ValidateBindingOnly();
                runGovernor = capacityGovernor ?? GlobalCapacityGovernor.ForWorker(
                    handoff.ExecutionProfile.Limits,
                    handoff.CoveragePolicyIdentity == SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
                ownsGovernor = capacityGovernor == null;
                var observedProduction = new FastFullRebuildProductionObserver(
                    timing,
                    productionObserver);
                SessionFactory = new SourceEpochProductionWorkerSessionFactory(
                    observedProduction,
                    runGovernor,
                    startupDiagnostics: startupDiagnostics,
                    diagnosticsCollectionEnabled: diagnosticsCollectionEnabled,
                    memoryProbe: memoryProbe, memoryClock: memoryClock,
                    memoryTimerFactory: memoryTimerFactory, resourceCancellationObserver: resourceCancellationObserver);
                admission.Complete();
            }

            var timedFactory = new FastFullRebuildTimedSessionFactory(
                SessionFactory ?? throw new InvalidOperationException(
                    "Fast production session admission did not complete."),
                timing);
            var timedStorage = new FastFullRebuildTimedCandidateStorage(
                candidateStorage,
                timing);
            var observedPublication = new FastFullRebuildPublicationObserver(
                timing,
                publicationObserver);
            workerGate = new SourceEpochWorkerGate(
                    paths,
                    timedFactory,
                    publisher,
                    observedPublication,
                    timedStorage,
                    productionObserver as ISourceEpochWorkerPhaseObserver,
                    startupDiagnostics);
            gateResult = await workerGate
                .RunBoundAsync(
                    handoffPath,
                    handoffSha256,
                    cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException exception) when (cancellationToken.IsCancellationRequested)
        {
            failureOutcome = SourceEpochOutcome.Cancelled;
            failureReason = SourceEpochReason.Cancelled;
            initiatingFailure = FullRebuildFailureDiagnostics.Capture(exception,
                failureReason, FastFullRebuildStageNames.AdmissionIdentity);
        }
        catch (Exception exception)
        {
            failureOutcome = SourceEpochOutcome.Failed;
            failureReason = FailureCode(exception);
            initiatingFailure = FullRebuildFailureDiagnostics.Capture(exception,
                failureReason, FastFullRebuildStageNames.AdmissionIdentity);
        }

        try
        {
            activeAfter = publisher.ReadActive();
        }
        catch (Exception exception) when (gateResult == null)
        {
            failureOutcome ??= SourceEpochOutcome.Blocked;
            failureReason ??= "fast_full_rebuild_active_state_unreadable";
            secondaryFailures.Add(FullRebuildFailureDiagnostics.Capture(exception,
                "fast_full_rebuild_active_state_unreadable", FastFullRebuildStageNames.CleanupRecovery));
        }

        var session = SessionFactory?.LastSession;
        GlobalCapacityTelemetrySnapshot? capacity = null;
        if (SessionFactory?.CapacityGovernorOrNull is { } governor)
        {
            capacity = governor.CaptureTelemetry();
        }

        if (ownsGovernor && runGovernor != null)
        {
            using var cleanup = timing.Begin(FastFullRebuildStageNames.CleanupRecovery);
            runGovernor.Dispose();
            cleanup.Complete();
        }

        var timingSnapshot = timing.Capture();
        timingSnapshot.Validate();
        var epoch = gateResult?.Epoch;
        var outcome = gateResult?.Outcome ?? failureOutcome ?? SourceEpochOutcome.Failed;
        var reason = gateResult?.Reason ?? failureReason ??
            "fast_full_rebuild_terminal_missing";
        var memoryFailure = session?.MemoryFailure;
        if (memoryFailure != null && ! (gateResult?.Published ?? false) &&
            reason is SourceEpochReason.RouteFailure or SourceEpochReason.Cancelled or "source_epoch_worker_failure")
        {
            reason = memoryFailure.Code;
            outcome = SourceEpochOutcome.Failed;
            initiatingFailure = FullRebuildFailureDiagnostics.Capture(memoryFailure, reason,
                FastFullRebuildStageNames.ParsingProvider);
        }
        if (reason == SourceEpochReason.RouteFailure && capacity != null &&
            capacity.LastTerminalReason is
                GlobalCapacityGovernor.RejectedReason or
                GlobalCapacityGovernor.CancelledReason or
                GlobalCapacityGovernor.TimeoutReason or
                GlobalCapacityGovernor.PartialAcquireFailureReason or
                GlobalCapacityGovernor.DisposedReason)
        {
            reason = capacity.LastTerminalReason;
        }

        return new FastFullRebuildRunResult(
            outcome,
            reason,
            gateResult?.Published ?? false,
            gateResult?.Recovered ?? false,
            handoff?.CommandIdentity,
            handoff?.ProfileIdentity,
            handoff?.ResultIdentity,
            handoffSha256,
            gateResult?.ReceiptSha256,
            activeBefore?.LogicalContentSha256,
            activeAfter?.LogicalContentSha256,
            gateResult?.Publication?.CandidateStatus ?? session?.Candidate?.Database.CandidateStatus,
            gateResult?.Publication?.LogicalContentSha256 ??
                session?.Candidate?.Database.LogicalContentSha256,
            gateResult?.Publication?.DatabaseSha256,
            epoch == null
                ? null
                : new FastFullRebuildEpochEvidence(
                    epoch.Outcome,
                    epoch.Reason,
                    epoch.RoundCount,
                    epoch.InventoryCaptureCount,
                    epoch.RouteDispatchCount,
                    epoch.SourceInventoryContentBytesRead,
                    epoch.MetaInventoryContentBytesRead,
                    epoch.Proof?.ProofSha256),
            gateResult?.Cleanup ?? workerGate?.CleanupEvidence,
            session?.Metrics,
            capacity,
            new FastFullRebuildSessionEvidence(
                SessionFactory?.CreateCount ?? 0,
                session != null,
                session?.CandidateState,
                session?.IsDisposed ?? false,
                session?.WatcherDisposed ?? false,
                session?.WriterClosed ?? false,
                session?.RuntimeResourcesClosed ?? false),
            timingSnapshot,
            MergeFailureAttribution(), session?.MemorySummary);

        FullRebuildFailureAttribution? MergeFailureAttribution()
        {
            var gateFailure = gateResult?.FailureAttribution ?? workerGate?.FailureAttribution;
            // Keep the terminal reason authoritative even when context was captured below the gate.
            var detail = memoryFailure != null && initiatingFailure?.Code == memoryFailure.Code
                ? initiatingFailure : gateFailure?.Initiating ?? initiatingFailure;
            if (detail?.ExceptionType == "absent" &&
                gateResult?.Reason == SourceEpochReason.RouteFailure && session?.RouteFailure != null)
                detail = session.RouteFailure;
            if (detail != null) detail = detail with { Code = reason };
            else if (outcome != SourceEpochOutcome.Converged)
                detail = FullRebuildFailureDiagnostics.FromReason(reason,
                    FastFullRebuildStageNames.SourceEpochConvergence);
            return FullRebuildFailureDiagnostics.Create(detail,
                (gateFailure?.Secondary ?? Array.Empty<FullRebuildFailureDetail>())
                    .Concat(secondaryFailures).ToArray(), handoff);
        }
    }

    private static string FailureCode(Exception exception)
    {
        return exception switch
        {
            ProjectServiceContractException value => value.Code,
            IndexWorkerContractException value => value.Code,
            SourceEpochKernelException value => value.Reason,
            Aggregator.AggregatorContractException value => value.Code,
            Aggregator.PublicationContractException value => value.Code,
            Aggregator.InjectedPublicationException value =>
                "fast_full_rebuild_publication_injected_failure",
            FileNotFoundException => "fast_full_rebuild_handoff_missing",
            IOException => "fast_full_rebuild_io_failure",
            InvalidDataException => "fast_full_rebuild_data_invalid",
            _ => "fast_full_rebuild_failure"
        };
    }
}

internal sealed class FastFullRebuildTimedSessionFactory : ISourceEpochWorkerSessionFactory
{
    private readonly SourceEpochProductionWorkerSessionFactory inner;
    private readonly FastFullRebuildTimingRecorder timing;

    public FastFullRebuildTimedSessionFactory(
        SourceEpochProductionWorkerSessionFactory inner,
        FastFullRebuildTimingRecorder timing)
    {
        this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
        this.timing = timing ?? throw new ArgumentNullException(nameof(timing));
    }

    public async ValueTask<ISourceEpochWorkerSession> CreateAsync(
        ProjectServicePaths paths,
        SourceEpochWorkerPaths workerPaths,
        SourceEpochWorkerFastHandoff handoff,
        string handoffSha256,
        CancellationToken cancellationToken)
    {
        using var interval = timing.Begin(FastFullRebuildStageNames.AdmissionIdentity);
        var session = await inner.CreateAsync(
            paths,
            workerPaths,
            handoff,
            handoffSha256,
            cancellationToken).ConfigureAwait(false);
        interval.Complete();
        return new FastFullRebuildTimedSession(session, inner, timing);
    }
}

internal sealed class FastFullRebuildTimedSession :
    ISourceEpochWorkerSession, ISourceEpochV2Session
{
    private readonly ISourceEpochWorkerSession inner;
    private readonly SourceEpochProductionWorkerSessionFactory factory;
    private readonly FastFullRebuildTimingRecorder timing;

    public FastFullRebuildTimedSession(
        ISourceEpochWorkerSession inner,
        SourceEpochProductionWorkerSessionFactory factory,
        FastFullRebuildTimingRecorder timing)
    {
        this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
        this.factory = factory ?? throw new ArgumentNullException(nameof(factory));
        this.timing = timing ?? throw new ArgumentNullException(nameof(timing));
        Inventory = new TimedInventory(inner.Inventory, timing);
        Watcher = new TimedWatcher(inner.Watcher, timing);
        Routes = new TimedRoutes(inner.Routes, timing);
    }

    public ISourceEpochBindingProbe BindingProbe => inner.BindingProbe;

    public ISourceEpochInventory Inventory { get; }

    public ISourceEpochWatcherObservation Watcher { get; }

    public ISourceEpochRouteExecutor Routes { get; }

    public ISourceEpochScheduler Scheduler => inner.Scheduler;

    public SourceEpochWorkerCandidateState CandidateState => inner.CandidateState;

    public async ValueTask BuildInitialCandidateAsync(
        SourceEpochInventoryCapture inventory,
        SourceEpochFrozenBinding binding,
        CancellationToken cancellationToken)
    {
        if (inner is not ISourceEpochV2Session v2)
            throw new ProjectServiceContractException(
                "source_epoch_v2_session_missing",
                "The timed Worker has no v2 Inventory route.");
        using var interval = timing.Begin(FastFullRebuildStageNames.ManifestSourceRoutes);
        await v2.BuildInitialCandidateAsync(inventory, binding, cancellationToken)
            .ConfigureAwait(false);
        interval.Complete();
    }

    public async ValueTask<Aggregator.AggregatorRunResult> CompleteCandidateAsync(
        SourceEpochConvergenceProof proof,
        CancellationToken cancellationToken)
    {
        using var interval = timing.Begin(FastFullRebuildStageNames.IntegrityReduction);
        factory.CapacityGovernor.AssertBalanced();
        var result = await inner.CompleteCandidateAsync(proof, cancellationToken)
            .ConfigureAwait(false);
        interval.Complete();
        return result;
    }

    public void AbortCandidate() => inner.AbortCandidate();

    public void MarkPublicationCommitted() => inner.MarkPublicationCommitted();

    public async ValueTask DisposeAsync()
    {
        using var interval = timing.Begin(FastFullRebuildStageNames.CleanupRecovery);
        await inner.DisposeAsync().ConfigureAwait(false);
        interval.Complete();
    }

    private sealed class TimedInventory : ISourceEpochInventory
    {
        private readonly ISourceEpochInventory inner;
        private readonly FastFullRebuildTimingRecorder timing;

        public TimedInventory(
            ISourceEpochInventory inner,
            FastFullRebuildTimingRecorder timing)
        {
            this.inner = inner;
            this.timing = timing;
        }

        public async ValueTask<SourceEpochInventoryCapture> CaptureAsync(
            SourceEpochFrozenBinding binding,
            CancellationToken cancellationToken)
        {
            using var interval = timing.Begin(
                FastFullRebuildStageNames.ZeroContentInventory);
            var result = await inner.CaptureAsync(binding, cancellationToken)
                .ConfigureAwait(false);
            interval.Complete();
            return result;
        }
    }

    private sealed class TimedWatcher : ISourceEpochWatcherObservation
    {
        private readonly ISourceEpochWatcherObservation inner;
        private readonly FastFullRebuildTimingRecorder timing;
        private FastFullRebuildTimingScope? convergence;

        public TimedWatcher(
            ISourceEpochWatcherObservation inner,
            FastFullRebuildTimingRecorder timing)
        {
            this.inner = inner;
            this.timing = timing;
        }

        public void Start()
        {
            convergence = timing.Begin(FastFullRebuildStageNames.SourceEpochConvergence);
            try
            {
                inner.Start();
            }
            catch
            {
                convergence.Dispose();
                throw;
            }
        }

        public SourceEpochWatcherRead ReadSince(long afterSequence) =>
            inner.ReadSince(afterSequence);

        public SourceEpochWatcherSeal TrySeal(long expectedHighWatermark)
        {
            var result = inner.TrySeal(expectedHighWatermark);
            if (result.Sealed)
            {
                convergence?.Complete();
            }

            return result;
        }
    }

    private sealed class TimedRoutes : ISourceEpochRouteExecutor
    {
        private readonly ISourceEpochRouteExecutor inner;
        private readonly FastFullRebuildTimingRecorder timing;

        public TimedRoutes(
            ISourceEpochRouteExecutor inner,
            FastFullRebuildTimingRecorder timing)
        {
            this.inner = inner;
            this.timing = timing;
        }

        public async ValueTask BuildInitialCandidateAsync(
            SourceEpochFrozenBinding binding,
            CancellationToken cancellationToken)
        {
            using var interval = timing.Begin(FastFullRebuildStageNames.ManifestSourceRoutes);
            await inner.BuildInitialCandidateAsync(binding, cancellationToken)
                .ConfigureAwait(false);
            interval.Complete();
        }

        public SourceEpochRouteSelection ResolveOwner(
            string logicalPath,
            string? knownClassificationKey) =>
            inner.ResolveOwner(logicalPath, knownClassificationKey);

        public async ValueTask DispatchAsync(
            SourceEpochRouteDispatch dispatch,
            CancellationToken cancellationToken)
        {
            using var interval = timing.Begin(FastFullRebuildStageNames.ManifestSourceRoutes);
            await inner.DispatchAsync(dispatch, cancellationToken).ConfigureAwait(false);
            interval.Complete();
        }
    }
}

internal sealed class FastFullRebuildTimedCandidateStorage :
    ISourceEpochWorkerCandidateStorage
{
    private readonly ISourceEpochWorkerCandidateStorage inner;
    private readonly FastFullRebuildTimingRecorder timing;

    public FastFullRebuildTimedCandidateStorage(
        ISourceEpochWorkerCandidateStorage inner,
        FastFullRebuildTimingRecorder timing)
    {
        this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
        this.timing = timing ?? throw new ArgumentNullException(nameof(timing));
    }

    public void Prepare(ProjectServicePaths paths, SourceEpochWorkerPaths workerPaths)
    {
        using var interval = timing.Begin(FastFullRebuildStageNames.AdmissionIdentity);
        inner.Prepare(paths, workerPaths);
        interval.Complete();
    }

    public void VerifyOwnership(ProjectServicePaths paths, SourceEpochWorkerPaths workerPaths)
    {
        using var interval = timing.Begin(FastFullRebuildStageNames.CleanupRecovery);
        inner.VerifyOwnership(paths, workerPaths);
        interval.Complete();
    }

    public void DeleteOwned(ProjectServicePaths paths, SourceEpochWorkerPaths workerPaths)
    {
        using var interval = timing.Begin(FastFullRebuildStageNames.CleanupRecovery);
        inner.DeleteOwned(paths, workerPaths);
        interval.Complete();
    }
}

internal sealed class FastFullRebuildProductionObserver : ISourceEpochProductionObserver
{
    private readonly FastFullRebuildTimingRecorder timing;
    private readonly ISourceEpochProductionObserver inner;

    public FastFullRebuildProductionObserver(
        FastFullRebuildTimingRecorder timing,
        ISourceEpochProductionObserver inner)
    {
        this.timing = timing;
        this.inner = inner;
    }

    public void Observe(SourceEpochProductionObservation observation)
    {
        timing.ObserveProduction(observation);
        inner.Observe(observation);
    }
}

internal sealed class FastFullRebuildPublicationObserver :
    ISourceEpochWorkerPublicationObserver
{
    private readonly FastFullRebuildTimingRecorder timing;
    private readonly ISourceEpochWorkerPublicationObserver inner;

    public FastFullRebuildPublicationObserver(
        FastFullRebuildTimingRecorder timing,
        ISourceEpochWorkerPublicationObserver inner)
    {
        this.timing = timing;
        this.inner = inner;
    }

    public void BeforePublish(string receiptPath, string receiptSha256)
    {
        timing.PublicationStarted();
        inner.BeforePublish(receiptPath, receiptSha256);
    }

    public void AfterCommit(Aggregator.PublishedGeneration published)
    {
        timing.PublicationCompleted();
        inner.AfterCommit(published);
    }
}

internal sealed class FastFullRebuildTimingRecorder
{
    private readonly object sync = new();
    private readonly IIndexJobMonotonicClock clock;
    private readonly List<TimingInterval> intervals = new();
    private readonly Dictionary<int, ActiveTimingInterval> active = new();
    private readonly Dictionary<string, FastFullRebuildTimingScope> routes = new(StringComparer.Ordinal);
    private FastFullRebuildTimingScope? aggregator;
    private FastFullRebuildTimingScope? publication;
    private long runStarted;
    private int nextId;
    private bool started;
    private bool captured;

    public FastFullRebuildTimingRecorder(IIndexJobMonotonicClock clock)
    {
        this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
        ExternalControlProtocol.RequireSafe(clock.Frequency, "clock_frequency_hz", positive: true);
    }

    public void StartRun()
    {
        lock (sync)
        {
            if (started)
            {
                throw new InvalidOperationException("Fast timing already started.");
            }

            runStarted = ReadTimestamp();
            started = true;
        }
    }

    public FastFullRebuildTimingScope Begin(string stage)
    {
        if (!FastFullRebuildStageNames.IsKnown(stage))
        {
            throw new ArgumentException("Unknown Fast timing stage.", nameof(stage));
        }

        lock (sync)
        {
            if (!started || captured)
            {
                throw new InvalidOperationException("Fast timing is not active.");
            }

            var id = checked(++nextId);
            active.Add(id, new ActiveTimingInterval(stage, ReadTimestamp()));
            return new FastFullRebuildTimingScope(this, id);
        }
    }

    public void ObserveProduction(SourceEpochProductionObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        lock (sync)
        {
            switch (observation.Phase)
            {
                case SourceEpochProductionPhases.RouteStarting
                    when observation.RouteOwner is
                        IndexWorkerProductionRouteOwners.OrdinaryYaml or
                        IndexWorkerProductionRouteOwners.LargeYamlV4:
                    var key = observation.LogicalPath ?? string.Empty;
                    if (routes.Remove(key, out var previous)) previous.Dispose();
                    routes.Add(key, BeginNoLock(FastFullRebuildStageNames.ParsingProvider));
                    break;
                case SourceEpochProductionPhases.RouteCompleted
                    when observation.RouteOwner is
                        IndexWorkerProductionRouteOwners.OrdinaryYaml or
                        IndexWorkerProductionRouteOwners.LargeYamlV4:
                    if (routes.Remove(observation.LogicalPath ?? string.Empty, out var completedRoute))
                        completedRoute.Complete();
                    break;
                case SourceEpochProductionPhases.AggregatorStarted:
                    aggregator?.Dispose();
                    aggregator = BeginNoLock(
                        FastFullRebuildStageNames.AggregatorSqlitePublication);
                    break;
                case SourceEpochProductionPhases.AggregatorCompleted:
                    aggregator?.Complete();
                    aggregator = null;
                    break;
            }
        }
    }

    public void PublicationStarted()
    {
        lock (sync)
        {
            publication?.Dispose();
            publication = BeginNoLock(
                FastFullRebuildStageNames.AggregatorSqlitePublication);
        }
    }

    public void PublicationCompleted()
    {
        lock (sync)
        {
            publication?.Complete();
            publication = null;
        }
    }

    public FastFullRebuildTimingSnapshot Capture()
    {
        lock (sync)
        {
            if (!started || captured)
            {
                throw new InvalidOperationException("Fast timing cannot be captured twice.");
            }

            foreach (var id in active.Keys.ToArray())
            {
                CloseNoLock(id, completed: false);
            }

            var ended = ReadTimestamp();
            captured = true;
            var total = new TickRange(runStarted, ended);
            var stages = new List<FastFullRebuildStageTiming>(
                FastFullRebuildStageNames.Ordered.Length);
            foreach (var name in FastFullRebuildStageNames.Ordered)
            {
                var ownIntervals = intervals
                    .Where(value => string.Equals(value.Name, name, StringComparison.Ordinal))
                    .ToArray();
                var own = Merge(ownIntervals.Select(value => value.Range));
                var others = Merge(intervals
                    .Where(value => !string.Equals(value.Name, name, StringComparison.Ordinal))
                    .Select(value => value.Range));
                var inclusiveTicks = Duration(own);
                var overlappingTicks = Duration(Intersect(own, others));
                stages.Add(new FastFullRebuildStageTiming(
                    name,
                    ownIntervals.Length != 0,
                    ownIntervals.Length != 0 && ownIntervals.All(value => value.Completed),
                    overlappingTicks != 0,
                    ownIntervals.Length,
                    ToMicroseconds(inclusiveTicks),
                    ToMicroseconds(inclusiveTicks - overlappingTicks)));
            }

            var attributed = Merge(intervals.Select(value => value.Range));
            var attributedTicks = Duration(Intersect(new[] { total }, attributed));
            return new FastFullRebuildTimingSnapshot(
                clock.Frequency,
                ToMicroseconds(total.End - total.Start),
                ToMicroseconds((total.End - total.Start) - attributedTicks),
                new ReadOnlyCollection<FastFullRebuildStageTiming>(stages));
        }
    }

    internal void Close(int id, bool completed)
    {
        lock (sync)
        {
            CloseNoLock(id, completed);
        }
    }

    private FastFullRebuildTimingScope BeginNoLock(string stage)
    {
        var id = checked(++nextId);
        active.Add(id, new ActiveTimingInterval(stage, ReadTimestamp()));
        return new FastFullRebuildTimingScope(this, id);
    }

    private void CloseNoLock(int id, bool completed)
    {
        if (!active.Remove(id, out var value))
        {
            return;
        }

        var ended = ReadTimestamp();
        intervals.Add(new TimingInterval(
            value.Name,
            new TickRange(value.Start, ended),
            completed));
    }

    private long ReadTimestamp()
    {
        var value = clock.GetTimestamp();
        if (value < 0 || started && value < runStarted)
        {
            throw new InvalidOperationException("The Fast monotonic clock regressed.");
        }

        return value;
    }

    private long ToMicroseconds(long ticks)
    {
        if (ticks < 0)
        {
            throw new InvalidOperationException("Fast timing produced a negative interval.");
        }

        return checked((long)Math.Round(
            ticks * 1_000_000m / clock.Frequency,
            MidpointRounding.AwayFromZero));
    }

    private static IReadOnlyList<TickRange> Merge(IEnumerable<TickRange> values)
    {
        var ordered = values
            .Where(value => value.End >= value.Start)
            .OrderBy(value => value.Start)
            .ThenBy(value => value.End)
            .ToArray();
        if (ordered.Length == 0)
        {
            return Array.Empty<TickRange>();
        }

        var merged = new List<TickRange>();
        var current = ordered[0];
        foreach (var next in ordered.Skip(1))
        {
            if (next.Start <= current.End)
            {
                current = current with { End = Math.Max(current.End, next.End) };
            }
            else
            {
                merged.Add(current);
                current = next;
            }
        }

        merged.Add(current);
        return merged;
    }

    private static IReadOnlyList<TickRange> Intersect(
        IReadOnlyList<TickRange> first,
        IReadOnlyList<TickRange> second)
    {
        var result = new List<TickRange>();
        var left = 0;
        var right = 0;
        while (left < first.Count && right < second.Count)
        {
            var start = Math.Max(first[left].Start, second[right].Start);
            var end = Math.Min(first[left].End, second[right].End);
            if (end > start)
            {
                result.Add(new TickRange(start, end));
            }

            if (first[left].End < second[right].End)
            {
                left++;
            }
            else
            {
                right++;
            }
        }

        return Merge(result);
    }

    private static long Duration(IEnumerable<TickRange> values)
    {
        long total = 0;
        foreach (var value in values)
        {
            total = checked(total + (value.End - value.Start));
        }

        return total;
    }

    private sealed record ActiveTimingInterval(string Name, long Start);

    private sealed record TimingInterval(string Name, TickRange Range, bool Completed);

    private sealed record TickRange(long Start, long End);
}

internal sealed class FastFullRebuildTimingScope : IDisposable
{
    private readonly FastFullRebuildTimingRecorder owner;
    private readonly int id;
    private int disposed;
    private bool completed;

    public FastFullRebuildTimingScope(FastFullRebuildTimingRecorder owner, int id)
    {
        this.owner = owner;
        this.id = id;
    }

    public void Complete()
    {
        completed = true;
        Dispose();
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) == 0)
        {
            owner.Close(id, completed);
        }
    }
}
