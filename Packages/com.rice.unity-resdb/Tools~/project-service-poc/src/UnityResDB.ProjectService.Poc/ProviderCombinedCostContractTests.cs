#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime;
using System.Security.Cryptography;
using System.Text.Json;
using D = Rice.UnityResDB.ProjectService.ProviderScalingDiagnosticContractTests;

namespace Rice.UnityResDB.ProjectService;

// Harness only: unchanged P1 Execute and bounded receiver, never a production entry.
internal static class ProviderCombinedCostContractTests
{
    private const string CorpusDigest = "6877afd3e7c5bc573b864ca3c25c360a2c1688f163e14ff1fbe9907e590755d2";
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    internal sealed record Variant(string Role, string Assembly, string AssemblySha256, string SourceSha256,
        string ProductionSha256, string ConsumerSha256, string NormalizerSha256, string ProductionAssembly,
        string SourceManifest, string BuildManifest, string BuildManifestSha256);
    internal sealed record Binding(Variant[] Variants, string Corpus, string Manifest);
    internal sealed record Totals(long WallTicks, double CpuMilliseconds, long AllocatedBytes,
        int Gen0, int Gen1, int Gen2, double GcPauseMilliseconds);
    internal sealed record Observation(int Ordinal, int Round, string Role, int Width, string Nonce,
        int ProcessId, long ProcessStartUtcTicks, string InputSha256, Variant Variant, JsonElement Runtime,
        long MeasuredStartTicks, long MeasuredEndTicks, D.Pass Warmup, D.Pass[] Traversals, Totals Aggregate, bool Joined);

    internal static int Run(ProjectServicePaths paths, string operation)
    {
        var evidence = Env("RESDB_COMBINED_EVIDENCE");
        try
        {
            ValidateGuard();
            if (operation == "prepare")
            {
                var corpus = Path.Combine(paths.ProjectRoot, "Assets", "task114-generated-corpus");
                D.AssertGeneratedRoot(paths, corpus); Require(!Directory.Exists(corpus), "combined_corpus_exists");
                Directory.CreateDirectory(corpus);
                var specs = D.Generate(corpus); ValidateSpecs(specs); D.CheckCorpus(corpus, specs);
                Write(Path.Combine(paths.RunRoot, "combined-specs.json"), specs);
                Write(Path.Combine(evidence, "corpus.json"), new { corpus, manifest = Path.Combine(paths.RunRoot, "combined-specs.json"),
                    input_sha256 = CorpusDigest, source_meta_bytes = 8659712, facts_per_traversal = 73760, specs });
                return 0;
            }
            var binding = JsonSerializer.Deserialize<Binding>(File.ReadAllBytes(Env("RESDB_COMBINED_BINDING")))!;
            ValidateBinding(binding);
            var expected = ReadSpecs(binding);
            if (operation == "checks") { Checks(paths, evidence, binding, expected); return 0; }
            ValidateAdmission();
            if (operation == "child") return Child(paths, binding, expected);
            Require(operation == "evaluate", "combined_operation");
            Evaluate(paths, evidence, binding, expected); return 0;
        }
        catch (Exception error)
        {
            var suffix = operation == "child" ? Env("RESDB_COST_OUTPUT") + ".failure.json" : Path.Combine(evidence, operation + "-failure.json");
            Write(suffix, new { original_error = error.ToString(), operation, no_retry = operation is "child" or "evaluate" });
            Console.Error.WriteLine(error); return 1;
        }
    }

    private static void ValidateGuard()
    {
        foreach (var (key, value) in new[] {
            ("DOTNET_ADD_GLOBAL_TOOLS_TO_PATH", "false"), ("DOTNET_GENERATE_ASPNET_CERTIFICATE", "false"),
            ("DOTNET_CLI_TELEMETRY_OPTOUT", "1"), ("DOTNET_SKIP_FIRST_TIME_EXPERIENCE", "1"),
            ("DOTNET_CLI_UI_LANGUAGE", "en-US") })
            Require(Env(key) == value, "combined_effective_guard:" + key);
        var root = Path.GetFullPath(Env("RESDB_COMBINED_ATTEMPT_ROOT")).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
        foreach (var key in new[] { "DOTNET_CLI_HOME", "NUGET_PACKAGES", "NUGET_HTTP_CACHE_PATH",
            "NUGET_PLUGINS_CACHE_PATH", "TEMP", "TMP", "TMPDIR", "RESDB_COMBINED_COMMAND_ROOT", "RESDB_COMBINED_EVIDENCE" })
            Require(Path.IsPathFullyQualified(Env(key)) && Path.GetFullPath(Env(key)).StartsWith(root,
                StringComparison.OrdinalIgnoreCase), "combined_effective_isolation:" + key);
        Require(Directory.Exists(Env("RESDB_COMBINED_COMMAND_ROOT")) && Remaining() > 0, "combined_guard_admission");
    }

