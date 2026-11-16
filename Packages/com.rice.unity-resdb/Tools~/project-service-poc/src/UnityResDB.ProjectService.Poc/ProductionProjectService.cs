using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Aggregator = Rice.UnityResDB.FactAggregator;
using QueryTransport = Rice.UnityResDB.QueryTransport;
using StableReader = Rice.UnityResDB.StableReader;
using EditorCoverageMatcher = RiceWithoutIce.UnityResDB.Editor.UnityResDBCoverageExclusionMatcher;

namespace Rice.UnityResDB.ProjectService;

public sealed class FormalBaseRemoteException(string code, string message) : IOException(message)
{
    public string Code { get; } = code;
}

public static partial class ProjectServiceRuntime
{
    public static int RunProjectionRouteEvidencePlan(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        return ProjectionRouteEvidencePlanningCommand.Run(args);
    }

    public static Task<int> RunHostAsync(
        string projectRoot,
        CancellationToken cancellationToken = default,
        bool recoverPublishedCommand = false,
        bool formalBase = false)
    {
        if (!formalBase)
            throw new InvalidOperationException("operation_retired: explicitly select --formal-base for the published Base service.");
        return ProductionProjectServiceHost.RunAsync(
            projectRoot,
            cancellationToken,
            recoverPublishedCommand: recoverPublishedCommand,
            formalBase: formalBase);
    }

    // Share explicit mode and recovery options with the Editor launcher.
    public static Task<int> RunServiceAsync(string[] args, CancellationToken token = default)
    {
        var options = RiceWithoutIce.UnityResDB.Editor.UnityResDBServiceCommandOptions.Parse(args);
        return RunHostAsync(
            options.ProjectRoot,
            token,
            options.RecoverPublishedCommand,
            options.FormalBase);
    }

    public static JsonElement ReadFormalBaseResponse(byte[] bytes, string requestId,
        string operation, string project, string instance, string config, string? guid = null)
    {
        var envelope = FormalBaseQueryCodec.Decode(bytes, new());
        if (envelope.Schema != FormalBaseQueryCodec.Schema || envelope.RequestId != requestId)
            throw new InvalidDataException("formal_base_response_request_mismatch");
        if (!envelope.Ok)
            throw new FormalBaseRemoteException(envelope.Error!.Code, envelope.Error.Message);
        var matches = envelope.Result switch
        {
            FormalBaseWireStatus s => operation == "status" && s.ProjectId == project &&
                s.InstanceId == instance && s.ConfigHash == config,
            FormalBaseWireResource r => operation == "get_base" && r.ProjectId == project &&
                r.InstanceId == instance && r.ConfigHash == config && r.Identity.ResourceGuid == guid,
            _ => false
        };
        if (!matches) throw new InvalidDataException("formal_base_response_identity_mismatch");
        using var document = JsonDocument.Parse(bytes);
        return document.RootElement.GetProperty("result").Clone();
    }

    public static JsonElement ReadFormalBasePageResponse(byte[] bytes, string requestId,
        string operation, string project, string instance, string config, string? query = null,
        string? resourceType = null, string? guid = null, int limit = 50, string? cursor = null)
    {
        var envelope = FormalBaseQueryCodec.Decode(bytes, new());
        if (envelope.Schema != FormalBaseQueryCodec.PageSchema || envelope.RequestId != requestId)
            throw new InvalidDataException("formal_base_page_response_request_mismatch");
        if (!envelope.Ok)
            throw new FormalBaseRemoteException(envelope.Error!.Code, envelope.Error.Message);
        if (envelope.Result is not FormalBaseWirePage page || page.Operation != operation ||
            page.ProjectId != project || page.InstanceId != instance || page.ConfigHash != config ||
            page.Query != query || page.ResourceType != resourceType || page.Guid != guid || page.Limit != limit)
            throw new InvalidDataException("formal_base_page_response_identity_mismatch");
        if (operation == "search_base" && (string.IsNullOrWhiteSpace(query) || query.Length > 512 || query.Contains('\0') ||
                resourceType is not (null or "Material" or "Animation") || guid != null || page.TargetInBase != null) ||
            operation is "base_dependencies" or "base_references" &&
                (query != null || resourceType != null || !QueryTransport.FormalBaseQueryWireProtocol.Hex(guid, 32)))
            throw new InvalidDataException("formal_base_page_response_conditions");
        FormalBasePageCursor? input = null;
        if (cursor != null)
        {
            input = FormalBasePageCursor.Decode(cursor);
            MatchCursor(input);
        }
        FormalBaseWirePageItem? previous = null;
        foreach (var item in page.Items)
        {
            if (operation == "search_base")
            {
                if (item.Fact != null || !item.Identity.LogicalPath.Contains(query!, StringComparison.Ordinal) ||
                    resourceType != null && item.Identity.ResourceType != resourceType)
                    throw new InvalidDataException("formal_base_page_response_search_item");
            }
            else if (item.Fact == null || item.Fact.ResourceGuid != item.Identity.ResourceGuid || item.Fact.Ordinal < 0 ||
                operation == "base_dependencies" && item.Identity.ResourceGuid != guid ||
                operation == "base_references" && item.Fact.TargetGuid != guid)
                throw new InvalidDataException("formal_base_page_response_fact_item");
            if (previous != null && CompareItems(previous, item) >= 0 || input != null && CompareCursor(input, item) >= 0)
                throw new InvalidDataException("formal_base_page_response_order");
            previous = item;
        }
        if (page.NextCursor != null)
        {
            var next = FormalBasePageCursor.Decode(page.NextCursor);
            MatchCursor(next);
            if (previous == null || CompareCursor(next, previous) != 0)
                throw new InvalidDataException("formal_base_page_response_cursor_key");
        }
        using var document = JsonDocument.Parse(bytes);
        return document.RootElement.GetProperty("result").Clone();

        void MatchCursor(FormalBasePageCursor value)
        {
            if (value.Operation != operation || value.ProjectId != project || value.InstanceId != instance ||
                value.ConfigHash != config || value.Generation != page.Generation || value.Query != query ||
                value.ResourceType != resourceType || value.Guid != guid || value.Limit != limit ||
                value.SortVersion != FormalBasePageCursor.Sort || value.Version != FormalBasePageCursor.CurrentVersion ||
                operation == "search_base" && (value.LastPath == null || value.LastGuid == null || value.LastOrdinal != null) ||
                operation != "search_base" && (value.LastPath != null || value.LastGuid == null || value.LastOrdinal == null) ||
                operation == "base_dependencies" && value.LastGuid != guid)
                throw new InvalidDataException("formal_base_page_response_cursor_context");
        }
        int CompareItems(FormalBaseWirePageItem left, FormalBaseWirePageItem right)
        {
            if (operation == "search_base")
            {
                var path = Binary(left.Identity.LogicalPath, right.Identity.LogicalPath);
                return path != 0 ? path : Binary(left.Identity.ResourceGuid, right.Identity.ResourceGuid);
            }
            if (operation == "base_dependencies") return left.Fact!.Ordinal.CompareTo(right.Fact!.Ordinal);
            var source = Binary(left.Identity.ResourceGuid, right.Identity.ResourceGuid);
            return source != 0 ? source : left.Fact!.Ordinal.CompareTo(right.Fact!.Ordinal);
        }
        int CompareCursor(FormalBasePageCursor left, FormalBaseWirePageItem right)
        {
            if (operation == "search_base")
            {
                var path = Binary(left.LastPath!, right.Identity.LogicalPath);
                return path != 0 ? path : Binary(left.LastGuid!, right.Identity.ResourceGuid);
            }
            if (operation == "base_dependencies") return left.LastOrdinal!.Value.CompareTo(right.Fact!.Ordinal);
            var source = Binary(left.LastGuid!, right.Identity.ResourceGuid);
            return source != 0 ? source : left.LastOrdinal!.Value.CompareTo(right.Fact!.Ordinal);
        }
        static int Binary(string left, string right) => Encoding.UTF8.GetBytes(left).AsSpan()
            .SequenceCompareTo(Encoding.UTF8.GetBytes(right));
    }

    public static Task<int> RunWorkerAsync(
        string projectRoot,
        string requestPath,
        bool production,
        string? runId = null)
    {
        var paths = production
            ? ProjectServicePaths.Production(projectRoot)
            : new ProjectServicePaths(
                projectRoot,
                runId ?? throw new ArgumentNullException(nameof(runId)));
        if (production)
        {
            var configuration = new ExternalControlStore(paths).ReadFormalConfiguration();
            var request = IndexWorkerProtocol.ReadRequest(paths, Path.GetFullPath(requestPath));
            if (request.FormalBase is { } h &&
                (h.ProjectId != configuration.ProjectId || h.InstanceId != configuration.InstanceId ||
                 h.ConfigHash != configuration.ConfigurationHash))
                throw new InvalidDataException("formal_base_worker_binding_mismatch");
        }
        return IndexWorkerProcess.RunAsync(paths, Path.GetFullPath(requestPath));
    }

    public static Task<int> RunFastWorkerAsync(
        string projectRoot,
        string handoffPath,
        bool production,
        string? runId = null)
    {
        var paths = production
            ? ProjectServicePaths.Production(projectRoot)
            : new ProjectServicePaths(
                projectRoot,
                runId ?? throw new ArgumentNullException(nameof(runId)));
        if (production)
        {
            _ = new ExternalControlStore(paths).ReadFormalConfiguration();
        }
        return FastFullRebuildWorkerProcess.RunAsync(paths, Path.GetFullPath(handoffPath));
    }
}

