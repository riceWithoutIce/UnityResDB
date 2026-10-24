#if RESDB_PROVIDER_VALIDATION_HARNESS || RESDB_YAML_COST_READER
using System.Text.Json;

namespace Rice.UnityResDB.ProjectService;

// Shared by the guarded Harness controls and isolated decoder. Frames are leaf first.
internal static class YamlParserCostRules
{
    internal sealed record Frame(string Method, string Module);
    internal sealed record Recognition(string Category, string Source);
    internal sealed record Attribution(string Category, string Coverage, string IdentitySource, int FrameIndex);
    // An exact declaring type boundary, including nested and CLR generic spellings.
    private static bool Type(string method, string type) => method.StartsWith(type + ".", StringComparison.Ordinal) ||
        method.StartsWith(type + "+", StringComparison.Ordinal) || method.StartsWith(type + "`", StringComparison.Ordinal);
    internal static Recognition Recognize(Frame f)
    {
        var m = f.Method;
        var source = string.IsNullOrEmpty(f.Module) ? "unavailable_module_qualified_type" :
            f.Module == "ManagedModule" ? "placeholder_module_qualified_type" : "module_and_qualified_type";
        bool In(string assembly) => source != "module_and_qualified_type" ||
            string.Equals(Path.GetFileNameWithoutExtension(f.Module), assembly, StringComparison.OrdinalIgnoreCase);
        Recognition Known(string category) => new(category, source);
        bool Any(params string[] types) => types.Any(t => Type(m, t));
        if (In("YamlDotNet"))
        {
            if (Any("YamlDotNet.Core.Scanner", "YamlDotNet.Core.LookAheadBuffer", "YamlDotNet.Core.CharacterAnalyzer") ||
                new[] { "Scalar", "Value", "Key", "FlowEntry", "FlowMappingStart", "FlowMappingEnd", "FlowSequenceStart", "FlowSequenceEnd",
                    "BlockEntry", "BlockEnd", "BlockMappingStart", "BlockSequenceStart", "StreamStart", "StreamEnd", "DocumentStart", "DocumentEnd", "Anchor", "AnchorAlias", "Tag", "Comment" }
                    .Any(t => Type(m, "YamlDotNet.Core.Tokens." + t))) return Known("yaml_scan_token_scalar_text");
            if (Type(m, "YamlDotNet.Core.Parser") || new[] { "Scalar", "MappingStart", "MappingEnd", "SequenceStart", "SequenceEnd", "StreamStart", "StreamEnd", "DocumentStart", "DocumentEnd", "AnchorAlias", "Comment", "ParsingEvent", "NodeEvent" }
                    .Any(t => Type(m, "YamlDotNet.Core.Events." + t))) return Known("yaml_parser_event_scalar_construction");
        }
        if (In("UnityResDB.UnityYamlProvider.Poc"))
        {
            const string p = "Rice.UnityResDB.UnityYamlProvider.";
            if (Type(m, p + "UnityYamlAnimationSemantics")) return Known("animation_context_shape");
            if (Any(p + "UnityYamlValidationState", p + "UnityYamlMaterialSemantics")) return Known("unity_structure_duplicate_validation");
            if (Type(m, p + "UnityEnvelopeTextReader")) return Known("source_decode_envelope");
            if (Any(p + "UnityYamlReferenceProjection", p + "UnityYamlReferenceEventConsumer", p + "ReferenceNormalization",
                p + "FactBatch", p + "FactBatcher", p + "FactBatchLimits", p + "ProviderFact", p + "ProviderFactByteCounter", p + "ProviderAttemptLifecycleValidator")) return Known("reference_projection_consumer_fact");
        }
        if (In("System.Private.CoreLib") && Any("System.IO.StreamReader", "System.IO.Strategies.OSFileStreamStrategy", "System.IO.Strategies.BufferedFileStreamStrategy",
            "System.IO.Strategies.FileStreamStrategy", "System.Text.UTF8Encoding", "System.Text.UTF8EncodingSealed", "System.Text.UTF8Encoding+UTF8Decoder")) return Known("source_decode_envelope");
        if (In("UnityResDB.ProjectService.Poc") &&
            (Type(m, "Rice.UnityResDB.ProjectService.AnimationSampleDiagnostic+Digest") ||
             System.Text.RegularExpressions.Regex.IsMatch(m, @"^Rice\.UnityResDB\.ProjectService\.AnimationSampleDiagnostic\+<>c__DisplayClass[0-9]+_[0-9]+\."))) return Known("diagnostic_receiver_digest");
        // Explicit waits/GC are executing operations; generic framework frames do not swallow inner contexts.
        if (In("System.Private.CoreLib") && (Any("System.GC", "System.Threading.Monitor", "System.Threading.WaitHandle") ||
            m.StartsWith("System.Threading.Thread.Sleep(", StringComparison.Ordinal))) return Known("runtime_gc_wait");
        return new("unresolved_other", "unresolved");
    }
    internal static string FrameCategory(Frame f) => Recognize(f).Category;
    internal static Attribution Attribute(IReadOnlyList<Frame> leafFirst)
    {
        for (var n = 0; n < leafFirst.Count; n++)
        {
            var r = Recognize(leafFirst[n]);
            if (r.Category != "unresolved_other") return new(r.Category, n == 0 ? "recognized_leaf_operation" : "caller_context_only", r.Source, n);
        }
        return new("unresolved_other", leafFirst.Count == 0 ? "missing_stack" : "unresolved_stack", "unresolved", -1);
    }
    internal static string Category(IEnumerable<Frame> leafFirst)
    {
        foreach (var f in leafFirst) { var c = FrameCategory(f); if (c != "unresolved_other") return c; }
        return "unresolved_other";
    }
    internal static readonly string[] InvariantFields = { "nonce", "pid", "process_start_utc_ticks", "measured_start_ticks", "measured_end_ticks", "measured_start_ms", "measured_end_ms",
        "start_marker_count", "end_marker_count", "trace_sha256", "trace_bytes", "receipt_sha256", "traceevent_sha256", "events_lost_available", "whole_trace_events_lost",
        "managed_residency_samples", "samples_with_stacks", "missing_stack_samples", "unresolved_frame_occurrences", "allocation_tick_events", "allocation_events_with_stacks",
        "estimated_allocation_weight_bytes", "gc_events", "other_window_events", "top_allocation_types" };
    internal static void SameInvariants(JsonElement previous, JsonElement current)
    {
        foreach (var key in InvariantFields) Require(JsonElement.DeepEquals(previous.GetProperty(key), current.GetProperty(key)), "retained_invariant_drift:" + key);
    }
    internal static bool ReaderMode(string[] args)
    {
        var existing = args.Length > 0 && args[0] == "--existing-etlx";
        Require(args.Length == (existing ? 5 : 3), "reader_arguments");
        if (existing) Require(Path.GetExtension(args[1]) == ".etlx" && args[1] != args[2] && args[3] != args[2] && args[4] != args[2], "existing_etlx_admission");
        return existing;
    }
    internal static void Window((double Time, long Ticks)[] starts, (double Time, long Ticks)[] ends, long start, long end)
    {
        Require(starts.Length == 1 && ends.Length == 1 && ends[0].Time > starts[0].Time &&
            starts[0].Ticks == start && ends[0].Ticks == end && end > start, "window_endpoint_identity");
    }
    internal static void Caps(long bytes, long total, long output) => Require(bytes >= 0 && bytes <= 67108864 &&
        total >= bytes && total <= 402653184 && output >= 0 && output <= 134217728, "trace_or_output_cap");
    internal static void Require(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
}
#endif
