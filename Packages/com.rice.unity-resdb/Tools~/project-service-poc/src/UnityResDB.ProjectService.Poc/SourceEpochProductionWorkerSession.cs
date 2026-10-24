using System.Diagnostics;
using System.Runtime.ExceptionServices;
using Aggregator = Rice.UnityResDB.FactAggregator;
using StableReader = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal static class SourceEpochProductionPhases
{
    public const string InventoryCapture = "inventory_capture";
    public const string ManifestScan = "manifest_scan";
    public const string ManifestReady = "manifest_ready";
    public const string RouteStarting = "route_starting";
    public const string RouteCompleted = "route_completed";
    public const string Progress = "progress";
    public const string AggregatorStarted = "aggregator_started";
    public const string AggregatorCompleted = "aggregator_completed";
    public const string SessionDisposed = "session_disposed";
    // Tail phases are durable worker status evidence. They intentionally do
    // not change the terminal result wire or imply resumable candidate state.
    public const string CandidateFinalization = "candidate_finalization";
    public const string CandidateValidation = "candidate_validation";
    public const string CandidateValidationCompleted = "candidate_validation_completed";
    public const string CandidateDispose = "candidate_dispose";
    public const string CandidateDisposeCompleted = "candidate_dispose_completed";
    public const string CandidateOwnership = "candidate_ownership";
    public const string CandidateReceipt = "candidate_receipt";
    public const string CandidatePublication = "candidate_publication";
}

internal sealed record SourceEpochProductionObservation(
    string Phase,
    string? LogicalPath = null,
    string? RouteOwner = null,
    long ProcessedRecords = 0,
    long TotalRecords = 0);

internal interface ISourceEpochProductionObserver
{
    void Observe(SourceEpochProductionObservation observation);
}

internal sealed class NullSourceEpochProductionObserver : ISourceEpochProductionObserver
{
    public static NullSourceEpochProductionObserver Instance { get; } = new();

    public void Observe(SourceEpochProductionObservation observation)
    {
        _ = observation;
    }
}

