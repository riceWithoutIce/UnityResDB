using System.Diagnostics;

namespace Rice.UnityResDB.ProjectService;

internal interface IIndexJobMonotonicClock
{
    long Frequency { get; }

    long GetTimestamp();
}

internal sealed class SystemIndexJobMonotonicClock : IIndexJobMonotonicClock
{
    public static readonly SystemIndexJobMonotonicClock Instance = new();

    private SystemIndexJobMonotonicClock()
    {
    }

    public long Frequency => Stopwatch.Frequency;

    public long GetTimestamp() => Stopwatch.GetTimestamp();
}

internal sealed record IndexJobTimingPhase(
    string Name,
    bool Entered,
    bool Completed,
    long DurationTicks);

internal sealed record IndexJobTimingSnapshot(
    long ClockFrequencyHz,
    long TotalDurationTicks,
    IReadOnlyList<IndexJobTimingPhase> Phases);

internal static class IndexJobPhaseTimingContract
{
    public const string WorkerSchema = "resdb-index-worker-phase-timing-v1";
    public const string ServiceSchema = "resdb-index-job-timing-v1";
    public const string WorkerTimingValid = "valid";
    public const string WorkerTimingNotApplicable = "not_applicable";
    public const string WorkerTimingInvalid = "invalid";
    public const string WorkerTimingMissing = "worker_timing_missing";
    public const string WorkerTimingMalformed = "worker_timing_malformed";
    public const string WorkerTimingIdentityMismatch = "worker_timing_identity_mismatch";

    public static readonly string[] WorkerPhases =
    {
        "bootstrap_recovery",
        "manifest_baseline",
        "candidate_build",
        "candidate_validation",
        "publication",
        "terminal_write_cleanup"
    };

    public static readonly string[] ServicePhases =
    {
        "admission_claim",
        "manifest_build",
        "worker_launch_handoff",
        "worker_wait",
        "terminal_convergence"
    };

    public static void ValidateSnapshot(
        long frequency,
        long total,
        IReadOnlyList<IndexJobTimingPhase> phases,
        IReadOnlyList<string> expected)
    {
        ExternalControlProtocol.RequireSafe(frequency, "clock_frequency_hz", positive: true);
        ExternalControlProtocol.RequireSafe(total, "total_duration_ticks");
        ArgumentNullException.ThrowIfNull(phases);
        if (phases.Count != expected.Count)
        {
            throw Invalid("The timing receipt has an incomplete phase array.");
        }
        if (!phases[0].Entered)
        {
            throw Invalid("The timing receipt did not enter its first phase.");
        }

        long sum = 0;
        var sawGap = false;
        var sawInterruptedPhase = false;
        for (var index = 0; index < expected.Count; index++)
        {
            var phase = phases[index] ?? throw Invalid("A timing phase is null.");
            if (!string.Equals(phase.Name, expected[index], StringComparison.Ordinal) ||
                phase.DurationTicks < 0 || phase.DurationTicks > ExternalControlProtocol.MaximumSafeInteger ||
                phase.Completed && !phase.Entered ||
                !phase.Entered && phase.DurationTicks != 0)
            {
                throw Invalid("The timing phase shape or order is invalid.");
            }

            var terminal = index == expected.Count - 1;
            if (!terminal)
            {
                if (!phase.Entered)
                {
                    sawGap = true;
                }
                else
                {
                    if (sawGap)
                    {
                        throw Invalid("A non-terminal phase was entered after an omitted phase.");
                    }

                    if (!phase.Completed)
                    {
                        if (sawInterruptedPhase)
                        {
                            throw Invalid("More than one non-terminal phase is interrupted.");
                        }

                        sawInterruptedPhase = true;
                        sawGap = true;
                    }
                }
            }
            else if (!phase.Entered || !phase.Completed)
            {
                throw Invalid("A published timing receipt requires completed terminal convergence.");
            }

            try
            {
                sum = checked(sum + phase.DurationTicks);
            }
            catch (OverflowException exception)
            {
                throw new ProjectServiceContractException(
                    "index_job_timing_overflow",
                    "Timing duration arithmetic overflowed.",
                    exception);
            }
        }

        if (sum != total)
        {
            throw Invalid("The timing total does not equal the exact phase sum.");
        }
    }

