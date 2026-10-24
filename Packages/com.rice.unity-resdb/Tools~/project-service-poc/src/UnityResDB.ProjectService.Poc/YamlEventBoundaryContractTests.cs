#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using P = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

// Generated-only, one traversal per named observation. No TASK-157 oracle.
internal static class YamlEventBoundaryContractTests
{
    private const string Source = YamlEventPathsContractTests.SourceGuid;
    private const string Target = YamlEventPathsContractTests.TargetGuid;
    private const string PathName = "Assets/Boundary.asset";
    private const string Ref = "{fileID: 21, guid: " + Target + ", type: 2}";
    private static string Header(int cls = 1, string root = "GameObject", bool stripped = false) =>
        $"%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!{cls} &{cls}" + (stripped ? " stripped" : "") + $"\n{root}:\n";

    private sealed record Fixture(string Name, string Text, string? Failure,
        string[] Paths, P.UnityYamlResourceProfile Profile = P.UnityYamlResourceProfile.Default,
        bool InvalidUtf8 = false, bool Cancel = false);
    private static Fixture[] Fixtures() =>
    [
        new("styles", Header() + "  before: " + Ref + "\n  plain: text\n  single: 'a''b'\n" +
            "  double: \"a\\nb\\u96ea\"\n  literal: |\n    one\n    two\n  folded: >\n    three\n    four\n" +
            "  empty:\n  quotedEmpty: ''\n  seq: [1, {two: 2}, []]\n  block:\n  - true\n  - false\n" +
            "  after: " + Ref + "\n", null, ["GameObject.before", "GameObject.after"]),
        new("material", Header(21, "Material") + "  before: " + Ref +
            "\n  m_SavedProperties:\n    m_Colors:\n      data: {x: 1}\n      data: {x: 2}\n" +
            "      ignored: " + Ref + "\n    m_Floats: [1, 2]\n    m_Ints: {}\n" +
            "    m_TexEnvs:\n      data: {second: {m_Texture: " + Ref + "}}\n      data: {second: {m_Texture: " + Ref + "}}\n" +
            "  after: " + Ref + "\n", null, ["Material.before", "Material.m_SavedProperties.m_TexEnvs.data[0].second.m_Texture",
                "Material.m_SavedProperties.m_TexEnvs.data[1].second.m_Texture", "Material.after"]),
        new("animation", Header(74, "AnimationClip") + "  before: " + Ref +
            "\n  m_RotationCurves:\n  - curve:\n      m_Curve: [{time: 0, value: {x: 1}}, {time: 1, value: 2}]\n" +
            "    script: " + Ref + "\n  after: " + Ref + "\n", null,
            ["AnimationClip.before", "AnimationClip.m_RotationCurves[0].script", "AnimationClip.after"], P.UnityYamlResourceProfile.ValueDenseCandidate),
        new("classLookalike", Header(114, "AnimationClip") +
            "  m_RotationCurves: [{curve: {m_Curve: [{value: " + Ref + "}]}}]\n", null,
            ["AnimationClip.m_RotationCurves[0].curve.m_Curve[0].value"], P.UnityYamlResourceProfile.ValueDenseCandidate),
        new("rootLookalike", Header(74, "Custom") +
            "  m_RotationCurves: [{curve: {m_Curve: [{value: " + Ref + "}]}}]\n", null,
            ["Custom.m_RotationCurves[0].curve.m_Curve[0].value"], P.UnityYamlResourceProfile.ValueDenseCandidate),
        new("multipleStripped", "# leading comment\n" + Header(1, "GameObject", true) + "  before: " + Ref +
            "\n# between documents\n--- !u!114 &114\nMonoBehaviour:\n  after: " + Ref + "\n", null,
            ["GameObject.before", "MonoBehaviour.after"]),
        new("duplicate", Header() + "  x: 1\n  x: 2\n", "duplicate_key", []),
        new("alias", Header() + "  x: *missing\n", "alias_not_supported", []),
        new("merge", Header() + "  <<: {x: 1}\n", "merge_key_not_supported", []),
        new("dataAnchor", Header() + "  x: &bad value\n", "data_anchor_not_supported", []),
        new("dataTag", Header() + "  x: !custom value\n", null, []),
        new("syntax", Header() + "  x: [1,\n", "yaml_syntax_error", []),
        new("complexKey", Header() + "  ? [x, y]\n  : value\n", "complex_mapping_key_not_supported", []),
        new("utf8", Header() + "  x: ", "invalid_utf8", [], InvalidUtf8: true),
        new("cancelled", Header() + "  before: " + Ref + "\n  stop: cancel_here\n  after: " + Ref +
            "\n", "cancelled", [], Cancel: true),
        new("candidateGuard", Header(74, "AnimationClip") +
            "  m_RotationCurves: [{curve: {m_Curve: [{value: " + Ref + "}]}}]\n",
            "animation_candidate_shape", [], P.UnityYamlResourceProfile.ValueDenseCandidate)
    ];

