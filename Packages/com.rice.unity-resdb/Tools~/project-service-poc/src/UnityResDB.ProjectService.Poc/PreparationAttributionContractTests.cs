#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Stable = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

// Aggregate synchronous profiling only. Nested presence spans overlap Inventory validation;
// helpers, receiver and profiler overhead are intentionally not subtracted from observations.
internal sealed class PreparationAttributionProfile
{
    [ThreadStatic] internal static PreparationAttributionProfile? Active;
    internal sealed record Cost(string Name, long Count, long Ticks, long AllocatedThreadBytes);
    private readonly Dictionary<string, Cost> costs = new(StringComparer.Ordinal);
    internal static IDisposable? Start(string name) => Active == null ? null : new Scope(Active, name);
    internal Cost[] Capture() => costs.Values.OrderBy(value => value.Name, StringComparer.Ordinal).ToArray();
    private sealed class Scope(PreparationAttributionProfile owner, string name) : IDisposable
    {
        private readonly long started = Stopwatch.GetTimestamp();
        private readonly long bytes = GC.GetAllocatedBytesForCurrentThread();
        private bool stopped;
        public void Dispose()
        {
            if (stopped) return;
            stopped = true;
            var elapsed = Stopwatch.GetTimestamp() - started;
            var allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
            owner.costs.TryGetValue(name, out var old);
            owner.costs[name] = new(name, (old?.Count ?? 0) + 1, (old?.Ticks ?? 0) + elapsed,
                (old?.AllocatedThreadBytes ?? 0) + allocated);
        }
    }
}

internal static class PreparationAttributionContractTests
{
    private static readonly string[] Families = { "simple", "external", "unknown", "buffer-boundaries", "large" };
    private static readonly string[] Modes = { "production", "buffer-65536", "buffer-4096", "buffer-1024" };
    private static readonly string[] ObservationNames = {
        "observation_mixed_canonical_projection_single_reads", "observation_missing_conflict_overflow_before_source",
        "observation_direct_missing_orphan_independent_checks", "observation_pre_inventory_identity_drift",
        "observation_post_inventory_identity_drift", "observation_meta_content_stability", "observation_source_content_stability",
        "observation_root_exclusion_rejection", "observation_reparse_boundary", "observation_cancel_and_read_failure",
        "observation_malformed_meta_fail_closed", "observation_production_routes_terminal_cleanup" };
    private static readonly string[] PrimaryNames = Families.Concat(new[] { "meta_changed_boundaries" }).Concat(ObservationNames).ToArray();
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private const string TargetGuid = "91000000000000000000000000000999";
    private sealed record Spec(string Family, string Name, string Guid, byte[] Source, byte[] Meta,
        string ResourceClass, ManifestExternalObjectProjection[] External);
    private sealed record Result(string Name, bool Passed);
    private sealed record Sample(string Family, string Mode, int Repetition, long InventoryTicks,
        long InventoryAllocatedThreadBytes, long PreparationTicks, long PreparationAllocatedThreadBytes,
        long MetaReadBytes, long SourceReadBytes, int Records, ManifestPreparationCost Preparation,
        PreparationAttributionProfile.Cost[] Groups);