    private static ProjectServiceContractException Invalid(string message) =>
        new("index_job_timing_invalid", message);
}

internal sealed class IndexJobPhaseTimer
{
    private readonly object gate = new();
    private readonly IIndexJobMonotonicClock clock;
    private readonly string[] names;
    private readonly long[] durations;
    private readonly bool[] entered;
    private readonly bool[] completed;
    private long phaseStart;
    private int current;
    private bool stopped;
    private bool faulted;

    private IndexJobPhaseTimer(
        IReadOnlyList<string> phaseNames,
        IIndexJobMonotonicClock clock)
    {
        ArgumentNullException.ThrowIfNull(phaseNames);
        this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
        ExternalControlProtocol.RequireSafe(clock.Frequency, "clock_frequency_hz", positive: true);
        names = phaseNames.ToArray();
        if (names.Length < 2)
        {
            throw new ArgumentException("A phase timer requires at least two phases.", nameof(phaseNames));
        }

        durations = new long[names.Length];
        entered = new bool[names.Length];
        completed = new bool[names.Length];
        phaseStart = clock.GetTimestamp();
        if (phaseStart < 0)
        {
            throw new InvalidOperationException("The monotonic clock returned a negative timestamp.");
        }

        entered[0] = true;
    }

    public static IndexJobPhaseTimer? TryStart(
        IReadOnlyList<string> phaseNames,
        IIndexJobMonotonicClock? clock = null)
    {
        try
        {
            return new IndexJobPhaseTimer(
                phaseNames,
                clock ?? SystemIndexJobMonotonicClock.Instance);
        }
        catch
        {
            return null;
        }
    }