internal sealed class ProductionExternalServiceStatusV2Source :
    IExternalServiceStatusV2Source
{
    private readonly object sync = new();
    private readonly Aggregator.ImmutableGenerationPublisher publisher;
    private readonly FullRebuildImportQueueV2 queue;
    private ExternalServiceStatusV2Snapshot? lastV2;
    private string lastError = "";
    private int unavailable;

    public ProductionExternalServiceStatusV2Source(
        Aggregator.ImmutableGenerationPublisher publisher,
        FullRebuildImportQueueV2 queue)
    {
        this.publisher = publisher ?? throw new ArgumentNullException(nameof(publisher));
        this.queue = queue ?? throw new ArgumentNullException(nameof(queue));
    }

    public bool IsUnavailable => Volatile.Read(ref unavailable) != 0;

    public void MarkUnavailable() => Volatile.Write(ref unavailable, 1);

    public void MarkUnavailable(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        lock (sync)
        {
            if (lastError.Length == 0)
            {
                lastError = FormatDrainFailure(exception);
            }
        }
        Volatile.Write(ref unavailable, 1);
    }

    public ExternalServiceStatusV2Snapshot? Observe()
    {
        Aggregator.GenerationControlDocument? active;
        try
        {
            active = publisher.ObserveActiveControl();
        }
        catch (Exception exception) when (
            PublishedExternalGenerationQueryBackend.IsExpectedReadFailure(exception))
        {
            lock (sync)
            {
                return lastV2 == null
                    ? null
                    : lastV2 with
                    {
                        UnityUpdateState = Unavailable(lastV2.UnityUpdateState)
                    };
            }
        }

        if (active?.CoverageSchema != Aggregator.AggregatorDatabase.MetaCoverageSchema)
        {
            lock (sync)
            {
                lastV2 = null;
            }
            return null;
        }

        var updateState = queue.ObserveUpdateState();
        if (IsUnavailable)
        {
            updateState = Unavailable(updateState);
        }
        string projectedError;
        lock (sync)
        {
            projectedError = lastError;
        }
        var snapshot = new ExternalServiceStatusV2Snapshot(
            active.Generation,
            active.CoverageSchema,
            active.ConflictedMetaSkippedCount ?? throw new InvalidDataException(
                "The active v2 generation has no conflict count."),
            active.ConflictedMetaPaths ?? throw new InvalidDataException(
                "The active v2 generation has no bounded conflict paths."),
            active.ConflictedMetaPathsTruncated ?? throw new InvalidDataException(
                "The active v2 generation has no conflict truncation state."),
            updateState,
            projectedError);
        lock (sync)
        {
            lastV2 = snapshot;
        }
        return snapshot;
    }

    private static ImportQueueUpdateStateV2 Unavailable(
        ImportQueueUpdateStateV2 prior) => new(
            ImportQueueUpdateStateV2.Unavailable,
            prior.ObservedWatermark,
            prior.AppliedWatermark);

    private static string FormatDrainFailure(Exception exception)
    {
        var cause = Describe(exception);
        var sequence = exception.Data[
            FullRebuildImportQueueV2.FailureObservationSequenceDataKey];
        var jobId = exception.Data[
            ProductionImportQueueIncrementalSinkV2.FailureJobIdDataKey] as string;
        var cleanup = exception.Data[
            ProductionImportQueueIncrementalSinkV2.CleanupFailureDataKey] as Exception;
        (string Code, string Type, string Message) cleanupDescription = cleanup == null
            ? ("none", "none", "none")
            : Describe(cleanup);
        var value = string.Join("; ", new[]
        {
            "incremental_drain_failed",
            "cause_code=" + cause.Code,
            "cause_type=" + cause.Type,
            "cause_message=" + cause.Message,
            "observation_sequence=" + (sequence?.ToString() ?? "unknown"),
            "job_id=" + BoundDiagnosticPart(jobId ?? "unknown", 128),
            "cleanup=" + cleanupDescription.Code,
            "cleanup_type=" + cleanupDescription.Type,
            "cleanup_message=" + cleanupDescription.Message
        }).Normalize(System.Text.NormalizationForm.FormC).ReplaceLineEndings(" ");
        return value.Length <= 4096 ? value : value[..4096];
    }

    private static (string Code, string Type, string Message) Describe(Exception exception)
    {
        var code = exception switch
        {
            ProjectServiceContractException contract => contract.Code,
            Aggregator.AggregatorContractException aggregator => aggregator.Code,
            _ => exception.GetType().Name
        };
        return (
            BoundDiagnosticPart(code, 128),
            BoundDiagnosticPart(exception.GetType().Name, 128),
            BoundDiagnosticPart(exception.Message, 1024));
    }

    private static string BoundDiagnosticPart(string value, int maximumLength)
    {
        var normalized = value.Normalize(System.Text.NormalizationForm.FormC)
            .ReplaceLineEndings(" ");
        return normalized.Length <= maximumLength
            ? normalized
            : normalized[..maximumLength];
    }
}

