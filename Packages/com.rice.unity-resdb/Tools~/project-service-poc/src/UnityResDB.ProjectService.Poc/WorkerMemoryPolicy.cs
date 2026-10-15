using System.Diagnostics;
using StableReader = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal sealed record WorkerMemoryPolicy(string PolicyId, int PolicyVersion,
    int LaunchDivisor, long MaximumWorkingSetBytes, long WarningAvailableBytes,
    long StopAvailableBytes, int SustainedLowMilliseconds)
{
    public static WorkerMemoryPolicy Candidate { get; } = new(
        "worker_memory_pressure", 1, 4, 2147483648, 536870912, 268435456, 3000);

    public void Validate()
    {
        if (this != Candidate) throw Invalid("Memory policy is not the registered calibration.");
    }

    internal static ProjectServiceContractException Invalid(string message) =>
        new("worker_memory_binding_invalid", message);
}

internal interface IWorkerMemoryProbe
{
    bool TryAvailablePhysicalBytes(out long bytes);
    long WorkingSetBytes { get; }
}

internal sealed class SystemWorkerMemoryProbe : IWorkerMemoryProbe
{
    public static SystemWorkerMemoryProbe Instance { get; } = new();
    public bool TryAvailablePhysicalBytes(out long bytes)
    {
        bytes = 0;
        if (!StableReader.SystemMemory.TryCapture(out var value) || value == null ||
            value.AvailablePhysical > (ulong)ProductionExecutionProfileDocument.MaximumSafeInteger)
            return false;
        bytes = (long)value.AvailablePhysical;
        return true;
    }
    public long WorkingSetBytes
    {
        get { using var process = Process.GetCurrentProcess(); return process.WorkingSet64; }
    }
}

// A separate attempt object: never alter the registered profile limits with live data.
internal sealed record WorkerMemoryBudget(string Schema, string JobId, string WorkerLaunchId,
    string Generation, string RequestBindingIdentity, string ProfileId, int ProfileVersion,
    string ConfigurationSha256, long ActivationEpoch, WorkerMemoryPolicy Policy,
    long LaunchAvailablePhysicalBytes, long EffectiveWorkingSetBytes)
{
    public const string ExpectedSchema = "resdb-worker-memory-budget-v1";
    public static WorkerMemoryBudget? Capture(ProductionExecutionProfileSnapshot profile,
        string jobId, string launchId, string generation, string bindingIdentity,
        IWorkerMemoryProbe? probe = null)
    {
        if (profile.MemoryPolicy == null) return null;
        profile.Validate();
        probe ??= SystemWorkerMemoryProbe.Instance;
        if (!probe.TryAvailablePhysicalBytes(out var available) || available < 0 ||
            available > ProductionExecutionProfileDocument.MaximumSafeInteger)
            throw new IndexWorkerContractException("resource_memory_probe",
                "Service could not capture a valid launch available-memory observation.");
        var value = new WorkerMemoryBudget(ExpectedSchema, jobId, launchId, generation,
            bindingIdentity, profile.ProfileId, profile.ProfileVersion,
            profile.ConfigurationSha256, profile.ActivationEpoch, profile.MemoryPolicy,
            available, Math.Min(available / profile.MemoryPolicy.LaunchDivisor,
                profile.MemoryPolicy.MaximumWorkingSetBytes));
        value.Validate(profile, jobId, launchId, generation, bindingIdentity);
        return value;
    }

    public void Validate(ProductionExecutionProfileSnapshot profile, string jobId,
        string launchId, string generation, string bindingIdentity)
    {
        Validate();
        if (JobId != jobId || WorkerLaunchId != launchId || Generation != generation ||
            RequestBindingIdentity != bindingIdentity || ProfileId != profile.ProfileId ||
            ProfileVersion != profile.ProfileVersion || ConfigurationSha256 != profile.ConfigurationSha256 ||
            ActivationEpoch != profile.ActivationEpoch || Policy != profile.MemoryPolicy)
            throw WorkerMemoryPolicy.Invalid("Attempt memory budget differs from its request/profile binding.");
    }

    public void Validate()
    {
        if (Schema != ExpectedSchema || !IndexWorkerProtocol.IsJobId(JobId) ||
            !ProductionExecutionProfileProtocol.IsProfileId(ProfileId) || ProfileVersion < 1 ||
            ActivationEpoch is < 0 or > ProductionExecutionProfileDocument.MaximumSafeInteger ||
            !IndexWorkerProtocol.IsLowerHex(ConfigurationSha256, 64) ||
            !IndexWorkerProtocol.IsLowerHex(RequestBindingIdentity, 64) || Policy == null ||
            LaunchAvailablePhysicalBytes is < 0 or > ProductionExecutionProfileDocument.MaximumSafeInteger)
            throw WorkerMemoryPolicy.Invalid("Attempt memory budget has invalid identity or launch sample.");
        ExternalControlProtocol.RequireUuidV4(WorkerLaunchId, "memory_budget.worker_launch_id");
        Rice.UnityResDB.FactAggregator.GenerationControlDocument.RequireGeneration(Generation);
        Policy.Validate();
        if (EffectiveWorkingSetBytes != Math.Min(LaunchAvailablePhysicalBytes / Policy.LaunchDivisor,
                Policy.MaximumWorkingSetBytes))
            throw WorkerMemoryPolicy.Invalid("Attempt memory budget arithmetic is invalid.");
    }
}

