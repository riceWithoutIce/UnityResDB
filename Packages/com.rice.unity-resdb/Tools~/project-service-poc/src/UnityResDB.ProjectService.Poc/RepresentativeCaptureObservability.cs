using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.ProjectService;

internal static class RepresentativeCaptureContract
{
    public const string StatusSchema = "resdb-representative-capture-status-v1";
    public const string ResultSchema = "resdb-representative-capture-result-v1";
    public const string ActiveOutcome = "active";
    public const string TechnicalPass = "technical_pass";
    public const string PerformanceTargetMissed = "performance_target_missed";
    public const string Cancelled = "cancelled";
    public const string Blocked = "blocked";
    public const string Deferred = "deferred";
    public const string NoCancellation = "none";
    public const string UserCancellation = "user_interrupt";
    public const string DeadlineCancellation = "deadline";
    public const string ExternalCancellation = "external";
    public const int CaptureTargetSeconds = 600;
    public const int DeadlineSeconds = 3600;
    public const int StatusIntervalSeconds = 2;

    public static readonly string[] PhaseNames =
    {
        "pre_inventory",
        "stable_capture",
        "post_inventory",
        "identity_revalidation",
        "manifest_finalize",
        "atomic_publish",
        "owned_cleanup"
    };

    public static readonly string[] PhaseRoles =
    {
        "mixed_scope_discovery_and_acceptance_sealing",
        "production_equivalent_candidate",
        "acceptance_strengthening_candidate",
        "acceptance_strengthening_candidate",
        "production_equivalent_candidate",
        "production_equivalent_candidate",
        "production_equivalent_on_failure"
    };

    public static readonly int[] PhaseTargetSeconds = { 60, 420, 60, 30, 25, 5, 120 };

    public static long TicksForSeconds(long frequency, int seconds)
    {
        ExternalControlProtocol.RequireSafe(frequency, "clock_frequency_hz", positive: true);
        try
        {
            var ticks = checked(frequency * seconds);
            ExternalControlProtocol.RequireSafe(ticks, "duration_target_ticks");
            return ticks;
        }
        catch (OverflowException exception)
        {
            throw Invalid("Capture duration target arithmetic overflowed.", exception);
        }
    }

    public static void ValidateStatus(RepresentativeCaptureStatus status)
    {
        ArgumentNullException.ThrowIfNull(status);
        if (status.Schema != StatusSchema)
        {
            throw Invalid("The capture status schema is invalid.");
        }

        ExternalControlProtocol.RequireSafe(status.HeartbeatSequence, "heartbeat_sequence", positive: true);
        ValidateCommon(
            status.ScopeSha256,
            status.ClockFrequencyHz,
            status.CaptureWallTicks,
            status.Phases,
            status.Counters,
            status.CancellationSource,
            status.CancellationRequestTick,
            status.Dataset,
            status.TerminalOutcome,
            status.TerminalReason,
            status.TerminalDetail,
            terminal: status.TerminalOutcome != ActiveOutcome);

        if (status.TerminalOutcome == ActiveOutcome)
        {
            if (status.TerminalReason.Length != 0 || status.TerminalDetail != "none" ||
                !PhaseNames.Contains(status.CurrentPhase, StringComparer.Ordinal))
            {
                throw Invalid("An active capture status has terminal fields or no current phase.");
            }
        }
        else if (status.CurrentPhase.Length != 0)
        {
            throw Invalid("A terminal capture status still has a current phase.");
        }
    }

    public static void ValidateResult(RepresentativeCaptureResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.Schema != ResultSchema)
        {
            throw Invalid("The capture result schema is invalid.");
        }

        ExternalControlProtocol.RequireSafe(
            result.FinalHeartbeatSequence,
            "final_heartbeat_sequence",
            positive: true);
        ValidateCommon(
            result.ScopeSha256,
            result.ClockFrequencyHz,
            result.CaptureWallTicks,
            result.Phases,
            result.Counters,
            result.CancellationSource,
            result.CancellationRequestTick,
            result.Dataset,
            result.Outcome,
            result.TerminalReason,
            result.TerminalDetail,
            terminal: true);

        var target = TicksForSeconds(result.ClockFrequencyHz, CaptureTargetSeconds);
        if (result.CaptureTargetTicks != target ||
            result.CaptureTargetMissed != (result.CaptureWallTicks > target))
        {
            throw Invalid("The capture target comparison is inconsistent.");
        }