internal static class ProductionProjectServiceHost
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan WatcherQuietWindow = TimeSpan.FromSeconds(2);
    private const int MaximumWatchers = 16;
    private const int WatcherBufferBytes = 16 * 1024;
    private const int MaximumDetailedPaths = 128;
    private const long MaximumEventsPerWindow = 100_000;

    public static async Task<int> RunAsync(
        string projectRoot,
        CancellationToken cancellationToken,
        IImportQueueIncrementalSinkV2? v2IncrementalSink = null,
        bool recoverPublishedCommand = false,
        bool formalBase = false)
    {
        if (formalBase)
            return await RunFormalAsync(projectRoot, cancellationToken, recoverPublishedCommand)
                .ConfigureAwait(false);
        var paths = ProjectServicePaths.Production(projectRoot);
        var store = new ExternalControlStore(paths);
        var configuration = store.ReadFormalConfiguration();
        var publisher = new Aggregator.ImmutableGenerationPublisher(
            paths.RunRoot,
            paths.PublicationRoot);
        var v2ImportQueue = new FullRebuildImportQueueV2(paths, configuration);
        var statusV2Source = new ProductionExternalServiceStatusV2Source(
            publisher,
            v2ImportQueue);
        var effectiveV2IncrementalSink = v2IncrementalSink ??
            new ProductionImportQueueIncrementalSinkV2(
                paths,
                configuration,
                publisher);
        var active = publisher.ObserveActiveControl();
        using var lease = ProjectServiceLease.Acquire(
            paths,
            store.Paths.ServiceStateRoot,
            configuration.ProjectId,
            configuration.InstanceId,
            DateTimeOffset.UtcNow);
        var adapter = new ExternalProjectServiceAdapter(
            store,
            active?.Generation,
            serviceIdentity: new IndexLifecycleServiceIdentity(
                lease.Descriptor.LaunchId,
                lease.Descriptor.ProcessId,
                lease.Descriptor.ProcessStartUtcTicks),
            statusV2Source: statusV2Source,
            allowKnownPriorAckRetirement: recoverPublishedCommand);
        var identity = new QueryTransport.ExternalQueryWireIdentity(
            configuration.ProjectId,
            configuration.InstanceId,
            configuration.ConfigurationHash);
        var initialV2Status = statusV2Source.Observe();
        var freshness = new FixedExternalQueryFreshnessSource(
            active == null
                ? ExternalQueryFreshness.Offline()
                : initialV2Status == null
                    ? ExternalQueryFreshness.Fresh()
                    : ExternalQueryFreshness.ForV2(initialV2Status.UnityUpdateState));
        await using var manager = new ExternalProjectQueryManager(
            identity,
            paths.RunRoot,
            paths.PublicationRoot,
            freshness);
        await using var broker = new ExternalQueryPipeBroker(identity, manager, listenerCount: 4);
        var v2Mode = active?.CoverageSchema ==
            Aggregator.AggregatorDatabase.MetaCoverageSchema;
        BoundedWatcherAccumulator? watcherAccumulator = null;
        ProjectRootWatcherSet? watchers = null;

        Task<IndexWorkerResult>? indexTask = null;
        Task<FastFullRebuildWorkerResult>? fastIndexTask = null;
        CancellationTokenSource? indexCancellation = null;
        FirstObservedCancellation? fastCancellationEvidence = null;
        adapter.CancellationObserved = (source, stage) => fastCancellationEvidence?.Observe(source, stage);
        using var shutdownObservation = cancellationToken.Register(() =>
            fastCancellationEvidence?.Observe("service_shutdown", "service_host"));
        ManifestReconcilePlan? activePlan = null;
        var pendingReasons = new HashSet<ManifestReconcileReason>();
        if (active != null && !v2Mode)
        {
            watchers = CreateLegacyWatchers(
                paths,
                configuration,
                out watcherAccumulator);
            pendingReasons.Add(ManifestReconcileReason.OfflineInterval);
        }
        var pendingTail = false;
        var nextHeartbeat = DateTimeOffset.UtcNow + HeartbeatInterval;
        watchers?.Start();
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                if (ScopeServiceStopAdmission.TryAccept(store, configuration, lease,
                    indexTask == null && fastIndexTask == null && adapter.Snapshot().Service.ActiveWorkers == 0 &&
                    adapter.Snapshot().Service.Phase is ServicePhase.Idle or ServicePhase.Stopped && !adapter.Snapshot().Service.Paused && !adapter.Snapshot().EditorClosing,
                    DateTime.UtcNow)) return 0;
                if (indexTask == null && fastIndexTask == null)
                {
                    try
                    {
                        if (!recoverPublishedCommand)
                        {
                            RestoreRestartCommandProjection(
                                store,
                                adapter,
                                paths,
                                configuration);
                        }
                        var claimedIndex = recoverPublishedCommand
                            ? store.ReadClaimForTerminalRecovery(
                                ExternalCommandSlot.Index,
                                configuration)
                            : store.PeekCommand(
                                ExternalCommandSlot.Index,
                                configuration);
                        if (claimedIndex != null && File.Exists(
                                store.Paths.GetClaimPath(ExternalCommandSlot.Index)))
                        {
                            var workerPaths = new IndexWorkerPaths(
                                paths,
                                "job-" + Guid.Parse(claimedIndex.CommandId).ToString("N"));
                            if (IsFullRebuildCommand(claimedIndex.Command))
                            {
                                var fastPaths = new SourceEpochWorkerPaths(paths,
                                    "job-" + Guid.Parse(claimedIndex.CommandId).ToString("N"));
                                if (File.Exists(fastPaths.ResultPath))
                                {
                                    adapter.TryRecoverTerminalFastIndex(
                                        ProductionFastFullRebuildJob.ReadRecoveredResult(
                                            paths,
                                            configuration,
                                            claimedIndex.CommandId));
                                }
                            }
                            else if (File.Exists(workerPaths.ResultPath))
                            {
                                var recovered = ProductionIndexJob.ReadRecoveredResult(
                                    paths,
                                    configuration,
                                    claimedIndex.CommandId);
                                adapter.TryRecoverTerminalIndex(recovered);
                            }
                        }
                    }
                    catch (ProjectServiceContractException exception)
                    {
                        adapter.PublishRecoveryFailure(exception);
                        throw;
                    }
                }

                adapter.ProcessOnce();
                var snapshot = adapter.Snapshot();
                active = publisher.ObserveActiveControl();
                freshness.Set(ObserveFreshness(
                    snapshot,
                    active,
                    statusV2Source.Observe()?.UnityUpdateState));

                if (!v2Mode && snapshot.ActiveIndexCommand ==
                    SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity)
                {
                    v2Mode = true;
                    watchers?.Dispose();
                    watchers = null;
                    watcherAccumulator = null;
                    pendingReasons.Clear();
                    pendingTail = false;
                }

                if (!v2Mode && watcherAccumulator != null &&
                    watcherAccumulator.TrySeal(DateTimeOffset.UtcNow, out var batch) &&
                    batch != null)
                {
                    pendingReasons.Add(batch.Selection == ReconcileSelection.Full
                        ? ManifestReconcileReason.WatcherBulk
                        : ManifestReconcileReason.WatcherPaths);
                    if (snapshot.Service.ActiveWorkers == 1 && !pendingTail)
                    {
                        pendingTail = adapter.SignalAutomaticMaintenance() ==
                            IndexRequestDisposition.CoalescedTail;
                        snapshot = adapter.Snapshot();
                    }
                }

                if (!v2Mode && indexTask == null && fastIndexTask == null &&
                    pendingReasons.Count != 0 &&
                    snapshot.Service.Phase == ServicePhase.Idle && !snapshot.Service.Paused)
                {
                    var started = pendingTail
                        ? adapter.StartTailMaintenance()
                        : adapter.SignalAutomaticMaintenance() == IndexRequestDisposition.Started;
                    if (started)
                    {
                        activePlan = CreateAutomaticPlan(pendingReasons);
                        pendingReasons.Clear();
                        pendingTail = false;
                        snapshot = adapter.Snapshot();
                    }
                }

                if (indexTask == null && fastIndexTask == null &&
                    snapshot.Service.ActiveWorkers == 1 &&
                    snapshot.ActiveIndexCommandId != null &&
                    snapshot.Service.ActiveJobKind != null)
                {
                    var activeJobId = snapshot.ActiveIndexCommandId;
                    indexCancellation = CancellationTokenSource.CreateLinkedTokenSource(
                        cancellationToken);
                    if (IsFullRebuildCommand(snapshot.ActiveIndexCommand) ||
                        (snapshot.ActiveIndexCommand == null &&
                         snapshot.ActiveIndexCommandId != null))
                    {
                        fastCancellationEvidence = new FirstObservedCancellation("service:command:" + activeJobId);
                        fastIndexTask = ProductionFastFullRebuildJob.RunAsync(
                            paths,
                            configuration,
                            activeJobId,
                            typeof(ProjectServiceRuntime).Assembly.Location,
                            indexCancellation.Token,
                            observation => adapter.RecordWorkerLaunched(
                                activeJobId, observation),
                            () => adapter.RecordDuplicateWorkerLaunchRejected(
                                activeJobId),
                            adapter.GetActiveJobTiming(activeJobId),
                            deferLargeYaml: true,
                            requireCompleteCandidate: true,
                            commandIdentity: snapshot.ActiveIndexCommand ==
                                SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity
                                    ? SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity
                                    : SourceEpochWorkerFastHandoff.CanonicalCommandIdentity,
                            coveragePolicyIdentity: snapshot.ActiveIndexCommand ==
                                    SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity ||
                                snapshot.ActiveIndexCommand == null &&
                                new Aggregator.ImmutableGenerationPublisher(
                                    paths.RunRoot, paths.PublicationRoot)
                                    .ReadActive()?.CoverageSchema ==
                                    Aggregator.AggregatorDatabase.MetaCoverageSchema
                                    ? SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity
                                    : SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity,
                            cancellationEvidence: fastCancellationEvidence);
                    }
                    else
                    {
                        indexTask = ProductionIndexJob.RunAsync(
                            paths,
                            configuration,
                            activeJobId,
                            snapshot.Service.ActiveJobKind.Value,
                            typeof(ProjectServiceRuntime).Assembly.Location,
                            indexCancellation.Token,
                            activePlan,
                            observation => adapter.RecordWorkerLaunched(
                                activeJobId, observation),
                            () => adapter.RecordDuplicateWorkerLaunchRejected(
                                activeJobId),
                            adapter.GetActiveJobTiming(activeJobId));
                    }
                }

                if (snapshot.Service.CancellationRequested)
                {
                    fastCancellationEvidence?.Observe("unknown", "service_control");
                    indexCancellation?.Cancel();
                }

                if (indexTask is { IsCompleted: true })
                {
                    CompleteIndex(
                        adapter,
                        publisher,
                        await ObserveResultAsync(indexTask).ConfigureAwait(false));
                    indexCancellation?.Dispose();
                    indexCancellation = null;
                    indexTask = null;
                    activePlan = null;
                    snapshot = adapter.Snapshot();
                    active = publisher.ObserveActiveControl();
                    freshness.Set(ObserveFreshness(
                        snapshot,
                        active,
                        statusV2Source.Observe()?.UnityUpdateState));
                }

                if (fastIndexTask is { IsCompleted: true })
                {
                    try
                    {
                        adapter.CompleteActiveFastIndex(await fastIndexTask.ConfigureAwait(false));
                    }
                    catch (Exception exception) when (
                        !File.Exists(new SourceEpochWorkerPaths(
                            paths,
                            "job-" + Guid.Parse(snapshot.ActiveIndexCommandId!).ToString("N"))
                            .HandoffPath))
                    {
                        adapter.CompleteFailedFastStart(exception);
                    }
                    indexCancellation?.Dispose();
                    indexCancellation = null;
                    fastIndexTask = null;
                    fastCancellationEvidence = null;
                    activePlan = null;
                    snapshot = adapter.Snapshot();
                    active = publisher.ObserveActiveControl();
                    freshness.Set(ObserveFreshness(
                        snapshot,
                        active,
                        statusV2Source.Observe()?.UnityUpdateState));
                    if (v2Mode && active?.CoverageSchema !=
                        Aggregator.AggregatorDatabase.MetaCoverageSchema)
                    {
                        v2Mode = false;
                        if (active != null)
                        {
                            watchers = CreateLegacyWatchers(
                                paths,
                                configuration,
                                out watcherAccumulator);
                            watchers.Start();
                            pendingReasons.Add(ManifestReconcileReason.OfflineInterval);
                        }
                    }
                    else if (!v2Mode && active != null && watchers == null)
                    {
                        watchers = CreateLegacyWatchers(
                            paths,
                            configuration,
                            out watcherAccumulator);
                        watchers.Start();
                        pendingReasons.Add(ManifestReconcileReason.OfflineInterval);
                    }
                }

                var now = DateTimeOffset.UtcNow;
                if (now >= nextHeartbeat)
                {
                    if (v2Mode && active?.CoverageSchema ==
                        Aggregator.AggregatorDatabase.MetaCoverageSchema)
                    {
                        try
                        {
                            // Only a durable, publication-bound incremental outcome can
                            // acknowledge an observation.
                            if (!statusV2Source.IsUnavailable &&
                                indexTask == null && fastIndexTask == null)
                            {
                                await v2ImportQueue.DrainAfterPublicationAsync(
                                    publisher, effectiveV2IncrementalSink, cancellationToken)
                                    .ConfigureAwait(false);
                            }
                            else if (!statusV2Source.IsUnavailable)
                            {
                                _ = v2ImportQueue.ReadPending();
                            }
                        }
                        catch (OperationCanceledException) when (
                            cancellationToken.IsCancellationRequested)
                        {
                            throw;
                        }
                        catch (Exception exception)
                        {
                            statusV2Source.MarkUnavailable(exception);
                        }
                    }
                    lease.Heartbeat(now);
                    nextHeartbeat = now + HeartbeatInterval;
                }

                if (snapshot.EditorClosing &&
                    snapshot.Service.Phase == ServicePhase.Stopped &&
                    indexTask == null && fastIndexTask == null)
                {
                    return 0;
                }

                await Task.Delay(PollInterval, cancellationToken).ConfigureAwait(false);
            }

            indexCancellation?.Cancel();
            if (indexTask != null)
            {
                CompleteIndex(
                    adapter,
                    publisher,
                    await ObserveResultAsync(indexTask).ConfigureAwait(false));
            }

            if (fastIndexTask != null)
            {
                try
                {
                    adapter.CompleteActiveFastIndex(await fastIndexTask.ConfigureAwait(false));
                }
                catch (Exception exception) when (
                    !File.Exists(new SourceEpochWorkerPaths(
                        paths,
                        "job-" + Guid.Parse(adapter.Snapshot().ActiveIndexCommandId!)
                            .ToString("N")).HandoffPath))
                {
                    adapter.CompleteFailedFastStart(exception);
                }
            }

            return 0;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return 0;
        }
        finally
        {
            watchers?.Dispose();
            indexCancellation?.Dispose();
        }
    }

    private static async Task<int> RunFormalAsync(string projectRoot, CancellationToken token,
        bool recoverPublishedCommand)
    {
        var paths = ProjectServicePaths.Production(projectRoot);
        var store = new ExternalControlStore(paths);
        var configuration = store.ReadFormalConfiguration();
        var identity = new QueryTransport.ExternalQueryWireIdentity(configuration.ProjectId,
            configuration.InstanceId, configuration.ConfigurationHash);
        var generation = ObserveFormalGeneration(paths, configuration, token);
        if (!recoverPublishedCommand && File.Exists(store.Paths.GetClaimPath(ExternalCommandSlot.Index)))
            throw new InvalidDataException("formal_base_recovery_required: a prior index claim requires explicit recovery before starting this service.");
        using var lease = ProjectServiceLease.Acquire(paths, store.Paths.ServiceStateRoot,
            identity.ProjectId, identity.InstanceId, DateTimeOffset.UtcNow);
        var recoveryJournal = new RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal(paths.GeneratedRoot,
            configuration.ProjectId, configuration.InstanceId, configuration.ConfigurationHash);
        var observationRecovery = new RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationRecovery(recoveryJournal);
        var recoveryAdmission = Stopwatch.StartNew();
        while (!observationRecovery.RevokePriorGrant())
        {
            if (recoveryAdmission.ElapsedMilliseconds >= RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationRecovery.BudgetMilliseconds)
                throw new TimeoutException("formal_recovery_startup_barrier_timeout");
            lease.Heartbeat(DateTimeOffset.UtcNow);
            await Task.Delay(PollInterval, token).ConfigureAwait(false);
        }
        var adapter = new ExternalProjectServiceAdapter(store, generation,
            serviceIdentity: new IndexLifecycleServiceIdentity(lease.Descriptor.LaunchId,
                lease.Descriptor.ProcessId, lease.Descriptor.ProcessStartUtcTicks),
            allowKnownPriorAckRetirement: recoverPublishedCommand);
        if (recoverPublishedCommand)
            RecoverPublishedFormalClaim(paths, store, configuration, adapter, token);
        var observation = new FormalBaseObservationStore(paths, configuration);
        if (recoverPublishedCommand)
        {
            try { observation.RecoverPublishedActive(token); }
            catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
            {
                // The immutable generation remains readable even if its observation epoch cannot be recovered.
                var recoveryPath = Path.Combine(store.Paths.ServiceStateRoot, "formal-observation-recovery-" +
                    lease.Descriptor.LaunchId + ".json");
                ExternalControlProtocol.WriteCanonical(store.Paths, recoveryPath,
                    new { schema = "resdb-formal-base-confirmation-failed-v1", job_id = (string?)null,
                        publication_state = "published_unconfirmed", failure = exception.GetType().Name }, replace: false);
            }
        }
        await using var dispatcher = new FormalBaseQueryDispatcher(identity, paths.PublicationRoot, observation: observation);
        await using var broker = new ExternalQueryPipeBroker(identity, dispatcher);
        Task<IndexWorkerResult>? pending = null;
        string? attemptedObservation = null;
        void ConfirmObservation(string jobId)
        {
            try { if (observation.ReadFence(jobId) != null) observation.ConfirmPublished(jobId); }
            catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
            {
                // Publication already committed. Record failed confirmation without pretending rollback.
                var path = Path.Combine(store.Paths.ServiceStateRoot, jobId + ".formal-confirmation-failed.json");
                if (!File.Exists(path)) ExternalControlProtocol.WriteCanonical(store.Paths, path,
                    new { schema = "resdb-formal-base-confirmation-failed-v1", job_id = jobId,
                        publication_state = "published_unconfirmed", failure = exception.GetType().Name }, replace: false);
            }
        }
        string? ownedIndexCommandId = null;
        CancellationTokenSource? cancellation = null;
        void Complete(IndexWorkerResult result)
        {
            var current = ObserveFormalGeneration(paths, configuration, CancellationToken.None);
            if (result.Published && current != result.Generation)
                throw new InvalidDataException("formal_base_publication_identity_mismatch");
            if (result.Published) ConfirmObservation(result.JobId);
            var hasError = !result.Published && result.State != IndexWorkerTerminalState.Cancelled;
            adapter.CompleteActiveIndex(result.Published ? "published" :
                    result.State == IndexWorkerTerminalState.Cancelled ? "cancelled" : "failed",
                result.Published ? result.Generation : null,
                result.ProcessedRecordCount, result.ManifestRecordCount, result.IdentityCount,
                result.FactCount, result.Published ? new FileInfo(Path.Combine(paths.PublicationRoot,
                    "generations", result.Generation, "resdb.sqlite")).Length : 0,
                hasError ? result.FailureCode ?? "index_job_failed" : "",
                hasError ? BoundMessage(result.FailureMessage) : "", result);
        }
        try
        {
            while (!token.IsCancellationRequested)
            {
                if (ScopeServiceStopAdmission.TryAccept(store, configuration, lease,
                    pending == null && adapter.Snapshot().Service.ActiveWorkers == 0 &&
                    adapter.Snapshot().Service.Phase is ServicePhase.Idle or ServicePhase.Stopped && !adapter.Snapshot().Service.Paused && !adapter.Snapshot().EditorClosing, DateTime.UtcNow)) return 0;
                // Re-admit authoritative identity before command/status writes.
                var observed = store.ReadFormalConfiguration();
                if (observed.ConfigurationHash != configuration.ConfigurationHash ||
                    observed.ProjectId != configuration.ProjectId || observed.InstanceId != configuration.InstanceId)
                    throw new InvalidDataException("formal_base_service_binding_changed");
                if (observationRecovery.ServiceStep(lease.Descriptor.LaunchId, lease.Descriptor.ProcessId,
                    lease.Descriptor.ProcessStartUtcTicks,
                    pending == null && adapter.Snapshot().Service.ActiveWorkers == 0, (epoch, queue) =>
                    {
                        var state = observation.CaptureSnapshot(token);
                        return state.Online && state.Reason == "baseline_required" &&
                            state.ProducerEpoch == epoch && state.QueueEpoch == queue;
                    }))
                {
                    lease.Heartbeat(DateTimeOffset.UtcNow);
                    await Task.Delay(PollInterval, token).ConfigureAwait(false);
                    continue;
                }
                adapter.ProcessOnce(pending == null ? null : ownedIndexCommandId);
                var snapshot = adapter.Snapshot();
                var observedState = observation.CaptureSnapshot(token);
                var observationKey = observedState.QueueEpoch + ":" + observedState.ObservedWatermark;
                if (pending == null && observedState is { State: "pending", Online: true } &&
                    observedState.AppliedGeneration == ObserveFormalGeneration(paths, configuration, token) &&
                    attemptedObservation != observationKey && snapshot.Service.ActiveWorkers == 0)
                {
                    if (adapter.SignalFormalBaseMaintenance() == IndexRequestDisposition.Started)
                    { attemptedObservation = observationKey; snapshot = adapter.Snapshot(); }
                }
                if (pending == null && snapshot.Service.ActiveWorkers == 1 &&
                    snapshot.ActiveIndexCommandId is { } command && snapshot.Service.ActiveJobKind is { } kind)
                {
                    cancellation = CancellationTokenSource.CreateLinkedTokenSource(token);
                    ownedIndexCommandId = command;
                    var jobId = "job-" + Guid.Parse(command).ToString("N");
                    if (observedState.State == "pending") attemptedObservation = observationKey;
                    Task<IndexWorkerResult> Execute(CancellationToken executionToken) => ProductionIndexJob.RunAsync(
                        paths, configuration, command, kind,
                        typeof(ProjectServiceRuntime).Assembly.Location, executionToken,
                        launchObserver: launched => adapter.RecordWorkerLaunched(command, launched),
                        duplicateLaunchRejected: () => adapter.RecordDuplicateWorkerLaunchRejected(command),
                        jobTiming: adapter.GetActiveJobTiming(command), formalBase: true);
                    var internalMaintenance = snapshot.ActiveIndexCommand == null;
                    if (internalMaintenance) cancellation.CancelAfter(TimeSpan.FromSeconds(60));
                    pending = RunFormalObservedIndexAsync(() =>
                        {
                            if (observedState.Online)
                                observation.EstablishFence(jobId, ObserveFormalGeneration(paths, configuration, token));
                        }, cancellation.Token, executionToken => internalMaintenance ? Execute(executionToken) :
                            RunFormalIndexWithBudgetAsync(paths, configuration, command, executionToken, Execute));
                }
                if (snapshot.Service.CancellationRequested) cancellation?.Cancel();
                if (pending is { IsCompleted: true })
                {
                    Complete(await ObserveResultAsync(pending).ConfigureAwait(false));
                    pending = null; ownedIndexCommandId = null; cancellation?.Dispose(); cancellation = null;
                    snapshot = adapter.Snapshot();
                }
                lease.Heartbeat(DateTimeOffset.UtcNow);
                if (snapshot.EditorClosing && snapshot.Service.Phase == ServicePhase.Stopped && pending == null)
                    return 0;
                await Task.Delay(PollInterval, token).ConfigureAwait(false);
            }
            return 0;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { return 0; }
        finally
        {
            cancellation?.Cancel();
            try { if (pending != null) Complete(await ObserveResultAsync(pending).ConfigureAwait(false)); }
            finally { cancellation?.Dispose(); }
        }
    }

    internal static async Task<IndexWorkerResult> RunFormalObservedIndexAsync(Action establishFence,
        CancellationToken token, Func<CancellationToken, Task<IndexWorkerResult>> execute)
    {
        token.ThrowIfCancellationRequested();
        try { establishFence(); }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        {
            // Capture can disappear after the online snapshot. Fail this job through the normal
            // terminal path so the coordinator releases ownership and the query broker stays alive.
            return ProductionIndexJob.Failed("formal_base_observation_unavailable",
                "Formal observation could not establish the admitted build fence.", cancelled: false);
        }
        return await execute(token).ConfigureAwait(false);
    }

    internal static async Task<IndexWorkerResult> RunFormalIndexWithBudgetAsync(
        ProjectServicePaths paths, ExternalProjectConfiguration configuration,
        string commandId, CancellationToken token,
        Func<CancellationToken, Task<IndexWorkerResult>> execute)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(execute);
        ExternalControlProtocol.RequireUuidV4(commandId, nameof(commandId));
        if (!paths.IsProduction)
            return await execute(token).ConfigureAwait(false);

        var store = new ExternalControlStore(paths);
        var claim = store.ReadClaimForTerminalRecovery(ExternalCommandSlot.Index, configuration);
        if (claim == null || claim.CommandId != commandId)
            throw FormalBudgetNotConfigured();
        // The legacy full_index command has no stop-budget field. Keep that
        // compatibility explicit instead of silently inventing a new deadline.
        if (claim.Command == "full_index")
            return await execute(token).ConfigureAwait(false);

        var jobId = "job-" + Guid.Parse(commandId).ToString("N");
        var lifecycle = new IndexLifecycleReceiptStore(paths, jobId).Read(configuration);
        var claimHash = IndexLifecycleReceiptStore.Hash(claim.ToCanonicalBytes());
        if (claim.Command is not ("full_rebuild_v1" or "full_rebuild_v2") ||
            claim.StopBudgetMilliseconds <= 0 || lifecycle == null ||
            lifecycle.Stage is not ("claimed" or "worker_launched") ||
            lifecycle.Origin != "external" || lifecycle.CommandId != commandId ||
            lifecycle.Command != claim.Command || lifecycle.Authority != claim.Authority ||
            lifecycle.RequestSha256 != claimHash || lifecycle.ClaimSha256 != claimHash)
            throw FormalBudgetNotConfigured();

        var budget = FullRebuildRunBudget.Create(claim.StopBudgetMilliseconds, lifecycle.ClaimUtc);
        var monotonic = new FullRebuildMonotonicBudget(budget, DateTimeOffset.UtcNow);
        var initialRemaining = monotonic.RemainingMilliseconds;
        using var activity = new CancellationTokenSource();
        using var timer = new CancellationTokenSource();
        var firstCancellation = 0; // 1 caller/service/manual; 2 stop budget.
        using var callerRegistration = token.Register(() =>
        {
            Interlocked.CompareExchange(ref firstCancellation, 1, 0);
            activity.Cancel();
        });
        using var timerRegistration = timer.Token.Register(() =>
        {
            Interlocked.CompareExchange(ref firstCancellation, 2, 0);
            activity.Cancel();
        });

        var handedOff = false;
        IndexWorkerResult? result = null;
        Exception? executionFailure = null;
        try
        {
            token.ThrowIfCancellationRequested();
            var remaining = monotonic.RemainingMilliseconds;
            if (remaining == 0)
            {
                timer.Cancel();
                return result = ProductionIndexJob.Failed("stop_budget_expired",
                    "Formal Full Rebuild exhausted its admitted stop budget before execution.",
                    cancelled: false);
            }
            timer.CancelAfter(checked((int)remaining));
            activity.Token.ThrowIfCancellationRequested();
            handedOff = true;
            // Cancellation propagates through Manifest generation and the real
            // launcher. Its existing grace and missing-result rules still apply.
            result = await execute(activity.Token).ConfigureAwait(false);
            return result;
        }
        catch (Exception exception)
        {
            executionFailure = exception;
            throw;
        }
        finally
        {
            timer.CancelAfter(Timeout.Infinite);
            try
            {
                var workerPaths = new IndexWorkerPaths(paths, jobId);
                var auditPath = Path.Combine(workerPaths.ControlRoot,
                    jobId + ".formal-stop-budget.json");
                var audit = new FormalStopBudgetAudit(
                    "resdb-formal-stop-budget-audit-v1", jobId, commandId, claim.Command,
                    claimHash, budget.AdmissionUtc, budget.DeadlineUnixMilliseconds,
                    budget.StopBudgetMilliseconds, initialRemaining,
                    Volatile.Read(ref firstCancellation) switch
                    { 1 => "caller", 2 => "stop_budget", _ => "none" },
                    timer.IsCancellationRequested || monotonic.IsExpired, handedOff,
                    result?.State.ToString().ToLowerInvariant(),
                    File.Exists(workerPaths.ResultPath)
                        ? IndexWorkerProtocol.ComputeSha256(workerPaths.ResultPath) : null,
                    executionFailure switch
                    {
                        ProjectServiceContractException contract => contract.Code,
                        IndexWorkerContractException worker => worker.Code,
                        OperationCanceledException => "index_cancelled",
                        null => null,
                        _ => "index_job_failed"
                    });
                ExternalControlProtocol.WriteCanonical(store.Paths, auditPath, audit, replace: false);
            }
            catch (Exception auditFailure) when (executionFailure != null)
            {
                // Preserve the first execution error and its recovery boundary.
                // A missing audit must never replace it with a synthetic success.
                executionFailure.Data["formal_stop_budget_audit_failure"] = auditFailure.ToString();
            }
        }
    }

    private static ProjectServiceContractException FormalBudgetNotConfigured() => new(
        "full_rebuild_stop_budget_not_configured",
        "Formal Full Rebuild requires a matching finite budget and durable claimed lifecycle origin.");

    private sealed record FormalStopBudgetAudit(
        string Schema, string JobId, string CommandId, string Command,
        string ClaimSha256, string AdmissionUtc, long DeadlineUnixMilliseconds,
        long StopBudgetMilliseconds, long InitialRemainingMilliseconds,
        string FirstCancellationCause, bool RunBudgetExpired, bool HandedOff,
        string? WorkerState, string? WorkerResultSha256, string? ExecutionExceptionCode);

    private static void RecoverPublishedFormalClaim(ProjectServicePaths paths,
        ExternalControlStore store, ExternalProjectConfiguration configuration,
        ExternalProjectServiceAdapter adapter, CancellationToken token)
    {
        var claim = store.ReadClaimForTerminalRecovery(ExternalCommandSlot.Index, configuration);
        if (claim == null) return;
        if (claim.Command != "full_index")
            throw new InvalidDataException("formal_base_recovery_command_unsupported");
        var workerPaths = new IndexWorkerPaths(paths, "job-" + Guid.Parse(claim.CommandId).ToString("N"));
        // These are the existing shared worker slot locks, held until terminal bookkeeping completes.
        using var launchLock = new FileStream(workerPaths.LaunchLockPath,
            FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        using var workerLock = new FileStream(workerPaths.WorkerLockPath,
            FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        token.ThrowIfCancellationRequested();
        var recovered = ProductionIndexJob.ReadRecoveredResult(paths, configuration, claim.CommandId);
        if (recovered.Request.Schema != IndexWorkerRequest.FormalSchema ||
            recovered.Result.Schema != IndexWorkerResult.FormalSchema ||
            !recovered.Result.Published || recovered.Result.State != IndexWorkerTerminalState.Published ||
            recovered.Request.FormalBase == null)
            throw new InvalidDataException("formal_base_recovery_published_result_required");
        using (var reader = FormalResourceBaseQuerySession.OpenActive(paths.PublicationRoot,
            configuration.ProjectId, configuration.InstanceId, configuration.ConfigurationHash, token))
            if (reader.Generation != recovered.Result.Generation ||
                reader.BuildEpoch != recovered.Request.FormalBase.BuildEpoch)
                throw new InvalidDataException("formal_base_recovery_epoch_mismatch");
        var lifecycle = new IndexLifecycleReceiptStore(paths, recovered.Request.JobId);
        var receipt = lifecycle.Read(configuration)
            ?? throw new InvalidDataException("formal_base_recovery_lifecycle_missing");
        var claimHash = IndexLifecycleReceiptStore.Hash(claim.ToCanonicalBytes());
        if (receipt.RequestSha256 != claimHash || receipt.ClaimSha256 != claimHash)
            throw new InvalidDataException("formal_base_recovery_claim_mismatch");
        if (new SystemExternalWorkerProcessProbe().Matches(receipt.WorkerProcessId,
                receipt.WorkerProcessStartUtcTicks))
            throw new InvalidDataException("formal_base_recovery_worker_still_running");
        var ack = store.ReadAck(ExternalCommandSlot.Index, configuration);
        if (ack != null && (ack.CommandId != claim.CommandId || ack.Command != claim.Command ||
                ack.Disposition != "published" || ack.ErrorCode.Length != 0 || ack.ErrorMessage.Length != 0))
            throw new InvalidDataException("formal_base_recovery_ack_mismatch");
        if (receipt.IsTerminal && (receipt.TerminalState != "published" ||
                receipt.ResultSchema != IndexWorkerResult.FormalSchema ||
                receipt.ResultSha256 != IndexWorkerProtocol.ComputeSha256(workerPaths.ResultPath) ||
                receipt.Generation != recovered.Result.Generation || !receipt.ClaimRetirementEligible ||
                ack == null || receipt.AckSha256 != IndexLifecycleReceiptStore.Hash(ack.ToCanonicalBytes())))
            throw new InvalidDataException("formal_base_recovery_terminal_mismatch");
        token.ThrowIfCancellationRequested();
        if (!adapter.TryRecoverTerminalIndex(recovered) ||
            File.Exists(store.Paths.GetClaimPath(ExternalCommandSlot.Index)))
            throw new InvalidDataException("formal_base_recovery_completion_failed");
        var terminal = lifecycle.Read(configuration);
        var completedAck = store.ReadAck(ExternalCommandSlot.Index, configuration);
        if (terminal?.IsTerminal != true || completedAck?.CommandId != claim.CommandId ||
            completedAck.Disposition != "published" ||
            terminal.AckSha256 != IndexLifecycleReceiptStore.Hash(completedAck.ToCanonicalBytes()))
            throw new InvalidDataException("formal_base_recovery_completion_inconsistent");
    }

    internal static string? ObserveFormalGeneration(ProjectServicePaths paths,
        ExternalProjectConfiguration configuration, CancellationToken token)
    {
        return FormalBaseScopeHandover.Observe(paths, configuration, token);
    }

    private static ProjectRootWatcherSet CreateLegacyWatchers(
        ProjectServicePaths paths,
        ExternalProjectConfiguration configuration,
        out BoundedWatcherAccumulator accumulator)
    {
        var sourceRoots = ProductionSourceRootResolver.Resolve(
            paths.ProjectRoot,
            configuration);
        var registrations = WatcherRegistrationPlanner.Create(
            paths.ProjectRoot,
            sourceRoots.Select(value => new WatchRootInput(
                value.Scope.LogicalRoot,
                value.Binding.PhysicalRoot)),
            MaximumWatchers,
            WatcherBufferBytes);
        accumulator = new BoundedWatcherAccumulator(
            registrations,
            MaximumDetailedPaths,
            MaximumEventsPerWindow,
            WatcherQuietWindow);
        return new ProjectRootWatcherSet(registrations, accumulator);
    }

    private static ManifestReconcilePlan CreateAutomaticPlan(
        IEnumerable<ManifestReconcileReason> reasons)
    {
        return new ManifestReconcilePlan(
            ManifestReconcileMode.Full,
            reasons.Distinct().OrderBy(value => value).ToArray(),
            Array.Empty<string>(),
            Array.Empty<string>(),
            Array.Empty<string>());
    }

    private static ExternalQueryFreshness ObserveFreshness(
        ExternalControlAdapterSnapshot snapshot,
        Aggregator.GenerationControlDocument? active,
        ImportQueueUpdateStateV2? v2UpdateState)
    {
        if (active == null)
        {
            return ExternalQueryFreshness.Offline();
        }

        string value;
        var reasons = new List<string>();
        if (active.CandidateStatus == "valid_degraded")
        {
            value = "lagging";
            reasons.Add("active_degraded");
        }
        else if (snapshot.Service.ActiveWorkers == 1)
        {
            value = "building";
            reasons.Add(snapshot.Service.ActiveJobKind == IndexJobKind.FirstFull
                ? "service_building"
                : "service_reconciling");
        }
        else if (snapshot.Service.TailPending || snapshot.Service.DirtyAfterDrain)
        {
            value = "lagging";
            reasons.Add("pending_changes");
        }
        else
        {
            value = "fresh";
        }

        if (active.CoverageSchema != Aggregator.AggregatorDatabase.MetaCoverageSchema)
        {
            return new ExternalQueryFreshness(value, reasons);
        }

        var update = (v2UpdateState ?? new ImportQueueUpdateStateV2(
            ImportQueueUpdateStateV2.Unavailable,
            null,
            null)).Validate();
        if (update.Value == ImportQueueUpdateStateV2.Pending &&
            !reasons.Contains("pending_changes", StringComparer.Ordinal))
        {
            reasons.Add("pending_changes");
        }
        else if (update.Value == ImportQueueUpdateStateV2.Unavailable)
        {
            reasons.Add("unity_updates_unavailable");
        }
        if (update.Value != ImportQueueUpdateStateV2.CaughtUp && value == "fresh")
        {
            value = "lagging";
        }
        return new ExternalQueryFreshness(
            value,
            reasons,
            update.Value,
            update.ObservedWatermark,
            update.AppliedWatermark);
    }

    private static async Task<IndexWorkerResult> ObserveResultAsync(
        Task<IndexWorkerResult> task)
    {
        try
        {
            return await task.ConfigureAwait(false);
        }
        catch (OperationCanceledException exception)
        {
            return ProductionIndexJob.Failed("index_cancelled", exception.Message, cancelled: true);
        }
        catch (Exception exception)
        {
            var code = exception switch
            {
                ProjectServiceContractException contract => contract.Code,
                IndexWorkerContractException worker => worker.Code,
                _ => "index_job_failed"
            };
            return ProductionIndexJob.Failed(code, exception.Message, cancelled: false);
        }
    }

    internal static void CompleteIndex(
        ExternalProjectServiceAdapter adapter,
        Aggregator.ImmutableGenerationPublisher publisher,
        IndexWorkerResult result)
    {
        var disposition = result.State switch
        {
            IndexWorkerTerminalState.Published => "published",
            IndexWorkerTerminalState.Cancelled => "cancelled",
            _ => "failed"
        };
        adapter.CompleteActiveIndex(
            disposition,
            result.Published ? result.Generation : null,
            result.ProcessedRecordCount,
            result.ManifestRecordCount,
            result.IdentityCount,
            result.FactCount,
            result.Published
                ? publisher.ObserveActiveControl()?.DatabaseBytes ?? 0
                : 0,
            disposition == "failed" ? result.FailureCode ?? string.Empty : string.Empty,
            disposition == "failed" ? BoundMessage(result.FailureMessage) : string.Empty,
            result);
    }

    private static string BoundMessage(string? value)
    {
        var normalized = (value ?? string.Empty).Normalize(NormalizationForm.FormC);
        if (normalized.Length <= 4096)
        {
            return normalized;
        }

        var length = char.IsHighSurrogate(normalized[4095]) ? 4095 : 4096;
        return normalized[..length];
    }
    private static bool IsFullRebuildCommand(string? command)
    {
        return command is SourceEpochWorkerFastHandoff.ExpectedCommandIdentity or
            SourceEpochWorkerFastHandoff.CanonicalCommandIdentity or
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity;
    }

    private static void RestoreRestartCommandProjection(
        ExternalControlStore store,
        ExternalProjectServiceAdapter adapter,
        ProjectServicePaths paths,
        ExternalProjectConfiguration configuration)
    {
        var claim = store.ReadClaimForTerminalRecovery(
            ExternalCommandSlot.Index,
            configuration);
        if (claim == null || !IsFullRebuildCommand(claim.Command))
        {
            return;
        }

        adapter.RestoreRestartCommandProjection(claim);
        var fastPaths = new SourceEpochWorkerPaths(
            paths,
            "job-" + Guid.Parse(claim.CommandId).ToString("N"));
        if (!File.Exists(fastPaths.ResultPath))
        {
            return;
        }

        adapter.RestoreRestartCommandProjection(
            claim,
            ProductionFastFullRebuildJob.ReadRecoveredResult(
                paths,
                configuration,
                claim.CommandId));
    }
}

internal static class ProductionIndexJob
{
    internal const int MaximumMetaBytesForScanner = 4 * 1024 * 1024;

    private static readonly ManifestStoreOptions ManifestOptions = new(
        new ExternalSortOptions(
            MaximumChunkRecords: 2048,
            MaximumMergeFanIn: 8,
            MaximumRecordBytes: 256 * 1024));

    internal static ProductionExecutionProfileSnapshot ObserveExecutionProfile(
        ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return new ProductionExecutionProfileStore(paths).ObserveActive();
    }

    public static async Task<IndexWorkerResult> RunAsync(
        ProjectServicePaths paths,
        ExternalProjectConfiguration configuration,
        string commandId,
        IndexJobKind jobKind,
        string assemblyPath,
        CancellationToken cancellationToken,
        ManifestReconcilePlan? reconcilePlan = null,
        Action<IndexWorkerLaunchObservation>? launchObserver = null,
        Action? duplicateLaunchRejected = null,
        ServiceIndexJobTimingSession? jobTiming = null,
        bool formalBase = false)
    {
        if (formalBase)
        {
            configuration.ValidateFormalAdmission(paths.ProjectRoot);
            _ = ProductionProjectServiceHost.ObserveFormalGeneration(paths, configuration, cancellationToken);
            if (reconcilePlan != null && reconcilePlan.Mode != ManifestReconcileMode.Full ||
                configuration.Excludes.Any(p => !Aggregator.FormalBaseCoverage.IsLogicalRoot(p)))
                throw new InvalidDataException("formal_base_scope_unsupported");
        }
        var jobId = "job-" + Guid.Parse(commandId).ToString("N");
        var workerPaths = new IndexWorkerPaths(paths, jobId);
        jobTiming?.EnterManifestBuild();
        if (File.Exists(workerPaths.ResultPath))
        {
            var recovered = ReadRecoveredResult(paths, configuration, commandId);
            if ((recovered.Request.FormalBase != null) != formalBase)
                throw new InvalidDataException("formal_base_recovery_mode_mismatch");
            return recovered.Result;
        }

        if (File.Exists(workerPaths.RequestPath))
        {
            throw new ProjectServiceContractException(
                "index_worker_recovery_pending",
                "A recovered Index Worker request has no terminal result yet.");
        }

        var executionProfile = ObserveExecutionProfile(paths);
        if (formalBase && executionProfile.ProfileId != ProductionExecutionProfileRegistry.FormalBaseProfileId)
            throw new InvalidDataException("formal_base_profile_required");
        var workerLaunchId = Guid.NewGuid().ToString("D");

        var attemptSettings = new IndexWorkerAttemptSettingsStore(paths)
            .LoadOrDefault(configuration.ProjectId);
        var roots = ProductionSourceRootResolver.Resolve(paths.ProjectRoot, configuration);
        var scope = new ManifestScopeDescriptor(
            configuration.ConfigurationHash,
            roots.Select(value => value.Scope).ToArray());
        var plan = reconcilePlan ?? new ManifestReconcilePlan(
            ManifestReconcileMode.Full,
            new[] { ManifestReconcileReason.ManualFull },
            Array.Empty<string>(),
            Array.Empty<string>(),
            Array.Empty<string>());
        var manifestRoot = Path.Combine(paths.ManifestJobsRoot, jobId);
        paths.AssertOwned(manifestRoot);
        var matcher = new ProductionExcludeMatcher(configuration.Excludes);
        var manifest = ReconcileManifestStore.Publish(
            paths,
            manifestRoot,
            scope,
            ProductionManifestScanner.Enumerate(
                roots,
                matcher,
                cancellationToken,
                continueOnInvalidMeta: true),
            ManifestOptions);
        var receipt = new IndexWorkerManifestReceipt(
            IndexWorkerManifestReceipt.ExpectedSchema,
            ManifestInvariant.ComputeScopeHash(manifest.Descriptor.Scope),
            ManifestReconcilePlanner.ComputePlanHash(plan),
            HashFile(manifest.DescriptorPath),
            manifest.Descriptor.RecordCount,
            manifest.Descriptor.IndexedRecordCount,
            Complete: true,
            Failure: null);
        var request = new IndexWorkerRequest(
            IndexWorkerRequest.ExpectedSchema,
            jobId,
            Guid.NewGuid().ToString("D"),
            manifest.DescriptorPath,
            plan,
            receipt,
            roots.Select(value => value.Binding).ToArray(),
            attemptSettings,
            executionProfile,
            RequireCompleteCandidate: true)
        {
            WorkerLaunchId = workerLaunchId
        };
        request = request with { MemoryBudget = WorkerMemoryBudget.Capture(executionProfile,
            request.JobId, request.WorkerLaunchId, request.Generation, receipt.PlanHash) };
        if (request.MemoryBudget != null) request = request with { Schema = IndexWorkerRequest.MemorySchema };
        if (formalBase)
            request = request with { Schema = IndexWorkerRequest.FormalSchema,
                FormalBase = new IndexWorkerFormalBaseHandoff(configuration.ProjectId,
                    configuration.InstanceId, configuration.ConfigurationHash, Guid.NewGuid().ToString("D"),
                    new[] { "Material", "Animation" }, configuration.Roots.ToArray(), configuration.Excludes.ToArray(),
                    receipt.DescriptorSha256, receipt.ScopeHash) };
        jobTiming?.EnterWorkerLaunchHandoff();
        return await new IndexWorkerLauncher(paths, assemblyPath)
            .ExecuteAsync(request, cancellationToken, launchObserver, duplicateLaunchRejected)
            .ConfigureAwait(false);
    }

    public static RecoveredIndexWorkerResult ReadRecoveredResult(
        ProjectServicePaths paths,
        ExternalProjectConfiguration configuration,
        string commandId)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(configuration);
        ExternalControlProtocol.RequireUuidV4(commandId, nameof(commandId));
        configuration.Validate(paths.ProjectRoot);
        var jobId = "job-" + Guid.Parse(commandId).ToString("N");
        var workerPaths = new IndexWorkerPaths(paths, jobId);
        if (!File.Exists(workerPaths.RequestPath) || !File.Exists(workerPaths.ResultPath))
        {
            throw new ProjectServiceContractException(
                "index_worker_recovery_incomplete",
                "Recovered Index Worker control state requires both request and terminal result.");
        }

        var request = IndexWorkerProtocol.ReadRequest(paths, workerPaths.RequestPath);
        var result = IndexWorkerProtocol.ReadResult(paths, workerPaths.ResultPath);
        if (request.JobId != jobId || result.JobId != jobId ||
            result.Generation != request.Generation ||
            result.MemorySummary?.Budget != request.MemoryBudget ||
            request.AttemptSettings.ProjectId != configuration.ProjectId ||
            result.ManifestRecordCount != request.ManifestReceipt.RecordCount ||
            result.IndexedRecordCount != request.ManifestReceipt.IndexedRecordCount ||
            result.ProcessedRecordCount > result.ManifestRecordCount)
        {
            throw new ProjectServiceContractException(
                "index_worker_recovery_identity_mismatch",
                "Recovered Index Worker request or result does not belong to the claimed command.");
        }

        var manifest = ReconcileManifestStore.Open(
            paths,
            request.ManifestDescriptorPath,
            ManifestOptions);
        if (manifest.Descriptor.Scope.SettingsHash != configuration.ConfigurationHash ||
            request.ManifestReceipt.ScopeHash !=
                ManifestInvariant.ComputeScopeHash(manifest.Descriptor.Scope) ||
            request.ManifestReceipt.DescriptorSha256 !=
                IndexWorkerProtocol.ComputeSha256(manifest.DescriptorPath) ||
            request.ManifestReceipt.RecordCount != manifest.Descriptor.RecordCount ||
            request.ManifestReceipt.IndexedRecordCount != manifest.Descriptor.IndexedRecordCount)
        {
            throw new ProjectServiceContractException(
                "index_worker_recovery_configuration_mismatch",
                "Recovered Index Worker input does not match the current project configuration.");
        }

        result.DocumentRangeV4.ValidateAgainst(request.AttemptSettings);
        var lifecycle = new IndexLifecycleReceiptStore(paths, jobId).Read(configuration)
            ?? throw new ProjectServiceContractException(
                "index_lifecycle_receipt_missing",
                "Recovered Index Worker result has no durable lifecycle receipt.");
        if (lifecycle.Stage is not ("worker_launched" or "terminal") ||
            lifecycle.SuccessfulLaunchCount != 1 || lifecycle.MaximumConcurrentWorkers != 1 ||
            lifecycle.WorkerLaunchId != request.WorkerLaunchId)
        {
            throw new ProjectServiceContractException(
                lifecycle.WorkerLaunchId == request.WorkerLaunchId
                    ? "index_lifecycle_receipt_recovery_incomplete"
                    : "index_worker_launch_identity_mismatch",
                lifecycle.WorkerLaunchId == request.WorkerLaunchId
                    ? "Recovered Index Worker result lacks one durable Worker launch identity."
                    : "Recovered lifecycle evidence does not match the source-bound request identity.");
        }
        if (ObserveExecutionProfile(paths) != request.ExecutionProfile)
        {
            throw new ProjectServiceContractException(
                "index_worker_recovery_profile_mismatch",
                "Recovered Index Worker request does not match the active execution profile.");
        }

        if (request.FormalBase is { } formal)
        {
            if (formal.ProjectId != configuration.ProjectId || formal.InstanceId != configuration.InstanceId ||
                formal.ConfigHash != configuration.ConfigurationHash || result.FormalBase?.BuildEpoch != formal.BuildEpoch)
                throw new InvalidDataException("formal_base_recovery_binding_mismatch");
            var selected = ProductionProjectServiceHost.ObserveFormalGeneration(paths, configuration, CancellationToken.None);
            if (selected != result.ActiveGenerationAfter || result.Published && selected != result.Generation)
                throw new InvalidDataException("formal_base_recovery_publication_mismatch");
            return new RecoveredIndexWorkerResult(request, result, selected == null ? 0 :
                new FileInfo(Path.Combine(workerPaths.PublicationRoot, "generations", selected, "resdb.sqlite")).Length);
        }
        var active = new Aggregator.ImmutableGenerationPublisher(
            paths.RunRoot,
            workerPaths.PublicationRoot).ObserveActiveControl();
        if (result.State == IndexWorkerTerminalState.Published)
        {
            if (result.ActiveGenerationAfter != result.Generation ||
                active?.Generation != result.Generation ||
                active.CandidateStatus != result.CandidateStatus)
            {
                throw new ProjectServiceContractException(
                    "index_worker_recovery_publication_mismatch",
                    "Recovered published result does not match the active immutable generation.");
            }

        }
        else if (active?.Generation != result.ActiveGenerationAfter)
        {
            throw new ProjectServiceContractException(
                "index_worker_recovery_active_mismatch",
                "Recovered terminal result does not preserve the observed active generation.");
        }

        return new RecoveredIndexWorkerResult(request, result, active?.DatabaseBytes ?? 0);
    }

    public static IndexWorkerResult Failed(string code, string message, bool cancelled)
    {
        return new IndexWorkerResult(
            IndexWorkerResult.ExpectedSchema,
            "job-failed",
            Guid.NewGuid().ToString("D"),
            cancelled ? IndexWorkerTerminalState.Cancelled : IndexWorkerTerminalState.Failed,
            Published: false,
            code,
            message,
            CandidateStatus: null,
            ActiveGenerationBefore: null,
            ActiveGenerationAfter: null,
            ManifestRecordCount: 0,
            IndexedRecordCount: 0,
            ProcessedRecordCount: 0,
            IdentityCount: 0,
            ProviderAttemptCount: 0,
            FactCount: 0,
            MaximumParserConcurrency: 0,
            AggregatorWriterLoopCount: 0,
            AggregatorWriterConnectionCount: 0,
            AggregatorQueueHighWater: 0,
            AggregatorBackpressureWaitCount: 0,
            HeartbeatSequence: 0,
            RecoveredStagingCount: 0,
            ElapsedMilliseconds: 0,
            PeakWorkingSetBytes: 0,
            IndexWorkerV4AttemptSummary.Unpinned(),
            IndexWorkerPerformanceMetrics.Empty());
    }

    private static string HashFile(string path)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read | FileShare.Delete,
            64 * 1024,
            FileOptions.SequentialScan);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
}

