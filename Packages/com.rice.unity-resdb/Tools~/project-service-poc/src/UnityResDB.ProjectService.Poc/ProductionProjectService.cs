using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Aggregator = Rice.UnityResDB.FactAggregator;
using QueryTransport = Rice.UnityResDB.QueryTransport;
using StableReader = Rice.UnityResDB.StableReader;
using EditorCoverageMatcher = RiceWithoutIce.UnityResDB.Editor.UnityResDBCoverageExclusionMatcher;

namespace Rice.UnityResDB.ProjectService;

public static class ProjectServiceRuntime
{
    public static int RunProjectionRouteEvidencePlan(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        return ProjectionRouteEvidencePlanningCommand.Run(args);
    }

    public static Task<int> RunHostAsync(
        string projectRoot,
        CancellationToken cancellationToken = default,
        bool recoverPublishedCommand = false)
    {
        return ProductionProjectServiceHost.RunAsync(
            projectRoot,
            cancellationToken,
            recoverPublishedCommand: recoverPublishedCommand);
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
            _ = new ExternalControlStore(paths).ReadFormalConfiguration();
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
        bool recoverPublishedCommand = false)
    {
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
        ServiceIndexJobTimingSession? jobTiming = null)
    {
        var jobId = "job-" + Guid.Parse(commandId).ToString("N");
        var workerPaths = new IndexWorkerPaths(paths, jobId);
        jobTiming?.EnterManifestBuild();
        if (File.Exists(workerPaths.ResultPath))
        {
            return ReadRecoveredResult(paths, configuration, commandId).Result;
        }

        if (File.Exists(workerPaths.RequestPath))
        {
            throw new ProjectServiceContractException(
                "index_worker_recovery_pending",
                "A recovered Index Worker request has no terminal result yet.");
        }

        var executionProfile = ObserveExecutionProfile(paths);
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
