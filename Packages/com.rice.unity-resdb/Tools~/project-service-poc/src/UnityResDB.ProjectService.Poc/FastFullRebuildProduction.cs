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
    string? CoveragePolicyIdentity = null)
{
    public const string ExpectedSchema = "fast_full_rebuild_result_v1";
    public const string ScopedSchema = "full_rebuild_result_v2";

    public static string SchemaFor(SourceEpochWorkerFastHandoff handoff) =>
        handoff.CoveragePolicyIdentity == null ? ExpectedSchema : ScopedSchema;

    public void Validate(SourceEpochWorkerFastHandoff handoff)
    {
        ArgumentNullException.ThrowIfNull(handoff);
        if (Schema != SchemaFor(handoff) ||
            CoveragePolicyIdentity != handoff.CoveragePolicyIdentity ||
            CommandIdentity != handoff.CommandIdentity ||
            ProfileIdentity != handoff.ProfileIdentity || ResultIdentity != handoff.ResultIdentity ||
            ResultIdentity != (handoff.CoveragePolicyIdentity == null
                ? SourceEpochWorkerFastHandoff.ExpectedResultIdentity
                : SourceEpochWorkerFastHandoff.ScopedResultIdentity) ||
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
        }
        else
        {
            if (Reason.Length == 0 || ActiveGenerationBefore != ActiveGenerationAfter ||
                ReceiptSha256.Length != 0 || CandidateStatus.Length != 0)
            {
                throw Invalid("Non-published Fast result changed the active generation or retained publication fields.");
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

internal static partial class IndexWorkerProtocol
{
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
}

internal sealed class FastFullRebuildProgressObserver : ISourceEpochProductionObserver
{
    private readonly object sync = new();
    private string phase = "reconciling";
    private long processedRecords;
    private long totalRecords;

    public void Observe(SourceEpochProductionObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        lock (sync)
        {
            phase = observation.Phase switch
            {
                SourceEpochProductionPhases.InventoryCapture => "validating_manifest",
                SourceEpochProductionPhases.ManifestScan or
                    SourceEpochProductionPhases.ManifestReady or
                    SourceEpochProductionPhases.RouteStarting or
                    SourceEpochProductionPhases.RouteCompleted or
                    SourceEpochProductionPhases.Progress or
                    SourceEpochProductionPhases.AggregatorStarted => "building_candidate",
                SourceEpochProductionPhases.AggregatorCompleted => "publishing",
                SourceEpochProductionPhases.SessionDisposed => "publishing",
                _ => phase
            };
            processedRecords = Math.Max(processedRecords, observation.ProcessedRecords);
            totalRecords = Math.Max(totalRecords, observation.TotalRecords);
        }
    }

    public (string Phase, long ProcessedRecords, long TotalRecords) Capture()
    {
        lock (sync)
        {
            return (phase, processedRecords, totalRecords);
        }
    }
}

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

internal sealed class FastWorkerProductionPhaseObserver : ISourceEpochProductionObserver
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
    public static async Task<int> RunAsync(ProjectServicePaths paths, string handoffPath)
    {
        var handoffEvidence = IndexWorkerProtocol.ReadFastHandoff(paths, handoffPath);
        var handoff = handoffEvidence.Handoff;
        var sourceEpochPaths = new SourceEpochWorkerPaths(paths, handoff.JobId);
        var workerPaths = new IndexWorkerPaths(paths, handoff.JobId);
        using var workerLock = new FileStream(
            workerPaths.WorkerLockPath,
            FileMode.OpenOrCreate,
            FileAccess.ReadWrite,
            FileShare.None);
        using var process = Process.GetCurrentProcess();
        var processStartUtcTicks = process.StartTime.ToUniversalTime().Ticks;
        var progress = new FastFullRebuildProgressObserver();
        using var cancellation = new CancellationTokenSource();
        var phaseTimer = IndexJobPhaseTimer.TryStart(IndexJobPhaseTimingContract.WorkerPhases);
        var phaseBoundaries = new FastWorkerPhaseBoundaries(phaseTimer);
        var heartbeatSequence = 0L;
        var stopwatch = Stopwatch.StartNew();
        var phaseTerminalEntered = false;
        var monitor = MonitorCancellationAsync(workerPaths.CancelPath, cancellation);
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
                        progress,
                        phaseBoundaries),
                    publicationObserver: new FastWorkerPublicationPhaseObserver(
                        phaseBoundaries))
                .RunAsync(handoffPath, cancellation.Token)
                .ConfigureAwait(false);
            var activeAfter = publisher.ReadActive()?.Generation ?? "";
            var metrics = run.WorkerMetrics;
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
                run.Reason,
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
                run.Published ? publisher.ReadActive()?.DatabaseBytes ?? 0 : 0,
                stopwatch.ElapsedMilliseconds,
                process.PeakWorkingSet64,
                handoff.CoveragePolicyIdentity);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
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
                SourceEpochReason.Cancelled,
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

        IndexWorkerProtocol.WriteFastResult(paths, sourceEpochPaths.ResultPath, result, handoff);
        if (!phaseTerminalEntered)
        {
            phaseBoundaries.EnterTerminalWriteCleanup();
        }
        var phaseSnapshot = phaseTimer?.Stop();
        if (phaseSnapshot != null)
        {
            var timingStore = new IndexJobTimingStore(paths, handoff.JobId);
            var timingReceipt = IndexJobPhaseTimingDiagnostics.TryCreateWorkerReceipt(
                handoff,
                result,
                phaseSnapshot,
                handoffEvidence.Sha256,
                IndexWorkerProtocol.ComputeSha256(sourceEpochPaths.ResultPath));
            if (timingReceipt != null)
            {
                timingStore.PublishWorker(timingReceipt);
            }
        }
        var finalProgress = progress.Capture();
        IndexWorkerProtocol.WriteStatus(
            paths,
            workerPaths.StatusPath,
            new IndexWorkerStatus(
                IndexWorkerStatus.ExpectedSchema,
                handoff.JobId,
                handoff.WorkerLaunchId,
                process.Id,
                processStartUtcTicks,
                result.Outcome switch
                {
                    SourceEpochOutcome.Converged => "completed",
                    SourceEpochOutcome.Cancelled => "cancelled",
                    SourceEpochOutcome.Blocked => "blocked",
                    _ => "failed"
                },
                ++heartbeatSequence,
                DateTimeOffset.UtcNow,
                result.ProcessedRecords,
                result.TotalRecords,
                result.Outcome == SourceEpochOutcome.Cancelled));
        return result.Published ? 0 : result.Outcome == SourceEpochOutcome.Cancelled ? 2 : 1;

        async Task PublishHeartbeatAsync()
        {
            while (!cancellation.IsCancellationRequested)
            {
                var observed = progress.Capture();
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
                        cancellation.IsCancellationRequested));
                await Task.Delay(
                    handoff.ExecutionProfile.Limits.HeartbeatIntervalMilliseconds,
                    cancellation.Token).ConfigureAwait(false);
            }
        }
    }

    private static async Task MonitorCancellationAsync(
        string cancelPath,
        CancellationTokenSource cancellation)
    {
        while (!cancellation.IsCancellationRequested)
        {
            if (File.Exists(cancelPath))
            {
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
        Action? duplicateLaunchRejected)
    {
        var fastPaths = new SourceEpochWorkerPaths(paths, handoff.JobId);
        var workerPaths = new IndexWorkerPaths(paths, handoff.JobId);
        Directory.CreateDirectory(workerPaths.WorkerRoot);
        Directory.CreateDirectory(workerPaths.ControlRoot);
        FileStream launchLock;
        try
        {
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
            var startInfo = CreateStartInfo(fastPaths.HandoffPath);
            using var process = Process.Start(startInfo) ?? throw new IndexWorkerContractException(
                "fast_full_rebuild_start_failed",
                "The Fast Full Rebuild Worker process could not be created.");
            var processStartUtcTicks = process.StartTime.ToUniversalTime().Ticks;
            try
            {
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
            var cancellationDeadline = new IndexWorkerCancellationDeadline(
                handoff.ExecutionProfile.Limits.CancellationGraceMilliseconds);
            while (!process.HasExited)
            {
                var elapsed = stopwatch.ElapsedMilliseconds;
                if (cancellationDeadline.Observe(
                    cancellationToken.IsCancellationRequested,
                    elapsed >= handoff.ExecutionProfile.Limits.MaximumElapsedMilliseconds,
                    elapsed))
                {
                    WriteCancellationSignal(workerPaths.CancelPath);
                }
                if (cancellationDeadline.IsExpired(elapsed))
                {
                    process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync().ConfigureAwait(false);
                    throw new IndexWorkerContractException(
                        "index_worker_cancellation_grace_exceeded",
                        "Fast Full Rebuild Worker ignored cancellation beyond its profile grace period.");
                }
                await Task.Delay(25).ConfigureAwait(false);
                process.Refresh();
            }

            await process.WaitForExitAsync().ConfigureAwait(false);
            if (!File.Exists(fastPaths.ResultPath))
            {
                throw new IndexWorkerContractException(
                    "index_worker_result_missing_after_launch",
                    $"Fast Full Rebuild Worker exited with code {process.ExitCode} without a terminal result.");
            }
            var status = IndexWorkerProtocol.ReadStatus(paths, workerPaths.StatusPath);
            if (status.JobId != handoff.JobId || status.LaunchId != handoff.WorkerLaunchId ||
                status.ProcessId != process.Id || status.ProcessStartUtcTicks != processStartUtcTicks)
            {
                throw new IndexWorkerContractException(
                    "index_worker_launch_identity_mismatch",
                    "Fast Full Rebuild Worker status does not match the launched process.");
            }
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
        string? commandIdentity = null)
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

        timing?.EnterManifestBuild();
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
            roundDeadlineMilliseconds: Math.Min(
                600_000,
                profile.Limits.MaximumElapsedMilliseconds),
            requireCompleteCandidate: requireCompleteCandidate,
            deferLargeYaml: deferLargeYaml,
            commandIdentity: commandIdentity);
        IndexWorkerProtocol.WriteFastHandoff(paths, fastPaths.HandoffPath, handoff);
        timing?.EnterWorkerLaunchHandoff();
        try
        {
            return await new FastFullRebuildWorkerLauncher(paths, assemblyPath)
                .ExecuteAsync(handoff, cancellationToken, launchObserver, duplicateLaunchRejected)
                .ConfigureAwait(false);
        }
        catch (Exception exception)
        {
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
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                handoff.CoveragePolicyIdentity);
            IndexWorkerProtocol.WriteFastResult(paths, fastPaths.ResultPath, failed, handoff);
            return failed;
        }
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
            var deadline = Stopwatch.StartNew();
            while (probe.Matches(
                lifecycle.WorkerProcessId, lifecycle.WorkerProcessStartUtcTicks))
            {
                if (File.Exists(fastPaths.ResultPath))
                {
                    return ReadRecoveredResult(paths, configuration, commandId);
                }
                if (deadline.ElapsedMilliseconds > handoff.ExecutionProfile.Limits.MaximumElapsedMilliseconds)
                {
                    throw new ProjectServiceContractException(
                        "index_worker_recovery_pending",
                        "The original Fast Worker is still live beyond its recovery deadline.");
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
            handoff.CoveragePolicyIdentity);
        IndexWorkerProtocol.WriteFastResult(paths, fastPaths.ResultPath, blocked, handoff);
        return blocked;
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
