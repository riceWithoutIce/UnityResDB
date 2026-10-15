using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Rice.UnityResDB.ProjectService;

internal sealed record ObservedCancellation(string Source, string Domain, long Milliseconds, string Stage);

// One clock domain, one first observation. Never compare timestamps across processes.
internal sealed class FirstObservedCancellation
{
    private readonly object gate = new();
    private readonly IIndexJobMonotonicClock clock;
    private readonly long start;
    private readonly string domain;
    private ObservedCancellation? first;
    public FirstObservedCancellation(string domain, IIndexJobMonotonicClock? clock = null)
    {
        this.domain = domain;
        this.clock = clock ?? SystemIndexJobMonotonicClock.Instance;
        try { start = this.clock.GetTimestamp(); } catch { start = -1; }
    }
    public void Observe(string source, string stage)
    {
        lock (gate)
        {
            if (first != null) return;
            try
            {
                var now = clock.GetTimestamp();
                if (start < 0 || clock.Frequency <= 0 || now < start) return;
                first = new(source, domain, checked((long)((now - start) * 1000d / clock.Frequency)), stage);
            }
            catch { /* Attribution cannot affect cancellation. */ }
        }
    }
    public ObservedCancellation? Capture() { lock (gate) return first; }
}

internal sealed record BoundMemoryProcess(string Role, int Pid, long StartIdentity, string StartUnit);
internal sealed record ProcessMemoryObservation(long? WorkingSetBytes, long? PrivateBytes, string Unavailable);
internal sealed record SystemMemoryObservation(long? AvailablePhysicalBytes, long? CommitUsedBytes,
    long? CommitLimitBytes, long? RemainingCommitBytes, string Unavailable);
internal sealed record MemoryIncidentSample(long Milliseconds, string Boundary,
    ProcessMemoryObservation Unity, ProcessMemoryObservation Service, ProcessMemoryObservation Worker,
    SystemMemoryObservation System);
internal sealed record MemoryIncidentExtrema(long? UnityWorkingSetPeak, long? UnityPrivatePeak,
    long? ServiceWorkingSetPeak, long? ServicePrivatePeak, long? WorkerWorkingSetPeak,
    long? WorkerPrivatePeak, long? AvailablePhysicalMinimum, long? RemainingCommitMinimum);
internal interface IMemoryIncidentProbe
{
    ProcessMemoryObservation Process(BoundMemoryProcess? identity);
    SystemMemoryObservation System();
}