internal sealed class SourceEpochProductionWorkerSessionFactory :
    ISourceEpochWorkerSessionFactory
{
    private readonly ISourceEpochProductionObserver observer;
    private readonly Action<ProductionManifestReadObservation>? manifestReadObserver;
    private readonly bool diagnosticsCollectionEnabled;
    private readonly IWorkerMemoryProbe? memoryProbe;
    private readonly IIndexJobMonotonicClock? memoryClock;
    private readonly IIndexWorkerHeartbeatTimerFactory? memoryTimerFactory;
    private readonly StartupPrefixDiagnostics? startupDiagnostics;
    private readonly Action<string>? resourceCancellationObserver;
    private readonly object sync = new();
    private GlobalCapacityGovernor? capacityGovernor;
    private int createCount;
    private SourceEpochProductionWorkerSession? lastSession;

    public SourceEpochProductionWorkerSessionFactory(
        ISourceEpochProductionObserver? observer = null,
        GlobalCapacityGovernor? capacityGovernor = null,
        Action<ProductionManifestReadObservation>? manifestReadObserver = null,
        bool diagnosticsCollectionEnabled = true,
        IWorkerMemoryProbe? memoryProbe = null,
        IIndexJobMonotonicClock? memoryClock = null,
        IIndexWorkerHeartbeatTimerFactory? memoryTimerFactory = null,
        StartupPrefixDiagnostics? startupDiagnostics = null,
        Action<string>? resourceCancellationObserver = null)
    {
        this.observer = observer ?? NullSourceEpochProductionObserver.Instance;
        this.capacityGovernor = capacityGovernor;
        this.manifestReadObserver = manifestReadObserver;
        this.diagnosticsCollectionEnabled = diagnosticsCollectionEnabled;
        this.memoryProbe = memoryProbe;
        this.memoryClock = memoryClock;
        this.memoryTimerFactory = memoryTimerFactory;
        this.startupDiagnostics = startupDiagnostics;
        this.resourceCancellationObserver = resourceCancellationObserver;
    }

    public int CreateCount
    {
        get
        {
            lock (sync)
            {
                return createCount;
            }
        }
    }

    internal SourceEpochProductionWorkerSession? LastSession
    {
        get
        {
            lock (sync)
            {
                return lastSession;
            }
        }
    }

    internal GlobalCapacityGovernor CapacityGovernor
    {
        get
        {
            lock (sync)
            {
                return capacityGovernor ?? throw new InvalidOperationException(
                    "The production capacity Governor has not been initialized.");
            }
        }
    }

    internal GlobalCapacityGovernor? CapacityGovernorOrNull
    {
        get
        {
            lock (sync)
            {
                return capacityGovernor;
            }
        }
    }

    public ValueTask<ISourceEpochWorkerSession> CreateAsync(
        ProjectServicePaths paths,
        SourceEpochWorkerPaths workerPaths,
        SourceEpochWorkerFastHandoff handoff,
        string handoffSha256,
        CancellationToken cancellationToken)
    {
        _ = handoffSha256;
        cancellationToken.ThrowIfCancellationRequested();
        handoff.Validate(paths);
        lock (sync)
        {
            if (capacityGovernor == null)
            {
                capacityGovernor = GlobalCapacityGovernor.ForWorker(
                    handoff.ExecutionProfile.Limits,
                    handoff.CoveragePolicyIdentity == SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
            }
            else if (!capacityGovernor.Limits.Equals(
                    GlobalCapacityLimits.From(handoff.ExecutionProfile.Limits,
                        handoff.CoveragePolicyIdentity == SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity)))
            {
                throw new ProjectServiceContractException(
                    "global_capacity_profile_drift",
                    "The production capacity profile changed within one Worker process.");
            }

            var governor = capacityGovernor ?? throw new InvalidOperationException(
                "The production capacity Governor could not be initialized.");
            createCount++;
            var session = new SourceEpochProductionWorkerSession(
                paths,
                workerPaths,
                handoff,
                observer,
                governor,
                cancellationToken,
                manifestReadObserver,
                diagnosticsCollectionEnabled, memoryProbe, memoryClock, memoryTimerFactory,
                startupDiagnostics, resourceCancellationObserver);
            lastSession = session;
            return ValueTask.FromResult<ISourceEpochWorkerSession>(session);
        }
    }
}

internal sealed class SourceEpochProductionWorkerSession :
    ISourceEpochWorkerSession, ISourceEpochV2Session
{
    private readonly ProjectServicePaths paths;
    private readonly SourceEpochWorkerPaths workerPaths;
    private readonly SourceEpochWorkerFastHandoff handoff;
    private readonly ISourceEpochProductionObserver observer;
    private readonly Action<ProductionManifestReadObservation> manifestReadObserver;
    private readonly GlobalCapacityGovernor capacityGovernor;
    private readonly StartupPrefixDiagnostics? startupDiagnostics;
    private readonly IReadOnlyList<ProductionSourceRoot> sourceRoots;
    private readonly ProductionExcludeMatcher excludes;
    private readonly SourceEpochProductionBindingProbe binding;
    private readonly SourceEpochProductionScheduler scheduler;
    private readonly SourceEpochProductionWatcher watcher;
    private readonly SourceEpochProductionInventory inventory;
    private readonly SourceEpochProductionRoutes routes;
    private readonly Aggregator.AggregatorLimits aggregatorLimits;
    private readonly StableReader.StableFileReader stableFileReader = new();
    private readonly StableReader.MetaYamlAdapter metaAdapter = new();
    private readonly StableReader.MetaFirstCoordinator stableCoordinator;
    private readonly StableReader.IdentityOnlyAssetReader identityOnlyReader;
    private readonly IndexWorkerRuntimeMetrics metrics;
    private readonly SemaphoreSlim v4SessionGate = new(1, 1);
    private readonly IndexWorkerResourceGuard guard;
    private readonly IndexWorkerDocumentRangeV4Executor v4Executor;
    private readonly IndexWorkerV4ReceiptStore v4Receipts;
    private readonly string v4EngineBinaryHash;
    // Keep only the compact route facts needed by watcher reconciliation. The
    // complete ManifestRecord payload remains in the bounded on-disk snapshot.
    private readonly Dictionary<string, CurrentRoute> currentRoutes;
    private readonly SortedSet<string> conflictedMetaPaths;
    private int conflictedMetaCount;
    private int metaProjectionOverflowCount;
    private readonly SortedSet<string> metaProjectionOverflowPaths;
    private long indexedRecordCount;
    private Aggregator.SingleWriterFactAggregator? aggregator;
    private ReconcileManifestSnapshot? manifest;
    private SourceEpochInventoryCapture? initialInventoryV2;
    private IndexWorkerSourceResolver? resolver;
    private IndexWorkerRequest? routeRequest;
    private Aggregator.AggregatorRunResult? candidate;
    private bool publicationCommitted;
    private bool disposed;
    private bool writerDisposeCompleted;
    private bool guardDisposeCompleted;
    private bool v4SessionGateDisposeCompleted;
    private long manifestSourceBytesRead;
    private long manifestMetaBytesRead;
    private int firstRouteDispatchRecorded;
    private int firstRouteCompletionRecorded;
    private int firstOrdinaryCompletionRecorded;

    public SourceEpochProductionWorkerSession(
        ProjectServicePaths paths,
        SourceEpochWorkerPaths workerPaths,
        SourceEpochWorkerFastHandoff handoff,
        ISourceEpochProductionObserver observer,
        GlobalCapacityGovernor capacityGovernor,
        CancellationToken cancellationToken,
        Action<ProductionManifestReadObservation>? manifestReadObserver = null,
        bool diagnosticsCollectionEnabled = true,
        IWorkerMemoryProbe? memoryProbe = null,
        IIndexJobMonotonicClock? memoryClock = null,
        IIndexWorkerHeartbeatTimerFactory? memoryTimerFactory = null,
        StartupPrefixDiagnostics? startupDiagnostics = null,
        Action<string>? resourceCancellationObserver = null)
    {
        this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
        this.workerPaths = workerPaths ?? throw new ArgumentNullException(nameof(workerPaths));
        this.handoff = handoff ?? throw new ArgumentNullException(nameof(handoff));
        this.observer = observer ?? throw new ArgumentNullException(nameof(observer));
        this.capacityGovernor = capacityGovernor ??
            throw new ArgumentNullException(nameof(capacityGovernor));
        this.startupDiagnostics = startupDiagnostics;
        metrics = new IndexWorkerRuntimeMetrics(diagnosticsCollectionEnabled);
        if (startupDiagnostics != null) metrics.DiagnosticRouteWork = new();
        if (startupDiagnostics != null)
            metrics.OrdinaryProviderCompletedObserver = () => RecordStartupRouteMilestone("first_ordinary_provider_completed");
        sourceRoots = handoff.SourceRoots.Select(value => new ProductionSourceRoot(
            new ManifestRootStamp(value.LogicalRoot, value.Kind, value.ResolutionToken),
            value)).ToArray();
        foreach (var root in handoff.SourceRoots)
        {
            IndexWorkerSourceResolver.ValidatePhysicalRootForIntegration(paths, root);
        }

        excludes = new ProductionExcludeMatcher(handoff.Excludes);
        binding = new SourceEpochProductionBindingProbe(handoff.CreateBindingInput());
        scheduler = new SourceEpochProductionScheduler();
        watcher = new SourceEpochProductionWatcher(
            handoff.SourceRoots,
            excludes,
            scheduler);
        inventory = new SourceEpochProductionInventory(
            sourceRoots,
            excludes,
            observer, () => guard!.Checkpoint("inventory"), startupDiagnostics);
        routes = new SourceEpochProductionRoutes(this);
        aggregatorLimits = new Aggregator.AggregatorLimits(
            handoff.ExecutionProfile.Limits.AggregatorChannelCapacity,
            handoff.ExecutionProfile.Limits.MaximumOpenAttempts,
            new Aggregator.FactBatchLimits(
                handoff.ExecutionProfile.Limits.MaximumFactCountPerBatch,
                handoff.ExecutionProfile.Limits.MaximumFactBytesPerBatch),
            new Aggregator.TargetCatalogBatchLimits(
                handoff.ExecutionProfile.Limits.MaximumTargetCatalogEntriesPerBatch,
                handoff.ExecutionProfile.Limits.MaximumTargetCatalogBytesPerBatch));
        stableCoordinator = new StableReader.MetaFirstCoordinator(
            stableFileReader,
            metaAdapter,
            defaultQuietWindowMilliseconds: 1,
            defaultMaxRetries: 1);
        identityOnlyReader = new StableReader.IdentityOnlyAssetReader(
            stableFileReader,
            metaAdapter);
        guard = new IndexWorkerResourceGuard(
            handoff.ExecutionProfile.Limits,
            workerPaths.CandidateDatabasePath,
            cancellationToken, memoryBudget: handoff.MemoryBudget,
            memoryProbe: memoryProbe, memoryClock: memoryClock, timerFactory: memoryTimerFactory,
            cancellationObserver: resourceCancellationObserver);
        v4Executor = new IndexWorkerDocumentRangeV4Executor(v4SessionGate);
        var pinnedSettings = IndexWorkerV4PinnedSettings.FromHandoff(handoff.AttemptSettings);
        v4Receipts = new IndexWorkerV4ReceiptStore(
            paths,
            new IndexWorkerPaths(paths, handoff.JobId),
            pinnedSettings,
            Path.Combine(
                workerPaths.CandidateRoot,
                handoff.JobId + ".v4-attempts"));
        v4EngineBinaryHash = IndexWorkerProcess.ComputeV4EngineBinaryHash();
        currentRoutes = new Dictionary<string, CurrentRoute>(PathComparer(handoff));
        conflictedMetaPaths = new SortedSet<string>(PathComparer(handoff));
        metaProjectionOverflowPaths = new SortedSet<string>(PathComparer(handoff));
        this.manifestReadObserver = observation =>
        {
            if (observation.ContentKind == "source")
            {
                manifestSourceBytesRead = checked(manifestSourceBytesRead + observation.BytesRead);
            }
            else if (observation.ContentKind == "meta")
            {
                manifestMetaBytesRead = checked(manifestMetaBytesRead + observation.BytesRead);
            }
            startupDiagnostics?.AddSpan("manifest.observed_bytes." + observation.ContentKind,
                0, bytes: observation.BytesRead, count: 0);
            manifestReadObserver?.Invoke(observation);
        };
    }

    ISourceEpochBindingProbe ISourceEpochWorkerSession.BindingProbe => binding;

    ISourceEpochInventory ISourceEpochWorkerSession.Inventory => inventory;

    ISourceEpochWatcherObservation ISourceEpochWorkerSession.Watcher => watcher;

    ISourceEpochRouteExecutor ISourceEpochWorkerSession.Routes => routes;

    ISourceEpochScheduler ISourceEpochWorkerSession.Scheduler => scheduler;

    public SourceEpochWorkerCandidateState CandidateState { get; private set; } =
        SourceEpochWorkerCandidateState.Provisional;

    internal ReconcileManifestSnapshot? Manifest => manifest;

    internal IndexWorkerV4AttemptSummary V4Summary => v4Receipts.Snapshot();

    internal IndexWorkerRuntimeMetricsSnapshot Metrics => metrics.Capture();
    internal WorkerMemorySummary? MemorySummary => guard.MemorySummary;
    internal IndexWorkerContractException? MemoryFailure =>
        guard.TryGetFailure(out var failure) ? failure : null;
    internal void SampleMemoryCheckpoint() => guard.SampleMemoryCheckpoint();

    internal GlobalCapacityTelemetrySnapshot CapacityTelemetry =>
        capacityGovernor.CaptureTelemetry();

    internal Aggregator.AggregatorRunResult? Candidate => candidate;
    internal Aggregator.AggregatorConsumerCollectionPolicy? ConsumerCollectionPolicy => aggregator?.ConsumerCollectionPolicy;

    internal bool IsDisposed => disposed;

    internal bool WatcherDisposed => watcher.IsDisposed;

    internal bool WriterClosed => aggregator == null || writerDisposeCompleted;

    internal bool RuntimeResourcesClosed =>
        WatcherDisposed && WriterClosed && guardDisposeCompleted &&
        v4SessionGateDisposeCompleted;

    internal bool WatcherStarted => watcher.IsStarted;


    internal int CurrentRouteCount => currentRoutes.Count;

    internal long IndexedRecordCount => indexedRecordCount;

    internal long ManifestSourceBytesRead => manifestSourceBytesRead;

    internal long ManifestMetaBytesRead => manifestMetaBytesRead;

    internal MetaCoverageDiagnostics MetaCoverage => CreateMetaCoverageDiagnostics();

    private FullRebuildFailureDetail? routeFailure;
    internal FullRebuildFailureDetail? RouteFailure => routeFailure;

    public ValueTask BuildInitialCandidateAsync(
        SourceEpochInventoryCapture inventoryCapture,
        SourceEpochFrozenBinding frozenBinding,
        CancellationToken cancellationToken)
    {
        if (handoff.CoveragePolicyIdentity !=
                SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity ||
            initialInventoryV2 != null || inventoryCapture == null ||
            frozenBinding.Identity != handoff.BindingIdentity)
        {
            throw new ProjectServiceContractException("source_epoch_initial_inventory_invalid",
                "The v2 candidate requires one matching initial Inventory.");
        }
        initialInventoryV2 = inventoryCapture;
        return BuildInitialCandidateAsync(cancellationToken);
    }

    public async ValueTask<Aggregator.AggregatorRunResult> CompleteCandidateAsync(
        SourceEpochConvergenceProof proof,
        CancellationToken cancellationToken)
    {
        guard.Checkpoint("before_publication");
        cancellationToken.ThrowIfCancellationRequested();
        metrics.MeasureCorrectness(() =>
        {
            if (handoff.CoveragePolicyIdentity ==
                SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity)
            {
                SourceEpochKernel.ValidateInitialInventoryProofForIntegration(
                    handoff.ValidateBindingOnly(), proof);
            }
            else
            {
                SourceEpochKernel.ValidateProofForIntegration(
                    handoff.ValidateBindingOnly(), proof);
            }
        });
        var writer = RequireAggregator();
        var identityCount = indexedRecordCount;
        observer.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.CandidateFinalization));
        await writer.PublishAsync(
            new Aggregator.CandidateCatalogCompleted(
                identityCount,
                TargetCatalogBatchCount: 0,
                TargetCatalogEntryCount: 0,
                SerializedTargetCatalogBytes: 0)
            {
                MetaCoverage = handoff.CoveragePolicyIdentity ==
                    SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity
                        ? new Aggregator.MetaCoverageEvidence(0, Array.Empty<string>(), false)
                        {
                            UseStoredExclusionState = true
                        }
                        : null
            },
            cancellationToken).ConfigureAwait(false);
        candidate = await writer.CompleteAsync().ConfigureAwait(false);
        guard.Checkpoint("before_publication");
        metrics.CompleteCandidateBuild();
        observer.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.AggregatorCompleted));
        CandidateState = SourceEpochWorkerCandidateState.Completed;
        return candidate;
    }

    public void MarkPublicationCommitted()
    {
        if (CandidateState != SourceEpochWorkerCandidateState.Completed)
        {
            throw new InvalidOperationException(
                "A production Fast candidate cannot publish before completion.");
        }

        publicationCommitted = true;
    }

    public void AbortCandidate()
    {
        if (!publicationCommitted)
        {
            CandidateState = SourceEpochWorkerCandidateState.Aborted;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        Exception? failure = null;
        try
        {
            watcher.Dispose();
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        if (aggregator != null)
        {
            try
            {
                observer.Observe(new SourceEpochProductionObservation(
                    SourceEpochProductionPhases.CandidateDispose));
                await aggregator.DisposeAsync().ConfigureAwait(false);
                writerDisposeCompleted = true;
                observer.Observe(new SourceEpochProductionObservation(
                    SourceEpochProductionPhases.CandidateDisposeCompleted));
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }

        try
        {
            guard.Dispose();
            guardDisposeCompleted = true;
        }
        catch (Exception exception)
        {
            failure ??= exception;
        }

        try
        {
            v4SessionGate.Dispose();
            v4SessionGateDisposeCompleted = true;
        }
        catch (Exception exception)
        {
            failure ??= exception;
        }

        try
        {
            observer.Observe(new SourceEpochProductionObservation(
                SourceEpochProductionPhases.SessionDisposed));
        }
        catch (Exception exception)
        {
            failure ??= exception;
        }

        if (failure != null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    private Aggregator.AggregatorStoragePolicy FreshCandidateStoragePolicy()
    {
        if (handoff.CoveragePolicyIdentity is not
            (SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity or
             SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity))
            return Aggregator.AggregatorStoragePolicy.DurableDefault;
#if RESDB_PROVIDER_VALIDATION_HARNESS
        if (Aggregator.CandidateWriteCostHarnessControl.StorageOverride.Value is { } selected)
            return selected;
#endif
        return Aggregator.AggregatorStoragePolicy.FreshFullCandidateFast;
    }

    private async ValueTask BuildInitialCandidateAsync(
        CancellationToken cancellationToken)
    {
        guard.Checkpoint("before_source_read");
        cancellationToken = guard.CancellationToken;
        metrics.BeginCandidateBuild();
        if (aggregator != null)
        {
            throw new InvalidOperationException(
                "The production Fast candidate was initialized more than once.");
        }
        if (handoff.CoveragePolicyIdentity ==
                SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity &&
            initialInventoryV2 == null)
        {
            throw new ProjectServiceContractException("source_epoch_initial_inventory_missing",
                "The v2 candidate has no captured initial Inventory.");
        }

        if (handoff.CoveragePolicyIdentity == SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity)
            InitializeAggregator();
        startupDiagnostics?.RecordMilestone("manifest_scan_started");
        observer.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.ManifestScan));
        var records = initialInventoryV2 == null
            ? ProductionManifestScanner.Enumerate(
                sourceRoots,
                excludes,
                cancellationToken,
                readObserver: manifestReadObserver,
                excludeMissingAndConflictedMeta: handoff.CoveragePolicyIdentity ==
                    SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity,
                policyExclusionObserver: ObservePolicyExclusion)
            : ProductionManifestScanner.EnumerateFromInventory(
                initialInventoryV2.Entries,
                sourceRoots,
                excludes,
                cancellationToken,
                manifestReadObserver,
                ObserveConflictedMeta,
                ObservePolicyExclusion,
                startupDiagnostics,
                ProductionManifestScanner.PreparationWidth(handoff.ExecutionProfile.Limits));
        using (var measured = startupDiagnostics?.Measure("manifest.publish_inclusive"))
        {
        manifest = ReconcileManifestStore.Publish(
            paths,
            workerPaths.ManifestRoot,
            new ManifestScopeDescriptor(
                handoff.ScopeSha256,
                sourceRoots.Select(value => value.Scope).ToArray()),
            startupDiagnostics == null ? records : ObserveManifestRecords(records),
            IndexWorkerProcess.ManifestOptions,
            metrics.ManifestPreparation);
        measured?.Complete();
        }
        observer.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.ManifestReady,
            TotalRecords: manifest.Descriptor.RecordCount));
        startupDiagnostics?.RecordMilestone("manifest_ready");
        resolver = new IndexWorkerSourceResolver(paths, manifest, handoff.SourceRoots);
        routeRequest = CreateRouteRequest(manifest);
        // This in-process route view is not another launch request or budget producer.
        routeRequest.Validate(paths, routeOnly: true);
        v4Receipts.PrepareForRun();
        if (aggregator == null) InitializeAggregator();
        if (handoff.CoveragePolicyIdentity == SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity)
        {
            await OrdinaryRouteScheduling.RunAsync<ManifestRecord, IndexWorkerProductionRouteResult?>(
                ReconcileManifestStore.ReadRecords(manifest, IndexWorkerProcess.ManifestOptions),
                OrdinaryRouteScheduling.Width(handoff.ExecutionProfile.Limits),
                record => ClassifySchedulingLane(record),
                async (record, token) =>
                {
                    RequireCompleteSourcePair(record);
                    return record.State == ManifestRecordState.Indexed
                        ? await ExecuteRouteAsync(record, false, token).ConfigureAwait(false) : null;
                },
                (record, route) =>
                {
                    if (route != null)
                    {
                        currentRoutes[record.LogicalPath] = new CurrentRoute(record.ResourceClass, route.Owner);
                        indexedRecordCount++;
                    }
                    var processed = metrics.RecordProcessed();
                    startupDiagnostics?.CommitTraversalProgress(processed, manifest.Descriptor.RecordCount, route?.DiagnosticWork);
                    observer.Observe(new SourceEpochProductionObservation(SourceEpochProductionPhases.Progress,
                        ProcessedRecords: processed, TotalRecords: manifest.Descriptor.RecordCount));
                }, cancellationToken).ConfigureAwait(false);
            return;
        }
        // ReconcileManifestStore has already validated and canonically sorted
        // the snapshot. Stream that bounded representation instead of retaining
        // the full scan result in memory during candidate construction.
        foreach (var record in ReconcileManifestStore.ReadRecords(
                     manifest,
                     IndexWorkerProcess.ManifestOptions))
        {
            RequireCompleteSourcePair(record);
            IndexWorkerProductionRouteResult? completedRoute = null;
            if (record.State == ManifestRecordState.Indexed)
            {
                var route = await ExecuteRouteAsync(
                    record,
                    replaceExisting: false,
                    cancellationToken).ConfigureAwait(false);
                currentRoutes[record.LogicalPath] = new CurrentRoute(
                    record.ResourceClass,
                    route.Owner);
                indexedRecordCount++;
                completedRoute = route;
            }

            var processedRecords = metrics.RecordProcessed();
            startupDiagnostics?.CommitTraversalProgress(processedRecords, manifest.Descriptor.RecordCount, completedRoute?.DiagnosticWork);
            observer.Observe(new SourceEpochProductionObservation(
                SourceEpochProductionPhases.Progress,
                ProcessedRecords: processedRecords,
                TotalRecords: manifest.Descriptor.RecordCount));
        }
    }

    private IEnumerable<ManifestRecord> ObserveManifestRecords(IEnumerable<ManifestRecord> records)
    {
        foreach (var record in records)
        {
            startupDiagnostics?.AddSpan("manifest.classification." + record.ResourceClass + "." + record.State, 0);
            yield return record;
        }
    }

    private void InitializeAggregator()
    {
        aggregator = new Aggregator.SingleWriterFactAggregator(
            workerPaths.CandidateDatabasePath,
            aggregatorLimits,
            cancellationToken: guard.CancellationToken,
            coverageSchema: handoff.CoveragePolicyIdentity switch
            {
                SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity =>
                    Aggregator.AggregatorDatabase.MetaCoverageSchema,
                SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity =>
                    Aggregator.AggregatorDatabase.ScopedCoverageSchema,
                _ => Aggregator.AggregatorDatabase.CoverageSchema
            },
            storagePolicy: FreshCandidateStoragePolicy(),
            consumerCollectionPolicy: handoff.CoveragePolicyIdentity is
                (SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity or
                 SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity)
                ? Aggregator.AggregatorConsumerCollectionPolicy.FreshFullRebuild
                : Aggregator.AggregatorConsumerCollectionPolicy.ImmediateDrain,
            candidateValidationObserver: completed => observer.Observe(
                new SourceEpochProductionObservation(completed
                    ? SourceEpochProductionPhases.CandidateValidationCompleted
                    : SourceEpochProductionPhases.CandidateValidation)));
        metrics.AttachAggregator(aggregator);
        observer.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.AggregatorStarted));
    }

    private SourceEpochRouteSelection ResolveOwner(
        string logicalPath,
        string? knownClassificationKey)
    {
        if (currentRoutes.TryGetValue(logicalPath, out var existingRoute) &&
            (knownClassificationKey == null ||
             string.Equals(
                 existingRoute.ResourceClass,
                 knownClassificationKey,
                 StringComparison.Ordinal)))
        {
            return new SourceEpochRouteSelection(
                knownClassificationKey ?? existingRoute.ResourceClass,
                existingRoute.Owner,
                SourceEpochWorkerFastHandoff.ExpectedClassificationPolicyIdentity);
        }

        var record = ProductionManifestScanner.ObservePath(
            sourceRoots,
            excludes,
            logicalPath,
            guard.CancellationToken,
            readObserver: manifestReadObserver,
            excludeMissingAndConflictedMeta: handoff.CoveragePolicyIdentity ==
                SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity,
            conflictedMetaObserver: ObserveConflictedMeta,
            policyExclusionObserver: ObservePolicyExclusion);
        var classification = record?.ResourceClass ?? knownClassificationKey ??
            throw new ProjectServiceContractException(
                "source_epoch_route_unowned",
                "A dirty path has no frozen production route owner.");
        var owner = PredictOwner(record, classification);
        return new SourceEpochRouteSelection(
            classification,
            owner,
            SourceEpochWorkerFastHandoff.ExpectedClassificationPolicyIdentity);
    }

    private async ValueTask DispatchAsync(
        SourceEpochRouteDispatch dispatch,
        CancellationToken cancellationToken)
    {
        if (handoff.CoveragePolicyIdentity == SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity)
            await RequireAggregator().PublishAsync(new Aggregator.MetaPolicyExclusionChanged(
                dispatch.LogicalPath, null), cancellationToken).ConfigureAwait(false);
        var record = ProductionManifestScanner.ObservePath(
            sourceRoots,
            excludes,
            dispatch.LogicalPath,
            cancellationToken,
            readObserver: manifestReadObserver,
            excludeMissingAndConflictedMeta: handoff.CoveragePolicyIdentity ==
                SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity,
            conflictedMetaObserver: ObserveConflictedMeta,
            policyExclusionObserver: ObservePolicyExclusion);
        if (record != null)
        {
            RequireCompleteSourcePair(record);
        }
        if (record == null || record.State != ManifestRecordState.Indexed)
        {
            await RequireAggregator().PublishAsync(
                new Aggregator.AssetContributionRemoved(dispatch.LogicalPath),
                cancellationToken).ConfigureAwait(false);
            if (currentRoutes.Remove(dispatch.LogicalPath))
            {
                indexedRecordCount--;
            }
            return;
        }

        var route = await ExecuteRouteAsync(
            record,
            replaceExisting: true,
            cancellationToken).ConfigureAwait(false);
        if (!string.Equals(route.Owner, dispatch.Owner, StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "source_epoch_route_owner_drift",
                "A dirty path changed route owner during production execution.");
        }

        if (!currentRoutes.ContainsKey(record.LogicalPath))
        {
            indexedRecordCount++;
        }

        currentRoutes[record.LogicalPath] = new CurrentRoute(
            record.ResourceClass,
            route.Owner);
    }

    private void RequireCompleteSourcePair(ManifestRecord record)
    {
        if (handoff.CoveragePolicyIdentity ==
                SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity &&
            record.State == ManifestRecordState.MissingMeta)
        {
            throw new ProjectServiceContractException(
                "source_epoch_required_meta_missing",
                "An in-scope source has no required meta identity.");
        }
    }

    private void RecordStartupRouteMilestone(string name)
    {
        // Snapshot only at the first bounded milestones, never on every route.
        try
        {
            var snapshot = metrics.Capture();
            startupDiagnostics?.RecordMilestone(name, capacityGovernor.CaptureTelemetry(),
                snapshot.Aggregator.BackpressureWaitMicroseconds, snapshot.Aggregator.BackpressureWaitCount);
        }
        catch { } // A diagnostic snapshot cannot fail an otherwise successful route.
    }

    private async ValueTask<IndexWorkerProductionRouteResult> ExecuteRouteAsync(
        ManifestRecord record,
        bool replaceExisting,
        CancellationToken cancellationToken)
    {
        var ownerHint = PredictOwner(record, record.ResourceClass);
        var diagnosticWork = startupDiagnostics?.BeginTraversalRoute(record, ownerHint);
        var priorWork = metrics.DiagnosticRouteWork?.Value;
        if (metrics.DiagnosticRouteWork != null) metrics.DiagnosticRouteWork.Value = diagnosticWork;
        var diagnosticCompleted = false;
        try
        {
        if (startupDiagnostics != null && Interlocked.Exchange(ref firstRouteDispatchRecorded, 1) == 0)
            RecordStartupRouteMilestone("first_route_dispatch");
        observer.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.RouteStarting,
            record.LogicalPath,
            ownerHint));
        guard.Checkpoint("route_start");
        var acquisition = await capacityGovernor.AcquireAsync(
            GlobalCapacityRequest.ForRouteOwner(ownerHint),
            cancellationToken).ConfigureAwait(false);
        if (!acquisition.IsGranted)
        {
            if (acquisition.Outcome == GlobalCapacityAcquireOutcome.Cancelled &&
                cancellationToken.IsCancellationRequested)
            {
                throw new OperationCanceledException(cancellationToken);
            }

            throw new ProjectServiceContractException(
                acquisition.Reason,
                "The production route could not obtain its bounded global capacity.");
        }

        using var lease = acquisition.Lease ?? throw new ProjectServiceContractException(
            "capacity_lease_missing",
            "A granted global capacity reservation did not carry its owned lease.");
        // Reader/preparation state belongs to a route. Shared guard, metrics and
        // receipt store already synchronize their process-wide observations.
        var routeReader = handoff.CoveragePolicyIdentity == SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity &&
            ownerHint == IndexWorkerProductionRouteOwners.OrdinaryYaml ? new StableReader.StableFileReader() : stableFileReader;
        var routeMeta = ReferenceEquals(routeReader, stableFileReader) ? metaAdapter : new StableReader.MetaYamlAdapter();
        var routeCoordinator = ReferenceEquals(routeReader, stableFileReader) ? stableCoordinator :
            new StableReader.MetaFirstCoordinator(routeReader, routeMeta, defaultQuietWindowMilliseconds: 1, defaultMaxRetries: 1);
        var routeIdentityReader = ReferenceEquals(routeReader, stableFileReader) ? identityOnlyReader :
            new StableReader.IdentityOnlyAssetReader(routeReader, routeMeta);
        var route = await IndexWorkerProcess.ExecuteProductionRouteAsync(
                paths,
                RequireRouteRequest(),
                RequireResolver(),
                RequireAggregator(),
                aggregatorLimits,
                routeReader,
                routeMeta,
                routeCoordinator,
                routeIdentityReader,
                guard,
                v4Executor,
                v4Receipts,
                v4EngineBinaryHash,
                metrics,
                record,
                replaceExisting,
                cancellationToken,
                handoff.DeferLargeYaml).ConfigureAwait(false) ??
            throw new ProjectServiceContractException(
                "source_epoch_route_record_invalid",
                "A production route was invoked for a non-indexed record.");
        observer.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.RouteCompleted,
            record.LogicalPath,
            route.Owner));
        if (startupDiagnostics != null && Interlocked.Exchange(ref firstRouteCompletionRecorded, 1) == 0)
            RecordStartupRouteMilestone("first_route_completed");
        if (startupDiagnostics != null && route.Owner == IndexWorkerProductionRouteOwners.OrdinaryYaml &&
            Interlocked.Exchange(ref firstOrdinaryCompletionRecorded, 1) == 0)
            RecordStartupRouteMilestone("first_ordinary_provider_route_completed");
        if (diagnosticWork != null)
        {
            diagnosticWork.Owner = route.Owner;
            diagnosticWork.FactsPartial |= route.Owner == IndexWorkerProductionRouteOwners.LargeYamlV4;
            diagnosticWork.ElapsedTicks = System.Diagnostics.Stopwatch.GetTimestamp() - diagnosticWork.Started;
        }
        diagnosticCompleted = true;
        return diagnosticWork == null ? route : route with { DiagnosticWork = diagnosticWork };
        }
        catch (Exception exception)
        {
            if (exception is OperationCanceledException && guard.TryGetFailure(out var resourceFailure))
            {
                FullRebuildFailureDiagnostics.Attach(resourceFailure,
                    FastFullRebuildStageNames.ParsingProvider, ownerHint, record.LogicalPath);
                Interlocked.CompareExchange(ref routeFailure,
                    FullRebuildFailureDiagnostics.Capture(resourceFailure, resourceFailure.Code,
                        FastFullRebuildStageNames.ParsingProvider), null);
                throw resourceFailure;
            }
            // If the concrete parser attached a more specific owner, preserve it.
            FullRebuildFailureDiagnostics.Attach(exception,
                FastFullRebuildStageNames.ParsingProvider, ownerHint, record.LogicalPath);
            Interlocked.CompareExchange(ref routeFailure,
                FullRebuildFailureDiagnostics.Capture(exception,
                    FullRebuildFailureDiagnostics.CodeFor(exception),
                    FastFullRebuildStageNames.ParsingProvider), null);
            throw;
        }
        finally
        {
            startupDiagnostics?.FinishTraversalRoute(diagnosticWork, diagnosticCompleted);
            if (metrics.DiagnosticRouteWork != null) metrics.DiagnosticRouteWork.Value = priorWork;
        }
    }

    private string PredictOwner(ManifestRecord? record, string classification)
    {
        return IndexWorkerProductionRoutePolicy.PredictOwner(record, classification,
            handoff.AttemptSettings, handoff.DeferLargeYaml);
    }

    private OrdinaryRouteScheduling.Lane ClassifySchedulingLane(ManifestRecord record)
    {
        if (record.State != ManifestRecordState.Indexed)
            return OrdinaryRouteScheduling.Lane.Boundary;

        return PredictOwner(record, record.ResourceClass) switch
        {
            IndexWorkerProductionRouteOwners.OrdinaryYaml => OrdinaryRouteScheduling.Lane.Ordinary,
            IndexWorkerProductionRouteOwners.IdentityOnly => OrdinaryRouteScheduling.Lane.IdentityOnly,
            _ => OrdinaryRouteScheduling.Lane.Boundary
        };
    }

    private IndexWorkerRequest CreateRouteRequest(ReconcileManifestSnapshot snapshot)
    {
        var plan = new ManifestReconcilePlan(
            ManifestReconcileMode.Full,
            new[] { ManifestReconcileReason.ManualFull },
            Array.Empty<string>(),
            Array.Empty<string>(),
            Array.Empty<string>());
        return new IndexWorkerRequest(
            IndexWorkerRequest.ExpectedSchema,
            handoff.JobId,
            handoff.Generation,
            snapshot.DescriptorPath,
            plan,
            new IndexWorkerManifestReceipt(
                IndexWorkerManifestReceipt.ExpectedSchema,
                ManifestInvariant.ComputeScopeHash(snapshot.Descriptor.Scope),
                ManifestReconcilePlanner.ComputePlanHash(plan),
                IndexWorkerProtocol.ComputeSha256(snapshot.DescriptorPath),
                snapshot.Descriptor.RecordCount,
                snapshot.Descriptor.IndexedRecordCount,
                Complete: true,
                Failure: null),
            handoff.SourceRoots,
            handoff.AttemptSettings,
            handoff.ExecutionProfile,
            handoff.RequireCompleteCandidate)
        {
            WorkerLaunchId = handoff.WorkerLaunchId
        };
    }

    private IndexWorkerSourceResolver RequireResolver()
    {
        return resolver ?? throw new InvalidOperationException(
            "The production Fast Manifest has not initialized its source resolver.");
    }

    private IndexWorkerRequest RequireRouteRequest()
    {
        return routeRequest ?? throw new InvalidOperationException(
            "The production Fast Manifest has not initialized its route request.");
    }

    private Aggregator.SingleWriterFactAggregator RequireAggregator()
    {
        return aggregator ?? throw new InvalidOperationException(
            "The production Fast candidate Aggregator is not initialized.");
    }

    private static StringComparer PathComparer(SourceEpochWorkerFastHandoff value)
    {
        return value.PathComparison == SourceEpochPathComparison.Ordinal
            ? StringComparer.Ordinal
            : StringComparer.OrdinalIgnoreCase;
    }

    private void ObserveConflictedMeta(string logicalPath) =>
        ObservePolicyExclusion(SourceEpochWorkerFastHandoff.ConflictedMetaReason, logicalPath);

    private void ObservePolicyExclusion(string reason, string logicalPath)
    {
        var normalized = ManifestInvariant.NormalizeResourcePath(logicalPath);
        var sample = reason switch
        {
            SourceEpochWorkerFastHandoff.ConflictedMetaReason => conflictedMetaPaths,
            "meta_projection_overflow" => metaProjectionOverflowPaths,
            _ => throw new ProjectServiceContractException("meta_coverage_reason_invalid",
                "An unknown Manifest policy exclusion was reported.")
        };
        if (reason == SourceEpochWorkerFastHandoff.ConflictedMetaReason) conflictedMetaCount++;
        else metaProjectionOverflowCount++;
        sample.Add(normalized);
        if (sample.Count > MetaCoverageDiagnostics.MaximumPaths) sample.Remove(sample.Max!);
        RequireAggregator().PublishAsync(new Aggregator.MetaPolicyExclusionChanged(normalized, reason),
            guard.CancellationToken).AsTask().GetAwaiter().GetResult();
    }

    private MetaCoverageDiagnostics CreateMetaCoverageDiagnostics()
    {
        if (handoff.CoveragePolicyIdentity != SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity)
            return MetaCoverageDiagnostics.None;
        var database = candidate?.Database;
        return database != null
            ? new MetaCoverageDiagnostics(database.ConflictedMetaSkippedCount,
                database.ConflictedMetaPaths, database.ConflictedMetaPathsTruncated,
                database.MetaProjectionOverflowSkippedCount, database.MetaProjectionOverflowPaths,
                database.MetaProjectionOverflowPathsTruncated).Validate()
            : new MetaCoverageDiagnostics(conflictedMetaCount, conflictedMetaPaths.ToArray(),
                conflictedMetaCount > conflictedMetaPaths.Count,
                metaProjectionOverflowCount, metaProjectionOverflowPaths.ToArray(),
                metaProjectionOverflowCount > metaProjectionOverflowPaths.Count).Validate();
    }

    private readonly record struct CurrentRoute(string ResourceClass, string Owner);

    private sealed class SourceEpochProductionRoutes : ISourceEpochRouteExecutor
    {
        private readonly SourceEpochProductionWorkerSession owner;

        public SourceEpochProductionRoutes(SourceEpochProductionWorkerSession owner)
        {
            this.owner = owner;
        }

        public ValueTask BuildInitialCandidateAsync(
            SourceEpochFrozenBinding binding,
            CancellationToken cancellationToken)
        {
            if (!string.Equals(
                    owner.handoff.ValidateBindingOnly().Identity,
                    binding.Identity,
                    StringComparison.Ordinal))
            {
                throw new ProjectServiceContractException(
                    "source_epoch_binding_drift",
                    "The production route binding changed before its initial build.");
            }
            return owner.BuildInitialCandidateAsync(cancellationToken);
        }

        public SourceEpochRouteSelection ResolveOwner(
            string logicalPath,
            string? knownClassificationKey)
        {
            return owner.ResolveOwner(logicalPath, knownClassificationKey);
        }

        public ValueTask DispatchAsync(
            SourceEpochRouteDispatch dispatch,
            CancellationToken cancellationToken)
        {
            return owner.DispatchAsync(dispatch, cancellationToken);
        }
    }
}