    public void MoveTo(string phaseName)
    {
        TryMutate(() =>
        {
            var next = current + 1;
            if (next >= names.Length - 1 ||
                !string.Equals(names[next], phaseName, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The timing phase transition is out of order.");
            }

            var boundary = clock.GetTimestamp();
            FinishCurrent(boundary, completedNormally: true);
            current = next;
            entered[current] = true;
            phaseStart = boundary;
        });
    }

    public void EnterTerminal(bool completedCurrentPhase)
    {
        TryMutate(() =>
        {
            if (current == names.Length - 1)
            {
                return;
            }

            var boundary = clock.GetTimestamp();
            FinishCurrent(boundary, completedCurrentPhase);
            current = names.Length - 1;
            entered[current] = true;
            phaseStart = boundary;
        });
    }

    public IndexJobTimingSnapshot? Stop()
    {
        lock (gate)
        {
            if (faulted || stopped || current != names.Length - 1)
            {
                return null;
            }

            try
            {
                FinishCurrent(clock.GetTimestamp(), completedNormally: true);
                stopped = true;
                var phases = names.Select((name, index) => new IndexJobTimingPhase(
                    name,
                    entered[index],
                    completed[index],
                    durations[index])).ToArray();
                long total = 0;
                foreach (var duration in durations)
                {
                    total = checked(total + duration);
                }

                IndexJobPhaseTimingContract.ValidateSnapshot(
                    clock.Frequency,
                    total,
                    phases,
                    names);
                return new IndexJobTimingSnapshot(clock.Frequency, total, phases);
            }
            catch
            {
                faulted = true;
                return null;
            }
        }
    }

    private void TryMutate(Action mutation)
    {
        lock (gate)
        {
            if (faulted || stopped)
            {
                return;
            }

            try
            {
                mutation();
            }
            catch
            {
                faulted = true;
            }
        }
    }

    private void FinishCurrent(long now, bool completedNormally)
    {
        var elapsed = checked(now - phaseStart);
        if (elapsed < 0)
        {
            throw new InvalidOperationException("The monotonic clock regressed.");
        }

        durations[current] = checked(durations[current] + elapsed);
        completed[current] = completedNormally;
    }
}

internal sealed record IndexWorkerPhaseTimingReceipt(
    string Schema,
    string JobId,
    string RequestSchema,
    string RequestSha256,
    string WorkerLaunchId,
    string ResultSchema,
    string ResultSha256,
    string TerminalOutcome,
    string PublishedGeneration,
    long ClockFrequencyHz,
    long TotalDurationTicks,
    IReadOnlyList<IndexJobTimingPhase> Phases)
{
    public void Validate()
    {
        if (Schema != IndexJobPhaseTimingContract.WorkerSchema ||
            !IndexWorkerProtocol.IsJobId(JobId) ||
            RequestSchema is not (IndexWorkerRequest.ExpectedSchema or
                IndexWorkerRequest.MemorySchema or SourceEpochWorkerFastHandoff.MemorySchema or
                SourceEpochWorkerFastHandoff.ExpectedSchema or
                SourceEpochWorkerFastHandoff.ScopedSchema or
                SourceEpochWorkerFastHandoff.MetaCoverageSchema) ||
            ResultSchema is not (IndexWorkerResult.ExpectedSchema or
                IndexWorkerResult.MemorySchema or FastFullRebuildWorkerResult.MemorySchema or
                FastFullRebuildWorkerResult.ExpectedSchema or
                FastFullRebuildWorkerResult.ScopedSchema or
                FastFullRebuildWorkerResult.MetaCoverageSchema) ||
            TerminalOutcome is not ("published" or "failed" or "cancelled"))
        {
            throw Invalid("Worker timing identity is invalid.");
        }

        ExternalControlProtocol.RequireSha256(RequestSha256, "worker_timing.request_sha256");
        ExternalControlProtocol.RequireUuidV4(WorkerLaunchId, "worker_timing.worker_launch_id");
        ExternalControlProtocol.RequireSha256(ResultSha256, "worker_timing.result_sha256");
        if (TerminalOutcome == "published")
        {
            ExternalControlProtocol.RequireUuidV4(
                PublishedGeneration,
                "worker_timing.published_generation");
        }
        else if (PublishedGeneration.Length != 0)
        {
            throw Invalid("Non-published Worker timing cannot name a generation.");
        }

        IndexJobPhaseTimingContract.ValidateSnapshot(
            ClockFrequencyHz,
            TotalDurationTicks,
            Phases,
            IndexJobPhaseTimingContract.WorkerPhases);
    }

    private static ProjectServiceContractException Invalid(string message) =>
        new("index_worker_phase_timing_invalid", message);
}

internal sealed record IndexWorkerTimingObservation(
    string Status,
    string Schema,
    string Sha256,
    string InvalidReason)
{
    public static IndexWorkerTimingObservation NotApplicable() =>
        new(IndexJobPhaseTimingContract.WorkerTimingNotApplicable, "", "", "");

    public static IndexWorkerTimingObservation Invalid(string reason) =>
        new(IndexJobPhaseTimingContract.WorkerTimingInvalid, "", "", reason);

    public static IndexWorkerTimingObservation Valid(string sha256) =>
        new(
            IndexJobPhaseTimingContract.WorkerTimingValid,
            IndexJobPhaseTimingContract.WorkerSchema,
            sha256,
            "");
}

internal sealed record IndexJobTimingReceipt(
    string Schema,
    string JobId,
    string JobKind,
    string Origin,
    string ProjectId,
    string ConfigurationHash,
    string CommandId,
    string Command,
    string Authority,
    string RequestSha256,
    string ClaimSha256,
    string AckSha256,
    string TerminalOutcome,
    string PublishedGeneration,
    string ResultSchema,
    string ResultSha256,
    string LifecycleSchema,
    string LifecycleSha256,
    string WorkerLaunchId,
    string WorkerTimingStatus,
    string WorkerTimingSchema,
    string WorkerTimingSha256,
    string WorkerTimingInvalidReason,
    long ClockFrequencyHz,
    long TotalDurationTicks,
    IReadOnlyList<IndexJobTimingPhase> Phases)
{
    public void Validate()
    {
        if (Schema != IndexJobPhaseTimingContract.ServiceSchema ||
            !IndexWorkerProtocol.IsJobId(JobId) ||
            !Enum.TryParse<IndexJobKind>(JobKind, ignoreCase: false, out var parsedKind) ||
            !Enum.IsDefined(parsedKind) || Origin is not ("external" or "internal") ||
            TerminalOutcome is not ("published" or "failed" or "cancelled" or "blocked") ||
            ResultSchema is not (FastFullRebuildWorkerResult.ExpectedSchema or
                FastFullRebuildWorkerResult.ScopedSchema or
                FastFullRebuildWorkerResult.MetaCoverageSchema or
                FastFullRebuildWorkerResult.MemorySchema or IndexWorkerResult.MemorySchema or
                IndexWorkerResult.ExpectedSchema or
                IndexLifecycleServiceTerminal.ExpectedSchema) ||
            (TerminalOutcome == "blocked" &&
                (Command is not ("fast_full_rebuild_v1" or "full_rebuild_v1" or
                        "full_rebuild_v2") ||
                 ResultSchema != FastFullRebuildWorkerResult.MemorySchema && ResultSchema != (Command switch
                 {
                     "full_rebuild_v2" => FastFullRebuildWorkerResult.MetaCoverageSchema,
                     "full_rebuild_v1" => FastFullRebuildWorkerResult.ScopedSchema,
                     _ => FastFullRebuildWorkerResult.ExpectedSchema
                 }))) ||
            LifecycleSchema != IndexLifecycleReceipt.ExpectedSchema)
        {
            throw Invalid("Service timing identity is invalid.");
        }

        ExternalControlProtocol.RequireUuidV4(ProjectId, "job_timing.project_id");
        ExternalControlProtocol.RequireSha256(ConfigurationHash, "job_timing.configuration_hash");
        ExternalControlProtocol.RequireSha256(ResultSha256, "job_timing.result_sha256");
        ExternalControlProtocol.RequireSha256(LifecycleSha256, "job_timing.lifecycle_sha256");
        if (TerminalOutcome == "published")
        {
            ExternalControlProtocol.RequireUuidV4(
                PublishedGeneration,
                "job_timing.published_generation");
        }
        else if (PublishedGeneration.Length != 0)
        {
            throw Invalid("Non-published Service timing cannot name a generation.");
        }

        if (Origin == "external")
        {
            ExternalControlProtocol.RequireUuidV4(CommandId, "job_timing.command_id");
            var commandMatchesJobKind = Command switch
            {
                "full_rebuild_v2" or "full_rebuild_v1" or "fast_full_rebuild_v1" or
                    "full_index" =>
                    parsedKind is IndexJobKind.FirstFull or IndexJobKind.ManualFull,
                "incremental_index" => parsedKind == IndexJobKind.Incremental,
                _ => false
            };
            if (!commandMatchesJobKind || Authority != ExternalControlProtocol.CommandAuthority)
            {
                throw Invalid("External Service timing command identity is invalid.");
            }

            ExternalControlProtocol.RequireSha256(RequestSha256, "job_timing.request_sha256");
            ExternalControlProtocol.RequireSha256(ClaimSha256, "job_timing.claim_sha256");
            ExternalControlProtocol.RequireSha256(AckSha256, "job_timing.ack_sha256");
        }
        else if (CommandId.Length != 0 || Command.Length != 0 || Authority.Length != 0 ||
                 RequestSha256.Length != 0 || ClaimSha256.Length != 0 || AckSha256.Length != 0)
        {
            throw Invalid("Internal Service timing contains external control identity.");
        }

        if (WorkerTimingStatus == IndexJobPhaseTimingContract.WorkerTimingNotApplicable)
        {
            RequireWorkerAbsence(requireLaunchIdentity: false, requireReason: false);
        }
        else if (WorkerTimingStatus == IndexJobPhaseTimingContract.WorkerTimingInvalid)
        {
            ExternalControlProtocol.RequireUuidV4(WorkerLaunchId, "job_timing.worker_launch_id");
            if (WorkerTimingSchema.Length != 0 || WorkerTimingSha256.Length != 0 ||
                WorkerTimingInvalidReason is not (
                    IndexJobPhaseTimingContract.WorkerTimingMissing or
                    IndexJobPhaseTimingContract.WorkerTimingMalformed or
                    IndexJobPhaseTimingContract.WorkerTimingIdentityMismatch))
            {
                throw Invalid("Invalid Worker timing classification is inconsistent.");
            }
        }
        else if (WorkerTimingStatus == IndexJobPhaseTimingContract.WorkerTimingValid)
        {
            ExternalControlProtocol.RequireUuidV4(WorkerLaunchId, "job_timing.worker_launch_id");
            if (WorkerTimingSchema != IndexJobPhaseTimingContract.WorkerSchema ||
                WorkerTimingInvalidReason.Length != 0)
            {
                throw Invalid("Valid Worker timing classification is inconsistent.");
            }

            ExternalControlProtocol.RequireSha256(
                WorkerTimingSha256,
                "job_timing.worker_timing_sha256");
        }
        else
        {
            throw Invalid("Worker timing status is invalid.");
        }

        IndexJobPhaseTimingContract.ValidateSnapshot(
            ClockFrequencyHz,
            TotalDurationTicks,
            Phases,
            IndexJobPhaseTimingContract.ServicePhases);
    }

    private void RequireWorkerAbsence(bool requireLaunchIdentity, bool requireReason)
    {
        if ((!requireLaunchIdentity && WorkerLaunchId.Length != 0) ||
            WorkerTimingSchema.Length != 0 || WorkerTimingSha256.Length != 0 ||
            (!requireReason && WorkerTimingInvalidReason.Length != 0))
        {
            throw Invalid("Worker timing canonical absence is inconsistent.");
        }
    }

    private static ProjectServiceContractException Invalid(string message) =>
        new("index_job_timing_receipt_invalid", message);
}

internal sealed class IndexJobTimingStore
{
    private readonly ProjectServicePaths projectPaths;
    private readonly ExternalControlPaths controlPaths;
    private readonly IExternalControlAtomicReplace atomicReplace;

