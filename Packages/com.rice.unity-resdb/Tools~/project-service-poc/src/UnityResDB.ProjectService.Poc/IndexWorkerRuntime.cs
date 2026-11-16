using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Aggregator = Rice.UnityResDB.FactAggregator;
using StableReader = Rice.UnityResDB.StableReader;
using YamlProvider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class YamlResourceCostExperiment
{
    public static bool LegacyCheckpointSampling { get; set; }
}

internal static class IndexWorkerSourceEvidence
{
    public const string FullRebuildRequired = "source_evidence_full_rebuild_required";

    public static void RequireCompatibleBaseline(
        Aggregator.PublishedGeneration? active,
        ManifestReconcileMode mode)
    {
        if (active?.StagingSchema == Aggregator.AggregatorDatabase.LegacySchemaIdentity &&
            mode != ManifestReconcileMode.Full)
        {
            throw new IndexWorkerContractException(
                FullRebuildRequired,
                "A v4 generation cannot be used as a v5 incremental baseline.");
        }
    }
}

internal sealed class IndexWorkerLauncher
{
    private readonly ProjectServicePaths projectPaths;
    private readonly string assemblyPath;

    public IndexWorkerLauncher(ProjectServicePaths projectPaths, string assemblyPath)
    {
        this.projectPaths = projectPaths ?? throw new ArgumentNullException(nameof(projectPaths));
        ArgumentException.ThrowIfNullOrWhiteSpace(assemblyPath);
        this.assemblyPath = Path.GetFullPath(assemblyPath);
        if (!File.Exists(this.assemblyPath))
        {
            throw new FileNotFoundException("Index Worker assembly is missing.", this.assemblyPath);
        }
    }

    public async Task<IndexWorkerResult> ExecuteAsync(
        IndexWorkerRequest request,
        CancellationToken cancellationToken = default,
        Action<IndexWorkerLaunchObservation>? launchObserver = null,
        Action? duplicateLaunchRejected = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.WorkerLaunchId.Length == 0)
        {
            if (projectPaths.IsProduction)
            {
                throw new IndexWorkerContractException(
                    "index_worker_launch_identity_missing",
                    "Production Index Worker requests require a source-bound launch identity.");
            }

            request = request with
            {
                WorkerLaunchId = IndexWorkerProtocol.DeriveValidationLaunchId(request.JobId)
            };
        }
        request.Validate(projectPaths);
        cancellationToken.ThrowIfCancellationRequested();
        var paths = new IndexWorkerPaths(projectPaths, request.JobId);
        IndexWorkerDiskSpace.RequireAvailable(
            paths.CandidateDatabasePath,
            request.Limits.MinimumLaunchDiskBytes,
            "resource_launch_disk",
            "Index Worker launch disk reserve is below the selected profile.");
        Directory.CreateDirectory(paths.WorkerRoot);
        Directory.CreateDirectory(paths.ControlRoot);

        FileStream launchLock;
        try
        {
            launchLock = new FileStream(
                paths.LaunchLockPath,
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
            IndexWorkerProtocol.WriteRequest(projectPaths, request);
            var startInfo = CreateStartInfo(paths.RequestPath);
            using var process = Process.Start(startInfo) ?? throw new IndexWorkerContractException(
                "index_worker_start_failed",
                "The Index Worker child process could not be created.");
            var processStartUtcTicks = process.StartTime.ToUniversalTime().Ticks;
            try
            {
                launchObserver?.Invoke(new IndexWorkerLaunchObservation(
                    request.WorkerLaunchId,
                    process.Id,
                    processStartUtcTicks));
            }
            catch
            {
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill(entireProcessTree: true);
                    }
                }
                catch (InvalidOperationException) when (process.HasExited)
                {
                }

                throw;
            }
            var stopwatch = Stopwatch.StartNew();
            var cancellationDeadline = new IndexWorkerCancellationDeadline(
                request.Limits.CancellationGraceMilliseconds);
            while (!process.HasExited)
            {
                var elapsed = stopwatch.ElapsedMilliseconds;
                var workerCancellationRequested = ReadWorkerCancellationRequested(
                    paths.StatusPath,
                    request.JobId);
                if (cancellationDeadline.Observe(
                    cancellationToken.IsCancellationRequested || workerCancellationRequested,
                    elapsedLimitReached: false,
                    elapsed))
                {
                    WriteCancellationSignal(paths.CancelPath);
                }

                if (cancellationDeadline.IsExpired(elapsed))
                {
                    try
                    {
                        process.Kill(entireProcessTree: true);
                    }
                    catch (InvalidOperationException) when (process.HasExited)
                    {
                    }

                    await process.WaitForExitAsync().ConfigureAwait(false);
                    throw new IndexWorkerContractException(
                        "index_worker_cancellation_grace_exceeded",
                        "Index Worker ignored cancellation beyond its profile grace period.");
                }

                await Task.Delay(25).ConfigureAwait(false);
                process.Refresh();
            }

            await process.WaitForExitAsync().ConfigureAwait(false);
            if (!File.Exists(paths.ResultPath))
            {
                throw new IndexWorkerContractException(
                    "index_worker_result_missing_after_launch",
                    $"Index Worker exited with code {process.ExitCode} without a terminal result.");
            }

            IndexWorkerStatus status;
            try
            {
                status = IndexWorkerProtocol.ReadStatus(projectPaths, paths.StatusPath);
            }
            catch (Exception exception) when (
                exception is IOException or ProjectServiceContractException)
            {
                throw new IndexWorkerContractException(
                    "index_worker_launch_identity_mismatch",
                    "Index Worker durable status is missing or unreadable after launch.",
                    exception);
            }

            if (status.JobId != request.JobId ||
                status.LaunchId != request.WorkerLaunchId ||
                status.ProcessId != process.Id ||
                status.ProcessStartUtcTicks != processStartUtcTicks)
            {
                throw new IndexWorkerContractException(
                    "index_worker_launch_identity_mismatch",
                    "Index Worker durable status does not match the launched Worker.");
            }

            var result = IndexWorkerProtocol.ReadResult(projectPaths, paths.ResultPath);
            if (!string.Equals(result.JobId, request.JobId, StringComparison.Ordinal) ||
                !string.Equals(result.Generation, request.Generation, StringComparison.Ordinal) ||
                result.MemorySummary?.Budget != request.MemoryBudget)
            {
                throw new IndexWorkerContractException(
                    "index_worker_result_identity_mismatch",
                    "Index Worker result does not belong to the launched request.");
            }

            result.DocumentRangeV4.ValidateAgainst(request.AttemptSettings);

            return result;
        }
    }

    private bool ReadWorkerCancellationRequested(string statusPath, string jobId)
    {
        if (!File.Exists(statusPath))
        {
            return false;
        }

        try
        {
            var status = IndexWorkerProtocol.ReadStatus(projectPaths, statusPath);
            return string.Equals(status.JobId, jobId, StringComparison.Ordinal) &&
                status.CancellationRequested;
        }
        catch (Exception exception) when (
            exception is IOException or ProjectServiceContractException)
        {
            return false;
        }
    }

    private ProcessStartInfo CreateStartInfo(string requestPath)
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
            WorkingDirectory = projectPaths.ProjectRoot
        };
        if (string.Equals(
                Path.GetFileNameWithoutExtension(processPath),
                "dotnet",
                StringComparison.OrdinalIgnoreCase))
        {
            startInfo.ArgumentList.Add(assemblyPath);
        }

        startInfo.ArgumentList.Add("worker");
        startInfo.ArgumentList.Add("--project-root");
        startInfo.ArgumentList.Add(projectPaths.ProjectRoot);
        startInfo.ArgumentList.Add("--mode");
        startInfo.ArgumentList.Add(projectPaths.IsProduction ? "production" : "poc");
        if (!projectPaths.IsProduction)
        {
            startInfo.ArgumentList.Add("--run-id");
            startInfo.ArgumentList.Add(Path.GetFileName(projectPaths.RunRoot));
        }

        startInfo.ArgumentList.Add("--request");
        startInfo.ArgumentList.Add(requestPath);
        return startInfo;
    }

    private void WriteCancellationSignal(string path)
    {
        projectPaths.AssertOwned(path);
        if (File.Exists(path))
        {
            return;
        }

        try
        {
            using var stream = new FileStream(
                path,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.Read);
            stream.Write("cancel\n"u8);
            stream.Flush(flushToDisk: true);
        }
        catch (IOException) when (File.Exists(path))
        {
        }
    }
}

internal sealed record IndexWorkerRuntimeMetricsSnapshot(
    long ProcessedRecordCount,
    long IdentityCount,
    long ProviderAttemptCount,
    int MaximumParserConcurrency,
    long StableReaderSourceReadBytes,
    long StableReaderSourceReadMicroseconds,
    long StableReaderMetaReadBytes,
    long StableReaderMetaReadMicroseconds,
    long OrdinaryProviderSourceReadBytes,
    long OrdinaryProviderSourceReadMicroseconds,
    long OrdinaryProviderAttemptCount,
    long OrdinaryProviderExecutionMicroseconds,
    long OrdinaryProviderBridgePublicationMicroseconds,
    Aggregator.AggregatorRuntimeMetrics Aggregator,
    long CorrectnessCheckCount,
    long CorrectnessCheckMicroseconds,
    bool CollectionEnabled,
    long StableReaderSourceReadCount,
    long StableReaderMetaReadCount,
    long CandidateBuildElapsedTicks,
    long CandidateBuildInclusiveMicroseconds,
    IReadOnlyList<CandidateCostRoute> Routes)
{
    public CandidatePhaseAttribution? PhaseAttribution { get; init; }
    public ManifestPreparationCost? ManifestPreparation { get; init; }
    public long SourceReadCount => StableReaderSourceReadCount + OrdinaryProviderAttemptCount;
    public long MetaReadCount => StableReaderMetaReadCount;

    public static IndexWorkerRuntimeMetricsSnapshot Empty() => new(
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        new Aggregator.AggregatorRuntimeMetrics(
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0),
        0, 0,
        false, 0, 0, 0, 0, Array.Empty<CandidateCostRoute>());

    public IndexWorkerPerformanceMetrics ToPerformance(
        IndexWorkerHeartbeatMetrics heartbeat)
    {
        return new IndexWorkerPerformanceMetrics(
            StableReaderSourceReadBytes,
            StableReaderSourceReadMicroseconds,
            StableReaderMetaReadBytes,
            StableReaderMetaReadMicroseconds,
            OrdinaryProviderSourceReadBytes,
            OrdinaryProviderSourceReadMicroseconds,
            OrdinaryProviderAttemptCount,
            OrdinaryProviderExecutionMicroseconds,
            OrdinaryProviderBridgePublicationMicroseconds,
            Aggregator.WriterOperationCount,
            Aggregator.WriterOperationMicroseconds,
            Aggregator.TransactionCount,
            Aggregator.CommitCount,
            heartbeat.UpdateCount,
            heartbeat.DurableWriteCount,
            heartbeat.DurableWriteMicroseconds);
    }
}

internal sealed class IndexWorkerRuntimeMetrics
{
    internal AsyncLocal<StartupRouteWork?>? DiagnosticRouteWork;
    internal void RecordDiagnosticFacts(long count)
    { if (DiagnosticRouteWork?.Value is { } work) work.Facts += count; }
    internal void RecordProviderDiagnostics(
        YamlProvider.UnityYamlProviderDiagnosticsSnapshot? diagnostics)
    {
        if (diagnostics == null || DiagnosticRouteWork?.Value is not { } work) return;
        work.ParserEventCount += diagnostics.ParserEventCount;
        work.ScalarCount += diagnostics.ScalarCount;
        work.ProjectedEventCount += diagnostics.ProjectedEventCount;
        work.SuppressedEventCount += diagnostics.SuppressedEventCount;
        work.ReferenceCandidateFieldCount += diagnostics.ReferenceCandidateFieldCount;
        work.DocumentCount += diagnostics.DocumentCount;
        work.ClassIds = diagnostics.ClassIds;
        work.ClassIdsTruncated |= diagnostics.ClassIdsTruncated;
    }
    internal void MarkDiagnosticFactsPartial()
    { if (DiagnosticRouteWork?.Value is { } work) work.FactsPartial = true; }
    internal Action? OrdinaryProviderCompletedObserver;
    internal void ObserveOrdinaryProviderCompleted()
    {
        try { Interlocked.Exchange(ref OrdinaryProviderCompletedObserver, null)?.Invoke(); }
        catch { } // Opt-in observational instrumentation cannot fail the provider.
    }
    public CandidatePhaseAttributionMetrics PhaseAttribution { get; }
    public ManifestPreparationMeasurement ManifestPreparation { get; }
    private long processedRecordCount;
    private long identityCount;
    private long providerAttemptCount;
    private int activeParserCount;
    private int maximumParserConcurrency;
    private long stableReaderSourceReadBytes;
    private long stableReaderSourceReadMicroseconds;
    private long stableReaderMetaReadBytes;
    private long stableReaderMetaReadMicroseconds;
    private long ordinaryProviderSourceReadBytes;
    private long ordinaryProviderSourceReadMicroseconds;
    private long ordinaryProviderAttemptCount;
    private long ordinaryProviderExecutionMicroseconds;
    private long ordinaryProviderBridgePublicationMicroseconds;
    private long correctnessCheckCount;
    private long correctnessCheckStopwatchTicks;
    private long stableReaderSourceReadCount;
    private long stableReaderMetaReadCount;
    private readonly bool collectionEnabled;
    private long candidateBuildStarted;
    private long candidateBuildElapsedTicks;
    private long candidateBuildInclusiveMicroseconds;
    private readonly RouteAccumulator[] routeAccumulators =
    {
        new(IndexWorkerProductionRouteOwners.IdentityOnly),
        new(IndexWorkerProductionRouteOwners.OrdinaryYaml),
        new(IndexWorkerProductionRouteOwners.LargeYamlV4),
        new(IndexWorkerProductionRouteOwners.DeferredLargeYaml)
    };
    private Aggregator.SingleWriterFactAggregator? aggregator;

    public IndexWorkerRuntimeMetrics(bool collectionEnabled = true)
    {
        PhaseAttribution = new CandidatePhaseAttributionMetrics(collectionEnabled);
        ManifestPreparation = new ManifestPreparationMeasurement(collectionEnabled);
        this.collectionEnabled = collectionEnabled;
    }

    public long IdentityCount => Interlocked.Read(ref identityCount);
    internal IndexWorkerFormalBuildState? FormalBuild;

    public void AttachAggregator(Aggregator.SingleWriterFactAggregator value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (Interlocked.CompareExchange(ref aggregator, value, null) != null)
        {
            throw new InvalidOperationException("Index Worker metrics already have an Aggregator.");
        }
    }

    public void ParserStarted()
    {
        var concurrent = Interlocked.Increment(ref activeParserCount);
        UpdateMaximum(ref maximumParserConcurrency, concurrent);
    }

    public void ParserStopped()
    {
        Interlocked.Decrement(ref activeParserCount);
    }

    public long RecordProcessed()
    {
        return Interlocked.Increment(ref processedRecordCount);
    }

    public void RecordIdentity()
    {
        Interlocked.Increment(ref identityCount);
    }