internal sealed class SourceEpochProductionBindingProbe : ISourceEpochBindingProbe
{
    private readonly SourceEpochBindingInput binding;

    public SourceEpochProductionBindingProbe(SourceEpochBindingInput binding)
    {
        this.binding = binding ?? throw new ArgumentNullException(nameof(binding));
    }

    public SourceEpochBindingInput Capture() => binding;
}

internal sealed class SourceEpochProductionInventory : ISourceEpochInventory
{
    private readonly IReadOnlyList<ProductionSourceRoot> roots;
    private readonly ProductionExcludeMatcher excludes;
    private readonly ISourceEpochProductionObserver observer;
    private readonly Action? checkpoint;
    private readonly StartupPrefixDiagnostics? diagnostics;

    public SourceEpochProductionInventory(
        IReadOnlyList<ProductionSourceRoot> roots,
        ProductionExcludeMatcher excludes,
        ISourceEpochProductionObserver observer, Action? checkpoint = null,
        StartupPrefixDiagnostics? diagnostics = null)
    {
        this.roots = roots;
        this.excludes = excludes;
        this.observer = observer;
        this.checkpoint = checkpoint;
        this.diagnostics = diagnostics;
    }

    public ValueTask<SourceEpochInventoryCapture> CaptureAsync(
        SourceEpochFrozenBinding binding,
        CancellationToken cancellationToken)
    {
        using var captureMeasure = diagnostics?.Measure("inventory.capture");
        _ = binding;
        checkpoint?.Invoke();
        observer.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.InventoryCapture));
        var entries = new List<SourceEpochInventoryEntry>();
        foreach (var root in roots)
        {
            IReadOnlyList<ObservedResourcePath> resources;
            using (var measured = diagnostics?.Measure("inventory.enumerate"))
            {
                resources = EnumerateResourcePaths(root, cancellationToken);
                measured?.Complete();
            }
            IEnumerable<ObservedResourcePath> sorted = resources.OrderBy(value => value.LogicalPath, StringComparer.Ordinal);
            if (diagnostics != null)
            {
                using var measured = diagnostics.Measure("inventory.sort");
                sorted = sorted.ToArray();
                measured?.Complete();
            }
            foreach (var resource in sorted)
            {
                cancellationToken.ThrowIfCancellationRequested();
                checkpoint?.Invoke();
                var metaPath = resource.PhysicalPath + ".meta";
                bool sourcePresent, metaPresent;
                using (var measured = diagnostics?.Measure("inventory.presence", cpu: false))
                {
                    sourcePresent = File.Exists(resource.PhysicalPath);
                    metaPresent = File.Exists(metaPath);
                    measured?.Complete();
                }
                if (!sourcePresent && !metaPresent)
                {
                    continue;
                }

                using (var measured = diagnostics?.Measure("inventory.identity_capture", cpu: false))
                {
                    entries.Add(new SourceEpochInventoryEntry(
                    resource.LogicalPath,
                    StableReader.StableResourceClassPolicy.Classify(resource.PhysicalPath),
                    sourcePresent,
                    sourcePresent
                        ? StableReader.WindowsFileIdentity.CapturePath(resource.PhysicalPath)
                        : null,
                    metaPresent,
                    metaPresent ? StableReader.WindowsFileIdentity.CapturePath(metaPath) : null));
                    measured?.Complete();
                }
                if (diagnostics != null)
                {
                    var entry = entries[^1];
                    diagnostics.AddSpan("inventory.source_signature_bytes", 0, bytes: entry.SourceIdentity?.Length ?? 0, count: 0);
                    diagnostics.AddSpan("inventory.meta_signature_bytes", 0, bytes: entry.MetaIdentity?.Length ?? 0, count: 0);
                }
            }
        }

        captureMeasure?.Complete();
        diagnostics?.RecordMilestone("inventory_captured");
        return ValueTask.FromResult(new SourceEpochInventoryCapture(
            entries,
            SourceContentBytesRead: 0,
            MetaContentBytesRead: 0));
    }

    private IReadOnlyList<ObservedResourcePath> EnumerateResourcePaths(
        ProductionSourceRoot root,
        CancellationToken cancellationToken)
    {
        var resources = new Dictionary<string, ObservedResourcePath>(
            StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<string>();
        pending.Push(root.Binding.PhysicalRoot);
        while (pending.Count != 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var directory = pending.Pop();
            foreach (var path in Directory.EnumerateFileSystemEntries(directory))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var attributes = File.GetAttributes(path);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    throw new ProjectServiceContractException(
                        "source_reparse_boundary",
                        "Source Epoch Inventory encountered a reparse point.");
                }

                if ((attributes & FileAttributes.Directory) != 0)
                {
                    var relativePath = Path.GetRelativePath(
                            root.Binding.PhysicalRoot,
                            path)
                        .Replace('\\', '/');
                    var logicalPath = ManifestInvariant.NormalizeResourcePath(
                        root.Scope.LogicalRoot + "/" + relativePath);
                    if (!excludes.IsExcluded(logicalPath))
                    {
                        pending.Push(path);
                    }
                    continue;
                }

                var isMeta = path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase);
                var sourcePath = isMeta ? path[..^5] : path;
                if (isMeta && Directory.Exists(sourcePath))
                {
                    continue;
                }

                var relative = Path.GetRelativePath(
                        root.Binding.PhysicalRoot,
                        sourcePath)
                    .Replace('\\', '/');
                var logical = ManifestInvariant.NormalizeResourcePath(
                    root.Scope.LogicalRoot + "/" + relative);
                if (!excludes.IsExcluded(logical))
                {
                    resources[logical] = new ObservedResourcePath(logical, sourcePath);
                }
            }
        }

        return resources.Values.ToArray();
    }

    private sealed record ObservedResourcePath(string LogicalPath, string PhysicalPath);
}