        var successful = result.Outcome is TechnicalPass or PerformanceTargetMissed;
        if (successful && (!result.Dataset.Published || !result.Phases[6].Completed ||
                result.Phases.Take(6).Any(phase => !phase.Entered || !phase.Completed) ||
                result.Phases[6].DurationTicks != 0) ||
            successful && result.CancellationSource != NoCancellation ||
            result.Outcome == Cancelled && !result.Phases[6].Completed ||
            result.Outcome == Cancelled && result.CancellationSource == NoCancellation ||
            result.Outcome == TechnicalPass && result.CaptureTargetMissed ||
            result.Outcome == PerformanceTargetMissed && !result.CaptureTargetMissed ||
            result.TerminalDetail == "failed_preserved" && !result.Dataset.Published ||
            result.TerminalDetail == "cleanup_failed" &&
                (result.Outcome != Blocked || result.Phases[6].Completed))
        {
            throw Invalid("A successful capture result is inconsistent with its timing or Dataset binding.");
        }
    }

    private static void ValidateCommon(
        string scopeSha256,
        long frequency,
        long total,
        IReadOnlyList<RepresentativeCapturePhase> phases,
        RepresentativeCaptureCounters counters,
        string cancellationSource,
        long cancellationRequestTick,
        RepresentativeCaptureDatasetBinding dataset,
        string outcome,
        string reason,
        string detail,
        bool terminal)
    {
        ExternalControlProtocol.RequireSha256(scopeSha256, "scope_sha256");
        ExternalControlProtocol.RequireSafe(frequency, "clock_frequency_hz", positive: true);
        ExternalControlProtocol.RequireSafe(total, "capture_wall_ticks");
        ValidatePhases(frequency, total, phases, terminal);
        counters.Validate();
        dataset.Validate();

        if (cancellationSource is not (NoCancellation or UserCancellation or
                DeadlineCancellation or ExternalCancellation) ||
            cancellationSource == NoCancellation && cancellationRequestTick != 0 ||
            cancellationSource != NoCancellation &&
                (cancellationRequestTick < 0 || cancellationRequestTick > total))
        {
            throw Invalid("The capture cancellation observation is invalid.");
        }

        var validOutcome = terminal
            ? outcome is TechnicalPass or PerformanceTargetMissed or Cancelled or Blocked or Deferred
            : outcome == ActiveOutcome;
        if (!validOutcome || !IsStableReason(reason, allowEmpty: !terminal) ||
            detail is not ("none" or "failed_preserved" or "cleanup_failed") ||
            detail == "failed_preserved" && outcome != Blocked)
        {
            throw Invalid("The capture terminal classification is invalid.");
        }
    }

    private static void ValidatePhases(
        long frequency,
        long total,
        IReadOnlyList<RepresentativeCapturePhase> phases,
        bool terminal)
    {
        ArgumentNullException.ThrowIfNull(phases);
        if (phases.Count != PhaseNames.Length || !phases[0].Entered)
        {
            throw Invalid("The capture phase array is incomplete.");
        }

        long sum = 0;
        var sawGap = false;
        var interrupted = false;
        for (var index = 0; index < phases.Count; index++)
        {
            var phase = phases[index] ?? throw Invalid("A capture phase is null.");
            var target = TicksForSeconds(frequency, PhaseTargetSeconds[index]);
            if (phase.Name != PhaseNames[index] || phase.Role != PhaseRoles[index] ||
                phase.TargetTicks != target || phase.DurationTicks < 0 ||
                phase.DurationTicks > ExternalControlProtocol.MaximumSafeInteger ||
                phase.TargetMissed != (phase.DurationTicks > target) ||
                phase.Completed && !phase.Entered || !phase.Entered && phase.DurationTicks != 0)
            {
                throw Invalid("A capture phase shape, target, or order is invalid.");
            }

            if (index < phases.Count - 1)
            {
                if (!phase.Entered)
                {
                    sawGap = true;
                }
                else if (sawGap)
                {
                    throw Invalid("A content phase was entered after an omitted phase.");
                }
                else if (!phase.Completed)
                {
                    if (interrupted)
                    {
                        throw Invalid("More than one content phase is interrupted.");
                    }

                    interrupted = true;
                    sawGap = true;
                }
            }

            try
            {
                sum = checked(sum + phase.DurationTicks);
            }
            catch (OverflowException exception)
            {
                throw Invalid("Capture phase duration arithmetic overflowed.", exception);
            }
        }

        var cleanup = phases[^1];
        if (terminal && !cleanup.Entered ||
            !terminal && cleanup.Entered && cleanup.Completed)
        {
            throw Invalid("The owned cleanup phase does not match terminal state.");
        }

        if (sum != total)
        {
            throw Invalid("Capture wall ticks do not equal the exact phase sum.");
        }
    }

    private static bool IsStableReason(string? value, bool allowEmpty)
    {
        if (value == null || value.Length > 96 || value.Length == 0 != allowEmpty)
        {
            return false;
        }

        return value.All(character => character is >= 'a' and <= 'z' or >= '0' and <= '9' or '_');
    }

    private static ProjectServiceContractException Invalid(
        string message,
        Exception? inner = null) =>
        new("representative_capture_evidence_invalid", message, inner);
}

internal sealed record RepresentativeCapturePhase(
    string Name,
    string Role,
    bool Entered,
    bool Completed,
    long DurationTicks,
    long TargetTicks,
    bool TargetMissed);