    public IndexJobTimingStore(
        ProjectServicePaths projectPaths,
        string jobId,
        IExternalControlAtomicReplace? atomicReplace = null)
    {
        ArgumentNullException.ThrowIfNull(projectPaths);
        this.projectPaths = projectPaths;
        var paths = new IndexWorkerPaths(projectPaths, jobId);
        controlPaths = new ExternalControlPaths(projectPaths, paths.ControlRoot);
        this.atomicReplace = atomicReplace ?? SystemExternalControlAtomicReplace.Instance;
        WorkerPath = paths.WorkerPhaseTimingPath;
        ServicePath = paths.JobTimingPath;
        RequestPath = paths.RequestPath;
        FastHandoffPath = new SourceEpochWorkerPaths(projectPaths, jobId).HandoffPath;
    }

    public string WorkerPath { get; }

    public string ServicePath { get; }

    public string RequestPath { get; }

    public string FastHandoffPath { get; }

    public ProjectServicePaths ProjectPaths => projectPaths;

    public int WorkerDurablePublicationCount { get; private set; }

    public int ServiceDurablePublicationCount { get; private set; }

    public IndexWorkerPhaseTimingReceipt? ReadWorker()
    {
        if (!File.Exists(WorkerPath))
        {
            return null;
        }

        return ExternalControlProtocol.ReadCanonical<IndexWorkerPhaseTimingReceipt>(
            controlPaths,
            WorkerPath,
            "Index Worker phase timing receipt",
            value => value.Validate());
    }

