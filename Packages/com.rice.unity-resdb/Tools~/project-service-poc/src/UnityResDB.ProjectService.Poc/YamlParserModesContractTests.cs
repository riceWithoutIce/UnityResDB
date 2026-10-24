#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Text;
using System.Text.Json;
using Provider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class YamlParserModesContractTests
{
    private const string SourceGuid = YamlEventPathsContractTests.SourceGuid;
    private const string TargetGuid = YamlEventPathsContractTests.TargetGuid;
    private const string SourcePath = "Assets/ParserModes.mat";
    private const string Header = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &21\nMaterial:\n";
    private const string Reference = "{fileID: 21, guid: " + TargetGuid + ", type: 2}";
    private static string Material => Header +
        "  m_SavedProperties:\n    m_Colors:\n      data:\n        ignored: " + Reference +
        "\n      data: 2\n      ordinary: 1\n      ordinary: 2\n" +
        "    m_Floats: [1, {x: 2}]\n    m_Ints: {}\n    m_TexEnvs:\n" +
        "      data:\n        second:\n          m_Texture: " + Reference +
        "\n      data:\n        second:\n          m_Texture: " + Reference +
        "\n  after: " + Reference + "\n--- !u!1 &2\nGameObject:\n  after: " + Reference + "\n";

    public static int Run(ProjectServicePaths paths)
    {
        var cases = new (string Name, Action Test)[]
        {
            ("parser_purposes_and_legacy_defaults", Purposes),
            ("parser_value_only_validates_without_internal_reference_handoff", Suppression),
            ("parser_material_order_paths_coordinates_and_next_document", Golden),
            ("parser_context_duplicate_policy_and_failure_matrix", Failures),
            ("parser_full_diagnostics_fingerprints_and_projection_equivalence", Diagnostics),
            ("parser_suppressed_cancellation_and_provider_failure_terminal", Cancellation),
            ("parser_strict_utf8_failure_independent_of_purpose", Encoding),
            ("parser_v4_range_reader_shared_provider_and_summaries", () => RangeProvider(paths))
        };
        var completed = new List<string>();
        foreach (var (name, test) in cases)
        {
            Console.WriteLine("YAML_PARSER_MODES_PRIMARY|" + name + "|starting");
            try { test(); }
            catch (Exception error) { Console.Error.WriteLine(name + ": " + error); return 1; }
            completed.Add(name);
            Console.WriteLine("YAML_PARSER_MODES_PRIMARY|" + name + "|passed");
        }
        paths.AssertOwned(paths.RunRoot);
        File.WriteAllText(Path.Combine(paths.RunRoot, "yaml-parser-modes-primary.json"),
            JsonSerializer.Serialize(new
            {
                schema = "unity-resdb-yaml-parser-modes-primary-v1",
                repository_identity = Env("REPOSITORY_IDENTITY"),
                source_snapshot_sha256 = Env("SOURCE_SHA256"),
                harness_build_sha256 = Env("HARNESS_BUILD_SHA256"),
                production_build_sha256 = Env("PRODUCTION_BUILD_SHA256"),
                expected_primary_count = cases.Length, completed_primary_names = completed,
                eliminated_work = suppressionEvidence,
                claim = "generated semantic equivalence and eliminated ResDB handoff only; no representative speedup"
            }));
        Console.WriteLine($"YAML parser modes primary fixtures: {completed.Count}/{cases.Length}");
        return 0;
    }

    private static string Env(string suffix) =>
        Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_" + suffix) ?? "unavailable";
    private static void Require(bool ok, string message) => YamlEventPathsContractTests.Require(ok, message);
    private static object? suppressionEvidence;

    private static void Purposes()
    {
        var parser = new Provider.YamlDotNetUnitySyntaxParser();
        var references = 0;
        var diagnostics = 0;
        var outcome = parser.Parse(new StringReader(Material), Provider.UnityYamlParsePurpose.StructureValidation,
            new(), _ => references++, _ => diagnostics++, CancellationToken.None);
        Require(outcome.Success && outcome.Summary == null && references == 0 && diagnostics > 0,
            "Structure-only purpose delivered a reference or ignored diagnostic sink.");
        outcome = parser.Parse(new StringReader(Material), null, CancellationToken.None);
        Require(outcome.Success && outcome.Summary is { DocumentCount: 2, Documents.Count: 2 } &&
            outcome.Summary.EventSha256?.Length == 64, "Legacy diagnostic defaults changed.");
        outcome = parser.ParseReferences(new StringReader(Material), _ => references++, CancellationToken.None);
        Require(outcome.Success && outcome.Summary == null && references > 0, "Legacy reference defaults changed.");
        outcome = parser.ParseReferences(new StringReader(Material), _ => { }, CancellationToken.None, true);
        Require(outcome.Success && outcome.Summary is { DocumentCount: 2, Documents.Count: 2, EventSha256: null },
            "Reference summary option lost V4 document evidence.");
    }

    private static void Suppression()
    {
        var yaml = Header + "  m_SavedProperties:\n    m_Colors:\n      data: " +
            new string('[', 48) + Reference + new string(']', 48) +
            "\n      ordinary: 1\n      ordinary: 2\n  after: " + Reference + "\n";
        var validated = 0;
        var validatedValue = 0;
        var delivered = new List<Provider.UnityYamlReferenceEvent>();
        var previousValidation = Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value;
        var previousReference = Provider.YamlDotNetUnitySyntaxParser.ReferenceNormalizationObserver.Value;
        var referenceNormalizations = 0;
        try
        {
            Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value = value =>
            {
                validated++;
                if (value.Processing == Provider.UnityYamlSubtreeProcessing.ValidateOnly) validatedValue++;
            };
            Provider.YamlDotNetUnitySyntaxParser.ReferenceNormalizationObserver.Value = () => referenceNormalizations++;
            var outcome = new Provider.YamlDotNetUnitySyntaxParser().ParseReferences(
                new StringReader(yaml), delivered.Add, CancellationToken.None);
            var key = delivered.FindIndex(item => item.IsKey && item.ScalarValue == "m_Colors");
            Require(outcome.Success && key >= 0 && delivered[key + 1].Kind == Provider.UnityYamlSyntaxEventKind.MappingStart &&
                delivered[key + 2].Kind == Provider.UnityYamlSyntaxEventKind.MappingEnd &&
                delivered[key + 1].Depth == delivered[key + 2].Depth &&
                delivered[key + 3].Kind == Provider.UnityYamlSyntaxEventKind.MappingEnd && delivered[key + 4].ScalarValue == "after" &&
                validatedValue > 100 && validated - delivered.Count > 100 &&
                referenceNormalizations == delivered.Count,
                "Suppressed content was delivered/normalized or was not validated with balanced resumption: " +
                JsonSerializer.Serialize(new { key, validated, validatedValue, referenceNormalizations, count = delivered.Count }));
            var facts = new List<Provider.NormalizedReferenceFact>();
            var consumer = Consumer(facts, new());
            foreach (var value in delivered) consumer.Accept(value);
            Require(facts.Count == 1 && facts[0].Evidence.FieldPath == "Material.after" &&
                consumer.SkippedValueEventCount == 1 && consumer.MaximumRetainedContainerDepth <= 3,
                "Consumer retained internal reference state or failed to resume.");
            var providerMessages = new List<Provider.ProviderFileMessage>();
            var providerRun = new Provider.UnityYamlReferenceProvider().Execute(
                new StringReader(yaml), "modes-suppression-cost", SourcePath, SourceGuid,
                new(256, 1_000_000), providerMessages.Add, _ => { }, CancellationToken.None);
            Require(providerRun.Success && providerRun.FactCount == 1 &&
                providerRun.PathMaterializationCount == 1 && providerRun.BatchCount == 1 &&
                providerRun.SerializedFactBytes > 0 && providerRun.SkippedValueEventCount == 1,
                "Material downstream cost receipt was incomplete.");
            suppressionEvidence = new { validated_events = validated, validated_value_events = validatedValue,
                reference_normalizations = referenceNormalizations, reference_deliveries = delivered.Count,
                internal_reference_deliveries = 0, suppressed_events = validated - delivered.Count,
                consumer_skipped_boundary_events = consumer.SkippedValueEventCount,
                maximum_reference_container_depth = consumer.MaximumRetainedContainerDepth,
                provider_fact_count = providerRun.FactCount,
                provider_path_materializations = providerRun.PathMaterializationCount,
                provider_batch_count = providerRun.BatchCount,
                provider_serialized_fact_bytes = providerRun.SerializedFactBytes,
                provider_skipped_value_events = providerRun.SkippedValueEventCount };
        }
        finally
        {
            Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value = previousValidation;
            Provider.YamlDotNetUnitySyntaxParser.ReferenceNormalizationObserver.Value = previousReference;
        }
    }

    private static Provider.UnityYamlReferenceEventConsumer Consumer(
        List<Provider.NormalizedReferenceFact> facts, List<Provider.ReferenceDiagnostic> diagnostics) =>
        new(SourceGuid, SourcePath, new(), facts.Add, diagnostics.Add);

    private static void Golden()
    {
        var messages = new List<Provider.ProviderFileMessage>();
        var diagnostics = new List<Provider.ReferenceDiagnostic>();
        var run = new Provider.UnityYamlReferenceProvider().Execute(new StringReader(Material), "modes-golden",
            SourcePath, SourceGuid, new(1, 1_000_000), messages.Add, diagnostics.Add, CancellationToken.None);
        var facts = messages.OfType<Provider.FactBatchProduced>().SelectMany(value => value.Batch.Facts).ToArray();
        AssertGolden(Material, facts);
        Require(run.Success && run.OccurrenceCount == 4 && run.FactCount == 4 && diagnostics.Count == 0 &&
            messages.Last() is Provider.FileCompleted && !messages.OfType<Provider.FileFailed>().Any(),
            "Provider output/terminal drifted.");
    }

    private static void AssertGolden(string yaml, IReadOnlyList<Provider.NormalizedReferenceFact> facts)
    {
        var expectedPaths = new[] { "Material.m_SavedProperties.m_TexEnvs.data[0].second.m_Texture",
            "Material.m_SavedProperties.m_TexEnvs.data[1].second.m_Texture", "Material.after", "GameObject.after" };
        var lines = yaml.Split('\n');
        var positions = lines.Select((line, index) => (line, index))
            .Where(item => item.line.Contains("m_Texture:", StringComparison.Ordinal) ||
                item.line.StartsWith("  after:", StringComparison.Ordinal)).ToArray();
        Require(facts.Count == 4 && positions.Length == 4, "Golden fixture/output count changed.");
        for (var i = 0; i < facts.Count; i++)
        {
            var document = i == 3 ? new Provider.SourceDocumentIdentity(1, 1, 2, false) : new(0, 21, 21, false);
            var expected = new Provider.NormalizedReferenceFact(SourceGuid, TargetGuid,
                Provider.ReferenceRelation.SerializedReference,
                new Provider.ProviderEvidence(SourcePath, document, expectedPaths[i],
                    positions[i].index + 1, positions[i].line.IndexOf(TargetGuid, StringComparison.Ordinal) + 1,
                    21, 2, "unity_yaml_v1"));
            Require(facts[i] == expected, "Independent ordered golden mismatch at " + i + ": " + JsonSerializer.Serialize(facts[i]));
        }
    }

    private static void Failures()
    {
        foreach (var purpose in Enum.GetValues<Provider.UnityYamlParsePurpose>())
        foreach (var diagnostics in new[] { new Provider.UnityYamlDiagnosticOptions(), new(true, true, true) })
        {
            foreach (var (body, code) in new[]
            {
                ("  custom: {a: 1, a: 2}\n", "duplicate_key"),
                ("  m_SavedProperties:\n    m_Colors: {}\n    m_Colors: {}\n", "duplicate_key"),
                ("  m_SavedProperties:\n    m_Colors:\n      broken: [1,\n", "yaml_syntax_error"),
                ("  m_SavedProperties:\n    m_Colors:\n      alias: *missing\n", "alias_not_supported"),
                ("  m_SavedProperties:\n    m_Colors:\n      <<: {x: 1}\n", "merge_key_not_supported"),
                ("  m_SavedProperties:\n    m_Colors:\n      x: &data value\n", "data_anchor_not_supported"),
                ("  m_SavedProperties:\n    m_Colors:\n      ? [x, y]\n      : value\n", "complex_mapping_key_not_supported"),
                ("  ref: {guid: " + TargetGuid + ", guid: " + TargetGuid + "}\n", "duplicate_key")
            })
            {
                var result = new Provider.YamlDotNetUnitySyntaxParser().Parse(new StringReader(Header + body),
                    purpose, diagnostics, _ => { }, _ => { }, CancellationToken.None);
                Require(!result.Success && result.FailureCode == code, purpose + ": expected " + code + ", got " + result.FailureCode);
            }
            // Existing ValueProperties policy accepts any repeated key in its
            // verified context; this refactor must not tighten it to data-only.
            Require(new Provider.YamlDotNetUnitySyntaxParser().Parse(new StringReader(Material), purpose,
                diagnostics, _ => { }, null, CancellationToken.None).Success, "Current duplicate semantics changed.");
        }
        foreach (var header in new[] { Header.Replace("!u!21", "!u!114", StringComparison.Ordinal),
            Header.Replace("Material:", "Custom:", StringComparison.Ordinal) })
        {
            var facts = new List<Provider.NormalizedReferenceFact>();
            var consumer = Consumer(facts, new());
            Require(new Provider.YamlDotNetUnitySyntaxParser().ParseReferences(new StringReader(header +
                "  m_SavedProperties:\n    m_Colors: " + Reference + "\n"), consumer.Accept, CancellationToken.None).Success && facts.Count == 1,
                "Value policy leaked into class/root lookalike.");
        }
    }

    private static void Diagnostics()
    {
        YamlEventPathsContractTests.DiagnosticEvents(); // Independent fixed fingerprint/coordinate golden.
        var parser = new Provider.YamlDotNetUnitySyntaxParser();
        var full = new List<Provider.UnityYamlSyntaxEvent>();
        var ordinary = parser.Parse(new StringReader(Material), full.Add, CancellationToken.None);
        var facts = new List<Provider.NormalizedReferenceFact>();
        var diagnostics = new List<Provider.ReferenceDiagnostic>();
        var consumer = Consumer(facts, diagnostics);
        var mixed = new List<Provider.UnityYamlSyntaxEvent>();
        var outcome = parser.Parse(new StringReader(Material), Provider.UnityYamlParsePurpose.ReferenceExtraction,
            new(true, true, true), consumer.Accept, mixed.Add, CancellationToken.None);
        Require(outcome.Success && ordinary.Success && full.SequenceEqual(mixed) &&
            ordinary.Summary!.EventSha256 == outcome.Summary!.EventSha256 && full.Any(value => value.ScalarValue == "ignored"),
            "Diagnostic stream/fingerprint was truncated by reference suppression.");
        AssertGolden(Material, facts);
        var fromFull = new List<Provider.NormalizedReferenceFact>();
        var fullConsumer = Consumer(fromFull, new());
        foreach (var value in full) fullConsumer.Accept(value);
        Require(facts.SequenceEqual(fromFull) && diagnostics.Count == 0, "Full-event Consumer compatibility changed.");
    }

    private static void Cancellation()
    {
        var previous = Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value;
        try
        {
            foreach (var purpose in Enum.GetValues<Provider.UnityYamlParsePurpose>())
            foreach (var options in new[] { new Provider.UnityYamlDiagnosticOptions(), new(true, true, true) })
            {
                using var parseCancellation = new CancellationTokenSource();
                Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value = value =>
                { if (value.ScalarValue == "cancel_here") parseCancellation.Cancel(); };
                var result = new Provider.YamlDotNetUnitySyntaxParser().Parse(new StringReader(Header +
                    "  m_SavedProperties:\n    m_Colors:\n      data: cancel_here\n"), purpose,
                    options, _ => { }, null, parseCancellation.Token);
                Require(!result.Success && result.FailureCode == "cancelled", "Purpose/options hid suppressed cancellation.");
            }
            using var cancellation = new CancellationTokenSource();
            var sawMarker = false;
            Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value = value =>
            { if (value.ScalarValue == "cancel_here") { sawMarker = true; cancellation.Cancel(); } };
            var yaml = Header + "  before0: " + Reference + "\n  before1: " + Reference +
                "\n  m_SavedProperties:\n    m_Colors:\n      data: cancel_here\n  after: " + Reference + "\n";
            var messages = new List<Provider.ProviderFileMessage>();
            var run = new Provider.UnityYamlReferenceProvider().Execute(new StringReader(yaml), "modes-cancel",
                SourcePath, SourceGuid, new(1, 1_000_000), messages.Add, null, cancellation.Token);
            var lifecycle = new Provider.ProviderAttemptLifecycleValidator(new(1, 1_000_000));
            Provider.ProviderAttemptTerminal? terminal = null;
            foreach (var message in messages) terminal = lifecycle.Accept(message) ?? terminal;
            Require(sawMarker && !run.Success && run.FailureCode == "cancelled" &&
                messages.OfType<Provider.FactBatchProduced>().Any() && messages.Last() is Provider.FileFailed { Cancelled: true } &&
                terminal is { CanCommit: false } && !messages.OfType<Provider.FileCompleted>().Any(),
                "Cancellation inside suppressed content lost failure or admitted provisional completion.");
        }
        finally { Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value = previous; }
    }

    private static void Encoding()
    {
        foreach (var purpose in Enum.GetValues<Provider.UnityYamlParsePurpose>())
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(Header + "  m_SavedProperties:\n    m_Colors:\n      data: ")
                .Concat(new byte[] { 0xff, 0x0a }).ToArray();
            using var stream = new MemoryStream(bytes);
            using var reader = new StreamReader(stream, new UTF8Encoding(false, true), true, 128);
            var outcome = new Provider.YamlDotNetUnitySyntaxParser().Parse(reader, purpose, new(), _ => { }, null, CancellationToken.None);
            Require(!outcome.Success && outcome.FailureCode == "invalid_utf8", "Invalid UTF-8 was hidden in " + purpose);
        }
    }

    private static void RangeProvider(ProjectServicePaths paths)
    {
        var root = paths.CreateCaseRoot("parser-modes-v4-reader");
        const string preceding = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!1 &1\nGameObject:\n  name: first\n";
        var rangeText = Header[(Header.IndexOf("---", StringComparison.Ordinal))..] +
            "  m_SavedProperties:\n    m_Colors: [{ignored: " + Reference + "}]\n  after: " + Reference + "\n";
        var source = Path.Combine(root, "lane.mat");
        File.WriteAllText(source, preceding + rangeText, new UTF8Encoding(false));
        var offset = System.Text.Encoding.UTF8.GetByteCount(preceding);
        var length = System.Text.Encoding.UTF8.GetByteCount(preceding + rangeText);
        using var handle = File.OpenHandle(source, FileMode.Open, FileAccess.Read, FileShare.Read);
        var range = new Provider.DocumentRangeV2RunnableRange(new(1, offset, length, true), new(1, offset, 1, 6, 0));
        // Same reader/provider/summary combination as V4 ParseRange. Full V4
        // planner/integrity/capacity acceptance is deliberately not claimed here.
        var created = Provider.DocumentRangeV2ReaderFactory.Create(handle, range, 4096, null, CancellationToken.None);
        using var stream = created.Stream;
        using var reader = created.Reader;
        var messages = new List<Provider.ProviderFileMessage>();
        var run = new Provider.UnityYamlReferenceProvider().Execute(reader, "v4-modes-range", SourcePath,
            SourceGuid, new(1, 1_000_000), messages.Add, null, CancellationToken.None, created.Map, true);
        var fact = messages.OfType<Provider.FactBatchProduced>().SelectMany(item => item.Batch.Facts).Single();
        var expectedLine = (preceding + rangeText).Split('\n').Select((line, index) => (line, index))
            .Single(item => item.line.StartsWith("  after:", StringComparison.Ordinal));
        Require(run.Success && run.SyntaxSummary is { DocumentCount: 1, Documents.Count: 1 } &&
            run.SyntaxSummary.Documents.Single() is { ClassId: 21, Anchor: 21, RootType: "Material" } &&
            fact.Evidence.SourceDocument == new Provider.SourceDocumentIdentity(1, 21, 21, false) &&
            fact.Evidence.FieldPath == "Material.after" && fact.Evidence.SourceLine == expectedLine.index + 1 &&
            fact.Evidence.SourceColumn == expectedLine.line.IndexOf(TargetGuid, StringComparison.Ordinal) + 1 &&
            stream.BytesRead == length - offset, "V4 shared lane parser failed summary/coordinate/bounded-range equivalence.");
    }
}
#endif