    public static int Run(ProjectServicePaths paths)
    {
        var operation = Env("RESDB_PREPARATION_ATTRIBUTION_OPERATION");
        var baseline = operation == "CollectBaseline";
        var specs = Generate();
        var manifest = specs.Select(value => new { value.Family, value.Name, value.Guid,
            source_bytes = value.Source.Length, source_sha256 = Hash(value.Source),
            meta_bytes = value.Meta.Length, meta_sha256 = Hash(value.Meta), value.ResourceClass,
            expected_external_objects = value.External }).ToArray();
        var protocol = new { schema = "preparation-attribution-protocol-v1", seed = 111,
            families = Families, modes = Modes, pairs_per_family = 8, primary_names = PrimaryNames,
            observation_cases = 12, adjacent_cases = 9, maximum_file_bytes = 1_048_576, maximum_corpus_bytes = 16_777_216,
            warmup_repetitions = 1, retained_repetitions = 5,
            order = "family ordinal; warm all four modes before rounds; round r=1..5 mode[(position+r-1)%4]; source filename ordinal",
            allocation_scope = "GC.GetAllocatedBytesForCurrentThread synchronous work; Inventory separate; preparation Publish includes instrumentation, read receiver and persistence/readback; excludes generation, expectations, assertions and cleanup",
            grouped_scope = "inventory_validation includes nested presence_reparse; presence_reparse also covers independent read-start; meta_acquisition includes lease acquisition, fingerprint and captured content; meta_decode_parse_projection includes conflict check, parsing, lease validation, SHA256 and projection; source_prefix_classification includes source fingerprint; groups are nested within collection, not additive with it",
            remainder = "collection remainder includes iterator/order/record construction/meta fingerprint/lease disposal and profiler bookkeeping; meta decode/parse/project are inseparable here; final readback assertions are outside measurement",
            limits = "Warm generated diagnostics, no real-project share, cold-disk, continuous peak or speedup claim; no sample removals or timing retries",
            baseline_invocation = "pwsh -NoLogo -NoProfile -NonInteractive -File Packages/com.rice.unity-resdb/Tools~/project-service-poc/scripts/Run-Contract-Tests.ps1 -Selector focused-preparation-attribution -PreparationAttributionOperation CollectBaseline -RunId task111-baseline -HardTimeoutSeconds 600" };
        Require(specs.Count == 40 && specs.Sum(value => value.Source.Length + value.Meta.Length) <= 16_777_216 &&
            specs.All(value => value.Source.Length <= 1_048_576 && value.Meta.Length <= 1_048_576), "corpus_bounds");
        var inputHash = Hash(JsonSerializer.SerializeToUtf8Bytes(manifest));
        var protocolHash = Hash(JsonSerializer.SerializeToUtf8Bytes(protocol));
        JsonElement? old = null;
        var baselineHash = Environment.GetEnvironmentVariable("RESDB_PREPARATION_ATTRIBUTION_BASELINE_SHA256");
        if (!baseline)
        {
            var bytes = File.ReadAllBytes(Env("RESDB_PREPARATION_ATTRIBUTION_BASELINE_PATH"));
            Require(Hash(bytes) == baselineHash, "baseline_hash");
            old = JsonSerializer.Deserialize<JsonElement>(bytes);
            Require(old.Value.GetProperty("complete").GetBoolean() &&
                old.Value.GetProperty("operation").GetString() == "CollectBaseline" &&
                old.Value.GetProperty("input_sha256").GetString() == inputHash &&
                old.Value.GetProperty("protocol_sha256").GetString() == protocolHash, "baseline_protocol_inputs");
        }
        var samples = new List<Sample>(); var results = new List<Result>();
        var primarySaved = false;
        void Save(bool complete) => Write(paths, "primary", new {
            schema = "unity-resdb-preparation-attribution-primary-v1", operation, complete,
            run_id = Path.GetFileName(paths.RunRoot), repository_identity = Env("PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY"),
            source_snapshot_sha256 = Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256 = Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256 = Env("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
            harness_graph_sha256 = Env("RESDB_PARSE_PREPARATION_HARNESS_GRAPH_SHA256"),
            production_graph_sha256 = Env("RESDB_PARSE_PREPARATION_PRODUCTION_GRAPH_SHA256"),
            baseline_sha256 = baselineHash, baseline_source_sha256 = old?.GetProperty("source_snapshot_sha256").GetString(),
            baseline_harness_graph_sha256 = old?.GetProperty("harness_graph_sha256").GetString(),
            baseline_production_graph_sha256 = old?.GetProperty("production_graph_sha256").GetString(),
            input_sha256 = inputHash, protocol_sha256 = protocolHash, protocol, manifest,
            expected_count = 18, results, stopwatch_frequency = Stopwatch.Frequency, samples,
            distributions = samples.GroupBy(value => (value.Family, value.Mode)).Select(group => new {
                group.Key.Family, group.Key.Mode, sample_count = group.Count(),
                preparation_ticks = Distribution(group.Select(value => value.PreparationTicks)),
                preparation_allocated_thread_bytes = Distribution(group.Select(value => value.PreparationAllocatedThreadBytes)),
                inventory_ticks = Distribution(group.Select(value => value.InventoryTicks)),
                grouped = group.SelectMany(value => value.Groups).GroupBy(value => value.Name).Select(values => new {
                    name = values.Key, ticks = Distribution(values.Select(value => value.Ticks)),
                    allocated_thread_bytes = Distribution(values.Select(value => value.AllocatedThreadBytes)) }) }),
            total_input_bytes = specs.Sum(value => value.Source.Length + value.Meta.Length) });
        try
        {
            var invocation = 0;
            foreach (var family in Families)
            {
                var selected = specs.Where(value => value.Family == family).OrderBy(value => value.Name, StringComparer.Ordinal).ToArray();
                var root = paths.CreateCaseRoot("attribution-" + family); Directory.CreateDirectory(root);
                foreach (var spec in selected)
                {
                    File.WriteAllBytes(Path.Combine(root, spec.Name), spec.Source);
                    File.WriteAllBytes(Path.Combine(root, spec.Name + ".meta"), spec.Meta);
                }
                foreach (var mode in Modes) _ = Measure(paths, root, selected, mode, 0, ++invocation);
                for (var round = 1; round <= 5; round++)
                for (var position = 0; position < Modes.Length; position++)
                    samples.Add(Measure(paths, root, selected, Modes[(position + round - 1) % Modes.Length], round, ++invocation));
                results.Add(new(family, true)); Save(false);
                Console.WriteLine("PREPARATION_ATTRIBUTION_FAMILY|" + family + "|20");
            }
            Boundaries(); results.Add(new("meta_changed_boundaries", true));
            var observationResults = ManifestObservationReuseContractTests.RunFocused(paths);
            Require(observationResults.Select(value => value.Name).SequenceEqual(ObservationNames), "frozen_observation_names");
            foreach (var result in observationResults)
            {
                results.Add(new(result.Name, result.Passed));
                Require(result.Passed, result.Name + ": " + result.Difference);
            }
            Require(results.Count == 18 && samples.Count == 100 && results.Select(value => value.Name).SequenceEqual(PrimaryNames), "primary_counts");
            Save(true); primarySaved = true;
            if (baseline) return 0;
            var adjacent = ManifestPreparationCostContractTests.RunFocused(paths);
            Write(paths, "adjacent", new { schema = "unity-resdb-preparation-attribution-adjacent-v1",
                complete = adjacent.Count == 9 && adjacent.All(value => value.Passed), results = adjacent });
            Require(adjacent.Count == 9 && adjacent.All(value => value.Passed), "adjacent: " +
                string.Join(";", adjacent.Where(value => !value.Passed).Select(value => value.Difference)));
            Console.WriteLine("PREPARATION_ATTRIBUTION_PRIMARY|18/18; samples=100; adjacent=9/9");
            return 0;
        }
        catch (Exception error) { if (!primarySaved) Save(false); Console.Error.WriteLine(error); return 1; }
        finally { Stable.MetaYamlAdapter.HarnessDecodingBufferSize.Value = null; PreparationAttributionProfile.Active = null; }
    }

    private static Sample Measure(ProjectServicePaths paths, string root, Spec[] specs, string mode, int round, int invocation)
    {
        var stamp = new string('b', 64);
        var sourceRoot = new ProductionSourceRoot(new("Assets", ManifestRootKind.Assets, stamp),
            new("Assets", root, ManifestRootKind.Assets, stamp, SyntheticFixture: true));
        var roots = new[] { sourceRoot }; var matcher = new ProductionExcludeMatcher(Array.Empty<string>());
        var binding = SourceEpochKernel.FreezeBindingForIntegration(new(new[] { "Assets" }, Array.Empty<string>(),
            SourceEpochPathComparison.OrdinalIgnoreCase, "coverage_policy", "coverage_profile", new string('a', 64)));
        var inventorySource = new SourceEpochProductionInventory(roots, matcher, NullSourceEpochProductionObserver.Instance);
        var beforeBytes = GC.GetAllocatedBytesForCurrentThread(); var before = Stopwatch.GetTimestamp();
        var captureTask = inventorySource.CaptureAsync(binding, CancellationToken.None);
        var inventory = captureTask.Result;
        var inventoryTicks = Stopwatch.GetTimestamp() - before;
        var inventoryBytes = GC.GetAllocatedBytesForCurrentThread() - beforeBytes;
        Require(captureTask.IsCompletedSuccessfully, "inventory_synchronous_scope");
        Require(inventory.SourceContentBytesRead == 0 && inventory.MetaContentBytesRead == 0 && inventory.Entries.Count == specs.Length,
            "one_zero_content_inventory");
        var expected = specs.Select(spec => Expected(spec, root, inventory)).ToArray();
        var destination = paths.CreateCaseRoot("attribution-snapshot-" + invocation);
        var profile = new PreparationAttributionProfile(); var preparation = new ManifestPreparationMeasurement(true);
        long metaBytes = 0, sourceBytes = 0; var metaReads = 0; var sourceReads = 0;
        void Read(ProductionManifestReadObservation value)
        {
            if (value.ContentKind == "meta") { metaBytes += value.BytesRead; metaReads++; }
            else { sourceBytes += value.BytesRead; sourceReads++; }
        }
        Stable.MetaYamlAdapter.HarnessDecodingBufferSize.Value = mode == "production" ? null : int.Parse(mode[7..], System.Globalization.CultureInfo.InvariantCulture);
        ReconcileManifestSnapshot snapshot; long ticks; long allocated;
        try
        {
            PreparationAttributionProfile.Active = profile;
            beforeBytes = GC.GetAllocatedBytesForCurrentThread(); before = Stopwatch.GetTimestamp();
            snapshot = ReconcileManifestStore.Publish(paths, destination, new ManifestScopeDescriptor(new string('a', 64), new[] { sourceRoot.Scope }),
                ProductionManifestScanner.EnumerateFromInventory(inventory.Entries, roots, matcher, CancellationToken.None, Read),
                IndexWorkerProcess.ManifestOptions, preparation);
            ticks = Stopwatch.GetTimestamp() - before; allocated = GC.GetAllocatedBytesForCurrentThread() - beforeBytes;
        }
        finally { PreparationAttributionProfile.Active = null; Stable.MetaYamlAdapter.HarnessDecodingBufferSize.Value = null; }
        var cost = preparation.Capture(); cost.Validate(Stopwatch.Frequency, true);
        var actual = File.ReadLines(snapshot.RecordsPath).Select(line => JsonSerializer.Deserialize<ManifestRecord>(line, ProjectServiceJson.CanonicalOptions)!).ToArray();
        Require(Canonical(actual) == Canonical(expected) && snapshot.Descriptor.RecordCount == specs.Length, "independent_persisted_records");
        Require(metaReads == specs.Length && metaBytes == specs.Sum(value => (long)value.Meta.Length) &&
            sourceReads == specs.Count(value => value.Name.EndsWith(".asset", StringComparison.Ordinal)) &&
            sourceBytes == specs.Where(value => value.Name.EndsWith(".asset", StringComparison.Ordinal)).Sum(value => (long)Math.Min(value.Source.Length, Stable.StableResourceClassPolicy.BinaryEvidencePrefixBytes)), "content_read_accounting");
        var groups = profile.Capture();
        Require(groups.Single(value => value.Name == "inventory_validation").Count == specs.Length * 2 &&
            groups.Single(value => value.Name == "presence_reparse").Count == specs.Length * 3 &&
            groups.Single(value => value.Name == "meta_acquisition").Count == specs.Length &&
            groups.Single(value => value.Name == "meta_decode_parse_projection").Count == specs.Length &&
            groups.Single(value => value.Name == "path_resolution").Count == specs.Length &&
            groups.Single(value => value.Name == "source_prefix_classification").Count == specs.Length,
            "required_independent_observations");
        return new(specs[0].Family, mode, round, inventoryTicks, inventoryBytes, ticks, allocated,
            metaBytes, sourceBytes, specs.Length, cost, groups);
    }

    private static ManifestRecord Expected(Spec spec, string root, SourceEpochInventoryCapture inventory)
    {
        var source = new FileInfo(Path.Combine(root, spec.Name)); var meta = new FileInfo(source.FullName + ".meta");
        var entry = inventory.Entries.Single(value => value.LogicalPath == "Assets/" + spec.Name);
        return new("Assets/" + spec.Name, "Assets", spec.Guid, spec.ResourceClass, ManifestRecordState.Indexed,
            new(source.Length, source.LastWriteTimeUtc.Ticks, null), new(meta.Length, meta.LastWriteTimeUtc.Ticks, null),
            MetaProjection: new(spec.Guid, Hash(spec.Meta), spec.Meta.Length, spec.External,
                Stable.StrongIdentityEvidence.ComputeDigest(entry.MetaIdentity!)));
    }

    private static List<Spec> Generate()
    {
        var specs = new List<Spec>(); var id = 0;
        var boundaries = new[] { 1023, 1024, 1025, 4095, 4096, 4097, 65535, 65537 };
        foreach (var family in Families)
        for (var file = 0; file < 8; file++)
        {
            var guid = (++id).ToString("x32");
            var suffix = file % 3 == 0 ? ".cs" : file % 3 == 1 ? ".asset" : ".custom";
            var source = Utf8.GetBytes(suffix == ".asset" ? "%YAML 1.1\n--- !u!1 &1\nGameObject:\n  m_Name: generated\n" : "generated ordinary content\n");
            var text = "fileFormatVersion: 2\nguid: " + guid + "\n";
            var external = Array.Empty<ManifestExternalObjectProjection>();
            if (family == "external")
            {
                var second = "    second: {fileID: 2100000, guid: " + TargetGuid + ", type: 2}";
                text += "NativeFormatImporter:\n  externalObjects:\n  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: Material\n" + second + "\n";
                external = new[] { new ManifestExternalObjectProjection(TargetGuid, 2100000, 2,
                    "UnityEngine:Material", "UnityEngine.CoreModule", "Material", 9, second.IndexOf(TargetGuid, StringComparison.Ordinal) + 1) };
            }
            if (family == "unknown")
            {
                text += "UnknownImporter:\n  nodes:\n";
                for (var node = 0; node < 128; node++) text += "  - name: 雪😀" + node + "\n    values: {x: 1, y: [2, 3, 4]}\n";
            }
            if (family is "buffer-boundaries" or "large")
            {
                text += "UnknownImporter:\n  padding: ";
                var size = family == "large" ? 262144 : boundaries[file];
                text += new string('x', size - Utf8.GetByteCount(text) - Utf8.GetByteCount("雪😀\n")) + "雪😀\n";
                Require(Utf8.GetByteCount(text) == size, "generated_exact_boundary");
            }
            specs.Add(new(family, family + "-" + file.ToString("D2") + suffix, guid, source, Utf8.GetBytes(text),
                suffix == ".asset" ? "yaml_candidate" : suffix == ".cs" ? "code_target" : "opaque", external));
        }
        return specs;
    }

    private static void Boundaries()
    {
        var valid = "fileFormatVersion: 2\nguid: " + new string('a', 32) + "\n";
        var cases = new (string Name, byte[] Bytes, bool Success)[] {
            ("tiny", Utf8.GetBytes("guid: " + new string('a', 32)), true),
            ("empty", Array.Empty<byte>(), false), ("truncated", Utf8.GetBytes(valid + "Importer: ["), false),
            ("invalid_utf8", Utf8.GetBytes(valid + "Importer: ").Concat(new byte[] { 0xc3, 0x28 }).ToArray(), false),
            ("utf8_bom", new byte[] { 0xef, 0xbb, 0xbf }.Concat(Utf8.GetBytes(valid)).ToArray(), true),
            ("utf16_bom", new byte[] { 0xff, 0xfe }.Concat(Utf8.GetBytes(valid)).ToArray(), false),
            ("utf32_bom", new byte[] { 0, 0, 0xfe, 0xff }.Concat(Utf8.GetBytes(valid)).ToArray(), false),
            ("truncated_utf8", Utf8.GetBytes(valid + "Importer: ").Concat(new byte[] { 0xf0, 0x9f }).ToArray(), false),
            ("duplicate", Utf8.GetBytes(valid + "guid: " + new string('b', 32) + "\n"), false),
            ("alias", Utf8.GetBytes(valid + "Importer: {x: &a 1, y: *a}\n"), false),
            ("merge", Utf8.GetBytes(valid + "Importer: {<<: {x: 1}}\n"), false),
            ("unicode_fragmented", Utf8.GetBytes(valid + "UnknownImporter:\n  text: '" + new string('x', 4093) + "雪😀'\n"), true)
        };
        foreach (var item in cases)
        {
            string? canonical = null;
            foreach (var size in new[] { 65536, 4096, 1024 })
            {
                Stable.MetaYamlAdapter.HarnessDecodingBufferSize.Value = size;
                using var stream = new FragmentedStream(item.Bytes);
                var result = new Stable.MetaYamlAdapter().Parse(stream);
                Require(stream.CanRead && result.Success == item.Success, "boundary_" + item.Name);
                var semantic = JsonSerializer.Serialize(new { result.Success, result.Outcome, result.Identity });
                canonical ??= semantic; Require(semantic == canonical, "boundary_mode_equivalence_" + item.Name);
                var memoryResult = new Stable.MetaYamlAdapter().Parse(new ReadOnlyMemory<byte>(item.Bytes));
                Require(JsonSerializer.Serialize(new { memoryResult.Success, memoryResult.Outcome, memoryResult.Identity }) == semantic,
                    "memory_entry_equivalence_" + item.Name);
            }
        }
        using (var stream = new FailingStream(Utf8.GetBytes(valid)))
        {
            var propagated = false;
            try { _ = new Stable.MetaYamlAdapter().Parse(stream); }
            catch (IOException error) { propagated = error.Message == "attribution_original_read_error"; }
            Require(propagated && stream.CanRead, "caller_stream_ownership_original_io");
        }
        Stable.MetaYamlAdapter.HarnessDecodingBufferSize.Value = null;
    }

    private sealed class FragmentedStream(byte[] bytes) : MemoryStream(bytes, writable: false)
    {
        public override int Read(byte[] buffer, int offset, int count) => base.Read(buffer, offset, Math.Min(count, 1));
        public override int Read(Span<byte> buffer) => base.Read(buffer[..Math.Min(buffer.Length, 1)]);
    }
    private sealed class FailingStream(byte[] bytes) : MemoryStream(bytes, writable: false)
    {
        public override int Read(byte[] buffer, int offset, int count) => throw new IOException("attribution_original_read_error");
        public override int Read(Span<byte> buffer) => throw new IOException("attribution_original_read_error");
    }
    private static object Distribution(IEnumerable<long> values)
    { var sorted = values.Order().ToArray(); return new { minimum = sorted[0], median = sorted[sorted.Length / 2], maximum = sorted[^1] }; }
    private static string Canonical(object value) => JsonSerializer.Serialize(value, ProjectServiceJson.CanonicalOptions);
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static string Env(string name) => Environment.GetEnvironmentVariable(name) ?? throw new InvalidOperationException("missing_" + name);
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    private static void Write(ProjectServicePaths paths, string kind, object value) =>
        File.WriteAllBytes(Path.Combine(paths.RunRoot, "preparation-attribution-" + kind + ".json"), JsonSerializer.SerializeToUtf8Bytes(value));
}
#endif