internal sealed record WorkerMemorySummary(string Schema, WorkerMemoryBudget Budget,
    long? InitialWorkingSetBytes, long? FirstWarningAvailableBytes, long? FirstWarningMilliseconds,
    long? LowIntervalFirstAvailableBytes, long? LowIntervalFirstMilliseconds,
    long? LowIntervalMinimumAvailableBytes, long? RecoveryAvailableBytes, long? RecoveryMilliseconds,
    long? StopAvailableBytes, long? StopMilliseconds, long? WorkingSetAtStopBytes,
    long? LowIntervalDurationMilliseconds)
{
    public const string ExpectedSchema = "resdb-worker-memory-summary-v1";
    public const int MaximumCanonicalBytes = 4096;
    public string Describe()
    {
        Validate();
        static string Value(long? value) => value?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "absent";
        return $"memory_policy={Budget.Policy.PolicyId}/{Budget.Policy.PolicyVersion}; " +
            $"launch_available_bytes={Budget.LaunchAvailablePhysicalBytes}; ceiling_bytes={Budget.EffectiveWorkingSetBytes}; " +
            $"warning_bytes={Budget.Policy.WarningAvailableBytes}; stop_threshold_bytes={Budget.Policy.StopAvailableBytes}; " +
            $"warning_first_bytes={Value(FirstWarningAvailableBytes)}; low_first_bytes={Value(LowIntervalFirstAvailableBytes)}; " +
            $"low_min_bytes={Value(LowIntervalMinimumAvailableBytes)}; recovery_bytes={Value(RecoveryAvailableBytes)}; " +
            $"stop_available_bytes={Value(StopAvailableBytes)}; stop_working_set_bytes={Value(WorkingSetAtStopBytes)}; " +
            $"low_duration_ms={Value(LowIntervalDurationMilliseconds)}";
    }
    public void ValidateTerminalReason(string? reason)
    {
        Validate();
        if (reason == "resource_available_memory" && (StopAvailableBytes == null ||
                StopAvailableBytes >= Budget.Policy.StopAvailableBytes || RecoveryMilliseconds != null ||
                LowIntervalDurationMilliseconds == null ||
                LowIntervalDurationMilliseconds < Budget.Policy.SustainedLowMilliseconds) ||
            reason == "resource_working_set" && (WorkingSetAtStopBytes == null ||
                WorkingSetAtStopBytes <= Budget.EffectiveWorkingSetBytes) ||
            reason == "resource_memory_budget_insufficient" && (InitialWorkingSetBytes <= Budget.EffectiveWorkingSetBytes ||
                WorkingSetAtStopBytes != InitialWorkingSetBytes || StopMilliseconds == null ||
                LowIntervalFirstMilliseconds != null) ||
            reason == "resource_memory_probe" && (StopAvailableBytes != null || StopMilliseconds == null))
            throw WorkerMemoryPolicy.Invalid("Terminal reason contradicts its numeric memory evidence.");
    }
    public void Validate()
    {
        if (Schema != ExpectedSchema || Budget == null) throw WorkerMemoryPolicy.Invalid("Memory summary identity is invalid.");
        Budget.Validate();
        var values = new[] { InitialWorkingSetBytes, FirstWarningAvailableBytes, FirstWarningMilliseconds,
            LowIntervalFirstAvailableBytes, LowIntervalFirstMilliseconds, LowIntervalMinimumAvailableBytes,
            RecoveryAvailableBytes, RecoveryMilliseconds, StopAvailableBytes, StopMilliseconds,
            WorkingSetAtStopBytes, LowIntervalDurationMilliseconds };
        if (values.Any(x => x is < 0 or > ProductionExecutionProfileDocument.MaximumSafeInteger) ||
            InitialWorkingSetBytes == null ||
            FirstWarningAvailableBytes.HasValue != FirstWarningMilliseconds.HasValue ||
            FirstWarningAvailableBytes >= Budget.Policy.WarningAvailableBytes ||
            LowIntervalFirstAvailableBytes.HasValue != LowIntervalFirstMilliseconds.HasValue ||
            LowIntervalFirstAvailableBytes.HasValue != LowIntervalMinimumAvailableBytes.HasValue ||
            LowIntervalFirstAvailableBytes.HasValue != LowIntervalDurationMilliseconds.HasValue ||
            LowIntervalFirstAvailableBytes >= Budget.Policy.StopAvailableBytes ||
            LowIntervalMinimumAvailableBytes > LowIntervalFirstAvailableBytes ||
            RecoveryAvailableBytes.HasValue != RecoveryMilliseconds.HasValue ||
            RecoveryAvailableBytes < Budget.Policy.StopAvailableBytes ||
            RecoveryMilliseconds < LowIntervalFirstMilliseconds ||
            RecoveryMilliseconds.HasValue && LowIntervalFirstMilliseconds == null ||
            StopMilliseconds.HasValue != WorkingSetAtStopBytes.HasValue ||
            StopAvailableBytes.HasValue && StopMilliseconds == null ||
            StopMilliseconds < LowIntervalFirstMilliseconds ||
            RecoveryMilliseconds.HasValue && LowIntervalDurationMilliseconds !=
                RecoveryMilliseconds - LowIntervalFirstMilliseconds ||
            StopAvailableBytes.HasValue && LowIntervalFirstMilliseconds.HasValue && RecoveryMilliseconds == null &&
                LowIntervalDurationMilliseconds != StopMilliseconds - LowIntervalFirstMilliseconds ||
            ProductionExecutionProfileProtocol.SerializeCanonical(this).Length > MaximumCanonicalBytes)
            throw WorkerMemoryPolicy.Invalid("Memory summary contains invalid or oversized numeric evidence.");
    }
}

