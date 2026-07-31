using System.Diagnostics;
using System.Runtime.InteropServices;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar;

internal static class MeasurementBuildRunner
{
    private const string SearchProbe = "/";

    public static IDictionary<string, object> Run(
        string projectRoot,
        string measurementRoot)
    {
        using var resources = new SidecarMeasurementResourceSampler();
        var endToEnd = Stopwatch.StartNew();
        var project = ProjectContext.LoadMeasurement(projectRoot, measurementRoot);
        var result = new GenerationBuilder().Build(project);

        var state = new ConsumerStateStore(project).Read() ?? throw new InvalidDataException(
            "Measurement build did not publish an isolated consumer state.");
        state.ValidateOwner(project, GenerationBuilder.ConsumerVersion);
        var active = state.Active ?? throw new InvalidDataException(
            "Measurement build did not publish an isolated active generation.");

        var openTimer = Stopwatch.StartNew();
        using var session = ReadQuerySession.OpenActive(project, active);
        openTimer.Stop();
        var searchTimer = Stopwatch.StartNew();
        var search = session.Search(SearchProbe, limit: 1);
        searchTimer.Stop();
        endToEnd.Stop();

        return UnityResDBJson.Object(
            UnityResDBJson.Member("operation", "measure-build"),
            UnityResDBJson.Member("measurement_root", measurementRoot.Replace('\\', '/')),
            UnityResDBJson.Member(
                "identity",
                UnityResDBJson.Object(
                    UnityResDBJson.Member("project_id", result.ProjectId),
                    UnityResDBJson.Member("instance_id", result.InstanceId),
                    UnityResDBJson.Member("settings_hash", result.SettingsHash),
                    UnityResDBJson.Member("generation", result.Generation),
                    UnityResDBJson.Member("sequence", result.Sequence),
                    UnityResDBJson.Member("sidecar_version", GenerationBuilder.ConsumerVersion),
                    UnityResDBJson.Member(
                        "dotnet_framework",
                        RuntimeInformation.FrameworkDescription),
                    UnityResDBJson.Member("dotnet_runtime", Environment.Version.ToString()),
                    UnityResDBJson.Member(
                        "process_architecture",
                        RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant()),
                    UnityResDBJson.Member("operating_system", RuntimeInformation.OSDescription),
                    UnityResDBJson.Member(
                        "sqlite_version",
                        SQLitePCL.raw.sqlite3_libversion().utf8_to_string()))),
            UnityResDBJson.Member(
                "build",
                UnityResDBJson.Object(
                    UnityResDBJson.Member("asset_count", result.AssetCount),
                    UnityResDBJson.Member("edge_count", result.EdgeCount),
                    UnityResDBJson.Member(
                        "database_path",
                        result.DatabasePath.Replace('\\', '/')),
                    UnityResDBJson.Member(
                        "reused_existing_generation",
                        result.ReusedExistingGeneration),
                    UnityResDBJson.Member(
                        "snapshot_import",
                        SnapshotImportToJson(result.ImportMetrics)))),
            UnityResDBJson.Member(
                "stage_timings_us",
                UnityResDBJson.Object(
                    UnityResDBJson.Member(
                        "snapshot_validation",
                        result.Timings.SnapshotValidationMicroseconds),
                    UnityResDBJson.Member(
                        "sqlite_construction",
                        result.Timings.SqliteConstructionMicroseconds),
                    UnityResDBJson.Member(
                        "sqlite_full_validation",
                        result.Timings.SqliteFullValidationMicroseconds),
                    UnityResDBJson.Member(
                        "consumer_shadow_pointer_commit",
                        result.Timings.ConsumerPointerCommitMicroseconds),
                    UnityResDBJson.Member(
                        "generation_build_total",
                        result.Timings.TotalMicroseconds),
                    UnityResDBJson.Member(
                        "first_query_session_open",
                        ToMicroseconds(openTimer.Elapsed)),
                    UnityResDBJson.Member(
                        "first_bounded_search",
                        ToMicroseconds(searchTimer.Elapsed)),
                    UnityResDBJson.Member(
                        "sidecar_end_to_end",
                        ToMicroseconds(endToEnd.Elapsed)))),
            UnityResDBJson.Member(
                "first_query",
                UnityResDBJson.Object(
                    UnityResDBJson.Member("operation", ReadQueryOperations.Search),
                    UnityResDBJson.Member("query", SearchProbe),
                    UnityResDBJson.Member("limit", 1),
                    UnityResDBJson.Member("item_count", search.Items.Count),
                    UnityResDBJson.Member("truncated", search.Truncated),
                    UnityResDBJson.Member(
                        "full_validation_performed",
                        session.FullValidationPerformed),
                    UnityResDBJson.Member("generation", session.Context.Generation),
                    UnityResDBJson.Member("sequence", session.Context.Sequence))),
            UnityResDBJson.Member(
                "resources",
                resources.Complete(result.ImportMetrics, endToEnd.Elapsed)));
    }