internal sealed class WindowsMemoryIncidentProbe : IMemoryIncidentProbe
{
    public static WindowsMemoryIncidentProbe Instance { get; } = new();
    public ProcessMemoryObservation Process(BoundMemoryProcess? identity)
    {
        if (identity == null) return new(null, null, "not_bound");
        try
        {
            using var p = global::System.Diagnostics.Process.GetProcessById(identity.Pid);
            var start = p.StartTime.ToUniversalTime();
            var observed = identity.StartUnit == "unix_ms"
                ? new DateTimeOffset(start).ToUnixTimeMilliseconds() : start.Ticks;
            if (observed != identity.StartIdentity) return new(null, null, "identity_mismatch");
            if (p.HasExited) return new(null, null, "exited");
            // Same opened process handle is used after identity validation; never a name lookup.
            return new(p.WorkingSet64, p.PrivateMemorySize64, "none");
        }
        catch (ArgumentException) { return new(null, null, "exited_or_unavailable"); }
        catch { return new(null, null, "probe_error"); }
    }
    public SystemMemoryObservation System()
    {
        if (!OperatingSystem.IsWindows()) return new(null, null, null, null, "unsupported");
        try
        {
            var info = new PerformanceInformation { Size = (uint)global::System.Runtime.InteropServices.Marshal.SizeOf<PerformanceInformation>() };
            if (!GetPerformanceInfo(out info, info.Size)) return new(null, null, null, null, "probe_error");
            return FromPages(info.PhysicalAvailable.ToUInt64(), info.CommitTotal.ToUInt64(),
                info.CommitLimit.ToUInt64(), info.PageSize.ToUInt64());
        }
        catch { return new(null, null, null, null, "probe_error"); }
    }
    internal static SystemMemoryObservation FromPages(ulong available, ulong used, ulong limit, ulong page)
    {
        try
        {
            if (page == 0 || used > limit) return new(null, null, null, null, "invalid_counters");
            var a = checked((long)checked(available * page));
            var u = checked((long)checked(used * page));
            var l = checked((long)checked(limit * page));
            if (Math.Max(a, l) > ProductionExecutionProfileDocument.MaximumSafeInteger)
                return new(null, null, null, null, "invalid_counters");
            return new(a, u, l, l - u, "none");
        }
        catch { return new(null, null, null, null, "invalid_counters"); }
    }
    // GetPerformanceInfo reports counts of pages; PageSize is bytes. CommitTotal is
    // committed system memory, CommitLimit is its current limit, not pagefile size.
    [StructLayout(LayoutKind.Sequential)]
    private struct PerformanceInformation
    {
        public uint Size;
        public UIntPtr CommitTotal, CommitLimit, CommitPeak, PhysicalTotal, PhysicalAvailable,
            SystemCache, KernelTotal, KernelPaged, KernelNonpaged, PageSize;
        public uint HandleCount, ProcessCount, ThreadCount;
    }
    [DllImport("psapi.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetPerformanceInfo(out PerformanceInformation info, uint size);
}

internal sealed record MemoryIncidentEvidence(string Schema, string Status, string PartialReason,
    string JobId, string CommandIdentity, string LaunchId, string ProfileId, int ProfileVersion,
    string ProfileSha256, string SourceIdentity, string HandoffSha256, string ResultSha256,
    string EditorSessionId, BoundMemoryProcess? Unity, BoundMemoryProcess Service,
    BoundMemoryProcess? Worker, long SampleCount, long UnavailableCount,
    MemoryIncidentSample? Baseline, MemoryIncidentSample? Latest, MemoryIncidentExtrema Extrema,
    IReadOnlyList<MemoryIncidentSample> Recent, ObservedCancellation? ServiceCancellation,
    ObservedCancellation? WorkerCancellation)
{
    public const string ExpectedSchema = "resdb-memory-incident-evidence-v1";
    public const int MaximumBytes = 32768;
}

internal sealed class MemoryIncidentCollector
{
    private readonly IMemoryIncidentProbe probe;
    private readonly IIndexJobMonotonicClock clock;
    private readonly long start;
    private long last = -1, count, unavailable;
    private string partial = "none";
    private readonly MemoryIncidentSample?[] ring = new MemoryIncidentSample?[32];
    private int ringNext, ringCount;
    private MemoryIncidentSample? baseline, latest;
    private MemoryIncidentExtrema extrema = new(null, null, null, null, null, null, null, null);
    public BoundMemoryProcess? Unity { get; }
    public BoundMemoryProcess Service { get; }
    public BoundMemoryProcess? Worker { get; private set; }
    public string EditorSessionId { get; }
    public MemoryIncidentCollector(BoundMemoryProcess? unity, BoundMemoryProcess service, string editorSessionId,
        IMemoryIncidentProbe? probe = null, IIndexJobMonotonicClock? clock = null)
    {
        Unity = unity; Service = service; EditorSessionId = editorSessionId;
        this.probe = probe ?? WindowsMemoryIncidentProbe.Instance;
        this.clock = clock ?? SystemIndexJobMonotonicClock.Instance;
        try { start = this.clock.GetTimestamp(); } catch { partial = "clock_error"; }
    }
    public void BindWorker(IndexWorkerLaunchObservation identity) => Worker = new("worker",
        checked((int)identity.ProcessId), identity.ProcessStartUtcTicks, "utc_ticks");
    public void Sample(string boundary = "periodic")
    {
        try
        {
            var timestamp = clock.GetTimestamp();
            if (clock.Frequency <= 0 || timestamp < start) throw new InvalidOperationException();
            var ms = checked((long)((timestamp - start) * 1000d / clock.Frequency));
            if (ms < last) throw new InvalidOperationException();
            if (boundary == "periodic" && last >= 0 && ms - last < 2000) return;
            var u = SafeProcess(Unity); var s = SafeProcess(Service); var w = SafeProcess(Worker);
            SystemMemoryObservation system;
            try { system = probe.System(); } catch { system = new(null, null, null, null, "probe_error"); }
            if (u.Unavailable != "none" || s.Unavailable != "none" || w.Unavailable != "none" || system.Unavailable != "none")
            { unavailable++; partial = "unavailable_observations"; }
            var sample = new MemoryIncidentSample(ms, boundary, u, s, w, system);
            baseline ??= sample; latest = sample; count++; last = ms;
            ring[ringNext] = sample; ringNext = (ringNext + 1) % 32; ringCount = Math.Min(32, ringCount + 1);
            extrema = new(Max(extrema.UnityWorkingSetPeak, u.WorkingSetBytes), Max(extrema.UnityPrivatePeak, u.PrivateBytes),
                Max(extrema.ServiceWorkingSetPeak, s.WorkingSetBytes), Max(extrema.ServicePrivatePeak, s.PrivateBytes),
                Max(extrema.WorkerWorkingSetPeak, w.WorkingSetBytes), Max(extrema.WorkerPrivatePeak, w.PrivateBytes),
                Min(extrema.AvailablePhysicalMinimum, system.AvailablePhysicalBytes), Min(extrema.RemainingCommitMinimum, system.RemainingCommitBytes));
        }
        catch { partial = "clock_or_probe_error"; }
    }
    private ProcessMemoryObservation SafeProcess(BoundMemoryProcess? identity)
    { try { return probe.Process(identity); } catch { return new(null, null, "probe_error"); } }
    private static long? Max(long? a, long? b) => a == null ? b : b == null ? a : Math.Max(a.Value, b.Value);
    private static long? Min(long? a, long? b) => a == null ? b : b == null ? a : Math.Min(a.Value, b.Value);
    public MemoryIncidentEvidence Capture(SourceEpochWorkerFastHandoff h, string requestHash, string resultHash,
        ObservedCancellation? serviceCancellation, ObservedCancellation? workerCancellation)
    {
        var recent = Enumerable.Range(0, ringCount).Select(i => ring[(ringNext - ringCount + i + 32) % 32]!).ToArray();
        return new(MemoryIncidentEvidence.ExpectedSchema, partial == "none" ? "complete" : "partial", partial,
            h.JobId, h.CommandIdentity, h.WorkerLaunchId, h.ExecutionProfile.ProfileId, h.ExecutionProfile.ProfileVersion,
            h.ExecutionProfile.ConfigurationSha256, h.BindingIdentity, requestHash, resultHash, EditorSessionId,
            Unity, Service, Worker, count, unavailable, baseline, latest, extrema, recent, serviceCancellation, workerCancellation);
    }
}

internal static class MemoryIncidentEvidenceStore
{
    public static string PathFor(SourceEpochWorkerPaths p) => p.ResultPath.Replace(".fast-result.json", ".memory-incident.json", StringComparison.Ordinal);
    public static bool TryPublish(ProjectServicePaths paths, SourceEpochWorkerPaths p, MemoryIncidentEvidence record)
    {
        try
        {
            Validate(record);
            IndexWorkerProtocol.WriteMemoryIncident(paths, PathFor(p), record);
            return true;
        }
        catch { return false; }
    }
    public static MemoryIncidentEvidence Read(ProjectServicePaths paths, SourceEpochWorkerPaths p, SourceEpochWorkerFastHandoff h)
    {
        var path = PathFor(p); paths.AssertOwned(path);
        if (new FileInfo(path).Length > MemoryIncidentEvidence.MaximumBytes) throw new InvalidDataException("memory_incident_size");
        var record = IndexWorkerProtocol.ReadMemoryIncident(paths, path);
        Validate(record);
        if (record.JobId != h.JobId || record.LaunchId != h.WorkerLaunchId || record.CommandIdentity != h.CommandIdentity ||
            record.SourceIdentity != h.BindingIdentity || record.ProfileSha256 != h.ExecutionProfile.ConfigurationSha256 ||
            record.HandoffSha256 != IndexWorkerProtocol.ComputeSha256(p.HandoffPath) ||
            record.ResultSha256 != IndexWorkerProtocol.ComputeSha256(p.ResultPath)) throw new InvalidDataException("memory_incident_binding");
        return record;
    }
    public static string Availability(ProjectServicePaths paths, SourceEpochWorkerPaths p, SourceEpochWorkerFastHandoff h)
    { try { return Read(paths, p, h).Status; } catch { return "unavailable"; } }
    private static void Validate(MemoryIncidentEvidence r)
    {
        if (r.Schema != MemoryIncidentEvidence.ExpectedSchema || r.Recent.Count > 32 ||
            r.SampleCount < r.Recent.Count || r.UnavailableCount < 0 || r.UnavailableCount > r.SampleCount ||
            r.Status is not ("complete" or "partial") ||
            ExternalControlProtocol.SerializeCanonical(r).Length > MemoryIncidentEvidence.MaximumBytes)
            throw new InvalidDataException("memory_incident_invalid");
    }
}
internal static partial class IndexWorkerProtocol
{
    internal static void WriteMemoryIncident(ProjectServicePaths p, string path, MemoryIncidentEvidence r) => WriteCanonical(p, path, r);
    internal static MemoryIncidentEvidence ReadMemoryIncident(ProjectServicePaths p, string path) => ReadCanonical<MemoryIncidentEvidence>(p, path, "memory incident evidence");
}
