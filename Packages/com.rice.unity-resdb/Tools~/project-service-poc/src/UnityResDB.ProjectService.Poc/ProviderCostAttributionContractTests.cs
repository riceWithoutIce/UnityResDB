#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime;
using System.Security.Cryptography;
using System.Text.Json;
using D = Rice.UnityResDB.ProjectService.ProviderScalingDiagnosticContractTests;

namespace Rice.UnityResDB.ProjectService;

// Equal generated work, independent processes, one immutable final sequence. No production entry uses this class.
internal static class ProviderCostAttributionContractTests
{
    private const string CorpusDigest = "6877afd3e7c5bc573b864ca3c25c360a2c1688f163e14ff1fbe9907e590755d2";
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    internal sealed record Observation(int Ordinal, int Round, string Role, int Width, string Nonce,
        int ProcessId, long ProcessStartUtcTicks, string InputSha256, string SourceSha256, string HarnessSha256,
        string ProductionSha256, string Runtime, bool ServerGc, string LatencyMode, int ProcessorCount,
        string? AffinityHex, string AffinityAvailability, long MeasuredStartTicks, long MeasuredEndTicks,
        D.Pass Warmup, D.Pass[] Traversals, D.Metrics Aggregate, bool Joined);

    public static int Run(ProjectServicePaths paths)
    {
        var evidence = Env("RESDB_COST_EVIDENCE_ROOT");
        var observations = new List<Observation>(8);
        var analyses = new List<JsonElement>(2);
        var corpus = Path.Combine(paths.ProjectRoot, "Assets", "task114-generated-corpus");
        try
        {
            D.AssertGeneratedRoot(paths, corpus); Require(!Directory.Exists(corpus), "cost_corpus_exists");
            Directory.CreateDirectory(corpus);
            var specs = D.Generate(corpus); var inputHash = Hash(JsonSerializer.SerializeToUtf8Bytes(specs));
            Require(inputHash == CorpusDigest && specs.Sum(s => s.SourceBytes + s.MetaBytes) == 8659712 &&
                specs.Sum(s => s.YamlFacts) == 73760, "cost_frozen_corpus_binding");
            var capabilityPath = Env("RESDB_COST_CAPABILITY");
            Require(FileHash(capabilityPath) == Env("RESDB_COST_CAPABILITY_SHA256"), "cost_capability_file_binding");
            using (var capability = JsonDocument.Parse(File.ReadAllBytes(capabilityPath)))
                Require(capability.RootElement.GetProperty("useful").GetBoolean() &&
                    capability.RootElement.GetProperty("events_lost_available").GetBoolean(), "cost_capability_not_admitted");
            var manifest = Path.Combine(paths.RunRoot, "cost-specs.json"); Write(manifest, specs);
            Write(Path.Combine(evidence, "corpus.json"), new { input_sha256 = inputHash, specs, source_meta_bytes = 8659712,
                yaml_facts_per_traversal = 73760, traversals_per_child = 17, generator = "unchanged task114-shapes-v1-seed114-small16384-large524288" });
            Write(Path.Combine(evidence, "preconditions.json"), new { input_sha256 = inputHash,
                source_sha256 = Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_sha256 = FileHash(Assembly.GetExecutingAssembly().Location),
                production_sha256 = Env("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
                collector_sha256 = FileHash(Env("RESDB_COST_COLLECTOR")), reader_sha256 = FileHash(Env("RESDB_COST_READER")),
                capability_sha256 = FileHash(capabilityPath),
                order = new[] { "P1", "P2", "P2", "P1", "P1", "P2", "T1", "T2" },
                decision_rule = "All measured baseline windows >=1s; all3 pairs width2 faster; median wall improvement >10% AND >2*largest within-cell (max-min)/median. Otherwise no accepted generated scaling signal.",
                measured_scope = "Outer window includes sixteen fresh production-reader/provider/validating-receiver traversals and per-traversal identity/semantic assertions. Warmup and final post-window assertions/output excluded. Per-traversal counters also retained; cumulative sink/read elapsed overlaps and is never subtracted from wall.",
                semantics = "Unchanged TASK114 generated specs and independent per-resource expected fact digests/counts; no whole-corpus facts retained. SampleProfiler managed residency is not CPU time; allocation tick weights are estimates.",
                trace_buffer_mib = 1, trace_stop_threshold_bytes = 50331648, trace_absolute_max_bytes = 67108864,
                total_raw_trace_max_bytes = 134217728, deadline_unix_ms = Deadline() });
            var widths = new[] { 1, 2, 2, 1, 1, 2, 1, 2 };
            for (var index = 0; index < widths.Length; index++)
            {
                Require(Remaining() > 5000, "cost_budget_before_child");
                var traced = index >= 6;
                var observation = Launch(paths, evidence, corpus, manifest, inputHash, index + 1,
                    traced ? 0 : index / 2 + 1, widths[index], traced);
                observations.Add(observation);
                if (traced)
                {
                    var trace = Path.Combine(evidence, $"observation-{index + 1:D2}.nettrace");
                    var analysis = trace + ".analysis.json";
                    RunOwned("dotnet", new[] { Env("RESDB_COST_READER"), "analyze", trace, analysis, observation.Nonce,
                        observation.ProcessId.ToString(CultureInfo.InvariantCulture), observation.MeasuredStartTicks.ToString(CultureInfo.InvariantCulture) },
                        analysis + ".reader", null, null);
                    using var parsed = JsonDocument.Parse(File.ReadAllBytes(analysis));
                    var value = parsed.RootElement;
                    Require(value.GetProperty("useful").GetBoolean() && value.GetProperty("events_lost_available").GetBoolean() &&
                        value.GetProperty("nonce").GetString() == observation.Nonce &&
                        value.GetProperty("process_id").GetInt32() == observation.ProcessId &&
                        value.GetProperty("trace_sha256").GetString() == FileHash(trace) &&
                        value.GetProperty("measured_end_ticks").GetInt64() == observation.MeasuredEndTicks,
                        "cost_final_trace_analysis_binding");
                    analyses.Add(value.Clone());
                }
                Console.WriteLine($"PROVIDER_COST|{index + 1}|width={widths[index]}|traced={traced}|wall_ms={observation.Aggregate.WallTicks * 1000d / Stopwatch.Frequency:F3}");
            }
            var baseline = observations.Where(o => o.Role == "baseline").ToArray();
            var first = baseline.Where(o => o.Width == 1).Select(Seconds).ToArray();
            var second = baseline.Where(o => o.Width == 2).Select(Seconds).ToArray();
            var pairs = Enumerable.Range(1, 3).Select(round => {
                var a = baseline.Single(o => o.Round == round && o.Width == 1);
                var b = baseline.Single(o => o.Round == round && o.Width == 2);
                return new { round, width1_seconds = Seconds(a), width2_seconds = Seconds(b),
                    improvement = (Seconds(a) - Seconds(b)) / Seconds(a), width2_faster = Seconds(b) < Seconds(a) };
            }).ToArray();
            var improvement = (Median(first) - Median(second)) / Median(first);
            var noise = Math.Max(Range(first), Range(second));
            var signal = baseline.All(o => Seconds(o) >= 1) && pairs.All(p => p.width2_faster) && improvement > .10 && improvement > 2 * noise;
            Write(Path.Combine(evidence, "comparison.json"), new { schema = "provider-cost-attribution-v1", complete = true,
                functional_verdict = "PASS", evidence_status = "WARNING", input_sha256 = inputHash, observations, trace_analyses = analyses,
                baseline = new { pairs, width1_seconds = new { min = first.Min(), median = Median(first), max = first.Max(), relative_range = Range(first) },
                    width2_seconds = new { min = second.Min(), median = Median(second), max = second.Max(), relative_range = Range(second) },
                    median_improvement = improvement, largest_relative_range = noise, accepted_generated_scaling_signal = signal },
                decision = signal ? "Generated Provider+receiver scaling signal; inspect separate managed residency/allocation distributions before selecting a production optimization." :
                    "No accepted generated scaling signal. Use sampled production/receiver hotspots only to propose bounded follow-up; no proved concurrency regression cause.",
                limitation = "Warm generated workload only. Traced pair excluded from baseline comparison; no controlled overhead claim, CPU percentage, native/scheduler causality, TASK113 attribution, ZT speedup or <=600s full-index acceptance. Trace loss is whole-trace and not assigned to the measured interval." });
            Require(Remaining() > 5000, "cost_adjacent_budget");
            var adjacent = new ProjectServicePaths(paths.ProjectRoot, Path.GetFileName(paths.RunRoot) + "-adjacent");
            Directory.CreateDirectory(adjacent.RunRoot);
            var exit = OrdinaryRouteConcurrencyContractTests.Run(adjacent);
            File.Copy(Path.Combine(adjacent.RunRoot, "ordinary-route-concurrency.json"), Path.Combine(evidence, "adjacent-ordinary-route-concurrency.json"), false);
            Require(exit == 0 && Remaining() > 0, "cost_adjacent_or_budget_failed");
            return 0;
        }
        catch (Exception error)
        {
            Write(Path.Combine(evidence, "failure.json"), new { schema = "provider-cost-failure-v1", complete = false,
                original_error = error.ToString(), observations, trace_analyses = analyses, no_retry = true });
            Console.Error.WriteLine(error); return 1;
        }
    }

    public static int RunChild(ProjectServicePaths paths)
    {
        var output = Env("RESDB_COST_OUTPUT"); var nonce = Env("RESDB_COST_NONCE");
        using var process = Process.GetCurrentProcess();
        Write(output + ".started.json", new { nonce, pid = Environment.ProcessId, start_utc_ticks = process.StartTime.ToUniversalTime().Ticks });
        using var cancellation = new CancellationTokenSource();
        using var timer = new Timer(_ => { if (File.Exists(Env("RESDB_COST_CANCEL")) || Remaining() < 5000)
            try { cancellation.Cancel(); } catch (ObjectDisposedException) { } }, null, 0, 50);
        try
        {
            var corpus = Env("RESDB_COST_CORPUS"); D.AssertGeneratedRoot(paths, corpus);
            var manifest = Env("RESDB_COST_MANIFEST"); paths.AssertOwned(manifest);
            var specs = JsonSerializer.Deserialize<D.Spec[]>(File.ReadAllBytes(manifest))!;
            Require(Hash(JsonSerializer.SerializeToUtf8Bytes(specs)) == CorpusDigest, "cost_child_manifest");
            D.CheckCorpus(corpus, specs);
            var width = int.Parse(Env("RESDB_COST_WIDTH"), CultureInfo.InvariantCulture);
            Require(width is 1 or 2, "cost_child_width");
            var cell = "P" + width;
            var warmup = D.Execute(paths, corpus, specs, cell, width, "warmup", cancellation.Token);
            Validate(warmup, specs, width); D.CheckCorpus(corpus, specs);
            var traversals = new D.Pass[16];
            using var measurement = new D.ProcessMeasurement();
            measurement.Start();
            var start = Stopwatch.GetTimestamp(); ProviderCostMeasurementEvents.Log.MeasuredStart(nonce, Environment.ProcessId, start);
            for (var pass = 0; pass < traversals.Length; pass++)
            {
                cancellation.Token.ThrowIfCancellationRequested();
                traversals[pass] = D.Execute(paths, corpus, specs, cell, width, $"measured-{pass:D2}", cancellation.Token);
                Validate(traversals[pass], specs, width); D.CheckCorpus(corpus, specs);
            }
            var end = Stopwatch.GetTimestamp(); ProviderCostMeasurementEvents.Log.MeasuredEnd(nonce, Environment.ProcessId, end);
            var aggregate = measurement.Stop(); cancellation.Token.ThrowIfCancellationRequested();
            timer.DisposeAsync().AsTask().GetAwaiter().GetResult();
            string? affinity = null; var availability = "available";
            try { if (OperatingSystem.IsWindows() || OperatingSystem.IsLinux()) affinity = process.ProcessorAffinity.ToInt64().ToString("x", CultureInfo.InvariantCulture); else availability = "unsupported"; }
            catch (Exception error) { availability = error.GetType().Name; }
            Write(output, new Observation(int.Parse(Env("RESDB_COST_ORDINAL")), int.Parse(Env("RESDB_COST_ROUND")), Env("RESDB_COST_ROLE"), width, nonce,
                Environment.ProcessId, process.StartTime.ToUniversalTime().Ticks, CorpusDigest,
                Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"), FileHash(Assembly.GetExecutingAssembly().Location),
                Env("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"), Environment.Version.ToString(), GCSettings.IsServerGC,
                GCSettings.LatencyMode.ToString(), Environment.ProcessorCount, affinity, availability, start, end, warmup, traversals, aggregate, true));
            return 0;
        }
        catch (Exception error) { Write(output + ".failure.json", new { nonce, original_error = error.ToString(), pid = Environment.ProcessId }); Console.Error.WriteLine(error); return 1; }
    }

    private static void Validate(D.Pass pass, D.Spec[] specs, int width)
    {
        D.ValidateResources(pass.Resources, specs, false);
        Require(pass.Joined && pass.CompletedResources == 32 && pass.Routes.ActiveAtEnd == 0 && pass.Providers.ActiveAtEnd == 0 &&
            pass.Routes.Count == 32 && pass.Providers.Count == 32 && pass.Routes.Peak == width && pass.Providers.Peak == width &&
            (width == 1 || pass.Providers.TwoActiveTicks > 0), "cost_semantics_join_overlap");
    }

    private static Observation Launch(ProjectServicePaths paths, string evidence, string corpus, string manifest,
        string inputHash, int ordinal, int round, int width, bool traced)
    {
        var name = Path.Combine(evidence, $"observation-{ordinal:D2}");
        var nonce = Guid.NewGuid().ToString("N"); var output = name + ".json"; var cancel = name + ".cancel";
        var arguments = new List<string>(); var executable = "dotnet";
        if (traced)
        {
            executable = Env("RESDB_COST_COLLECTOR");
            arguments.AddRange(new[] { "collect", "--providers", "Microsoft-DotNETCore-SampleProfiler:0x0:5,Microsoft-Windows-DotNETRuntime:0x1:5,Rice-ResDB-ProviderCost:0xFFFFFFFFFFFFFFFF:5",
                "--buffersize", "1", "--output", name + ".nettrace", "--show-child-io", "--", "dotnet" });
        }
        arguments.AddRange(new[] { Assembly.GetExecutingAssembly().Location, "provider-cost-child", "--project-root", paths.ProjectRoot,
            "--run-id", Path.GetFileName(paths.RunRoot) + "-" + ordinal.ToString("D2", CultureInfo.InvariantCulture) });
        var environment = new Dictionary<string, string> { ["RESDB_COST_CORPUS"] = corpus, ["RESDB_COST_MANIFEST"] = manifest,
            ["RESDB_COST_OUTPUT"] = output, ["RESDB_COST_CANCEL"] = cancel, ["RESDB_COST_NONCE"] = nonce,
            ["RESDB_COST_WIDTH"] = width.ToString(CultureInfo.InvariantCulture), ["RESDB_COST_ORDINAL"] = ordinal.ToString(CultureInfo.InvariantCulture),
            ["RESDB_COST_ROUND"] = round.ToString(CultureInfo.InvariantCulture), ["RESDB_COST_ROLE"] = traced ? "traced" : "baseline" };
        RunOwned(executable, arguments, name, environment, traced ? name + ".nettrace" : null);
        var result = JsonSerializer.Deserialize<Observation>(File.ReadAllBytes(output))!;
        using var started = JsonDocument.Parse(File.ReadAllBytes(output + ".started.json"));
        Require(started.RootElement.GetProperty("nonce").GetString() == nonce &&
            started.RootElement.GetProperty("pid").GetInt32() == result.ProcessId &&
            started.RootElement.GetProperty("start_utc_ticks").GetInt64() == result.ProcessStartUtcTicks &&
            result.Ordinal == ordinal && result.Round == round && result.Width == width && result.Nonce == nonce &&
            result.Role == (traced ? "traced" : "baseline") && result.InputSha256 == inputHash &&
            result.SourceSha256 == Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") &&
            result.HarnessSha256 == FileHash(Assembly.GetExecutingAssembly().Location) &&
            result.ProductionSha256 == Env("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256") &&
            result.Joined && result.Traversals.Length == 16 && result.MeasuredEndTicks > result.MeasuredStartTicks,
            "cost_child_output_binding");
        return result;
    }

    internal static void RunOwned(string executable, IEnumerable<string> arguments, string outputPrefix,
        Dictionary<string, string>? environment, string? trace, bool durableAdmission = false)
    {
        var psi = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments) psi.ArgumentList.Add(argument);
        if (environment != null) foreach (var pair in environment) psi.Environment[pair.Key] = pair.Value;
        psi.Environment["DOTNET_ADD_GLOBAL_TOOLS_TO_PATH"] = "false";
        if (durableAdmission)
            Write(outputPrefix + ".command.json", new { executable, args = psi.ArgumentList.ToArray(),
                deadline_unix_ms = Deadline(), requested_environment = environment,
                policy = new[] { "DOTNET_ADD_GLOBAL_TOOLS_TO_PATH",
                    "DOTNET_GENERATE_ASPNET_CERTIFICATE", "DOTNET_CLI_TELEMETRY_OPTOUT", "DOTNET_CLI_HOME",
                    "NUGET_PACKAGES", "TEMP" }.ToDictionary(key => key, key => psi.Environment[key]) });
        using var child = Process.Start(psi) ?? throw new InvalidOperationException("cost_owned_start");
        var identity = child.StartTime.ToUniversalTime().Ticks;
        var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
        string? stop = null; Process? target = null;
        try
        {
            if (durableAdmission)
                Write(outputPrefix + ".spawned.json", new { pid = child.Id, start_utc_ticks = identity });
            while (!child.WaitForExit(20))
            {
                if (trace != null && target == null && File.Exists(outputPrefix + ".json.started.json"))
                {
                    using var started = JsonDocument.Parse(File.ReadAllBytes(outputPrefix + ".json.started.json"));
                    var pid = started.RootElement.GetProperty("pid").GetInt32();
                    var expectedStart = started.RootElement.GetProperty("start_utc_ticks").GetInt64();
                    try
                    {
                        // Assignment transfers cleanup authority only after the temporary candidate validates.
                        target = ProcessOwnership.Adopt(Process.GetProcessById(pid),
                            expectedStart, p => p.StartTime.ToUniversalTime().Ticks);
                    }
                    catch (ArgumentException) { /* Child already exited; collector still joins its child. */ }
                }
                if (Remaining() < 7000) stop = "deadline";
                if (trace != null && File.Exists(trace) && new FileInfo(trace).Length >= 50331648) stop = "trace_cap";
                if (stop != null)
                {
                    if (environment != null) File.WriteAllText(environment["RESDB_COST_CANCEL"], stop);
                    child.StandardInput.WriteLine(); child.StandardInput.Flush();
                    if (!child.WaitForExit(2000)) { Require(child.StartTime.ToUniversalTime().Ticks == identity, "cost_owner_changed"); child.Kill(true); child.WaitForExit(); }
                    throw new InvalidOperationException("cost_owned_stop:" + stop);
                }
            }
            if (target != null && !target.WaitForExit(2000)) throw new InvalidOperationException("cost_target_not_joined");
            Require(child.ExitCode == 0, "cost_owned_exit_" + child.ExitCode);
            if (trace != null) Require(new FileInfo(trace).Length <= 67108864 &&
                Directory.EnumerateFiles(Path.GetDirectoryName(trace)!, "*.nettrace").Sum(p => new FileInfo(p).Length) + 1980814 <= 134217728, "cost_trace_bytes_cap");
        }
        finally
        {
            ProcessOwnership.CleanupChild(child, p => p.HasExited,
                p => Require(p.StartTime.ToUniversalTime().Ticks == identity, "cost_owner_changed_on_cleanup"),
                p => { p.Kill(true); p.WaitForExit(); });
            ProcessOwnership.CleanupTarget(target, p => p.HasExited, p => p.WaitForExit(2000),
                p => { p.Kill(true); p.WaitForExit(); },
                () => { if (environment != null) File.WriteAllText(environment["RESDB_COST_CANCEL"], "join_cleanup"); });
            var outText = stdout.GetAwaiter().GetResult(); var errText = stderr.GetAwaiter().GetResult();
            File.WriteAllText(outputPrefix + ".stdout.log", outText); File.WriteAllText(outputPrefix + ".stderr.log", errText);
            Write(outputPrefix + ".owner.json", new { pid = child.Id, start_utc_ticks = identity, executable, args = psi.ArgumentList.ToArray(),
                exit = child.ExitCode, joined = child.HasExited, stop_reason = stop });
            Require(outText.Length <= 1048576 && errText.Length <= 1048576, "cost_log_bound");
        }
    }

