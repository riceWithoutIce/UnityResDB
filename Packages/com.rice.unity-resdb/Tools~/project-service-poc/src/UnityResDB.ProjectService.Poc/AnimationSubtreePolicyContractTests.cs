#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Text;
using System.Text.Json;
using Provider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class AnimationSubtreePolicyContractTests
{
    private const string SourceGuid = "0123456789abcdef0123456789abcdef";
    private const string TargetGuid = "fedcba9876543210fedcba9876543210";
    private const string PathName = "Assets/Generated.anim";
    private const string Reference = "{fileID: 1, guid: " + TargetGuid + ", type: 3}";
    private const Provider.UnityYamlResourceProfile Candidate = Provider.UnityYamlResourceProfile.ValueDenseCandidate;
    private static object? workEvidence;
    private static readonly string[] Families = { "m_RotationCurves", "m_EulerCurves", "m_PositionCurves", "m_ScaleCurves" };

    public static int Run(ProjectServicePaths paths)
    {
        var cases = new (string Name, Action Test)[]
        {
            ("accepted_block_independent_facts_and_diagnostics", Golden),
            ("flow_empty_multiple_sequences_and_families", FlowAndEmpty),
            ("class_root_nested_lookalikes_and_document_reset", ContextGuards),
            ("candidate_reference_and_unknown_shape_fail_closed", ShapeFailures),
            ("default_and_other_profiles_unchanged", DefaultProfiles),
            ("generic_duplicate_syntax_alias_controls", ValidationFailures),
            ("suppressed_cancellation_utf8_and_noncommittable_terminal", CancellationAndEncoding),
            ("equal_input_parser_counts_and_removed_reference_work", WorkRemoval)
        };
        var completed = new List<string>();
        foreach (var (name, test) in cases)
        {
            Console.WriteLine("ANIMATION_SUBTREE_POLICY|" + name + "|starting");
            try { test(); }
            catch (Exception error) { Console.Error.WriteLine(name + ": " + error); return 1; }
            completed.Add(name);
            Console.WriteLine("ANIMATION_SUBTREE_POLICY|" + name + "|passed");
        }
        paths.AssertOwned(paths.RunRoot);
        File.WriteAllText(System.IO.Path.Combine(paths.RunRoot, "animation-subtree-policy.json"),
            JsonSerializer.Serialize(new
            {
                schema = "unity-resdb-animation-subtree-policy-v1",
                repository_identity = Env("REPOSITORY_IDENTITY"),
                source_snapshot_sha256 = Env("SOURCE_SHA256"),
                harness_build_sha256 = Env("HARNESS_BUILD_SHA256"),
                production_build_sha256 = Env("PRODUCTION_BUILD_SHA256"),
                expected_fixture_count = cases.Length, completed_fixture_names = completed,
                eliminated_work = workEvidence,
                claim = "generated opt-in semantic policy and removed reference work only; no runtime or speedup claim"
            }));
        Console.WriteLine($"Animation subtree policy fixtures: {completed.Count}/{cases.Length}");
        return 0;
    }

    private static string Env(string suffix) => Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_" + suffix) ?? "unavailable";
    private static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
    private static string Header(long cls = 74, string root = "AnimationClip", long anchor = 74) =>
        $"%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!{cls} &{anchor}\n{root}:\n";
    private static string Payload(string value) =>
        "  m_RotationCurves:\n  - curve:\n      m_Curve: " + value + "\n";
    private static string FullFixture()
    {
        var body = new StringBuilder(Header() + "  before: " + Reference + "\n");
        foreach (var family in Families)
        {
            body.Append("  " + family + ":\n  - curve:\n      serializedVersion: 2\n      m_Curve:\n");
            body.Append("      - serializedVersion: 3\n        time: 0\n        value: {x: 0, y: 1, z: 0, w: 1}\n");
            body.Append("        inSlope: {x: 0, y: 0, z: 0}\n        outSlope: 0\n        tangentMode: 0\n");
            body.Append("        weightedMode: 0\n        inWeight: 0.333333\n        outWeight: {x: 1, y: 1}\n");
            body.Append("      - {time: 1, value: 2}\n      outside: " + Reference + "\n");
            body.Append("    path: root\n    script: " + Reference + "\n");
            body.Append("  - curve: {m_Curve: []}\n    script: " + Reference + "\n");
        }
        body.Append("  m_FloatCurves: [{curve: {m_Curve: [{value: " + Reference + "}]}}]\n");
        body.Append("  m_PPtrCurves:\n  - curve:\n    - time: 0\n      value: " + Reference + "\n");
        body.Append("  m_Events:\n  - objectReferenceParameter: " + Reference + "\n");
        body.Append("  unknown: {nested: " + Reference + "}\n  after: " + Reference + "\n");
        body.Append("--- !u!114 &114\nMonoBehaviour:\n  after: " + Reference + "\n");
        return body.ToString();
    }

    private sealed record RunResult(bool Success, string? Code,
        Provider.NormalizedReferenceFact[] Facts, Provider.ReferenceDiagnostic[] Diagnostics,
        Provider.UnityYamlParseSummary? Summary, string[] Messages, bool CanCommit);
    private static RunResult Execute(string yaml, Provider.UnityYamlResourceProfile profile,
        CancellationToken cancellation = default)
    {
        var messages = new List<Provider.ProviderFileMessage>();
        var diagnostics = new List<Provider.ReferenceDiagnostic>();
        var run = new Provider.UnityYamlReferenceProvider().Execute(new StringReader(yaml),
            "animation-policy", PathName, SourceGuid, new(1, 1_000_000), messages.Add,
            diagnostics.Add, cancellation, null, retainDocumentSummaries: true, resourceProfile: profile);
        var lifecycle = new Provider.ProviderAttemptLifecycleValidator(new(1, 1_000_000));
        Provider.ProviderAttemptTerminal? terminal = null;
        foreach (var message in messages) terminal = lifecycle.Accept(message) ?? terminal;
        Require(terminal != null && terminal.CanCommit == run.Success &&
            (run.Success ? messages.Last() is Provider.FileCompleted : messages.Last() is Provider.FileFailed),
            "Provider did not close with the correct committable terminal.");
        return new(run.Success, run.FailureCode,
            messages.OfType<Provider.FactBatchProduced>().SelectMany(value => value.Batch.Facts).ToArray(),
            diagnostics.ToArray(), run.SyntaxSummary, messages.Select(value => value.GetType().Name).ToArray(),
            terminal!.CanCommit);
    }

    private static void Equivalent(string yaml)
    {
        var baseline = Execute(yaml, Provider.UnityYamlResourceProfile.Default);
        var selected = Execute(yaml, Candidate);
        Require(baseline.Success && selected.Success && baseline.Facts.SequenceEqual(selected.Facts) &&
            baseline.Diagnostics.SequenceEqual(selected.Diagnostics) && baseline.Messages.SequenceEqual(selected.Messages) &&
            baseline.Summary!.Documents.SequenceEqual(selected.Summary!.Documents), "Accepted provider semantics changed.");
        var a = new List<Provider.UnityYamlSyntaxEvent>();
        var b = new List<Provider.UnityYamlSyntaxEvent>();
        var parser = new Provider.YamlDotNetUnitySyntaxParser();
        var first = parser.Parse(new StringReader(yaml), Provider.UnityYamlParsePurpose.ReferenceExtraction,
            new(true, true, true), _ => { }, a.Add, CancellationToken.None);
        var second = parser.Parse(new StringReader(yaml), Provider.UnityYamlParsePurpose.ReferenceExtraction,
            new(true, true, true), _ => { }, b.Add, CancellationToken.None, resourceProfile: Candidate);
        Require(first.Success && second.Success && a.SequenceEqual(b) &&
            first.Summary!.EventSha256 == second.Summary!.EventSha256 && first.Summary.EventCount == second.Summary.EventCount,
            "Full diagnostic events or fingerprint changed.");
    }

    private static void Golden()
    {
        var yaml = FullFixture();
        Equivalent(yaml);
        var facts = Execute(yaml, Candidate).Facts;
        var expected = new List<string> { "AnimationClip.before" };
        foreach (var family in Families)
        {
            expected.Add("AnimationClip." + family + "[0].curve.outside");
            expected.Add("AnimationClip." + family + "[0].script");
            expected.Add("AnimationClip." + family + "[1].script");
        }
        expected.AddRange(new[] { "AnimationClip.m_FloatCurves[0].curve.m_Curve[0].value",
            "AnimationClip.m_PPtrCurves[0].curve[0].value", "AnimationClip.m_Events[0].objectReferenceParameter",
            "AnimationClip.unknown.nested", "AnimationClip.after", "MonoBehaviour.after" });
        var positions = yaml.Split('\n').Select((line, i) => (line, i))
            .Where(value => value.line.Contains(TargetGuid, StringComparison.Ordinal)).ToArray();
        Require(facts.Length == expected.Count && positions.Length == expected.Count, "Independent Fact count mismatch.");
        for (var i = 0; i < facts.Length; i++)
        {
            var doc = i == facts.Length - 1 ? new Provider.SourceDocumentIdentity(1, 114, 114, false) : new(0, 74, 74, false);
            var golden = new Provider.NormalizedReferenceFact(SourceGuid, TargetGuid, Provider.ReferenceRelation.SerializedReference,
                new(PathName, doc, expected[i], positions[i].i + 1,
                    positions[i].line.IndexOf(TargetGuid, StringComparison.Ordinal) + 1, 1, 3, "unity_yaml_v1"));
            Require(facts[i] == golden, "Independent identity/path/index/coordinate mismatch " + i);
        }
    }

    private static void FlowAndEmpty()
    {
        Equivalent(Header() + "  m_RotationCurves: [{curve: {m_Curve: []}}, {curve: {m_Curve: [{time: 0, value: {x: 1}}, {time: 2, value: 3}]}, script: " + Reference + "}]\n  after: " + Reference + "\n");
        Equivalent(Header() + string.Join("", Families.Select(f => "  " + f + ": []\n")));
        Equivalent(Header() + Payload("[]") + "  after: " + Reference + "\n");
    }

    private static void ContextGuards()
    {
        var injected = Payload("[{value: " + Reference + "}]");
        foreach (var header in new[] { Header(114), Header(74, "Custom") })
            Require(Execute(header + injected, Candidate) is { Success: true, Facts.Length: 1 }, "Class/root guard leaked.");
        var lookalikes = Header() + "  nested:\n" + string.Join("\n", injected.TrimEnd().Split('\n').Select(line => "  " + line)) +
            "\n  m_RotationCurves.extra: " + Reference + "\n";
        Require(Execute(lookalikes, Candidate) is { Success: true, Facts.Length: 2 }, "Nested/dotted lookalike was skipped.");
        var mixed = Header() + Payload("[]") + "--- !u!114 &2\nAnimationClip:\n" + injected +
            "--- !u!74 &3\nAnimationClip:\n" + Payload("[]") + "  after: " + Reference + "\n";
        Require(Execute(mixed, Candidate) is { Success: true, Facts.Length: 2 }, "Document policy did not reset.");
    }

    private static void ShapeFailures()
    {
        foreach (var shape in new[] { "{}", "scalar", "[1]", "[[]]", "[{unknown: 1}]",
            "[{fileID: 1, guid: " + TargetGuid + ", type: 3}]", "[{value: " + Reference + "}]",
            "[{value: {x: " + Reference + "}}]", "[{value: {x: [1]}}]", "[{value: [1]}]",
            "[{value: {r: 1}}]", "[{time: {x: {guid: " + TargetGuid + "}}}]" })
        {
            var yaml = Header() + "  before0: " + Reference + "\n  before1: " + Reference + "\n" + Payload(shape);
            var result = Execute(yaml, Candidate);
            Require(!result.Success && result.Code == "animation_candidate_shape" && !result.CanCommit &&
                result.Messages.Contains(nameof(Provider.FactBatchProduced)), "Candidate shape silently succeeded or lost provisional failure: " + shape);
        }
    }

    private static void DefaultProfiles()
    {
        var yaml = Header() + Payload("[{value: " + Reference + "}]");
        foreach (var profile in Enum.GetValues<Provider.UnityYamlResourceProfile>().Where(value => value != Candidate))
            Require(Execute(yaml, profile) is { Success: true, Facts.Length: 1 }, "Non-candidate profile changed.");
        // Shared metadata must not alter Material's existing value/texture rules.
        var material = Header(21, "Material") + "  m_SavedProperties:\n    m_Colors:\n      data: 1\n      data: 2\n    m_TexEnvs:\n      data: {m_Texture: " + Reference + "}\n      data: {m_Texture: " + Reference + "}\n";
        Equivalent(material);
        Require(Execute(material, Candidate).Facts.Length == 2, "Material semantics changed.");
    }

    private static void ValidationFailures()
    {
        foreach (var (payload, code) in new[] { ("[{time: 1, time: 2}]", "duplicate_key"),
            ("[{value: {x: 1, x: 2}}]", "duplicate_key"), ("[{value: *missing}]", "alias_not_supported"),
            ("[{value: [", "yaml_syntax_error") })
        foreach (var profile in new[] { Candidate, Provider.UnityYamlResourceProfile.Default })
        {
            var result = Execute(Header() + Payload(payload), profile);
            // A container is rejected as soon as the candidate schema proves it
            // invalid; the malformed-syntax control uses a valid scalar prefix.
            var expected = profile == Candidate && payload == "[{value: [" ? "animation_candidate_shape" : code;
            Require(!result.Success && result.Code == expected, "Generic failure changed: " + payload + ": " + result.Code);
        }
        foreach (var profile in new[] { Candidate, Provider.UnityYamlResourceProfile.Default })
            Require(Execute(Header() + Payload("[{time: \"unterminated}]") , profile) is { Success: false, Code: "yaml_syntax_error" }, "Syntax validation was bypassed.");
    }

    private static void CancellationAndEncoding()
    {
        var previous = Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value;
        using var cancellation = new CancellationTokenSource();
        var inside = false;
        try
        {
            Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value = value =>
            {
                if (value.ScalarValue == "cancel_here" && value.Processing == Provider.UnityYamlSubtreeProcessing.ValidateOnly)
                { inside = true; cancellation.Cancel(); }
            };
            var result = Execute(Header() + "  before0: " + Reference + "\n  before1: " + Reference + "\n" + Payload("[{value: cancel_here}]") , Candidate, cancellation.Token);
            Require(inside && !result.Success && result.Code == "cancelled" && !result.CanCommit && result.Facts.Length > 0,
                "Cancellation inside suppressed payload admitted output or lost provisional Facts.");
        }
        finally { Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value = previous; }
        var bytes = Encoding.UTF8.GetBytes(Header() + "  m_RotationCurves:\n  - curve:\n      m_Curve: [{value: ")
            .Concat(new byte[] { 0xff, 0x0a }).ToArray();
        using var stream = new MemoryStream(bytes);
        using var reader = new StreamReader(stream, new UTF8Encoding(false, true), true, 128);
        var outcome = new Provider.YamlDotNetUnitySyntaxParser().ParseReferences(reader, _ => { }, CancellationToken.None, resourceProfile: Candidate);
        Require(!outcome.Success && outcome.FailureCode == "invalid_utf8", "Suppression hid invalid UTF-8.");
    }

    private static void WorkRemoval()
    {
        var yaml = Header() + Payload("[" + string.Join(",", Enumerable.Repeat("{time: 1, value: {x: 1, y: 2, z: 3}, inSlope: {x: 0, y: 0, z: 0}}", 128)) + "]") + "  after: " + Reference + "\n";
        (int Events, int Scalars, int Normalizations, int Deliveries, int PayloadDeliveries) Measure(Provider.UnityYamlResourceProfile profile)
        {
            var events = 0; var scalars = 0; var normalizations = 0; var deliveries = 0; var descendants = 0;
            var previous = Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value;
            var previousNormalization = Provider.YamlDotNetUnitySyntaxParser.ReferenceNormalizationObserver.Value;
            var facts = new List<Provider.NormalizedReferenceFact>();
            var consumer = new Provider.UnityYamlReferenceEventConsumer(SourceGuid, PathName, new(), facts.Add, _ => { });
            try
            {
                Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value = value => { events++; if (value.Kind == Provider.UnityYamlSyntaxEventKind.Scalar) scalars++; };
                Provider.YamlDotNetUnitySyntaxParser.ReferenceNormalizationObserver.Value = () => normalizations++;
                var result = new Provider.YamlDotNetUnitySyntaxParser().ParseReferences(new StringReader(yaml), value =>
                { deliveries++; if (value.Depth > 6) descendants++; consumer.Accept(value); }, CancellationToken.None, resourceProfile: profile);
                Require(result.Success && facts.Count == 1 && facts[0].Evidence.FieldPath == "AnimationClip.after", "Work-count path failed reference resumption.");
                return (events, scalars, normalizations, deliveries, descendants);
            }
            finally { Provider.YamlDotNetUnitySyntaxParser.ValidationObserver.Value = previous; Provider.YamlDotNetUnitySyntaxParser.ReferenceNormalizationObserver.Value = previousNormalization; }
        }
        var baseline = Measure(Provider.UnityYamlResourceProfile.Default);
        var selected = Measure(Candidate);
        Require(baseline.Events == selected.Events && baseline.Scalars == selected.Scalars &&
            selected.Normalizations == selected.Deliveries && baseline.Normalizations == baseline.Deliveries &&
            selected.Normalizations < baseline.Normalizations && selected.PayloadDeliveries == 0 && baseline.PayloadDeliveries > 100,
            "Equal-work control did not prove removed normalization/consumer descendants.");
        (int Facts, int Batches, long SerializedFactBytes, int PathMaterializations, int SkippedValueEvents) ProviderMeasure(Provider.UnityYamlResourceProfile profile)
        {
            var messages = new List<Provider.ProviderFileMessage>();
            var run = new Provider.UnityYamlReferenceProvider().Execute(new StringReader(yaml),
                "animation-downstream-cost", PathName, SourceGuid, new(256, 1_000_000),
                messages.Add, _ => { }, CancellationToken.None, coordinateMap: null,
                resourceProfile: profile);
            Require(run.Success, "Provider downstream cost run failed: " + run.FailureCode);
            return (run.FactCount, run.BatchCount, run.SerializedFactBytes,
                run.PathMaterializationCount, run.SkippedValueEventCount);
        }
        var baselineProvider = ProviderMeasure(Provider.UnityYamlResourceProfile.Default);
        var selectedProvider = ProviderMeasure(Candidate);
        Require(baselineProvider.Facts == selectedProvider.Facts &&
            baselineProvider.Batches == selectedProvider.Batches &&
            baselineProvider.SerializedFactBytes == selectedProvider.SerializedFactBytes &&
            baselineProvider.PathMaterializations == selectedProvider.PathMaterializations &&
            selectedProvider.SkippedValueEvents > 0,
            "Provider downstream cost changed outside the intended suppressed subtree.");
        workEvidence = new { parser_events = selected.Events, scalar_events = selected.Scalars,
            default_normalizations = baseline.Normalizations, candidate_normalizations = selected.Normalizations,
            default_consumer_events = baseline.Deliveries, candidate_consumer_events = selected.Deliveries,
            default_payload_descendants = baseline.PayloadDeliveries, candidate_payload_descendants = selected.PayloadDeliveries,
            default_fact_count = baselineProvider.Facts, candidate_fact_count = selectedProvider.Facts,
            default_batch_count = baselineProvider.Batches, candidate_batch_count = selectedProvider.Batches,
            default_serialized_fact_bytes = baselineProvider.SerializedFactBytes,
            candidate_serialized_fact_bytes = selectedProvider.SerializedFactBytes,
            default_path_materializations = baselineProvider.PathMaterializations,
            candidate_path_materializations = selectedProvider.PathMaterializations,
            candidate_skipped_value_events = selectedProvider.SkippedValueEvents };
    }
}
#endif
