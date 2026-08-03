using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Rice.UnityResDB.ParserSelection;

internal sealed record ParseMeasurement(
    string Name,
    string Candidate,
    int MeasurementOrder,
    string Style,
    int RequestedMiB,
    long InputBytes,
    bool Success,
    string? FailureCode,
    long ElapsedMicroseconds,
    long CpuMicroseconds,
    double ThroughputMiBPerSecond,
    long WorkingSetBeforeBytes,
    long PeakWorkingSetBytes,
    long WorkingSetAfterDrainBytes,
    long PrivateBytesBefore,
    long PeakPrivateBytes,
    long PrivateBytesAfterDrain,
    long ManagedHeapBeforeBytes,
    long PeakManagedHeapBytes,
    long ManagedHeapAfterDrainBytes,
    long ManagedAllocatedBytes,
    long RetainedScalarUtf16PayloadBytes,
    long LohBeforeBytes,
    long PeakObservedLohBytes,
    long LohAfterDrainBytes,
    int Gen0Collections,
    int Gen1Collections,
    int Gen2Collections,
    ulong ProcessReadBytes,
    ulong ProcessWriteBytes,
    bool CancellationRequested,
    bool CancellationObserved,
    long? CancellationLatencyMicroseconds,
    int? EventCount,
    int? DocumentCount,
    int? MaxDepth,
    int? MaxScalarChars,
    string? EventSha256);

internal sealed class ParserMeasurementRunner
{
    private readonly IYamlEventAdapter adapter;

    public ParserMeasurementRunner(IYamlEventAdapter adapter)
    {
        this.adapter = adapter;
    }

