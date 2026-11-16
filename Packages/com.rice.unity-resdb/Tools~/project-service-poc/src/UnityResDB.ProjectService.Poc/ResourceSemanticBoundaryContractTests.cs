#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using P = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class ResourceSemanticBoundaryContractTests
{
    private const string SourceGuid = "0123456789abcdef0123456789abcdef";
    private const string TargetGuid = "fedcba9876543210fedcba9876543210";
    private const string Epoch = "123e4567-e89b-42d3-a456-426614174000";
    private const string Reference = "{fileID: 1, guid: " + TargetGuid + ", type: 3}";
    private const string Numeric = "[{time: 0, value: {x: 0, y: 1, z: 2}}]";
    private const string NumericPath = "AnimationClip.m_PositionCurves[0].curve.m_Curve";
    private static string NumericBody => "  m_PositionCurves: [{curve: {m_Curve: " + Numeric + "}}]\n";
    // TASK-184: 37 case IDs / 82 named subcontrols / 82 generated-input calls.
    // One parser/Provider invocation per subcontrol; imported controls = 0.
    internal const int ExpectedCaseCount = 37;
    internal const int ExpectedCallCount = 82;
    private static readonly string[] CaseIds = {
        "A01","A02","A03","A04","A05","A06","A07","A08","A09","A10",
        "M01","M02","M03","M04","M05","M06","M07","M08","M09","M10","M11","M12",
        "M13","M14","M15","M16","M17",
        "I01","I02","I03","I04","I05","I06","I07","I08","D01","D02" };
    private sealed record Fixture(string Case, string Control, string Yaml, string Path,
        string Entry, string Profile, string Status, string Reason, string[] FactPaths,
        string[] DeferredPaths, string? Drift = null, string? Cancel = null);
    private sealed record Observation(string Status, string Reason, bool CanCommit, bool EnrichmentJobCreated,
        P.NormalizedReferenceFact[] Facts, P.NormalizedReferenceFact[] ObservedFacts,
        string[] DeferredFields, string Terminal, bool ProviderSuccess, string? ProviderFailure,
        object[] Messages, P.UnityYamlResourceStrategyIdentity Identity, P.ReferenceDiagnostic[] Diagnostics);

    public static int Run(ProjectServicePaths paths)
    {
        var fixtures = Plan();
        var output = Environment.GetEnvironmentVariable("RESDB_SEMANTIC_EVIDENCE") ?? throw new InvalidOperationException("semantic_evidence_required");
        var rows = new List<object>();
        var actualCalls = 0;
        Require(fixtures.Count == ExpectedCallCount && fixtures.Select(f => f.Case).Distinct().SequenceEqual(CaseIds) &&
            fixtures.Select(f => f.Case + "/" + f.Control).Distinct().Count() == ExpectedCallCount, "semantic_frozen_matrix_mismatch");
        Save(output, "plan.json", new { schema = "task179-plan-v1", expected_cases = CaseIds, expected_calls = ExpectedCallCount, imported = 0, fixtures });
        foreach (var fixture in fixtures)
        {
            var key = fixture.Case + "/" + fixture.Control;
            Console.WriteLine("RESOURCE_SEMANTIC_BOUNDARY|" + key + "|starting");
            Observation? actual = null;
            Exception? error = null;
            var identity = Identity(fixture);
            var current = Drift(identity, fixture.Drift);
            var expectedFacts = Golden(fixture);
            var expectedDeferred = fixture.DeferredPaths.Select(path => Prefix(fixture) + path).ToArray();
            try { actualCalls++; actual = Execute(fixture, current, identity); }
            catch (Exception failure) { error = failure; }
            Save(output, fixture.Case + "-" + fixture.Control + ".raw.json", new { fixture, identity, current, actual, raw_error = error?.ToString() });
            var diagnosticControl = fixture.Case != "A03" || fixture.Control == "external" ||
                actual is { Diagnostics.Length: 2 } && actual.Diagnostics.All(d => d.Code == (fixture.Control == "null" ? "null_reference" : "local_reference_ignored"));
            diagnosticControl &= fixture.Case != "M13" || fixture.Control != "complete_generated_material" ||
                actual is { Diagnostics.Length: 3 } && actual.Diagnostics.All(d => d.Code == "null_reference");
            var passed = diagnosticControl && error == null && actual != null && actual.Status == fixture.Status && actual.Reason == fixture.Reason &&
                actual.Facts.SequenceEqual(fixture.Status == "Complete" || fixture.Entry == "legacy" ? expectedFacts : Array.Empty<P.NormalizedReferenceFact>()) &&
                actual.ObservedFacts.SequenceEqual(expectedFacts) && actual.DeferredFields.SequenceEqual(expectedDeferred) &&
                actual.CanCommit == (fixture.Status == "Complete") && !actual.EnrichmentJobCreated &&
                actual.ProviderSuccess == (fixture.Status == "Complete") &&
                actual.Terminal == (fixture.Status == "Complete" ? "FileCompleted" : "FileFailed") && actual.Identity == current;
            rows.Add(new { case_id = fixture.Case, subcontrol = fixture.Control, fixture_sha256 = Hash(fixture.Yaml), fixture_text = fixture.Yaml,
                entry = fixture.Entry, profile = fixture.Profile, registry_tuple = Tuple(fixture), expected_identity = identity, actual_identity = current,
                expected = new { fixture.Status, fixture.Reason, facts = expectedFacts, deferred_fields = expectedDeferred,
                    can_commit = fixture.Status == "Complete", enrichment_job_created = false }, actual, passed, error = error?.ToString() });
            WriteDetail(output, fixtures, rows, actualCalls, false);
            Require(passed, "semantic_difference:" + key + ":" + JsonSerializer.Serialize(actual));
            Console.WriteLine("RESOURCE_SEMANTIC_BOUNDARY|" + key + "|passed");
        }
        WriteDetail(output, fixtures, rows, actualCalls, true);
        Console.WriteLine($"Resource semantic boundary fixtures: {ExpectedCaseCount}/{ExpectedCaseCount}; calls={actualCalls}; imported=0");
        _ = paths; return 0;
    }
    private static void WriteDetail(string output, List<Fixture> fixtures, List<object> rows, int executed, bool complete) =>
        Save(output, "detail.json", new { schema = "task179-semantic-detail-v2", complete, expected_case_count = ExpectedCaseCount,
            expected_call_count = ExpectedCallCount, executed, imported = 0, pending = fixtures.Skip(executed).Select(f => f.Case + "/" + f.Control),
            repository_identity = Env("REPOSITORY_IDENTITY"), source_snapshot_sha256 = Env("SOURCE_SHA256"),
            harness_build_sha256 = Env("HARNESS_BUILD_SHA256"), production_build_sha256 = Env("PRODUCTION_BUILD_SHA256"), rows });

    private static List<Fixture> Plan()
    {
        var list = new List<Fixture>();
        void Add(string id, string control, string body, string[]? facts = null, string[]? deferred = null,
            string status = "Complete", string reason = "complete", bool mat = false, string? yaml = null,
            string? drift = null, string? cancel = null, string entry = "candidate", string profile = "Default", string? path = null) =>
            list.Add(new(id, control, yaml ?? Header(mat) + body, path ?? (mat ? "Assets/Boundary.mat" : "Assets/Boundary.anim"),
                entry, profile, status, reason, facts ?? Array.Empty<string>(), deferred ?? Array.Empty<string>(), drift, cancel));
        Add("A01", "numeric", NumericBody, deferred: new[] { NumericPath });
        Add("A02", "surrounding", "  before: " + Reference + "\n" + NumericBody + "  after: " + Reference + "\n",
            new[] { "AnimationClip.before", "AnimationClip.after" }, new[] { NumericPath });
        Add("A03", "external", "  m_PPtrCurves: [{curve: [{time: 0, value: " + Reference + "}]}]\n  m_Events: [{objectReferenceParameter: " + Reference + "}]\n",
            new[] { "AnimationClip.m_PPtrCurves[0].curve[0].value", "AnimationClip.m_Events[0].objectReferenceParameter" });
        foreach (var (name, value) in new[] { ("null", "{fileID: 0}"), ("local", "{fileID: 12}") })
            Add("A03", name, "  m_PPtrCurves: [{curve: [{value: " + value + "}]}]\n  m_Events: [{objectReferenceParameter: " + value + "}]\n");
        foreach (var family in new[] { "m_RotationCurves", "m_EulerCurves", "m_PositionCurves", "m_ScaleCurves", "m_FloatCurves" })
            Add("A04", family, "  " + family + ": [{curve: {m_Curve: [{value: " + Reference + "}]}}, {curve: {m_Curve: " + Numeric + "}}]\n",
                new[] { "AnimationClip." + family + "[0].curve.m_Curve[0].value" }, new[] { "AnimationClip." + family + "[1].curve.m_Curve" });
        Add("A05", "unknown_with_reference", "  mystery: {nested: " + Reference + "}\n", new[] { "AnimationClip.mystery.nested" }, status: "Unsupported", reason: "semantic_shape_unsupported");
        Add("A06", "guid_only", "  partial: {guid: " + TargetGuid + "}\n", status: "Incomplete", reason: "reference_shape_incomplete");
        Add("A06", "invalid_fileid", "  partial: {fileID: broken, guid: " + TargetGuid + ", type: 3}\n", status: "Incomplete", reason: "reference_shape_incomplete");
        Add("A07", "unknown_without_reference", "  mystery: {nested: 1}\n", status: "Unsupported", reason: "semantic_shape_unsupported");
        Add("A08", "bad_numeric", "  m_PositionCurves: [{curve: {m_Curve: [{value: {r: 1}}]}}]\n", status: "Unsupported", reason: "semantic_shape_unsupported");
        Add("A08", "bad_yaml", "  broken: [\n", status: "Invalid", reason: "yaml_syntax_error");
        Add("A09", "two_documents", "", new[] { "AnimationClip.before", "AnimationClip.after" }, new[] { NumericPath },
            yaml: Header(false) + "  before: " + Reference + "\n" + NumericBody + "--- !u!74 &74000001\nAnimationClip:\n  after: " + Reference + "\n");
        Add("A10", "mid_scan_cancel", "  m_Name: cancel_here\n" + NumericBody, status: "Incomplete", reason: "cancelled", cancel: "scan");
        foreach (var modern in new[] { false, true })
        {
            var textures = modern ? "    m_TexEnvs: [{_MainTex: {m_Texture: " + Reference + ", m_Scale: {x: 1, y: 1}, m_Offset: {x: 0, y: 0}}}]\n" :
                "    m_TexEnvs:\n      data: {first: _MainTex, second: {m_Texture: " + Reference + ", m_Scale: {x: 1, y: 1}, m_Offset: {x: 0, y: 0}}}\n";
            Add("M01", modern ? "sequence" : "legacy", "  before: " + Reference + "\n  m_Shader: " + Reference + "\n  m_SavedProperties:\n" + textures + "  after: " + Reference + "\n",
                new[] { "Material.before", "Material.m_Shader", modern ? "Material.m_SavedProperties.m_TexEnvs[0]._MainTex.m_Texture" : "Material.m_SavedProperties.m_TexEnvs.data[0].second.m_Texture", "Material.after" }, mat: true);
        }
        foreach (var (id, field, value) in new[] { ("M02", "m_Colors", "{r: 1, g: 0, b: 0, a: 1}"), ("M03", "m_Floats", "0.5"), ("M04", "m_Ints", "2") })
        {
            Add(id, "legacy", "  m_SavedProperties:\n    " + field + ":\n      data: {first: _A, second: " + value + "}\n      data: {first: _B, second: " + value + "}\n", deferred: new[] { "Material.m_SavedProperties." + field }, mat: true);
            Add(id, "sequence", "  m_SavedProperties:\n    " + field + ": [{_A: " + value + "}, {_B: " + value + "}]\n", deferred: new[] { "Material.m_SavedProperties." + field }, mat: true);
        }
        Add("M05", "empty", "  m_SavedProperties: {m_Colors: [], m_Floats: {}, m_Ints: [], m_TexEnvs: []}\n",
            deferred: new[] { "Material.m_SavedProperties.m_Colors", "Material.m_SavedProperties.m_Floats", "Material.m_SavedProperties.m_Ints" }, mat: true);
        Add("M05", "pure_reference", "  m_Shader: " + Reference + "\n", new[] { "Material.m_Shader" }, mat: true);
        foreach (var (id, field) in new[] { ("M06", "m_Colors"), ("M07", "m_Floats"), ("M08", "m_Ints"), ("M09", "m_TexEnvs") })
            Add(id, "same_level_duplicate", "  m_SavedProperties:\n    " + field + ": []\n    " + field + ": []\n", status: "Invalid", reason: "duplicate_key", mat: true);
        Add("M10", "complete_pointer", "  m_SavedProperties: {m_Colors: [{_A: " + Reference + "}]}\n", status: "Unsupported", reason: "semantic_shape_unsupported", mat: true);
        Add("M10", "partial_pointer", "  m_SavedProperties: {m_Floats: [{_A: {guid: " + TargetGuid + "}}]}\n", status: "Unsupported", reason: "semantic_shape_unsupported", mat: true);
        Add("M11", "unknown_container", "  m_SavedProperties: {m_Floats: [{_A: {nested: 1}}]}\n", status: "Unsupported", reason: "semantic_shape_unsupported", mat: true);
        Add("M11", "bad_yaml", "  m_SavedProperties: {m_Colors: [\n", status: "Invalid", reason: "yaml_syntax_error", mat: true);
        foreach (var (control, field, value) in new[] { ("color_component", "m_Colors", "{r: 1, g: 0, b: 0, unknown: 1}"), ("float_type", "m_Floats", "word"), ("int_type", "m_Ints", "1.5") })
            Add("M12", control, "  m_SavedProperties: {" + field + ": [{_A: " + value + "}]}\n", status: "Unsupported", reason: "semantic_shape_unsupported", mat: true);
        foreach (var (field, empty) in new[] { ("stringTagMap", "{}"), ("disabledShaderPasses", "[]"), ("m_BuildTextureStacks", "[]") })
            Add("M13", field, "  " + field + ": " + empty + "\n", mat: true);
        // Hand-authored synthetic shape; never load the admitted real Material.
        Add("M13", "complete_generated_material",
            "  serializedVersion: 6\n  m_ObjectHideFlags: 0\n" +
            "  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n" +
            "  m_Name: generated_material\n  m_Shader: " + Reference + "\n  m_ShaderKeywords: \n" +
            "  m_LightmapFlags: 4\n  m_EnableInstancingVariants: 0\n  m_DoubleSidedGI: 0\n  m_CustomRenderQueue: -1\n" +
            "  stringTagMap: {}\n  disabledShaderPasses: []\n  m_SavedProperties:\n    serializedVersion: 3\n" +
            "    m_TexEnvs:\n    - _MainTex:\n        m_Texture: " + Reference + "\n" +
            "        m_Scale: {x: 1, y: 1}\n        m_Offset: {x: 0, y: 0}\n" +
            "    m_Floats:\n    - _Cutoff: 0.5\n    m_Colors:\n    - _Color: {r: 1, g: 1, b: 1, a: 1}\n  m_BuildTextureStacks: []\n",
            new[] { "Material.m_Shader", "Material.m_SavedProperties.m_TexEnvs[0]._MainTex.m_Texture" },
            new[] { "Material.m_SavedProperties.m_Floats", "Material.m_SavedProperties.m_Colors" }, mat: true);
        foreach (var empty in new[] { "{}", "[]" })
            Add("M14", empty == "{}" ? "unknown_mapping" : "unknown_sequence", "  mystery: " + empty + "\n",
                status: "Unsupported", reason: "semantic_shape_unsupported", mat: true);
        foreach (var field in new[] { "stringTagMap", "disabledShaderPasses", "m_BuildTextureStacks" })
        {
            var nonempty = field == "stringTagMap" ? "{Tag: Value}" : "[Value]";
            var wrong = field == "stringTagMap" ? "[]" : "{}";
            foreach (var (control, value) in new[] { ("nonempty", nonempty), ("wrong_container", wrong), ("scalar", "0"), ("pointer", "{fileID: 0}") })
                Add("M15", field + "_" + control, "  " + field + ": " + value + "\n",
                    status: "Unsupported", reason: "semantic_shape_unsupported", mat: true);
        }
        foreach (var (name, pointer) in new[] { ("guid_only", "{guid: " + TargetGuid + "}"), ("missing_type", "{fileID: 1, guid: " + TargetGuid + "}") })
        {
            Add("M16", "shader_" + name, "  m_Shader: " + pointer + "\n", new[] { "Material.m_Shader" }, status: "Incomplete", reason: "reference_shape_incomplete", mat: true);
            Add("M16", "texture_" + name, "  m_SavedProperties: {m_TexEnvs: [{_MainTex: {m_Texture: " + pointer + "}}]}\n",
                new[] { "Material.m_SavedProperties.m_TexEnvs[0]._MainTex.m_Texture" }, status: "Incomplete", reason: "reference_shape_incomplete", mat: true);
        }
        Add("M17", "nested_context", "  m_SavedProperties: {stringTagMap: {}}\n", status: "Unsupported", reason: "semantic_shape_unsupported", mat: true);
        Add("M17", "animation_context", "  stringTagMap: {}\n", status: "Unsupported", reason: "semantic_shape_unsupported");
        foreach (var (id, drift, reason) in new[] { ("I01", "guid", "resource_guid_drift"), ("I02", "hash", "source_hash_drift"), ("I03", "epoch", "build_epoch_drift"),
            ("I04", "strategy", "strategy_version_drift"), ("I05", "base", "base_schema_version_drift"), ("I06", "enrichment", "enrichment_schema_version_drift") })
            Add(id, drift, "  m_Name: clip\n", status: "Incomplete", reason: reason, drift: drift);
        Add("I07", "class", "", status: "Unsupported", reason: "strategy_not_registered", yaml: Header(false).Replace("!u!74", "!u!114", StringComparison.Ordinal) + "  m_Name: clip\n");
        Add("I07", "root", "", status: "Unsupported", reason: "strategy_not_registered", yaml: Header(false).Replace("AnimationClip:", "Custom:", StringComparison.Ordinal) + "  m_Name: clip\n");
        Add("I07", "extension", "  m_Name: clip\n", status: "Unsupported", reason: "strategy_not_registered", path: "Assets/Boundary.asset");
        Add("I08", "provider_failure", "  broken: [\n", status: "Invalid", reason: "yaml_syntax_error");
        Add("I08", "pre_cancel", "  m_Name: clip\n", status: "Incomplete", reason: "cancelled", cancel: "pre");
        var lookalike = "  m_SavedProperties: {m_Colors: [{ignored: " + Reference + "}]}\n";
        var legal = "  m_Shader: " + Reference + "\n  m_SavedProperties: {m_Colors: [{_Color: {r: 1, g: 0, b: 0, a: 1}}]}\n";
        foreach (var profile in new[] { "Default", "MaterialHybrid" })
        {
            Add("D01", profile + "_legal", legal, new[] { "Material.m_Shader" }, mat: true, entry: "legacy", profile: profile);
            Add("D01", profile + "_lookalike", lookalike, mat: true, entry: "legacy", profile: profile);
        }
        Add("D01", "candidate_rejects_lookalike", lookalike, status: "Unsupported", reason: "semantic_shape_unsupported", mat: true);
        Add("D02", "default_animation_reference", "  m_PositionCurves: [{curve: {m_Curve: [{value: " + Reference + "}]}}]\n", new[] { "AnimationClip.m_PositionCurves[0].curve.m_Curve[0].value" }, entry: "legacy");
        Add("D02", "default_duplicate", "  ordinary: 1\n  ordinary: 2\n", status: "Invalid", reason: "duplicate_key", entry: "legacy");
        Add("D02", "candidate_duplicate", "  ordinary: 1\n  ordinary: 2\n", status: "Invalid", reason: "duplicate_key");
        return list;
    }

    private static Observation Execute(Fixture fixture, P.UnityYamlResourceStrategyIdentity current, P.UnityYamlResourceStrategyIdentity expected)
    {
        using var cancellation = new CancellationTokenSource();
        if (fixture.Cancel == "pre") cancellation.Cancel();
        var previous = P.YamlDotNetUnitySyntaxParser.ValidationObserver.Value;
        try
        {
            if (fixture.Cancel == "scan") P.YamlDotNetUnitySyntaxParser.ValidationObserver.Value = value => { if (value.ScalarValue == "cancel_here") cancellation.Cancel(); };
            if (fixture.Entry == "candidate")
            {
                var run = P.UnityYamlSemanticCandidate.Execute(new StringReader(fixture.Yaml), fixture.Path, current, expected, cancellation.Token);
                return new(run.BaseResult.Status.ToString(), run.BaseResult.Reason, run.BaseResult.CanCommit, run.BaseResult.EnrichmentJobCreated,
                    run.BaseResult.Facts.ToArray(), run.ObservedFacts.ToArray(), run.BaseResult.DeferredSemantics?.DeferredFields.ToArray() ?? Array.Empty<string>(),
                    run.Messages.Last().GetType().Name, run.ProviderResult.Success, run.ProviderResult.FailureCode, run.Messages.Cast<object>().ToArray(), run.BaseResult.Identity, run.Diagnostics.ToArray());
            }
            var messages = new List<P.ProviderFileMessage>();
            var diagnostics = new List<P.ReferenceDiagnostic>();
            var provider = new P.UnityYamlReferenceProvider().Execute(new StringReader(fixture.Yaml), "legacy-control", fixture.Path, current.ResourceGuid,
                new(1, 1_000_000), messages.Add, diagnostics.Add, cancellation.Token, null, resourceProfile: Enum.Parse<P.UnityYamlResourceProfile>(fixture.Profile));
            var facts = messages.OfType<P.FactBatchProduced>().SelectMany(p => p.Batch.Facts).ToArray();
            return new(provider.Success ? "Complete" : "Invalid", provider.FailureCode ?? "complete", provider.Success, false, facts, facts, Array.Empty<string>(),
                messages.Last().GetType().Name, provider.Success, provider.FailureCode, messages.Cast<object>().ToArray(), current, diagnostics.ToArray());
        }
        finally { P.YamlDotNetUnitySyntaxParser.ValidationObserver.Value = previous; }
    }

    // Independent hand-authored ordered paths plus fixed fixture text positions;
    // neither tested entry participates in constructing expected Facts.
    private static P.NormalizedReferenceFact[] Golden(Fixture fixture)
    {
        var positions = new List<(int Line, int Column, int Document)>(); var doc = -1; var lines = fixture.Yaml.Split('\n');
        for (var line = 0; line < lines.Length; line++)
        {
            if (lines[line].StartsWith("---", StringComparison.Ordinal)) doc++;
            var index = 0;
            while ((index = lines[line].IndexOf(TargetGuid, index, StringComparison.Ordinal)) >= 0)
            { positions.Add((line + 1, index + 1, doc)); index += TargetGuid.Length; }
        }
        if (fixture.FactPaths.Length == 0) return Array.Empty<P.NormalizedReferenceFact>();
        Require(positions.Count == fixture.FactPaths.Length, "golden_fixture_reference_count:" + fixture.Case);
        return fixture.FactPaths.Select((path, index) =>
        {
            var position = positions[index]; var mat = fixture.Path.EndsWith(".mat", StringComparison.Ordinal);
            // Partial Material references can be observed provisionally but are never publishable.
            long? fileId = fixture.Case == "M16" && fixture.Control.EndsWith("guid_only", StringComparison.Ordinal) ? null : 1;
            int? serializedType = fixture.Case == "M16" ? null : 3;
            return new P.NormalizedReferenceFact(SourceGuid, TargetGuid, path == "Material.m_Shader" ? P.ReferenceRelation.MaterialShader : P.ReferenceRelation.SerializedReference,
                new(fixture.Path, new(position.Document, mat ? 21 : 74, mat ? 2100000 : 74000000 + position.Document, false),
                    path, position.Line, position.Column, fileId, serializedType, "unity_yaml_v1"));
        }).ToArray();
    }
    private static object Tuple(Fixture fixture) => new { path = fixture.Path,
        class_id = fixture.Yaml.Contains("!u!114", StringComparison.Ordinal) ? 114 : fixture.Path.EndsWith(".mat", StringComparison.Ordinal) ? 21 : 74,
        root = fixture.Yaml.Contains("\nCustom:", StringComparison.Ordinal) ? "Custom" : fixture.Path.EndsWith(".mat", StringComparison.Ordinal) ? "Material" : "AnimationClip" };
    private static string Prefix(Fixture fixture) => "document[0]/object[" + (fixture.Path.EndsWith(".mat", StringComparison.Ordinal) ? "21:2100000" : "74:74000000") + "]/";
    private static P.UnityYamlResourceStrategyIdentity Identity(Fixture fixture) => new(SourceGuid, Hash(fixture.Yaml), Epoch,
        fixture.Path.EndsWith(".mat", StringComparison.Ordinal) ? "material-base-v1" : "animation-base-v1", "resdb-base-facts-v1", "resdb-enrichment-facts-v1");
    private static P.UnityYamlResourceStrategyIdentity Drift(P.UnityYamlResourceStrategyIdentity value, string? drift) => drift switch
    {
        "guid" => value with { ResourceGuid = "1123456789abcdef0123456789abcdef" }, "hash" => value with { SourceHash = new string('f', 64) },
        "epoch" => value with { BuildEpoch = "223e4567-e89b-42d3-a456-426614174000" }, "strategy" => value with { StrategyVersion = "animation-base-v2" },
        "base" => value with { BaseSchemaVersion = "resdb-base-facts-v2" }, "enrichment" => value with { EnrichmentSchemaVersion = "resdb-enrichment-facts-v2" }, _ => value
    };
    private static string Header(bool mat) => "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!" + (mat ? "21 &2100000\nMaterial:\n" : "74 &74000000\nAnimationClip:\n");
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    private static string Env(string suffix) => Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_" + suffix) ?? "unavailable";
    private static void Save(string root, string name, object value) => File.WriteAllText(Path.Combine(root, name), JsonSerializer.Serialize(value));
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
