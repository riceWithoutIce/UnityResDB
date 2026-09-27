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
    private readonly object sync = new();
    private GlobalCapacityGovernor? capacityGovernor;
    private int createCount;
    private SourceEpochProductionWorkerSession? lastSession;

    public SourceEpochProductionWorkerSessionFactory(
        ISourceEpochProductionObserver? observer = null,
        GlobalCapacityGovernor? capacityGovernor = null)
    {
        this.observer = observer ?? NullSourceEpochProductionObserver.Instance;
        this.capacityGovernor = capacityGovernor;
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
                    handoff.ExecutionProfile.Limits);
            }
            else if (!capacityGovernor.Limits.Equals(
                    GlobalCapacityLimits.From(handoff.ExecutionProfile.Limits)))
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
                cancellationToken);
            lastSession = session;
            return ValueTask.FromResult<ISourceEpochWorkerSession>(session);
        }
    }
}

internal sealed class SourceEpochProductionWorkerSession : ISourceEpochWorkerSession
{
    private readonly ProjectServicePaths paths;
    private readonly SourceEpochWorkerPaths workerPaths;
    private readonly SourceEpochWorkerFastHandoff handoff;
    private readonly ISourceEpochProductionObserver observer;
    private readonly GlobalCapacityGovernor capacityGovernor;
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
    private readonly IndexWorkerRuntimeMetrics metrics = new();
    private readonly SemaphoreSlim v4SessionGate = new(1, 1);
    private readonly IndexWorkerResourceGuard guard;
    private readonly IndexWorkerDocumentRangeV4Executor v4Executor;
    private readonly IndexWorkerV4ReceiptStore v4Receipts;
    private readonly string v4EngineBinaryHash;
    // Keep only the compact route facts needed by watcher reconciliation. The
    // complete ManifestRecord payload remains in the bounded on-disk snapshot.
    private readonly Dictionary<string, CurrentRoute> currentRoutes;
    private long indexedRecordCount;
    private Aggregator.SingleWriterFactAggregator? aggregator;
    private ReconcileManifestSnapshot? manifest;
    private IndexWorkerSourceResolver? resolver;
    private IndexWorkerRequest? routeRequest;
    private Aggregator.AggregatorRunResult? candidate;
    private bool publicationCommitted;
    private bool disposed;
    private bool writerDisposeCompleted;
    private bool guardDisposeCompleted;
    private bool v4SessionGateDisposeCompleted;