internal sealed record ProductionSourceRoot(
    ManifestRootStamp Scope,
    IndexWorkerSourceRoot Binding);

internal static class ProductionSourceRootResolver
{
    public static IReadOnlyList<ProductionSourceRoot> Resolve(
        string projectRoot,
        ExternalProjectConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return Resolve(projectRoot, configuration.Roots);
    }

    public static IReadOnlyList<ProductionSourceRoot> Resolve(
        string projectRoot,
        IReadOnlyList<string> logicalRoots)
    {
        ArgumentNullException.ThrowIfNull(logicalRoots);
        return logicalRoots
            .Select(root => ResolveOne(projectRoot, root))
            .ToArray();
    }

    private static ProductionSourceRoot ResolveOne(string projectRoot, string logicalRoot)
    {
        var normalizedProject = Path.GetFullPath(projectRoot).TrimEnd('\\', '/');
        string physicalRoot;
        ManifestRootKind kind;
        if (logicalRoot == "Assets" || logicalRoot.StartsWith("Assets/", StringComparison.Ordinal))
        {
            physicalRoot = Path.Combine(
                normalizedProject,
                logicalRoot.Replace('/', Path.DirectorySeparatorChar));
            kind = ManifestRootKind.Assets;
        }
        else
        {
            (physicalRoot, kind) = ResolvePackage(normalizedProject, logicalRoot);
        }

        physicalRoot = Path.GetFullPath(physicalRoot).TrimEnd('\\', '/');
        if (!Directory.Exists(physicalRoot))
        {
            throw new ProjectServiceContractException(
                "source_root_missing",
                "A configured source root is unavailable.");
        }

        var token = ComputeResolutionToken(normalizedProject, logicalRoot, physicalRoot, kind);
        return new ProductionSourceRoot(
            new ManifestRootStamp(logicalRoot, kind, token),
            new IndexWorkerSourceRoot(
                logicalRoot,
                physicalRoot,
                kind,
                token,
                SyntheticFixture: false));
    }