    public ParseMeasurement Measure(
        LargeScalarInput input,
        int measurementOrder,
        TimeSpan? cancellationDelay = null)
    {
        ForceDrain();
        using var process = Process.GetCurrentProcess();
        process.Refresh();
        var workingSetBefore = process.WorkingSet64;
        var privateBefore = process.PrivateMemorySize64;
        var managedBefore = GC.GetTotalMemory(forceFullCollection: false);
        var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
        var lohBefore = ResourceSampler.GetLohBytes();
        var cpuBefore = process.TotalProcessorTime;
        var ioBefore = ProcessIo.TryCapture(process.Handle, out var startIo) ? startIo : default;
        var gc0Before = GC.CollectionCount(0);
        var gc1Before = GC.CollectionCount(1);
        var gc2Before = GC.CollectionCount(2);
        using var cancellation = new CancellationTokenSource();
        using var sampler = new ResourceSampler();
        var cancellationRequestedAt = 0L;
        Task cancellationTask = Task.CompletedTask;
        if (cancellationDelay.HasValue)
        {
            cancellationTask = Task.Run(async () =>
            {
                await Task.Delay(cancellationDelay.Value).ConfigureAwait(false);
                Interlocked.Exchange(ref cancellationRequestedAt, Stopwatch.GetTimestamp());
                cancellation.Cancel();
            });
        }

        sampler.Start();
        var stopwatch = Stopwatch.StartNew();
        var outcome = adapter.Parse(input.Path, cancellation.Token);
        var parseFinishedAt = Stopwatch.GetTimestamp();
        stopwatch.Stop();
        cancellationTask.GetAwaiter().GetResult();
        sampler.Stop();

        process.Refresh();
        var cpuAfter = process.TotalProcessorTime;
        var ioAfter = ProcessIo.TryCapture(process.Handle, out var endIo) ? endIo : default;
        var allocatedAfter = GC.GetTotalAllocatedBytes(precise: true);
        var cancellationTimestamp = Interlocked.Read(ref cancellationRequestedAt);
        long? cancellationLatency = cancellationTimestamp > 0 && parseFinishedAt >= cancellationTimestamp
            ? ToMicroseconds(parseFinishedAt - cancellationTimestamp)
            : null;
        var cancellationObserved = cancellationDelay.HasValue &&
            !outcome.Success &&
            string.Equals(outcome.FailureCode, "cancelled", StringComparison.Ordinal);

        ForceDrain();
        process.Refresh();
        var workingSetAfterDrain = process.WorkingSet64;
        var privateAfterDrain = process.PrivateMemorySize64;
        var managedAfterDrain = GC.GetTotalMemory(forceFullCollection: false);
        var lohAfterDrain = ResourceSampler.GetLohBytes();
        var elapsedSeconds = Math.Max(stopwatch.Elapsed.TotalSeconds, 0.000001d);
        var inputBytes = new FileInfo(input.Path).Length;
        var summary = outcome.Summary;
        var scalarCharacters = summary?.MaxScalarChars ?? input.ScalarCharacters;
        var retainedScalarCharacters = Math.Min(
            scalarCharacters,
            adapter.MaximumRetainedScalarCharacters);
        var retainedScalarUtf16PayloadBytes = checked(
            (long)retainedScalarCharacters * sizeof(char));
        return new ParseMeasurement(
            input.Name,
            adapter.CandidateName,
            measurementOrder,
            input.Style,
            input.RequestedMiB,
            inputBytes,
            outcome.Success,
            outcome.FailureCode,
            ToMicroseconds(stopwatch.ElapsedTicks),
            checked((long)(cpuAfter - cpuBefore).TotalMicroseconds),
            inputBytes / 1024d / 1024d / elapsedSeconds,
            workingSetBefore,
            Math.Max(sampler.PeakWorkingSetBytes, workingSetBefore),
            workingSetAfterDrain,
            privateBefore,
            Math.Max(sampler.PeakPrivateBytes, privateBefore),
            privateAfterDrain,
            managedBefore,
            Math.Max(sampler.PeakManagedHeapBytes, managedBefore),
            managedAfterDrain,
            Math.Max(0L, allocatedAfter - allocatedBefore),
            retainedScalarUtf16PayloadBytes,
            lohBefore,
            Math.Max(sampler.PeakObservedLohBytes, lohBefore),
            lohAfterDrain,
            GC.CollectionCount(0) - gc0Before,
            GC.CollectionCount(1) - gc1Before,
            GC.CollectionCount(2) - gc2Before,
            ioAfter.ReadTransferCount >= ioBefore.ReadTransferCount
                ? ioAfter.ReadTransferCount - ioBefore.ReadTransferCount
                : 0UL,
            ioAfter.WriteTransferCount >= ioBefore.WriteTransferCount
                ? ioAfter.WriteTransferCount - ioBefore.WriteTransferCount
                : 0UL,
            cancellationDelay.HasValue,
            cancellationObserved,
            cancellationLatency,
            summary?.EventCount,
            summary?.DocumentCount,
            summary?.MaxDepth,
            summary?.MaxScalarChars,
            summary?.EventSha256);
    }

    private static void ForceDrain()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
    }

    private static long ToMicroseconds(long stopwatchTicks)
    {
        return checked((long)Math.Round(
            stopwatchTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero));
    }
}

internal sealed class ResourceSampler : IDisposable
{
    private readonly CancellationTokenSource stop = new();
    private Thread? thread;
    private long peakWorkingSetBytes;
    private long peakPrivateBytes;
    private long peakManagedHeapBytes;
    private long peakObservedLohBytes;

    public long PeakWorkingSetBytes => Interlocked.Read(ref peakWorkingSetBytes);

    public long PeakPrivateBytes => Interlocked.Read(ref peakPrivateBytes);

    public long PeakManagedHeapBytes => Interlocked.Read(ref peakManagedHeapBytes);

    public long PeakObservedLohBytes => Interlocked.Read(ref peakObservedLohBytes);

    public void Start()
    {
        if (thread != null)
        {
            throw new InvalidOperationException("Resource sampler already started.");
        }

        thread = new Thread(SampleLoop)
        {
            IsBackground = true,
            Name = "UnityResDB Parser POC resource sampler"
        };
        thread.Start();
    }

    public void Stop()
    {
        if (thread == null)
        {
            return;
        }

        stop.Cancel();
        thread.Join();
        thread = null;
    }

    public void Dispose()
    {
        Stop();
        stop.Dispose();
    }

    public static long GetLohBytes()
    {
        var generations = GC.GetGCMemoryInfo().GenerationInfo;
        return generations.Length > 3 ? generations[3].SizeAfterBytes : 0L;
    }