    private static IDictionary<string, object> SnapshotImportToJson(
        GenerationBuildMetrics metrics)
    {
        return UnityResDBJson.Object(
            UnityResDBJson.Member("asset_records_read", metrics.SnapshotAssetRecords),
            UnityResDBJson.Member("edge_records_read", metrics.SnapshotEdgeRecords),
            UnityResDBJson.Member(
                "max_in_flight_records",
                metrics.MaxInFlightSnapshotRecords),
            UnityResDBJson.Member("graph_materialized", metrics.GraphMaterialized),
            UnityResDBJson.Member("baseline_managed_bytes", metrics.BaselineManagedBytes),
            UnityResDBJson.Member("peak_managed_bytes", metrics.PeakManagedBytes),
            UnityResDBJson.Member(
                "baseline_working_set_bytes",
                metrics.BaselineWorkingSetBytes),
            UnityResDBJson.Member("peak_working_set_bytes", metrics.PeakWorkingSetBytes),
            UnityResDBJson.Member("baseline_private_bytes", metrics.BaselinePrivateBytes),
            UnityResDBJson.Member("peak_private_bytes", metrics.PeakPrivateBytes));
    }

    private static long ToMicroseconds(TimeSpan elapsed)
    {
        return Math.Max(0L, elapsed.Ticks / 10L);
    }
}

internal sealed class SidecarMeasurementResourceSampler : IDisposable
{
    private readonly Process process = Process.GetCurrentProcess();
    private readonly SidecarMeasurementSample baseline;
    private readonly TimeSpan baselineCpu;
    private readonly NativeIoCounters baselineIo;
    private readonly NativeSystemCpu baselineSystemCpu;

    public SidecarMeasurementResourceSampler()
    {
        baseline = CaptureSample();
        baselineCpu = process.TotalProcessorTime;
        baselineIo = ReadIo(process.Handle);
        baselineSystemCpu = ReadSystemCpu();
    }

    public IDictionary<string, object> Complete(
        GenerationBuildMetrics buildMetrics,
        TimeSpan elapsed)
    {
        ArgumentNullException.ThrowIfNull(buildMetrics);
        var postDrain = CaptureSample();
        var postCpu = process.TotalProcessorTime;
        var postIo = ReadIo(process.Handle);
        var postSystemCpu = ReadSystemCpu();
        var elapsedMicroseconds = Math.Max(1L, elapsed.Ticks / 10L);
        var readBytes = Delta(postIo.ReadTransferCount, baselineIo.ReadTransferCount);
        var writeBytes = Delta(postIo.WriteTransferCount, baselineIo.WriteTransferCount);
        var peak = new SidecarMeasurementSample(
            Math.Max(buildMetrics.PeakWorkingSetBytes, postDrain.WorkingSetBytes),
            Math.Max(buildMetrics.PeakPrivateBytes, postDrain.PrivateBytes),
            Math.Max(buildMetrics.PeakManagedBytes, postDrain.ManagedBytes),
            MinimumAvailable(baseline.AvailableSystemBytes, postDrain.AvailableSystemBytes));

        return UnityResDBJson.Object(
            UnityResDBJson.Member("steady_state", baseline.ToJsonObject()),
            UnityResDBJson.Member("peak", peak.ToJsonObject()),
            UnityResDBJson.Member("post_drain", postDrain.ToJsonObject()),
            UnityResDBJson.Member(
                "process_cpu_time_us",
                Math.Max(0L, (postCpu - baselineCpu).Ticks / 10L)),
            UnityResDBJson.Member(
                "system_cpu_basis_points",
                CalculateSystemCpuBasisPoints(baselineSystemCpu, postSystemCpu)),
            UnityResDBJson.Member("process_io_read_bytes", readBytes),
            UnityResDBJson.Member("process_io_write_bytes", writeBytes),
            UnityResDBJson.Member(
                "process_io_read_bytes_per_second",
                BytesPerSecond(readBytes, elapsedMicroseconds)),
            UnityResDBJson.Member(
                "process_io_write_bytes_per_second",
                BytesPerSecond(writeBytes, elapsedMicroseconds)));
    }