    private static (string PhysicalRoot, ManifestRootKind Kind) ResolvePackage(
        string projectRoot,
        string logicalRoot)
    {
        var segments = logicalRoot.Split('/');
        if (segments.Length < 2)
        {
            throw new ProjectServiceContractException(
                "package_root_invalid",
                "A Package root must name one explicit package.");
        }

        var packageName = segments[1];
        var packageRelative = string.Join(
            Path.DirectorySeparatorChar.ToString(),
            segments.Skip(2));
        var projectPackage = Path.Combine(projectRoot, "Packages", packageName);
        if (Directory.Exists(projectPackage))
        {
            var dependency = ReadManifestDependency(projectRoot, packageName);
            var kind = dependency?.StartsWith("file:", StringComparison.OrdinalIgnoreCase) == true
                ? ManifestRootKind.LocalPackage
                : ManifestRootKind.EmbeddedPackage;
            return (Path.Combine(projectPackage, packageRelative), kind);
        }

        var version = ReadLockedPackageVersion(projectRoot, packageName);
        var cachePackage = Path.Combine(
            projectRoot,
            "Library",
            "PackageCache",
            packageName + "@" + version);
        return (
            Path.Combine(cachePackage, packageRelative),
            ManifestRootKind.RegistryPackage);
    }