internal sealed record RepresentativeCaptureCounters(
    long ProcessedRecords,
    long SourceContentBytesRead,
    long MetaContentBytesRead,
    long StableHashPassCount,
    long FinalIdentityCheckCount,
    int MaximumOpenStreams)
{
    public void Validate()
    {
        ExternalControlProtocol.RequireSafe(ProcessedRecords, "processed_records");
        ExternalControlProtocol.RequireSafe(SourceContentBytesRead, "source_content_bytes_read");
        ExternalControlProtocol.RequireSafe(MetaContentBytesRead, "meta_content_bytes_read");
        ExternalControlProtocol.RequireSafe(StableHashPassCount, "stable_hash_pass_count");
        ExternalControlProtocol.RequireSafe(FinalIdentityCheckCount, "final_identity_check_count");
        ExternalControlProtocol.RequireSafe(MaximumOpenStreams, "maximum_open_streams");
    }
}

internal sealed record RepresentativeCaptureDatasetBinding(
    bool Published,
    string ManifestSchema,
    string DatasetId,
    string ManifestSha256)
{
    public static readonly RepresentativeCaptureDatasetBinding Absent =
        new(false, string.Empty, string.Empty, string.Empty);

    public void Validate()
    {
        if (!Published)
        {
            if (ManifestSchema.Length != 0 || DatasetId.Length != 0 || ManifestSha256.Length != 0)
            {
                throw new ProjectServiceContractException(
                    "representative_capture_evidence_invalid",
                    "An absent Dataset binding contains identity fields.");
            }

            return;
        }

        if (ManifestSchema != RepresentativeDatasetPreparer.Schema)
        {
            throw new ProjectServiceContractException(
                "representative_capture_evidence_invalid",
                "The capture result Dataset schema is invalid.");
        }

        ExternalControlProtocol.RequireUuidV4(DatasetId, "dataset_id");
        ExternalControlProtocol.RequireSha256(ManifestSha256, "manifest_sha256");
    }
}

internal sealed record RepresentativeCaptureStatus(
    string Schema,
    long HeartbeatSequence,
    string ScopeSha256,
    long ClockFrequencyHz,
    long CaptureWallTicks,
    string CurrentPhase,
    IReadOnlyList<RepresentativeCapturePhase> Phases,
    RepresentativeCaptureCounters Counters,
    string CancellationSource,
    long CancellationRequestTick,
    RepresentativeCaptureDatasetBinding Dataset,
    string TerminalOutcome,
    string TerminalReason,
    string TerminalDetail)
{
    public void Validate() => RepresentativeCaptureContract.ValidateStatus(this);
}

internal sealed record RepresentativeCaptureResult(
    string Schema,
    long FinalHeartbeatSequence,
    string ScopeSha256,
    string Outcome,
    string TerminalReason,
    string TerminalDetail,
    long ClockFrequencyHz,
    long CaptureWallTicks,
    long CaptureTargetTicks,
    bool CaptureTargetMissed,
    IReadOnlyList<RepresentativeCapturePhase> Phases,
    RepresentativeCaptureCounters Counters,
    string CancellationSource,
    long CancellationRequestTick,
    RepresentativeCaptureDatasetBinding Dataset)
{
    public void Validate() => RepresentativeCaptureContract.ValidateResult(this);
}

internal sealed record RepresentativeCaptureTimingSnapshot(
    long ClockFrequencyHz,
    long CaptureWallTicks,
    string CurrentPhase,
    IReadOnlyList<RepresentativeCapturePhase> Phases);

internal sealed class RepresentativeCapturePhaseTimer
{
    private readonly IIndexJobMonotonicClock clock;
    private readonly long[] durations = new long[RepresentativeCaptureContract.PhaseNames.Length];
    private readonly bool[] entered = new bool[RepresentativeCaptureContract.PhaseNames.Length];
    private readonly bool[] completed = new bool[RepresentativeCaptureContract.PhaseNames.Length];
    private long phaseStart;
    private int current;
    private bool sealedTimer;

    public RepresentativeCapturePhaseTimer(IIndexJobMonotonicClock clock)
    {
        this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
        ExternalControlProtocol.RequireSafe(clock.Frequency, "clock_frequency_hz", positive: true);
        phaseStart = clock.GetTimestamp();
        if (phaseStart < 0)
        {
            throw new InvalidOperationException("The capture monotonic clock returned a negative timestamp.");
        }

        StartTimestamp = phaseStart;
        entered[0] = true;
    }

    public long StartTimestamp { get; }

    public string CurrentPhase => sealedTimer
        ? string.Empty
        : RepresentativeCaptureContract.PhaseNames[current];

    public void MoveTo(string nextPhase)
    {
        EnsureActive();
        var next = current + 1;
        if (next >= RepresentativeCaptureContract.PhaseNames.Length - 1 ||
            RepresentativeCaptureContract.PhaseNames[next] != nextPhase)
        {
            throw new InvalidOperationException("The capture phase transition is out of order.");
        }

        var boundary = ReadTimestamp();
        FinishCurrent(boundary, completedNormally: true);
        current = next;
        entered[current] = true;
        phaseStart = boundary;
    }

    public void BeginCleanup(bool completedCurrentPhase)
    {
        EnsureActive();
        if (current == RepresentativeCaptureContract.PhaseNames.Length - 1)
        {
            return;
        }

        var boundary = ReadTimestamp();
        FinishCurrent(boundary, completedCurrentPhase);
        current = RepresentativeCaptureContract.PhaseNames.Length - 1;
        entered[current] = true;
        phaseStart = boundary;
    }

