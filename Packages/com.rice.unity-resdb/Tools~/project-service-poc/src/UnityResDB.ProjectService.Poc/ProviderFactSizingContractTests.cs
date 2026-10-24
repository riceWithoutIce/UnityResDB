#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Provider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class ProviderFactSizingContractTests
{
    private sealed record Family(string Name, Provider.NormalizedReferenceFact[] Facts, int Iterations);
    private sealed record Cell(string Family, int Round, int PairPosition, string Implementation,
        int Iterations, long Checksum, long AllocatedBytes, long ElapsedTicks, double Seconds);
    private sealed class ThrowValue { }
    private sealed class ThrowConverter : JsonConverter<ThrowValue>
    {
        public override ThrowValue? Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => throw new NotSupportedException();
        public override void Write(Utf8JsonWriter writer, ThrowValue value, JsonSerializerOptions options)
        { writer.WriteStringValue("partial"); writer.Flush(); throw new InvalidDataException("sizing_serialization_probe"); }
    }

    internal static int Run(ProjectServicePaths paths)
    {
        var phase = Environment.GetEnvironmentVariable("RESDB_FACT_SIZING_PHASE") ?? throw new InvalidOperationException("sizing_phase_missing");
        Require(phase is "Evaluate" or "Accept", "sizing_phase_invalid");
        var families = new[] { MakeFamily("ordinary", 32, 65_536), MakeFamily("escaped", 32, 65_536), MakeFamily("long", 8, 4_096) };
        var checks = new List<string>();
        void Check(string name, Action action) { action(); checks.Add(name); Console.WriteLine("FACT_SIZING_CHECK|" + name + "|passed"); }
        var cells = new List<Cell>(18);
        object? adjacent = null;
        var reportPath = Path.Combine(paths.RunRoot, "provider-fact-sizing.json");
        paths.AssertOwned(reportPath);
        var status = "starting"; string? originalError = null; object? decision = null;
        try
        {
            Check("exact_codec_all_families_and_metadata", () => {
                using var counter = new Provider.ProviderFactByteCounter();
                foreach (var fact in families.SelectMany(family => family.Facts))
                {
                    var original = Provider.ProviderFactJson.SerializeFact(fact);
                    Require(counter.CountFact(fact) == original.Length && counter.Length == 0, "sizing_canonical_count");
                    Require(original.SequenceEqual(Provider.ProviderFactJson.SerializeFact(fact)), "sizing_actual_bytes_changed");
                }
            });
            Check("counter_reset_isolation_serialization_failure_and_checked_range", () => CounterRecovery(families));
            Check("builder_empty_flush_discard_oversize_and_isolation", () => BuilderReset(families));
            Check("observer_distinguishes_returned_bytes_from_count", () => {
                var kinds = new List<string>();
                Provider.ProviderFactJson.SerializationObserver.Value = kinds.Add;
                try
                {
                    using var counter = new Provider.ProviderFactByteCounter();
                    _ = counter.CountFact(families[0].Facts[0]);
                    _ = Provider.ProviderFactJson.SerializeFact(families[0].Facts[0]);
                    Require(kinds.SequenceEqual(new[] { "fact_count", "fact" }), "sizing_observer_meaning");
                }
                finally { Provider.ProviderFactJson.SerializationObserver.Value = null; }
            });
            Check("production_provider_bridge_writer_adjacent", () => adjacent = YamlFactLifecycleContractTests.RunSizingAdjacent(paths));
            if (phase == "Evaluate")
            {
                foreach (var family in families)
                {
                    using (var warmCounter = new Provider.ProviderFactByteCounter())
                        for (var index = 0; index < 256; index++)
                        {
                            var fact = family.Facts[index % family.Facts.Length];
                            Require(Provider.ProviderFactJson.SerializeFact(fact).Length == warmCounter.CountFact(fact), "sizing_warmup_equality");
                        }
                    for (var round = 0; round < 3; round++)
                    {
                        var order = round == 1 ? new[] { "candidate", "old" } : new[] { "old", "candidate" };
                        for (var position = 0; position < 2; position++)
                        {
                            Deadline();
                            var cell = Measure(family, round, position, order[position]);
                            cells.Add(cell);
                            // Preserve every finished fixed cell outside its measured region.
                            Save("evaluating", null);
                        }
                        Require(cells[^1].Checksum == cells[^2].Checksum && cells[^1].Iterations == cells[^2].Iterations, "sizing_pair_work_mismatch");
                    }
                }
                decision = Decide(families, cells);
            }
            else
            {
                var retainedPath = Environment.GetEnvironmentVariable("RESDB_FACT_SIZING_EVALUATION") ?? throw new InvalidOperationException("sizing_evaluation_missing");
                using var retained = JsonDocument.Parse(File.ReadAllBytes(retainedPath));
                Require(retained.RootElement.GetProperty("decision").GetProperty("retain").GetBoolean(), "sizing_accept_without_retention");
                decision = new { retain = true, disposition = "ACCEPT_INTEGRATION_ONLY", comparison_rerun = false,
                    evaluation_sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(retainedPath))).ToLowerInvariant() };
            }
            status = "complete";
            Save(status, null);
            Console.WriteLine("PROVIDER_FACT_SIZING|" + phase + "|complete");
            return 0;
        }
        catch (Exception error)
        {
            status = "failed"; originalError = error.ToString(); Save(status, originalError);
            Console.Error.WriteLine(error); return 1;
        }
        void Save(string state, string? error)
        {
            var artifact = new { schema = "provider-fact-sizing-v1", phase, status = state, complete = state == "complete", original_error = error,
                source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                repository_identity = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY"),
                harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                production_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
                helper_source_sha256 = Environment.GetEnvironmentVariable("RESDB_FACT_SIZING_HELPER_SHA256"),
                candidate_provider_assembly_sha256 = Environment.GetEnvironmentVariable("RESDB_FACT_SIZING_PROVIDER_SHA256"),
                framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                runtime_version = Environment.Version.ToString(), stopwatch_frequency = Stopwatch.Frequency,
                warmup_calls_per_implementation_per_family = 256, paired_round_order = new[] { "old/candidate", "candidate/old", "old/candidate" },
                families = families.Select(f => new { f.Name, input_count = f.Facts.Length, iterations_per_cell = f.Iterations,
                    input_canonical_sha256 = Convert.ToHexString(SHA256.HashData(Provider.ProviderFactJson.SerializeBatch(f.Facts))).ToLowerInvariant() }).ToArray(),
                checks, adjacent, cells, decision,
                allocation_method = "GC.GetAllocatedBytesForCurrentThread; synchronous same thread, including once-per-cell counter setup/disposal; no forced GC.",
                measurement_scope = "Actual old SerializeFact(fact).Length versus candidate CountFact using same Provider serializer/options; preconstructed immutable input; no output within loops.",
                limitation = "Generated warm sizing only. Serializer encoding/traversal/internal buffers remain; not complete Provider/Full Rebuild allocation, CPU, GC or representative speedup evidence." };
            var temporary = reportPath + ".tmp";
            File.WriteAllBytes(temporary, JsonSerializer.SerializeToUtf8Bytes(artifact, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporary, reportPath, true);
        }
    }

    private static Family MakeFamily(string name, int count, int iterations)
    {
        var facts = Enumerable.Range(0, count).Select(index => new Provider.NormalizedReferenceFact(
            "81000000000000000000000000000001", "81000000000000000000000000000002",
            (Provider.ReferenceRelation)(index % 5),
            new Provider.ProviderEvidence(name == "escaped" ? "Assets/雪\"\\\n😀\t.asset" : "Assets/generated.asset",
                index % 4 == 0 ? null : new Provider.SourceDocumentIdentity(index == 1 ? int.MaxValue : index,
                    index % 2 == 0 ? long.MinValue : long.MaxValue, index % 2 == 0 ? long.MaxValue : long.MinValue, index % 2 == 0),
                name == "long" ? new string((char)('a' + index), 8192) : name == "escaped" ? $"root.雪\"\\\n\r\t\b\f\u0001😀.{index}" : $"root.reference{index}",
                index % 2 == 0 ? 1 : long.MaxValue, index % 2 == 0 ? long.MaxValue : 1,
                index % 3 == 0 ? null : index % 2 == 0 ? long.MinValue : long.MaxValue,
                index % 3 == 0 ? null : index % 2 == 0 ? int.MinValue : int.MaxValue,
                name == "escaped" ? "unity_雪\"\\\u0000😀" : "unity_yaml_v1"))).ToArray();
        return new(name, facts, iterations);
    }

    private static Cell Measure(Family family, int round, int position, string implementation)
    {
        var allocatedStart = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        long checksum = 0;
        if (implementation == "candidate")
        {
            using var counter = new Provider.ProviderFactByteCounter();
            for (var index = 0; index < family.Iterations; index++) checksum += counter.CountFact(family.Facts[index % family.Facts.Length]);
        }
        else
        {
            for (var index = 0; index < family.Iterations; index++) checksum += Provider.ProviderFactJson.SerializeFact(family.Facts[index % family.Facts.Length]).Length;
        }
        var elapsed = Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedStart;
        return new(family.Name, round, position, implementation, family.Iterations, checksum, allocated, elapsed, elapsed / (double)Stopwatch.Frequency);
    }

    private static object Decide(Family[] families, List<Cell> cells)
    {
        Require(cells.Count == 18, "sizing_fixed_cells_incomplete");
        var rows = families.Select(f => {
            var old = cells.Where(c => c.Family == f.Name && c.Implementation == "old").OrderBy(c => c.Round).ToArray();
            var candidate = cells.Where(c => c.Family == f.Name && c.Implementation == "candidate").OrderBy(c => c.Round).ToArray();
            var oldAlloc = Median(old.Select(c => (double)c.AllocatedBytes)); var newAlloc = Median(candidate.Select(c => (double)c.AllocatedBytes));
            var oldTime = Median(old.Select(c => c.Seconds)); var newTime = Median(candidate.Select(c => c.Seconds));
            var saving = 1 - newAlloc / oldAlloc; var perCount = (oldAlloc - newAlloc) / f.Iterations;
            var agreeing = old.Zip(candidate).All(pair => pair.First.AllocatedBytes > pair.Second.AllocatedBytes);
            var noIncrease = old.Zip(candidate).All(pair => pair.Second.AllocatedBytes <= pair.First.AllocatedBytes);
            var allocationPass = f.Name == "long" ? noIncrease : saving >= 0.10 && perCount >= 64 && agreeing;
            var oldRange = (old.Max(c => c.Seconds) - old.Min(c => c.Seconds)) / oldTime;
            var newRange = (candidate.Max(c => c.Seconds) - candidate.Min(c => c.Seconds)) / newTime;
            var allowed = Math.Max(0.10, 2 * Math.Max(oldRange, newRange));
            var slowdown = newTime / oldTime - 1;
            var durationSufficient = old.Concat(candidate).All(c => c.Seconds >= 0.25);
            return new { family = f.Name, median_old_allocated_bytes = oldAlloc, median_candidate_allocated_bytes = newAlloc,
                saving_fraction = saving, bytes_saved_per_count = perCount, all_allocation_pairs_improve = agreeing,
                no_allocation_pair_increases = noIncrease, allocation_pass = allocationPass,
                median_old_seconds = oldTime, median_candidate_seconds = newTime, candidate_slowdown_fraction = slowdown,
                old_relative_range = oldRange, candidate_relative_range = newRange, elapsed_allowance_fraction = allowed,
                duration_sufficient = durationSufficient, noise_sufficient = allowed <= 0.20,
                elapsed_clear_regression = durationSufficient && allowed <= 0.20 && slowdown > allowed };
        }).ToArray();
        var allocationPass = rows.All(r => r.allocation_pass);
        var elapsedInconclusive = rows.Any(r => !r.duration_sufficient || !r.noise_sufficient);
        var regression = rows.Any(r => r.elapsed_clear_regression);
        var retain = allocationPass && !elapsedInconclusive && !regression;
        return new { retain, disposition = !allocationPass || regression ? "REJECT" : elapsedInconclusive ? "INCONCLUSIVE" : "RETAIN",
            allocation_pass = allocationPass, elapsed_inconclusive = elapsedInconclusive, elapsed_clear_regression = regression, families = rows,
            frozen_rule = "Both ordinary/escaped >=10% and >=64bytes/count and all3 pairs improve; long no allocation increase. Every cell >=0.25s; allowance=max(10%,2*larger relative range), >20% inconclusive. No repeat/tuning." };
    }

    private static void CounterRecovery(Family[] families)
    {
        using var first = new Provider.ProviderFactByteCounter(); using var second = new Provider.ProviderFactByteCounter();
        var fact = families[0].Facts[0]; var bytes = Provider.ProviderFactJson.SerializeFact(fact).Length;
        first.WriteByte(42); second.WriteByte(43); second.WriteByte(44);
        Require(first.CountFact(fact) == bytes && first.Length == 0 && second.Length == 2, "sizing_independent_counters");
        var options = new JsonSerializerOptions(Provider.ProviderFactJson.Options); options.Converters.Insert(0, new ThrowConverter());
        first.WriteByte(1);
        Expect<InvalidDataException>(() => first.CountSerialized(new ThrowValue(), options));
        Require(first.Length == 0 && first.CountFact(fact) == bytes, "sizing_serialization_failure_recovery");
        var chunk = new byte[32768];
        for (var index = 0; index < 65535; index++) first.Write(chunk);
        Expect<OverflowException>(() => first.Write(chunk));
        Require(first.CountFact(fact) == bytes && first.Length == 0, "sizing_checked_count_recovery");
        Expect<ArgumentNullException>(() => first.CountFact(null!));
        Require(first.CountFact(fact) == bytes, "sizing_null_recovery");
    }

    private static void BuilderReset(Family[] families)
    {
        var fact = families[0].Facts[0]; var large = families[2].Facts[0];
        var bytes = Provider.ProviderFactJson.SerializeFact(fact).Length;
        var firstBatches = new List<Provider.FactBatch>(); var secondBatches = new List<Provider.FactBatch>();
        var first = new Provider.FactBatchBuilder(new(2, bytes + 2), firstBatches.Add);
        var second = new Provider.FactBatchBuilder(new(2, 100_000), secondBatches.Add);
        first.Flush(); Require(firstBatches.Count == 0 && first.BufferedSerializedBytes == 2, "sizing_empty_flush");
        Expect<Provider.ProviderContractException>(() => first.Add(large));
        Require(first.BufferedFactCount == 0 && first.BufferedSerializedBytes == 2, "sizing_oversized_poisoned_builder");
        first.Add(fact); second.Add(large); first.Flush();
        Require(firstBatches.Single().SerializedByteCount == bytes + 2 && second.BufferedFactCount == 1, "sizing_builder_isolation");
        second.Discard(); Require(second.BufferedSerializedBytes == 2 && second.BufferedFactCount == 0 && secondBatches.Count == 0, "sizing_discard_reset");
        first.Add(fact); first.Flush();
        Require(firstBatches.Count == 2 && firstBatches[1].Sequence == 1 && first.BufferedSerializedBytes == 2, "sizing_flush_reset");
    }

    private static void Deadline()
    {
        var deadline = long.Parse(Environment.GetEnvironmentVariable("RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS")!);
        Require(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() < deadline, "sizing_deadline");
    }
    private static double Median(IEnumerable<double> values) => values.Order().ElementAt(1);
    private static void Expect<T>(Action action) where T : Exception { try { action(); } catch (T) { return; } throw new InvalidOperationException("expected_" + typeof(T).Name); }
    private static void Require(bool value, string error) { if (!value) throw new InvalidOperationException(error); }
}
#endif