    public IndexJobTimingReceipt? ReadService()
    {
        if (!File.Exists(ServicePath))
        {
            return null;
        }

        return ExternalControlProtocol.ReadCanonical<IndexJobTimingReceipt>(
            controlPaths,
            ServicePath,
            "Index Job timing receipt",
            value => value.Validate());
    }

    public (IndexWorkerRequest Request, string Sha256) ReadWorkerRequest()
    {
        return IndexWorkerProtocol.ReadRequestWithSha256(projectPaths, RequestPath);
    }

    public void PublishWorker(IndexWorkerPhaseTimingReceipt receipt)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        receipt.Validate();
        if (PublishImmutable(WorkerPath, receipt, ReadWorker))
        {
            WorkerDurablePublicationCount++;
        }
    }

    public void PublishService(IndexJobTimingReceipt receipt)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        receipt.Validate();
        if (PublishImmutable(ServicePath, receipt, ReadService))
        {
            ServiceDurablePublicationCount++;
        }
    }

    private bool PublishImmutable<T>(string path, T value, Func<T?> read)
        where T : class
    {
        var expected = ExternalControlProtocol.SerializeCanonical(value);
        if (File.Exists(path))
        {
            RequireIdentical(read(), expected);
            return false;
        }

        try
        {
            ExternalControlProtocol.WriteCanonical(
                controlPaths,
                path,
                value,
                replace: false,
                atomicReplace);
            return true;
        }
        catch (ProjectServiceContractException exception) when (
            exception.Code == "external_control_exists")
        {
            RequireIdentical(read(), expected);
            return false;
        }
    }

    private static void RequireIdentical<T>(T? existing, ReadOnlySpan<byte> expected)
        where T : class
    {
        if (existing == null ||
            !ExternalControlProtocol.SerializeCanonical(existing).AsSpan().SequenceEqual(expected))
        {
            throw new ProjectServiceContractException(
                "index_job_timing_receipt_conflict",
                "An existing timing receipt conflicts with the immutable observation.");
        }
    }
}