    public RepresentativeCaptureTimingSnapshot SealSuccess()
    {
        EnsureActive();
        if (current != RepresentativeCaptureContract.PhaseNames.Length - 2)
        {
            throw new InvalidOperationException("A successful capture did not reach atomic publication.");
        }

        var boundary = ReadTimestamp();
        FinishCurrent(boundary, completedNormally: true);
        current++;
        entered[current] = true;
        completed[current] = true;
        durations[current] = 0;
        phaseStart = boundary;
        sealedTimer = true;
        return BuildSnapshot(boundary, terminal: true);
    }

    public void AbortSuccessPreparation()
    {
        if (!sealedTimer || current != RepresentativeCaptureContract.PhaseNames.Length - 1)
        {
            throw new InvalidOperationException(
                "A successful capture was not prepared for rollback.");
        }

        sealedTimer = false;
        completed[current] = false;
        phaseStart = ReadTimestamp();
    }

    public RepresentativeCaptureTimingSnapshot SealCleanup(bool completedNormally = true)
    {
        EnsureActive();
        if (current != RepresentativeCaptureContract.PhaseNames.Length - 1)
        {
            throw new InvalidOperationException("Capture cleanup was not entered before sealing.");
        }

        var boundary = ReadTimestamp();
        FinishCurrent(boundary, completedNormally);
        sealedTimer = true;
        return BuildSnapshot(boundary, terminal: true);
    }

    public RepresentativeCaptureTimingSnapshot Snapshot()
    {
        EnsureActive();
        return BuildSnapshot(ReadTimestamp(), terminal: false);
    }

    public long ToRelativeTick(long timestamp)
    {
        if (timestamp <= StartTimestamp)
        {
            return 0;
        }

        var relative = checked(timestamp - StartTimestamp);
        ExternalControlProtocol.RequireSafe(relative, "cancellation_request_tick");
        return relative;
    }

    private RepresentativeCaptureTimingSnapshot BuildSnapshot(long now, bool terminal)
    {
        var snapshotDurations = durations.ToArray();
        if (!terminal)
        {
            snapshotDurations[current] = checked(
                snapshotDurations[current] + checked(now - phaseStart));
        }

        var phases = new RepresentativeCapturePhase[snapshotDurations.Length];
        long total = 0;
        for (var index = 0; index < phases.Length; index++)
        {
            var target = RepresentativeCaptureContract.TicksForSeconds(
                clock.Frequency,
                RepresentativeCaptureContract.PhaseTargetSeconds[index]);
            phases[index] = new RepresentativeCapturePhase(
                RepresentativeCaptureContract.PhaseNames[index],
                RepresentativeCaptureContract.PhaseRoles[index],
                entered[index],
                completed[index],
                snapshotDurations[index],
                target,
                snapshotDurations[index] > target);
            total = checked(total + snapshotDurations[index]);
        }

        ExternalControlProtocol.RequireSafe(total, "capture_wall_ticks");
        return new RepresentativeCaptureTimingSnapshot(
            clock.Frequency,
            total,
            terminal ? string.Empty : CurrentPhase,
            phases);
    }

    private long ReadTimestamp()
    {
        var value = clock.GetTimestamp();
        if (value < phaseStart)
        {
            throw new InvalidOperationException("The capture monotonic clock regressed.");
        }

        return value;
    }

    private void FinishCurrent(long boundary, bool completedNormally)
    {
        durations[current] = checked(durations[current] + checked(boundary - phaseStart));
        completed[current] = completedNormally;
    }

    private void EnsureActive()
    {
        if (sealedTimer)
        {
            throw new InvalidOperationException("The capture phase timer is already sealed.");
        }
    }
}

internal sealed class RepresentativeCaptureCancellationState
{
    private readonly object gate = new();
    private readonly IIndexJobMonotonicClock clock;
    private string source = RepresentativeCaptureContract.NoCancellation;
    private long requestTimestamp;

    public RepresentativeCaptureCancellationState(IIndexJobMonotonicClock clock)
    {
        this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public bool Request(string cancellationSource)
    {
        if (cancellationSource is not (RepresentativeCaptureContract.UserCancellation or
            RepresentativeCaptureContract.DeadlineCancellation or
            RepresentativeCaptureContract.ExternalCancellation))
        {
            throw new ArgumentException("The capture cancellation source is invalid.", nameof(cancellationSource));
        }

        lock (gate)
        {
            if (source != RepresentativeCaptureContract.NoCancellation)
            {
                return false;
            }

            var timestamp = clock.GetTimestamp();
            if (timestamp < 0)
            {
                throw new InvalidOperationException("The capture monotonic clock returned a negative timestamp.");
            }

            source = cancellationSource;
            requestTimestamp = timestamp;
            return true;
        }
    }

    public (string Source, long RequestTimestamp) Snapshot()
    {
        lock (gate)
        {
            return (source, requestTimestamp);
        }
    }
}

internal interface IRepresentativeCaptureEvidenceSink
{
    void PublishStatus(RepresentativeCaptureStatus status);