    private void SampleLoop()
    {
        using var process = Process.GetCurrentProcess();
        while (!stop.IsCancellationRequested)
        {
            try
            {
                process.Refresh();
                SetMax(ref peakWorkingSetBytes, process.WorkingSet64);
                SetMax(ref peakPrivateBytes, process.PrivateMemorySize64);
                SetMax(ref peakManagedHeapBytes, GC.GetTotalMemory(forceFullCollection: false));
                SetMax(ref peakObservedLohBytes, GetLohBytes());
            }
            catch (InvalidOperationException)
            {
                return;
            }
            stop.Token.WaitHandle.WaitOne(5);
        }
    }

    private static void SetMax(ref long target, long candidate)
    {
        var current = Interlocked.Read(ref target);
        while (candidate > current)
        {
            var observed = Interlocked.CompareExchange(ref target, candidate, current);
            if (observed == current)
            {
                return;
            }
            current = observed;
        }
    }
}

internal readonly record struct ProcessIo(ulong ReadTransferCount, ulong WriteTransferCount)
{
    public static bool TryCapture(IntPtr processHandle, out ProcessIo value)
    {
        if (!OperatingSystem.IsWindows() || !GetProcessIoCounters(processHandle, out var counters))
        {
            value = default;
            return false;
        }

        value = new ProcessIo(counters.ReadTransferCount, counters.WriteTransferCount);
        return true;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetProcessIoCounters(IntPtr process, out IoCounters counters);

    [StructLayout(LayoutKind.Sequential)]
    private struct IoCounters
    {
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }
}

internal sealed record EnvironmentSnapshot(
    string OsDescription,
    string OsArchitecture,
    string ProcessArchitecture,
    string FrameworkDescription,
    int ProcessorCount,
    long TotalAvailableGcMemoryBytes,
    ulong? TotalPhysicalMemoryBytes,
    ulong? AvailablePhysicalMemoryBytes,
    long ProjectDriveAvailableBytes,
    string YamlDotNetAssemblyVersion,
    string YamlDotNetInformationalVersion,
    string PocAssemblySha256,
    string FilesystemCacheState)
{
    public static EnvironmentSnapshot Capture(string projectRoot)
    {
        var candidateAssembly = YamlDotNetEventAdapter.CaptureCandidateAssembly();
        var assemblyPath = typeof(EnvironmentSnapshot).Assembly.Location;
        if (string.IsNullOrWhiteSpace(assemblyPath))
        {
            throw new InvalidOperationException("Current managed assembly path is unavailable.");
        }
        using var stream = File.OpenRead(assemblyPath);
        var assemblyHash = Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(stream)).ToLowerInvariant();
        var root = Path.GetPathRoot(projectRoot) ?? throw new InvalidOperationException(
            "Project root has no drive root.");
        var drive = new DriveInfo(root);
        var memory = SystemMemory.TryCapture(out var physical) ? physical : null;
        return new EnvironmentSnapshot(
            RuntimeInformation.OSDescription,
            RuntimeInformation.OSArchitecture.ToString(),
            RuntimeInformation.ProcessArchitecture.ToString(),
            RuntimeInformation.FrameworkDescription,
            Environment.ProcessorCount,
            GC.GetGCMemoryInfo().TotalAvailableMemoryBytes,
            memory?.TotalPhysical,
            memory?.AvailablePhysical,
            drive.AvailableFreeSpace,
            candidateAssembly.AssemblyVersion,
            candidateAssembly.InformationalVersion,
            assemblyHash,
            "unknown");
    }
}

internal sealed record PhysicalMemory(ulong TotalPhysical, ulong AvailablePhysical);

internal static class SystemMemory
{
    public static bool TryCapture(out PhysicalMemory? value)
    {
        if (!OperatingSystem.IsWindows())
        {
            value = null;
            return false;
        }

        var status = new MemoryStatusEx
        {
            Length = (uint)Marshal.SizeOf<MemoryStatusEx>()
        };
        if (!GlobalMemoryStatusEx(ref status))
        {
            value = null;
            return false;
        }

        value = new PhysicalMemory(status.TotalPhysical, status.AvailablePhysical);
        return true;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }
}