internal sealed class ServiceIndexJobTimingSession
{
    private readonly IndexJobPhaseTimer timer;

    private ServiceIndexJobTimingSession(
        string jobId,
        IndexJobKind jobKind,
        string origin,
        IndexJobPhaseTimer timer)
    {
        JobId = jobId;
        JobKind = jobKind;
        Origin = origin;
        this.timer = timer;
    }

    public string JobId { get; }

    public IndexJobKind JobKind { get; }

    public string Origin { get; }

    public static ServiceIndexJobTimingSession? TryStart(
        string jobId,
        IndexJobKind jobKind,
        string origin,
        IIndexJobMonotonicClock? clock)
    {
        if (!IndexWorkerProtocol.IsJobId(jobId) || origin is not ("external" or "internal"))
        {
            return null;
        }

        var timer = IndexJobPhaseTimer.TryStart(IndexJobPhaseTimingContract.ServicePhases, clock);
        return timer == null ? null : new ServiceIndexJobTimingSession(jobId, jobKind, origin, timer);
    }

    public void EnterManifestBuild() => timer.MoveTo("manifest_build");

    public void EnterWorkerLaunchHandoff() => timer.MoveTo("worker_launch_handoff");

    public void EnterWorkerWait() => timer.MoveTo("worker_wait");

    public void EnterTerminalConvergence(bool completedCurrentPhase) =>
        timer.EnterTerminal(completedCurrentPhase);