    void PublishResult(RepresentativeCaptureResult result);
}

internal sealed class RepresentativeCaptureEvidenceStore : IRepresentativeCaptureEvidenceSink
{
    private const int MaximumReplaceAttempts = 41;
    private const int WindowsSharingViolation = 32;
    private const int WindowsLockViolation = 33;
    private static readonly JsonSerializerOptions StrictJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly RepresentativeDatasetPaths ownedPaths;
    private readonly IExternalControlAtomicReplace atomicReplace;

    public RepresentativeCaptureEvidenceStore(
        RepresentativeDatasetPaths paths,
        IExternalControlAtomicReplace? atomicReplace = null)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ownedPaths = paths;
        this.atomicReplace = atomicReplace ?? SystemExternalControlAtomicReplace.Instance;
        StatusPath = ownedPaths.AssertEvidencePath(
            Path.Combine(paths.CaptureDirectory, "capture-status.json"),
            "representative capture status");
        ResultPath = ownedPaths.AssertEvidencePath(
            Path.Combine(paths.CaptureDirectory, "capture-result.json"),
            "representative capture result");
    }

    public string StatusPath { get; }

    public string ResultPath { get; }

    public void PublishStatus(RepresentativeCaptureStatus status)
    {
        ArgumentNullException.ThrowIfNull(status);
        status.Validate();
        WriteCanonical(StatusPath, status, replace: true);
    }

    public void PublishResult(RepresentativeCaptureResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        result.Validate();
        WriteCanonical(ResultPath, result, replace: false);
    }

    public RepresentativeCaptureStatus ReadStatus() =>
        ReadStrict<RepresentativeCaptureStatus>(
            StatusPath,
            "representative capture status",
            value => value.Validate());

    public RepresentativeCaptureResult ReadResult() =>
        ReadStrict<RepresentativeCaptureResult>(
            ResultPath,
            "representative capture result",
            value => value.Validate());

    private T ReadStrict<T>(string path, string description, Action<T> validate)
        where T : class
    {
        var fullPath = ownedPaths.AssertEvidencePath(path, description);
        var info = new FileInfo(fullPath);
        if (!info.Exists || info.Length is < 2 or > ExternalControlProtocol.MaximumControlBytes)
        {
            throw Invalid(description + " is missing, empty, or oversized.");
        }

        var bytes = File.ReadAllBytes(fullPath);
        if (bytes.Length != info.Length || bytes[^1] != (byte)'\n' ||
            bytes.Length > 1 && bytes[^2] == (byte)'\r')
        {
            throw Invalid(description + " is not one canonical LF-terminated document.");
        }

        T value;
        try
        {
            Rice.UnityResDB.ProjectService.StrictJson.RejectDuplicateProperties(
                bytes.AsSpan(0, bytes.Length - 1));
            value = JsonSerializer.Deserialize<T>(
                    bytes.AsSpan(0, bytes.Length - 1),
                    StrictJsonOptions)
                ?? throw new JsonException(description + " deserialized as null.");
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException)
        {
            throw Invalid(description + " is not strict JSON.", exception);
        }

        validate(value);
        if (!bytes.AsSpan().SequenceEqual(ExternalControlProtocol.SerializeCanonical(value)))
        {
            throw Invalid(description + " is not canonical JSON.");
        }

        return value;
    }

    private void WriteCanonical<T>(string path, T value, bool replace)
    {
        var fullPath = ownedPaths.AssertEvidencePath(path, "representative capture evidence");
        var parent = Path.GetDirectoryName(fullPath) ??
            throw new InvalidOperationException("Capture evidence has no parent directory.");
        ownedPaths.AssertEvidencePath(parent, "representative capture directory");
        Directory.CreateDirectory(parent);
        ownedPaths.AssertEvidencePath(parent, "representative capture directory");
        var temporaryPath = ownedPaths.AssertEvidencePath(
            fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp",
            "representative capture temporary evidence");
        var bytes = ExternalControlProtocol.SerializeCanonical(value);
        try
        {
            using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                4096,
                FileOptions.WriteThrough))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }

            ownedPaths.AssertEvidencePath(fullPath, "representative capture evidence");
            if (File.Exists(fullPath))
            {
                if (!replace)
                {
                    throw new ProjectServiceContractException(
                        "representative_capture_result_exists",
                        "The immutable capture result already exists.");
                }

                ReplaceWithSharingRetry(temporaryPath, fullPath);
            }
            else
            {
                File.Move(temporaryPath, fullPath);
            }
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private void ReplaceWithSharingRetry(string sourcePath, string destinationPath)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                atomicReplace.Replace(sourcePath, destinationPath);
                return;
            }
            catch (IOException exception) when (
                attempt < MaximumReplaceAttempts && IsSharingOrLockViolation(exception))
            {
                atomicReplace.WaitBeforeRetry(attempt);
            }
        }
    }

    private static bool IsSharingOrLockViolation(IOException exception)
    {
        var nativeError = exception.HResult & 0xFFFF;
        return nativeError is WindowsSharingViolation or WindowsLockViolation;
    }

    private static ProjectServiceContractException Invalid(
        string message,
        Exception? inner = null) =>
        new("representative_capture_evidence_invalid", message, inner);
}

