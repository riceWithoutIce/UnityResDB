#if RESDB_COST_TRACE_READER
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Diagnostics.Tracing.Etlx;

namespace Rice.UnityResDB.ProjectService;

// Compiled only by the ignored validation helper. Never referenced by production or Harness graphs.
internal static class ProviderCostTraceReader
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    public static int Main(string[] args)
    {
        try
        {
            if (args[0] == "capability-target")
            {
                var nonce = args[1];
                var start = Stopwatch.GetTimestamp();
                ProviderCostMeasurementEvents.Log.MeasuredStart(nonce, Environment.ProcessId, start);
                long checksum = 0;
                for (var index = 0; index < 400000; index++)
                {
                    var data = new byte[4096]; data[0] = (byte)index;
                    checksum += SHA256.HashData(data)[0];
                }
                var end = Stopwatch.GetTimestamp();
                ProviderCostMeasurementEvents.Log.MeasuredEnd(nonce, Environment.ProcessId, end);
                using var process = Process.GetCurrentProcess();
                File.WriteAllText(args[2], JsonSerializer.Serialize(new { nonce, process_id = Environment.ProcessId,
                    process_start_utc_ticks = process.StartTime.ToUniversalTime().Ticks, start, end, checksum }, Json));
                return 0;
            }
            if (args[0] != "analyze" || args.Length is not (6 or 7)) throw new InvalidOperationException("reader_arguments");
            var trace = args[1]; var output = args[2]; var expectedNonce = args[3]; var expectedPid = int.Parse(args[4]);
            var expectedTicks = long.Parse(args[5]);
            if (new FileInfo(trace).Length > 67108864) throw new InvalidOperationException("trace_size_cap");
            var prefix = trace;
            if (args.Length == 7)
            {
                var root = Path.GetFullPath(args[6]);
                var parent = Path.GetDirectoryName(Path.GetFullPath(trace))!;
                if (!root.StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || Directory.Exists(root))
                    throw new InvalidOperationException("reader_output_root_ownership");
                for (var ancestor = parent; ancestor != null; ancestor = Path.GetDirectoryName(ancestor))
                    if ((File.GetAttributes(ancestor) & FileAttributes.ReparsePoint) != 0) throw new InvalidOperationException("reader_output_reparse");
                Directory.CreateDirectory(root); prefix = Path.Combine(root, Path.GetFileName(trace));
            }
            var conversion = prefix + ".conversion.log";
            string etlx;
            using (var conversionLog = new StreamWriter(new FileStream(conversion, FileMode.CreateNew, FileAccess.Write)))
                etlx = TraceLog.CreateFromEventPipeDataFile(trace, prefix + ".etlx",
                    new TraceLogOptions { ContinueOnError = false, ConversionLog = conversionLog });
            using var log = new TraceLog(etlx);
            var starts = new List<(double Time, long Ticks)>(); var ends = new List<(double Time, long Ticks)>();
            foreach (var data in log.Events)
            {
                if (data.ProcessID != expectedPid || data.ProviderName != "Rice-ResDB-ProviderCost") continue;
                if ((string?)data.PayloadByName("nonce") != expectedNonce ||
                    Convert.ToInt32(data.PayloadByName("processId")) != expectedPid) throw new InvalidOperationException("marker_identity");
                var ticks = Convert.ToInt64(data.PayloadByName("ticks"));
                if ((int)data.ID == 1) starts.Add((data.TimeStampRelativeMSec, ticks));
                if ((int)data.ID == 2) ends.Add((data.TimeStampRelativeMSec, ticks));
            }
            if (starts.Count != 1 || ends.Count != 1 || ends[0].Time <= starts[0].Time || starts[0].Ticks != expectedTicks)
                throw new InvalidOperationException("measured_window_markers_missing_or_mismatched");
            var categories = new Dictionary<string, long>(); var allocationCategories = new Dictionary<string, long>();
            var stacks = new Dictionary<string, long>(); var methods = new Dictionary<string, long>();
            var types = new Dictionary<string, long>();
            long samples = 0, stackSamples = 0, allocationEvents = 0, allocationStackEvents = 0, allocationWeight = 0,
                unknownEvents = 0, missingMethods = 0, gcEvents = 0;
            foreach (var data in log.Events)
            {
                if (data.ProcessID != expectedPid || data.TimeStampRelativeMSec < starts[0].Time || data.TimeStampRelativeMSec > ends[0].Time) continue;
                // This pinned TraceEvent metadata names event 0 "Thread/Sample".
                var isSample = data.ProviderName == "Microsoft-DotNETCore-SampleProfiler" && (int)data.ID == 0;
                var isAllocation = data.ProviderName == "Microsoft-Windows-DotNETRuntime" && data.EventName.Contains("AllocationTick", StringComparison.Ordinal);
                if (data.ProviderName == "Microsoft-Windows-DotNETRuntime" && data.EventName.StartsWith("GC/", StringComparison.Ordinal)) gcEvents++;
                if (!isSample && !isAllocation) { unknownEvents++; continue; }
                var frames = new List<string>(32); var stack = log.GetCallStackForEvent(data); var depth = 0;
                while (stack != null && depth++ < 256)
                {
                    var method = stack.CodeAddress.FullMethodName;
                    if (string.IsNullOrEmpty(method)) { method = "<unresolved>"; missingMethods++; }
                    frames.Add(method); stack = stack.Caller;
                }
                var category = Category(frames);
                if (isSample)
                {
                    samples++; if (frames.Count > 0) stackSamples++;
                    Add(categories, category, 1);
                    Add(stacks, string.Join(" <- ", frames.Take(12)).Truncate(2048), 1);
                    Add(methods, frames.FirstOrDefault() ?? "<missing-stack>", 1);
                }
                else
                {
                    allocationEvents++; if (frames.Count > 0) allocationStackEvents++;
                    var amountIndex = data.PayloadIndex("AllocationAmount64");
                    if (amountIndex < 0) amountIndex = data.PayloadIndex("AllocationAmount");
                    if (amountIndex < 0) throw new InvalidOperationException("allocation_weight_unavailable");
                    var amount = Convert.ToInt64(data.PayloadValue(amountIndex)); allocationWeight += amount;
                    Add(allocationCategories, category, amount);
                    var typeIndex = data.PayloadIndex("TypeName");
                    Add(types, typeIndex < 0 ? "<type-unavailable>" : data.PayloadString(typeIndex), amount);
                }
            }
            var useful = samples > 0 && stackSamples > 0 && allocationEvents > 0 && allocationStackEvents > 0;
            var result = new { schema = "provider-cost-trace-analysis-v1", useful, nonce = expectedNonce, process_id = expectedPid,
                trace_sha256 = Hash(trace), trace_bytes = new FileInfo(trace).Length,
                measured_start_ms = starts[0].Time, measured_end_ms = ends[0].Time,
                measured_start_ticks = starts[0].Ticks, measured_end_ticks = ends[0].Ticks,
                events_lost_available = true, events_lost = log.EventsLost,
                managed_stack_samples = samples, samples_with_stacks = stackSamples,
                missing_stack_samples = samples - stackSamples, unresolved_frame_count = missingMethods,
                allocation_events = allocationEvents, allocation_events_with_stacks = allocationStackEvents,
                allocation_sample_weight_bytes = allocationWeight, gc_events = gcEvents, other_window_events = unknownEvents,
                exclusive_sample_categories = categories, exclusive_allocation_weight_categories = allocationCategories,
                top_stacks = Top(stacks), top_leaf_methods = Top(methods), top_allocation_types = Top(types),
                classification = "Exclusive categories. Receiver callback/digest frames first; otherwise first recognized read/decode, syntax, reference/fact frame from leaf toward root; runtime/wait only when no recognized production/receiver frame. All other events retained as unknown. No inclusive totals added together.",
                limitation = "Managed thread residency samples include waiting/non-running threads: NOT CPU percentages. Allocation tick weights are sampled estimates, NOT per-method exact allocations. No symbols downloaded; unresolved frames retained. Native/OS scheduling causality unproved.",
                traceevent_assembly_sha256 = Hash(typeof(TraceLog).Assembly.Location),
                conversion_log_sha256 = Hash(conversion) };
            File.WriteAllText(output, JsonSerializer.Serialize(result, Json));
            return useful ? 0 : 2;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
    private static string Category(List<string> frames)
    {
        if (frames.Any(f => f.Contains("<ParseIsolated>b__", StringComparison.Ordinal) ||
            f.Contains("ProviderScalingDiagnosticContractTests+Digest", StringComparison.Ordinal) ||
            f.Contains("ProviderScalingDiagnosticContractTests.FromProvider", StringComparison.Ordinal))) return "validation_receiver";
        foreach (var frame in frames)
        {
            if (new[] { "LockedSource", "StableFileReader", "UnityEnvelopeTextReader", "StreamReader", "UTF8" }.Any(frame.Contains)) return "production_read_decode_envelope";
            if (frame.Contains("YamlDotNet", StringComparison.Ordinal)) return "production_syntax_parser";
            if (new[] { "ReferenceEventConsumer", "FactBatch", "NormalizedReference", "ProviderBatch" }.Any(frame.Contains)) return "production_reference_fact_batching";
        }
        if (frames.Any(f => new[] { "Wait", "Monitor", "ThreadPool", "GC.", "Thread.Sleep" }.Any(f.Contains))) return "runtime_wait_or_gc";
        return "unknown";
    }
    private static void Add(Dictionary<string, long> values, string key, long amount) => values[key] = values.GetValueOrDefault(key) + amount;
    private static object[] Top(Dictionary<string, long> values) => values.OrderByDescending(p => p.Value).ThenBy(p => p.Key, StringComparer.Ordinal)
        .Take(20).Select(p => (object)new { name = p.Key, weight = p.Value }).ToArray();
    private static string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(); }
    private static string Truncate(this string value, int length) => value.Length <= length ? value : value[..length];
}
#endif