    public void RecordProviderAttempt()
    {
        if (DiagnosticRouteWork?.Value is { } work) work.Attempts++;
        Interlocked.Increment(ref providerAttemptCount);
    }

    public void RecordStableReader(StableReader.ReadTelemetrySnapshot telemetry)
    {
        ArgumentNullException.ThrowIfNull(telemetry);
        long sourceBytes = 0;
        long sourceMicroseconds = 0;
        long metaBytes = 0;
        long metaMicroseconds = 0;
        foreach (var pass in telemetry.Passes)
        {
            if (pass.Stage == "source" ||
                pass.Stage.StartsWith("pair_source", StringComparison.Ordinal))
            {
                sourceBytes = checked(sourceBytes + pass.BytesRead);
                sourceMicroseconds = checked(sourceMicroseconds + pass.ReadHashMicroseconds);
                Interlocked.Increment(ref stableReaderSourceReadCount);
            }
            else if (pass.Stage == "meta" ||
                pass.Stage.StartsWith("pair_meta", StringComparison.Ordinal))
            {
                metaBytes = checked(metaBytes + pass.BytesRead);
                metaMicroseconds = checked(metaMicroseconds + pass.ReadHashMicroseconds);
                Interlocked.Increment(ref stableReaderMetaReadCount);
            }
        }

        if (DiagnosticRouteWork?.Value is { } work)
        { work.ReadBytes += sourceBytes; work.SourceReadMicroseconds += sourceMicroseconds; }
        Interlocked.Add(ref stableReaderSourceReadBytes, sourceBytes);
        Interlocked.Add(ref stableReaderSourceReadMicroseconds, sourceMicroseconds);
        Interlocked.Add(ref stableReaderMetaReadBytes, metaBytes);
        Interlocked.Add(ref stableReaderMetaReadMicroseconds, metaMicroseconds);
    }

    public void RecordStableReaderMeta(StableReader.StableReadResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        long bytes = 0;
        long microseconds = 0;
        foreach (var pass in result.Passes)
        {
            bytes = checked(bytes + pass.BytesRead);
            microseconds = checked(microseconds + pass.ElapsedMicroseconds);
            Interlocked.Increment(ref stableReaderMetaReadCount);
        }

        Interlocked.Add(ref stableReaderMetaReadBytes, bytes);
        Interlocked.Add(ref stableReaderMetaReadMicroseconds, microseconds);
    }

    public void RecordOrdinaryProviderSourceRead(long bytes, long microseconds)
    {
        if (bytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bytes));
        }

        if (microseconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(microseconds));
        }

        if (DiagnosticRouteWork?.Value is { } work)
        { work.ReadBytes += bytes; work.SourceReadMicroseconds += microseconds; }
        Interlocked.Add(ref ordinaryProviderSourceReadBytes, bytes);
        Interlocked.Add(ref ordinaryProviderSourceReadMicroseconds, microseconds);
    }

    public void RecordOrdinaryProviderAttemptStarted()
    {
        Interlocked.Increment(ref ordinaryProviderAttemptCount);
    }

    public void RecordOrdinaryProviderExecution(long microseconds)
    {
        if (microseconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(microseconds));
        }

        if (DiagnosticRouteWork?.Value is { } work) work.ExecutionMicroseconds += microseconds;
        Interlocked.Add(ref ordinaryProviderExecutionMicroseconds, microseconds);
    }

    public void RecordOrdinaryProviderBridgePublication(long microseconds)
    {
        if (microseconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(microseconds));
        }

        Interlocked.Add(ref ordinaryProviderBridgePublicationMicroseconds, microseconds);
    }

    public void MeasureCorrectness(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (!collectionEnabled)
        {
            action();
            return;
        }

        var started = Stopwatch.GetTimestamp();
        try
        {
            action();
        }
        finally
        {
            Interlocked.Increment(ref correctnessCheckCount);
            Interlocked.Add(
                ref correctnessCheckStopwatchTicks,
                Stopwatch.GetTimestamp() - started);
        }
    }

    public IndexWorkerRuntimeMetricsSnapshot Capture()
    {
        var attached = Volatile.Read(ref aggregator);
        var aggregatorMetrics = attached?.CaptureMetrics() ?? new Aggregator.AggregatorRuntimeMetrics(
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        var candidateTicks = Interlocked.Read(ref candidateBuildElapsedTicks);
        var candidateMicroseconds = Interlocked.Read(ref candidateBuildInclusiveMicroseconds);
        var candidateStarted = Interlocked.Read(ref candidateBuildStarted);
        if (collectionEnabled && candidateStarted != 0)
        {
            candidateTicks = Math.Max(0, Stopwatch.GetTimestamp() - candidateStarted);
            candidateMicroseconds = checked(candidateTicks * 1_000_000L / Stopwatch.Frequency);
        }

        return new IndexWorkerRuntimeMetricsSnapshot(
            Interlocked.Read(ref processedRecordCount),
            Interlocked.Read(ref identityCount),
            Interlocked.Read(ref providerAttemptCount),
            Volatile.Read(ref maximumParserConcurrency),
            Interlocked.Read(ref stableReaderSourceReadBytes),
            Interlocked.Read(ref stableReaderSourceReadMicroseconds),
            Interlocked.Read(ref stableReaderMetaReadBytes),
            Interlocked.Read(ref stableReaderMetaReadMicroseconds),
            Interlocked.Read(ref ordinaryProviderSourceReadBytes),
            Interlocked.Read(ref ordinaryProviderSourceReadMicroseconds),
            Interlocked.Read(ref ordinaryProviderAttemptCount),
            Interlocked.Read(ref ordinaryProviderExecutionMicroseconds),
            Interlocked.Read(ref ordinaryProviderBridgePublicationMicroseconds),
            aggregatorMetrics,
            checked(Interlocked.Read(ref correctnessCheckCount) +
                aggregatorMetrics.ValidationCount),
            checked(ToMicroseconds(Interlocked.Read(ref correctnessCheckStopwatchTicks)) +
                aggregatorMetrics.ValidationMicroseconds),
            collectionEnabled,
            Interlocked.Read(ref stableReaderSourceReadCount),
            Interlocked.Read(ref stableReaderMetaReadCount),
            candidateTicks,
            candidateMicroseconds,
            collectionEnabled
                ? routeAccumulators.Select(value => value.Capture()).ToArray()
                : Array.Empty<CandidateCostRoute>())
        {
            PhaseAttribution = PhaseAttribution.Capture(),
            ManifestPreparation = ManifestPreparation.Capture()
        };
    }

    public RouteScope BeginRoute(string owner, long sourceBytes, long metaBytes)
    {
        if (!collectionEnabled)
        {
            return new RouteScope(null, 0, 0);
        }

        var accumulator = routeAccumulators.Single(value =>
            string.Equals(value.Owner, owner, StringComparison.Ordinal));
        return new RouteScope(accumulator, sourceBytes, metaBytes);
    }

    internal sealed class RouteScope : IDisposable
    {
        private readonly RouteAccumulator? accumulator;
        private readonly long sourceBytes;
        private readonly long metaBytes;
        private readonly long started;
        private int disposed;
        private bool completed;

        internal RouteScope(RouteAccumulator? accumulator, long sourceBytes, long metaBytes)
        {
            this.accumulator = accumulator;
            this.sourceBytes = sourceBytes;
            this.metaBytes = metaBytes;
            started = accumulator == null ? 0 : Stopwatch.GetTimestamp();
        }

        public void Complete() => completed = true;

        public void Dispose()
        {
            if (accumulator != null && Interlocked.Exchange(ref disposed, 1) == 0)
            {
                accumulator.Record(sourceBytes, metaBytes,
                    checked((Stopwatch.GetTimestamp() - started) * 1_000_000L /
                        Stopwatch.Frequency), completed);
            }
        }
    }

    internal sealed class RouteAccumulator
    {
        public RouteAccumulator(string owner) => Owner = owner;
        public string Owner { get; }
        private long count;
        private long completed;
        private long sourceBytes;
        private long metaBytes;
        private long inclusiveMicroseconds;
        public void Record(long source, long meta, long duration, bool wasCompleted)
        {
            Interlocked.Increment(ref count);
            if (wasCompleted) Interlocked.Increment(ref completed);
            Interlocked.Add(ref sourceBytes, Math.Max(0, source));
            Interlocked.Add(ref metaBytes, Math.Max(0, meta));
            Interlocked.Add(ref inclusiveMicroseconds, Math.Max(0, duration));
        }
        public CandidateCostRoute Capture()
        {
            var observedCount = Interlocked.Read(ref count);
            var duration = Interlocked.Read(ref inclusiveMicroseconds);
            return new CandidateCostRoute(Owner, observedCount,
                Interlocked.Read(ref completed), Interlocked.Read(ref sourceBytes),
                Interlocked.Read(ref metaBytes), duration,
                observedCount == 0 ? 0 : duration / observedCount, "measured");
        }
    }

    public void BeginCandidateBuild()
    {
        if (collectionEnabled)
        {
            Interlocked.CompareExchange(ref candidateBuildStarted, Stopwatch.GetTimestamp(), 0);
        }
    }

    public void CompleteCandidateBuild()
    {
        if (collectionEnabled)
        {
            var started = Interlocked.Exchange(ref candidateBuildStarted, 0);
            if (started != 0)
            {
                var elapsedTicks = Math.Max(0, Stopwatch.GetTimestamp() - started);
                Interlocked.Exchange(ref candidateBuildElapsedTicks, elapsedTicks);
                Interlocked.Exchange(ref candidateBuildInclusiveMicroseconds,
                    checked(elapsedTicks * 1_000_000L / Stopwatch.Frequency));
            }
        }
    }

    private static long ToMicroseconds(long stopwatchTicks) => Math.Max(0,
        checked(stopwatchTicks * 1_000_000L / Stopwatch.Frequency));

    private static void UpdateMaximum(ref int location, int value)
    {
        var current = Volatile.Read(ref location);
        while (value > current)
        {
            var observed = Interlocked.CompareExchange(ref location, value, current);
            if (observed == current)
            {
                return;
            }

            current = observed;
        }
    }
}

internal static partial class IndexWorkerProcess
{
    private const string StagingMarkerName = ".resdb-index-worker-staging-v1";
    private const string StagingMarkerContent = "resdb-index-worker-staging-v1\n";

    internal static readonly ManifestStoreOptions ManifestOptions = new(
        new ExternalSortOptions(
            MaximumChunkRecords: 512,
            MaximumMergeFanIn: 8,
            MaximumRecordBytes: 256 * 1024));