internal interface IRepresentativeCapturePeriodicScheduler : IDisposable
{
}

internal sealed class SystemRepresentativeCapturePeriodicScheduler :
    IRepresentativeCapturePeriodicScheduler
{
    private readonly Timer timer;

    public SystemRepresentativeCapturePeriodicScheduler(Action callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        timer = new Timer(
            _ => callback(),
            null,
            TimeSpan.FromSeconds(RepresentativeCaptureContract.StatusIntervalSeconds),
            TimeSpan.FromSeconds(RepresentativeCaptureContract.StatusIntervalSeconds));
    }

    public void Dispose() => timer.Dispose();
}

internal sealed record RepresentativeCaptureDependencies(
    IIndexJobMonotonicClock Clock,
    Func<RepresentativeDatasetPaths, IRepresentativeCaptureEvidenceSink> EvidenceSinkFactory,
    Func<Action, IRepresentativeCapturePeriodicScheduler> SchedulerFactory,
    Action<string>? BeforePhaseTransition = null,
    Action<string>? BeforeContentStream = null,
    Action? BeforePublish = null,
    Action? AfterDatasetPublish = null,
    Action? BeforeCleanup = null)
{
    public static RepresentativeCaptureDependencies Production { get; } = new(
        SystemIndexJobMonotonicClock.Instance,
        paths => new RepresentativeCaptureEvidenceStore(paths),
        callback => new SystemRepresentativeCapturePeriodicScheduler(callback));
}

internal sealed class RepresentativeCaptureSession : IDisposable
{
    private readonly object gate = new();
    private readonly RepresentativeCapturePhaseTimer timer;
    private readonly IRepresentativeCaptureEvidenceSink sink;
    private readonly IRepresentativeCapturePeriodicScheduler scheduler;
    private readonly long intervalTicks;
    private readonly string scopeSha256;
    private RepresentativeCaptureDatasetBinding dataset = RepresentativeCaptureDatasetBinding.Absent;
    private string cancellationSource = RepresentativeCaptureContract.NoCancellation;
    private long cancellationRequestTick;
    private long heartbeatSequence;
    private long lastPublicationTick;
    private long processedRecords;
    private long sourceBytes;
    private long metaBytes;
    private long stableHashPasses;
    private long finalIdentityChecks;
    private int maximumOpenStreams;
    private Exception? backgroundFailure;
    private bool terminal;
    private bool disposed;

    public RepresentativeCaptureSession(
        string scopeSha256,
        IRepresentativeCaptureEvidenceSink sink,
        RepresentativeCaptureDependencies dependencies,
        RepresentativeCapturePhaseTimer? phaseTimer = null)
    {
        ExternalControlProtocol.RequireSha256(scopeSha256, "scope_sha256");
        this.scopeSha256 = scopeSha256;
        this.sink = sink ?? throw new ArgumentNullException(nameof(sink));
        ArgumentNullException.ThrowIfNull(dependencies);
        timer = phaseTimer ?? new RepresentativeCapturePhaseTimer(dependencies.Clock);
        intervalTicks = RepresentativeCaptureContract.TicksForSeconds(
            dependencies.Clock.Frequency,
            RepresentativeCaptureContract.StatusIntervalSeconds);
        lock (gate)
        {
            PublishActiveStatusLocked(force: true);
        }

        scheduler = dependencies.SchedulerFactory(TryPublishPeriodic);
    }

    public bool IsTerminal
    {
        get
        {
            lock (gate)
            {
                return terminal;
            }
        }
    }

    public void MoveTo(string phase)
    {
        lock (gate)
        {
            EnsureHealthy();
            timer.MoveTo(phase);
            PublishActiveStatusLocked(force: true);
        }
    }