    public IndexJobTimingReceipt? TryComplete(
        ExternalProjectConfiguration configuration,
        IndexLifecycleReceipt lifecycle,
        string terminalOutcome,
        string publishedGeneration,
        string resultSchema,
        string resultSha256,
        string lifecycleSha256,
        IndexWorkerTimingObservation workerTiming)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentNullException.ThrowIfNull(lifecycle);
            ArgumentNullException.ThrowIfNull(workerTiming);
            var snapshot = timer.Stop();
            if (snapshot == null || lifecycle.Stage != "terminal" || lifecycle.JobId != JobId ||
                lifecycle.Origin != Origin || lifecycle.ProjectId != configuration.ProjectId ||
                lifecycle.ConfigurationHash != configuration.ConfigurationHash)
            {
                return null;
            }

            var receipt = new IndexJobTimingReceipt(
                IndexJobPhaseTimingContract.ServiceSchema,
                JobId,
                JobKind.ToString(),
                Origin,
                configuration.ProjectId,
                configuration.ConfigurationHash,
                lifecycle.CommandId,
                lifecycle.Command,
                lifecycle.Authority,
                lifecycle.RequestSha256,
                lifecycle.ClaimSha256,
                lifecycle.AckSha256,
                terminalOutcome,
                publishedGeneration,
                resultSchema,
                resultSha256,
                IndexLifecycleReceipt.ExpectedSchema,
                lifecycleSha256,
                lifecycle.WorkerLaunchId,
                workerTiming.Status,
                workerTiming.Schema,
                workerTiming.Sha256,
                workerTiming.InvalidReason,
                snapshot.ClockFrequencyHz,
                snapshot.TotalDurationTicks,
                snapshot.Phases);
            receipt.Validate();
            return receipt;
        }
        catch
        {
            return null;
        }
    }
}

internal static class IndexJobPhaseTimingDiagnostics
{
    public static IndexWorkerPhaseTimingReceipt? TryCreateWorkerReceipt(
        IndexWorkerRequest request,
        IndexWorkerResult result,
        IndexJobTimingSnapshot? snapshot,
        string requestSha256,
        string resultSha256)
    {
        try
        {
            if (snapshot == null || request.JobId != result.JobId ||
                request.Generation != result.Generation)
            {
                return null;
            }

            var receipt = new IndexWorkerPhaseTimingReceipt(
                IndexJobPhaseTimingContract.WorkerSchema,
                request.JobId,
                request.Schema,
                requestSha256,
                request.WorkerLaunchId,
                result.Schema,
                resultSha256,
                result.State switch
                {
                    IndexWorkerTerminalState.Published => "published",
                    IndexWorkerTerminalState.Cancelled => "cancelled",
                    _ => "failed"
                },
                result.Published ? result.Generation : "",
                snapshot.ClockFrequencyHz,
                snapshot.TotalDurationTicks,
                snapshot.Phases);
            receipt.Validate();
            return receipt;
        }
        catch
        {
            return null;
        }
    }

    public static IndexWorkerPhaseTimingReceipt? TryCreateWorkerReceipt(
        SourceEpochWorkerFastHandoff handoff,
        FastFullRebuildWorkerResult result,
        IndexJobTimingSnapshot? snapshot,
        string handoffSha256,
        string resultSha256)
    {
        try
        {
            if (snapshot == null || handoff.JobId != result.JobId ||
                handoff.Generation != result.Generation)
            {
                return null;
            }

            var receipt = new IndexWorkerPhaseTimingReceipt(
                IndexJobPhaseTimingContract.WorkerSchema,
                handoff.JobId,
                handoff.Schema,
                handoffSha256,
                handoff.WorkerLaunchId,
                result.Schema,
                resultSha256,
                result.Outcome switch
                {
                    SourceEpochOutcome.Converged => "published",
                    SourceEpochOutcome.Cancelled => "cancelled",
                    _ => "failed"
                },
                result.Published ? result.Generation : "",
                snapshot.ClockFrequencyHz,
                snapshot.TotalDurationTicks,
                snapshot.Phases);
            receipt.Validate();
            return receipt;
        }
        catch
        {
            return null;
        }
    }