    private static void ValidateBinding(Binding binding)
    {
        Require(binding.Variants.Length == 2 && binding.Variants.Select(v => v.Role).Order()
            .SequenceEqual(new[] { "baseline", "candidate" }), "combined_variant_inventory");
        foreach (var variant in binding.Variants)
        {
            foreach (var hash in new[] { variant.AssemblySha256, variant.SourceSha256, variant.ProductionSha256,
                variant.ConsumerSha256, variant.NormalizerSha256, variant.BuildManifestSha256 })
                Require(hash is { Length: 64 } && hash.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f'),
                    "combined_pending_or_invalid_binding");
            Require(FileHash(variant.Assembly) == variant.AssemblySha256 &&
                FileHash(variant.ProductionAssembly) == variant.ProductionSha256 &&
                FileHash(variant.SourceManifest) == variant.SourceSha256 &&
                FileHash(variant.BuildManifest) == variant.BuildManifestSha256, "combined_binding_drift");
        }
    }

    private static void ValidateAdmission()
    {
        using var document = JsonDocument.Parse(File.ReadAllBytes(Env("RESDB_COMBINED_ADMISSION")));
        var admission = document.RootElement;
        Require(admission.GetProperty("ready").GetBoolean() && admission.GetProperty("expected_children").GetInt32() == 6 &&
            admission.GetProperty("deadline_unix_ms").GetInt64() == long.Parse(Env("RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS"), CultureInfo.InvariantCulture) &&
            admission.GetProperty("binding_sha256").GetString() == FileHash(Env("RESDB_COMBINED_BINDING")), "combined_not_ready");
        foreach (var name in new[] { "checks", "corpus", "source_admission" })
            Require(FileHash(admission.GetProperty(name).GetString()!) == admission.GetProperty(name + "_sha256").GetString(),
                "combined_admission_receipt_drift:" + name);
        using var checks = JsonDocument.Parse(File.ReadAllBytes(admission.GetProperty("checks").GetString()!));
        Require(checks.RootElement.GetProperty("complete").GetBoolean() &&
            checks.RootElement.GetProperty("comparer_checks").GetInt32() == 12 &&
            checks.RootElement.GetProperty("ownership_checks").GetInt32() == 9 &&
            checks.RootElement.GetProperty("measured_children_started").GetInt32() == 0, "combined_checks_not_passed");
    }

    private static D.Spec[] ReadSpecs(Binding binding)
    {
        var specs = JsonSerializer.Deserialize<D.Spec[]>(File.ReadAllBytes(binding.Manifest))!;
        ValidateSpecs(specs); return specs;
    }
    private static void ValidateSpecs(D.Spec[] specs) => Require(Hash(JsonSerializer.SerializeToUtf8Bytes(specs)) == CorpusDigest &&
        specs.Length == 32 && specs.Sum(s => s.SourceBytes + s.MetaBytes) == 8659712 && specs.Sum(s => s.YamlFacts) == 73760,
        "combined_corpus_binding");
    private static void ValidatePass(D.Pass pass, D.Spec[] specs)
    {
        D.ValidateResources(pass.Resources, specs, false);
        Require(pass.Joined && pass.CompletedResources == 32 && pass.Resources.Sum(r => r.YamlFacts) == 73760 &&
            pass.Routes.Count == 32 && pass.Providers.Count == 32 && pass.Routes.Peak == 1 && pass.Providers.Peak == 1 &&
            pass.Routes.ActiveAtEnd == 0 && pass.Providers.ActiveAtEnd == 0, "combined_pass_accounting");
    }
    private static JsonElement Runtime() => JsonSerializer.SerializeToElement(new {
        version = Environment.Version.ToString(), framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
        architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
        server_gc = GCSettings.IsServerGC, latency = GCSettings.LatencyMode.ToString(), processors = Environment.ProcessorCount,
        stopwatch_frequency = Stopwatch.Frequency, stopwatch_high_resolution = Stopwatch.IsHighResolution,
        options = Environment.GetEnvironmentVariables().Cast<System.Collections.DictionaryEntry>()
            .Where(e => ((string)e.Key).StartsWith("DOTNET_", StringComparison.OrdinalIgnoreCase) ||
                        ((string)e.Key).StartsWith("COMPlus_", StringComparison.OrdinalIgnoreCase))
            .OrderBy(e => (string)e.Key, StringComparer.Ordinal).ToDictionary(e => (string)e.Key, e => (string?)e.Value)
    });