    public void BeginCleanup(bool completedCurrentPhase)
    {
        lock (gate)
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(RepresentativeCaptureSession));
            }

            if (terminal)
            {
                return;
            }

            backgroundFailure = null;
            timer.BeginCleanup(completedCurrentPhase);
            try
            {
                PublishActiveStatusLocked(force: true);
            }
            catch (Exception exception)
            {
                backgroundFailure = exception;
            }
        }
    }

    public void AddProcessedRecord()
    {
        lock (gate)
        {
            EnsureHealthy();
            processedRecords = checked(processedRecords + 1);
        }
    }

    public void AddSourceRead(long bytes, long hashPasses)
    {
        lock (gate)
        {
            EnsureHealthy();
            sourceBytes = checked(sourceBytes + bytes);
            stableHashPasses = checked(stableHashPasses + hashPasses);
            maximumOpenStreams = Math.Max(maximumOpenStreams, 1);
        }
    }

    public void AddMetaRead(long bytes, long hashPasses)
    {
        lock (gate)
        {
            EnsureHealthy();
            metaBytes = checked(metaBytes + bytes);
            stableHashPasses = checked(stableHashPasses + hashPasses);
            maximumOpenStreams = Math.Max(maximumOpenStreams, 1);
        }
    }

    public void AddMetaInventoryBytes(long bytes)
    {
        lock (gate)
        {
            EnsureHealthy();
            metaBytes = checked(metaBytes + bytes);
            maximumOpenStreams = Math.Max(maximumOpenStreams, bytes == 0 ? 0 : 1);
        }
    }

    public void AddSourceInventoryBytes(long bytes)
    {
        lock (gate)
        {
            EnsureHealthy();
            sourceBytes = checked(sourceBytes + bytes);
            maximumOpenStreams = Math.Max(maximumOpenStreams, bytes == 0 ? 0 : 1);
        }
    }

    public void AddFinalIdentityCheck()
    {
        lock (gate)
        {
            EnsureHealthy();
            finalIdentityChecks = checked(finalIdentityChecks + 1);
            maximumOpenStreams = Math.Max(maximumOpenStreams, 1);
        }
    }

    public void MarkDatasetPublished(string datasetId, string manifestSha256)
    {
        lock (gate)
        {
            EnsureHealthy();
            var binding = new RepresentativeCaptureDatasetBinding(
                true,
                RepresentativeDatasetPreparer.Schema,
                datasetId,
                manifestSha256);
            binding.Validate();
            dataset = binding;
        }
    }

    public long GetElapsedMilliseconds()
    {
        lock (gate)
        {
            EnsureHealthy();
            var timing = timer.Snapshot();
            return checked(timing.CaptureWallTicks * 1000L / timing.ClockFrequencyHz);
        }
    }

    public void ThrowIfCancellationRequested(
        CancellationToken cancellationToken,
        RepresentativeCaptureCancellationState cancellation)
    {
        ArgumentNullException.ThrowIfNull(cancellation);
        if (!cancellationToken.IsCancellationRequested)
        {
            lock (gate)
            {
                EnsureHealthy();
            }

            return;
        }

        var observation = cancellation.Snapshot();
        if (observation.Source == RepresentativeCaptureContract.NoCancellation)
        {
            cancellation.Request(RepresentativeCaptureContract.ExternalCancellation);
            observation = cancellation.Snapshot();
        }

        lock (gate)
        {
            EnsureHealthy();
            if (cancellationSource == RepresentativeCaptureContract.NoCancellation)
            {
                cancellationSource = observation.Source;
                cancellationRequestTick = timer.ToRelativeTick(observation.RequestTimestamp);
                PublishActiveStatusLocked(force: true);
            }
        }

        throw new OperationCanceledException(cancellationToken);
    }

    public RepresentativeCaptureResult CompleteSuccess(
        Action<RepresentativeCaptureResult>? beforeResultPublish = null)
    {
        lock (gate)
        {
            EnsureHealthy();
            var timing = timer.SealSuccess();
            var target = RepresentativeCaptureContract.TicksForSeconds(
                timing.ClockFrequencyHz,
                RepresentativeCaptureContract.CaptureTargetSeconds);
            var outcome = timing.CaptureWallTicks > target
                ? RepresentativeCaptureContract.PerformanceTargetMissed
                : RepresentativeCaptureContract.TechnicalPass;
            return CompleteLocked(
                timing,
                outcome,
                outcome == RepresentativeCaptureContract.TechnicalPass
                    ? "completed"
                    : "capture_target_missed",
                "none",
                beforeResultPublish);
        }
    }

    public RepresentativeCaptureResult CompleteCancelled()
    {
        lock (gate)
        {
            EnsureHealthy();
            return CompleteLocked(
                timer.SealCleanup(),
                RepresentativeCaptureContract.Cancelled,
                "cancellation_observed",
                "none");
        }
    }

    public RepresentativeCaptureResult CompleteBlocked(
        string reason,
        string detail,
        bool cleanupCompleted = true)
    {
        lock (gate)
        {
            EnsureHealthy();
            return CompleteLocked(
                timer.SealCleanup(cleanupCompleted),
                RepresentativeCaptureContract.Blocked,
                NormalizeReason(reason),
                detail);
        }
    }

    private RepresentativeCaptureResult CompleteLocked(
        RepresentativeCaptureTimingSnapshot timing,
        string outcome,
        string reason,
        string detail,
        Action<RepresentativeCaptureResult>? beforeResultPublish = null)
    {
        var deferTerminal = beforeResultPublish != null;
        if (!deferTerminal)
        {
            terminal = true;
        }
        var counters = SnapshotCounters();
        var nextSequence = checked(heartbeatSequence + 1);
        var target = RepresentativeCaptureContract.TicksForSeconds(
            timing.ClockFrequencyHz,
            RepresentativeCaptureContract.CaptureTargetSeconds);
        var result = new RepresentativeCaptureResult(
            RepresentativeCaptureContract.ResultSchema,
            nextSequence,
            scopeSha256,
            outcome,
            reason,
            detail,
            timing.ClockFrequencyHz,
            timing.CaptureWallTicks,
            target,
            timing.CaptureWallTicks > target,
            timing.Phases,
            counters,
            cancellationSource,
            cancellationRequestTick,
            dataset);
        result.Validate();
        try
        {
            beforeResultPublish?.Invoke(result);
            var status = new RepresentativeCaptureStatus(
                RepresentativeCaptureContract.StatusSchema,
                nextSequence,
                scopeSha256,
                timing.ClockFrequencyHz,
                timing.CaptureWallTicks,
                string.Empty,
                timing.Phases,
                counters,
                cancellationSource,
                cancellationRequestTick,
                dataset,
                outcome,
                reason,
                detail);
            status.Validate();
            sink.PublishStatus(status);
            heartbeatSequence = nextSequence;
            lastPublicationTick = timing.CaptureWallTicks;
            try
            {
                sink.PublishResult(result);
            }
            catch (Exception exception)
            {
                throw new ProjectServiceContractException(
                    "representative_capture_result_write_failed",
                    "The terminal capture receipt could not be published.",
                    exception);
            }
            if (deferTerminal)
            {
                terminal = true;
            }
        }
        catch (Exception exception)
        {
            if (deferTerminal)
            {
                timer.AbortSuccessPreparation();
            }
            if (exception is ProjectServiceContractException contract &&
                contract.Code == "representative_capture_result_write_failed")
            {
                TryPublishReceiptFailureStatusLocked(timing, counters);
            }
            if (exception is not ProjectServiceContractException ||
                ((ProjectServiceContractException)exception).Code !=
                    "representative_capture_result_write_failed")
            {
                throw;
            }
            throw;
        }

        return result;
    }

    private void TryPublishReceiptFailureStatusLocked(
        RepresentativeCaptureTimingSnapshot timing,
        RepresentativeCaptureCounters counters)
    {
        try
        {
            var sequence = checked(heartbeatSequence + 1);
            var status = new RepresentativeCaptureStatus(
                RepresentativeCaptureContract.StatusSchema,
                sequence,
                scopeSha256,
                timing.ClockFrequencyHz,
                timing.CaptureWallTicks,
                string.Empty,
                timing.Phases,
                counters,
                cancellationSource,
                cancellationRequestTick,
                dataset,
                RepresentativeCaptureContract.Blocked,
                "capture_result_write_failed",
                dataset.Published ? "failed_preserved" : "none");
            status.Validate();
            sink.PublishStatus(status);
            heartbeatSequence = sequence;
        }
        catch
        {
            // The result publication error remains authoritative.
        }
    }

    private void TryPublishPeriodic()
    {
        if (!Monitor.TryEnter(gate))
        {
            return;
        }

        try
        {
            if (terminal || disposed || backgroundFailure != null)
            {
                return;
            }

            PublishActiveStatusLocked(force: false);
        }
        catch (Exception exception)
        {
            backgroundFailure = exception;
        }
        finally
        {
            Monitor.Exit(gate);
        }
    }

    private void PublishActiveStatusLocked(bool force)
    {
        var timing = timer.Snapshot();
        if (!force && timing.CaptureWallTicks - lastPublicationTick < intervalTicks)
        {
            return;
        }

        var sequence = checked(heartbeatSequence + 1);
        var status = new RepresentativeCaptureStatus(
            RepresentativeCaptureContract.StatusSchema,
            sequence,
            scopeSha256,
            timing.ClockFrequencyHz,
            timing.CaptureWallTicks,
            timing.CurrentPhase,
            timing.Phases,
            SnapshotCounters(),
            cancellationSource,
            cancellationRequestTick,
            dataset,
            RepresentativeCaptureContract.ActiveOutcome,
            string.Empty,
            "none");
        status.Validate();
        sink.PublishStatus(status);
        heartbeatSequence = sequence;
        lastPublicationTick = timing.CaptureWallTicks;
    }

    private RepresentativeCaptureCounters SnapshotCounters() => new(
        processedRecords,
        sourceBytes,
        metaBytes,
        stableHashPasses,
        finalIdentityChecks,
        maximumOpenStreams);

    private void EnsureHealthy()
    {
        if (disposed)
        {
            throw new ObjectDisposedException(nameof(RepresentativeCaptureSession));
        }

        if (terminal)
        {
            throw new InvalidOperationException("The representative capture session is terminal.");
        }

        if (backgroundFailure != null)
        {
            throw new ProjectServiceContractException(
                "representative_capture_status_write_failed",
                "A durable capture status publication failed.",
                backgroundFailure);
        }
    }

    private static string NormalizeReason(string reason)
    {
        if (!string.IsNullOrEmpty(reason) && reason.Length <= 96 &&
            reason.All(character => character is >= 'a' and <= 'z' or >= '0' and <= '9' or '_'))
        {
            return reason;
        }

        return "unexpected_failure";
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
        }

        scheduler.Dispose();
    }
}

internal interface IRepresentativeCaptureDeadline : IDisposable
{
    CancellationToken Token { get; }
}

internal sealed class SystemRepresentativeCaptureDeadline : IRepresentativeCaptureDeadline
{
    private readonly CancellationTokenSource source =
        new(TimeSpan.FromSeconds(RepresentativeCaptureContract.DeadlineSeconds));

    public CancellationToken Token => source.Token;

    public void Dispose() => source.Dispose();
}
