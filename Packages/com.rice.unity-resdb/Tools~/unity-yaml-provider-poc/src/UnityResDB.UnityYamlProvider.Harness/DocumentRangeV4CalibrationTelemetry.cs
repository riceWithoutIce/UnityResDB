using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4CalibrationPhaseTracker
{
    private readonly long[] workerStarted;
    private readonly long[] workerCompleted;
    private readonly long[] workerAllocatedBefore;
    private readonly long[] workerAllocatedAfter;
    private long integrityStarted;
    private long integrityCompleted;
    private long integrityAllocatedBefore;
    private long integrityAllocatedAfter;
    private long reductionStarted;
    private long reductionCompleted;
    private long reductionAllocatedBefore;
    private long reductionAllocatedAfter;

    public DocumentRangeV4CalibrationPhaseTracker(int workerCount)
    {
        if (workerCount < 1 || workerCount > DocumentRangeV4ProfileCodec.StructuralLaneLimit)
        {
            throw new ArgumentOutOfRangeException(nameof(workerCount));
        }
        workerStarted = new long[workerCount];
        workerCompleted = new long[workerCount];
        workerAllocatedBefore = new long[workerCount];
        workerAllocatedAfter = new long[workerCount];
    }

    public DocumentRangeV4IntegrityReductionHooks CreateHooks(int workerSkewMilliseconds)
    {
        if (workerSkewMilliseconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(workerSkewMilliseconds));
        }
        return new DocumentRangeV4IntegrityReductionHooks(
            BeforeWorkerParse: (workerIndex, cancellationToken) =>
            {
                if (workerSkewMilliseconds != 0)
                {
                    var delay = checked(workerIndex * workerSkewMilliseconds);
                    _ = cancellationToken.WaitHandle.WaitOne(
                        TimeSpan.FromMilliseconds(delay));
                    cancellationToken.ThrowIfCancellationRequested();
                }
                workerAllocatedBefore[workerIndex] =
                    GC.GetAllocatedBytesForCurrentThread();
                workerStarted[workerIndex] = Stopwatch.GetTimestamp();
            },
            AfterWorkerParse: workerIndex =>
            {
                workerCompleted[workerIndex] = Stopwatch.GetTimestamp();
                workerAllocatedAfter[workerIndex] =
                    GC.GetAllocatedBytesForCurrentThread();
            },
            BeforeIntegrityScan: _ =>
            {
                integrityAllocatedBefore = GC.GetAllocatedBytesForCurrentThread();
                integrityStarted = Stopwatch.GetTimestamp();
            },
            OnIntegrityTerminated: () =>
            {
                integrityCompleted = Stopwatch.GetTimestamp();
                integrityAllocatedAfter = GC.GetAllocatedBytesForCurrentThread();
            },
            BeforeIdentityRevalidation: () =>
            {
                reductionAllocatedBefore = GC.GetAllocatedBytesForCurrentThread();
                reductionStarted = Stopwatch.GetTimestamp();
            },
            BeforeGeneratedCommit: () =>
            {
                reductionCompleted = Stopwatch.GetTimestamp();
                reductionAllocatedAfter = GC.GetAllocatedBytesForCurrentThread();
            });
    }

    public DocumentRangeV4CalibrationPhaseReceipt Snapshot(long planningMicroseconds)
    {
        var intervals = Enumerable.Range(0, workerStarted.Length)
            .Where(index => workerStarted[index] > 0 &&
                workerCompleted[index] >= workerStarted[index])
            .Select(index => new Interval(workerStarted[index], workerCompleted[index]))
            .ToArray();
        var parserStart = intervals.Length == 0 ? 0 : intervals.Min(value => value.Start);
        var parserEnd = intervals.Length == 0 ? 0 : intervals.Max(value => value.End);
        var (overlapTicks, maximumConcurrent) = CalculateOverlap(intervals);
        var workerAllocations = Enumerable.Range(0, workerStarted.Length)
            .Select(index => PositiveDelta(
                workerAllocatedAfter[index],
                workerAllocatedBefore[index]))
            .ToArray();
        return new DocumentRangeV4CalibrationPhaseReceipt(
            planningMicroseconds,
            ToMicroseconds(parserEnd - parserStart),
            ToMicroseconds(overlapTicks),
            maximumConcurrent,
            ToMicroseconds(integrityCompleted - integrityStarted),
            ToMicroseconds(reductionCompleted - reductionStarted),
            workerAllocations.Length == 0 ? 0 : workerAllocations.Max(),
            workerAllocations.Sum(),
            PositiveDelta(integrityAllocatedAfter, integrityAllocatedBefore),
            PositiveDelta(reductionAllocatedAfter, reductionAllocatedBefore));
    }

    private static (long OverlapTicks, int MaximumConcurrent) CalculateOverlap(
        IReadOnlyList<Interval> intervals)
    {
        var events = intervals
            .SelectMany(value => new[]
            {
                new IntervalEvent(value.Start, Delta: 1),
                new IntervalEvent(value.End, Delta: -1)
            })
            .OrderBy(value => value.Timestamp)
            .ThenBy(value => value.Delta)
            .ToArray();
        var active = 0;
        var maximum = 0;
        var overlap = 0L;
        var previous = events.Length == 0 ? 0 : events[0].Timestamp;
        foreach (var current in events)
        {
            if (active >= 2 && current.Timestamp >= previous)
            {
                overlap = checked(overlap + current.Timestamp - previous);
            }
            active = checked(active + current.Delta);
            maximum = Math.Max(maximum, active);
            previous = current.Timestamp;
        }
        return (overlap, maximum);
    }

    private static long PositiveDelta(long after, long before)
    {
        return after >= before ? after - before : 0;
    }

    private static long ToMicroseconds(long ticks)
    {
        return ticks <= 0 ? 0 : checked(ticks * 1_000_000L / Stopwatch.Frequency);
    }

    private sealed record Interval(long Start, long End);

    private sealed record IntervalEvent(long Timestamp, int Delta);
}