internal sealed class SourceEpochProductionScheduler : ISourceEpochScheduler
{
    private readonly long origin = Stopwatch.GetTimestamp();

    public long NowTicks => checked(
        (Stopwatch.GetTimestamp() - origin) * TimeSpan.TicksPerSecond /
        Stopwatch.Frequency);

    public async ValueTask WaitUntilAsync(
        long dueTicks,
        CancellationToken cancellationToken)
    {
        var remaining = dueTicks - NowTicks;
        if (remaining <= 0)
        {
            return;
        }

        await Task.Delay(TimeSpan.FromTicks(remaining), cancellationToken)
            .ConfigureAwait(false);
    }
}

internal sealed class SourceEpochProductionWatcher :
    ISourceEpochWatcherObservation,
    IDisposable
{
    private readonly object sync = new();
    private readonly IReadOnlyList<IndexWorkerSourceRoot> roots;
    private readonly ProductionExcludeMatcher excludes;
    private readonly ISourceEpochScheduler scheduler;
    private readonly List<FileSystemWatcher> watchers = new();
    private readonly List<SourceEpochWatcherEvent> events = new();
    private SourceEpochWatcherFault fault;
    private bool started;
    private bool sealedWatcher;
    private bool disposed;

    internal bool IsDisposed
    {
        get
        {
            lock (sync)
            {
                return disposed;
            }
        }
    }

    internal bool IsStarted
    {
        get
        {
            lock (sync)
            {
                return started;
            }
        }
    }

    public SourceEpochProductionWatcher(
        IReadOnlyList<IndexWorkerSourceRoot> roots,
        ProductionExcludeMatcher excludes,
        ISourceEpochScheduler scheduler)
    {
        this.roots = roots;
        this.excludes = excludes;
        this.scheduler = scheduler;
    }

    public void Start()
    {
        lock (sync)
        {
            if (disposed || started)
            {
                throw new InvalidOperationException(
                    "The production Source Epoch Watcher cannot be restarted.");
            }

            foreach (var root in roots)
            {
                var watcher = new FileSystemWatcher(root.PhysicalRoot)
                {
                    IncludeSubdirectories = true,
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName |
                        NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime,
                    EnableRaisingEvents = false
                };
                watcher.Created += (_, value) => Record(
                    root,
                    SourceEpochWatcherEventKind.Created,
                    value.FullPath);
                watcher.Changed += (_, value) => Record(
                    root,
                    SourceEpochWatcherEventKind.Changed,
                    value.FullPath);
                watcher.Deleted += (_, value) => Record(
                    root,
                    SourceEpochWatcherEventKind.Deleted,
                    value.FullPath);
                watcher.Renamed += (_, value) => Record(
                    root,
                    SourceEpochWatcherEventKind.Renamed,
                    value.FullPath,
                    value.OldFullPath);
                watcher.Error += (_, value) => RecordFault(
                    value.GetException() is InternalBufferOverflowException
                        ? SourceEpochWatcherFault.Overflow
                        : SourceEpochWatcherFault.Error);
                watchers.Add(watcher);
            }

            foreach (var watcher in watchers)
            {
                watcher.EnableRaisingEvents = true;
            }

            started = true;
        }
    }

    public SourceEpochWatcherRead ReadSince(long afterSequence)
    {
        lock (sync)
        {
            return CreateRead(afterSequence);
        }
    }

    public SourceEpochWatcherSeal TrySeal(long expectedHighWatermark)
    {
        lock (sync)
        {
            if (!started || disposed)
            {
                return new SourceEpochWatcherSeal(false, CreateRead(expectedHighWatermark));
            }

            foreach (var watcher in watchers)
            {
                watcher.EnableRaisingEvents = false;
            }

            var read = CreateRead(expectedHighWatermark);
            sealedWatcher = fault == SourceEpochWatcherFault.None &&
                read.HighWatermark == expectedHighWatermark;
            return new SourceEpochWatcherSeal(sealedWatcher, read);
        }
    }

    public void Dispose()
    {
        lock (sync)
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            foreach (var watcher in watchers)
            {
                watcher.Dispose();
            }
            watchers.Clear();
        }
    }

    private void Record(
        IndexWorkerSourceRoot root,
        SourceEpochWatcherEventKind kind,
        string physicalPath,
        string? previousPhysicalPath = null)
    {
        lock (sync)
        {
            if (disposed || sealedWatcher)
            {
                return;
            }

            try
            {
                var logical = ToLogicalResourcePath(root, physicalPath);
                var previous = previousPhysicalPath == null
                    ? null
                    : ToLogicalResourcePath(root, previousPhysicalPath);
                if (logical == null || excludes.IsExcluded(logical) ||
                    previous != null && excludes.IsExcluded(previous))
                {
                    return;
                }

                events.Add(new SourceEpochWatcherEvent(
                    events.Count + 1L,
                    scheduler.NowTicks,
                    kind,
                    logical,
                    previous));
            }
            catch
            {
                fault = SourceEpochWatcherFault.Error;
            }
        }
    }

    private void RecordFault(SourceEpochWatcherFault value)
    {
        lock (sync)
        {
            fault = value;
        }
    }

    private SourceEpochWatcherRead CreateRead(long afterSequence)
    {
        var selected = events.Where(value => value.Sequence > afterSequence).ToArray();
        return new SourceEpochWatcherRead(
            events.Count,
            events.Count,
            selected.Length == 0 ? null : selected[^1].ObservedTicks,
            fault,
            selected);
    }

    private static string? ToLogicalResourcePath(
        IndexWorkerSourceRoot root,
        string physicalPath)
    {
        if (Directory.Exists(physicalPath))
        {
            return null;
        }

        var relative = Path.GetRelativePath(root.PhysicalRoot, physicalPath)
            .Replace('\\', '/');
        if (relative.StartsWith("../", StringComparison.Ordinal) || relative == "..")
        {
            throw new InvalidOperationException("Watcher path escaped its source root.");
        }

        if (relative.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
        {
            relative = relative[..^5];
        }

        return ManifestInvariant.NormalizeResourcePath(root.LogicalRoot + "/" + relative);
    }
}
