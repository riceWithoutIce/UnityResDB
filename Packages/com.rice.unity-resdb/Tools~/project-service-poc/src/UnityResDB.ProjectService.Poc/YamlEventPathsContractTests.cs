#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Provider = Rice.UnityResDB.UnityYamlProvider;
using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class YamlEventPathsContractTests
{
    public const int ExpectedPrimaryCount = 14;
    internal const string SourceGuid = "81000000000000000000000000000001";
    internal const string TargetGuid = "81000000000000000000000000000002";
    internal const string LogicalPath = "Assets/EventPaths.asset";
    internal const string Header = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!1 &1\nGameObject:\n";
    private const string Reference = "{fileID: 21, guid: " + TargetGuid + ", type: 2}";
    internal static string GoldenYaml => Header +
        "  ordinary:\n    guidText: " + TargetGuid + "\n    items:\n" +
        "    - ignored\n    - nested:\n        'a.b':\n          '':\n" +
        "            '\"\\雪😀': " + Reference + "\n" +
        "  after: " + Reference + "\n";
    internal const string EscapedPath = "GameObject.ordinary.items[1].nested[\"a.b\"][\"\"][\"\\u0022\\\\\\u96EA\\uD83D\\uDE00\"]";

    public static int Run(ProjectServicePaths paths)
    {
        object? reduction = null;
        var cases = new (string Name, Action Test)[]
        {
            ("yaml_paths_nested_sparse_escaped_unicode_stable", Golden),
            ("yaml_paths_dense_key_order_relations_and_pseudo_rejection", Dense),
            ("yaml_paths_null_local_diagnostic_payloads", Diagnostics),
            ("yaml_paths_multiple_documents_and_coordinate_transform", Coordinates),
            ("yaml_events_enabled_diagnostic_golden_fingerprint", DiagnosticEvents),
            ("yaml_events_validation_failures_provisional_cleanup", () => Failures(paths, false).GetAwaiter().GetResult()),
            ("yaml_events_cancellation_provisional_cleanup", () => Failures(paths, true).GetAwaiter().GetResult()),
            ("yaml_paths_actual_ordinary_worker_exact_database", () => IndexWorkerContractTests.RunYamlEventPathsWorkerGolden(paths)),
            ("yaml_events_paths_bounded_reduction", () => reduction = Reduction()),
            ("material_legacy_collections_preserve_texture_occurrences", MaterialLegacyCollections),
            ("material_value_skip_context_isolation_and_bounded_state", MaterialValueSkip),
            ("material_reference_and_unsupported_duplicates_rejected", MaterialDuplicateFailures),
            ("material_skips_preserve_syntax_and_cancellation", MaterialSkipFailures),
            ("material_diagnostic_and_reference_events_agree", MaterialDiagnosticParity)
        };
        var completed = new List<string>();
        foreach (var item in cases)
        {
            Console.WriteLine("YAML_EVENT_PATHS_PRIMARY|" + item.Name + "|starting");
            try { item.Test(); }
            catch (Exception error) { Console.Error.WriteLine(item.Name + ": " + error); return 1; }
            completed.Add(item.Name);
            Console.WriteLine("YAML_EVENT_PATHS_PRIMARY|" + item.Name + "|passed");
        }
        Require(completed.Count == ExpectedPrimaryCount && completed.Distinct().Count() == ExpectedPrimaryCount,
            "Missing or duplicated primary case.");
        // Immutable primary receipt is closed before the adjacent suite can fail.
        Write(paths, "yaml-event-paths-primary.json", new
        {
            schema = "unity-resdb-yaml-event-paths-primary-v1",
            repository_identity = Env("REPOSITORY_IDENTITY"), source_snapshot_sha256 = Env("SOURCE_SHA256"),
            harness_build_sha256 = Env("HARNESS_BUILD_SHA256"), production_build_sha256 = Env("PRODUCTION_BUILD_SHA256"),
            expected_primary_count = ExpectedPrimaryCount, completed_primary_names = completed,
            reduction_evidence = reduction,
            claim = "bounded generated eliminated work only; no representative speedup or elapsed-time ratio"
        });
        Console.WriteLine($"YAML event/path primary fixtures: {ExpectedPrimaryCount}/{ExpectedPrimaryCount}; primary evidence saved before adjacent dispatch");
        var adjacent = IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused(paths);
        foreach (var item in adjacent)
        {
            Console.WriteLine($"YAML_EVENT_PATHS_ADJACENT|{item.Name}|{(item.Passed ? "passed" : "failed")}");
            if (!item.Passed) Console.Error.WriteLine(item.Name + ": " + item.Difference);
        }
        Write(paths, "yaml-event-paths-adjacent.json", new
        {
            schema = "unity-resdb-yaml-event-paths-adjacent-v1",
            source_snapshot_sha256 = Env("SOURCE_SHA256"),
            results = adjacent.Select(item => new { name = item.Name, passed = item.Passed }).ToArray()
        });
        Require(adjacent.Count == 9 && adjacent.Select(item => item.Name).Distinct().Count() == 9 && adjacent.All(item => item.Passed),
            "Adjacent suite incomplete or failed.");
        return 0;
    }

    private static string Env(string suffix)
    {
        var value = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_" + suffix);
        Require(value is { Length: 64 } && value.All(char.IsAsciiHexDigit), "Missing validation identity: " + suffix);
        return value!;
    }
    private static void Write(ProjectServicePaths paths, string name, object value)
    {
        var path = Path.Combine(paths.RunRoot, name);
        paths.AssertOwned(path);
        using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        JsonSerializer.Serialize(output, value);
        output.Flush(true);
    }

    private static (Provider.UnityYamlProviderRunResult Run, Provider.NormalizedReferenceFact[] Facts,
        Provider.ReferenceDiagnostic[] Diagnostics) Execute(string yaml, Provider.UnityYamlCoordinateMap? map = null)
    {
        var messages = new List<Provider.ProviderFileMessage>();
        var diagnostics = new List<Provider.ReferenceDiagnostic>();
        var run = new Provider.UnityYamlReferenceProvider().Execute(new StringReader(yaml), "event-paths",
            LogicalPath, SourceGuid, new(1, 1_000_000), messages.Add, diagnostics.Add,
            CancellationToken.None, map);
        Require(run.Success && run.SyntaxSummary == null && messages.Last() is Provider.FileCompleted,
            "Production Provider failed or enabled ordinary summaries: " + run.FailureCode);
        return (run, messages.OfType<Provider.FactBatchProduced>().SelectMany(item => item.Batch.Facts).ToArray(), diagnostics.ToArray());
    }

    private static Provider.NormalizedReferenceFact Fact(string path, long line, long column,
        Provider.ReferenceRelation relation = Provider.ReferenceRelation.SerializedReference,
        Provider.SourceDocumentIdentity? document = null) => new(SourceGuid, TargetGuid, relation,
            new(LogicalPath, document ?? new(0, 1, 1, false), path, line, column, 21, 2, "unity_yaml_v1"));

    private const string MaterialHeader = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &1\nMaterial:\n";
    private static string LegacyMaterial => MaterialHeader +
        "  serializedVersion: 3\n  m_Shader: " + Reference + "\n" +
        "  m_SavedProperties:\n    serializedVersion: 2\n    m_TexEnvs:\n" +
        "      data:\n        first: {name: _MainTex}\n        second:\n          m_Texture: " + Reference + "\n" +
        "      data:\n        first: {name: _OtherTex}\n        second:\n          m_Texture: " + Reference + "\n" +
        "    m_Floats:\n      data: {first: {name: _A}, second: 1}\n      data: {first: {name: _B}, second: 2}\n" +
        "    m_Ints:\n      data: {first: {name: _C}, second: 3}\n      data: {first: {name: _D}, second: 4}\n" +
        "    m_Colors:\n      data: {first: {name: _Color}, second: {r: 1, g: 0, b: 0, a: 1}}\n" +
        "      data: {first: {name: _TintColor}, second: {r: 0, g: 1, b: 0, a: 1}}\n" +
        "  after: " + Reference + "\n";

    private static void MaterialLegacyCollections()
    {
        var actual = Execute(LegacyMaterial);
        Require(actual.Facts.Select(f => f.Evidence.FieldPath).SequenceEqual(new[]
        {
            "Material.m_Shader",
            "Material.m_SavedProperties.m_TexEnvs.data[0].second.m_Texture",
            "Material.m_SavedProperties.m_TexEnvs.data[1].second.m_Texture",
            "Material.after"
        }) && actual.Run.OccurrenceCount == 4 && actual.Diagnostics.Length == 0,
            "Legacy entries, repeated target occurrences or skip exit lost references.");
        Require(actual.Facts.Select(f => f.Evidence.SourceLine).SequenceEqual(new long[] { 6, 13, 17, 27 }) &&
            actual.Facts[1].Evidence.SourceColumn == 41 && actual.Facts[2].Evidence.SourceColumn == 41,
            "Legacy source coordinates changed.");
        var modern = Execute(MaterialHeader + "  m_SavedProperties:\n    m_TexEnvs:\n    - _MainTex:\n        m_Texture: " + Reference + "\n");
        Require(modern.Facts.Single().Evidence.FieldPath ==
            "Material.m_SavedProperties.m_TexEnvs[0]._MainTex.m_Texture", "Modern texture path changed.");
    }

    private static void MaterialValueSkip()
    {
        var parser = new Provider.YamlDotNetUnitySyntaxParser();
        foreach (var property in new[] { "m_Colors", "m_Floats", "m_Ints" })
        {
            var facts = new List<Provider.NormalizedReferenceFact>();
            var consumer = new Provider.UnityYamlReferenceEventConsumer(SourceGuid, LogicalPath, new(), facts.Add, _ => { });
            var body = "  m_SavedProperties:\n    " + property + ":\n      data:\n        nested: " +
                new string('[', 40) + Reference + new string(']', 40) + "\n      data: " + Reference + "\n" +
                "  after: " + Reference + "\n";
            var result = parser.ParseReferences(new StringReader(MaterialHeader + body), consumer.Accept, CancellationToken.None);
            Require(result.Success && facts.Count == 1 && facts[0].Evidence.FieldPath == "Material.after" &&
                consumer.SkippedValueEventCount == 1 && consumer.MaximumRetainedContainerDepth <= 3 &&
                consumer.PathMaterializationCount == 1, "Value subtree still underwent reference analysis: " + property);

            var lookalike = "  m_SavedProperties:\n    " + property + ": " + Reference + "\n";
            Require(Execute(Header + lookalike).Facts.Length == 1 &&
                Execute(MaterialHeader.Replace("!u!21", "!u!114", StringComparison.Ordinal) + lookalike).Facts.Length == 1 &&
                Execute(MaterialHeader + "  custom:\n  " + lookalike.Replace("\n", "\n  ", StringComparison.Ordinal).TrimEnd() + "\n").Facts.Length == 1,
                "Value skip leaked to another root, class ID or nested lookalike.");
        }
        var values = Execute(MaterialHeader + "  m_SavedProperties:\n    m_Colors:\n    - _Color: " + Reference +
            "\n    m_Floats: {}\n    m_Ints: []\n  after: " + Reference + "\n");
        Require(values.Facts.Length == 1 && values.Facts[0].Evidence.FieldPath == "Material.after",
            "Modern/empty skipped collections did not restore parent state.");
    }

    private static void MaterialDuplicateFailures()
    {
        foreach (var field in new[] { "guid", "fileID", "type" })
        {
            var duplicate = field == "guid" ? TargetGuid : field == "fileID" ? "21" : "2";
            var reference = Reference[..^1] + ", " + field + ": " + duplicate + "}";
            MaterialRequireFailure(MaterialHeader + "  m_SavedProperties:\n    m_TexEnvs:\n      data:\n        second:\n          m_Texture: " + reference + "\n", "duplicate_key");
        }
        MaterialRequireFailure(MaterialHeader + "  custom:\n    data: 1\n    data: 2\n", "duplicate_key");
        MaterialRequireFailure(MaterialHeader + "  m_SavedProperties:\n    m_Colors: {}\n    m_Colors: {}\n", "duplicate_key");
        // The semantic consumer independently rejects repeated PPtr scalars,
        // even when a caller supplies normalized events without the syntax wrapper.
        var events = new List<Provider.UnityYamlReferenceEvent>();
        Require(new Provider.YamlDotNetUnitySyntaxParser().ParseReferences(
            new StringReader(MaterialHeader + "  ref: " + Reference + "\n"), events.Add, CancellationToken.None).Success,
            "Reference fixture did not parse.");
        var consumer = new Provider.UnityYamlReferenceEventConsumer(SourceGuid, LogicalPath, new(), _ => { }, _ => { });
        var guid = events.FindIndex(e => e.IsKey && e.ScalarValue == "guid");
        try
        {
            foreach (var item in events.Take(guid + 2)) consumer.Accept(item);
            consumer.Accept(events[guid]);
            throw new InvalidOperationException("Semantic duplicate GUID silently overwrote the first value.");
        }
        catch (Provider.UnityYamlParseException error) { Require(error.Code == "duplicate_key", "Wrong semantic duplicate failure."); }
    }

    private static void MaterialRequireFailure(string yaml, string code)
    {
        var messages = new List<Provider.ProviderFileMessage>();
        var run = new Provider.UnityYamlReferenceProvider().Execute(new StringReader(yaml), "material-failure",
            LogicalPath, SourceGuid, new(1, 1_000_000), messages.Add, null, CancellationToken.None);
        Require(!run.Success && run.FailureCode == code && messages.Last() is Provider.FileFailed &&
            !messages.OfType<Provider.FileCompleted>().Any(), "Material failure was hidden: " + code);
    }

    private static void MaterialSkipFailures()
    {
        foreach (var (body, code) in new[]
        {
            ("      broken: [1,\n", "yaml_syntax_error"),
            ("      alias: *missing\n", "alias_not_supported"),
            ("      <<: {a: 1}\n", "merge_key_not_supported")
        }) MaterialRequireFailure(MaterialHeader + "  m_SavedProperties:\n    m_Colors:\n" + body, code);

        using var cancellation = new CancellationTokenSource();
        var facts = new List<Provider.NormalizedReferenceFact>();
        var consumer = new Provider.UnityYamlReferenceEventConsumer(SourceGuid, LogicalPath, new(), facts.Add, _ => { });
        var previous = Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value;
        try
        {
            Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value = value =>
            { if (value.ScalarValue == "cancel_here") cancellation.Cancel(); };
            var outcome = new Provider.YamlDotNetUnitySyntaxParser().ParseReferences(
                new StringReader(MaterialHeader + "  m_SavedProperties:\n    m_Colors:\n      data: cancel_here\n  after: " + Reference + "\n"),
                consumer.Accept, cancellation.Token);
            Require(!outcome.Success && outcome.FailureCode == "cancelled" && facts.Count == 0,
                "Cancellation was not observed inside the value subtree.");
        }
        finally { Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value = previous; }
    }

    private static void MaterialDiagnosticParity()
    {
        var full = new List<Provider.UnityYamlSyntaxEvent>();
        var light = new List<Provider.UnityYamlReferenceEvent>();
        var parser = new Provider.YamlDotNetUnitySyntaxParser();
        var diagnostic = parser.Parse(new StringReader(LegacyMaterial), full.Add, CancellationToken.None);
        var references = parser.ParseReferences(new StringReader(LegacyMaterial), light.Add, CancellationToken.None);
        Require(diagnostic.Success && references.Success && diagnostic.Summary!.EventCount == full.Count &&
            full.Count > light.Count && light.All(value =>
                full.Select(Provider.UnityYamlReferenceEvent.FromDiagnostic).Contains(value)) &&
            full.Any(e => e.ScalarValue == "_TintColor"), "Value skip changed raw diagnostics or reference event coordinates.");
        var facts = new List<Provider.NormalizedReferenceFact>();
        var consumer = new Provider.UnityYamlReferenceEventConsumer(SourceGuid, LogicalPath, new(), facts.Add, _ => { });
        foreach (var value in full) consumer.Accept(value);
        Require(facts.SequenceEqual(Execute(LegacyMaterial).Facts), "Diagnostic consumer diverged from ordinary extraction.");
    }

    internal static void Golden()
    {
        var result = Execute(GoldenYaml);
        Require(result.Facts.SequenceEqual(new[] { Fact(EscapedPath, 12, 41), Fact("GameObject.after", 13, 29) }) &&
            result.Diagnostics.Length == 0 && result.Run.OccurrenceCount == 2,
            "Nested paths, escaping, coordinates, descendants or frozen emitted Evidence changed: " +
            JsonSerializer.Serialize(result.Facts));
        var matrix = Execute(Header + "  matrix:\n  - - " + Reference + "\n");
        Require(matrix.Facts.SequenceEqual(new[] { Fact("GameObject.matrix[0][0]", 6, 26) }),
            "Nested sequence indices changed.");
    }

    internal static void Dense()
    {
        var yaml = Header + "  fake: {fileID: 21, guid: bad, ordinary: yes}\n" +
            "  order0: {type: 2, guid: " + TargetGuid + ", fileID: 21}\n" +
            "  order1: {guid: " + TargetGuid + ", fileID: 21, type: 2}\n" +
            "  m_SourcePrefab:\n  - " + Reference + "\n" +
            "--- !u!21 &22\nMaterial:\n  m_Shader: " + Reference + "\n" +
            "--- !u!114 &33\nMonoBehaviour:\n  m_Script: " + Reference + "\n";
        var result = Execute(yaml);
        Require(result.Facts.SequenceEqual(new[]
        {
            Fact("GameObject.order0", 6, 27), Fact("GameObject.order1", 7, 18),
            Fact("GameObject.m_SourcePrefab[0]", 9, 24, Provider.ReferenceRelation.PrefabSource),
            Fact("Material.m_Shader", 12, 32, Provider.ReferenceRelation.MaterialShader, new(1, 21, 22, false)),
            Fact("MonoBehaviour.m_Script", 15, 32, Provider.ReferenceRelation.ComponentScript, new(2, 114, 33, false))
        }) && result.Run.OccurrenceCount == 5 && result.Diagnostics.Length == 0,
            "Dense key order, pseudo-reference rejection or relation semantics changed: " + JsonSerializer.Serialize(result.Facts));
        foreach (var fields in new[]
        {
            "fileID: 21, guid: " + TargetGuid + ", type: 2", "fileID: 21, type: 2, guid: " + TargetGuid,
            "guid: " + TargetGuid + ", fileID: 21, type: 2", "guid: " + TargetGuid + ", type: 2, fileID: 21",
            "type: 2, fileID: 21, guid: " + TargetGuid, "type: 2, guid: " + TargetGuid + ", fileID: 21"
        })
        {
            var line = "  ref: {" + fields + "}\n";
            // Input coordinates are calculated independently of parser events.
            var permutation = Execute(Header + line);
            Require(permutation.Facts.SequenceEqual(new[] { Fact("GameObject.ref", 5,
                line.IndexOf(TargetGuid, StringComparison.Ordinal) + 1) }), "Reference key permutation changed output.");
        }
    }

    internal static void Diagnostics()
    {
        const string zero = "00000000000000000000000000000000";
        var yaml = Header + "  null: {fileID: 0}\n  local: {type: 2, fileID: -42}\n" +
            "  zero: {guid: " + zero + ", fileID: 0, type: 0}\n";
        var result = Execute(yaml);
        Require(result.Facts.Length == 0 && result.Run.DiagnosticCount == 3 && result.Run.OccurrenceCount == 3 &&
            result.Diagnostics.SequenceEqual(new[]
            {
                new Provider.ReferenceDiagnostic("null_reference", Provider.ReferenceRelation.SerializedReference,
                    LogicalPath, new(0, 1, 1, false), "GameObject.null", 5, 18, null, "0", null),
                new Provider.ReferenceDiagnostic("local_reference_ignored", Provider.ReferenceRelation.SerializedReference,
                    LogicalPath, new(0, 1, 1, false), "GameObject.local", 6, 28, null, "-42", "2"),
                new Provider.ReferenceDiagnostic("null_reference", Provider.ReferenceRelation.SerializedReference,
                    LogicalPath, new(0, 1, 1, false), "GameObject.zero", 7, 16, zero, "0", "0")
            }), "Detailed null/local diagnostics changed: " + JsonSerializer.Serialize(result.Diagnostics));
    }

    internal static void Coordinates()
    {
        var yaml = Header.Replace("&1\n", "&1 stripped\n", StringComparison.Ordinal) +
            "  ref: " + Reference + "\n--- !u!21 &2\nMaterial:\n  ref: " + Reference + "\n";
        var result = Execute(yaml, new(7, 100));
        Require(result.Facts.SequenceEqual(new[]
        {
            Fact("GameObject.ref", 105, 27, document: new(7, 1, 1, true)),
            Fact("Material.ref", 108, 27, document: new(8, 21, 2, false))
        }), "Document identities/stripped/coordinate transforms changed: " + JsonSerializer.Serialize(result.Facts));
        var events = new List<Provider.UnityYamlReferenceEvent>();
        Require(new Provider.YamlDotNetUnitySyntaxParser().ParseReferences(new StringReader(yaml), events.Add,
            CancellationToken.None, retainDocumentSummaries: true) is { Success: true, Summary.DocumentCount: 2, Summary.Documents.Count: 2 },
            "Required V4 document summary/count policy changed.");
        var start = new Provider.UnityYamlCoordinateMap(7, 100).Transform(events.First(item => item.Envelope != null));
        Require(start.Envelope!.SourceLine == 103 && start.DocumentIndex == 7, "Envelope coordinate was not transformed.");
    }

    internal static void DiagnosticEvents()
    {
        var events = new List<Provider.UnityYamlSyntaxEvent>();
        var result = new Provider.YamlDotNetUnitySyntaxParser().Parse(new StringReader(Header + "  a: value\n"),
            events.Add, CancellationToken.None);
        var kinds = new[] { "StreamStart", "DocumentStart", "MappingStart", "Scalar", "MappingStart", "Scalar", "Scalar", "MappingEnd", "MappingEnd", "DocumentEnd", "StreamEnd" };
        var depths = new[] { 0, 0, 0, 1, 1, 2, 2, 1, 0, 0, 0 };
        var expected = new StringBuilder();
        for (var i = 0; i < kinds.Length; i++)
        {
            var scalar = i == 3 ? "GameObject" : i == 5 ? "a" : i == 6 ? "value" : null;
            expected.Append(string.Join("|", kinds[i], i == 0 ? -1 : 0, depths[i],
                scalar != null ? "Plain" : i is 2 or 4 ? "Block" : "",
                i == 2 ? "tag:unity3d.com,2011:1" : i is 3 or 4 or 5 or 6 ? "?" : "", i == 2 ? "1" : "",
                i is 3 or 5 ? "key" : "value", scalar?.Length ?? 0,
                scalar == null ? "" : Hash(scalar), i == 1 ? "1" : "", i == 1 ? "1" : "", "")).Append('\n');
        }
        var scalars = events.Where(item => item.Kind == Provider.UnityYamlSyntaxEventKind.Scalar).ToArray();
        Require(result.Success && result.Summary is { DocumentCount: 1, MappingCount: 2, ScalarCount: 3, EventCount: 11 } &&
            events.Select(item => item.Kind.ToString()).SequenceEqual(kinds) && events.Select(item => item.Depth).SequenceEqual(depths) &&
            result.Summary.EventSha256 == Hash(expected.ToString()) &&
            scalars.Select(item => (item.StartLine, item.StartColumn, item.EndLine, item.EndColumn))
                .SequenceEqual(new[] { (4L, 1L, 4L, 11L), (5L, 3L, 5L, 4L), (5L, 6L, 5L, 11L) }) &&
            scalars.All(item => item.Tag == "?" && item.Anchor == null && item.ScalarSha256 == Hash(item.ScalarValue!)) &&
            result.Summary.ScalarStyles["Plain"] == 3 && result.Summary.Documents.Single() == new Provider.UnityYamlDocumentSummary(0, 1, 1, false, 3, "GameObject"),
            "Enabled diagnostic fields, golden fingerprint or positions changed: " + JsonSerializer.Serialize(events));
    }

    internal static async Task Failures(ProjectServicePaths paths, bool cancel)
    {
        var failures = cancel ? new[] { (Text: "", Code: "cancelled") } : new[]
        {
            ("  a: 1\n  a: 2\n", "duplicate_key"), ("  bad: [1,\n", "yaml_syntax_error"),
            ("  bad: {guid: xyz}\n", "invalid_guid"), ("  bad: {fileID: nope}\n", "invalid_file_id"),
            ("  bad: {fileID: 1, type: nope}\n", "invalid_serialized_type"),
            ("  bad: {fileID: [1]}\n", "invalid_object_reference"),
            ("  bad: *alias\n", "alias_not_supported"), ("  bad: {<<: {x: 1}}\n", "merge_key_not_supported"),
            ("  ? [a, b]\n  : value\n", "complex_mapping_key_not_supported"),
            ("  bad: &data value\n", "data_anchor_not_supported")
        };
        for (var index = 0; index < failures.Length; index++)
        {
            var (suffix, code) = failures[index];
            await using var writer = new Aggregator.SingleWriterFactAggregator(Path.Combine(paths.CreateCaseRoot("event-paths-fail-" + cancel + index), "candidate.sqlite"),
                new(32, 4, new(1, 1_000_000), new(2, 1_000_000)));
            void Publish(Aggregator.AggregatorMessage value) => writer.PublishAsync(value).AsTask().GetAwaiter().GetResult();
            Publish(new Aggregator.AssetIdentityAccepted(new(SourceGuid, LogicalPath, "yaml_candidate",
                Aggregator.AssetNodeKind.Structured, Aggregator.OutgoingCoverageKind.Structured,
                new string('a', 64), new string('b', 64), Aggregator.SourceEvidenceKinds.ContentSha256V1, new string('b', 64), 1)));
            Publish(new Aggregator.CandidateCatalogCompleted(1, 0, 0, 0));
            var bridge = new Aggregator.ProviderAttemptAggregatorBridge(writer, new(1, 1_000_000));
            using var cancellation = new CancellationTokenSource();
            Provider.FileFailed? terminal = null;
            var run = new Provider.UnityYamlReferenceProvider().Execute(new StringReader(Header + "  ok0: " + Reference + "\n  ok1: " + Reference + "\n" + suffix),
                "failed", LogicalPath, SourceGuid, new(1, 1_000_000), message =>
                {
                    bridge.Accept(message);
                    if (message is Provider.FileFailed failure) terminal = failure;
                    if (cancel && message is Provider.FactBatchProduced) cancellation.Cancel();
                }, null, cancellation.Token);
            var database = writer.CompleteAsync().GetAwaiter().GetResult().Database;
            Require(!run.Success && run.FailureCode == code && terminal is { ProvisionalFactCount: 1, ProvisionalBatchCount: 1 } &&
                terminal.Cancelled == cancel && database.ProvisionalFactCount == 0 && database.EvidenceCount == 0 && database.EdgeCount == 0,
                "Failure reason or provisional cleanup changed: expected " + code + ", got " + run.FailureCode);
        }
    }

    private static object Reduction()
    {
        const int branches = 256;
        var yaml = Header + string.Concat(Enumerable.Range(0, branches).Select(index =>
            $"  branch{index}:\n    items:\n    - node: {{name: ordinary, values: [1, 2, 3]}}\n")) + "  final: " + Reference + "\n";
        var parser = new Provider.YamlDotNetUnitySyntaxParser();
        var fullEvents = 0;
        var lightEvents = 0;
        Action<Provider.UnityYamlSyntaxEvent> diagnostic = _ => fullEvents++;
        Action<Provider.UnityYamlReferenceEvent> lightweight = _ => lightEvents++;
        long Measure(Action action) { var before = GC.GetAllocatedBytesForCurrentThread(); action(); return GC.GetAllocatedBytesForCurrentThread() - before; }
        void Full() => Require(parser.Parse(new StringReader(yaml), diagnostic, CancellationToken.None, false, false, false).Success, "Full handoff failed.");
        void Light() => Require(parser.ParseReferences(new StringReader(yaml), lightweight, CancellationToken.None).Success, "Light handoff failed.");
        Full(); Light(); fullEvents = 0; lightEvents = 0;
        var diagnosticObjects = 0;
        var fullObjects = 0;
        var lightObjects = 0;
        long fullBytes;
        long lightBytes;
        var previousObserver = Provider.YamlDotNetUnitySyntaxParser.DiagnosticEventObserver.Value;
        try
        {
            Provider.YamlDotNetUnitySyntaxParser.DiagnosticEventObserver.Value = () => diagnosticObjects++;
            fullBytes = Measure(Full);
            fullObjects = diagnosticObjects;
            diagnosticObjects = 0;
            lightBytes = Measure(Light);
            lightObjects = diagnosticObjects;
        }
        finally { Provider.YamlDotNetUnitySyntaxParser.DiagnosticEventObserver.Value = previousObserver; }
        Require(fullEvents == lightEvents && fullEvents > 1000 && lightBytes < fullBytes &&
            fullObjects == fullEvents && lightObjects == 0 &&
            typeof(Provider.UnityYamlReferenceEvent).IsValueType && !typeof(Provider.UnityYamlSyntaxEvent).IsValueType,
            "Actual parser handoff did not reduce generated allocations.");
        var facts = new List<Provider.NormalizedReferenceFact>();
        var consumer = new Provider.UnityYamlReferenceEventConsumer(SourceGuid, LogicalPath, new(), facts.Add, _ => { });
        var priorEagerPaths = 0;
        Require(parser.ParseReferences(new StringReader(yaml), value =>
        {
            if (value.Kind is Provider.UnityYamlSyntaxEventKind.MappingStart or Provider.UnityYamlSyntaxEventKind.SequenceStart && value.Depth > 0) priorEagerPaths++;
            consumer.Accept(value);
        }, CancellationToken.None).Success && facts.Single().Evidence.FieldPath == "GameObject.final" &&
            consumer.PathMaterializationCount == 1 && priorEagerPaths == branches * 5 + 2,
            "Deferred path materialization work did not match actual traversal.");
        return new { branches, parser_events = fullEvents, previous_full_diagnostic_event_objects = fullObjects,
            ordinary_full_diagnostic_event_objects = lightObjects, diagnostic_handoff_allocated_bytes = fullBytes,
            lightweight_handoff_allocated_bytes = lightBytes, previous_eager_full_path_constructions = priorEagerPaths,
            actual_deferred_full_path_constructions = consumer.PathMaterializationCount,
            note = "same production parser, summaries/fingerprints disabled in both allocation samples; baseline uses supported full diagnostic sink; path counter compiled only for Harness" };
    }

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    internal static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}