internal sealed class WorkerMemoryPressureTracker
{
    private WorkerMemorySummary summary;
    private long? activeLowStart;
    private long lastMilliseconds = -1;
    public WorkerMemoryPressureTracker(WorkerMemoryBudget budget) => summary = new(
        WorkerMemorySummary.ExpectedSchema, budget, null, null, null, null, null, null,
        null, null, null, null, null, null);

    public WorkerMemorySummary Capture() { summary.Validate(); return summary; }
    public string? Observe(long milliseconds, long workingSet, long? available, bool initial)
    {
        if (milliseconds < lastMilliseconds || milliseconds < 0 || workingSet < 0 ||
            available is < 0 or > ProductionExecutionProfileDocument.MaximumSafeInteger)
            throw WorkerMemoryPolicy.Invalid("Memory observation or monotonic clock is invalid.");
        lastMilliseconds = milliseconds;
        if (initial) summary = summary with { InitialWorkingSetBytes = workingSet };
        var policy = summary.Budget.Policy;
        string? reason = null;
        if (workingSet > summary.Budget.EffectiveWorkingSetBytes)
            reason = initial ? "resource_memory_budget_insufficient" : "resource_working_set";
        if (available == null) reason ??= "resource_memory_probe";
        else if (reason == null)
        {
            if (available < policy.WarningAvailableBytes && summary.FirstWarningAvailableBytes == null)
                summary = summary with { FirstWarningAvailableBytes = available, FirstWarningMilliseconds = milliseconds };
            if (available < policy.StopAvailableBytes)
            {
                if (activeLowStart == null)
                {
                    activeLowStart = milliseconds;
                    summary = summary with { LowIntervalFirstAvailableBytes = available,
                        LowIntervalFirstMilliseconds = milliseconds, LowIntervalMinimumAvailableBytes = available,
                        RecoveryAvailableBytes = null, RecoveryMilliseconds = null };
                }
                summary = summary with { LowIntervalMinimumAvailableBytes = Math.Min(
                    summary.LowIntervalMinimumAvailableBytes!.Value, available.Value),
                    LowIntervalDurationMilliseconds = milliseconds - activeLowStart.Value };
                if (milliseconds - activeLowStart.Value >= policy.SustainedLowMilliseconds)
                    reason = "resource_available_memory";
            }
            else if (activeLowStart != null)
            {
                summary = summary with { RecoveryAvailableBytes = available, RecoveryMilliseconds = milliseconds,
                    LowIntervalDurationMilliseconds = milliseconds - activeLowStart.Value };
                activeLowStart = null;
            }
        }
        if (reason != null) summary = summary with { StopAvailableBytes = available,
            StopMilliseconds = milliseconds, WorkingSetAtStopBytes = workingSet,
            LowIntervalDurationMilliseconds = activeLowStart == null ? summary.LowIntervalDurationMilliseconds :
                milliseconds - activeLowStart.Value };
        return reason;
    }
}