    public void Dispose()
    {
        process.Dispose();
    }

    private SidecarMeasurementSample CaptureSample()
    {
        process.Refresh();
        return new SidecarMeasurementSample(
            process.WorkingSet64,
            process.PrivateMemorySize64,
            GC.GetTotalMemory(forceFullCollection: false),
            ReadAvailablePhysicalMemory());
    }

    private static long BytesPerSecond(long bytes, long elapsedMicroseconds)
    {
        var rate = bytes * 1000000d / elapsedMicroseconds;
        return rate >= long.MaxValue ? long.MaxValue : Math.Max(0L, (long)Math.Round(rate));
    }

    private static long Delta(ulong current, ulong previous)
    {
        var value = current >= previous ? current - previous : 0UL;
        return value > long.MaxValue ? long.MaxValue : (long)value;
    }

    private static long MinimumAvailable(long left, long right)
    {
        if (left < 0L)
        {
            return right;
        }

        return right < 0L ? left : Math.Min(left, right);
    }

    private static object? CalculateSystemCpuBasisPoints(
        NativeSystemCpu before,
        NativeSystemCpu after)
    {
        if (!before.IsValid || !after.IsValid || after.Total <= before.Total)
        {
            return null;
        }

        var total = after.Total - before.Total;
        var idle = after.Idle >= before.Idle ? after.Idle - before.Idle : 0UL;
        var busy = total > idle ? total - idle : 0UL;
        return Math.Min(10000L, (long)(busy * 10000d / total));
    }

    private static NativeIoCounters ReadIo(IntPtr handle)
    {
        return RuntimeInformation.IsOSPlatform(OSPlatform.Windows) &&
            GetProcessIoCounters(handle, out var counters)
                ? counters
                : default;
    }

    private static NativeSystemCpu ReadSystemCpu()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ||
            !GetSystemTimes(out var idle, out var kernel, out var user))
        {
            return default;
        }

        return new NativeSystemCpu(
            ToUInt64(idle),
            ToUInt64(kernel) + ToUInt64(user),
            true);
    }

    private static long ReadAvailablePhysicalMemory()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return -1L;
        }

        var status = new NativeMemoryStatus
        {
            Length = (uint)Marshal.SizeOf<NativeMemoryStatus>()
        };
        if (!GlobalMemoryStatusEx(ref status))
        {
            return -1L;
        }

        return status.AvailablePhysical > long.MaxValue
            ? long.MaxValue
            : (long)status.AvailablePhysical;
    }

    private static ulong ToUInt64(NativeFileTime value)
    {
        return ((ulong)value.High << 32) | value.Low;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetProcessIoCounters(
        IntPtr processHandle,
        out NativeIoCounters counters);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(
        out NativeFileTime idleTime,
        out NativeFileTime kernelTime,
        out NativeFileTime userTime);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref NativeMemoryStatus status);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeIoCounters
    {
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeFileTime
    {
        public uint Low;
        public uint High;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct NativeMemoryStatus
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

    private readonly record struct NativeSystemCpu(ulong Idle, ulong Total, bool IsValid);
}

internal sealed record SidecarMeasurementSample(
    long WorkingSetBytes,
    long PrivateBytes,
    long ManagedBytes,
    long AvailableSystemBytes)
{
    public IDictionary<string, object> ToJsonObject()
    {
        return UnityResDBJson.Object(
            UnityResDBJson.Member("working_set_bytes", WorkingSetBytes),
            UnityResDBJson.Member("private_bytes", PrivateBytes),
            UnityResDBJson.Member("managed_bytes", ManagedBytes),
            UnityResDBJson.Member("available_system_bytes", AvailableSystemBytes));
    }
}