    private static string? ReadManifestDependency(string projectRoot, string packageName)
    {
        var path = Path.Combine(projectRoot, "Packages", "manifest.json");
        using var document = JsonDocument.Parse(File.ReadAllBytes(path));
        return document.RootElement.TryGetProperty("dependencies", out var dependencies) &&
            dependencies.TryGetProperty(packageName, out var value) &&
            value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
    }

    private static string ReadLockedPackageVersion(string projectRoot, string packageName)
    {
        var path = Path.Combine(projectRoot, "Packages", "packages-lock.json");
        using var document = JsonDocument.Parse(File.ReadAllBytes(path));
        if (!document.RootElement.TryGetProperty("dependencies", out var dependencies) ||
            !dependencies.TryGetProperty(packageName, out var package) ||
            !package.TryGetProperty("version", out var version) ||
            version.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(version.GetString()))
        {
            throw new ProjectServiceContractException(
                "package_unavailable",
                "The selected Registry package is not resolved in packages-lock.json.");
        }

        return version.GetString()!;
    }

    private static string ComputeResolutionToken(
        string projectRoot,
        string logicalRoot,
        string physicalRoot,
        ManifestRootKind kind)
    {
        var relative = Path.GetRelativePath(projectRoot, physicalRoot).Replace('\\', '/');
        var value = logicalRoot + "\n" + kind + "\n" + relative;
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))
            .ToLowerInvariant();
    }
}