    // Directly used by RunOwned; tests supply fake handles, never external process actions.
    internal static class ProcessOwnership
    {
        internal static T Adopt<T>(T candidate, long expectedIdentity, Func<T, long> readIdentity) where T : class, IDisposable
        {
            try
            {
                Require(readIdentity(candidate) == expectedIdentity, "cost_target_owner_identity");
                return candidate;
            }
            catch { candidate.Dispose(); throw; }
        }

        internal static void CleanupTarget<T>(T? owned, Func<T, bool> hasExited, Func<T, bool> waitForExit,
            Action<T> killAndJoin, Action requestCancellation) where T : class, IDisposable
        {
            if (owned == null) return;
            try
            {
                if (!hasExited(owned))
                {
                    requestCancellation();
                    if (!waitForExit(owned)) killAndJoin(owned);
                }
            }
            finally { owned.Dispose(); }
        }

        internal static void CleanupChild<T>(T child, Func<T, bool> hasExited, Action<T> assertIdentity, Action<T> killAndJoin)
        {
            if (!hasExited(child)) { assertIdentity(child); killAndJoin(child); }
        }
    }

    private static long Deadline() => long.Parse(Env("RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS"), CultureInfo.InvariantCulture);
    private static long Remaining() => Deadline() - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    private static double Seconds(Observation o) => o.Aggregate.WallTicks / (double)Stopwatch.Frequency;
    private static double Median(double[] values) => values.Order().ElementAt(values.Length / 2);
    private static double Range(double[] values) => (values.Max() - values.Min()) / Median(values);
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static string FileHash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(); }
    private static string Env(string name) => Environment.GetEnvironmentVariable(name) ?? throw new InvalidOperationException("missing:" + name);
    private static void Require(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
    private static void Write(string path, object value)
    {
        var temporary = path + ".tmp";
        using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)) JsonSerializer.Serialize(file, value, Json);
        File.Move(temporary, path, overwrite: false);
    }
}
#endif