    public static async Task<int> RunAsync(
        ProjectServicePaths projectPaths,
        string requestPath,
        IIndexJobMonotonicClock? timingClock = null,
        IWorkerMemoryProbe? memoryProbe = null,
        IIndexJobMonotonicClock? memoryClock = null,
        IIndexWorkerHeartbeatTimerFactory? memoryTimerFactory = null)
    {
        var phaseTimer = IndexJobPhaseTimer.TryStart(
            IndexJobPhaseTimingContract.WorkerPhases,
            timingClock);
        IndexWorkerRequest request;
        try
        {
            request = IndexWorkerProtocol.ReadRequest(projectPaths, requestPath);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }

        var paths = new IndexWorkerPaths(projectPaths, request.JobId);
        var timingStore = new IndexJobTimingStore(projectPaths, request.JobId);
        var pinnedV4Settings = IndexWorkerV4PinnedSettings.FromHandoff(
            request.AttemptSettings);
        var v4Receipts = new IndexWorkerV4ReceiptStore(
            projectPaths,
            paths,
            pinnedV4Settings);
        Directory.CreateDirectory(paths.WorkerRoot);
        Directory.CreateDirectory(paths.ControlRoot);
        Directory.CreateDirectory(paths.StagingRoot);
        FileStream workerLock;
        try
        {
            workerLock = new FileStream(
                paths.WorkerLockPath,
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None);
        }
        catch (IOException exception)
        {
            phaseTimer?.EnterTerminal(completedCurrentPhase: false);
            var earlyResult = WriteEarlyFailure(
                projectPaths,
                paths,
                request,
                "index_worker_already_active",
                exception.Message,
                v4Receipts.Snapshot());
            TryPublishWorkerTiming(
                request,
                earlyResult,
                paths,
                timingStore,
                phaseTimer?.Stop());
            return 0;
        }

        using var ownedWorkerLock = workerLock;
        using var heartbeat = new IndexWorkerHeartbeat(
            projectPaths,
            paths.StatusPath,
            request.JobId,
            request.ManifestReceipt.RecordCount,
            request.Limits.HeartbeatIntervalMilliseconds,
            launchId: request.WorkerLaunchId);
        var metrics = new IndexWorkerRuntimeMetrics();
        if (request.FormalBase != null) metrics.FormalBuild = new(request.FormalBase);
        using var cancellation = new CancellationTokenSource();
        using var v4SessionGate = new SemaphoreSlim(1, 1);
        var v4Executor = new IndexWorkerDocumentRangeV4Executor(v4SessionGate);
        var v4EngineBinaryHash = ComputeV4EngineBinaryHash();
        var cancellationMonitor = MonitorCancellationAsync(paths.CancelPath, cancellation);
        using var guard = new IndexWorkerResourceGuard(
            request.Limits,
            paths.CandidateDatabasePath,
            cancellation.Token,
            heartbeat.MarkCancellationRequested,
            memoryBudget: request.MemoryBudget,
            memoryProbe: memoryProbe,
            memoryClock: memoryClock,
            timerFactory: memoryTimerFactory);
        string? activeAtStart = null;
        var recoveredStagingCount = 0;
        IndexWorkerResult result;
        try
        {
            activeAtStart = ObserveWorkerActiveGeneration(projectPaths, paths, request, metrics, before: true);
            if (metrics.FormalBuild?.Summary.ActiveObservationFailure != null)
                throw new IndexWorkerContractException("formal_base_active_observation_failed", metrics.FormalBuild.Summary.ActiveObservationFailure);
            v4Receipts.PrepareForRun();
            heartbeat.Update("recovering", 0, cancellation.IsCancellationRequested);
            recoveredStagingCount = RecoverOwnedStaging(projectPaths, paths);
            CreateOwnedStaging(projectPaths, paths.JobStagingRoot);
            phaseTimer?.MoveTo("manifest_baseline");
            result = await ExecuteCoreAsync(
                projectPaths,
                paths,
                request,
                heartbeat,
                guard,
                v4Executor,
                v4Receipts,
                v4EngineBinaryHash,
                metrics,
                phaseTimer,
                recoveredStagingCount,
                guard.CancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException exception)
        {
            if (guard.TryGetFailure(out var guardFailure))
            {
                result = FailedResult(
                    request,
                    IndexWorkerTerminalState.Failed,
                    guardFailure.Code,
                    guardFailure.Message,
                    guard,
                    heartbeat,
                    metrics,
                    v4Receipts.Snapshot(),
                    recoveredStagingCount,
                    activeAtStart,
                    ObserveWorkerActiveGeneration(projectPaths, paths, request, metrics));
            }
            else
            {
                result = FailedResult(
                    request,
                    IndexWorkerTerminalState.Cancelled,
                    "cancelled",
                    exception.Message,
                    guard,
                    heartbeat,
                    metrics,
                    v4Receipts.Snapshot(),
                    recoveredStagingCount,
                    activeAtStart,
                    ObserveWorkerActiveGeneration(projectPaths, paths, request, metrics));
            }
        }
        catch (IndexWorkerContractException exception)
        {
            result = FailedResult(
                request,
                IndexWorkerTerminalState.Failed,
                exception.Code,
                exception.Message,
                guard,
                heartbeat,
                metrics,
                v4Receipts.Snapshot(),
                recoveredStagingCount,
                activeAtStart,
                ObserveWorkerActiveGeneration(projectPaths, paths, request, metrics));
        }
        catch (Exception exception)
        {
            result = FailedResult(
                request,
                IndexWorkerTerminalState.Failed,
                "index_worker_unhandled",
                exception.ToString().ReplaceLineEndings(" "),
                guard,
                heartbeat,
                metrics,
                v4Receipts.Snapshot(),
                recoveredStagingCount,
                activeAtStart,
                ObserveWorkerActiveGeneration(projectPaths, paths, request, metrics));
        }
        finally
        {
            cancellation.Cancel();
            try
            {
                await cancellationMonitor.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
        }

        phaseTimer?.EnterTerminal(completedCurrentPhase: result.Published);
        heartbeat.Update(
            result.Published ? "completed" : result.State == IndexWorkerTerminalState.Cancelled
                ? "cancelled"
                : "failed",
            result.ProcessedRecordCount,
            result.State == IndexWorkerTerminalState.Cancelled);
        var heartbeatMetrics = heartbeat.CaptureMetrics();
        if (request.FormalBase != null)
        {
            ObserveWorkerActiveGeneration(projectPaths, paths, request, metrics);
            metrics.FormalBuild!.Save(paths);
        }
        result = result with
        {
            MemorySummary = guard.MemorySummary,
            Schema = request.FormalBase != null ? IndexWorkerResult.FormalSchema : request.MemoryBudget == null ? IndexWorkerResult.ExpectedSchema : IndexWorkerResult.MemorySchema,
            FormalBase = metrics.FormalBuild?.Summary,
            HeartbeatSequence = heartbeatMetrics.Sequence,
            Performance = result.Performance with
            {
                HeartbeatUpdateCount = heartbeatMetrics.UpdateCount,
                HeartbeatDurableWriteCount = heartbeatMetrics.DurableWriteCount,
                HeartbeatDurableWriteMicroseconds = heartbeatMetrics.DurableWriteMicroseconds
            }
        };
        IndexWorkerProtocol.WriteResult(projectPaths, paths.ResultPath, result);
        if (Directory.Exists(paths.JobStagingRoot))
        {
            DeleteOwnedStaging(projectPaths, paths.JobStagingRoot);
        }

        TryPublishWorkerTiming(
            request,
            result,
            paths,
            timingStore,
            phaseTimer?.Stop());

        return 0;
    }

    private static async Task<IndexWorkerResult> ExecuteCoreAsync(
        ProjectServicePaths projectPaths,
        IndexWorkerPaths paths,
        IndexWorkerRequest request,
        IndexWorkerHeartbeat heartbeat,
        IndexWorkerResourceGuard guard,
        IndexWorkerDocumentRangeV4Executor v4Executor,
        IndexWorkerV4ReceiptStore v4Receipts,
        string v4EngineBinaryHash,
        IndexWorkerRuntimeMetrics metrics,
        IndexJobPhaseTimer? phaseTimer,
        int recoveredStagingCount,
        CancellationToken cancellationToken)
    {
        if (request.FormalBase != null)
            return await ExecuteFormalBaseBuildAsync(projectPaths, paths, request, heartbeat, guard,
                v4Executor, v4Receipts, v4EngineBinaryHash, metrics, phaseTimer, recoveredStagingCount, cancellationToken).ConfigureAwait(false);
        guard.Checkpoint("manifest_open");
        heartbeat.Update("validating_manifest", 0, cancellationToken.IsCancellationRequested);
        var manifest = ReconcileManifestStore.Open(
            projectPaths,
            request.ManifestDescriptorPath,
            ManifestOptions);
        ValidateManifestReceipt(request, manifest);
        var resolver = new IndexWorkerSourceResolver(projectPaths, manifest, request.SourceRoots);
        var publisher = new Aggregator.ImmutableGenerationPublisher(
            projectPaths.RunRoot,
            paths.PublicationRoot);
        var activeBefore = publisher.ReadActive();
        IndexWorkerSourceEvidence.RequireCompatibleBaseline(activeBefore, request.Plan.Mode);

        var baseline = activeBefore == null || request.Plan.Mode == ManifestReconcileMode.Full
            ? null
            : new Aggregator.BaselineGenerationInput(
                activeBefore.DatabasePath,
                activeBefore.LogicalContentSha256);
        var limits = new Aggregator.AggregatorLimits(
            request.Limits.AggregatorChannelCapacity,
            request.Limits.MaximumOpenAttempts,
            new Aggregator.FactBatchLimits(
                request.Limits.MaximumFactCountPerBatch,
                request.Limits.MaximumFactBytesPerBatch),
            new Aggregator.TargetCatalogBatchLimits(
                request.Limits.MaximumTargetCatalogEntriesPerBatch,
                request.Limits.MaximumTargetCatalogBytesPerBatch));
        var stableFileReader = new StableReader.StableFileReader();
        var metaAdapter = new StableReader.MetaYamlAdapter();
        var stableCoordinator = new StableReader.MetaFirstCoordinator(
            stableFileReader,
            metaAdapter,
            defaultQuietWindowMilliseconds: 1,
            defaultMaxRetries: 1);
        var identityOnlyReader = new StableReader.IdentityOnlyAssetReader(
            stableFileReader,
            metaAdapter);
        Aggregator.AggregatorRunResult candidate;

        phaseTimer?.MoveTo("candidate_build");
        heartbeat.Update("building_candidate", 0, cancellationToken.IsCancellationRequested);
        await using (var aggregator = new Aggregator.SingleWriterFactAggregator(
            paths.CandidateDatabasePath,
            limits,
            baseline,
            cancellationToken,
            resultMode: Aggregator.AggregatorResultMode.Summary))
        {
            metrics.AttachAggregator(aggregator);
            try
            {
                await Parallel.ForEachAsync(
                    ReconcileManifestStore.ReadRecords(manifest, ManifestOptions),
                    new ParallelOptions
                    {
                        MaxDegreeOfParallelism = request.Limits.ParserConcurrency,
                        CancellationToken = cancellationToken
                    },
                    async (record, token) =>
                    {
                        guard.Checkpoint("record_start");
                        if (request.Limits.ArtificialFileDelayMilliseconds != 0)
                        {
                            await Task.Delay(
                                request.Limits.ArtificialFileDelayMilliseconds,
                                token).ConfigureAwait(false);
                        }

                        await ExecuteProductionRouteAsync(
                            projectPaths,
                            request,
                            resolver,
                            aggregator,
                            limits,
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
                            replaceExisting: false,
                            token).ConfigureAwait(false);

                        var processed = metrics.RecordProcessed();
                        heartbeat.Update(
                            "building_candidate",
                            processed,
                            token.IsCancellationRequested);
                        guard.Checkpoint("record_complete");
                    }).ConfigureAwait(false);
                await aggregator.PublishAsync(
                    new Aggregator.CandidateCatalogCompleted(
                        metrics.IdentityCount,
                        TargetCatalogBatchCount: 0,
                        TargetCatalogEntryCount: 0,
                        SerializedTargetCatalogBytes: 0),
                    cancellationToken).ConfigureAwait(false);
                candidate = await aggregator.CompleteAsync().ConfigureAwait(false);
            }
            catch
            {
                cancellationToken.ThrowIfCancellationRequested();
                throw;
            }
        }

        phaseTimer?.MoveTo("candidate_validation");
        heartbeat.Update(
            "validating_candidate",
            metrics.Capture().ProcessedRecordCount,
            cancellationToken.IsCancellationRequested);
        guard.Checkpoint("candidate_validated");
        metrics.MeasureCorrectness(() =>
        {
            ValidateCandidateDegradationPolicy(
                candidate.Degradation,
                request.Limits.YamlFileTimeoutMilliseconds);
            if (request.RequireCompleteCandidate &&
                !string.Equals(candidate.Summary.CandidateStatus, "valid_complete", StringComparison.Ordinal))
            {
                throw new IndexWorkerContractException(
                    "candidate_not_complete",
                    "This job requires a valid_complete candidate before publication.");
            }
        });

        phaseTimer?.MoveTo("publication");
        heartbeat.Update(
            "publishing",
            metrics.Capture().ProcessedRecordCount,
            cancellationToken.IsCancellationRequested);
        guard.Checkpoint("before_publication");
        var published = publisher.Publish(
            candidate,
            request.Generation,
            cancellationToken);
        guard.ObserveAfterCommit();
        var snapshot = metrics.Capture();
        var heartbeatMetrics = heartbeat.CaptureMetrics();
        return new IndexWorkerResult(
            IndexWorkerResult.ExpectedSchema,
            request.JobId,
            request.Generation,
            IndexWorkerTerminalState.Published,
            Published: true,
            FailureCode: null,
            FailureMessage: null,
            candidate.Summary.CandidateStatus,
            activeBefore?.Generation,
            published.Generation,
            manifest.Descriptor.RecordCount,
            manifest.Descriptor.IndexedRecordCount,
            snapshot.ProcessedRecordCount,
            snapshot.IdentityCount,
            snapshot.ProviderAttemptCount,
            snapshot.Aggregator.FactCount,
            snapshot.MaximumParserConcurrency,
            snapshot.Aggregator.WriterLoopCount,
            snapshot.Aggregator.WriterConnectionCount,
            snapshot.Aggregator.QueueHighWater,
            snapshot.Aggregator.BackpressureWaitCount,
            heartbeatMetrics.Sequence,
            recoveredStagingCount,
            guard.ElapsedMilliseconds,
            guard.PeakWorkingSetBytes,
            v4Receipts.Snapshot(),
            snapshot.ToPerformance(heartbeatMetrics))
#if RESDB_PROVIDER_VALIDATION_HARNESS
        {
            DirectCandidateSummaryEvidence = DirectCandidateSummaryEvidence.From(snapshot.Aggregator)
        }
#endif
            ;
    }

    private static async Task<StableReader.AssetReadOutcome> ReadStablePairAsync(
        StableReader.MetaFirstCoordinator coordinator,
        ManifestRecord record,
        string physicalPath,
        IndexWorkerRuntimeMetrics metrics,
        CancellationToken cancellationToken)
    {
        ValidateFingerprint(metrics, physicalPath, record.SourceFingerprint!, "source");
        ValidateFingerprint(metrics, physicalPath + ".meta", record.MetaFingerprint!, "meta");
        var outcome = await coordinator.ProcessAsync(
            new StableReader.AssetReadScenario(
                record.LogicalPath,
                physicalPath,
                ObserveWorkingSet: StableReader.YamlResourceCostExperiment.LegacyReaderWorkingSetSampling),
            cancellationToken).ConfigureAwait(false);
        metrics.RecordStableReader(outcome.Telemetry);
        if (!outcome.Success || outcome.Node == null ||
            outcome.SourceSeal == null || outcome.MetaSeal == null ||
            !string.Equals(outcome.Node.Guid, record.Guid, StringComparison.Ordinal))
        {
            throw new IndexWorkerContractException(
                outcome.Success ? "manifest_guid_drift" : "stable_pair_read_failed",
                outcome.Message ?? outcome.LastFailureCode ?? outcome.Outcome);
        }

        if (IsStablePolicyResourceClass(record.ResourceClass) && !string.Equals(
            outcome.Node.ResourceClass,
            record.ResourceClass,
            StringComparison.Ordinal))
        {
            throw new IndexWorkerContractException(
                "manifest_resource_class_drift",
                "Stable source evidence did not match the Manifest resource class.");
        }

        ValidateFingerprint(metrics, physicalPath, record.SourceFingerprint!, "source");
        ValidateFingerprint(metrics, physicalPath + ".meta", record.MetaFingerprint!, "meta");
        return outcome;
    }

    private static bool IsStablePolicyResourceClass(string resourceClass)
    {
        return resourceClass is "yaml_candidate" or "opaque" or "code_target";
    }

    private static bool IsIdentityOnlyResourceClass(string resourceClass)
    {
        return resourceClass is "code_target" or "opaque";
    }

    private static async Task<StableReader.IdentityOnlyReadOutcome> ReadIdentityOnlyPairAsync(
        StableReader.IdentityOnlyAssetReader reader,
        ManifestRecord record,
        string physicalPath,
        IndexWorkerRuntimeMetrics metrics,
        CancellationToken cancellationToken)
    {
        ValidateFingerprint(metrics, physicalPath, record.SourceFingerprint!, "source");
        ValidateFingerprint(metrics, physicalPath + ".meta", record.MetaFingerprint!, "meta");
        var outcome = await reader.ProcessAsync(
            new StableReader.IdentityOnlyReadScenario(
                record.LogicalPath,
                physicalPath,
                record.ResourceClass,
                ObserveWorkingSet: StableReader.YamlResourceCostExperiment.LegacyReaderWorkingSetSampling,
                AcceptedMetaIdentity: CreateProjectedMetaIdentity(record.MetaProjection),
                AcceptedMetaSha256: record.MetaProjection?.Sha256,
                AcceptedMetaStrongIdentitySha256: record.MetaProjection?.StrongIdentitySha256),
            cancellationToken).ConfigureAwait(false);
        metrics.RecordStableReader(outcome.Telemetry);
        if (!outcome.Success || outcome.Node == null || outcome.SourceSignature == null ||
            outcome.MetaSeal == null ||
            !string.Equals(outcome.Node.Guid, record.Guid, StringComparison.Ordinal))
        {
            throw new IndexWorkerContractException(
                outcome.Success ? "manifest_guid_drift" : outcome.Outcome,
                outcome.Message ?? outcome.Outcome);
        }

        if (!string.Equals(outcome.Node.ResourceClass, record.ResourceClass, StringComparison.Ordinal))
        {
            throw new IndexWorkerContractException(
                "manifest_resource_class_drift",
                "Strong source evidence did not match the Manifest resource class.");
        }

        if (outcome.SourceSignature.Length != record.SourceFingerprint!.Length)
        {
            throw new IndexWorkerContractException(
                "manifest_source_drift",
                "Strong source identity length did not match the accepted Manifest fingerprint.");
        }

        ValidateFingerprint(metrics, physicalPath, record.SourceFingerprint, "source");
        ValidateFingerprint(metrics, physicalPath + ".meta", record.MetaFingerprint!, "meta");
        return outcome;
    }

    private static async Task<OrdinaryYamlPreparation> PrepareYamlRouteAsync(
        StableReader.StableFileReader stableFileReader,
        StableReader.MetaYamlAdapter metaAdapter,
        ManifestRecord record,
        string physicalPath,
        IndexWorkerDocumentRangeV4Executor v4Executor,
        IndexWorkerV4PinnedSettings settings,
        IndexWorkerRuntimeMetrics metrics,
        CancellationToken cancellationToken)
    {
#if RESDB_PROVIDER_VALIDATION_HARNESS
        using (WorkerInputPreparationAttribution.Measure("F"))
        {
#endif
        ValidateFingerprint(metrics, physicalPath, record.SourceFingerprint!, "source");
        ValidateFingerprint(metrics, physicalPath + ".meta", record.MetaFingerprint!, "meta");
#if RESDB_PROVIDER_VALIDATION_HARNESS
        }
#endif
        StableReader.StableReadResult? metaRead = null;
        StableReader.MetaIdentity? parsedIdentity = CreateProjectedMetaIdentity(record.MetaProjection);
        StableReader.FileSeal metaSeal;
        StableReader.StrongFileIdentityLease? metaLease = null;
        if (parsedIdentity == null)
        {
#if RESDB_PROVIDER_VALIDATION_HARNESS
            WorkerInputPreparationAttribution.NoteFallback();
#endif
            metaRead = await stableFileReader.ReadStrongAsync(
                physicalPath + ".meta",
                new StableReader.StableReadRequest(
                    CaptureContent: true,
                    ForceWeakIdentity: false,
                    QuietWindowMilliseconds: 1,
                    MaximumCapturedBytes: 4 * 1024 * 1024,
                    Probe: null,
                    ObserveWorkingSet: StableReader.YamlResourceCostExperiment.LegacyReaderWorkingSetSampling),
                cancellationToken).ConfigureAwait(false);
            metrics.RecordStableReaderMeta(metaRead);
            if (!metaRead.Success || metaRead.Seal == null || metaRead.Content == null)
            {
                throw new IndexWorkerContractException(
                    metaRead.Outcome,
                    metaRead.Message ?? "The ordinary YAML meta read failed.");
            }

            var parsed = metaAdapter.Parse(metaRead.Content);
            if (!parsed.Success || parsed.Identity == null)
            {
                throw new IndexWorkerContractException(
                    parsed.Outcome,
                    parsed.Message ?? "The ordinary YAML meta parse failed.");
            }
            parsedIdentity = parsed.Identity;
            metaSeal = metaRead.Seal;
        }
        else
        {
#if RESDB_PROVIDER_VALIDATION_HARNESS
            using var metaPreparationCost = WorkerInputPreparationAttribution.Measure("M");
            WorkerInputPreparationAttribution.NoteMetaLeaseOpen();
#endif
            metaLease = stableFileReader.OpenStrongIdentityLease(
                physicalPath + ".meta",
                cancellationToken);
#if RESDB_PROVIDER_VALIDATION_HARNESS
            WorkerInputPreparationAttribution.NoteMetaLeaseValidate();
#endif
            var signature = metaLease.Validate(cancellationToken);
            if (record.MetaProjection!.StrongIdentitySha256 != StableReader.StrongIdentityEvidence.ComputeDigest(signature))
            {
                metaLease.Dispose();
                throw new IndexWorkerContractException("manifest_meta_identity_drift",
                    "The accepted Manifest meta projection no longer matches its strong identity.");
            }
            metaSeal = new StableReader.FileSeal(
                physicalPath + ".meta",
                signature,
                record.MetaProjection!.Sha256,
                signature.Length);
        }
        if (!string.Equals(parsedIdentity.Guid, record.Guid, StringComparison.Ordinal))
        {
            metaLease?.Dispose();
            throw new IndexWorkerContractException(
                "manifest_guid_drift",
                "The ordinary YAML meta GUID did not match the Manifest.");
        }

        StableReader.LockedSourceTextSession? sourceSession = null;
        try
        {
            metaLease ??= stableFileReader.OpenStrongIdentityLease(
                physicalPath + ".meta",
                cancellationToken);
            if (!metaSeal.Signature.EquivalentTo(metaLease.Signature))
            {
                throw new IndexWorkerContractException(
                    "changed_during_read",
                    "The ordinary YAML meta identity changed after its single content pass.");
            }

#if RESDB_PROVIDER_VALIDATION_HARNESS
            using (WorkerInputPreparationAttribution.Measure("S"))
            {
#endif
            sourceSession = StableReader.LockedSourceTextSession.Open(
                new StableReader.LockedSourceTextRequest(
                    physicalPath,
                    record.SourceFingerprint!.Length,
                    ExpectedSha256: null,
                    ForceWeakIdentity: false,
                    Probe: null,
                    ObserveWorkingSet: StableReader.YamlResourceCostExperiment.LegacyReaderWorkingSetSampling),
                cancellationToken);
#if RESDB_PROVIDER_VALIDATION_HARNESS
            }
#endif
            var prefix = sourceSession.ReadPrefix(
                YamlProvider.DocumentRangeV4UnityYamlPrefixClassifier.MaximumPrefixProbeBytes);
            var route = v4Executor.SelectRoute(
                record.LogicalPath,
                sourceSession.InitialIdentity,
                metaLease.Signature,
                settings,
                prefix);
            var edges = parsedIdentity.ExternalObjects.Select(value =>
                new StableReader.MetaExternalObjectEdge(
                    parsedIdentity.Guid,
                    value.TargetGuid,
                    "meta_external_object",
                    value.TargetFileId,
                    value.SerializedType,
                    value.FirstType,
                    value.FirstAssembly,
                    value.FirstName,
                    value.SourceLine,
                    value.SourceColumn)).ToArray();
            var preparation = new OrdinaryYamlPreparation(
                sourceSession,
                metaLease,
                metaSeal,
                edges,
                prefix,
                route);
            sourceSession = null;
            metaLease = null;
            return preparation;
        }
        catch (DecoderFallbackException exception)
        {
            throw FatalYamlFailure("invalid_utf8", record.LogicalPath, exception);
        }
        finally
        {
            sourceSession?.Dispose();
            metaLease?.Dispose();
        }
    }

    private static StableReader.MetaIdentity? CreateProjectedMetaIdentity(
        ManifestMetaProjection? projection)
    {
        if (projection == null)
        {
            return null;
        }

        projection.Validate();
        return new StableReader.MetaIdentity(
            projection.Guid,
            projection.ExternalObjects.Select(value => new StableReader.MetaExternalObject(
                value.TargetGuid,
                value.TargetFileId,
                value.SerializedType,
                value.FirstType,
                value.FirstAssembly,
                value.FirstName,
                value.SourceLine,
                value.SourceColumn)).ToArray());
    }

    private static Aggregator.AssetIdentityInput CreateIdentity(
        ManifestRecord record,
        StableReader.AssetIdentityNode node)
    {
        var (nodeKind, coverage) = node.ResourceClass switch
        {
            "yaml_candidate" => (
                Aggregator.AssetNodeKind.Structured,
                Aggregator.OutgoingCoverageKind.Structured),
            "code_target" => (
                Aggregator.AssetNodeKind.IdentityOnly,
                Aggregator.OutgoingCoverageKind.IdentityOnly),
            "opaque" when node.ExternalObjectEdges.Count != 0 => (
                Aggregator.AssetNodeKind.Opaque,
                Aggregator.OutgoingCoverageKind.MetaOnly),
            "opaque" => (
                Aggregator.AssetNodeKind.Opaque,
                Aggregator.OutgoingCoverageKind.Opaque),
            _ => throw new IndexWorkerContractException(
                "stable_reader_resource_class_invalid",
                "Stable Reader returned an unsupported resource class.")
        };
        return new Aggregator.AssetIdentityInput(
            node.Guid,
            record.LogicalPath,
            record.ResourceClass,
            nodeKind,
            coverage,
            node.MetaSha256,
            node.SourceSha256,
            node.SourceEvidenceKind,
            node.SourceEvidenceDigest,
            node.SourceLength);
    }

    private static Aggregator.AssetIdentityInput CreateDeferredIdentity(
        ManifestRecord record,
        StableReader.AssetIdentityNode node)
    {
        if (!string.Equals(node.ResourceClass, record.ResourceClass, StringComparison.Ordinal) ||
            !string.Equals(node.Guid, record.Guid, StringComparison.Ordinal))
        {
            throw new IndexWorkerContractException(
                "manifest_resource_class_drift",
                "Deferred identity evidence did not match the Manifest.");
        }

        var coverage = node.ExternalObjectEdges.Count == 0
            ? Aggregator.OutgoingCoverageKind.Opaque
            : Aggregator.OutgoingCoverageKind.MetaOnly;
        return new Aggregator.AssetIdentityInput(
            node.Guid,
            record.LogicalPath,
            record.ResourceClass,
            Aggregator.AssetNodeKind.Opaque,
            coverage,
            node.MetaSha256,
            node.SourceSha256,
            node.SourceEvidenceKind,
            node.SourceEvidenceDigest,
            node.SourceLength);
    }

    private static async Task PublishMetaFactsAsync(
        Aggregator.SingleWriterFactAggregator aggregator,
        Aggregator.FactBatchLimits limits,
        string jobId,
        ManifestRecord record,
        IReadOnlyList<StableReader.MetaExternalObjectEdge> edges,
        CancellationToken cancellationToken)
    {
        var attemptId = jobId + "-meta-" + record.Guid;
        const string provider = "meta_yaml_v1";
        await aggregator.PublishAsync(new Aggregator.ProviderFileStarted(
            attemptId,
            record.LogicalPath,
            record.Guid!,
            provider,
            "meta_external_objects_v1"), cancellationToken).ConfigureAwait(false);
        var batchCount = 0;
        var factCount = 0;
        long serializedBytes = 0;
        try
        {
#if RESDB_PROVIDER_VALIDATION_HARNESS
            if (OrdinaryRouteConcurrencyHarnessControl.MetaStarted.Value is { } metaStarted)
                await metaStarted(record.LogicalPath, cancellationToken).ConfigureAwait(false);
#endif
            for (var index = 0; index < edges.Count; index++)
            {
                var edge = edges[index];
                var fact = new Aggregator.ReferenceFactInput(
                    edge.SourceGuid,
                    edge.TargetGuid,
                    Aggregator.ReferenceRelation.MetaExternalObject,
                    new Aggregator.ReferenceEvidenceInput(
                        record.LogicalPath,
                        provider,
                        SourceDocument: null,
                        $".meta.externalObjects[{index}].second.guid",
                        edge.SourceLine + 1,
                        edge.SourceColumn + 1,
                        edge.TargetFileId,
                        edge.SerializedType,
                        new Aggregator.MetaExternalObjectFirst(
                            edge.FirstType,
                            edge.FirstAssembly,
                            edge.FirstName)));
                var batch = Aggregator.FactBatchInput.Create(batchCount, new[] { fact })
                    .Validate(limits);
                await aggregator.PublishAsync(
                    new Aggregator.FactBatchProduced(attemptId, record.LogicalPath, batch),
                    cancellationToken).ConfigureAwait(false);
                batchCount++;
                factCount++;
                serializedBytes = checked(serializedBytes + batch.SerializedByteCount);
            }

            await aggregator.PublishAsync(new Aggregator.ProviderFileCompleted(
                attemptId,
                record.LogicalPath,
                batchCount,
                factCount,
                serializedBytes), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await aggregator.PublishAsync(new Aggregator.ProviderFileFailed(
                attemptId,
                record.LogicalPath,
                "meta_fact_limit",
                exception.Message,
                Cancelled: false,
                batchCount,
                factCount), cancellationToken).ConfigureAwait(false);
            throw new IndexWorkerContractException(
                "meta_yaml_meta_fact_limit",
                "Meta YAML Provider failed while producing a bounded FactBatch.",
                exception);
        }
    }

    private static async Task PublishUnityYamlFactsAsync(
        Aggregator.SingleWriterFactAggregator aggregator,
        Aggregator.FactBatchLimits aggregatorLimits,
        IndexWorkerRequest request,
        ManifestRecord record,
        string physicalPath,
        string projectRoot,
        StableReader.AssetIdentityNode initialNode,
        IndexWorkerV4AdmissionHandoff admissionHandoff,
        StableReader.FileSeal lockedSource,
        StableReader.FileSeal lockedMeta,
        long identityReadBytes,
        IndexWorkerResourceGuard guard,
        IndexWorkerDocumentRangeV4Executor v4Executor,
        IndexWorkerV4ReceiptStore v4Receipts,
        string v4EngineBinaryHash,
        CancellationToken cancellationToken)
    {
        var v4Route = await v4Executor.ExecuteAsync(
            new IndexWorkerV4ExecutionRequest(
                request.JobId,
                record.LogicalPath,
                physicalPath,
                record.Guid!,
                initialNode.SourceSha256,
                initialNode.MetaSha256,
                lockedSource.Signature,
                lockedMeta.Signature,
                projectRoot,
                SessionId: request.JobId + "-" + record.Guid,
                v4EngineBinaryHash,
                v4Receipts.Settings,
                AdmissionHandoff: admissionHandoff),
            cancellationToken).ConfigureAwait(false);
        v4Receipts.RecordDecision(record.LogicalPath, record.Guid!, v4Route);
        if (v4Route.ParallelAttemptAdmitted)
        {
            await PublishDocumentRangeV4FactsAsync(
                aggregator,
                aggregatorLimits,
                request,
                record,
                initialNode,
                identityReadBytes,
                guard,
                v4Receipts,
                v4Route,
                cancellationToken).ConfigureAwait(false);
            return;
        }

        throw new IndexWorkerContractException(
            "index_worker_v4_route_drift",
            "A pre-admitted v4 source no longer satisfied the same admission decision.");
    }

    private static async Task PublishOrdinaryYamlFactsAsync(
        Aggregator.SingleWriterFactAggregator aggregator,
        Aggregator.FactBatchLimits aggregatorLimits,
        IndexWorkerRequest request,
        ManifestRecord record,
        string physicalPath,
        int syntheticYamlReadDelayMilliseconds,
        OrdinaryYamlPreparation preparation,
        IndexWorkerRuntimeMetrics metrics,
        CancellationToken cancellationToken)
    {
        using var attemptMeasurement = new OrdinaryProviderAttemptMeasurement(
            metrics,
            preparation.SourceSession.ReadMicroseconds);
        using var fileCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken);
        if (request.Limits.YamlFileTimeoutMilliseconds != 0)
        {
            fileCancellation.CancelAfter(request.Limits.YamlFileTimeoutMilliseconds);
        }

        var fileToken = fileCancellation.Token;
        var stopwatch = Stopwatch.StartNew();
        var diagnosticCount = 0;
        var providerLimits = new YamlProvider.FactBatchLimits(
            request.Limits.MaximumFactCountPerBatch,
            request.Limits.MaximumFactBytesPerBatch);
        var bridge = new Aggregator.ProviderAttemptAggregatorBridge(
            aggregator,
            aggregatorLimits,
            fileToken,
            attemptMeasurement.BridgeWait);
        YamlProvider.ProviderFileMessage? deferredTerminal = null;
        Aggregator.AssetIdentityInput? finalizedIdentity = null;
        var identityPublished = false;
        var metaFactsPublished = false;
        var attemptId = request.JobId + "-yaml-" + record.Guid;

        void PublishBridge(
            YamlProvider.ProviderFileMessage message,
            Aggregator.ProviderAttemptEvidence? evidence = null)
        {
            attemptMeasurement.MeasureBridgePublication(() => bridge.Accept(message, evidence));
        }

        Aggregator.ProviderAttemptEvidence Evidence()
        {
            return new Aggregator.ProviderAttemptEvidence(
                stopwatch.ElapsedMilliseconds,
                preparation.SourceSession.BytesRead,
                diagnosticCount);
        }

        void PublishTimeoutFailure(YamlProvider.FileFailed timeout)
        {
            attemptMeasurement.MeasureBridgePublication(() =>
                attemptMeasurement.CompleteBridgePublication(aggregator.PublishAsync(
                    new Aggregator.ProviderFileFailed(
                        timeout.AttemptId,
                        timeout.SourcePath,
                        timeout.FailureCode,
                        timeout.FailureMessage,
                        timeout.Cancelled,
                        bridge.BatchCount,
                        bridge.FactCount,
                        Evidence()),
                    cancellationToken)));
        }

        bool IsLocalTimeout()
        {
            return request.Limits.YamlFileTimeoutMilliseconds != 0 &&
                fileCancellation.IsCancellationRequested &&
                !cancellationToken.IsCancellationRequested;
        }

        void Accept(YamlProvider.ProviderFileMessage message)
        {
            if (message is YamlProvider.FileCompleted or YamlProvider.FileFailed)
            {
                if (deferredTerminal != null)
                {
                    throw new IndexWorkerContractException(
                        "provider_duplicate_terminal",
                        "Unity YAML Provider emitted more than one terminal message.");
                }

                deferredTerminal = message is YamlProvider.FileFailed failed &&
                    IsLocalTimeout() && failed.Cancelled
                        ? failed with
                        {
                            FailureCode = "file_timeout",
                            FailureMessage =
                                "Unity YAML file exceeded its configured parsing deadline."
                        }
                        : message;
                if (message is YamlProvider.FileCompleted && metrics.OrdinaryProviderCompletedObserver != null)
                    metrics.ObserveOrdinaryProviderCompleted();
                return;
            }

            PublishBridge(message);
        }

        async Task FinalizeIdentityAndMetaAsync(CancellationToken finalizationToken)
        {
            using var phase = attemptMeasurement.Phases.BeginIdentityMetaFinalization();
            finalizationToken.ThrowIfCancellationRequested();
            finalizedIdentity ??= CompleteOrdinaryIdentity(
                record,
                physicalPath,
                preparation,
                metrics,
                finalizationToken);
            finalizationToken.ThrowIfCancellationRequested();
            if (!identityPublished)
            {
                await aggregator.PublishAsync(
                    new Aggregator.AssetIdentityFinalized(finalizedIdentity!),
                    finalizationToken).ConfigureAwait(false);
                identityPublished = true;
            }

            finalizationToken.ThrowIfCancellationRequested();
            if (!metaFactsPublished && preparation.ExternalObjectEdges.Count != 0)
            {
                metrics.RecordProviderAttempt();
                await PublishMetaFactsAsync(
                    aggregator,
                    aggregatorLimits,
                    request.JobId,
                    record,
                    preparation.ExternalObjectEdges,
                    cancellationToken).ConfigureAwait(false);
                metrics.RecordDiagnosticFacts(preparation.ExternalObjectEdges.Count);
                metaFactsPublished = true;
            }
            finalizationToken.ThrowIfCancellationRequested();
        }

        async Task HandleLocalTimeoutAsync()
        {
            var timeout = new YamlProvider.FileFailed(
                attemptId,
                record.LogicalPath,
                "file_timeout",
                "Unity YAML file exceeded its configured parsing deadline.",
                Cancelled: true,
                bridge.BatchCount,
                bridge.FactCount);
            if (IsAllowedSceneTimeout(record.LogicalPath, timeout.FailureCode))
            {
                await FinalizeIdentityAndMetaAsync(cancellationToken).ConfigureAwait(false);
                PublishTimeoutFailure(timeout);
                metrics.MarkDiagnosticFactsPartial();
                return;
            }

            PublishTimeoutFailure(timeout);
            throw FatalYamlFailure(timeout.FailureCode, record.LogicalPath);
        }

        var reader = preparation.SourceSession.OpenReaderAfterPrefix();
        YamlProvider.UnityYamlProviderRunResult run;
        try
        {
            using var phase = attemptMeasurement.Phases.BeginProviderCore();
#if RESDB_PROVIDER_VALIDATION_HARNESS
            using var concurrencyObservation = OrdinaryRouteConcurrencyHarnessControl.EnterProvider.Value?.Invoke(
                record.LogicalPath, fileToken);
#endif
            var providerDiagnostics = metrics.DiagnosticRouteWork?.Value != null
                ? new YamlProvider.UnityYamlProviderDiagnostics()
                : null;
            var provider = providerDiagnostics == null
                ? new YamlProvider.UnityYamlReferenceProvider()
                : new YamlProvider.UnityYamlReferenceProvider(providerDiagnostics);
            run = provider.Execute(
                reader,
                attemptId,
                record.LogicalPath,
                record.Guid!,
                providerLimits,
                Accept,
                _ => diagnosticCount++,
                fileToken);
            metrics.RecordProviderDiagnostics(run.Diagnostics);
#if RESDB_PROVIDER_VALIDATION_HARNESS
            // Deterministic branch injection after the real provider has emitted
            // its batches; excluded from the production graph entirely.
            var injectedTimeout = StartupPrefixDiagnosticsContractTests.SceneTimeoutAfterProvider.Value?.Invoke(
                record.LogicalPath, bridge.FactCount);
            if (injectedTimeout == "local")
            {
                fileCancellation.Cancel();
                throw new OperationCanceledException(fileToken);
            }
            if (injectedTimeout == "provider")
            {
                deferredTerminal = new YamlProvider.FileFailed(attemptId, record.LogicalPath,
                    "file_timeout", "Generated provider timeout after emitted facts.",
                    Cancelled: true, bridge.BatchCount, bridge.FactCount);
                run = run with { Success = false, FailureCode = "file_timeout" };
            }
#endif
        }
        catch (OperationCanceledException) when (IsLocalTimeout())
        {
            await HandleLocalTimeoutAsync().ConfigureAwait(false);
            return;
        }
        catch (DecoderFallbackException exception)
        {
            PublishBridge(new YamlProvider.FileFailed(
                attemptId,
                record.LogicalPath,
                "invalid_utf8",
                exception.Message,
                Cancelled: false,
                bridge.BatchCount,
                bridge.FactCount), Evidence());
            throw FatalYamlFailure("invalid_utf8", record.LogicalPath, exception);
        }

        if (!run.Success)
        {
            var failureCode = IsLocalTimeout()
                ? "file_timeout"
                : run.FailureCode ?? "provider_failure";
            var failed = deferredTerminal as YamlProvider.FileFailed ??
                throw new IndexWorkerContractException(
                    "provider_terminal_missing",
                    "Unity YAML Provider failed without a deferred failure terminal.");
            if (!string.Equals(failed.FailureCode, failureCode, StringComparison.Ordinal))
            {
                failed = failed with
                {
                    FailureCode = failureCode,
                    FailureMessage = failureCode == "file_timeout"
                        ? "Unity YAML file exceeded its configured parsing deadline."
                        : failed.FailureMessage
                };
            }

            if (IsLocalTimeout())
            {
                await HandleLocalTimeoutAsync().ConfigureAwait(false);
                return;
            }

            if (IsAllowedSceneTimeout(record.LogicalPath, failureCode))
            {
                await FinalizeIdentityAndMetaAsync(cancellationToken).ConfigureAwait(false);
                PublishTimeoutFailure(failed);
                metrics.MarkDiagnosticFactsPartial();
                return;
            }

            PublishBridge(failed, Evidence());
            throw FatalYamlFailure(failureCode, record.LogicalPath);
        }

        var completion = deferredTerminal as YamlProvider.FileCompleted ??
            throw new IndexWorkerContractException(
                "provider_completion_missing",
                "Unity YAML Provider succeeded without a deferred completion terminal.");
        try
        {
            if (syntheticYamlReadDelayMilliseconds != 0)
            {
                await Task.Delay(
                    syntheticYamlReadDelayMilliseconds,
                    fileToken).ConfigureAwait(false);
            }

            await FinalizeIdentityAndMetaAsync(fileToken).ConfigureAwait(false);
            fileToken.ThrowIfCancellationRequested();
            PublishBridge(completion, Evidence());
            metrics.RecordDiagnosticFacts(bridge.FactCount);
        }
        catch (OperationCanceledException) when (IsLocalTimeout())
        {
            await HandleLocalTimeoutAsync().ConfigureAwait(false);
        }
        catch (IndexWorkerContractException) when (IsLocalTimeout())
        {
            await HandleLocalTimeoutAsync().ConfigureAwait(false);
        }
    }

    private static Aggregator.AssetIdentityInput CompleteOrdinaryIdentity(
        ManifestRecord record,
        string physicalPath,
        OrdinaryYamlPreparation preparation,
        IndexWorkerRuntimeMetrics metrics,
        CancellationToken cancellationToken)
    {
        var completion = preparation.SourceSession.Complete(cancellationToken);
        if (!completion.Success || completion.Seal == null || completion.Sha256 == null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw new IndexWorkerContractException(
                "unity_yaml_" + completion.Outcome,
                completion.Message ??
                    "Unity YAML source did not complete its locked single-stream read.");
        }

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var metaIdentity = preparation.MetaLease.Validate(cancellationToken);
            var sourceFingerprint = record.SourceFingerprint!;
            ValidateFingerprint(metrics, physicalPath, sourceFingerprint, "source");
            ValidateFingerprint(metrics, physicalPath + ".meta", record.MetaFingerprint!, "meta");
            if (!preparation.MetaSeal.Signature.EquivalentTo(metaIdentity) ||
                completion.BytesRead != sourceFingerprint.Length ||
                completion.Seal.Length != sourceFingerprint.Length ||
                !string.Equals(
                    completion.Seal.Sha256,
                    completion.Sha256,
                    StringComparison.Ordinal))
            {
                throw new IndexWorkerContractException(
                    "changed_during_read",
                    "Source/meta identity or length changed during the ordinary YAML attempt.");
            }
            cancellationToken.ThrowIfCancellationRequested();
        }
        catch (StableReader.StableReaderException exception)
        {
            throw FatalYamlFailure(exception.Code, record.LogicalPath, exception);
        }

        return new Aggregator.AssetIdentityInput(
            record.Guid!,
            record.LogicalPath,
            record.ResourceClass,
            Aggregator.AssetNodeKind.Structured,
            Aggregator.OutgoingCoverageKind.Structured,
            preparation.MetaSeal.Sha256,
            completion.Sha256,
            Aggregator.SourceEvidenceKinds.ContentSha256V1,
            completion.Sha256,
            completion.BytesRead);
    }

    private static Task PublishDocumentRangeV4FactsAsync(
        Aggregator.SingleWriterFactAggregator aggregator,
        Aggregator.FactBatchLimits aggregatorLimits,
        IndexWorkerRequest request,
        ManifestRecord record,
        StableReader.AssetIdentityNode initialNode,
        long identityReadBytes,
        IndexWorkerResourceGuard guard,
        IndexWorkerV4ReceiptStore receipts,
        IndexWorkerV4RouteResult route,
        CancellationToken cancellationToken)
    {
        if (!route.ParallelAttemptAdmitted || route.Admission == null)
        {
            throw new IndexWorkerContractException(
                "index_worker_v4_route_invalid",
                "A v4 Provider attempt requires one admitted route receipt.");
        }

        var bridge = new Aggregator.ProviderAttemptAggregatorBridge(
            aggregator,
            aggregatorLimits,
            cancellationToken);
        var providerLimits = new YamlProvider.FactBatchLimits(
            request.Limits.MaximumFactCountPerBatch,
            request.Limits.MaximumFactBytesPerBatch);
        var evidence = new Aggregator.ProviderAttemptEvidence(
            route.ElapsedMilliseconds,
            route.V4LogicalSourceReadBytes,
            route.Execution?.Diagnostics.Count ?? 0);
        var attemptId = request.JobId + "-yaml-v4-" + record.Guid;
        IndexWorkerV4AggregatorAttemptReceipt aggregatorReceipt;
        string? failureCode = route.FailureCode;
        string? failureMessage = route.FailureMessage;
        try
        {
            if (route.Success)
            {
                aggregatorReceipt = IndexWorkerV4ProviderAttemptEmitter.Complete(
                    attemptId,
                    record.LogicalPath,
                    record.Guid!,
                    route.Execution?.Facts ?? throw new IndexWorkerContractException(
                        "index_worker_v4_result_missing",
                        "A successful v4 route returned no reduced Facts."),
                    providerLimits,
                    evidence,
                    (message, terminalEvidence) => bridge.Accept(message, terminalEvidence));
            }
            else
            {
                aggregatorReceipt = IndexWorkerV4ProviderAttemptEmitter.Fail(
                    attemptId,
                    record.LogicalPath,
                    record.Guid!,
                    failureCode ?? YamlProvider.DocumentRangeV4IntegrityReductionCodes.Rejected,
                    failureMessage ?? "The admitted v4 attempt failed closed.",
                    route.Cancelled,
                    providerLimits,
                    evidence,
                    (message, terminalEvidence) => bridge.Accept(message, terminalEvidence));
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            failureCode = YamlProvider.DocumentRangeV4CapacityCodes.Cancelled;
            failureMessage = "The admitted v4 attempt was cancelled during aggregation.";
            aggregatorReceipt = new IndexWorkerV4AggregatorAttemptReceipt(
                "cancelled",
                bridge.BatchCount,
                bridge.FactCount,
                bridge.AggregatorSerializedFactBytes,
                route.ElapsedMilliseconds,
                route.V4LogicalSourceReadBytes,
                route.Execution?.Diagnostics.Count ?? 0);
            receipts.RecordAttempt(CreateV4AttemptReceipt(
                request,
                record,
                initialNode,
                identityReadBytes,
                route,
                aggregatorReceipt,
                failureCode,
                failureMessage));
            throw;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            failureCode = IndexWorkerV4RoutingCodes.AggregatorCommitFailed;
            failureMessage = "The reduced v4 attempt could not cross the bounded Aggregator bridge.";
            aggregatorReceipt = new IndexWorkerV4AggregatorAttemptReceipt(
                "failed",
                bridge.BatchCount,
                bridge.FactCount,
                bridge.AggregatorSerializedFactBytes,
                route.ElapsedMilliseconds,
                route.V4LogicalSourceReadBytes,
                route.Execution?.Diagnostics.Count ?? 0);
            receipts.RecordAttempt(CreateV4AttemptReceipt(
                request,
                record,
                initialNode,
                identityReadBytes,
                route,
                aggregatorReceipt,
                failureCode,
                failureMessage));
            throw new IndexWorkerContractException(
                failureCode,
                failureMessage,
                exception);
        }

        receipts.RecordAttempt(CreateV4AttemptReceipt(
            request,
            record,
            initialNode,
            identityReadBytes,
            route,
            aggregatorReceipt,
            failureCode,
            failureMessage));
        guard.Checkpoint("document_range_v4_after_aggregator");
        if (!route.Success)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                throw new OperationCanceledException(cancellationToken);
            }
            throw new IndexWorkerContractException(
                failureCode ?? YamlProvider.DocumentRangeV4IntegrityReductionCodes.Rejected,
                failureMessage ??
                    $"The admitted v4 attempt failed for {record.LogicalPath}.");
        }

        return Task.CompletedTask;
    }

