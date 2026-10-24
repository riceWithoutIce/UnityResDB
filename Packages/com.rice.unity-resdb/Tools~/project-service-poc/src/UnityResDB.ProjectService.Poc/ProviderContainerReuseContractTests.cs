#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Provider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class ProviderContainerReuseContractTests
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
        var phase = Env("RESDB_CONTAINER_REUSE_PHASE");
        Require(phase is "CollectBaseline" or "Accept", "container_reuse_phase");
        var shapes = new[] { MakeShape("tiny"), MakeShape("ordinary"), MakeShape("sparse"), MakeShape("dense") };
        var cells = new List<Cell>();
        var checks = new List<string>();
        var comparatorChecks = new List<string>();
        object? adjacent = null;
        object? comparison = null;
        var reportPath = Path.Combine(paths.RunRoot, "provider-container-reuse.json");
        paths.AssertOwned(reportPath);
        var baselinePath = Environment.GetEnvironmentVariable("RESDB_CONTAINER_REUSE_BASELINE");
        try
        {
            Save("starting", null);
            ProviderTemporaryStateContractTests.ComparatorChecks(comparatorChecks);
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
                Check("sibling_reset_clear_identity", Siblings);
                Check("nested_alternating_path_index", Alternating);
                Check("cross_document_output_ownership", CrossDocument);
                Check("callback_sentinel_fact_diagnostic", Callbacks);
                Check("independent_consumers_depth_high_water", DeepAndIndependent);
                WriteNew(Path.Combine(paths.RunRoot, "provider-container-reuse-primary.json"), new { complete = true, checks });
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
                        Require(Environment.CurrentManagedThreadId == thread, "container_reuse_thread_changed");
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
            Require(cells.Count == 12, "container_reuse_fixed_cells");
            if (phase == "Accept")
            {
                comparison = Compare();
                // Primary and allocation receipts survive an adjacent failure.
                Save("primary_and_comparison_complete", null);
                var cases = IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused(paths);
                adjacent = cases.Select(item => new { item.Name, item.Passed, item.Difference }).ToArray();
                Save("adjacent_returned", null);
                Require(cases.Count == 9 && cases.Select(item => item.Name).Distinct().Count() == 9 && cases.All(item => item.Passed),
                    "container_reuse_adjacent_failure");
            }
            Save("complete", null);
            Console.WriteLine("PROVIDER_CONTAINER_REUSE|" + phase + "|complete");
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
            Console.WriteLine("CONTAINER_REUSE_PRIMARY|" + name + "|passed");
        }
        object Compare()
        {
            Require(baselinePath != null, "container_reuse_baseline_missing");
            using var document = JsonDocument.Parse(File.ReadAllBytes(baselinePath!));
            var baseline = document.RootElement;
            Require(baseline.GetProperty("complete").GetBoolean() && baseline.GetProperty("phase").GetString() == "CollectBaseline",
                "container_reuse_baseline_incomplete");
            foreach (var name in new[] { "framework", "runtime_version", "harness_source_sha256", "stopwatch_frequency", "runtime_options" })
                Require(ProviderTemporaryStateContractTests.MetadataEqual(baseline.GetProperty(name), JsonSerializer.SerializeToElement(Metadata()[name])),
                    "container_reuse_environment_mismatch:" + name);
            var oldShapes = baseline.GetProperty("shapes").EnumerateArray().ToArray();
            Require(oldShapes.Length == shapes.Length && oldShapes.Zip(shapes).All(pair =>
                pair.First.GetProperty("Name").GetString() == pair.Second.Name &&
                pair.First.GetProperty("Utf8Sha256").GetString() == pair.Second.Utf8Sha256 &&
                pair.First.GetProperty("ExpectedOutput").GetString() == pair.Second.ExpectedOutput), "container_reuse_corpus_mismatch");
            var oldCells = baseline.GetProperty("cells").Deserialize<Cell[]>()!;
            Require(oldCells.Length == 12 && oldCells.Zip(cells).All(pair => pair.First.Shape == pair.Second.Shape &&
                pair.First.Round == pair.Second.Round && pair.First.Parses == pair.Second.Parses &&
                pair.First.OutputSha256 == pair.Second.OutputSha256 && pair.First.ParseOutputSha256.SequenceEqual(pair.Second.ParseOutputSha256)),
                "container_reuse_equal_work_mismatch");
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
            ["harness_source_sha256"] = Env("RESDB_CONTAINER_REUSE_HARNESS_SHA256"),
            ["stopwatch_frequency"] = Stopwatch.Frequency,
            ["runtime_options"] = new { architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),
                server_gc = System.Runtime.GCSettings.IsServerGC, latency_mode = System.Runtime.GCSettings.LatencyMode.ToString(),
                tiered_compilation = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation"),
                ready_to_run = Environment.GetEnvironmentVariable("DOTNET_ReadyToRun"), configuration = "Release", runtime = "win-x64" }
        };
        void Save(string status, string? error)
        {
            var record = Metadata();
            record["schema"] = "provider-container-reuse-v1"; record["phase"] = phase;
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

    private static Shape MakeShape(string name)
    {
        var orders = new[] {
            "fileID: 21, guid: " + TargetGuid + ", type: 2", "fileID: 21, type: 2, guid: " + TargetGuid,
            "guid: " + TargetGuid + ", fileID: 21, type: 2", "guid: " + TargetGuid + ", type: 2, fileID: 21",
            "type: 2, fileID: 21, guid: " + TargetGuid, "type: 2, guid: " + TargetGuid + ", fileID: 21" };
        var yaml = new StringBuilder(Header);
        var facts = new List<Provider.NormalizedReferenceFact>();
        if (name == "tiny") yaml.Append("  value: 7\n");
        for (var index = 0; index < (name == "tiny" ? 0 : 256); index++)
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
        var expected = new Output(new(true, null, null, null, facts.Count, facts.Count, 0, name == "tiny" ? 2 : 3, facts.Count == 0 ? 0 : 3), messages, new());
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
        "container_reuse_independent_output_mismatch:" + shape.Name + ":" + Canonical(output));

    private static void Siblings()
    {
        var t = new Trace(); t.Begin();
        t.Key("a"); t.Map(); var reused = t.Top;
        t.Reference(21, 9, 13); t.EndMap();
        Require(t.Idle("idleMappings").Contains(reused, ReferenceEqualityComparer.Instance), "sibling_not_returned");
        t.Key("pseudo"); t.Map(); Require(ReferenceEquals(reused, t.Top), "sibling_identity_changed");
        t.Key("unknown"); t.Value("ordinary"); t.Key("guid"); t.Seq(); t.Value("ignored"); t.EndSeq();
        t.EndMap(); // unknown and complex flags must not leak to the next reference.
        t.Key("typeOnly"); t.Map(); t.Key("type"); t.Value("bad"); t.EndMap();
        t.Key("local"); t.Map(); t.Key("fileID"); t.Value("-42", 19, 7); t.EndMap();
        t.Key("b"); t.Map(); Require(ReferenceEquals(reused, t.Top), "later_sibling_identity_changed");
        t.Reference(23, 29, 17); t.EndMap(); t.End();
        Require(t.Facts.Count == 2 && t.Diagnostics.Count == 1 &&
            t.Facts[0].Evidence.FieldPath == "GameObject.a" && t.Facts[0].Evidence.SourceLine == 9 &&
            t.Facts[0].Evidence.SourceColumn == 13 && t.Facts[1].Evidence.FieldPath == "GameObject.b" &&
            t.Facts[1].Evidence.TargetFileId == 23 && t.Facts[1].Evidence.SourceLine == 29 &&
            t.Facts[1].Evidence.SourceColumn == 17 && t.Diagnostics[0].FieldPath == "GameObject.local" &&
            t.Diagnostics[0].Code == "local_reference_ignored" && t.Diagnostics[0].RawSerializedType == null &&
            t.Consumer.OccurrenceCount == 3 && t.Consumer.FactCount == 2 && t.Consumer.DiagnosticCount == 1 &&
            t.Consumer.MaximumRetainedReferenceScalars == 3, "sibling_outputs_counters");
        t.AssertHighWater(3, 1);
    }

    private static void Alternating()
    {
        var t = new Trace(); t.Begin();
        t.Key("items"); t.Seq(); var sequence = t.Top;
        t.Value("scalar"); t.Map(); t.Reference(21, 5, 9); t.EndMap();
        t.Seq(); t.Map(); t.Reference(22, 6, 11); t.EndMap(); t.EndSeq(); t.EndSeq();
        t.Key("again"); t.Seq(); Require(ReferenceEquals(sequence, t.Top), "sequence_identity_changed");
        t.Map(); t.Reference(23, 7, 13); t.EndMap(); t.EndSeq();
        t.Key("last"); t.Map(); t.Reference(24, 8, 15); t.EndMap(); t.End();
        Require(t.Facts.Select(f => f.Evidence.FieldPath).SequenceEqual(new[] {
            "GameObject.items[1]", "GameObject.items[2][0]", "GameObject.again[0]", "GameObject.last" }) &&
            t.Facts.Select(f => f.Evidence.TargetFileId).SequenceEqual(new long?[] {21,22,23,24}) &&
            t.Consumer.FactCount == 4 && t.Consumer.OccurrenceCount == 4 && t.Consumer.MaximumRetainedContainerDepth == 5,
            "alternating_paths_indices_counters");
        t.AssertHighWater(3, 2);
    }

    private static void CrossDocument()
    {
        var t = new Trace(); t.Begin(0, "MonoBehaviour", 114, 10, 1);
        t.Key("m_Script"); t.Map(5, 3); t.Reference(11500000, 7, 21); t.EndMap();
        t.Key("local"); t.Map(); t.Key("fileID"); t.Value("-42", 8, 12); t.EndMap(); t.End();
        var before = JsonSerializer.Serialize(new { t.Facts, t.Diagnostics });
        var oldFrames = t.AllFrames.ToArray();
        // Idle LIFO changes which old mapping becomes the next document's root.
        t.Begin(1, "Material", 21, 22, 30);
        Require(oldFrames.Contains(t.Top, ReferenceEqualityComparer.Instance), "document_root_not_reused");
        t.Key("m_Script"); t.Map(34, 4); t.Reference(21, 35, 27); t.EndMap();
        t.Key("null"); t.Map(); t.Key("guid"); t.Value(new string('0',32), 36, 18);
        t.Key("fileID"); t.Value("0", 36, 6); t.EndMap(); t.End();
        Require(JsonSerializer.Serialize(new { Facts = t.Facts.Take(1), Diagnostics = t.Diagnostics.Take(1) }) == before,
            "document_retained_outputs_mutated");
        Require(t.Facts[0].Relation == Provider.ReferenceRelation.ComponentScript &&
            t.Facts[0].Evidence.SourceDocument == new Provider.SourceDocumentIdentity(0,114,10,false) &&
            t.Facts[0].Evidence.SourceLine == 7 && t.Facts[0].Evidence.SourceColumn == 21 &&
            t.Facts[1].Relation == Provider.ReferenceRelation.SerializedReference &&
            t.Facts[1].Evidence.FieldPath == "Material.m_Script" &&
            t.Facts[1].Evidence.SourceDocument == new Provider.SourceDocumentIdentity(1,21,22,false) &&
            t.Facts[1].Evidence.SourceLine == 35 && t.Facts[1].Evidence.SourceColumn == 27 &&
            t.Diagnostics[1].Code == "null_reference" && t.Diagnostics[1].FieldPath == "Material.null" &&
            t.Diagnostics[1].SourceLine == 36 && t.Diagnostics[1].SourceColumn == 18 &&
            t.Consumer.OccurrenceCount == 4 && t.Consumer.FactCount == 2 && t.Consumer.DiagnosticCount == 2,
            "document_root_positions_relations_counters");
        t.AssertHighWater(3, 0);
    }

    private static void Callbacks()
    {
        foreach (var fact in new[] { true, false })
        {
            var sentinel = new InvalidOperationException(fact ? "consumer_fact_sentinel" : "consumer_diagnostic_sentinel");
            Trace? t = null; object? active = null; var calls = 0;
            void Fail()
            {
                calls++;
                Require(ReferenceEquals(t!.Top, active) && !t.Idle("idleMappings").Contains(active!, ReferenceEqualityComparer.Instance) &&
                    (string?)Trace.Property(active!, "FileId") == (fact ? "21" : "0"), "callback_frame_returned_early");
                throw sentinel;
            }
            t = new Trace(_ => Fail(), _ => Fail()); t.Begin(); t.Key("ref"); t.Map(); active = t.Top;
            if (fact) t.Reference(21, 10, 17); else { t.Key("fileID"); t.Value("0", 10, 17); }
            try { t.EndMap(); throw new InvalidOperationException("callback_did_not_throw"); }
            catch (InvalidOperationException error) when (ReferenceEquals(error, sentinel)) { }
            Require(calls == 1 && ReferenceEquals(t.Top, active) &&
                !t.Idle("idleMappings").Contains(active, ReferenceEqualityComparer.Instance) &&
                t.Consumer.OccurrenceCount == 1 && t.Consumer.FactCount == (fact ? 1 : 0) &&
                t.Consumer.DiagnosticCount == (fact ? 0 : 1), "callback_state_or_error_changed");
            // This failed Consumer is discarded. No attempt to continue or return active frames.
        }
    }

    private static void DeepAndIndependent()
    {
        var t = new Trace(); t.Begin();
        for (var depth = 0; depth < 15; depth++) { t.Key("n" + depth); t.Seq(); t.Map(); }
        Require(t.Consumer.MaximumRetainedContainerDepth == 32, "depth32_not_exercised");
        t.Key("leaf"); t.Value("ordinary");
        for (var depth = 0; depth < 15; depth++) { t.EndMap(); t.EndSeq(); }
        var before = t.AllFrames.Count;
        for (var sibling = 0; sibling < 12; sibling++)
        {
            t.Key("s" + sibling); t.Seq(); t.Map(); t.Reference(21 + sibling, 50 + sibling, 9); t.EndMap(); t.EndSeq();
        }
        Require(t.AllFrames.Count == before && t.Facts.Count == 12 &&
            t.Facts.Select(f => f.Evidence.FieldPath).SequenceEqual(Enumerable.Range(0,12).Select(i => "GameObject.s"+i+"[0]")),
            "deep_to_shallow_created_or_path_changed");
        t.End(); t.AssertHighWater(17,15);
        var other = new Trace(); other.Begin(); other.Key("ref"); other.Map(); other.Reference(21, 5, 7); other.EndMap(); other.End();
        other.AssertHighWater(3,0);
        Require(!t.AllFrames.Overlaps(other.AllFrames) && t.Consumer.FactCount == 12 && other.Consumer.FactCount == 1,
            "consumers_share_frames_or_counters");
    }

    // Read-only Harness inspection only; never invoked in measured Provider loops.
    private sealed class Trace
    {
        public readonly List<Provider.NormalizedReferenceFact> Facts = new();
        public readonly List<Provider.ReferenceDiagnostic> Diagnostics = new();
        public readonly HashSet<object> AllFrames = new(ReferenceEqualityComparer.Instance);
        private readonly HashSet<object> mappings = new(ReferenceEqualityComparer.Instance);
        private readonly HashSet<object> sequences = new(ReferenceEqualityComparer.Instance);
        private int mappingPeak, sequencePeak, document;
        public Provider.UnityYamlReferenceEventConsumer Consumer { get; }
        public Trace(Action<Provider.NormalizedReferenceFact>? fact = null, Action<Provider.ReferenceDiagnostic>? diagnostic = null)
        {
            Consumer = new(SourceGuid, SourcePath, new Provider.ReferenceFactNormalizer(), fact ?? Facts.Add, diagnostic ?? Diagnostics.Add);
        }
        private object[] Frames(string field) => ((System.Collections.IEnumerable)(typeof(Provider.UnityYamlReferenceEventConsumer)
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(Consumer) ??
            throw new InvalidOperationException("missing_frame_storage:" + field))).Cast<object>().ToArray();
        public object[] Idle(string field) => Frames(field);
        public object Top => Frames("containers")[0];
        public static object? Property(object frame, string name) => frame.GetType().GetProperty(name,
            BindingFlags.Instance | BindingFlags.Public)!.GetValue(frame);
        public void Event(Provider.UnityYamlSyntaxEventKind kind, bool key = false, string? text = null,
            long line = 1, long column = 1, Provider.UnityDocumentEnvelope? envelope = null)
        {
            Consumer.Accept(new Provider.UnityYamlReferenceEvent(kind, document, 0, key, text, line, column, envelope));
            Inspect();
        }
        public void Begin(int index = 0, string root = "GameObject", long classId = 1, long anchor = 1, long line = 1)
        {
            document = index; Event(Provider.UnityYamlSyntaxEventKind.DocumentStart, envelope: new(classId,anchor,false,line));
            Map(line,1); Key(root); Map(line+1,2);
        }
        public void End() { EndMap(); EndMap(); Event(Provider.UnityYamlSyntaxEventKind.DocumentEnd); }
        public void Key(string value) => Event(Provider.UnityYamlSyntaxEventKind.Scalar, true, value);
        public void Value(string value, long line = 1, long column = 1) => Event(Provider.UnityYamlSyntaxEventKind.Scalar, false, value,line,column);
        public void Map(long line = 1, long column = 1) => Event(Provider.UnityYamlSyntaxEventKind.MappingStart,line:line,column:column);
        public void EndMap() => Event(Provider.UnityYamlSyntaxEventKind.MappingEnd);
        public void Seq() => Event(Provider.UnityYamlSyntaxEventKind.SequenceStart);
        public void EndSeq() => Event(Provider.UnityYamlSyntaxEventKind.SequenceEnd);
        public void Reference(long fileId, long line, long column)
        {
            Key("fileID"); Value(fileId.ToString(System.Globalization.CultureInfo.InvariantCulture),line,column-2);
            Key("guid"); Value(TargetGuid,line,column); Key("type"); Value("2",line,column+34);
        }
        private void Inspect()
        {
            var active = Frames("containers"); var idle = Idle("idleMappings").Concat(Idle("idleSequences")).ToArray();
            Require(active.Distinct(ReferenceEqualityComparer.Instance).Count() == active.Length &&
                idle.Distinct(ReferenceEqualityComparer.Instance).Count() == idle.Length &&
                !active.Intersect(idle, ReferenceEqualityComparer.Instance).Any(), "active_idle_alias");
            var activeMappings = active.Count(frame => frame.GetType().Name == "MappingFrame");
            mappingPeak = Math.Max(mappingPeak, activeMappings); sequencePeak = Math.Max(sequencePeak, active.Length-activeMappings);
            foreach (var frame in active.Concat(idle))
            {
                AllFrames.Add(frame);
                (frame.GetType().Name == "MappingFrame" ? mappings : sequences).Add(frame);
            }
            foreach (var frame in idle)
                foreach (var property in frame.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
                {
                    var expected = property.PropertyType.IsValueType ? Activator.CreateInstance(property.PropertyType) : null;
                    Require(Equals(property.GetValue(frame), expected), "idle_not_cleared:"+property.Name);
                }
            // A reset frame must not retain any node string, including private backing fields.
            foreach (var frame in idle)
                for (Type? type = frame.GetType(); type != null; type = type.BaseType)
                    foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
                        if (field.FieldType == typeof(string)) Require(field.GetValue(frame) == null,"idle_string_retained:"+field.Name);
        }
        public void AssertHighWater(int expectedMappings, int expectedSequences)
        {
            Inspect();
            Require(Frames("containers").Length == 0 && mappingPeak == expectedMappings && sequencePeak == expectedSequences &&
                mappings.Count == mappingPeak && sequences.Count == sequencePeak &&
                Idle("idleMappings").Length == mappingPeak && Idle("idleSequences").Length == sequencePeak,
                "created_identity_count_not_type_high_water");
        }
    }

    private static string Env(string name) => Environment.GetEnvironmentVariable(name) ?? throw new InvalidOperationException("missing:" + name);
    private static void Deadline()
    {
        if (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() >= long.Parse(Env("RESDB_PROVIDER_SCALING_DEADLINE_UNIX_MS")))
            throw new TimeoutException("container_reuse_deadline");
    }
    private static void WriteNew(string path, object value)
    { using var output = new FileStream(path, FileMode.CreateNew); JsonSerializer.Serialize(output, value); output.Flush(true); }
    private static string Hash(string text) => Hash(Encoding.UTF8.GetBytes(text));
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