internal static partial class ProductionManifestScanner
{
    public static IEnumerable<ManifestRecord> Enumerate(
        IReadOnlyList<ProductionSourceRoot> roots,
        ProductionExcludeMatcher excludes,
        CancellationToken cancellationToken,
        bool continueOnInvalidMeta = false,
        Action<ProductionManifestReadObservation>? readObserver = null,
        bool excludeMissingAndConflictedMeta = false,
        Action<string>? conflictedMetaObserver = null,
        Action<string, string>? policyExclusionObserver = null)
    {
        foreach (var root in roots)
        {
            foreach (var path in EnumerateFiles(root, excludes, cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var logicalPath = ToLogicalPath(root, path);
                if (logicalPath.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                {
                    var sourcePath = path[..^5];
                    if (Directory.Exists(sourcePath) || File.Exists(sourcePath))
                    {
                        continue;
                    }

                    var meta = ReadMeta(path, cancellationToken, readObserver);
                    if (!meta.Success)
                    {
                        if (!continueOnInvalidMeta)
                        {
                            throw MetaFailure(meta);
                        }

                        yield return new ManifestRecord(
                            logicalPath[..^5],
                            root.Scope.LogicalRoot,
                            Guid: null,
                            StableReader.StableResourceClassPolicy.Classify(sourcePath),
                            ManifestRecordState.InvalidMeta,
                            SourceFingerprint: null,
                            MetaFingerprint: Fingerprint(path),
                            FailureCode: meta.FailureCode);
                        continue;
                    }

                    yield return new ManifestRecord(
                        logicalPath[..^5],
                        root.Scope.LogicalRoot,
                        meta.Identity!.Guid,
                        StableReader.StableResourceClassPolicy.Classify(sourcePath),
                        ManifestRecordState.OrphanMeta,
                        SourceFingerprint: null,
                        MetaFingerprint: Fingerprint(path));
                    continue;
                }

                var metaPath = path + ".meta";
                if (!File.Exists(metaPath))
                {
                    if (excludeMissingAndConflictedMeta)
                    {
                        continue;
                    }
                    var source = ObserveSource(path, cancellationToken, readObserver);
                    yield return new ManifestRecord(
                        logicalPath,
                        root.Scope.LogicalRoot,
                        Guid: null,
                        source.ResourceClass,
                        ManifestRecordState.MissingMeta,
                        source.Fingerprint,
                        MetaFingerprint: null);
                    continue;
                }

                var metaIdentity = ReadMeta(metaPath, cancellationToken, readObserver, excludeMissingAndConflictedMeta);
                if (!metaIdentity.Success)
                {
                    if (excludeMissingAndConflictedMeta && metaIdentity.RecognizedConflict)
                    {
                        conflictedMetaObserver?.Invoke(logicalPath);
                        continue;
                    }
                    if (excludeMissingAndConflictedMeta && metaIdentity.ProjectionOverflow)
                    {
                        policyExclusionObserver?.Invoke("meta_projection_overflow", logicalPath);
                        continue;
                    }
                    if (!continueOnInvalidMeta)
                    {
                        throw MetaFailure(metaIdentity);
                    }

                    var source = ObserveSource(path, cancellationToken, readObserver);
                    yield return new ManifestRecord(
                        logicalPath,
                        root.Scope.LogicalRoot,
                        Guid: null,
                        source.ResourceClass,
                        ManifestRecordState.InvalidMeta,
                        source.Fingerprint,
                        Fingerprint(metaPath),
                        FailureCode: metaIdentity.FailureCode);
                    continue;
                }

                var indexedSource = ObserveSource(path, cancellationToken, readObserver);
                yield return new ManifestRecord(
                    logicalPath,
                    root.Scope.LogicalRoot,
                    metaIdentity.Identity!.Guid,
                    indexedSource.ResourceClass,
                    ManifestRecordState.Indexed,
                    indexedSource.Fingerprint,
                    Fingerprint(metaPath),
                    MetaProjection: metaIdentity.Projection);
            }
        }
    }

    private static IEnumerable<string> EnumerateFiles(
        ProductionSourceRoot root,
        ProductionExcludeMatcher excludes,
        CancellationToken cancellationToken)
    {
        var stack = new Stack<IEnumerator<string>>();
        stack.Push(Directory.EnumerateFileSystemEntries(root.Binding.PhysicalRoot).GetEnumerator());
        try
        {
            while (stack.Count != 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var current = stack.Peek();
                if (!current.MoveNext())
                {
                    current.Dispose();
                    stack.Pop();
                    continue;
                }

                var path = current.Current;
                var attributes = File.GetAttributes(path);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    throw new ProjectServiceContractException(
                        "source_reparse_boundary",
                        "A configured source root contains a reparse point.");
                }

                var logical = ToLogicalPath(root, path);
                if (excludes.IsExcluded(logical))
                {
                    continue;
                }

                if ((attributes & FileAttributes.Directory) != 0)
                {
                    stack.Push(Directory.EnumerateFileSystemEntries(path).GetEnumerator());
                }
                else
                {
                    yield return path;
                }
            }
        }
        finally
        {
            while (stack.Count != 0)
            {
                stack.Pop().Dispose();
            }
        }
    }

    private static string ToLogicalPath(ProductionSourceRoot root, string physicalPath)
    {
        var relative = Path.GetRelativePath(root.Binding.PhysicalRoot, physicalPath)
            .Replace('\\', '/');
        return LogicalPath.NormalizeRelative(root.Scope.LogicalRoot + "/" + relative);
    }

    private static SourceScanObservation ObserveSource(
        string path,
        CancellationToken cancellationToken,
        Action<ProductionManifestReadObservation>? readObserver,
        StartupPrefixDiagnostics? diagnostics = null)
    {
        long fingerprintTicks = 0, prefixTicks = 0, fingerprints = 0, opens = 0, reads = 0;
        var yaml = false; var classified = false; var captured = 0;
        try
        {
#if RESDB_PROVIDER_VALIDATION_HARNESS
        using var attribution = PreparationAttributionProfile.Start("source_prefix_classification");
#endif
        var clock = diagnostics == null ? 0 : Stopwatch.GetTimestamp();
        fingerprints++;
        ManifestFileFingerprint before;
        try { before = Fingerprint(path); }
        finally { if (diagnostics != null) fingerprintTicks += Stopwatch.GetTimestamp() - clock; }
        var extensionClass = StableReader.StableResourceClassPolicy.Classify(path);
        classified = true;
        if (!string.Equals(extensionClass, "yaml_candidate", StringComparison.Ordinal))
        {
            return new SourceScanObservation(before, extensionClass);
        }

        yaml = true;
        var prefixLength = checked((int)Math.Min(
            before.Length,
            StableReader.StableResourceClassPolicy.BinaryEvidencePrefixBytes));
        var prefix = prefixLength == 0 ? Array.Empty<byte>() : new byte[prefixLength];
        cancellationToken.ThrowIfCancellationRequested();
        clock = diagnostics == null ? 0 : Stopwatch.GetTimestamp();
        opens++;
        try
        {
            using (var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                StableReader.StableResourceClassPolicy.BinaryEvidencePrefixBytes,
                FileOptions.SequentialScan))
            {
                while (captured < prefix.Length)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    reads++;
                    var count = stream.Read(prefix, captured, prefix.Length - captured);
                    if (count == 0)
                    {
                        break;
                    }

                    captured += count;
                }

                if (captured != prefix.Length)
                {
                    throw new ProjectServiceContractException(
                        "source_changed_during_scan",
                        "A source file changed during bounded classification evidence capture.");
                }
            }
        }
        finally
        {
            if (diagnostics != null) prefixTicks += Stopwatch.GetTimestamp() - clock;
            readObserver?.Invoke(new ProductionManifestReadObservation("source", captured));
        }

        cancellationToken.ThrowIfCancellationRequested();
        clock = diagnostics == null ? 0 : Stopwatch.GetTimestamp();
        fingerprints++;
        ManifestFileFingerprint after;
        try { after = Fingerprint(path); }
        finally { if (diagnostics != null) fingerprintTicks += Stopwatch.GetTimestamp() - clock; }
        if (before != after)
        {
            throw new ProjectServiceContractException(
                "source_changed_during_scan",
                "A source file changed while bounded classification evidence was captured.");
        }

        return new SourceScanObservation(
            before,
            StableReader.StableResourceClassPolicy.Classify(path, prefix));
        }
        finally
        {
            if (diagnostics != null) diagnostics.AddPreparation(new(SourceFingerprintTicks: fingerprintTicks,
                SourcePrefixOpenReadCloseTicks: prefixTicks, YamlPrefixEntries: yaml ? 1 : 0,
                NonPrefixEntries: classified && !yaml ? 1 : 0, FingerprintCalls: fingerprints, PrefixOpenCalls: opens,
                PrefixReadCalls: reads, PrefixBytes: captured));
        }
    }

    private static MetaScanResult ReadMeta(
        string path,
        CancellationToken cancellationToken,
        Action<ProductionManifestReadObservation>? readObserver,
        bool createProjection = false,
        StartupPrefixDiagnostics? diagnostics = null)
    {
        using var acquisitionCost = diagnostics?.Measure("collection.cost.meta_acquisition", cpu: false);
#if RESDB_PROVIDER_VALIDATION_HARNESS
        using var acquisition = PreparationAttributionProfile.Start("meta_acquisition");
#endif
        var detailClock = diagnostics == null ? 0 : Stopwatch.GetTimestamp();
        long leaseTicks=0, fingerprintTicks=0, bufferTicks=0, fingerprints=0;
        var detailAdded=false;
        void AddDetail()
        {
            if (detailAdded || diagnostics == null) return;
            detailAdded=true;
            diagnostics.AddPreparation(new(LeaseOpenAndInitialIdentityTicks: leaseTicks,
                MetaFingerprintBeforeAfterTicks: fingerprintTicks, BoundedBufferReadTicks: bufferTicks,
                FingerprintCalls: fingerprints));
        }
        try
        {
        using var identityLease = OpenLease();
        StableReader.StrongFileIdentityLease? OpenLease()
        {
            try { return createProjection ? new StableReader.StableFileReader().OpenStrongIdentityLease(path, cancellationToken) : null; }
            finally { if (diagnostics != null) leaseTicks = Stopwatch.GetTimestamp() - detailClock; }
        }
#if RESDB_PROVIDER_VALIDATION_HARNESS
        PreparationWriterHarnessControl.MetaAcquisition.Value?.Invoke(path, identityLease);
#endif
        var before = AcquisitionFingerprint();
        if (before.Length > ProductionIndexJob.MaximumMetaBytesForScanner)
        {
            readObserver?.Invoke(new ProductionManifestReadObservation("meta", 0));
            acquisitionCost?.Complete();
            return MetaScanResult.Failed(
                "meta_input_too_large",
                "A .meta file exceeds the bounded scanner input limit.");
        }

        StableReader.MetaParseResult? parsed = null;
        byte[]? content = null;
        long bytesRead = 0;
        cancellationToken.ThrowIfCancellationRequested();
        detailClock = diagnostics == null ? 0 : Stopwatch.GetTimestamp();
        try
        {
            using (var stream = identityLease == null ? new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                64 * 1024,
                FileOptions.SequentialScan) : null)
            {
                var contentStream = identityLease?.ContentStream ?? stream!;
#if RESDB_PROVIDER_VALIDATION_HARNESS
                PreparationWriterHarnessControl.MetaContentStreamAcquired.Value?.Invoke(path, contentStream, identityLease != null);
#endif
                content = new byte[checked((int)before.Length)];
                try
                {
                    while (bytesRead < content.Length)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var read = contentStream.Read(content, checked((int)bytesRead),
                            content.Length - checked((int)bytesRead));
                        if (read == 0)
                        {
                            break;
                        }
                        bytesRead += read;
                    }
                }
                finally
                {
                    bytesRead = contentStream.Position;
                }

                if (bytesRead != before.Length)
                {
                    throw new ProjectServiceContractException(
                        "meta_changed_during_scan",
                        "A .meta file was not completely consumed during Manifest observation.");
                }
            }
        }
        finally
        {
            if (diagnostics != null) bufferTicks = Stopwatch.GetTimestamp() - detailClock;
            readObserver?.Invoke(new ProductionManifestReadObservation("meta", bytesRead));
        }

        if (before != AcquisitionFingerprint())
        {
            throw new ProjectServiceContractException(
                "meta_changed_during_scan",
                "A .meta file changed while the Manifest was being observed.");
        }

        var captured = content ?? throw new InvalidOperationException(
            "The .meta scanner returned no bounded content.");
        AddDetail();
        acquisitionCost?.Complete();
        acquisitionCost?.Dispose();
