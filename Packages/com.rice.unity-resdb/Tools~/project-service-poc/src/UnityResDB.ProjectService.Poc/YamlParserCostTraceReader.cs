#if RESDB_YAML_COST_READER
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Diagnostics.Tracing.Etlx;

namespace Rice.UnityResDB.ProjectService;

internal static class YamlParserCostTraceReader
{
    public static int Main(string[] args)
    {
        try
        {
            var existing = YamlParserCostRules.ReaderMode(args);
            if (existing) args = args.Skip(1).ToArray();
            YamlParserCostRules.Require(args.Length == (existing ? 4 : 3), "reader_arguments");
            var trace = args[0]; var output = args[1]; var receipt = args[2];
            using var previous = existing ? JsonDocument.Parse(File.ReadAllBytes(args[3])) : null;
            YamlParserCostRules.Require(!File.Exists(output), "fresh_output_required");
            using var target = JsonDocument.Parse(File.ReadAllBytes(receipt)); var t = target.RootElement;
            var nonce = t.GetProperty("nonce").GetString(); var pid = t.GetProperty("pid").GetInt32();
            var expectedStart = t.GetProperty("measured_start_ticks").GetInt64(); var expectedEnd = t.GetProperty("measured_end_ticks").GetInt64();
            YamlParserCostRules.Caps(new FileInfo(trace).Length, new FileInfo(trace).Length, 0);
            var conversion = output + ".conversion.log"; string etlx = trace;
            if (!existing)
                using (var writer = new StreamWriter(new FileStream(conversion, FileMode.CreateNew, FileAccess.Write)))
                    etlx = TraceLog.CreateFromEventPipeDataFile(trace, output + ".etlx", new TraceLogOptions { ContinueOnError = false, ConversionLog = writer });
            using var log = new TraceLog(etlx);
            var starts = new List<(double Time, long Ticks)>(); var ends = new List<(double Time, long Ticks)>();
            foreach (var e in log.Events)
            {
                if (e.ProviderName != "Rice-ResDB-ProviderCost") continue;
                YamlParserCostRules.Require(e.ProcessID == pid && (string?)e.PayloadByName("nonce") == nonce &&
                    Convert.ToInt32(e.PayloadByName("processId")) == pid, "marker_nonce_pid");
                if ((int)e.ID == 1) starts.Add((e.TimeStampRelativeMSec, Convert.ToInt64(e.PayloadByName("ticks"))));
                if ((int)e.ID == 2) ends.Add((e.TimeStampRelativeMSec, Convert.ToInt64(e.PayloadByName("ticks"))));
            }
            YamlParserCostRules.Window(starts.ToArray(), ends.ToArray(), expectedStart, expectedEnd);
            var samples = new Dictionary<string, long>(); var allocations = new Dictionary<string, long>();
            var stacks = new Dictionary<string, long>(); var allocationStacks = new Dictionary<string, long>();
            var methods = new Dictionary<string, long>(); var types = new Dictionary<string, long>();
            var inclusive = new Dictionary<string, long>();
            var leafSamples = new Dictionary<string, long>(); var callerSamples = new Dictionary<string, long>();
            var leafAllocations = new Dictionary<string, long>(); var callerAllocations = new Dictionary<string, long>();
            var sampleCoverage = new Dictionary<string, long>(); var allocationCoverage = new Dictionary<string, long>();
            var sampleSources = new Dictionary<string, long>(); var allocationSources = new Dictionary<string, long>();
            var recognizedFrameSources = new Dictionary<string, long>(); var leafMethods = new Dictionary<string, long>();
            var allocationLeafMethods = new Dictionary<string, long>();
            long sampleCount = 0, sampleStacks = 0, allocationCount = 0, allocationWithStacks = 0, weight = 0,
                unresolvedFrames = 0, other = 0, gc = 0, namedUnclassifiedFrames = 0, frameCount = 0, truncatedStacks = 0,
                unresolvedSampleLeaves = 0, unresolvedAllocationLeaves = 0;
            foreach (var e in log.Events)
            {
                if (e.ProcessID != pid || e.TimeStampRelativeMSec < starts[0].Time || e.TimeStampRelativeMSec > ends[0].Time) continue;
                var sample = e.ProviderName == "Microsoft-DotNETCore-SampleProfiler" && (int)e.ID == 0;
                var allocation = e.ProviderName == "Microsoft-Windows-DotNETRuntime" && e.EventName.Contains("AllocationTick", StringComparison.Ordinal);
                if (e.ProviderName == "Microsoft-Windows-DotNETRuntime" && e.EventName.StartsWith("GC/", StringComparison.Ordinal)) gc++;
                if (!sample && !allocation) { other++; continue; }
                var frames = new List<YamlParserCostRules.Frame>(); var stack = log.GetCallStackForEvent(e);
                while (stack != null && frames.Count < 256)
                {
                    var method = stack.CodeAddress.FullMethodName;
                    if (string.IsNullOrEmpty(method)) { unresolvedFrames++; method = "<unresolved>"; }
                    frames.Add(new(method, stack.CodeAddress.ModuleFilePath ?? "")); stack = stack.Caller;
                }
                if (stack != null) truncatedStacks++;
                frameCount += frames.Count;
                foreach (var f in frames)
                {
                    var r = YamlParserCostRules.Recognize(f);
                    Add(recognizedFrameSources, r.Source, 1);
                    if (r.Category == "unresolved_other" && f.Method != "<unresolved>") namedUnclassifiedFrames++;
                }
                var attribution = YamlParserCostRules.Attribute(frames); var category = attribution.Category;
                var leaf = frames.Count == 0 ? "<missing-stack>" : frames[0].Module + "!" + frames[0].Method;
                var path = string.Join(" <- ", frames.Take(16).Select(f => Path.GetFileName(f.Module) + "!" + f.Method));
                if (path.Length > 4096) path = path[..4096];
                if (sample)
                {
                    sampleCount++; if (frames.Count > 0) sampleStacks++;
                    Add(samples, category, 1); Add(stacks, path, 1);
                    Add(sampleCoverage, attribution.Coverage, 1); Add(sampleSources, attribution.IdentitySource, 1); Add(leafMethods, leaf, 1);
                    if (frames.Count > 0 && YamlParserCostRules.FrameCategory(frames[0]) == "unresolved_other") unresolvedSampleLeaves++;
                    if (attribution.Coverage == "recognized_leaf_operation") Add(leafSamples, category, 1);
                    if (attribution.Coverage == "caller_context_only") Add(callerSamples, category, 1);
                    foreach (var c in frames.Select(YamlParserCostRules.FrameCategory).Where(c => c != "unresolved_other").Distinct()) Add(inclusive, c, 1);
                }
                else
                {
                    allocationCount++; if (frames.Count > 0) allocationWithStacks++;
                    var index = e.PayloadIndex("AllocationAmount64"); if (index < 0) index = e.PayloadIndex("AllocationAmount");
                    YamlParserCostRules.Require(index >= 0, "allocation_weight_missing");
                    var amount = Convert.ToInt64(e.PayloadValue(index)); weight += amount;
                    Add(allocations, category, amount); Add(allocationStacks, path, amount);
                    Add(allocationCoverage, attribution.Coverage, amount); Add(allocationSources, attribution.IdentitySource, amount); Add(allocationLeafMethods, leaf, amount);
                    if (frames.Count > 0 && YamlParserCostRules.FrameCategory(frames[0]) == "unresolved_other") unresolvedAllocationLeaves++;
                    if (attribution.Coverage == "recognized_leaf_operation") Add(leafAllocations, category, amount);
                    if (attribution.Coverage == "caller_context_only") Add(callerAllocations, category, amount);
                    var type = e.PayloadIndex("TypeName"); Add(types, type < 0 ? "<unavailable>" : e.PayloadString(type), amount);
                }
                foreach (var f in frames.Where(f => YamlParserCostRules.FrameCategory(f) != "unresolved_other"))
                    Add(methods, f.Module + "!" + f.Method, 1);
            }
            var useful = sampleCount > 0 && sampleStacks > 0 && allocationCount > 0 && allocationWithStacks > 0;
            YamlParserCostRules.Require(samples.Values.Sum() == sampleCount && sampleCoverage.Values.Sum() == sampleCount && sampleSources.Values.Sum() == sampleCount &&
                allocations.Values.Sum() == weight && allocationCoverage.Values.Sum() == weight && allocationSources.Values.Sum() == weight && recognizedFrameSources.Values.Sum() == frameCount, "partition_denominator_drift");
            var result = new { schema = existing ? "task155-retained-etlx-analysis-v1" : "task154-trace-analysis-v1", useful, nonce, pid,
                process_start_utc_ticks = t.GetProperty("process_start_utc_ticks").GetInt64(),
                measured_start_ticks = expectedStart, measured_end_ticks = expectedEnd,
                measured_start_ms = starts[0].Time, measured_end_ms = ends[0].Time,
                start_marker_count = starts.Count, end_marker_count = ends.Count,
                trace_sha256 = existing ? previous!.RootElement.GetProperty("trace_sha256").GetString() : Hash(trace),
                trace_bytes = existing ? previous!.RootElement.GetProperty("trace_bytes").GetInt64() : new FileInfo(trace).Length,
                receipt_sha256 = Hash(receipt), traceevent_sha256 = Hash(typeof(TraceLog).Assembly.Location),
                events_lost_available = true, whole_trace_events_lost = log.EventsLost,
                managed_residency_samples = sampleCount, samples_with_stacks = sampleStacks, missing_stack_samples = sampleCount - sampleStacks,
                unresolved_frame_occurrences = unresolvedFrames, allocation_tick_events = allocationCount,
                allocation_events_with_stacks = allocationWithStacks, estimated_allocation_weight_bytes = weight, gc_events = gc, other_window_events = other,
                exclusive_sample_categories = samples, exclusive_allocation_weight_categories = allocations,
                inclusive_sample_categories_do_not_sum = inclusive,
                recognized_leaf_sample_categories = leafSamples, caller_context_only_sample_categories = callerSamples,
                recognized_leaf_allocation_weight_categories = leafAllocations, caller_context_only_allocation_weight_categories = callerAllocations,
                sample_coverage_partition = sampleCoverage, allocation_weight_coverage_partition = allocationCoverage,
                sample_recognition_source_partition = sampleSources, allocation_weight_recognition_source_partition = allocationSources,
                frame_recognition_source_partition = recognizedFrameSources, total_frame_occurrences = frameCount,
                named_unclassified_frame_occurrences = namedUnclassifiedFrames, stack_depth_cap_occurrences = truncatedStacks,
                unresolved_sample_leaf_count = unresolvedSampleLeaves, unresolved_allocation_leaf_event_count = unresolvedAllocationLeaves,
                top_residency_leaf_methods = Top(leafMethods), top_allocation_leaf_methods = Top(allocationLeafMethods),
                top_residency_stacks = Top(stacks), top_allocation_stacks = Top(allocationStacks), top_allocation_types = Top(types),
                recognized_method_identities = methods.OrderByDescending(p => p.Value).Take(150).Select(p => new { identity = p.Key, occurrences = p.Value }).ToArray(),
                input_mode = existing ? "read_existing_etlx_no_conversion" : "convert_eventpipe",
                etlx_sha256 = Hash(etlx), previous_analysis_sha256 = existing ? Hash(args[3]) : null,
                raw_trace_identity_source = existing ? "frozen_previous_analysis_not_reopened" : "hashed_input",
                classification = "Exact qualified types with matching module or explicit ManagedModule/unavailable-module fallback, retaining identity source. Nearest recognized leaf-to-root context is mutually exclusive; recognized leaf operations and caller-context-only coverage are separate. Caller context is NOT phase self CPU. Inclusive categories overlap and do not sum.",
                limitations = "Thread residency shares are NOT CPU-time percentages. Allocation tick weights estimate bytes, not exact method allocations. Scalar counts do not prove Scalar allocation cost. Whole-trace event loss cannot be assigned to this window. No symbol download. No nested elapsed subtraction or policy-cost inference from A/B time." };
            var bytes = JsonSerializer.SerializeToUtf8Bytes(result, new JsonSerializerOptions { WriteIndented = true });
            if (existing)
            {
                using var current = JsonDocument.Parse(bytes);
                YamlParserCostRules.SameInvariants(previous!.RootElement, current.RootElement);
            }
            YamlParserCostRules.Caps(new FileInfo(trace).Length, new FileInfo(trace).Length, bytes.Length + (existing ? 0 : new FileInfo(etlx).Length + new FileInfo(conversion).Length));
            using (var sink = new FileStream(output, FileMode.CreateNew, FileAccess.Write)) sink.Write(bytes);
            return useful ? 0 : 2;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
    private static string Hash(string path) { using var s = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant(); }
    private static void Add(Dictionary<string, long> d, string key, long n) => d[key] = d.GetValueOrDefault(key) + n;
    private static object[] Top(Dictionary<string, long> d) => d.OrderByDescending(p => p.Value).ThenBy(p => p.Key, StringComparer.Ordinal).Take(25).Select(p => (object)new { name = p.Key, weight = p.Value }).ToArray();
}
#endif