    private static IndexWorkerV4AttemptReceipt CreateV4AttemptReceipt(
        IndexWorkerRequest request,
        ManifestRecord record,
        StableReader.AssetIdentityNode initialNode,
        long identityReadBytes,
        IndexWorkerV4RouteResult route,
        IndexWorkerV4AggregatorAttemptReceipt aggregatorReceipt,
        string? failureCode,
        string? failureMessage)
    {
        var handoff = request.AttemptSettings;
        return new IndexWorkerV4AttemptReceipt(
            IndexWorkerV4AttemptReceipt.ExpectedSchema,
            request.JobId,
            record.LogicalPath,
            record.Guid!,
            handoff.SettingsSource,
            handoff.Mode,
            handoff.SettingsConfigurationHash,
            handoff.SettingsProfileEpoch,
            handoff.EffectiveProfileConfigurationHash,
            initialNode.SourceSha256,
            initialNode.MetaSha256,
            IndexWorkerDocumentRangeV4Executor.ComputeIdentityPairHash(
                initialNode.SourceSha256,
                initialNode.MetaSha256),
            identityReadBytes,
            failureCode ?? IndexWorkerV4RoutingCodes.ParallelCompleted,
            failureCode,
            failureMessage,
            route.ParserFallbackCount,
            route.Admission ?? throw new IndexWorkerContractException(
                "index_worker_v4_admission_receipt_missing",
                "An admitted v4 attempt has no admission receipt."),
            route.Planning,
            route.Execution?.Receipt,
            aggregatorReceipt);
    }