    public SourceEpochProductionWorkerSession(
        ProjectServicePaths paths,
        SourceEpochWorkerPaths workerPaths,
        SourceEpochWorkerFastHandoff handoff,
        ISourceEpochProductionObserver observer,
        GlobalCapacityGovernor capacityGovernor,
        CancellationToken cancellationToken)
    {
        this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
        this.workerPaths = workerPaths ?? throw new ArgumentNullException(nameof(workerPaths));
        this.handoff = handoff ?? throw new ArgumentNullException(nameof(handoff));
        this.observer = observer ?? throw new ArgumentNullException(nameof(observer));
        this.capacityGovernor = capacityGovernor ??
            throw new ArgumentNullException(nameof(capacityGovernor));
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
            observer);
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
            cancellationToken);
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

    internal GlobalCapacityTelemetrySnapshot CapacityTelemetry =>
        capacityGovernor.CaptureTelemetry();

    internal Aggregator.AggregatorRunResult? Candidate => candidate;

    internal bool IsDisposed => disposed;

    internal bool WatcherDisposed => watcher.IsDisposed;

    internal bool WriterClosed => aggregator == null || writerDisposeCompleted;

    internal bool RuntimeResourcesClosed =>
        WatcherDisposed && WriterClosed && guardDisposeCompleted &&
        v4SessionGateDisposeCompleted;

    internal bool WatcherStarted => watcher.IsStarted;

    internal int CurrentRouteCount => currentRoutes.Count;

    internal long IndexedRecordCount => indexedRecordCount;

    public async ValueTask<Aggregator.AggregatorRunResult> CompleteCandidateAsync(
        SourceEpochConvergenceProof proof,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        SourceEpochKernel.ValidateProofForIntegration(
            handoff.ValidateBindingOnly(),
            proof);
        var writer = RequireAggregator();
        var identityCount = indexedRecordCount;
        await writer.PublishAsync(
            new Aggregator.CandidateCatalogCompleted(
                identityCount,
                TargetCatalogBatchCount: 0,
                TargetCatalogEntryCount: 0,
                SerializedTargetCatalogBytes: 0),
            cancellationToken).ConfigureAwait(false);
        candidate = await writer.CompleteAsync().ConfigureAwait(false);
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
                await aggregator.DisposeAsync().ConfigureAwait(false);
                writerDisposeCompleted = true;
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

    private async ValueTask BuildInitialCandidateAsync(
        CancellationToken cancellationToken)
    {
        if (aggregator != null)
        {
            throw new InvalidOperationException(
                "The production Fast candidate was initialized more than once.");
        }

        observer.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.ManifestScan));
        var records = ProductionManifestScanner.Enumerate(
            sourceRoots,
            excludes,
            cancellationToken);
        manifest = ReconcileManifestStore.Publish(
            paths,
            workerPaths.ManifestRoot,
            new ManifestScopeDescriptor(
                handoff.ScopeSha256,
                sourceRoots.Select(value => value.Scope).ToArray()),
            records,
            IndexWorkerProcess.ManifestOptions);
        observer.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.ManifestReady,
            TotalRecords: manifest.Descriptor.RecordCount));
        resolver = new IndexWorkerSourceResolver(paths, manifest, handoff.SourceRoots);
        routeRequest = CreateRouteRequest(manifest);
        routeRequest.Validate(paths);
        v4Receipts.PrepareForRun();
        aggregator = new Aggregator.SingleWriterFactAggregator(
            workerPaths.CandidateDatabasePath,
            aggregatorLimits,
            cancellationToken: guard.CancellationToken,
            coverageSchema: handoff.CoveragePolicyIdentity ==
                SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity
                    ? Aggregator.AggregatorDatabase.ScopedCoverageSchema
                    : Aggregator.AggregatorDatabase.CoverageSchema);
        metrics.AttachAggregator(aggregator);
        observer.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.AggregatorStarted));
        // ReconcileManifestStore has already validated and canonically sorted
        // the snapshot. Stream that bounded representation instead of retaining
        // the full scan result in memory during candidate construction.
        foreach (var record in ReconcileManifestStore.ReadRecords(
                     manifest,
                     IndexWorkerProcess.ManifestOptions))
        {
            RequireCompleteSourcePair(record);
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
            }

            var processedRecords = metrics.RecordProcessed();
            observer.Observe(new SourceEpochProductionObservation(
                SourceEpochProductionPhases.Progress,
                ProcessedRecords: processedRecords,
                TotalRecords: manifest.Descriptor.RecordCount));
        }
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
            guard.CancellationToken);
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
        var record = ProductionManifestScanner.ObservePath(
            sourceRoots,
            excludes,
            dispatch.LogicalPath,
            cancellationToken);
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

    private async ValueTask<IndexWorkerProductionRouteResult> ExecuteRouteAsync(
        ManifestRecord record,
        bool replaceExisting,
        CancellationToken cancellationToken)
    {
        var ownerHint = PredictOwner(record, record.ResourceClass);
        observer.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.RouteStarting,
            record.LogicalPath,
            ownerHint));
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
        var route = await IndexWorkerProcess.ExecuteProductionRouteAsync(
                paths,
                RequireRouteRequest(),
                RequireResolver(),
                RequireAggregator(),
                aggregatorLimits,
                stableFileReader,
                metaAdapter,
                stableCoordinator,
                identityOnlyReader,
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
        return route;
    }

    private string PredictOwner(ManifestRecord? record, string classification)
    {
        if (classification is "code_target" or "opaque")
        {
            return IndexWorkerProductionRouteOwners.IdentityOnly;
        }

        if (record?.SourceFingerprint != null &&
            handoff.AttemptSettings.Mode == IndexWorkerAttemptSettingsHandoff.AutomaticMode &&
            record.SourceFingerprint.Length >=
                handoff.AttemptSettings.ParallelActivationThresholdBytes &&
            Path.GetExtension(record.LogicalPath) is string extension &&
            (string.Equals(extension, ".unity", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(extension, ".prefab", StringComparison.OrdinalIgnoreCase)))
        {
            return handoff.DeferLargeYaml
                ? IndexWorkerProductionRouteOwners.DeferredLargeYaml
                : IndexWorkerProductionRouteOwners.LargeYamlV4;
        }

        return IndexWorkerProductionRouteOwners.OrdinaryYaml;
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

    public SourceEpochProductionInventory(
        IReadOnlyList<ProductionSourceRoot> roots,
        ProductionExcludeMatcher excludes,
        ISourceEpochProductionObserver observer)
    {
        this.roots = roots;
        this.excludes = excludes;
        this.observer = observer;
    }

    public ValueTask<SourceEpochInventoryCapture> CaptureAsync(
        SourceEpochFrozenBinding binding,
        CancellationToken cancellationToken)
    {
        _ = binding;
        observer.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.InventoryCapture));
        var entries = new List<SourceEpochInventoryEntry>();
        foreach (var root in roots)
        {
            var resources = EnumerateResourcePaths(root, cancellationToken);
            foreach (var resource in resources.OrderBy(value => value.LogicalPath,
                         StringComparer.Ordinal))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var sourcePresent = File.Exists(resource.PhysicalPath);
                var metaPath = resource.PhysicalPath + ".meta";
                var metaPresent = File.Exists(metaPath);
                if (!sourcePresent && !metaPresent)
                {
                    continue;
                }

                entries.Add(new SourceEpochInventoryEntry(
                    resource.LogicalPath,
                    StableReader.StableResourceClassPolicy.Classify(resource.PhysicalPath),
                    sourcePresent,
                    sourcePresent
                        ? StableReader.WindowsFileIdentity.CapturePath(resource.PhysicalPath)
                        : null,
                    metaPresent,
                    metaPresent ? StableReader.WindowsFileIdentity.CapturePath(metaPath) : null));
            }
        }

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
                    pending.Push(path);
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