    private static int Child(ProjectServicePaths paths, Binding binding, D.Spec[] specs)
    {
        var output = Env("RESDB_COST_OUTPUT"); var nonce = Env("RESDB_COST_NONCE");
        var ordinal = int.Parse(Env("RESDB_COMBINED_ORDINAL"), CultureInfo.InvariantCulture);
        var variant = binding.Variants.Single(v => v.Role == Env("RESDB_COMBINED_ROLE"));
        Require(FileHash(Assembly.GetExecutingAssembly().Location) == variant.AssemblySha256, "combined_actual_assembly");
        D.AssertGeneratedRoot(paths, binding.Corpus); D.CheckCorpus(binding.Corpus, specs);
        using var process = Process.GetCurrentProcess();
        Write(output + ".started.json", new { nonce, pid = Environment.ProcessId, start_utc_ticks = process.StartTime.ToUniversalTime().Ticks });
        using var cancellation = new CancellationTokenSource();
        using var timer = new Timer(_ => { if (File.Exists(Env("RESDB_COST_CANCEL")) || Remaining() < 5000)
            try { cancellation.Cancel(); } catch (ObjectDisposedException) { } }, null, 0, 50);
        var runtime = Runtime();
        var warmup = D.Execute(paths, binding.Corpus, specs, "P1", 1, "warmup", cancellation.Token);
        ValidatePass(warmup, specs); D.CheckCorpus(binding.Corpus, specs);
        var traversals = new D.Pass[16];
        var cpu = process.TotalProcessorTime; var allocation = GC.GetTotalAllocatedBytes(true);
        var g0 = GC.CollectionCount(0); var g1 = GC.CollectionCount(1); var g2 = GC.CollectionCount(2);
        var pause = GC.GetTotalPauseDuration(); var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < traversals.Length; index++)
        {
            cancellation.Token.ThrowIfCancellationRequested();
            traversals[index] = D.Execute(paths, binding.Corpus, specs, "P1", 1, $"measured-{index:D2}", cancellation.Token);
            ValidatePass(traversals[index], specs);
        }
        var end = Stopwatch.GetTimestamp();
        var totals = new Totals(end - start, (process.TotalProcessorTime - cpu).TotalMilliseconds,
            GC.GetTotalAllocatedBytes(true) - allocation, GC.CollectionCount(0) - g0, GC.CollectionCount(1) - g1,
            GC.CollectionCount(2) - g2, (GC.GetTotalPauseDuration() - pause).TotalMilliseconds);
        D.CheckCorpus(binding.Corpus, specs); cancellation.Token.ThrowIfCancellationRequested();
        Write(output, new Observation(ordinal, (ordinal + 1) / 2, variant.Role, 1, nonce, Environment.ProcessId,
            process.StartTime.ToUniversalTime().Ticks, CorpusDigest, variant, runtime, start, end, warmup, traversals, totals, true));
        return 0;
    }

    private static string[] Order() => new[] { "baseline", "candidate", "candidate", "baseline", "baseline", "candidate" };
    private static void Admit(Observation observation, int ordinal, string nonce, Variant variant, D.Spec[] specs, JsonElement runtime)
    {
        Require(observation.Ordinal == ordinal && observation.Round == (ordinal + 1) / 2 &&
            observation.Role == Order()[ordinal - 1] && observation.Role == variant.Role && observation.Width == 1 &&
            observation.Nonce == nonce && observation.InputSha256 == CorpusDigest && observation.Variant == variant &&
            observation.Joined && observation.ProcessId > 0 && observation.ProcessStartUtcTicks > 0 &&
            observation.MeasuredEndTicks > observation.MeasuredStartTicks && observation.Traversals.Length == 16 &&
            observation.Aggregate.WallTicks == observation.MeasuredEndTicks - observation.MeasuredStartTicks &&
            observation.Aggregate.AllocatedBytes > 0 && observation.Aggregate.CpuMilliseconds >= 0 &&
            ProviderTemporaryStateContractTests.MetadataEqual(observation.Runtime, runtime), "combined_observation_binding");
        ValidatePass(observation.Warmup, specs);
        foreach (var pass in observation.Traversals) ValidatePass(pass, specs);
    }

    private static void Evaluate(ProjectServicePaths paths, string evidence, Binding binding, D.Spec[] specs)
    {
        var observations = new List<Observation>(6); var runtime = Runtime();
        foreach (var variant in binding.Variants) Require(FileHash(variant.Assembly) == variant.AssemblySha256, "combined_build_drift");
        Write(Path.Combine(evidence, "final-admission.json"), new { binding, order = Order(), expected_children = 6,
            warmup = 1, measured = 16, width = 1, measured_facts_per_child = 1180160, measured_facts_total = 7080960,
            measured_scope = "Unchanged complete P1 locked read/hash/prefix/decode/envelope/syntax/reference/Fact batching/bounded validating receiver, existing phase instrumentation and in-window semantic/accounting checks. No meta extraction, Bridge/queue/SQLite/Writer/publication. Corpus scans and output writes outside outer window.",
            limitations = "Generated warm/uncontrolled filesystem cache; background load uncontrolled. Existing P1 per-traversal process/phase/memory observation overhead retained identically. No tracing, no new per-scalar timers, no causal GC attribution, representative or Full Rebuild claim." });
        foreach (var (role, index) in Order().Select((role, index) => (role, index)))
        {
            Require(Remaining() > 7000, "combined_deadline_before_child");
            var variant = binding.Variants.Single(v => v.Role == role);
            var prefix = Path.Combine(evidence, $"observation-{index + 1:D2}"); var nonce = Guid.NewGuid().ToString("N");
            var childEnvironment = new Dictionary<string, string> { ["RESDB_COST_OUTPUT"] = prefix + ".json",
                ["RESDB_COST_CANCEL"] = prefix + ".cancel", ["RESDB_COST_NONCE"] = nonce,
                ["RESDB_COMBINED_ROLE"] = role, ["RESDB_COMBINED_ORDINAL"] = (index + 1).ToString(CultureInfo.InvariantCulture) };
            ProviderCostAttributionContractTests.RunOwned("dotnet", new[] { variant.Assembly, "provider-combined-child", "--project-root",
                paths.ProjectRoot, "--run-id", Path.GetFileName(paths.RunRoot) + $"-{index + 1:D2}" }, prefix, childEnvironment, null,
                durableAdmission: true);
            var observation = JsonSerializer.Deserialize<Observation>(File.ReadAllBytes(prefix + ".json"))!;
            using var started = JsonDocument.Parse(File.ReadAllBytes(prefix + ".json.started.json"));
            Require(started.RootElement.GetProperty("nonce").GetString() == nonce &&
                started.RootElement.GetProperty("pid").GetInt32() == observation.ProcessId &&
                started.RootElement.GetProperty("start_utc_ticks").GetInt64() == observation.ProcessStartUtcTicks, "combined_owner_binding");
            Admit(observation, index + 1, nonce, variant, specs, runtime); observations.Add(observation);
            Console.WriteLine($"PROVIDER_COMBINED|{index + 1}|{role}|wall_ms={observation.Aggregate.WallTicks * 1000d / Stopwatch.Frequency:F3}");
        }
        Require(observations.Count == 6 && observations.Select(o => (o.ProcessId, o.ProcessStartUtcTicks)).Distinct().Count() == 6 &&
            observations.Sum(o => o.Traversals.Sum(p => p.Resources.Sum(r => r.YamlFacts))) == 7080960, "combined_final_inventory");
        var allocationPairs = Enumerable.Range(1, 3).Select(round => {
            var old = observations.Single(o => o.Round == round && o.Role == "baseline").Aggregate.AllocatedBytes;
            var current = observations.Single(o => o.Round == round && o.Role == "candidate").Aggregate.AllocatedBytes;
            return new { round, baseline = old, candidate = current, delta = current - old, relative_change = (double)(current - old) / old };
        }).ToArray();
        Write(Path.Combine(evidence, "comparison.json"), new { schema = "provider-combined-cost-v1", complete = true,
            functional_verdict = "PASS", evidence_status = "WARNING", observations,
            allocation = new { pairs = allocationPairs, consistent_reduction = allocationPairs.All(p => p.delta < 0) },
            cpu = Direction(observations, o => o.Aggregate.CpuMilliseconds / 1000),
            wall = Direction(observations, o => o.Aggregate.WallTicks / (double)Stopwatch.Frequency),
            gc = observations.Select(o => new { o.Ordinal, o.Role, o.Aggregate.Gen0, o.Aggregate.Gen1, o.Aggregate.Gen2, o.Aggregate.GcPauseMilliseconds }),
            gc_interpretation = "Descriptive absolute observations only, no causal inference or percent from zero.", retention = "User/Planner decision pending; no production or delivery change." });
        // Primary raw observations and comparison are durable before adjacent tests.
        Require(Remaining() > 5000, "combined_adjacent_deadline");
        Write(Path.Combine(evidence, "adjacent-start.json"), new { expected = 9 });
        var adjacentPaths = new ProjectServicePaths(paths.ProjectRoot, Path.GetFileName(paths.RunRoot) + "-adjacent");
        Directory.CreateDirectory(adjacentPaths.RunRoot);
        var adjacent = IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused(adjacentPaths);
        Write(Path.Combine(evidence, "adjacent.json"), new { expected = 9, actual = adjacent.Count, results = adjacent });
        Require(adjacent.Count == 9 && adjacent.All(r => r.Passed), "combined_adjacent_failure");
    }
    private static object Direction(List<Observation> observations, Func<Observation, double> metric)
    {
        var old = observations.Where(o => o.Role == "baseline").Select(metric).ToArray();
        var current = observations.Where(o => o.Role == "candidate").Select(metric).ToArray();
        var pairs = Enumerable.Range(1, 3).Select(round => {
            var a = metric(observations.Single(o => o.Round == round && o.Role == "baseline"));
            var b = metric(observations.Single(o => o.Round == round && o.Role == "candidate"));
            return new { round, baseline_seconds = a, candidate_seconds = b, relative_change = (b - a) / a };
        }).ToArray();
        var oldRange = Range(old); var currentRange = Range(current); var change = (Median(current) - Median(old)) / Median(old);
        var direction = pairs.All(p => p.relative_change < 0) ? "IMPROVEMENT" : pairs.All(p => p.relative_change > 0) ? "REGRESSION" : "INCONCLUSIVE";
        var valid = old.Concat(current).All(v => v >= 1) && Math.Max(oldRange, currentRange) <= .10 &&
            Math.Abs(change) > .03 && Math.Abs(change) > 2 * Math.Max(oldRange, currentRange);
        return new { baseline_seconds = old, candidate_seconds = current, pairs, baseline_median = Median(old), candidate_median = Median(current),
            baseline_relative_range = oldRange, candidate_relative_range = currentRange, median_relative_change = change,
            verdict = valid ? direction : "INCONCLUSIVE", threshold = "all windows >=1s; all 3 paired signs agree; ranges<=10%; |median change|>3% and >2*largest range" };
    }

    private static void Checks(ProjectServicePaths paths, string evidence, Binding binding, D.Spec[] specs)
    {
        var checks = new List<string>(); ProviderTemporaryStateContractTests.ComparatorChecks(checks);
        Require(ProviderCostOwnershipContractTests.Run(paths) == 0, "combined_ownership_checks"); checks.Add("owned_child_9_checks");
        // Construct from independent generator expectations, never parse/measure an additional corpus pass.
        var resources = specs.Select(s => new D.Resource(s.Name, s.Guid, s.SourceSha256, s.MetaSha256, s.YamlFacts, s.YamlDigest, 0, null, "completed")).ToArray();
        var overlap = new D.Overlap(1, 0, 32, 1, 1, 0, Array.Empty<D.Interval>());
        var metrics = new D.Metrics(1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        var pass = new D.Pass(metrics, resources, overlap, overlap, 0, 0, null, null, null, null, true, 32, null);
        var runtime = Runtime(); var variant = binding.Variants.Single(v => v.Role == "baseline");
        var observation = new Observation(1, 1, "baseline", 1, "fake-nonce", 1, 1, CorpusDigest, variant, runtime,
            1, 3, pass, Enumerable.Repeat(pass, 16).ToArray(), new Totals(2, 1, 1, 0, 0, 0, 0), true);
        Admit(observation, 1, "fake-nonce", variant, specs, runtime); checks.Add("complete_inventory_accepts");
        void Reject(string name, Action action) { try { action(); } catch (InvalidOperationException) { checks.Add(name); return; } throw new InvalidOperationException("mutation_accepted:" + name); }
        foreach (var (name, changed) in new (string, Observation)[] {
            ("incomplete_traversals", observation with { Traversals = new[] { pass } }),
            ("incorrect_corpus", observation with { InputSha256 = "changed" }),
            ("wrong_ordinal", observation with { Ordinal = 2 }), ("wrong_round", observation with { Round = 2 }),
            ("wrong_width", observation with { Width = 2 }), ("wrong_variant", observation with { Variant = variant with { ConsumerSha256 = "changed" } }),
            ("wrong_role", observation with { Role = "candidate" }), ("not_joined", observation with { Joined = false }),
            ("wrong_runtime", observation with { Runtime = JsonSerializer.SerializeToElement(new { changed = true }) }) })
            Reject(name, () => Admit(changed, 1, "fake-nonce", variant, specs, runtime));
        foreach (var (name, changed) in new (string, D.Resource)[] {
            ("multiplicity", resources[0] with { YamlFacts = resources[0].YamlFacts + 1 }),
            ("semantic_digest", resources[0] with { YamlDigest = "changed" }),
            ("source_guid", resources[0] with { Guid = "changed" }), ("source_content", resources[0] with { SourceSha256 = "changed" }),
            ("meta_provenance", resources[0] with { MetaSha256 = "changed" }), ("terminal", resources[0] with { Terminal = "failed" }) })
        {
            var changedResources = resources.ToArray(); changedResources[0] = changed;
            Reject(name, () => ValidatePass(pass with { Resources = changedResources }, specs));
        }
        Reject("incomplete_resource_count", () => ValidatePass(pass with { CompletedResources = 31 }, specs));
        // Each complete semantic field participates in the very serialization used by D.Digest.
        var semantic = new D.Semantic("s", "t", "serialized_reference", "Assets/a", "unity_yaml_v1", 1, 2, 3, false, "root.r", 4, 5, 6, 7);
        var original = JsonSerializer.SerializeToElement(semantic);
        foreach (var property in original.EnumerateObject())
        {
            var fields = original.EnumerateObject().ToDictionary(p => p.Name, p => (object?)p.Value.Clone());
            fields[property.Name] = property.Value.ValueKind == JsonValueKind.Null ? "changed" : null;
            Require(Hash(JsonSerializer.SerializeToUtf8Bytes(fields)) != Hash(JsonSerializer.SerializeToUtf8Bytes(semantic)), "semantic_field_not_bound:" + property.Name);
            checks.Add("semantic_field_" + property.Name);
        }
        D.CheckCorpus(binding.Corpus, specs);
        Write(Path.Combine(evidence, "checks.json"), new { complete = true, checks, comparer_checks = 12, ownership_checks = 9,
            fake_observations_only = true, measured_children_started = 0 });
    }
    private static double Median(double[] values) => values.Order().ElementAt(values.Length / 2);
    private static double Range(double[] values) => (values.Max() - values.Min()) / Median(values);
    private static long Remaining() => long.Parse(Env("RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS"), CultureInfo.InvariantCulture) - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static string FileHash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(); }
    private static string Env(string name) => Environment.GetEnvironmentVariable(name) ?? throw new InvalidOperationException("missing:" + name);
    private static void Require(bool value, string reason) { if (!value) throw new InvalidOperationException(reason); }
    private static void Write(string path, object value)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        JsonSerializer.Serialize(stream, value, Json);
    }
}
#endif