internal sealed class DocumentRangeV4CalibrationProcessMeter : IDisposable
{
    private readonly Process process;
    private readonly WorkingSetSampler sampler;
    private readonly Stopwatch wall = Stopwatch.StartNew();
    private readonly TimeSpan cpuBefore;
    private readonly long allocatedBefore;
    private readonly int gen0Before;
    private readonly int gen1Before;
    private readonly int gen2Before;
    private readonly long lohBefore;
    private readonly long startingWorkingSet;
    private readonly DocumentRangeV4ProcessIo ioBefore;
    private readonly bool ioBeforeAvailable;
    private bool completed;

    public DocumentRangeV4CalibrationProcessMeter()
    {
        process = Process.GetCurrentProcess();
        process.Refresh();
        cpuBefore = process.TotalProcessorTime;
        allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
        gen0Before = GC.CollectionCount(0);
        gen1Before = GC.CollectionCount(1);
        gen2Before = GC.CollectionCount(2);
        lohBefore = LohSize();
        startingWorkingSet = process.WorkingSet64;
        ioBeforeAvailable = DocumentRangeV4ProcessIo.TryCapture(
            process.Handle,
            out ioBefore);
        sampler = new WorkingSetSampler(startingWorkingSet);
    }

    public DocumentRangeV4CalibrationProcessReceipt Complete()
    {
        ObjectDisposedException.ThrowIf(completed, this);
        wall.Stop();
        sampler.Dispose();
        process.Refresh();
        var ioAfterAvailable = DocumentRangeV4ProcessIo.TryCapture(
            process.Handle,
            out var ioAfter);
        completed = true;
        return new DocumentRangeV4CalibrationProcessReceipt(
            checked(wall.ElapsedTicks * 1_000_000L / Stopwatch.Frequency),
            Math.Max(0, (process.TotalProcessorTime - cpuBefore).TotalMilliseconds),
            startingWorkingSet,
            Math.Max(startingWorkingSet, sampler.PeakWorkingSetBytes),
            PositiveDelta(GC.GetTotalAllocatedBytes(precise: true), allocatedBefore),
            Math.Max(0, GC.CollectionCount(0) - gen0Before),
            Math.Max(0, GC.CollectionCount(1) - gen1Before),
            Math.Max(0, GC.CollectionCount(2) - gen2Before),
            lohBefore,
            LohSize(),
            ioBeforeAvailable && ioAfterAvailable,
            ioBeforeAvailable && ioAfterAvailable
                ? ToLong(Delta(ioAfter.ReadTransferCount, ioBefore.ReadTransferCount))
                : null,
            ioBeforeAvailable && ioAfterAvailable
                ? ToLong(Delta(ioAfter.WriteTransferCount, ioBefore.WriteTransferCount))
                : null,
            ioBeforeAvailable && ioAfterAvailable
                ? ToLong(Delta(ioAfter.ReadOperationCount, ioBefore.ReadOperationCount))
                : null,
            ioBeforeAvailable && ioAfterAvailable
                ? ToLong(Delta(ioAfter.WriteOperationCount, ioBefore.WriteOperationCount))
                : null,
            sampler.SampleCount);
    }