#if RESDB_PROVIDER_VALIDATION_HARNESS
        acquisition?.Dispose();
        using var decodeProjection = PreparationAttributionProfile.Start("meta_decode_parse_projection");
#endif
        ManifestFileFingerprint AcquisitionFingerprint()
        {
            var clock = diagnostics == null ? 0 : Stopwatch.GetTimestamp();
            if (diagnostics != null) fingerprints++;
            try { return Fingerprint(path); }
            finally { if (diagnostics != null) fingerprintTicks += Stopwatch.GetTimestamp() - clock; }
        }
        using var parseCost = diagnostics?.Measure("collection.cost.meta_decode_parse", cpu: false);
        if (IsRecognizedMetaConflict(captured))
        {
            parseCost?.Complete();
            return new MetaScanResult(
                Identity: null,
                FailureCode: SourceEpochWorkerFastHandoff.ConflictedMetaReason,
                FailureMessage: "A .meta file contains a recognized version-control conflict.",
                RecognizedConflict: true);
        }
        using (var parsedStream = new MemoryStream(captured, writable: false))
        {
            parsed = new StableReader.MetaYamlAdapter().Parse(parsedStream);
        }
        var parsedResult = parsed ?? throw new InvalidOperationException(
            "The .meta parser returned no result.");
        parseCost?.Complete();
        parseCost?.Dispose();
        if (!parsedResult.Success || parsedResult.Identity == null)
        {
            return MetaScanResult.Failed(
                parsedResult.Outcome,
                parsedResult.Message ?? "A .meta file failed structured parsing.");
        }

        if (!createProjection) return MetaScanResult.Passed(parsedResult.Identity, null);
        using var identityCost = diagnostics?.Measure("collection.cost.meta_final_identity", cpu: false);
        var capturedIdentity = identityLease!.Validate(cancellationToken);
        identityCost?.Complete();
        identityCost?.Dispose();
        using var projectionCost = diagnostics?.Measure("collection.cost.meta_projection_hash", cpu: false);
        ManifestMetaProjection projection;
        try
        {
            projection = new ManifestMetaProjection(
                parsedResult.Identity.Guid,
                Convert.ToHexString(SHA256.HashData(captured)).ToLowerInvariant(),
                captured.LongLength,
                parsedResult.Identity.ExternalObjects.Select(value =>
                    new ManifestExternalObjectProjection(
                        value.TargetGuid,
                        value.TargetFileId,
                        value.SerializedType,
                        value.FirstType,
                        value.FirstAssembly,
                        value.FirstName,
                        value.SourceLine,
                        value.SourceColumn)).ToArray(),
                StableReader.StrongIdentityEvidence.ComputeDigest(capturedIdentity)).Validate();
        }
        catch (ProjectServiceContractException exception) when (
            string.Equals(exception.Code, "meta_projection_overflow", StringComparison.Ordinal))
        {
            projectionCost?.Complete();
            return MetaScanResult.ProjectionOverflowResult(exception.Message);
        }

        projectionCost?.Complete();
        return parsedResult.Success && parsedResult.Identity != null
            ? MetaScanResult.Passed(parsedResult.Identity, projection)
            : MetaScanResult.Failed(
                parsedResult.Outcome,
                parsedResult.Message ?? "A .meta file failed structured parsing.");
        }
        finally { AddDetail(); }
    }

    private static bool IsRecognizedMetaConflict(byte[] content)
    {
        // A recognized sequence necessarily contains this ASCII marker. Avoid
        // an extra full UTF-8 decode/normalization/line array on ordinary input.
        // Strict decoding and structured validation still belong to MetaYamlAdapter.
        if (content.AsSpan().IndexOf("<<<<<<< "u8) < 0) return false;
#if RESDB_PROVIDER_VALIDATION_HARNESS
        PreparationWriterHarnessControl.ConflictTextMaterialized.Value?.Invoke();
#endif
        string text;
        try
        {
            text = new UTF8Encoding(false, true).GetString(content);
        }
        catch (DecoderFallbackException)
        {
            return false;
        }

        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n').Split('\n');
        var start = Array.FindIndex(lines, line => line.StartsWith("<<<<<<< ",
            StringComparison.Ordinal));
        var separator = start < 0 ? -1 : Array.FindIndex(
            lines, start + 1, line => line == "=======");
        var end = separator < 0 ? -1 : Array.FindIndex(
            lines, separator + 1, line => line.StartsWith(">>>>>>> ",
                StringComparison.Ordinal));
        if (start < 0 || separator <= start + 1 || end <= separator + 1)
        {
            return false;
        }

        var left = FindConflictGuid(lines, start + 1, separator);
        var right = FindConflictGuid(lines, separator + 1, end);
        return left != null && right != null && !string.Equals(left, right,
            StringComparison.Ordinal);
    }

    private static string? FindConflictGuid(string[] lines, int start, int end)
    {
        for (var index = start; index < end; index++)
        {
            const string prefix = "guid: ";
            if (lines[index].StartsWith(prefix, StringComparison.Ordinal))
            {
                var value = lines[index][prefix.Length..];
                if (value.Length == 32 && value.All(character =>
                        character is >= '0' and <= '9' or >= 'a' and <= 'f'))
                {
                    return value;
                }
            }
        }
        return null;
    }

    private static ProjectServiceContractException MetaFailure(MetaScanResult result)
    {
        return new ProjectServiceContractException(
            result.FailureCode ?? "invalid_meta",
            result.FailureMessage ?? "A .meta file failed structured parsing.");
    }

    private static ManifestFileFingerprint Fingerprint(string path)
    {
        var info = new FileInfo(path);
        info.Refresh();
        if (!info.Exists || info.LastWriteTimeUtc.Ticks <= 0)
        {
            throw new ProjectServiceContractException(
                "manifest_file_unavailable",
                "A source file disappeared during Manifest observation.");
        }

        return new ManifestFileFingerprint(
            info.Length,
            info.LastWriteTimeUtc.Ticks,
            StableFileIdentity: null);
    }

    private sealed record MetaScanResult(
        StableReader.MetaIdentity? Identity,
        string? FailureCode,
        string? FailureMessage,
        bool RecognizedConflict = false,
        ManifestMetaProjection? Projection = null,
        bool ProjectionOverflow = false)
    {
        public bool Success => Identity != null;

        public static MetaScanResult Passed(
            StableReader.MetaIdentity identity,
            ManifestMetaProjection? projection) =>
            new(identity, FailureCode: null, FailureMessage: null, Projection: projection);

        public static MetaScanResult Failed(string code, string message) =>
            new(Identity: null, FailureCode: code, FailureMessage: message);

        public static MetaScanResult ProjectionOverflowResult(string message) =>
            new(Identity: null, FailureCode: "meta_projection_overflow",
                FailureMessage: message, ProjectionOverflow: true);
    }

    private sealed record SourceScanObservation(
        ManifestFileFingerprint Fingerprint,
        string ResourceClass);
}

internal readonly record struct ProductionManifestReadObservation(
    string ContentKind,
    long BytesRead);

internal sealed record RecoveredIndexWorkerResult(
    IndexWorkerRequest Request,
    IndexWorkerResult Result,
    long ActiveDatabaseBytes);

internal sealed class ProductionExcludeMatcher
{
    private readonly EditorCoverageMatcher matcher;

    public ProductionExcludeMatcher(IReadOnlyList<string> rules)
    {
        matcher = new EditorCoverageMatcher(rules);
    }

    public bool IsExcluded(string logicalPath)
    {
        return matcher.IsExcluded(LogicalPath.NormalizeRelative(logicalPath));
    }
}
