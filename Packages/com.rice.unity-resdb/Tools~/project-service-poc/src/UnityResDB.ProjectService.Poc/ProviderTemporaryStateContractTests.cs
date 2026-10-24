#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Provider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class ProviderTemporaryStateContractTests
{
    private const string SourceGuid = "81000000000000000000000000000001";
    private const string TargetGuid = "81000000000000000000000000000002";
    private const string SourcePath = "Assets/TemporaryState.asset";
    private const string AttemptId = "task117-temporary-state";
    private const string Header = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!1 &1\nGameObject:\n";
    private sealed record Output(Provider.UnityYamlProviderRunResult Run,
        List<Provider.ProviderFileMessage> Messages, List<Provider.ReferenceDiagnostic> Diagnostics);
    private sealed record Shape(string Name, string Yaml, string Utf8Sha256, int References, string ExpectedOutput);
    private sealed record Cell(string Shape, int Round, int Parses, long AllocatedBytes, long ElapsedTicks,
        int ThreadId, string OutputSha256, string[] ParseOutputSha256, long[] ParseAllocatedBytes);

    internal static int Run(ProjectServicePaths paths)
    {
        var phase = Env("RESDB_TEMPORARY_STATE_PHASE");
        Require(phase is "CollectBaseline" or "Accept", "temporary_state_phase");
        var shapes = new[] { MakeShape("ordinary"), MakeShape("sparse"), MakeShape("dense") };
        var cells = new List<Cell>();
        var checks = new List<string>();
        var comparatorChecks = new List<string>();
        object? adjacent = null;
        object? comparison = null;
        var reportPath = Path.Combine(paths.RunRoot, "provider-temporary-state.json");
        paths.AssertOwned(reportPath);
        var baselinePath = Environment.GetEnvironmentVariable("RESDB_TEMPORARY_STATE_BASELINE");
        try
        {
            Save("starting", null);
            ComparatorChecks(comparatorChecks);
            Save("comparator_checks_complete", null);
            if (phase == "Accept")
            {
                Check("golden", YamlEventPathsContractTests.Golden);
                Check("dense", YamlEventPathsContractTests.Dense);
                Check("diagnostics", YamlEventPathsContractTests.Diagnostics);
                Check("coordinates", YamlEventPathsContractTests.Coordinates);
                Check("diagnostic_events", YamlEventPathsContractTests.DiagnosticEvents);
                Check("failure_cleanup", () => YamlEventPathsContractTests.Failures(paths, false).GetAwaiter().GetResult());
                Check("cancellation_cleanup", () => YamlEventPathsContractTests.Failures(paths, true).GetAwaiter().GetResult());
                Check("default_occurrence_and_empty_result", Defaults);
                Check("retained_outputs_across_mappings_documents", RetainedOutputs);
                Check("numeric_guid_precedence_and_type_only", Precedence);
                WriteNew(Path.Combine(paths.RunRoot, "provider-temporary-state-primary.json"), new { complete = true, checks });
            }
            foreach (var shape in shapes)
                for (var warmup = 0; warmup < 2; warmup++) Verify(shape, Execute(shape.Yaml));
            for (var round = 0; round < 3; round++)
                foreach (var shape in shapes)
                {
                    Deadline();
                    var outputs = new Output[8];
                    var allocations = new long[8];
                    long bytes = 0, ticks = 0;
                    var thread = Environment.CurrentManagedThreadId;
                    for (var index = 0; index < outputs.Length; index++)
                    {
                        var before = GC.GetAllocatedBytesForCurrentThread();
                        var start = Stopwatch.GetTimestamp();
                        var output = Execute(shape.Yaml);
                        var elapsed = Stopwatch.GetTimestamp() - start;
                        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                        Require(Environment.CurrentManagedThreadId == thread, "temporary_state_thread_changed");
                        outputs[index] = output;
                        allocations[index] = allocated;
                        bytes += allocated; ticks += elapsed;
                    }
                    // Full typed lifecycle, payload and counter comparison is outside measured regions.
                    foreach (var output in outputs) Verify(shape, output);
                    var hashes = outputs.Select(output => Hash(Canonical(output))).ToArray();
                    cells.Add(new(shape.Name, round, 8, bytes, ticks, thread, Hash(shape.ExpectedOutput), hashes, allocations));
                    Save("measuring", null);
                }
            Require(cells.Count == 9, "temporary_state_fixed_cells");
            if (phase == "Accept")
            {
                comparison = Compare();
                // Primary and allocation receipts survive an adjacent failure.
                Save("primary_and_comparison_complete", null);
                var cases = IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused(paths);
                adjacent = cases.Select(item => new { item.Name, item.Passed, item.Difference }).ToArray();
                Save("adjacent_returned", null);
                Require(cases.Count == 9 && cases.Select(item => item.Name).Distinct().Count() == 9 && cases.All(item => item.Passed),
                    "temporary_state_adjacent_failure");
            }
            Save("complete", null);
            Console.WriteLine("PROVIDER_TEMPORARY_STATE|" + phase + "|complete");
            return 0;
        }
        catch (Exception error)
        {
            Save("failed", error.ToString());
            Console.Error.WriteLine(error);
            return 1;
        }

        void Check(string name, Action action)
        {
            Deadline(); action(); checks.Add(name); Save("checking", null);
            Console.WriteLine("TEMPORARY_STATE_PRIMARY|" + name + "|passed");
        }
        object Compare()
        {
            Require(baselinePath != null, "temporary_state_baseline_missing");
            using var document = JsonDocument.Parse(File.ReadAllBytes(baselinePath!));
            var baseline = document.RootElement;
            Require(baseline.GetProperty("complete").GetBoolean() && baseline.GetProperty("phase").GetString() == "CollectBaseline",
                "temporary_state_baseline_incomplete");
            foreach (var name in new[] { "framework", "runtime_version", "harness_source_sha256", "stopwatch_frequency", "runtime_options" })
                Require(MetadataEqual(baseline.GetProperty(name), JsonSerializer.SerializeToElement(Metadata()[name])),
                    "temporary_state_environment_mismatch:" + name);
            var oldShapes = baseline.GetProperty("shapes").EnumerateArray().ToArray();
            Require(oldShapes.Length == shapes.Length && oldShapes.Zip(shapes).All(pair =>
                pair.First.GetProperty("Name").GetString() == pair.Second.Name &&
                pair.First.GetProperty("Utf8Sha256").GetString() == pair.Second.Utf8Sha256 &&
                pair.First.GetProperty("ExpectedOutput").GetString() == pair.Second.ExpectedOutput), "temporary_state_corpus_mismatch");
            var oldCells = baseline.GetProperty("cells").Deserialize<Cell[]>()!;
            Require(oldCells.Length == 9 && oldCells.Zip(cells).All(pair => pair.First.Shape == pair.Second.Shape &&
                pair.First.Round == pair.Second.Round && pair.First.Parses == pair.Second.Parses &&
                pair.First.OutputSha256 == pair.Second.OutputSha256 && pair.First.ParseOutputSha256.SequenceEqual(pair.Second.ParseOutputSha256)),
                "temporary_state_equal_work_mismatch");
            return shapes.Select(shape => {
                var old = oldCells.Where(cell => cell.Shape == shape.Name).Select(cell => cell.AllocatedBytes / 8.0).Order().ToArray();
                var candidate = cells.Where(cell => cell.Shape == shape.Name).Select(cell => cell.AllocatedBytes / 8.0).Order().ToArray();
                return new { shape = shape.Name, old_bytes_per_parse = old, candidate_bytes_per_parse = candidate,
                    baseline_median = old[1], candidate_median = candidate[1], saved_bytes_per_parse = old[1] - candidate[1],
                    relative_saving = 1 - candidate[1] / old[1], requires_retention_decision = candidate[1] > old[1] || (shape.Name == "dense" && candidate[1] >= old[1]) };
            }).ToArray();
        }
        Dictionary<string, object?> Metadata() => new()
        {
            ["framework"] = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            ["runtime_version"] = Environment.Version.ToString(),
            ["harness_source_sha256"] = Env("RESDB_TEMPORARY_STATE_HARNESS_SHA256"),
            ["stopwatch_frequency"] = Stopwatch.Frequency,
            ["runtime_options"] = new { architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
                server_gc = System.Runtime.GCSettings.IsServerGC, latency_mode = System.Runtime.GCSettings.LatencyMode.ToString(),
                tiered_compilation = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation"),
                ready_to_run = Environment.GetEnvironmentVariable("DOTNET_ReadyToRun"), configuration = "Release", runtime = "win-x64" }
        };
        void Save(string status, string? error)
        {
            var record = Metadata();
            record["schema"] = "provider-temporary-state-v1"; record["phase"] = phase;
            record["status"] = status; record["complete"] = status == "complete"; record["original_error"] = error;
            record["source_snapshot_sha256"] = Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256");
            record["repository_identity"] = Env("PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY");
            record["harness_build_sha256"] = Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256");
            record["production_build_sha256"] = Env("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256");
            record["baseline_sha256"] = baselinePath == null ? null : Hash(File.ReadAllBytes(baselinePath));
            record["shapes"] = shapes; record["cells"] = cells; record["checks"] = checks;
            record["comparator_checks"] = comparatorChecks;
            record["adjacent"] = adjacent; record["comparison"] = comparison;
            record["warmups_per_shape"] = 2; record["measured_parses_per_cell"] = 8;
            record["measurement"] = "Synchronous actual UnityYamlReferenceProvider.Execute, new reader/provider/output collectors per parse; same-thread allocated bytes; no forced GC; full typed outputs and counters compared after measurement.";
            record["limitation"] = "Generated allocation comparison only; elapsed ticks descriptive; no CPU/GC attribution or end-to-end speedup verdict.";
            var temp = reportPath + ".tmp";
            File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(record, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, reportPath, true);
        }
    }

    internal static bool MetadataEqual(JsonElement left, JsonElement right)
    {
        if (left.ValueKind != right.ValueKind) return false;
        switch (left.ValueKind)
        {
            case JsonValueKind.Object:
                var leftProperties = left.EnumerateObject().ToArray();
                var rightProperties = right.EnumerateObject().ToArray();
                // Metadata must have one unambiguous value for every exact field name.
                return leftProperties.Length == rightProperties.Length &&
                    leftProperties.Select(value => value.Name).Distinct(StringComparer.Ordinal).Count() == leftProperties.Length &&
                    rightProperties.Select(value => value.Name).Distinct(StringComparer.Ordinal).Count() == rightProperties.Length &&
                    leftProperties.All(value => right.TryGetProperty(value.Name, out var other) && MetadataEqual(value.Value, other));
            case JsonValueKind.Array:
                return left.GetArrayLength() == right.GetArrayLength() &&
                    left.EnumerateArray().Zip(right.EnumerateArray()).All(pair => MetadataEqual(pair.First, pair.Second));
            case JsonValueKind.String:
                return string.Equals(left.GetString(), right.GetString(), StringComparison.Ordinal);
            case JsonValueKind.Number:
                return left.TryGetDecimal(out var leftNumber) && right.TryGetDecimal(out var rightNumber)
                    ? leftNumber == rightNumber : left.GetRawText() == right.GetRawText();
            case JsonValueKind.True:
            case JsonValueKind.False:
            case JsonValueKind.Null:
                return true;
            default:
                return false;
        }
    }

    internal static void ComparatorChecks(List<string> completed)
    {
        const string compact = "{\"runtime\":\"10\",\"frequency\":10000000,\"options\":{\"server_gc\":false,\"tiered\":null},\"order\":[1,2]}";
        using var expected = JsonDocument.Parse(compact);
        var cases = new (string Name, string Input, bool Equal)[]
        {
            ("indented_equal", JsonSerializer.Serialize(expected.RootElement, new JsonSerializerOptions { WriteIndented = true }), true),
            ("reordered_equal", "{\"order\":[1,2],\"options\":{\"tiered\":null,\"server_gc\":false},\"frequency\":10000000,\"runtime\":\"10\"}", true),
            ("changed_string", compact.Replace("\"10\"", "\"11\"", StringComparison.Ordinal), false),
            ("changed_number", compact.Replace("10000000", "10000001", StringComparison.Ordinal), false),
            ("changed_boolean", compact.Replace("false", "true", StringComparison.Ordinal), false),
            ("missing_field", compact.Replace("\"runtime\":\"10\",", "", StringComparison.Ordinal), false),
            ("extra_field", compact.Replace("\"runtime\":", "\"extra\":null,\"runtime\":", StringComparison.Ordinal), false),
            ("null_to_string", compact.Replace("null", "\"null\"", StringComparison.Ordinal), false),
            ("number_to_string", compact.Replace("10000000", "\"10000000\"", StringComparison.Ordinal), false),
            ("null_to_object", compact.Replace("null", "{}", StringComparison.Ordinal), false),
            ("array_order_changed", compact.Replace("[1,2]", "[2,1]", StringComparison.Ordinal), false),
            ("duplicate_field", compact.Replace("\"runtime\":", "\"runtime\":\"10\",\"runtime\":", StringComparison.Ordinal), false)
        };
        foreach (var item in cases)
        {
            using var actual = JsonDocument.Parse(item.Input);
            Require(MetadataEqual(expected.RootElement, actual.RootElement) == item.Equal &&
                MetadataEqual(actual.RootElement, expected.RootElement) == item.Equal, "metadata_comparator:" + item.Name);
            completed.Add(item.Name);
            Console.WriteLine("TEMPORARY_STATE_COMPARATOR|" + item.Name + "|passed");
        }
    }

    private static Shape MakeShape(string name)
    {
        var orders = new[] {
            "fileID: 21, guid: " + TargetGuid + ", type: 2", "fileID: 21, type: 2, guid: " + TargetGuid,
            "guid: " + TargetGuid + ", fileID: 21, type: 2", "guid: " + TargetGuid + ", type: 2, fileID: 21",
            "type: 2, fileID: 21, guid: " + TargetGuid, "type: 2, guid: " + TargetGuid + ", fileID: 21" };
        var yaml = new StringBuilder(Header);
        var facts = new List<Provider.NormalizedReferenceFact>();
        for (var index = 0; index < 256; index++)
        {
            var reference = name == "dense" || (name == "sparse" && index % 32 == 0);
            var line = $"  n{index:D3}: {{" + (reference ? orders[index % 6] : "label: ordinary, value: 7") + "}\n";
            yaml.Append(line);
            if (reference) facts.Add(new(SourceGuid, TargetGuid, Provider.ReferenceRelation.SerializedReference,
                new(SourcePath, new(0, 1, 1, false), $"GameObject.n{index:D3}", index + 5,
                    line.IndexOf(TargetGuid, StringComparison.Ordinal) + 1, 21, 2, "unity_yaml_v1")));
        }
        var messages = new List<Provider.ProviderFileMessage> { new Provider.FileStarted(AttemptId, SourcePath, SourceGuid,
            "unity_yaml_v1", Provider.UnityYamlExtensionRegistry.RegistryVersion) };
        long bytes = 0; var sequence = 0;
        foreach (var group in facts.Chunk(128))
        {
            var count = Provider.ProviderFactJson.SerializeBatch(group).Length;
            messages.Add(new Provider.FactBatchProduced(AttemptId, SourcePath, new(sequence++, group, count)));
            bytes += count;
        }
        messages.Add(new Provider.FileCompleted(AttemptId, SourcePath, sequence, facts.Count, bytes));
        var expected = new Output(new(true, null, null, null, facts.Count, facts.Count, 0, 3, facts.Count == 0 ? 0 : 3), messages, new());
        var text = yaml.ToString();
        return new(name, text, Hash(Encoding.UTF8.GetBytes(text)), facts.Count, Canonical(expected));
    }
    private static Output Execute(string yaml, int batchCount = 128)
    {
        var messages = new List<Provider.ProviderFileMessage>();
        var diagnostics = new List<Provider.ReferenceDiagnostic>();
        using var reader = new StringReader(yaml);
        var run = new Provider.UnityYamlReferenceProvider().Execute(reader, AttemptId, SourcePath, SourceGuid,
            new(batchCount, 1_000_000), messages.Add, diagnostics.Add, CancellationToken.None,
            coordinateMap: null, retainDocumentSummaries: false);
        return new(run, messages, diagnostics);
    }
    private static string Canonical(Output output) => JsonSerializer.Serialize(new { output.Run,
        Messages = output.Messages.Select(message => new { Type = message.GetType().Name,
            Payload = JsonSerializer.SerializeToElement(message, message.GetType()) }), output.Diagnostics });
    private static void Verify(Shape shape, Output output) => Require(Canonical(output) == shape.ExpectedOutput,
        "temporary_state_independent_output_mismatch:" + shape.Name + ":" + Canonical(output));

    private static void Defaults()
    {
        Require(typeof(Provider.StructuredReferenceOccurrence).IsValueType && typeof(Provider.ReferenceNormalizationResult).IsValueType,
            "temporary_state_boundaries_not_values");
        try { _ = new Provider.ReferenceFactNormalizer().Normalize(default!); throw new InvalidOperationException("default_occurrence_accepted"); }
        catch (ArgumentException error) { Require(error.ParamName == "occurrence", "default_occurrence_argument"); }
        var method = typeof(Provider.ReferenceNormalizationResult).GetMethod("EnsureValid", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Require(method != null, "empty_result_validation_missing");
        try { method!.Invoke(Activator.CreateInstance(typeof(Provider.ReferenceNormalizationResult)), null); throw new InvalidOperationException("empty_result_accepted"); }
        catch (TargetInvocationException error) { Require(error.InnerException is Provider.UnityYamlParseException { Code: "reference_normalization_empty" }, "empty_result_wrong_error"); }
        var normalizer = new Provider.ReferenceFactNormalizer();
        var fact = normalizer.Normalize(new(SourceGuid, TargetGuid, "21", "2", Provider.ReferenceRelation.SerializedReference,
            SourcePath, new(0, 1, 1, false), "GameObject.ref", 5, 27));
        var diagnostic = normalizer.Normalize(new(SourceGuid, null, "0", null, Provider.ReferenceRelation.SerializedReference,
            SourcePath, new(0, 1, 1, false), "GameObject.ref", 5, 18));
        Require(fact.Fact != null && fact.Diagnostic == null && diagnostic.Fact == null && diagnostic.Diagnostic != null,
            "normalization_exclusive_output");
    }
    private static void RetainedOutputs()
    {
        var yaml = Header + "  first: {fileID: 21, guid: " + TargetGuid + ", type: 2}\n" +
            "  local: {fileID: -42}\n  later: {guid: " + SourceGuid + ", fileID: 23, type: 3}\n" +
            "--- !u!21 &22\nMaterial:\n  final: {fileID: 0}\n";
        var output = Execute(yaml, 1);
        var facts = output.Messages.OfType<Provider.FactBatchProduced>().SelectMany(batch => batch.Batch.Facts).ToArray();
        Require(output.Run.Success && facts.Length == 2 && output.Diagnostics.Count == 2 &&
            facts[0] == new Provider.NormalizedReferenceFact(SourceGuid, TargetGuid, Provider.ReferenceRelation.SerializedReference,
                new(SourcePath, new(0, 1, 1, false), "GameObject.first", 5, 29, 21, 2, "unity_yaml_v1")) &&
            output.Diagnostics[0] == new Provider.ReferenceDiagnostic("local_reference_ignored", Provider.ReferenceRelation.SerializedReference,
                SourcePath, new(0, 1, 1, false), "GameObject.local", 6, 19, null, "-42", null) &&
            facts[1].Evidence.FieldPath == "GameObject.later" && facts[1].Evidence.TargetFileId == 23 &&
            output.Diagnostics[1].SourceDocument == new Provider.SourceDocumentIdentity(1, 21, 22, false) &&
            output.Diagnostics[1].FieldPath == "Material.final", "retained_outputs_changed");
        var frozen = Canonical(output);
        _ = Execute(Header + "  other: {fileID: 0}\n");
        Require(Canonical(output) == frozen, "retained_outputs_changed_after_later_parse");
    }
    private static void Precedence()
    {
        foreach (var (fields, code) in new[] {
            ("guid: bad, type: bad, fileID: bad", "invalid_file_id"),
            ("guid: bad, fileID: 21, type: bad", "invalid_serialized_type"),
            ("type: 2, fileID: 21, guid: bad", "invalid_guid") })
        {
            var output = Execute(Header + "  ref: {" + fields + "}\n");
            Require(!output.Run.Success && output.Run.FailureCode == code && output.Run.OccurrenceCount == 1 &&
                output.Run.FactCount == 0 && output.Run.DiagnosticCount == 0 && output.Messages.Last() is Provider.FileFailed,
                "numeric_guid_precedence:" + code);
        }
        var ordinary = Execute(Header + "  only: {type: bad}\n");
        Require(ordinary.Run.Success && ordinary.Run.OccurrenceCount == 0 && ordinary.Run.DiagnosticCount == 0 &&
            ordinary.Run.FactCount == 0 && ordinary.Run.MaximumRetainedReferenceScalars == 1, "type_only_mapping_changed");
    }
    private static string Env(string name) => Environment.GetEnvironmentVariable(name) ?? throw new InvalidOperationException("missing:" + name);
    private static void Deadline()
    {
        if (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() >= long.Parse(Env("RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS")))
            throw new TimeoutException("temporary_state_deadline");
    }
    private static void WriteNew(string path, object value)
    { using var output = new FileStream(path, FileMode.CreateNew); JsonSerializer.Serialize(output, value); output.Flush(true); }
    private static string Hash(string text) => Hash(Encoding.UTF8.GetBytes(text));
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
