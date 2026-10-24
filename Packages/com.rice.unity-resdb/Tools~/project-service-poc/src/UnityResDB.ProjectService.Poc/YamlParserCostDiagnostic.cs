#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using D = Rice.UnityResDB.ProjectService.AnimationSampleDiagnostic;
using R = Rice.UnityResDB.ProjectService.YamlParserCostRules;

namespace Rice.UnityResDB.ProjectService;

internal static class YamlParserCostDiagnostic
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private static string Env(string key) => Environment.GetEnvironmentVariable(key) ?? throw new InvalidOperationException("missing:" + key);
    private static long Remaining() => long.Parse(Env("RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS")) - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    private static void Admit() => R.Require(Remaining() > 10000, "deadline_before_admission");
    private static string Hash(string path) { using var s = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant(); }
    private static void Save(string path, object value) { var data = JsonSerializer.SerializeToUtf8Bytes(value, Json); R.Require(data.Length <= 2097152, "receipt_output_cap"); var temporary = path + ".tmp"; using (var s = new FileStream(temporary, FileMode.CreateNew)) s.Write(data); File.Move(temporary, path); }
    private static object Provenance() => new { repository_identity = Env("PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY"), source_snapshot_sha256 = Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"), harness_build_sha256 = Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"), production_build_sha256 = Env("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256") };
    internal static T Checked<T>(Func<T> invoke, Func<T, bool> compare) { var result = invoke(); R.Require(compare(result), "immediate_semantic_difference"); return result; }
    internal sealed record Input(int ordinal, string logical_path, string copy_path, long asset_bytes, string asset_sha256, long meta_bytes, string meta_sha256, string guid);
    internal sealed record Row(int ordinal, int sample, string role, string profile, bool full, D.Pass pass);

    // One builder feeds both the primary regression and the actual capability target.
    internal static string CapabilityFixture()
    {
        var payload = new StringBuilder("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!74 &74\nAnimationClip:\n  m_RotationCurves:\n  - curve:\n      m_Curve:\n");
        for (var n = 0; n < 12000; n++) payload.Append("      - time: 0\n        value: {x: 1, y: 2, z: 3, w: 1}\n        inSlope: {x: 0, y: 0, z: 0, w: 0}\n");
        return payload.ToString();
    }
    private static void SaveChildFailure(string output, string nonce, Exception error, long start, long end, D.Pass? pass) =>
        Save(output + ".failure.json", new { nonce, original_error = error.ToString(), measured_start_ticks = start, measured_end_ticks = end,
            provider_result_recorded = pass != null, provider_failure_code = pass?.FailureCode, provider_failure_message = pass?.FailureMessage });

    public static int Generated(ProjectServicePaths paths)
    {
        var names = new List<string>();
        void Check(string name, Action action) { Console.WriteLine("YAML_COST|" + name + "|starting"); action(); names.Add(name); Console.WriteLine("YAML_COST|" + name + "|passed"); }
        void Reject(Action action) { var rejected = false; try { action(); } catch (InvalidOperationException) { rejected = true; } R.Require(rejected, "negative_control_not_rejected"); }
        Check("positive_reference_full_conformance", () => { var a = D.Generated(D.Fixture, false, true); Checked(() => D.Generated(D.Fixture, true, true), b => D.Equivalent(a, b, true) && b.Facts == 2); });
        Check("immediate_mismatch_later_passes_not_run", () =>
        {
            var a = D.Generated(D.Fixture, false, false); var called = 0;
            Reject(() => { foreach (var mode in new[] { true, true, false }) Checked(() => { called++; return D.Generated(D.Fixture.Replace("fedcba9876543210fedcba9876543210", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"), mode, false); }, b => D.Equivalent(a, b, false)); });
            R.Require(called == 1, "later_pass_admitted_after_mismatch");
            Save(Path.Combine(paths.RunRoot, "mismatch-preserved.json"), new { first = "immediate_semantic_difference", calls = called, later = "NOT_RUN" });
        });
        Check("nearest_leaf_exclusivity_and_unknown", () =>
        {
            var scanner = new R.Frame("YamlDotNet.Core.Scanner.ScanPlainScalar()", "YamlDotNet.dll");
            var receiver = new R.Frame("Rice.UnityResDB.ProjectService.AnimationSampleDiagnostic+Digest.Add()", "UnityResDB.ProjectService.Poc.dll");
            var validation = new R.Frame("Rice.UnityResDB.UnityYamlProvider.UnityYamlValidationState.Accept()", "UnityResDB.UnityYamlProvider.Poc.dll");
            var policy = new R.Frame("Rice.UnityResDB.UnityYamlProvider.UnityYamlAnimationSemantics.Scalar()", "UnityResDB.UnityYamlProvider.Poc.dll");
            R.Require(R.Category(new[] { scanner, validation, receiver }) == "yaml_scan_token_scalar_text" &&
                R.Category(new[] { policy, validation }) == "animation_context_shape" && R.Category(new[] { validation, policy }) == "unity_structure_duplicate_validation" &&
                R.Category(new[] { receiver, scanner }) == "diagnostic_receiver_digest" && R.Category(new[] { scanner with { Module = "Wrong.dll" } }) == "unresolved_other" &&
                R.Category(Array.Empty<R.Frame>()) == "unresolved_other", "exclusive_classification");
        });
        Check("window_exact_endpoints_no_substitution", () => { R.Window(new[] { (1.0, 10L) }, new[] { (2.0, 20L) }, 10, 20); Reject(() => R.Window(new[] { (1.0, 10L) }, Array.Empty<(double, long)>(), 10, 20)); Reject(() => R.Window(new[] { (1.0, 10L) }, new[] { (2.0, 21L) }, 10, 20)); });
        Check("rejected_process_identity_no_cleanup_authority", () =>
        {
            var candidate = new FakeProcess(); Reject(() => ProviderCostAttributionContractTests.ProcessOwnership.Adopt(candidate, 2, _ => 1));
            R.Require(candidate.Disposals == 1, "rejected_candidate_not_disposed");
            FakeProcess? accepted = null; var authority = 0;
            ProviderCostAttributionContractTests.ProcessOwnership.CleanupTarget(accepted, _ => { authority++; return false; }, _ => { authority++; return false; }, _ => authority++, () => authority++);
            R.Require(authority == 0, "rejected_candidate_authority");
        });
        Check("trace_output_caps", () => { R.Caps(67108864, 402653184, 134217728); Reject(() => R.Caps(67108865, 67108865, 0)); Reject(() => R.Caps(1, 402653185, 0)); Reject(() => R.Caps(1, 1, 134217729)); });
        Check("cooperative_cancellation_and_no_publication", () => { using var cancel = new CancellationTokenSource(); cancel.Cancel(); var p = D.Generated(D.Fixture, true, false, cancel.Token); R.Require(!p.Success && !p.CanCommit && p.FailureCode == "cancelled", "cancel_drift"); });
        Check("candidate_rejection_terminal", () => { var p = D.Generated(D.Fixture.Replace("time: 0", "unknown: 0"), true, false); R.Require(!p.Success && !p.CanCommit && p.FailureCode == "animation_candidate_shape", "candidate_rejection"); });
        Check("deadline_stops_admission", () => { var old = Env("RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS"); try { Environment.SetEnvironmentVariable("RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS", "1"); Reject(Admit); } finally { Environment.SetEnvironmentVariable("RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS", old); } });
        Check("equal_counters_and_semantics", () => { var a = D.Generated(D.Fixture, false, false); Checked(() => D.Generated(D.Fixture, true, false), b => D.Equivalent(a, b, false) && b.Counters!.SuppressedEventCount > 0 && a.Summary == null && b.Summary == null); });
        Check("shared_capability_builder_acceptance", () => { var p = D.Generated(CapabilityFixture(), false, false); R.Require(p.Success && p.CanCommit && p.Counters!.ScalarCount > 100000, "shared_capability_fixture_rejected"); });
        Check("original_provider_failure_fields_persisted", () =>
        {
            var p = D.Generated(D.Fixture.Replace("%TAG !u! tag:unity3d.com,2011:\n", ""), false, false);
            R.Require(!p.Success && !p.CanCommit && p.FailureCode != null && p.FailureMessage != null, "negative_fixture_not_failed");
            var output = Path.Combine(paths.RunRoot, "original-provider-fields");
            SaveChildFailure(output, "generated-negative", new InvalidOperationException("capability_provider_failed"), 1, 2, p);
            using var saved = JsonDocument.Parse(File.ReadAllBytes(output + ".failure.json")); var r = saved.RootElement;
            R.Require(r.GetProperty("provider_result_recorded").GetBoolean() && r.GetProperty("provider_failure_code").GetString() == p.FailureCode &&
                r.GetProperty("provider_failure_message").GetString() == p.FailureMessage, "original_provider_fields_lost");
        });
        Check("retained_identity_module_strength_and_wrong_module", () =>
        {
            var f = new R.Frame("YamlDotNet.Core.Scanner.ScanPlainScalar()", "YamlDotNet.dll");
            R.Require(R.Recognize(f).Source == "module_and_qualified_type" && R.Recognize(f with { Module = "ManagedModule" }).Source == "placeholder_module_qualified_type" &&
                R.Recognize(f with { Module = "" }).Source == "unavailable_module_qualified_type" &&
                R.FrameCategory(f with { Module = "Wrong.dll" }) == "unresolved_other" && R.FrameCategory(f with { Module = "ManagedModule.dll" }) == "unresolved_other", "module_strength_guard");
        });
        Check("qualified_boundary_nested_generic_and_negative_controls", () =>
        {
            foreach (var module in new[] { "ManagedModule", "" })
            {
                R.Require(R.FrameCategory(new("YamlDotNet.Core.CharacterAnalyzer`1[System.__Canon].Check(char)", module)) == "yaml_scan_token_scalar_text" &&
                    R.FrameCategory(new("Rice.UnityResDB.UnityYamlProvider.UnityYamlValidationState+MappingFrame..ctor()", module)) == "unity_structure_duplicate_validation" &&
                    R.FrameCategory(new("Rice.UnityResDB.ProjectService.AnimationSampleDiagnostic+Digest.Add()", module)) == "diagnostic_receiver_digest" &&
                    R.FrameCategory(new("Rice.UnityResDB.ProjectService.AnimationSampleDiagnostic+<>c__DisplayClass7_0.<RunProvider>b__0()", module)) == "diagnostic_receiver_digest" &&
                    R.FrameCategory(new("YamlDotNet.Core.Events.Scalar..ctor()", module)) == "yaml_parser_event_scalar_construction", "retained_spelling");
                foreach (var method in new[] { "Other.YamlDotNet.Core.Scanner.Scan()", "YamlDotNet.Core.ScannerExtra.Scan()", "YamlDotNet.Core.CharacterAnalyzerExtra.Check()",
                    "Rice.UnityResDB.UnityYamlProviderExtra.UnityYamlValidationState.Accept()", "Rice.UnityResDB.UnityYamlProvider.UnityYamlValidationStateExtra.Accept()",
                    "Rice.UnityResDB.ProjectService.AnimationSampleDiagnosticExtra+Digest.Add()", "YamlDotNet.Core.Events.ScalarExtra..ctor()", "ScanPlainScalar()", "<unresolved>", "" })
                    R.Require(R.FrameCategory(new(method, module)) == "unresolved_other", "qualified_boundary_rejected:" + method);
            }
        });
        Check("leaf_operation_separate_from_caller_context", () =>
        {
            var scan = new R.Frame("YamlDotNet.Core.Scanner.ScanPlainScalar()", "ManagedModule");
            var system = new R.Frame("System.Buffer.MemmoveInternal()", "ManagedModule");
            var leaf = R.Attribute(new[] { scan, system }); var caller = R.Attribute(new[] { system, scan });
            R.Require(leaf.Coverage == "recognized_leaf_operation" && leaf.FrameIndex == 0 && caller.Coverage == "caller_context_only" && caller.FrameIndex == 1 &&
                caller.Category == leaf.Category && R.Attribute(new[] { system }).Coverage == "unresolved_stack" && R.Attribute(Array.Empty<R.Frame>()).Coverage == "missing_stack", "leaf_context_partition");
        });
        Check("retained_counter_invariants_reject_drift", () =>
        {
            var original = R.InvariantFields.ToDictionary(k => k, _ => 1);
            using var a = JsonDocument.Parse(JsonSerializer.Serialize(original));
            using var same = JsonDocument.Parse(JsonSerializer.Serialize(original, Json)); R.SameInvariants(a.RootElement, same.RootElement);
            foreach (var key in R.InvariantFields)
            {
                var changed = new Dictionary<string, int>(original); changed[key] = 2;
                using var b = JsonDocument.Parse(JsonSerializer.Serialize(changed)); Reject(() => R.SameInvariants(a.RootElement, b.RootElement));
            }
        });
        Check("existing_etlx_explicit_mode_no_conversion_admission", () =>
        {
            R.Require(R.ReaderMode(new[] { "--existing-etlx", "retained.etlx", "fresh.json", "target.json", "old.json" }) &&
                !R.ReaderMode(new[] { "original.nettrace", "fresh.json", "target.json" }), "reader_mode");
            Reject(() => R.ReaderMode(new[] { "--existing-etlx", "raw.nettrace", "fresh.json", "target.json", "old.json" }));
            Reject(() => R.ReaderMode(new[] { "--existing-etlx", "retained.etlx", "retained.etlx", "target.json", "old.json" }));
            Reject(() => R.ReaderMode(new[] { "--existing-etlx", "retained.etlx", "fresh.json" }));
        });
        Save(Path.Combine(paths.RunRoot, "yaml-parser-cost-generated.json"), new { schema = "task155-generated-v1", provenance = Provenance(), expected_count = 17, completed_names = names, complete = true });
        return 0;
    }
    private sealed class FakeProcess : IDisposable { internal int Disposals; public void Dispose() => Disposals++; }
    private static void NoReparse(string path) { for (var p = Path.GetFullPath(path); p != null; p = Path.GetDirectoryName(p)) R.Require((File.GetAttributes(p) & FileAttributes.ReparsePoint) == 0, "reparse:" + p); }
    private static void Verify(Input input, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var expected = Path.GetFullPath(Path.Combine(Env("RESDB_YAML_COST_REPOSITORY"), ".codex-artifacts/task153-animation-sample-diagnostic/real-attempt-01/sample-" + input.ordinal + ".anim"));
        R.Require(string.Equals(Path.GetFullPath(input.copy_path), expected, StringComparison.OrdinalIgnoreCase), "exact_sample_copy_path");
        NoReparse(expected); NoReparse(expected + ".meta");
        R.Require(new FileInfo(expected).Length == input.asset_bytes && new FileInfo(expected + ".meta").Length == input.meta_bytes &&
            Hash(expected) == input.asset_sha256 && Hash(expected + ".meta") == input.meta_sha256, "input_drift");
        var meta = File.ReadAllText(expected + ".meta", new UTF8Encoding(false, true));
        R.Require(System.Text.RegularExpressions.Regex.Matches(meta, @"(?m)^guid: ([0-9a-f]{32})\r?$").Count == 1 &&
            meta.Contains("guid: " + input.guid, StringComparison.Ordinal), "meta_guid_binding");
        token.ThrowIfCancellationRequested();
    }
    private static D.Pass Invoke(Input input, bool candidate, bool full, CancellationToken token, Action<bool, long>? boundary = null)
    {
        Verify(input, token);
        using var stream = new FileStream(input.copy_path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.SequentialScan);
        var p = D.RunProvider(stream, input.logical_path, input.guid, candidate, full, token, boundary);
        R.Require(p.Success && p.CanCommit, "provider_failure:" + p.FailureCode + ":" + p.FailureMessage);
        R.Require(p.BytesConsumed == input.asset_bytes, "provider_bytes"); Verify(input, token); return p;
    }
    public static int Child(string requestPath, string output)
    {
        using var request = JsonDocument.Parse(File.ReadAllBytes(requestPath)); var q = request.RootElement;
        var nonce = q.GetProperty("nonce").GetString()!;
        using var process = Process.GetCurrentProcess(); var identity = process.StartTime.ToUniversalTime().Ticks;
        Save(output + ".started.json", new { nonce, pid = process.Id, process_start_utc_ticks = identity });
        long start = 0, end = 0; D.Pass? observedPass = null;
        void Boundary(bool begin, long ticks) { if (begin) { start = ticks; ProviderCostMeasurementEvents.Log.MeasuredStart(nonce, process.Id, ticks); } else { end = ticks; ProviderCostMeasurementEvents.Log.MeasuredEnd(nonce, process.Id, ticks); } }
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(Math.Max(1, Remaining() - 10000)));
        try
        {
            Admit(); D.Pass p;
            if (q.GetProperty("capability").GetBoolean())
            {
                using var stream = new MemoryStream(Encoding.UTF8.GetBytes(CapabilityFixture()));
                p = D.RunProvider(stream, "Assets/Generated.anim", "0123456789abcdef0123456789abcdef", false, false, cancel.Token, Boundary);
                observedPass = p;
                R.Require(p.Success && p.CanCommit, "capability_provider_failed");
            }
            else p = Invoke(q.GetProperty("input").Deserialize<Input>()!, q.GetProperty("candidate").GetBoolean(), false, cancel.Token, Boundary);
            Save(output, new { nonce, pid = process.Id, process_start_utc_ticks = identity, measured_start_ticks = start, measured_end_ticks = end, provenance = Provenance(), pass = p });
            return 0;
        }
        catch (Exception e) { SaveChildFailure(output, nonce, e, start, end, observedPass); Console.Error.WriteLine(e); return 1; }
    }
    private static async Task<string> ReadBounded(StreamReader reader)
    {
        var text = new StringBuilder(); var buffer = new char[4096]; int n;
        while ((n = await reader.ReadAsync(buffer)) > 0) { if (text.Length + n > 1048576) throw new InvalidOperationException("owned_log_cap"); text.Append(buffer, 0, n); }
        return text.ToString();
    }
    private static void Owned(string executable, string[] args, string prefix, string? trace = null)
    {
        Admit(); var psi = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in args) psi.ArgumentList.Add(arg);
        Save(prefix + ".command.json", new { executable, args, deadline = Env("RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS"), provenance = Provenance() });
        using var child = Process.Start(psi) ?? throw new InvalidOperationException("owned_process_start");
        var identity = child.StartTime.ToUniversalTime().Ticks; var stdout = ReadBounded(child.StandardOutput); var stderr = ReadBounded(child.StandardError);
        Process? target = null; string? stop = null;
        try
        {
            while (!child.WaitForExit(20))
            {
                if (trace != null && target == null && File.Exists(prefix + ".target.json.started.json"))
                {
                    using var s = JsonDocument.Parse(File.ReadAllBytes(prefix + ".target.json.started.json")); var e = s.RootElement;
                    R.Require(e.GetProperty("nonce").GetString() == Env("RESDB_YAML_COST_ACTIVE_NONCE"), "started_nonce_identity");
                    try { target = ProviderCostAttributionContractTests.ProcessOwnership.Adopt(Process.GetProcessById(e.GetProperty("pid").GetInt32()), e.GetProperty("process_start_utc_ticks").GetInt64(), p => p.StartTime.ToUniversalTime().Ticks); }
                    catch (ArgumentException) { /* Direct collector remains owned and joins its child. */ }
                }
                if (Remaining() < 10000) stop = "deadline";
                if (trace != null && File.Exists(trace) && new FileInfo(trace).Length >= 50331648) stop = "trace_headroom_cap";
                if (stdout.IsFaulted || stderr.IsFaulted) stop = "owned_log_cap";
                var root = Path.GetDirectoryName(prefix)!;
                if (Directory.EnumerateFiles(root).Where(p => p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).Sum(p => new FileInfo(p).Length) > 201326592) stop = "helper_output_cap";
                if (stop != null) { child.StandardInput.WriteLine(); child.StandardInput.Flush(); throw new InvalidOperationException("owned_stop:" + stop); }
            }
            if (target != null) R.Require(target.WaitForExit(1000), "target_not_joined");
            R.Require(child.ExitCode == 0, "owned_exit:" + child.ExitCode);
            if (trace != null) R.Caps(new FileInfo(trace).Length, Directory.EnumerateFiles(Path.GetDirectoryName(trace)!, "*.nettrace").Sum(p => new FileInfo(p).Length), 0);
        }
        finally
        {
            ProviderCostAttributionContractTests.ProcessOwnership.CleanupChild(child, p => p.HasExited,
                p => R.Require(p.StartTime.ToUniversalTime().Ticks == identity, "collector_owner_changed"), p => { p.Kill(true); p.WaitForExit(2000); });
            ProviderCostAttributionContractTests.ProcessOwnership.CleanupTarget(target, p => p.HasExited, p => p.WaitForExit(1000), p => { p.Kill(true); p.WaitForExit(2000); }, () => { });
            var outText = stdout.GetAwaiter().GetResult(); var errText = stderr.GetAwaiter().GetResult();
            File.WriteAllText(prefix + ".stdout.log", outText); File.WriteAllText(prefix + ".stderr.log", errText);
            Save(prefix + ".owner.json", new { pid = child.Id, start_utc_ticks = identity, exit = child.ExitCode, joined = child.HasExited, stop });
        }
    }
    private static D.Pass Traced(string root, string label, Input? input, bool candidate)
    {
        var prefix = Path.Combine(root, label); var nonce = Guid.NewGuid().ToString("N");
        var request = prefix + ".request.json"; var output = prefix + ".target.json"; var trace = prefix + ".nettrace";
        Save(request, new { nonce, capability = input == null, input, candidate, provenance = Provenance() });
        Environment.SetEnvironmentVariable("RESDB_YAML_COST_ACTIVE_NONCE", nonce);
        Owned(Env("RESDB_YAML_COST_COLLECTOR"), new[] { "collect", "--providers", "Microsoft-DotNETCore-SampleProfiler:0x0:5,Microsoft-Windows-DotNETRuntime:0x1:5,Rice-ResDB-ProviderCost:0xFFFFFFFFFFFFFFFF:5", "--buffersize", "1", "--output", trace, "--show-child-io", "--", "dotnet", Assembly.GetExecutingAssembly().Location, "yaml-cost-child", request, output }, prefix, trace);
        using var result = JsonDocument.Parse(File.ReadAllBytes(output)); var r = result.RootElement;
        using var started = JsonDocument.Parse(File.ReadAllBytes(output + ".started.json")); var s = started.RootElement;
        R.Require(r.GetProperty("nonce").GetString() == nonce && s.GetProperty("nonce").GetString() == nonce &&
            r.GetProperty("pid").GetInt32() == s.GetProperty("pid").GetInt32() && r.GetProperty("process_start_utc_ticks").GetInt64() == s.GetProperty("process_start_utc_ticks").GetInt64() &&
            JsonSerializer.SerializeToElement(Provenance()).EnumerateObject().All(p => r.GetProperty("provenance").GetProperty(p.Name).GetString() == p.Value.GetString()), "target_result_binding");
        // Collector has joined and drained before decoder starts. Missing endpoints stop here; never substitute.
        var analysis = prefix + ".analysis.json";
        Owned("dotnet", new[] { Env("RESDB_YAML_COST_READER"), trace, analysis, output }, prefix + ".reader");
        using var decoded = JsonDocument.Parse(File.ReadAllBytes(analysis));
        R.Require(decoded.RootElement.GetProperty("useful").GetBoolean() && decoded.RootElement.GetProperty("trace_sha256").GetString() == Hash(trace), "trace_coverage_or_binding");
        return r.GetProperty("pass").Deserialize<D.Pass>()!;
    }
    public static int Capability(string root)
    {
        try { var p = Traced(root, "capability", null, false); Save(Path.Combine(root, "capability-receipt.json"), new { status = "PASS", generated = true, provenance = Provenance(), p.Success }); return 0; }
        catch (Exception e) { Save(Path.Combine(root, "capability-failure.json"), new { status = "FAILED", original_error = e.ToString(), later = "NOT_RUN" }); Console.Error.WriteLine(e); return 1; }
    }
    public static int Final(string root, string inputPlan)
    {
        // Only generated warmup before the final deadline. No snapshot metadata has been accessed.
        D.Generated(D.Fixture, false, false); D.Generated(D.Fixture, true, false);
        using var plan = JsonDocument.Parse(File.ReadAllBytes(inputPlan));
        var inputs = plan.RootElement.GetProperty("samples").EnumerateArray().Select(e => e.Deserialize<Input>()!).ToArray();
        R.Require(inputs.Length == 3 && inputs.Select(i => i.ordinal).SequenceEqual(new[] { 0, 1, 2 }), "fixed_input_order");
        Save(Path.Combine(root, "runtime-provenance.json"), new { provenance = Provenance(), runtime = RuntimeInformation.FrameworkDescription, pid = Environment.ProcessId,
            stopwatch_frequency = Stopwatch.Frequency, processor_count = Environment.ProcessorCount, input_plan_sha256 = Hash(inputPlan),
            modules = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && a.Location.Length > 0).Select(a => new { identity = a.FullName, path = a.Location, sha256 = Hash(a.Location) }).ToArray(),
            rules = "YamlParserCostRules, first module-bound recognized frame from leaf; caller-context inference only; inlined distinctions unresolved",
            settings = "Sequential; one fixed generated A+B warmup; full conformance A/B per input, then untraced ABBA per input, then traced AB per input; 24 total Provider calls. Limits256/1000000; identical counters/digests; no forced GC or cache flush." });
        var startUtc = DateTime.UtcNow; var clock = Stopwatch.StartNew();
        // Deadline already imposed by outer owned launch; this timestamp precedes first raw metadata/hash read.
        Save(Path.Combine(root, "snapshot-window-start.json"), new { started_utc = startUtc, deadline_unix_ms = Env("RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS"), ticks = Stopwatch.GetTimestamp() });
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(Math.Max(1, Remaining() - 10000)));
        var rows = new List<Row>(); var admitted = 0; var canonical = new Dictionary<int, D.Pass>(); string status = "FAILED"; string? error = null;
        try
        {
            foreach (var input in inputs) Verify(input, cancel.Token);
            Save(Path.Combine(root, "input-verification.json"), new { complete = true, plan_sha256 = Hash(inputPlan), inputs });
            D.Pass Add(Input input, bool candidate, bool full, string role, Func<D.Pass> invoke)
            {
                Admit(); admitted++; R.Require(admitted <= 24, "provider_call_cap");
                Save(Path.Combine(root, "admission-" + admitted.ToString("D2") + ".json"), new { ordinal = admitted, sample = input.ordinal, role, candidate, full });
                var pass = invoke(); var row = new Row(rows.Count + 1, input.ordinal, role, candidate ? "B" : "A", full, pass);
                rows.Add(row); Save(Path.Combine(root, "pass-" + row.ordinal.ToString("D2") + ".json"), row);
                R.Require(pass.Success && pass.CanCommit, "provider_failure");
                if (canonical.TryGetValue(input.ordinal, out var baseline)) Checked(() => pass, p => D.Equivalent(baseline, p, full));
                else canonical.Add(input.ordinal, pass);
                Console.WriteLine("YAML_COST|pass=" + row.ordinal + "|" + role + "|sample=" + input.ordinal + "|" + row.profile + "|ms=" + pass.WallMilliseconds);
                return pass;
            }
            foreach (var input in inputs) { Add(input, false, true, "conformance", () => Invoke(input, false, true, cancel.Token)); Add(input, true, true, "conformance", () => Invoke(input, true, true, cancel.Token)); }
            foreach (var input in inputs) foreach (var candidate in new[] { false, true, true, false }) Add(input, candidate, false, "untraced", () => Invoke(input, candidate, false, cancel.Token));
            foreach (var input in inputs) foreach (var candidate in new[] { false, true }) Add(input, candidate, false, "traced", () => Traced(root, "trace-" + input.ordinal + (candidate ? "-B" : "-A"), input, candidate));
            foreach (var input in inputs) Verify(input, cancel.Token);
            status = "PASS";
        }
        catch (Exception e) { error = e.ToString(); Console.Error.WriteLine(e); }
        finally
        {
            clock.Stop();
            Save(Path.Combine(root, "final-result.json"), new { schema = "task154-final-v1", status, error, provenance = Provenance(), window_started_utc = startUtc,
                elapsed_seconds = clock.Elapsed.TotalSeconds, budget_seconds = 600, provider_calls_admitted = admitted, validated_pass_rows = rows.Count, planned_calls = 24,
                later_work = status == "PASS" ? "COMPLETE" : "NOT_RUN_FIRST_FAILURE_NO_RETRY", rows,
                comparisons = inputs.Select(i => { var m = rows.Where(r => r.sample == i.ordinal && r.role == "untraced").ToArray(); return new { sample = i.ordinal, complete = m.Length == 4,
                    a_mean_ms = m.Length == 4 ? (m[0].pass.WallMilliseconds + m[3].pass.WallMilliseconds) / 2 : (double?)null,
                    b_mean_ms = m.Length == 4 ? (m[1].pass.WallMilliseconds + m[2].pass.WallMilliseconds) / 2 : (double?)null,
                    first_last_a_drift_ms = m.Length == 4 ? m[3].pass.WallMilliseconds - m[0].pass.WallMilliseconds : (double?)null }; }).ToArray(),
                claim = "Biased captured three-sample descriptive attribution only; no production optimization, representative corpus, complete rebuild or publication acceptance." });
        }
        return status == "PASS" ? 0 : 1;
    }
}
#endif
