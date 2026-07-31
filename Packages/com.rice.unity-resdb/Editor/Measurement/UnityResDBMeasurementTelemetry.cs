using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBMeasurementDurationSeries
    {
        private const int DefaultSampleCapacity = 8192;

        private readonly long[] samples;
        private int sampleCount;
        private ulong randomState = 0x9e3779b97f4a7c15UL;

        public UnityResDBMeasurementDurationSeries(int sampleCapacity = DefaultSampleCapacity)
        {
            if (sampleCapacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleCapacity));
            }

            samples = new long[sampleCapacity];
        }

        public long Count { get; private set; }

        public long TotalMicroseconds { get; private set; }

        public long MaximumMicroseconds { get; private set; }

        public void Observe(Stopwatch stopwatch)
        {
            if (stopwatch == null)
            {
                throw new ArgumentNullException(nameof(stopwatch));
            }

            Observe(ToMicroseconds(stopwatch.Elapsed));
        }

        public void Observe(TimeSpan duration)
        {
            Observe(ToMicroseconds(duration));
        }

        public void Observe(long microseconds)
        {
            if (microseconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(microseconds));
            }

            Count = checked(Count + 1L);
            TotalMicroseconds = checked(TotalMicroseconds + microseconds);
            MaximumMicroseconds = Math.Max(MaximumMicroseconds, microseconds);
            if (sampleCount < samples.Length)
            {
                samples[sampleCount++] = microseconds;
                return;
            }

            randomState = unchecked(randomState * 6364136223846793005UL + 1442695040888963407UL);
            var selected = randomState % (ulong)Count;
            if (selected < (ulong)samples.Length)
            {
                samples[(int)selected] = microseconds;
            }
        }

        public IDictionary<string, object> ToJsonObject()
        {
            return ToJsonObject("us");
        }

        public IDictionary<string, object> ToJsonObject(string unitSuffix)
        {
            if (string.IsNullOrEmpty(unitSuffix) ||
                unitSuffix.Any(character =>
                    !((character >= 'a' && character <= 'z') || character == '_')))
            {
                throw new ArgumentException(
                    "Measurement unit suffix must contain lowercase ASCII letters or underscores.",
                    nameof(unitSuffix));
            }

            var sorted = new long[sampleCount];
            Array.Copy(samples, sorted, sampleCount);
            Array.Sort(sorted);
            return UnityResDBJson.Object(
                UnityResDBJson.Member("count", Count),
                UnityResDBJson.Member("maximum_" + unitSuffix, MaximumMicroseconds),
                UnityResDBJson.Member(
                    "mean_" + unitSuffix,
                    Count == 0 ? 0L : TotalMicroseconds / Count),
                UnityResDBJson.Member("p50_" + unitSuffix, Percentile(sorted, 50)),
                UnityResDBJson.Member("p95_" + unitSuffix, Percentile(sorted, 95)),
                UnityResDBJson.Member("p99_" + unitSuffix, Percentile(sorted, 99)),
                UnityResDBJson.Member("sample_count", sampleCount),
                UnityResDBJson.Member("sample_capacity", samples.Length),
                UnityResDBJson.Member("total_" + unitSuffix, TotalMicroseconds));
        }

        public static long ToMicroseconds(TimeSpan duration)
        {
            return Math.Max(0L, duration.Ticks / 10L);
        }

        private static long Percentile(long[] sorted, int percentile)
        {
            if (sorted.Length == 0)
            {
                return 0L;
            }

            var index = (int)Math.Ceiling((sorted.Length - 1) * percentile / 100d);
            return sorted[Math.Max(0, Math.Min(sorted.Length - 1, index))];
        }
    }

    internal sealed class UnityResDBMeasurementRecorder
    {
        private const long UnresponsiveThresholdMicroseconds = 100000L;

        private readonly SortedDictionary<string, UnityResDBMeasurementDurationSeries> apiCalls =
            new SortedDictionary<string, UnityResDBMeasurementDurationSeries>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, long> producerPhaseMicroseconds =
            new SortedDictionary<string, long>(StringComparer.Ordinal);
        private readonly UnityResDBMeasurementDurationSeries editorUpdateGaps =
            new UnityResDBMeasurementDurationSeries();
        private readonly UnityResDBMeasurementDurationSeries mainThreadWorkUnits =
            new UnityResDBMeasurementDurationSeries();
        private string currentProducerPhase;
        private long currentProducerPhaseStartedTimestamp;
        private double previousEditorUpdateTime = -1d;

        public long EnumeratedPathCount { get; private set; }

        public long CompletedRootCount { get; private set; }

        public long UnresponsiveIntervalCount { get; private set; }

        public long UnresponsiveTotalMicroseconds { get; private set; }

        public long MaximumUnresponsiveMicroseconds { get; private set; }

        public void ObserveEnumeratedPath()
        {
            EnumeratedPathCount = checked(EnumeratedPathCount + 1L);
        }

        public void ObserveCompletedRoot(int completedRootCount)
        {
            CompletedRootCount = Math.Max(CompletedRootCount, completedRootCount);
        }

        public void ObserveApiCall(string operation, Stopwatch stopwatch)
        {
            if (string.IsNullOrEmpty(operation))
            {
                throw new ArgumentException("Measurement operation is required.", nameof(operation));
            }

            if (!apiCalls.TryGetValue(operation, out var series))
            {
                series = new UnityResDBMeasurementDurationSeries();
                apiCalls.Add(operation, series);
            }

            series.Observe(stopwatch);
        }

        public void ObserveMainThreadWorkUnit(Stopwatch stopwatch)
        {
            mainThreadWorkUnits.Observe(stopwatch);
        }

        public void ObserveEditorUpdate(double editorTime)
        {
            if (previousEditorUpdateTime >= 0d)
            {
                var gap = TimeSpan.FromSeconds(Math.Max(0d, editorTime - previousEditorUpdateTime));
                var gapMicroseconds = UnityResDBMeasurementDurationSeries.ToMicroseconds(gap);
                editorUpdateGaps.Observe(gapMicroseconds);
                if (gapMicroseconds >= UnresponsiveThresholdMicroseconds)
                {
                    UnresponsiveIntervalCount = checked(UnresponsiveIntervalCount + 1L);
                    UnresponsiveTotalMicroseconds = checked(
                        UnresponsiveTotalMicroseconds + gapMicroseconds);
                    MaximumUnresponsiveMicroseconds = Math.Max(
                        MaximumUnresponsiveMicroseconds,
                        gapMicroseconds);
                }
            }

            previousEditorUpdateTime = editorTime;
        }

        public void ChangeProducerPhase(UnityResDBSnapshotPhase phase)
        {
            CloseProducerPhase();
            currentProducerPhase = phase.ToString().ToLowerInvariant();
            currentProducerPhaseStartedTimestamp = Stopwatch.GetTimestamp();
        }

        public void CompleteProducerPhases()
        {
            CloseProducerPhase();
        }

        public IDictionary<string, object> ToJsonObject()
        {
            var api = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (var pair in apiCalls)
            {
                api.Add(pair.Key, pair.Value.ToJsonObject());
            }

            var phases = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (var pair in producerPhaseMicroseconds)
            {
                phases.Add(pair.Key, pair.Value);
            }

            return UnityResDBJson.Object(
                UnityResDBJson.Member("asset_database_calls", api),
                UnityResDBJson.Member("completed_root_count", CompletedRootCount),
                UnityResDBJson.Member("editor_update_gaps", editorUpdateGaps.ToJsonObject()),
                UnityResDBJson.Member("enumerated_path_count", EnumeratedPathCount),
                UnityResDBJson.Member("main_thread_work_units", mainThreadWorkUnits.ToJsonObject()),
                UnityResDBJson.Member("producer_phase_us", phases),
                UnityResDBJson.Member(
                    "unresponsive_intervals",
                    UnityResDBJson.Object(
                        UnityResDBJson.Member("count", UnresponsiveIntervalCount),
                        UnityResDBJson.Member("maximum_us", MaximumUnresponsiveMicroseconds),
                        UnityResDBJson.Member("threshold_us", UnresponsiveThresholdMicroseconds),
                        UnityResDBJson.Member("total_us", UnresponsiveTotalMicroseconds))));
        }

        private void CloseProducerPhase()
        {
            if (currentProducerPhase == null)
            {
                return;
            }

            var elapsed = Stopwatch.GetTimestamp() - currentProducerPhaseStartedTimestamp;
            var microseconds = elapsed <= 0
                ? 0L
                : (long)(elapsed * 1000000d / Stopwatch.Frequency);
            if (producerPhaseMicroseconds.TryGetValue(currentProducerPhase, out var previous))
            {
                producerPhaseMicroseconds[currentProducerPhase] = checked(previous + microseconds);
            }
            else
            {
                producerPhaseMicroseconds.Add(currentProducerPhase, microseconds);
            }

            currentProducerPhase = null;
            currentProducerPhaseStartedTimestamp = 0L;
        }
    }

    internal sealed class UnityResDBMeasurementProgressSink : IUnityResDBSnapshotProgressSink
    {
        private readonly UnityResDBMeasurementRecorder recorder;

        public UnityResDBMeasurementProgressSink(UnityResDBMeasurementRecorder recorder)
        {
            this.recorder = recorder ?? throw new ArgumentNullException(nameof(recorder));
        }

        public void CandidateObserved(UnityResDBCandidate candidate)
        {
        }

        public void RootCompleted(int completedRootCount)
        {
            recorder.ObserveCompletedRoot(completedRootCount);
        }

        public void AssetCandidateCompleted(string guid, UnityResDBAssetRecord record)
        {
        }

        public void EdgeObserved(UnityResDBDependencyEdge edge)
        {
        }

        public void DependencySourceCompleted(string sourceGuid, int completedSourceCount)
        {
        }

        public void PhaseChanged(UnityResDBSnapshotPhase phase)
        {
            recorder.ChangeProducerPhase(phase);
        }
    }

    internal sealed class UnityResDBMeasuredAssetPathEnumerator : IUnityResDBAssetPathEnumerator
    {
        private readonly IUnityResDBAssetPathEnumerator inner;
        private readonly UnityResDBMeasurementRecorder recorder;

        public UnityResDBMeasuredAssetPathEnumerator(
            IUnityResDBAssetPathEnumerator inner,
            UnityResDBMeasurementRecorder recorder)
        {
            this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
            this.recorder = recorder ?? throw new ArgumentNullException(nameof(recorder));
        }

        public IEnumerable<string> EnumerateFiles(string root)
        {
            using (var enumerator = inner.EnumerateFiles(root).GetEnumerator())
            {
                while (true)
                {
                    var stopwatch = Stopwatch.StartNew();
                    var hasNext = enumerator.MoveNext();
                    stopwatch.Stop();
                    recorder.ObserveApiCall("FileEnumeration.MoveNext", stopwatch);
                    if (!hasNext)
                    {
                        yield break;
                    }

                    recorder.ObserveEnumeratedPath();
                    yield return enumerator.Current;
                }
            }
        }
    }

    internal sealed class UnityResDBMeasuredAssetDatabase : IUnityResDBAssetDatabase
    {
        private readonly IUnityResDBAssetDatabase inner;
        private readonly UnityResDBMeasurementRecorder recorder;

        public UnityResDBMeasuredAssetDatabase(
            IUnityResDBAssetDatabase inner,
            UnityResDBMeasurementRecorder recorder)
        {
            this.inner = inner ?? throw new ArgumentNullException(nameof(inner));
            this.recorder = recorder ?? throw new ArgumentNullException(nameof(recorder));
        }

        public string[] FindAssets(string root)
        {
            return Measure("AssetDatabase.FindAssets", () => inner.FindAssets(root));
        }

        public string GuidToAssetPath(string guid)
        {
            return Measure("AssetDatabase.GUIDToAssetPath", () => inner.GuidToAssetPath(guid));
        }

        public bool IsValidFolder(string path)
        {
            return Measure("AssetDatabase.IsValidFolder", () => inner.IsValidFolder(path));
        }

        public Type GetMainAssetTypeAtPath(string path)
        {
            return Measure(
                "AssetDatabase.GetMainAssetTypeAtPath",
                () => inner.GetMainAssetTypeAtPath(path));
        }

        public Type GetImporterType(string path)
        {
            return Measure("AssetDatabase.GetImporterType", () => inner.GetImporterType(path));
        }

        public string AssetPathToGuid(string path)
        {
            return Measure("AssetDatabase.AssetPathToGUID", () => inner.AssetPathToGuid(path));
        }

        public UnityEngine.Object LoadMainAssetAtPath(string path)
        {
            return Measure(
                "AssetDatabase.LoadMainAssetAtPath",
                () => inner.LoadMainAssetAtPath(path));
        }

        public string[] GetLabels(UnityEngine.Object asset)
        {
            return Measure("AssetDatabase.GetLabels", () => inner.GetLabels(asset));
        }

        public string[] GetDependencies(string path)
        {
            return Measure("AssetDatabase.GetDependencies", () => inner.GetDependencies(path));
        }

        private T Measure<T>(string operation, Func<T> action)
        {
            var stopwatch = Stopwatch.StartNew();
            try
            {
                return action();
            }
            finally
            {
                stopwatch.Stop();
                recorder.ObserveApiCall(operation, stopwatch);
            }
        }
    }

    internal sealed class UnityResDBMeasurementAssetSummary
    {
        private readonly SortedDictionary<string, long> mainTypes =
            new SortedDictionary<string, long>(StringComparer.Ordinal);

        private UnityResDBMeasurementAssetSummary()
        {
        }

        public long AssetCount { get; private set; }

        public long ResourceCount { get; private set; }

        public long ReferenceTargetCount { get; private set; }

        public long EdgeCount { get; private set; }

        public long AssetsBytes { get; private set; }

        public long EdgesBytes { get; private set; }

        public static UnityResDBMeasurementAssetSummary Read(UnityResDBStagedSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            var result = new UnityResDBMeasurementAssetSummary
            {
                AssetsBytes = new FileInfo(snapshot.AssetsPath).Length,
                EdgesBytes = new FileInfo(snapshot.EdgesPath).Length,
                EdgeCount = snapshot.DependencyEdges.RecordCount
            };
            foreach (var line in File.ReadLines(snapshot.AssetsPath, Encoding.UTF8))
            {
                var asset = UnityResDBAssetRecord.ParseCanonical(
                    Encoding.UTF8.GetBytes(line + "\n"),
                    snapshot.Settings.ProtocolSchemaVersion);
                result.AssetCount = checked(result.AssetCount + 1L);
                if (asset.NodeRole == UnityResDBAssetNodeRole.Resource)
                {
                    result.ResourceCount = checked(result.ResourceCount + 1L);
                }
                else
                {
                    result.ReferenceTargetCount = checked(result.ReferenceTargetCount + 1L);
                }

                result.mainTypes.TryGetValue(asset.MainType, out var count);
                result.mainTypes[asset.MainType] = checked(count + 1L);
            }

            if (result.AssetCount != snapshot.Assets.RecordCount)
            {
                throw new InvalidDataException("Measurement Asset summary count changed.");
            }

            return result;
        }

        public IDictionary<string, object> ToJsonObject()
        {
            var types = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (var pair in mainTypes)
            {
                types.Add(pair.Key, pair.Value);
            }

            return UnityResDBJson.Object(
                UnityResDBJson.Member("asset_count", AssetCount),
                UnityResDBJson.Member("assets_bytes", AssetsBytes),
                UnityResDBJson.Member("direct_edge_count", EdgeCount),
                UnityResDBJson.Member("edges_bytes", EdgesBytes),
                UnityResDBJson.Member("main_type_distribution", types),
                UnityResDBJson.Member("reference_target_count", ReferenceTargetCount),
                UnityResDBJson.Member("resource_count", ResourceCount));
        }
    }

    internal sealed class UnityResDBMeasurementResourceSampler : IDisposable
    {
        private readonly Process process = Process.GetCurrentProcess();
        private readonly UnityResDBMeasurementDurationSeries systemCpuBasisPoints =
            new UnityResDBMeasurementDurationSeries(2048);
        private readonly UnityResDBResourceSample baseline;
        private readonly TimeSpan baselineCpu;
        private readonly IoCounters baselineIo;
        private SystemCpuTimes previousSystemTimes;
        private UnityResDBResourceSample peak;
        private UnityResDBResourceSample postDrain;
        private IoCounters postDrainIo;

        public UnityResDBMeasurementResourceSampler()
        {
            baseline = CaptureMemory();
            peak = baseline;
            postDrain = baseline;
            baselineCpu = process.TotalProcessorTime;
            baselineIo = TryReadIo(process.Handle);
            postDrainIo = baselineIo;
            previousSystemTimes = TryReadSystemCpu();
        }

        public void Sample()
        {
            postDrain = CaptureMemory();
            peak = new UnityResDBResourceSample(
                Math.Max(peak.WorkingSetBytes, postDrain.WorkingSetBytes),
                Math.Max(peak.PrivateBytes, postDrain.PrivateBytes),
                Math.Max(peak.ManagedBytes, postDrain.ManagedBytes),
                Math.Max(peak.UnityAllocatedBytes, postDrain.UnityAllocatedBytes),
                peak.AvailableSystemBytes < 0
                    ? postDrain.AvailableSystemBytes
                    : postDrain.AvailableSystemBytes < 0
                        ? peak.AvailableSystemBytes
                        : Math.Min(peak.AvailableSystemBytes, postDrain.AvailableSystemBytes));
            postDrainIo = TryReadIo(process.Handle);
            var currentSystem = TryReadSystemCpu();
            if (previousSystemTimes.IsValid && currentSystem.IsValid)
            {
                var totalDelta = currentSystem.Total - previousSystemTimes.Total;
                var idleDelta = currentSystem.Idle - previousSystemTimes.Idle;
                if (totalDelta > 0L)
                {
                    var busy = Math.Max(0L, totalDelta - Math.Max(0L, idleDelta));
                    systemCpuBasisPoints.Observe(Math.Min(10000L, busy * 10000L / totalDelta));
                }
            }

            previousSystemTimes = currentSystem;
        }

        public IDictionary<string, object> ToJsonObject()
        {
            Sample();
            process.Refresh();
            var cpuDelta = process.TotalProcessorTime - baselineCpu;
            return UnityResDBJson.Object(
                UnityResDBJson.Member("baseline", baseline.ToJsonObject()),
                UnityResDBJson.Member(
                    "process_cpu_time_us",
                    UnityResDBMeasurementDurationSeries.ToMicroseconds(cpuDelta)),
                UnityResDBJson.Member(
                    "process_io_read_bytes",
                    Delta(postDrainIo.ReadTransferCount, baselineIo.ReadTransferCount)),
                UnityResDBJson.Member(
                    "process_io_write_bytes",
                    Delta(postDrainIo.WriteTransferCount, baselineIo.WriteTransferCount)),
                UnityResDBJson.Member("peak", peak.ToJsonObject()),
                UnityResDBJson.Member("post_drain", postDrain.ToJsonObject()),
                UnityResDBJson.Member(
                    "system_cpu_basis_points",
                    systemCpuBasisPoints.ToJsonObject("basis_points")));
        }

        public void Dispose()
        {
            process.Dispose();
        }

        private UnityResDBResourceSample CaptureMemory()
        {
            var memory = UnityResDBProcessMemory.Capture(process);
            return new UnityResDBResourceSample(
                memory.WorkingSetBytes,
                memory.PrivateBytes,
                GC.GetTotalMemory(forceFullCollection: false),
                UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong(),
                UnityResDBSystemMemory.GetAvailablePhysicalBytes());
        }

        private static long Delta(ulong current, ulong baselineValue)
        {
            var delta = current >= baselineValue ? current - baselineValue : 0UL;
            return delta > long.MaxValue ? long.MaxValue : (long)delta;
        }

        private static IoCounters TryReadIo(IntPtr handle)
        {
#if UNITY_EDITOR_WIN
            if (GetProcessIoCounters(handle, out var counters))
            {
                return counters;
            }
#endif
            return default(IoCounters);
        }

        private static SystemCpuTimes TryReadSystemCpu()
        {
#if UNITY_EDITOR_WIN
            if (GetSystemTimes(out var idle, out var kernel, out var user))
            {
                var idleValue = ToInt64(idle);
                var kernelValue = ToInt64(kernel);
                var userValue = ToInt64(user);
                return new SystemCpuTimes(idleValue, checked(kernelValue + userValue), true);
            }
#endif
            return default(SystemCpuTimes);
        }

#if UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential)]
        private struct NativeFileTime
        {
            public uint Low;
            public uint High;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetProcessIoCounters(IntPtr processHandle, out IoCounters counters);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetSystemTimes(
            out NativeFileTime idleTime,
            out NativeFileTime kernelTime,
            out NativeFileTime userTime);

        private static long ToInt64(NativeFileTime value)
        {
            return unchecked((long)(((ulong)value.High << 32) | value.Low));
        }
#endif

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

        private struct SystemCpuTimes
        {
            public SystemCpuTimes(long idle, long total, bool isValid)
            {
                Idle = idle;
                Total = total;
                IsValid = isValid;
            }

            public long Idle { get; }

            public long Total { get; }

            public bool IsValid { get; }
        }
    }
}