    private sealed class Digest : IDisposable
    {
        private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        public int Count { get; private set; }
        public string? First { get; private set; }
        public string? Last { get; private set; }
        public void Add<T>(T value)
        {
            var text = JsonSerializer.Serialize(value);
            var bytes = Encoding.UTF8.GetBytes(text);
            hash.AppendData(BitConverter.GetBytes(bytes.Length)); hash.AppendData(bytes);
            Count++; First ??= text.Length > 512 ? text[..512] : text;
            Last = text.Length > 512 ? text[..512] : text;
        }
        public object Finish() => new { Count, Sha256 = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant(), First, Last };
        public void Dispose() => hash.Dispose();
    }

    private sealed record Observation(string Name, string InputSha256, string Options,
        string Raw, string Coordinates, string Validation, string Syntax, string References,
        string Facts, string Diagnostics, string Messages, string Outcome, string Terminal);
    private static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    private static string Json(object? value) => JsonSerializer.Serialize(value);
    private static string Env(string suffix) => Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_" + suffix) ?? "unavailable";
    private static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }

    public static int Run(ProjectServicePaths paths)
    {
        var fixtureTruth = Fixtures();
        var modes = new[] { "provider-full", "provider-reference", "structure-none", "structure-summary",
            "structure-full", "reference-none", "reference-summary", "reference-full" };
        var baselinePath = Environment.GetEnvironmentVariable("RESDB_YAML_EVENT_BOUNDARY_BASELINE");
        var operation = string.IsNullOrEmpty(baselinePath) ? "baseline" : "candidate";
        var manifest = Json(fixtureTruth);
        var records = new List<Observation>();
        var planned = fixtureTruth.SelectMany(f => modes.Select(mode => f.Name + "/" + mode)).ToArray();
        string? originalError = null;
        Observation[]? old = null;
        try
        {
            foreach (var name in new[] { "SOURCE_SHA256", "HARNESS_BUILD_SHA256", "PRODUCTION_BUILD_SHA256" })
                Require(Env(name).Length == 64, "missing_identity:" + name);
            Require(Env("REPOSITORY_IDENTITY") != "unavailable", "missing_repository_identity");
            if (operation == "candidate")
            {
                var text = File.ReadAllText(baselinePath!);
                Require(Hash(text) == Environment.GetEnvironmentVariable("RESDB_YAML_EVENT_BOUNDARY_BASELINE_SHA256"), "baseline_identity_drift");
                using var doc = JsonDocument.Parse(text);
                Require(doc.RootElement.GetProperty("status").GetString() == "PASS" &&
                    doc.RootElement.GetProperty("fixture_truth").GetString() == manifest &&
                    doc.RootElement.GetProperty("repository_identity").GetString() == Env("REPOSITORY_IDENTITY"), "baseline_manifest_mismatch");
                old = JsonSerializer.Deserialize<Observation[]>(doc.RootElement.GetProperty("observations"))!;
                Require(old.Length == planned.Length, "baseline_count_mismatch");
            }
            foreach (var fixture in fixtureTruth)
            foreach (var mode in modes)
            {
                var observation = Capture(fixture, mode);
                records.Add(observation); // Retain initiating drift, never run later cases.
                if (old != null)
                {
                    var expected = old[records.Count - 1];
                    if (observation != expected)
                    {
                        var differing = typeof(Observation).GetProperties().Where(p =>
                            !Equals(p.GetValue(observation), p.GetValue(expected))).Select(p => p.Name);
                        throw new InvalidOperationException("first_difference:" + observation.Name + ":" + string.Join(",", differing) +
                            " expected=" + Json(expected) + " actual=" + Json(observation));
                    }
                }
                Console.WriteLine("YAML_EVENT_BOUNDARY|" + observation.Name + "|passed");
            }
        }
        catch (Exception exception) { originalError = exception.ToString(); Console.Error.WriteLine(originalError); }
        var artifact = new
        {
            schema = "unity-resdb-yaml-event-boundary-v1", operation,
            status = originalError == null ? "PASS" : "FAIL", original_error = originalError,
            repository_identity = Env("REPOSITORY_IDENTITY"), source_snapshot_sha256 = Env("SOURCE_SHA256"),
            harness_build_sha256 = Env("HARNESS_BUILD_SHA256"), production_build_sha256 = Env("PRODUCTION_BUILD_SHA256"),
            fixture_truth = manifest, fixture_truth_sha256 = Hash(manifest), planned_count = planned.Length,
            completed_count = records.Count, not_run = planned.Skip(records.Count).ToArray(), observations = records,
            baseline_sha256 = Environment.GetEnvironmentVariable("RESDB_YAML_EVENT_BOUNDARY_BASELINE_SHA256"),
            claim = "generated source compatibility only; one traversal per observation; no performance claim"
        };
        File.WriteAllText(System.IO.Path.Combine(paths.RunRoot, "yaml-event-boundary.json"), Json(artifact));
        return originalError == null ? 0 : 1;
    }

    private static Observation Capture(Fixture fixture, string mode)
    {
        using var raw = new Digest(); using var coords = new Digest(); using var validation = new Digest();
        using var syntax = new Digest(); using var references = new Digest(); using var facts = new Digest();
        using var diagnostics = new Digest(); using var messages = new Digest();
        using var cancellation = new CancellationTokenSource();
        var priorRaw = P.YamlDotNetUnitySyntaxParser.RawInputObserver.Value;
        var priorSyntax = P.YamlDotNetUnitySyntaxParser.SyntaxEventObserver.Value;
        var priorReference = P.YamlDotNetUnitySyntaxParser.ReferenceEventObserver.Value;
        var priorValidation = P.YamlDotNetUnitySyntaxParser.ValidationObserver.Value;
        var priorFull = P.YamlDotNetUnitySyntaxParser.FullDiagnosticFingerprint.Value;
        var factIndex = 0;
        void Fact(P.NormalizedReferenceFact fact)
        {
            facts.Add(fact);
            if (fixture.Failure != null) return;
            Require(factIndex < fixture.Paths.Length, "extra_independent_fact:" + fixture.Name);
            var path = fixture.Paths[factIndex];
            var matching = fixture.Text.Split('\n').Select((line, i) => (line, i))
                .Where(x => x.line.Contains(Target, StringComparison.Ordinal) && !x.line.Contains("ignored:", StringComparison.Ordinal)).ToArray();
            // All independent positive fixture references appear one per line.
            Require(matching.Length == fixture.Paths.Length, "invalid_independent_position_truth:" + fixture.Name);
            var pos = matching[factIndex];
            var documentIndex = fixture.Name == "multipleStripped" && factIndex == 1 ? 1 : 0;
            var cls = documentIndex == 1 ? 114 : fixture.Name switch
            { "material" => 21, "animation" or "rootLookalike" => 74, "classLookalike" => 114, _ => 1 };
            var expected = new P.NormalizedReferenceFact(Source, Target, P.ReferenceRelation.SerializedReference,
                new(PathName, new(documentIndex, cls, cls, fixture.Name == "multipleStripped" && documentIndex == 0),
                    path, pos.i + 1, pos.line.IndexOf(Target, StringComparison.Ordinal) + 1, 21, 2, "unity_yaml_v1"));
            Require(fact == expected, "independent_fact_mismatch:" + fixture.Name + ":" + factIndex + ":" + Json(fact));
            factIndex++;
        }
        try
        {
            P.YamlDotNetUnitySyntaxParser.RawInputObserver.Value = value =>
            {
                raw.Add(value);
                coords.Add(new { value.Kind, value.StartIndex, value.StartLine, value.StartColumn,
                    value.EndIndex, value.EndLine, value.EndColumn });
            };
            P.YamlDotNetUnitySyntaxParser.SyntaxEventObserver.Value = syntax.Add;
            P.YamlDotNetUnitySyntaxParser.ReferenceEventObserver.Value = references.Add;
            P.YamlDotNetUnitySyntaxParser.ValidationObserver.Value = value =>
            {
                validation.Add(value);
                if (fixture.Cancel && value.ScalarValue == "cancel_here") cancellation.Cancel();
            };
            P.YamlDotNetUnitySyntaxParser.FullDiagnosticFingerprint.Value = mode == "provider-full";
            var bytes = Encoding.UTF8.GetBytes(fixture.Text).Concat(fixture.InvalidUtf8 ? new byte[] { 255, 10 } : []).ToArray();
            using var stream = new MemoryStream(bytes);
            using var reader = new StreamReader(stream, new UTF8Encoding(false, true), false, 128);
            bool success; string? code; object outcome; object terminal;
            if (mode.StartsWith("provider-", StringComparison.Ordinal))
            {
                var lifecycle = new P.ProviderAttemptLifecycleValidator(new(1, 1_000_000));
                P.ProviderAttemptTerminal? closed = null;
                var result = new P.UnityYamlReferenceProvider().Execute(reader, "boundary-attempt", PathName, Source,
                    new(1, 1_000_000), message =>
                    {
                        messages.Add(JsonSerializer.Serialize(message, message.GetType()));
                        if (message is P.FactBatchProduced batch) foreach (var fact in batch.Batch.Facts) Fact(fact);
                        closed = lifecycle.Accept(message) ?? closed;
                    }, diagnostics.Add, cancellation.Token, null, mode == "provider-full", fixture.Profile);
                Require(closed != null && closed.CanCommit == result.Success, "provider_terminal_mismatch");
                success = result.Success; code = result.FailureCode; outcome = result; terminal = closed!;
            }
            else
            {
                var consumer = new P.UnityYamlReferenceEventConsumer(Source, PathName, new(), Fact, diagnostics.Add);
                var purpose = mode.StartsWith("structure", StringComparison.Ordinal)
                    ? P.UnityYamlParsePurpose.StructureValidation : P.UnityYamlParsePurpose.ReferenceExtraction;
                var options = mode.EndsWith("-full", StringComparison.Ordinal) ? new P.UnityYamlDiagnosticOptions(true, true, true) :
                    mode.EndsWith("-summary", StringComparison.Ordinal) ? new(true, false, true) : new();
                var result = new P.YamlDotNetUnitySyntaxParser().Parse(reader, purpose, options,
                    consumer.Accept, null, cancellation.Token, resourceProfile: fixture.Profile);
                success = result.Success; code = result.FailureCode; outcome = result;
                terminal = new { success, code, committable = false, kind = "syntax_outcome_not_provider_terminal" };
            }
            Require(success == (fixture.Failure == null) && code == fixture.Failure,
                "independent_failure_mismatch:" + fixture.Name + ":expected=" + fixture.Failure + ":actual=" + Json(outcome));
            if (success && !mode.StartsWith("structure", StringComparison.Ordinal))
                Require(factIndex == fixture.Paths.Length, "independent_missing_facts:" + fixture.Name);
            return new(fixture.Name + "/" + mode, Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),
                Json(new { mode, fixture.Profile, fixture.Cancel, strict_utf8 = true }), Json(raw.Finish()), Json(coords.Finish()),
                Json(validation.Finish()), Json(syntax.Finish()), Json(references.Finish()), Json(facts.Finish()),
                Json(diagnostics.Finish()), Json(messages.Finish()), Json(outcome), Json(terminal));
        }
        finally
        {
            P.YamlDotNetUnitySyntaxParser.RawInputObserver.Value = priorRaw;
            P.YamlDotNetUnitySyntaxParser.SyntaxEventObserver.Value = priorSyntax;
            P.YamlDotNetUnitySyntaxParser.ReferenceEventObserver.Value = priorReference;
            P.YamlDotNetUnitySyntaxParser.ValidationObserver.Value = priorValidation;
            P.YamlDotNetUnitySyntaxParser.FullDiagnosticFingerprint.Value = priorFull;
        }
    }
}
#endif