    internal static void ValidateCandidateDegradationPolicy(
        Aggregator.DegradationView candidate,
        int yamlFileTimeoutMilliseconds)
    {
        if (candidate == null ||
            candidate.ProvisionalFactCount < 0 ||
            candidate.Assets == null ||
            candidate.Attempts == null ||
            candidate.Assets.Any(value => value == null || string.IsNullOrWhiteSpace(value.SourcePath)) ||
            candidate.Attempts.Any(value => value == null || string.IsNullOrWhiteSpace(value.SourcePath)))
        {
            throw new IndexWorkerContractException(
                "candidate_degradation_projection_invalid",
                "The candidate degradation projection is missing or malformed.");
        }

        var incompleteAttempts = candidate.Attempts
            .Where(value => !string.Equals(value.State, "completed", StringComparison.Ordinal))
            .ToArray();
        if (string.Equals(candidate.CandidateStatus, "valid_complete", StringComparison.Ordinal))
        {
            if (incompleteAttempts.Length != 0)
            {
                throw new IndexWorkerContractException(
                    "candidate_status_attempt_mismatch",
                    "A valid_complete candidate retained a failed or cancelled Provider attempt.");
            }

            return;
        }

        var degradedAssets = candidate.Assets
            .Where(value =>
                !string.Equals(value.Completeness, "complete", StringComparison.Ordinal) ||
                string.Equals(value.Freshness, "stale", StringComparison.Ordinal))
            .Select(value => value.SourcePath)
            .ToHashSet(StringComparer.Ordinal);
        var degradedAttemptPaths = incompleteAttempts
            .Select(value => value.SourcePath)
            .ToHashSet(StringComparer.Ordinal);
        var allowed = string.Equals(
                candidate.CandidateStatus,
                "valid_degraded",
                StringComparison.Ordinal) &&
            yamlFileTimeoutMilliseconds > 0 &&
            incompleteAttempts.Length > 0 &&
            candidate.ProvisionalFactCount == 0 &&
            degradedAssets.SetEquals(degradedAttemptPaths) &&
            incompleteAttempts.All(value =>
                string.Equals(value.AttemptClass, "unity_yaml_scene", StringComparison.Ordinal) &&
                string.Equals(value.Provider, "unity_yaml_v1", StringComparison.Ordinal) &&
                string.Equals(value.State, "cancelled", StringComparison.Ordinal) &&
                string.Equals(value.FailureCode, "file_timeout", StringComparison.Ordinal) &&
                !string.IsNullOrWhiteSpace(value.FailureMessage) &&
                value.ElapsedMilliseconds > 0 &&
                value.CommittedFactCount == 0);
        if (!allowed)
        {
            throw new IndexWorkerContractException(
                "candidate_degradation_not_allowed",
                "Only recorded unity_yaml_scene/file_timeout attempts may publish valid_degraded.");
        }
    }