    public void Dispose()
    {
        if (!completed)
        {
            sampler.Dispose();
            completed = true;
        }
        process.Dispose();
    }

    private static long LohSize()
    {
        var generations = GC.GetGCMemoryInfo().GenerationInfo;
        return generations.Length > 3 ? generations[3].SizeAfterBytes : 0;
    }

    private static long PositiveDelta(long after, long before)
    {
        return after >= before ? after - before : 0;
    }

    private static ulong Delta(ulong after, ulong before)
    {
        return after >= before ? after - before : 0;
    }

    private static long ToLong(ulong value)
    {
        return value > long.MaxValue ? long.MaxValue : (long)value;
    }

    private sealed class WorkingSetSampler : IDisposable
    {
        private readonly ManualResetEventSlim stop = new(false);
        private readonly Thread thread;
        private long peakWorkingSetBytes;
        private int sampleCount;
        private bool disposed;

        public WorkingSetSampler(long initialWorkingSet)
        {
            peakWorkingSetBytes = initialWorkingSet;
            thread = new Thread(Sample)
            {
                IsBackground = true,
                Name = "resdb-v4-calibration-working-set"
            };
            thread.Start();
        }

        public long PeakWorkingSetBytes => Interlocked.Read(ref peakWorkingSetBytes);

        public int SampleCount => Volatile.Read(ref sampleCount);

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            stop.Set();
            if (!thread.Join(TimeSpan.FromSeconds(5)))
            {
                throw new InvalidOperationException(
                    "The calibration Working Set sampler did not stop within its bound.");
            }
            stop.Dispose();
            disposed = true;
        }

        private void Sample()
        {
            using var observed = Process.GetCurrentProcess();
            while (!stop.Wait(TimeSpan.FromMilliseconds(10)))
            {
                try
                {
                    observed.Refresh();
                    UpdateMaximum(ref peakWorkingSetBytes, observed.WorkingSet64);
                    Interlocked.Increment(ref sampleCount);
                }
                catch (InvalidOperationException)
                {
                    return;
                }
            }
            observed.Refresh();
            UpdateMaximum(ref peakWorkingSetBytes, observed.WorkingSet64);
            Interlocked.Increment(ref sampleCount);
        }

        private static void UpdateMaximum(ref long target, long candidate)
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
}

internal readonly record struct DocumentRangeV4ProcessIo(
    ulong ReadOperationCount,
    ulong WriteOperationCount,
    ulong ReadTransferCount,
    ulong WriteTransferCount)
{
    public static bool TryCapture(IntPtr processHandle, out DocumentRangeV4ProcessIo value)
    {
        if (!OperatingSystem.IsWindows() ||
            !GetProcessIoCounters(processHandle, out var counters))
        {
            value = default;
            return false;
        }
        value = new DocumentRangeV4ProcessIo(
            counters.ReadOperationCount,
            counters.WriteOperationCount,
            counters.ReadTransferCount,
            counters.WriteTransferCount);
        return true;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetProcessIoCounters(
        IntPtr processHandle,
        out IoCounters counters);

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