    public static IndexWorkerTimingObservation ObserveWorkerTiming(
        IndexJobTimingStore store,
        IndexLifecycleReceipt lifecycle,
        string resultSchema,
        string resultSha256,
        string terminalOutcome,
        string publishedGeneration)
    {
        if (lifecycle.SuccessfulLaunchCount == 0)
        {
            return IndexWorkerTimingObservation.NotApplicable();
        }

        if (!File.Exists(store.WorkerPath))
        {
            return IndexWorkerTimingObservation.Invalid(
                IndexJobPhaseTimingContract.WorkerTimingMissing);
        }

        IndexWorkerPhaseTimingReceipt receipt;
        try
        {
            receipt = store.ReadWorker() ?? throw new InvalidDataException(
                "Worker timing receipt disappeared while being observed.");
        }
        catch
        {
            return IndexWorkerTimingObservation.Invalid(
                IndexJobPhaseTimingContract.WorkerTimingMalformed);
        }

        if (receipt.JobId != lifecycle.JobId ||
            receipt.WorkerLaunchId != lifecycle.WorkerLaunchId ||
            receipt.ResultSchema != resultSchema || receipt.ResultSha256 != resultSha256 ||
            receipt.TerminalOutcome != terminalOutcome ||
            receipt.PublishedGeneration != publishedGeneration)
        {
            return IndexWorkerTimingObservation.Invalid(
                IndexJobPhaseTimingContract.WorkerTimingIdentityMismatch);
        }

        (string JobId, string LaunchId, string Schema, string Sha256) requestEvidence;
        try
        {
            if (receipt.RequestSchema is SourceEpochWorkerFastHandoff.ExpectedSchema or
                SourceEpochWorkerFastHandoff.MemorySchema or
                SourceEpochWorkerFastHandoff.ScopedSchema or
                SourceEpochWorkerFastHandoff.MetaCoverageSchema)
            {
                var handoffEvidence = IndexWorkerProtocol.ReadFastHandoff(
                    store.ProjectPaths,
                    store.FastHandoffPath);
                requestEvidence = (
                    handoffEvidence.Handoff.JobId,
                    handoffEvidence.Handoff.WorkerLaunchId,
                    handoffEvidence.Handoff.Schema,
                    handoffEvidence.Sha256);
            }
            else
            {
                var ordinaryEvidence = store.ReadWorkerRequest();
                requestEvidence = (
                    ordinaryEvidence.Request.JobId,
                    ordinaryEvidence.Request.WorkerLaunchId,
                    ordinaryEvidence.Request.Schema,
                    ordinaryEvidence.Sha256);
            }
        }
        catch
        {
            return IndexWorkerTimingObservation.Invalid(
                IndexJobPhaseTimingContract.WorkerTimingMalformed);
        }

        if (requestEvidence.JobId != lifecycle.JobId ||
            requestEvidence.LaunchId != lifecycle.WorkerLaunchId ||
            requestEvidence.Schema != receipt.RequestSchema ||
            requestEvidence.Sha256 != receipt.RequestSha256)
        {
            return IndexWorkerTimingObservation.Invalid(
                IndexJobPhaseTimingContract.WorkerTimingIdentityMismatch);
        }

        return IndexWorkerTimingObservation.Valid(
            ExternalControlProtocol.ComputeSha256(File.ReadAllBytes(store.WorkerPath)));
    }

    public static bool TryPublish(Action publish)
    {
        ArgumentNullException.ThrowIfNull(publish);
        try
        {
            publish();
            return true;
        }
        catch
        {
            return false;
        }
    }
}