    private static bool IsAllowedSceneTimeout(string logicalPath, string failureCode)
    {
        return string.Equals(failureCode, "file_timeout", StringComparison.Ordinal) &&
            string.Equals(Path.GetExtension(logicalPath), ".unity", StringComparison.OrdinalIgnoreCase);
    }

    private static IndexWorkerContractException FatalYamlFailure(
        string failureCode,
        string logicalPath,
        Exception? inner = null)
    {
        return new IndexWorkerContractException(
            "unity_yaml_" + failureCode,
            $"Unity YAML Provider failed for {logicalPath}: {failureCode}.",
            inner);
    }

    internal static string ComputeV4EngineBinaryHash()
    {
        var path = typeof(YamlProvider.DocumentRangeV4AutomaticPlanner).Assembly.Location;
        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
            return IndexWorkerProtocol.ComputeSha256(path);
        }

        return Convert.ToHexString(SHA256.HashData(
                Encoding.ASCII.GetBytes("unity-resdb-document-range-v4-engine")))
            .ToLowerInvariant();
    }

    private sealed class OrdinaryYamlPreparation : IDisposable
    {
        private bool disposed;

        public OrdinaryYamlPreparation(
            StableReader.LockedSourceTextSession sourceSession,
            StableReader.StrongFileIdentityLease metaLease,
            StableReader.FileSeal metaSeal,
            IReadOnlyList<StableReader.MetaExternalObjectEdge> externalObjectEdges,
            ReadOnlyMemory<byte> prefix,
            IndexWorkerV4RouteResult route)
        {
            SourceSession = sourceSession ?? throw new ArgumentNullException(nameof(sourceSession));
            MetaLease = metaLease ?? throw new ArgumentNullException(nameof(metaLease));
            MetaSeal = metaSeal ?? throw new ArgumentNullException(nameof(metaSeal));
            ExternalObjectEdges = externalObjectEdges ??
                throw new ArgumentNullException(nameof(externalObjectEdges));
            Prefix = prefix;
            Route = route ?? throw new ArgumentNullException(nameof(route));
        }

        public StableReader.LockedSourceTextSession SourceSession { get; }

        public StableReader.StrongFileIdentityLease MetaLease { get; }

        public StableReader.FileSeal MetaSeal { get; }

        public string MetaSha256 => MetaSeal.Sha256;

        public IReadOnlyList<StableReader.MetaExternalObjectEdge> ExternalObjectEdges { get; }

        public ReadOnlyMemory<byte> Prefix { get; }

        public IndexWorkerV4RouteResult Route { get; }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            SourceSession.Dispose();
            MetaLease.Dispose();
        }
    }

    private sealed class OrdinaryProviderReadMeasurement : IDisposable
    {
        private readonly StableReader.LockedSourceTextSession session;
        private readonly IndexWorkerRuntimeMetrics metrics;
        private bool disposed;

        public OrdinaryProviderReadMeasurement(
            StableReader.LockedSourceTextSession session,
            IndexWorkerRuntimeMetrics metrics)
        {
            this.session = session;
            this.metrics = metrics;
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            metrics.RecordOrdinaryProviderSourceRead(
                session.BytesRead,
                session.ReadMicroseconds);
        }
    }

    private sealed class OrdinaryProviderAttemptMeasurement : IDisposable
    {
        public OrdinaryYamlPhaseMeasurement Phases { get; }
        public Aggregator.ProviderBridgeWaitMeasurement? BridgeWait { get; }
        private readonly IndexWorkerRuntimeMetrics metrics;
        private readonly long priorExecutionMicroseconds;
        private readonly long started = Stopwatch.GetTimestamp();
        private bool disposed;

        public OrdinaryProviderAttemptMeasurement(
            IndexWorkerRuntimeMetrics metrics,
            long priorExecutionMicroseconds)
        {
            this.metrics = metrics ?? throw new ArgumentNullException(nameof(metrics));
            Phases = new OrdinaryYamlPhaseMeasurement(metrics.PhaseAttribution,
                diagnosticWork: metrics.DiagnosticRouteWork?.Value);
            BridgeWait = metrics.PhaseAttribution.Enabled
                ? new Aggregator.ProviderBridgeWaitMeasurement() : null;
            this.priorExecutionMicroseconds = priorExecutionMicroseconds >= 0
                ? priorExecutionMicroseconds
                : throw new ArgumentOutOfRangeException(nameof(priorExecutionMicroseconds));
            metrics.RecordOrdinaryProviderAttemptStarted();
        }

        public void MeasureBridgePublication(Action publication)
        {
            ArgumentNullException.ThrowIfNull(publication);
            using var phase = Phases.BeginBridgePublication();
            var publicationStarted = Stopwatch.GetTimestamp();
            try
            {
                publication();
            }
            finally
            {
                metrics.RecordOrdinaryProviderBridgePublication(
                    ElapsedMicroseconds(Stopwatch.GetTimestamp() - publicationStarted));
            }
        }

        public void CompleteBridgePublication(ValueTask publication)
        {
            if (BridgeWait == null) publication.AsTask().GetAwaiter().GetResult();
            else BridgeWait.GetResult(publication);
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            if (BridgeWait != null)
                metrics.PhaseAttribution.Record(2, BridgeWait.StopwatchTicks, BridgeWait.Count);
            metrics.RecordOrdinaryProviderExecution(
                checked(
                    priorExecutionMicroseconds +
                    ElapsedMicroseconds(Stopwatch.GetTimestamp() - started)));
        }

        private static long ElapsedMicroseconds(long stopwatchTicks)
        {
            return checked(stopwatchTicks * 1_000_000L / Stopwatch.Frequency);
        }
    }

    private static void ValidateFingerprint(
        IndexWorkerRuntimeMetrics metrics,
        string path,
        ManifestFileFingerprint expected,
        string label)
    {
        metrics.MeasureCorrectness(() =>
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length != expected.Length ||
                info.LastWriteTimeUtc.Ticks != expected.LastWriteUtcTicks)
            {
                throw new IndexWorkerContractException(
                    "manifest_" + label + "_drift",
                    "Source pair no longer matches the accepted Manifest fingerprint.");
            }
        });
    }

    private static void ValidateManifestReceipt(
        IndexWorkerRequest request,
        ReconcileManifestSnapshot manifest)
    {
        var receipt = request.ManifestReceipt;
        if (!string.Equals(
                receipt.ScopeHash,
                ManifestInvariant.ComputeScopeHash(manifest.Descriptor.Scope),
                StringComparison.Ordinal) ||
            !string.Equals(
                receipt.DescriptorSha256,
                IndexWorkerProtocol.ComputeSha256(manifest.DescriptorPath),
                StringComparison.Ordinal) ||
            receipt.RecordCount != manifest.Descriptor.RecordCount ||
            receipt.IndexedRecordCount != manifest.Descriptor.IndexedRecordCount)
        {
            throw new IndexWorkerContractException(
                "manifest_receipt_mismatch",
                "Validated Manifest payload does not match the complete service receipt.");
        }
    }

    private static int RecoverOwnedStaging(
        ProjectServicePaths projectPaths,
        IndexWorkerPaths paths)
    {
        if (!Directory.Exists(paths.StagingRoot))
        {
            return 0;
        }

        var recovered = 0;
        foreach (var directory in Directory.EnumerateDirectories(paths.StagingRoot))
        {
            projectPaths.AssertOwned(directory);
            if (string.Equals(
                    Path.GetFullPath(directory),
                    Path.GetFullPath(paths.JobStagingRoot),
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var marker = Path.Combine(directory, StagingMarkerName);
            projectPaths.AssertOwned(marker);
            if (!File.Exists(marker) ||
                !string.Equals(
                    File.ReadAllText(marker, Encoding.ASCII),
                    StagingMarkerContent,
                    StringComparison.Ordinal))
            {
                continue;
            }

            DeleteOwnedStaging(projectPaths, directory);
            recovered++;
        }

        return recovered;
    }

    private static void CreateOwnedStaging(
        ProjectServicePaths projectPaths,
        string stagingRoot)
    {
        projectPaths.AssertOwned(stagingRoot);
        if (Directory.Exists(stagingRoot))
        {
            throw new IndexWorkerContractException(
                "index_worker_staging_exists",
                "Index Worker job staging already exists.");
        }

        Directory.CreateDirectory(stagingRoot);
        var marker = Path.Combine(stagingRoot, StagingMarkerName);
        projectPaths.AssertOwned(marker);
        using var stream = new FileStream(
            marker,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.Read);
        stream.Write(Encoding.ASCII.GetBytes(StagingMarkerContent));
        stream.Flush(flushToDisk: true);
    }

    private static void DeleteOwnedStaging(
        ProjectServicePaths projectPaths,
        string stagingRoot)
    {
        projectPaths.AssertOwned(stagingRoot);
        var marker = Path.Combine(stagingRoot, StagingMarkerName);
        projectPaths.AssertOwned(marker);
        if (!File.Exists(marker) ||
            !string.Equals(
                File.ReadAllText(marker, Encoding.ASCII),
                StagingMarkerContent,
                StringComparison.Ordinal))
        {
            throw new IndexWorkerContractException(
                "index_worker_staging_not_owned",
                "Index Worker refused to delete unmarked staging.");
        }

        ValidateOwnedDeletionTree(projectPaths, stagingRoot);
        Directory.Delete(stagingRoot, recursive: true);
    }

    private static void ValidateOwnedDeletionTree(
        ProjectServicePaths projectPaths,
        string stagingRoot)
    {
        const int maximumDirectories = 4096;
        var pending = new Stack<string>();
        pending.Push(stagingRoot);
        var directoryCount = 0;
        while (pending.Count != 0)
        {
            var directory = pending.Pop();
            projectPaths.AssertOwned(directory);
            if (++directoryCount > maximumDirectories)
            {
                throw new IndexWorkerContractException(
                    "index_worker_recovery_tree_limit",
                    "Abandoned staging exceeds the bounded recovery directory limit.");
            }

            foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
            {
                projectPaths.AssertOwned(entry);
                if (Directory.Exists(entry))
                {
                    pending.Push(entry);
                }
            }
        }
    }

    private static IndexWorkerResult WriteEarlyFailure(
        ProjectServicePaths projectPaths,
        IndexWorkerPaths paths,
        IndexWorkerRequest request,
        string code,
        string message,
        IndexWorkerV4AttemptSummary v4Summary)
    {
        if (request.WorkerLaunchId.Length != 0)
        {
            var process = Process.GetCurrentProcess();
            IndexWorkerProtocol.WriteStatus(
                projectPaths,
                paths.StatusPath,
                new IndexWorkerStatus(
                    IndexWorkerStatus.ExpectedSchema,
                    request.JobId,
                    request.WorkerLaunchId,
                    process.Id,
                    process.StartTime.ToUniversalTime().Ticks,
                    "failed",
                    HeartbeatSequence: 0,
                    HeartbeatUtc: DateTimeOffset.UtcNow,
                    ProcessedRecords: 0,
                    TotalRecords: request.ManifestReceipt.RecordCount,
                    CancellationRequested: false));
        }

        var earlyMetrics = new IndexWorkerRuntimeMetrics();
        if (request.FormalBase != null) earlyMetrics.FormalBuild = new(request.FormalBase);
        var active = ObserveWorkerActiveGeneration(projectPaths, paths, request, earlyMetrics, before: true);
        ObserveWorkerActiveGeneration(projectPaths, paths, request, earlyMetrics);
        var result = new IndexWorkerResult(
            IndexWorkerResult.ExpectedSchema,
            request.JobId,
            request.Generation,
            IndexWorkerTerminalState.Failed,
            Published: false,
            code,
            message,
            CandidateStatus: null,
            ActiveGenerationBefore: active,
            ActiveGenerationAfter: active,
            request.ManifestReceipt.RecordCount,
            request.ManifestReceipt.IndexedRecordCount,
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
            v4Summary,
            IndexWorkerPerformanceMetrics.Empty())
        {
            Schema = request.FormalBase != null ? IndexWorkerResult.FormalSchema : IndexWorkerResult.ExpectedSchema,
            FormalBase = earlyMetrics.FormalBuild?.Summary
        };
        IndexWorkerProtocol.WriteResult(projectPaths, paths.ResultPath, result);
        return result;
    }

    private static void TryPublishWorkerTiming(
        IndexWorkerRequest request,
        IndexWorkerResult result,
        IndexWorkerPaths paths,
        IndexJobTimingStore store,
        IndexJobTimingSnapshot? snapshot)
    {
        _ = IndexJobPhaseTimingDiagnostics.TryPublish(() =>
        {
            var receipt = IndexJobPhaseTimingDiagnostics.TryCreateWorkerReceipt(
                request,
                result,
                snapshot,
                IndexWorkerProtocol.ComputeSha256(paths.RequestPath),
                IndexWorkerProtocol.ComputeSha256(paths.ResultPath));
            if (receipt != null)
            {
                store.PublishWorker(receipt);
            }
        });
    }

    private static IndexWorkerResult FailedResult(
        IndexWorkerRequest request,
        IndexWorkerTerminalState state,
        string code,
        string message,
        IndexWorkerResourceGuard guard,
        IndexWorkerHeartbeat heartbeat,
        IndexWorkerRuntimeMetrics metrics,
        IndexWorkerV4AttemptSummary v4Summary,
        int recoveredStagingCount,
        string? activeGenerationBefore,
        string? activeGenerationAfter)
    {
        var snapshot = metrics.Capture();
        var heartbeatMetrics = heartbeat.CaptureMetrics();
        return new IndexWorkerResult(
            IndexWorkerResult.ExpectedSchema,
            request.JobId,
            request.Generation,
            state,
            Published: false,
            code,
            message,
            CandidateStatus: null,
            activeGenerationBefore,
            activeGenerationAfter,
            request.ManifestReceipt.RecordCount,
            request.ManifestReceipt.IndexedRecordCount,
            snapshot.ProcessedRecordCount,
            snapshot.IdentityCount,
            snapshot.ProviderAttemptCount,
            snapshot.Aggregator.FactCount,
            snapshot.MaximumParserConcurrency,
            snapshot.Aggregator.WriterLoopCount,
            snapshot.Aggregator.WriterConnectionCount,
            snapshot.Aggregator.QueueHighWater,
            snapshot.Aggregator.BackpressureWaitCount,
            heartbeatMetrics.Sequence,
            recoveredStagingCount,
            guard.ElapsedMilliseconds,
            guard.PeakWorkingSetBytes,
            v4Summary,
            snapshot.ToPerformance(heartbeatMetrics));
    }

    private static string? TryReadActiveGeneration(
        ProjectServicePaths projectPaths,
        IndexWorkerPaths paths)
    {
        try
        {
            return new Aggregator.ImmutableGenerationPublisher(
                projectPaths.RunRoot,
                paths.PublicationRoot).ReadActive()?.Generation;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException)
        {
            return null;
        }
    }

    private static async Task MonitorCancellationAsync(
        string cancelPath,
        CancellationTokenSource cancellation)
    {
        try
        {
            while (!cancellation.IsCancellationRequested)
            {
                if (File.Exists(cancelPath))
                {
                    cancellation.Cancel();
                    return;
                }

                await Task.Delay(25, cancellation.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}

internal sealed class IndexWorkerSourceResolver
{
    private readonly ProjectServicePaths projectPaths;
    private readonly IReadOnlyList<IndexWorkerSourceRoot> roots;

    public IndexWorkerSourceResolver(
        ProjectServicePaths projectPaths,
        ReconcileManifestSnapshot manifest,
        IReadOnlyList<IndexWorkerSourceRoot> roots)
    {
        this.projectPaths = projectPaths ?? throw new ArgumentNullException(nameof(projectPaths));
        ArgumentNullException.ThrowIfNull(manifest);
        this.roots = roots ?? throw new ArgumentNullException(nameof(roots));
        var bindings = roots.ToDictionary(value => value.LogicalRoot, StringComparer.OrdinalIgnoreCase);
        if (bindings.Count != manifest.Descriptor.Scope.Roots.Count)
        {
            throw new IndexWorkerContractException(
                "source_root_scope_mismatch",
                "Worker root bindings do not exactly cover the Manifest scope.");
        }

        foreach (var root in manifest.Descriptor.Scope.Roots)
        {
            if (!bindings.TryGetValue(root.LogicalRoot, out var binding) ||
                binding.Kind != root.Kind ||
                !string.Equals(
                    binding.ResolutionToken,
                    root.ResolutionToken,
                    StringComparison.Ordinal))
            {
                throw new IndexWorkerContractException(
                    "source_root_scope_mismatch",
                    "Worker root binding identity differs from the Manifest scope.");
            }

            ValidatePhysicalRootForIntegration(projectPaths, binding);
        }
    }

    public ResolvedWorkerSource Resolve(ManifestRecord record)
    {
#if RESDB_PROVIDER_VALIDATION_HARNESS
        using var resolverCost = WorkerInputPreparationAttribution.Measure("R");
#endif
        var root = roots.Single(value =>
            ManifestInvariant.PathsEqual(value.LogicalRoot, record.ScopeRoot));
        var relative = record.LogicalPath[(root.LogicalRoot.Length + 1)..]
            .Replace('/', Path.DirectorySeparatorChar);
        var physicalRoot = Path.GetFullPath(root.PhysicalRoot).TrimEnd('\\', '/');
        var sourcePath = Path.GetFullPath(Path.Combine(physicalRoot, relative));
        if (!sourcePath.StartsWith(
                physicalRoot + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new IndexWorkerContractException(
                "source_path_escape",
                "Manifest logical path escaped its bound physical root.");
        }

#if RESDB_PROVIDER_VALIDATION_HARNESS
        if (PairedPathObservationScreening.ShareAncestors)
        {
            RequireNoReparsePoints(Path.GetDirectoryName(sourcePath)!);
            RequirePairedLeafNoReparse(sourcePath);
            RequirePairedLeafNoReparse(sourcePath + ".meta");
        }
        else
#endif
        {
            RequireNoReparsePoints(sourcePath);
            RequireNoReparsePoints(sourcePath + ".meta");
        }
        return new ResolvedWorkerSource(
            sourcePath,
            root.SyntheticYamlReadDelayMilliseconds);
    }

    internal static void ValidatePhysicalRootForIntegration(
        ProjectServicePaths projectPaths,
        IndexWorkerSourceRoot root)
    {
        ArgumentNullException.ThrowIfNull(projectPaths);
        ArgumentNullException.ThrowIfNull(root);
        var physical = Path.GetFullPath(root.PhysicalRoot).TrimEnd('\\', '/');
        var project = projectPaths.ProjectRoot.TrimEnd('\\', '/');
        if (!physical.StartsWith(
                project + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase) ||
            !Directory.Exists(physical))
        {
            throw new IndexWorkerContractException(
                "source_root_outside_project",
                "Index Worker source bindings must remain inside the selected Unity project.");
        }

        string requiredRoot;
        if (root.SyntheticFixture)
        {
            requiredRoot = projectPaths.RunRoot;
        }
        else
        {
            requiredRoot = root.Kind switch
            {
                ManifestRootKind.Assets => Path.Combine(project, "Assets"),
                ManifestRootKind.EmbeddedPackage or ManifestRootKind.LocalPackage =>
                    Path.Combine(project, "Packages"),
                ManifestRootKind.RegistryPackage => Path.Combine(project, "Library", "PackageCache"),
                _ => throw new ArgumentOutOfRangeException(nameof(root))
            };
        }

        requiredRoot = Path.GetFullPath(requiredRoot).TrimEnd('\\', '/');
        if (!string.Equals(physical, requiredRoot, StringComparison.OrdinalIgnoreCase) &&
            !physical.StartsWith(
                requiredRoot + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new IndexWorkerContractException(
                "source_root_kind_mismatch",
                "Physical source binding does not match its declared Unity root kind.");
        }

        RequireNoReparsePoints(projectPaths, physical);
    }

    private void RequireNoReparsePoints(string path)
    {
        RequireNoReparsePoints(projectPaths, path);
    }

    private static void RequireNoReparsePoints(
        ProjectServicePaths projectPaths,
        string path)
    {
        var full = Path.GetFullPath(path);
        var relative = Path.GetRelativePath(projectPaths.ProjectRoot, full);
        var current = projectPaths.ProjectRoot;
        foreach (var segment in relative.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
#if RESDB_PROVIDER_VALIDATION_HARNESS
            if (PairedNodeIsReparse(current))
#else
            if ((File.Exists(current) || Directory.Exists(current)) &&
                (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
#endif
            {
                throw new IndexWorkerContractException(
                    "source_reparse_boundary",
                    "Index Worker source path crosses a reparse point.");
            }
        }
    }

#if RESDB_PROVIDER_VALIDATION_HARNESS
    private static bool PairedNodeIsReparse(string current) =>
        (PairedPathObservationScreening.FileExists(current) || PairedPathObservationScreening.DirectoryExists(current)) &&
        (PairedPathObservationScreening.Attributes(current) & FileAttributes.ReparsePoint) != 0;

    private static void RequirePairedLeafNoReparse(string path)
    {
        if (PairedNodeIsReparse(path))
            throw new IndexWorkerContractException("source_reparse_boundary", "Index Worker source path crosses a reparse point.");
    }
#endif
}

internal sealed record ResolvedWorkerSource(
    string SourcePath,
    int SyntheticYamlReadDelayMilliseconds);

internal sealed class IndexWorkerCancellationDeadline
{
    private readonly int graceMilliseconds;
    private long? signalledAtMilliseconds;

    public IndexWorkerCancellationDeadline(int graceMilliseconds)
    {
        if (graceMilliseconds < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(graceMilliseconds));
        }

        this.graceMilliseconds = graceMilliseconds;
    }

    public long? SignalledAtMilliseconds => signalledAtMilliseconds;

    public bool Observe(
        bool cancellationRequested,
        bool elapsedLimitReached,
        long elapsedMilliseconds)
    {
        if (signalledAtMilliseconds != null ||
            (!cancellationRequested && !elapsedLimitReached))
        {
            return false;
        }

        signalledAtMilliseconds = elapsedMilliseconds;
        return true;
    }

    public bool IsExpired(long elapsedMilliseconds)
    {
        return signalledAtMilliseconds != null &&
            elapsedMilliseconds - signalledAtMilliseconds.Value >= graceMilliseconds;
    }
}

internal static class IndexWorkerDiskSpace
{
    public static void RequireAvailable(
        string path,
        long minimumBytes,
        string code,
        string message)
    {
        if (minimumBytes == 0)
        {
            return;
        }

        long available;
        try
        {
            available = GetAvailableBytes(path);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            throw new IndexWorkerContractException(
                "resource_disk_probe",
                "Index Worker could not read the selected volume's available space.",
                exception);
        }

        if (available < minimumBytes)
        {
            throw new IndexWorkerContractException(code, message);
        }
    }

    public static long GetAvailableBytes(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var root = Path.GetPathRoot(Path.GetFullPath(path));
        if (string.IsNullOrWhiteSpace(root))
        {
            throw new ArgumentException("A volume root is required.", nameof(path));
        }

        var drive = new DriveInfo(root);
        if (!drive.IsReady)
        {
            throw new IOException("The selected volume is not ready.");
        }

        return drive.AvailableFreeSpace;
    }
}

internal sealed class IndexWorkerCpuWindow
{
    private readonly int windowMilliseconds;
    private readonly int maximumMilliCores;
    private readonly List<CpuSample> samples = new();

    public IndexWorkerCpuWindow(int windowMilliseconds, int maximumMilliCores)
    {
        this.windowMilliseconds = windowMilliseconds;
        this.maximumMilliCores = maximumMilliCores;
    }

    public long PeakMilliCores { get; private set; }

    public bool Observe(long elapsedMilliseconds, TimeSpan processorTime)
    {
        if (maximumMilliCores == 0)
        {
            return false;
        }

        samples.Add(new CpuSample(elapsedMilliseconds, processorTime.Ticks));
        var cutoff = elapsedMilliseconds - windowMilliseconds;
        while (samples.Count > 1 && samples[1].ElapsedMilliseconds <= cutoff)
        {
            samples.RemoveAt(0);
        }

        var baseline = samples[0];
        var elapsed = elapsedMilliseconds - baseline.ElapsedMilliseconds;
        if (elapsed < windowMilliseconds)
        {
            return false;
        }

        var processorTicks = Math.Max(0, processorTime.Ticks - baseline.ProcessorTicks);
        var milliCores = (long)Math.Ceiling(
            processorTicks / (double)TimeSpan.TicksPerMillisecond * 1000d / elapsed);
        PeakMilliCores = Math.Max(PeakMilliCores, milliCores);
        return milliCores > maximumMilliCores;
    }

    private sealed record CpuSample(long ElapsedMilliseconds, long ProcessorTicks);
}

internal sealed class IndexWorkerResourceGuard : IDisposable
{
    private readonly object sync = new();
    private readonly IndexWorkerLimits limits;
    private readonly string candidateDatabasePath;
    private readonly CancellationTokenSource cancellation;
    private readonly Action? failureSignalled;
    private readonly Stopwatch stopwatch = Stopwatch.StartNew();
    private readonly Process process = Process.GetCurrentProcess();
    private readonly IndexWorkerCpuWindow cpuWindow;
    private readonly IDisposable timer;
    private readonly IWorkerMemoryProbe memoryProbe;
    private readonly IIndexJobMonotonicClock memoryClock;
    private readonly long memoryClockStart;
    private readonly WorkerMemoryPressureTracker? memoryTracker;
    private readonly Action<string>? cancellationObserver;
    private long inputBytes;
    private long peakWorkingSetBytes;
    private long nextCheckpointSampleMilliseconds;
    private IndexWorkerContractException? failure;
    private int failureNotificationSignalled;
    private bool disposed;

    public IndexWorkerResourceGuard(
        IndexWorkerLimits limits,
        string candidateDatabasePath,
        CancellationToken cancellationToken,
        Action? failureSignalled = null,
        WorkerMemoryBudget? memoryBudget = null,
        IWorkerMemoryProbe? memoryProbe = null,
        IIndexJobMonotonicClock? memoryClock = null,
        IIndexWorkerHeartbeatTimerFactory? timerFactory = null,
        Action<string>? cancellationObserver = null)
    {
        this.limits = limits ?? throw new ArgumentNullException(nameof(limits));
        ArgumentException.ThrowIfNullOrWhiteSpace(candidateDatabasePath);
        this.candidateDatabasePath = Path.GetFullPath(candidateDatabasePath);
        this.failureSignalled = failureSignalled;
        this.cancellationObserver = cancellationObserver;
        memoryBudget?.Validate();
        this.memoryProbe = memoryProbe ?? SystemWorkerMemoryProbe.Instance;
        this.memoryClock = memoryClock ?? SystemIndexJobMonotonicClock.Instance;
        if (this.memoryClock.Frequency < 1) throw WorkerMemoryPolicy.Invalid("Memory clock frequency is invalid.");
        memoryClockStart = this.memoryClock.GetTimestamp();
        memoryTracker = memoryBudget == null ? null : new WorkerMemoryPressureTracker(memoryBudget);
        cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cpuWindow = new IndexWorkerCpuWindow(
            limits.CpuSampleWindowMilliseconds,
            limits.MaximumWorkerCpuMilliCores);
        Sample("startup");
        nextCheckpointSampleMilliseconds = limits.HeartbeatIntervalMilliseconds;
        timer = (timerFactory ?? SystemIndexWorkerHeartbeatTimerFactory.Instance)
            .CreatePeriodicTimer(SamplePeriodic, limits.HeartbeatIntervalMilliseconds);
    }

    public long ElapsedMilliseconds => stopwatch.ElapsedMilliseconds;

    public long PeakWorkingSetBytes => Volatile.Read(ref peakWorkingSetBytes);
    public WorkerMemorySummary? MemorySummary { get { lock (sync) return memoryTracker?.Capture(); } }
    internal void SampleMemoryCheckpoint() => Sample("memory_checkpoint", force: true);

    public CancellationToken CancellationToken => cancellation.Token;

    public void AdmitInput(long sourceBytes, long metaBytes)
    {
        IndexWorkerContractException? detected = null;
        lock (sync)
        {
            ThrowIfDisposed();
            if (failure != null)
            {
                throw failure;
            }

            long total;
            try
            {
                total = checked(inputBytes + sourceBytes + metaBytes);
            }
            catch (OverflowException exception)
            {
                detected = new IndexWorkerContractException(
                    "resource_input_bytes",
                    "Index Worker input-byte accounting overflowed.",
                    exception);
                total = long.MaxValue;
            }

            if (detected == null &&
                (sourceBytes < 0 || metaBytes < 0 || total > limits.MaximumInputBytes))
            {
                detected = new IndexWorkerContractException(
                    "resource_input_bytes",
                    "Index Worker input-byte budget was exceeded.");
            }
            else if (detected == null && sourceBytes > limits.MaximumSourceBytes)
            {
                detected = new IndexWorkerContractException(
                    "resource_source_bytes",
                    "Index Worker single-source byte budget was exceeded.");
            }

            if (detected == null)
            {
                inputBytes = total;
            }
            else
            {
                failure = detected;
            }
        }

        if (detected != null)
        {
            CancelForFailure();
            throw detected;
        }

        Checkpoint("input_bytes");
    }

    public void Checkpoint(string stage)
    {
        lock (sync)
        {
            ThrowIfDisposed();
            if (failure != null)
            {
                throw failure;
            }
        }

        cancellation.Token.ThrowIfCancellationRequested();
        if (stage == "before_publication" ||
            YamlResourceCostExperiment.LegacyCheckpointSampling ||
            stopwatch.ElapsedMilliseconds >= Volatile.Read(ref nextCheckpointSampleMilliseconds))
        {
            Sample(stage, force: stage == "before_publication");
        }
        if (TryGetFailure(out var guardFailure))
        {
            throw guardFailure;
        }

        cancellation.Token.ThrowIfCancellationRequested();
    }

    public bool TryGetFailure(out IndexWorkerContractException guardFailure)
    {
        lock (sync)
        {
            guardFailure = failure!;
            return failure != null;
        }
    }

    public void ObserveAfterCommit()
    {
        Sample("after_commit", enforce: false, force: true);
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
        }

        timer.Dispose();
        cancellation.Dispose();
        process.Dispose();
    }

    private void SamplePeriodic()
    {
        try
        {
            Sample("periodic");
        }
        catch (Exception exception)
        {
            RecordFailure(new IndexWorkerContractException(
                "resource_monitor_failure",
                "Index Worker periodic resource monitoring failed.",
                exception));
        }
    }

    private void Sample(string stage, bool enforce = true, bool force = false)
    {
        IndexWorkerContractException? detected = null;
        lock (sync)
        {
            if (disposed || failure != null)
            {
                return;
            }

            try
            {
                process.Refresh();
                var elapsed = stopwatch.ElapsedMilliseconds;
                if (!force && elapsed < nextCheckpointSampleMilliseconds &&
                    !string.Equals(stage, "periodic", StringComparison.Ordinal) &&
                    !string.Equals(stage, "startup", StringComparison.Ordinal))
                {
                    return;
                }
                nextCheckpointSampleMilliseconds = checked(
                    elapsed + limits.HeartbeatIntervalMilliseconds);
                var workingSet = memoryProbe.WorkingSetBytes;
                peakWorkingSetBytes = Math.Max(peakWorkingSetBytes, workingSet);
                if (enforce && memoryTracker != null)
                {
                    var timestamp = memoryClock.GetTimestamp();
                    var milliseconds = checked((long)((decimal)(timestamp - memoryClockStart) * 1000 /
                        memoryClock.Frequency));
                    var readable = memoryProbe.TryAvailablePhysicalBytes(out var available);
                    var memoryReason = memoryTracker.Observe(milliseconds, workingSet,
                        readable ? available : null, stage == "startup");
                    if (memoryReason != null) detected = Failure(memoryReason,
                        "Index Worker memory policy stopped execution at " + stage + ".");
                }
                else if (enforce && peakWorkingSetBytes > limits.MaximumWorkingSetBytes)
                {
                    detected = Failure(
                        "resource_working_set",
                        "Index Worker Working Set budget was exceeded at " + stage + ".");
                }
                else if (enforce && memoryTracker == null && limits.MinimumAvailableMemoryBytes != 0)
                {
                    if (!StableReader.SystemMemory.TryCapture(out var memory) || memory == null)
                    {
                        detected = Failure(
                            "resource_memory_probe",
                            "Index Worker could not read available physical memory.");
                    }
                    else if (memory.AvailablePhysical <
                        (ulong)limits.MinimumAvailableMemoryBytes)
                    {
                        detected = Failure(
                            "resource_available_memory",
                            "Index Worker protected system-memory reserve was crossed at " +
                            stage + ".");
                    }
                }

                if (enforce && detected == null &&
                    cpuWindow.Observe(elapsed, process.TotalProcessorTime))
                {
                    detected = Failure(
                        "resource_worker_cpu",
                        "Index Worker sustained CPU budget was exceeded at " + stage + ".");
                }

                if (enforce && detected == null && limits.MinimumAvailableDiskBytes != 0)
                {
                    var availableDisk = IndexWorkerDiskSpace.GetAvailableBytes(
                        candidateDatabasePath);
                    if (availableDisk < limits.MinimumAvailableDiskBytes)
                    {
                        detected = Failure(
                            "resource_available_disk",
                            "Index Worker protected disk reserve was crossed at " + stage + ".");
                    }
                }

                if (enforce && detected == null &&
                    CandidateDatabaseBytes(candidateDatabasePath) >
                        limits.MaximumCandidateDatabaseBytes)
                {
                    detected = Failure(
                        "resource_candidate_database",
                        "Index Worker candidate database byte budget was exceeded at " +
                        stage + ".");
                }
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException or ArgumentException)
            {
                detected = new IndexWorkerContractException(
                    "resource_probe_failure",
                    "Index Worker could not sample a required resource at " + stage + ".",
                    exception);
            }

            if (detected != null)
            {
                failure = detected;
            }
        }

        if (detected != null)
        {
            CancelForFailure();
        }
    }

    private void RecordFailure(IndexWorkerContractException detected)
    {
        var recorded = false;
        lock (sync)
        {
            if (!disposed && failure == null)
            {
                failure = detected;
                recorded = true;
            }
        }

        if (recorded)
        {
            CancelForFailure();
        }
    }

    private void CancelForFailure()
    {
        try { cancellationObserver?.Invoke(failure?.Code ?? "unknown"); } catch { }
        if (Interlocked.Exchange(ref failureNotificationSignalled, 1) == 0)
        {
            try
            {
                failureSignalled?.Invoke();
            }
            catch (Exception exception) when (
                exception is IOException or ProjectServiceContractException or
                    ObjectDisposedException)
            {
            }
        }

        try
        {
            cancellation.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
    }

    private static IndexWorkerContractException Failure(string code, string message)
    {
        return new IndexWorkerContractException(code, message);
    }

    private static long CandidateDatabaseBytes(string databasePath)
    {
        long total = 0;
        foreach (var path in new[]
        {
            databasePath,
            databasePath + "-journal",
            databasePath + "-wal",
            databasePath + "-shm"
        })
        {
            try
            {
                var info = new FileInfo(path);
                info.Refresh();
                if (!info.Exists)
                {
                    continue;
                }

                var length = info.Length;
                total = total > long.MaxValue - length
                    ? long.MaxValue
                    : total + length;
            }
            catch (FileNotFoundException)
            {
                // SQLite DELETE-journal sidecars may disappear between metadata probes.
            }
            catch (DirectoryNotFoundException)
            {
                // Owned staging can be retired immediately after a terminal checkpoint.
            }
        }

        return total;
    }
}

internal sealed record IndexWorkerHeartbeatMetrics(
    long Sequence,
    long ProcessedRecords,
    long UpdateCount,
    long DurableWriteCount,
    long DurableWriteMicroseconds);

internal interface IIndexWorkerHeartbeatTimerFactory
{
    IDisposable CreatePeriodicTimer(Action tick, int intervalMilliseconds);
}

internal sealed class SystemIndexWorkerHeartbeatTimerFactory : IIndexWorkerHeartbeatTimerFactory
{
    public static SystemIndexWorkerHeartbeatTimerFactory Instance { get; } = new();

    private SystemIndexWorkerHeartbeatTimerFactory()
    {
    }

    public IDisposable CreatePeriodicTimer(Action tick, int intervalMilliseconds)
    {
        ArgumentNullException.ThrowIfNull(tick);
        return new Timer(
            static state => ((Action)state!).Invoke(),
            tick,
            intervalMilliseconds,
            intervalMilliseconds);
    }
}

internal sealed class IndexWorkerHeartbeat : IDisposable
{
    private readonly object sync = new();
    private readonly string jobId;
    private readonly string launchId;
    private readonly int processId = Environment.ProcessId;
    private readonly long processStartUtcTicks = Process.GetCurrentProcess()
        .StartTime.ToUniversalTime().Ticks;
    private readonly long totalRecords;
    private readonly Action<IndexWorkerStatus> durablePublisher;
    private readonly Func<DateTimeOffset> utcNow;
    private readonly IDisposable timer;
    private string phase = "starting";
    private long sequence;
    private long processedRecords;
    private long updateCount;
    private long durableWriteStopwatchTicks;
    private bool cancellationRequested;
    private bool disposed;

    public IndexWorkerHeartbeat(
        ProjectServicePaths projectPaths,
        string statusPath,
        string jobId,
        long totalRecords,
        int intervalMilliseconds,
        Action<IndexWorkerStatus>? durablePublisher = null,
        IIndexWorkerHeartbeatTimerFactory? timerFactory = null,
        Func<DateTimeOffset>? utcNow = null,
        string? launchId = null)
    {
        this.jobId = jobId;
        this.launchId = launchId ?? "00000000-0000-4000-8000-000000000000";
        ExternalControlProtocol.RequireUuidV4(this.launchId, "worker_launch_id");
        this.totalRecords = totalRecords;
        this.durablePublisher = durablePublisher ?? (status =>
            IndexWorkerProtocol.WriteStatus(projectPaths, statusPath, status));
        this.utcNow = utcNow ?? (() => DateTimeOffset.UtcNow);
        PublishLocked();
        timer = (timerFactory ?? SystemIndexWorkerHeartbeatTimerFactory.Instance)
            .CreatePeriodicTimer(Tick, intervalMilliseconds);
    }

    public long Sequence
    {
        get
        {
            lock (sync)
            {
                return sequence;
            }
        }
    }

    public long ProcessedRecords
    {
        get
        {
            lock (sync)
            {
                return processedRecords;
            }
        }
    }

    public IndexWorkerHeartbeatMetrics CaptureMetrics()
    {
        lock (sync)
        {
            return new IndexWorkerHeartbeatMetrics(
                sequence,
                processedRecords,
                updateCount,
                sequence,
                ToMicroseconds(durableWriteStopwatchTicks));
        }
    }

    public void Update(string nextPhase, long processed, bool cancelled)
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            updateCount = checked(updateCount + 1);
            var publishImmediately = !string.Equals(phase, nextPhase, StringComparison.Ordinal) ||
                (!cancellationRequested && cancelled);
            phase = nextPhase;
            processedRecords = Math.Max(processedRecords, processed);
            cancellationRequested |= cancelled;
            if (publishImmediately)
            {
                PublishLocked();
            }
        }
    }

    public void MarkCancellationRequested()
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (cancellationRequested)
            {
                return;
            }

            cancellationRequested = true;
            PublishLocked();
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
            timer.Dispose();
        }
    }

    private void Tick()
    {
        if (!Monitor.TryEnter(sync))
        {
            return;
        }

        try
        {
            if (disposed)
            {
                return;
            }

            try
            {
                PublishLocked();
            }
            catch (IOException)
            {
            }
        }
        finally
        {
            Monitor.Exit(sync);
        }
    }

    private void PublishLocked()
    {
        var nextSequence = checked(sequence + 1);
        var started = Stopwatch.GetTimestamp();
        durablePublisher(
            new IndexWorkerStatus(
                IndexWorkerStatus.ExpectedSchema,
                jobId,
                launchId,
                processId,
                processStartUtcTicks,
                phase,
                nextSequence,
                utcNow(),
                processedRecords,
                totalRecords,
                cancellationRequested));
        sequence = nextSequence;
        durableWriteStopwatchTicks = checked(
            durableWriteStopwatchTicks + Stopwatch.GetTimestamp() - started);
    }

    private static long ToMicroseconds(long stopwatchTicks)
    {
        return checked(stopwatchTicks * 1_000_000L / Stopwatch.Frequency);
    }
}
