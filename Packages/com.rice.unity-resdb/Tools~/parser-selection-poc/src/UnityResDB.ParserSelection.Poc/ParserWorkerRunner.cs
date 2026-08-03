using System.Diagnostics;
using System.Text.Json;

namespace Rice.UnityResDB.ParserSelection;

internal sealed record ParserWorkerResult(
    string Schema,
    string Candidate,
    bool Success,
    string? FailureCode,
    long ElapsedMicroseconds,
    long CpuMicroseconds,
    long WorkingSetBeforeBytes,
    long PeakWorkingSetBytes,
    long PrivateBytesBefore,
    long PeakPrivateBytes,
    long ManagedHeapBeforeBytes,
    long PeakManagedHeapBytes,
    long ManagedAllocatedBytes,
    long LohBeforeBytes,
    long PeakObservedLohBytes,
    int Gen0Collections,
    int Gen1Collections,
    int Gen2Collections,
    ulong ProcessReadBytes,
    ulong ProcessWriteBytes,
    long RetainedScalarUtf16PayloadBytes,
    int? EventCount,
    int? DocumentCount,
    int? MaxDepth,
    int? MaxScalarChars,
    string? EventSha256);

internal sealed class ParserWorkerRunner
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true
    };

    public int Run(ParserWorkerOptions options)
    {
        IYamlEventAdapter adapter = options.Candidate switch
        {
            "baseline" => new YamlDotNetEventAdapter(),
            "challenger" => new StrictUnityYamlEventAdapter(),
            _ => throw new ArgumentOutOfRangeException(nameof(options))
        };

        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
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
        using var sampler = new ResourceSampler();

        sampler.Start();
        var stopwatch = Stopwatch.StartNew();
        var outcome = adapter.Parse(
            options.InputPath,
            CancellationToken.None,
            options.MaximumInputBytes);
        stopwatch.Stop();
        sampler.Stop();

        process.Refresh();
        var cpuAfter = process.TotalProcessorTime;
        var ioAfter = ProcessIo.TryCapture(process.Handle, out var endIo) ? endIo : default;
        var allocatedAfter = GC.GetTotalAllocatedBytes(precise: true);
        var summary = outcome.Summary;
        var scalarCharacters = summary?.MaxScalarChars ?? 0;
        var retainedCharacters = Math.Min(
            scalarCharacters,
            adapter.MaximumRetainedScalarCharacters);
        var result = new ParserWorkerResult(
            "parser-worker-result-v1",
            adapter.CandidateName,
            outcome.Success,
            outcome.FailureCode,
            ToMicroseconds(stopwatch.ElapsedTicks),
            checked((long)(cpuAfter - cpuBefore).TotalMicroseconds),
            workingSetBefore,
            Math.Max(sampler.PeakWorkingSetBytes, workingSetBefore),
            privateBefore,
            Math.Max(sampler.PeakPrivateBytes, privateBefore),
            managedBefore,
            Math.Max(sampler.PeakManagedHeapBytes, managedBefore),
            Math.Max(0L, allocatedAfter - allocatedBefore),
            lohBefore,
            Math.Max(sampler.PeakObservedLohBytes, lohBefore),
            GC.CollectionCount(0) - gc0Before,
            GC.CollectionCount(1) - gc1Before,
            GC.CollectionCount(2) - gc2Before,
            ioAfter.ReadTransferCount >= ioBefore.ReadTransferCount
                ? ioAfter.ReadTransferCount - ioBefore.ReadTransferCount
                : 0UL,
            ioAfter.WriteTransferCount >= ioBefore.WriteTransferCount
                ? ioAfter.WriteTransferCount - ioBefore.WriteTransferCount
                : 0UL,
            checked((long)retainedCharacters * sizeof(char)),
            summary?.EventCount,
            summary?.DocumentCount,
            summary?.MaxDepth,
            summary?.MaxScalarChars,
            summary?.EventSha256);

        var bytes = JsonSerializer.SerializeToUtf8Bytes(result, JsonOptions);
        using var output = new FileStream(
            options.ResultPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None);
        output.Write(bytes);
        output.Flush(flushToDisk: true);
        return 0;
    }

    private static long ToMicroseconds(long stopwatchTicks)
    {
        return checked((long)Math.Round(
            stopwatchTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero));
    }
}