internal static partial class IndexWorkerContractTests
{
    internal static void RunYamlEventPathsWorkerGolden(ProjectServicePaths paths)
    {
        using var worker = new IndexWorkerContractContext(paths, "event-paths-worker");
        worker.AddStandaloneAsset(YamlEventPathsContractTests.LogicalPath, YamlEventPathsContractTests.SourceGuid,
            "yaml_candidate", Encoding.UTF8.GetBytes(YamlEventPathsContractTests.GoldenYaml));
        var manifest = worker.PublishManifest("event-paths-worker");
        var result = worker.Launcher.ExecuteAsync(worker.CreateRequest("event-paths-worker", manifest, worker.DefaultLimits())).GetAwaiter().GetResult();
        var active = worker.CreatePublisher().ReadActive() ?? throw new InvalidOperationException("Worker did not publish.");
        using var connection = OpenReadOnly(active.DatabasePath);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT source_guid, target_guid, relation, source_path, provider, document_index, document_class_id, document_anchor, document_stripped, field_path, source_line, source_column, target_file_id, serialized_type FROM reference_evidence WHERE provider = 'unity_yaml_v1' ORDER BY source_line;";
        using var rows = command.ExecuteReader();
        var count = 0;
        var expectedPaths = new[] { YamlEventPathsContractTests.EscapedPath, "GameObject.after" };
        var expectedColumns = new[] { 41L, 29L };
        while (rows.Read())
        {
            YamlEventPathsContractTests.Require(count < 2 && rows.GetString(0) == YamlEventPathsContractTests.SourceGuid &&
                rows.GetString(1) == YamlEventPathsContractTests.TargetGuid && rows.GetString(2) == "serialized_reference" &&
                rows.GetString(3) == YamlEventPathsContractTests.LogicalPath && rows.GetString(4) == "unity_yaml_v1" &&
                rows.GetInt64(5) == 0 && rows.GetInt64(6) == 1 && rows.GetInt64(7) == 1 && rows.GetInt64(8) == 0 &&
                rows.GetString(9) == expectedPaths[count] && rows.GetInt64(10) == count + 12 &&
                rows.GetInt64(11) == expectedColumns[count] && rows.GetInt64(12) == 21 && rows.GetInt64(13) == 2,
                "Actual ordinary Worker database differs from golden Facts/Evidence.");
            count++;
        }
        YamlEventPathsContractTests.Require(result.Published && result.CandidateStatus == "valid_complete" && count == 2 &&
            result.Performance.OrdinaryProviderAttemptCount == 1, "Worker bypassed ordinary route or lost occurrences.");
    }
}
#endif
