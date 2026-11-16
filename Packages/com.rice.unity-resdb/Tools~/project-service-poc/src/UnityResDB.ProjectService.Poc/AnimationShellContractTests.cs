#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using P = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class AnimationShellContractTests
{
    private const string SourceGuid = "0123456789abcdef0123456789abcdef";
    private const string TargetGuid = "fedcba9876543210fedcba9876543210";
    private const string Epoch = "123e4567-e89b-42d3-a456-426614174000";
    private const string Reference = "{fileID: 1, guid: " + TargetGuid + ", type: 3}";
    private const string Numeric = "[{time: 0, value: {x: 0, y: 1, z: 2}}]";
    private const string NumericPath = "AnimationClip.m_PositionCurves[0].curve.m_Curve";
    private static string NumericBody => "  m_PositionCurves: [{curve: {m_Curve: " + Numeric + "}}]\n";
    // Frozen before execution: 16 case IDs / 48 named subcontrols / 48 calls.
    // One parser/Provider invocation per subcontrol; imported controls = 0.
    internal const int ExpectedCaseCount = 16;
    internal const int ExpectedCallCount = 48;
    private static readonly string[] CaseIds = { "A01","A02","A03","A04","A05","A06","A07","A08","A09","A10","A11","A12","A13","A14","A15","A16" };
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
        Save(output, "plan.json", new { schema = "task181-plan-v1", expected_cases = CaseIds, expected_calls = ExpectedCallCount, imported = 0, fixtures });
        foreach (var fixture in fixtures)
        {
            var key = fixture.Case + "/" + fixture.Control;
            Console.WriteLine("ANIMATION_SHELL|" + key + "|starting");
            Observation? actual = null;
            Exception? error = null;
            var identity = Identity(fixture);
            var current = Drift(identity, fixture.Drift);
            var expectedFacts = Golden(fixture);
            var expectedDeferred = fixture.DeferredPaths.Select(path => Prefix(fixture) + path).ToArray();
            try { actualCalls++; actual = Execute(fixture, current, identity); }
            catch (Exception failure) { error = failure; }
            Save(output, fixture.Case + "-" + fixture.Control + ".raw.json", new { fixture, identity, current, actual, raw_error = error?.ToString() });
            var diagnosticControl = fixture.Control switch
            {
                "script_null" or "additive_null" => actual is { Diagnostics.Length: 1 } && actual.Diagnostics[0].Code == "null_reference",
                "script_local" or "additive_local" => actual is { Diagnostics.Length: 1 } && actual.Diagnostics[0].Code == "local_reference_ignored",
                _ => true
            };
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
            Console.WriteLine("ANIMATION_SHELL|" + key + "|passed");
        }
        WriteDetail(output, fixtures, rows, actualCalls, true);
        Console.WriteLine($"Resource semantic boundary fixtures: {ExpectedCaseCount}/{ExpectedCaseCount}; calls={actualCalls}; imported=0");
        _ = paths; return 0;
    }
    private static void WriteDetail(string output, List<Fixture> fixtures, List<object> rows, int executed, bool complete) =>
        Save(output, "detail.json", new { schema = "task181-semantic-detail-v2", complete, expected_case_count = ExpectedCaseCount,
            expected_call_count = ExpectedCallCount, executed, imported = 0, pending = fixtures.Skip(executed).Select(f => f.Case + "/" + f.Control),
            repository_identity = Env("REPOSITORY_IDENTITY"), source_snapshot_sha256 = Env("SOURCE_SHA256"),
            harness_build_sha256 = Env("HARNESS_BUILD_SHA256"), production_build_sha256 = Env("PRODUCTION_BUILD_SHA256"), rows });

    private static List<Fixture> Plan()
    {
        var list = new List<Fixture>();
        void Add(string id, string control, string body, string[]? facts = null, string status = "Complete", string reason = "complete", string? yaml = null, string? drift = null, string? cancel = null, string entry = "candidate", string[]? deferred = null) => list.Add(new(id, control, yaml ?? Header(false) + body, "Assets/Boundary.anim", entry, "Default", status, reason, facts ?? Array.Empty<string>(), deferred ?? Array.Empty<string>(), drift, cancel));
        string NumericScalarBody(string inSlope, string outSlope) => "  m_PositionCurves: [{curve: {m_Curve: [{time: 0, value: 1, inSlope: " + inSlope + ", outSlope: " + outSlope + ", tangentMode: 0, weightedMode: 0, inWeight: 0, outWeight: 0}]}}]\n";
        string Binding(string pointer, string suffix = "") => "  m_ClipBindingConstant: {genericBindings: [{serializedVersion: 2, path: 12, attribute: 3, script: " + pointer + ", typeID: 114, customType: 0, isPPtrCurve: 0, isIntCurve: 0, isSerializeReferenceCurve: 0" + suffix + "}], pptrCurveMapping: []}\n";
        string Settings(string pointer) => "  m_AnimationClipSettings: {m_AdditiveReferencePoseClip: " + pointer + "}\n";
        foreach (var (control, field) in new[] { ("compressed_empty","m_CompressedRotationCurves"), ("editor_empty","m_EditorCurves"), ("euler_editor_empty","m_EulerEditorCurves") }) Add("A01", control, "  " + field + ": []\n");
        Add("A01", "mapping_empty", "  m_ClipBindingConstant: {pptrCurveMapping: []}\n");
        Add("A02", "bounds_valid", "  m_Bounds: {m_Center: {x: 0, y: -1, z: 2}, m_Extent: {x: 1, y: 2, z: 3}}\n");
        foreach (var (control, body) in new[] { ("bounds_missing", "{m_Center: {x: 0, y: 1}, m_Extent: {x: 1, y: 2, z: 3}}"), ("bounds_extra", "{m_Center: {x: 0, y: 1, z: 2, w: 3}, m_Extent: {x: 1, y: 2, z: 3}}"), ("bounds_type", "{m_Center: {x: bad, y: 1, z: 2}, m_Extent: {x: 1, y: 2, z: 3}}"), ("bounds_pointer", "{m_Center: {fileID: 0}, m_Extent: {x: 1, y: 2, z: 3}}") }) Add("A03", control, "  m_Bounds: " + body + "\n", status: "Unsupported", reason: "semantic_shape_unsupported");
        Add("A04", "bindings_single", Binding(Reference), new[] { "AnimationClip.m_ClipBindingConstant.genericBindings[0].script" });
        Add("A04", "bindings_multiple_ordered", "  m_ClipBindingConstant: {genericBindings: [{script: " + Reference + "}, {script: " + Reference + "}], pptrCurveMapping: []}\n", new[] { "AnimationClip.m_ClipBindingConstant.genericBindings[0].script", "AnimationClip.m_ClipBindingConstant.genericBindings[1].script" });
        Add("A04", "bindings_duplicate", Binding("{fileID: 0}", ", path: 9"), status: "Invalid", reason: "duplicate_key");
        foreach (var (control, pointer) in new[] { ("script_null", "{fileID: 0}"), ("script_local", "{fileID: 12}"), ("script_external", Reference) }) Add("A05", control, Binding(pointer), control == "script_external" ? new[] { "AnimationClip.m_ClipBindingConstant.genericBindings[0].script" } : null);
        Add("A05", "script_partial", Binding("{guid: " + TargetGuid + "}"), status: "Incomplete", reason: "reference_shape_incomplete");
        Add("A06", "mapping_empty_branch", Binding("{fileID: 0}"));
        Add("A06", "mapping_nonempty", "  m_ClipBindingConstant: {pptrCurveMapping: [1]}\n", status: "Unsupported", reason: "semantic_shape_unsupported");
        Add("A06", "mapping_wrong_context", "  pptrCurveMapping: []\n", status: "Unsupported", reason: "semantic_shape_unsupported");
        foreach (var (control, pointer) in new[] { ("additive_null", "{fileID: 0}"), ("additive_local", "{fileID: 12}"), ("additive_external", Reference) }) Add("A07", control, Settings(pointer), control == "additive_external" ? new[] { "AnimationClip.m_AnimationClipSettings.m_AdditiveReferencePoseClip" } : null);
        Add("A07", "additive_partial", Settings("{guid: " + TargetGuid + "}"), status: "Incomplete", reason: "reference_shape_incomplete");
        Add("A08", "settings_valid", "  m_AnimationClipSettings: {serializedVersion: 2, m_StartTime: 0, m_StopTime: 1.5, m_AdditiveReferencePoseTime: 0, m_OrientationOffsetY: 0, m_Level: 0, m_CycleOffset: 0, m_HasAdditiveReferencePose: 0, m_LoopTime: 1, m_LoopBlend: 0, m_LoopBlendOrientation: 0, m_LoopBlendPositionY: 0, m_LoopBlendPositionXZ: 0, m_KeepOriginalOrientation: 1, m_KeepOriginalPositionY: 1, m_KeepOriginalPositionXZ: 1, m_HeightFromFeet: 0, m_Mirror: 0}\n");
        Add("A08", "settings_type", "  m_AnimationClipSettings: {m_LoopTime: 1.5}\n", status: "Unsupported", reason: "semantic_shape_unsupported");
        Add("A08", "settings_unknown", "  m_AnimationClipSettings: {unknown: 1}\n", status: "Unsupported", reason: "semantic_shape_unsupported");
        Add("A09", "binding_reference_then_unknown", Binding(Reference, ", unknown: 1"), new[] { "AnimationClip.m_ClipBindingConstant.genericBindings[0].script" }, status: "Unsupported", reason: "semantic_shape_unsupported");
        Add("A10", "two_documents", "", new[] { "AnimationClip.m_ClipBindingConstant.genericBindings[0].script", "AnimationClip.m_AnimationClipSettings.m_AdditiveReferencePoseClip" }, yaml: Header(false) + Binding(Reference) + "--- !u!74 &74000001\nAnimationClip:\n" + Settings(Reference));
        Add("A11", "default_valid", Binding(Reference), new[] { "AnimationClip.m_ClipBindingConstant.genericBindings[0].script" }, entry: "legacy");
        Add("A11", "default_lookalike", "  m_AnimationClipSettings: {unknown: " + Reference + "}\n", new[] { "AnimationClip.m_AnimationClipSettings.unknown" }, entry: "legacy");
        Add("A12", "candidate_valid", Binding(Reference), new[] { "AnimationClip.m_ClipBindingConstant.genericBindings[0].script" });
        Add("A12", "candidate_unknown", "  m_AnimationClipSettings: {unknown: " + Reference + "}\n", new[] { "AnimationClip.m_AnimationClipSettings.unknown" }, status: "Unsupported", reason: "semantic_shape_unsupported");
        Add("A13", "precancel", "  m_Name: clip\n", status: "Incomplete", reason: "cancelled", cancel: "pre");
        Add("A13", "midcancel", "  m_Name: cancel_here\n" + Binding(Reference), status: "Incomplete", reason: "cancelled", cancel: "scan");
        foreach (var (control, drift, reason) in new[] { ("drift_guid", "guid", "resource_guid_drift"), ("drift_source", "hash", "source_hash_drift"), ("drift_epoch", "epoch", "build_epoch_drift"), ("drift_strategy", "strategy", "strategy_version_drift"), ("drift_base", "base", "base_schema_version_drift"), ("drift_enrichment", "enrichment", "enrichment_schema_version_drift") }) Add("A14", control, "  m_Name: clip\n", status: "Incomplete", reason: reason, drift: drift);
        Add("A15", "generic_duplicate", "  ordinary: 1\n  ordinary: 2\n", status: "Invalid", reason: "duplicate_key");
        Add("A15", "malformed_yaml", "  broken: [\n", status: "Invalid", reason: "yaml_syntax_error");
        Add("A15", "unregistered_strategy", "", status: "Unsupported", reason: "strategy_not_registered", yaml: Header(false).Replace("!u!74", "!u!114", StringComparison.Ordinal) + "  m_Name: clip\n");
        Add("A16", "infinity_positive", NumericScalarBody("Infinity", "0"), deferred: new[] { NumericPath });
        Add("A16", "infinity_negative", NumericScalarBody("-Infinity", "0"), deferred: new[] { NumericPath });
        Add("A16", "finite_decimal", NumericScalarBody("0.125", "-3.5"), deferred: new[] { NumericPath });
        Add("A16", "infinity_lowercase_rejected", NumericScalarBody("infinity", "0"), status: "Unsupported", reason: "semantic_shape_unsupported");
        Add("A16", "nan_rejected", NumericScalarBody("NaN", "0"), status: "Unsupported", reason: "semantic_shape_unsupported");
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
            return new P.NormalizedReferenceFact(SourceGuid, TargetGuid, path == "Material.m_Shader" ? P.ReferenceRelation.MaterialShader : P.ReferenceRelation.SerializedReference,
                new(fixture.Path, new(position.Document, mat ? 21 : 74, mat ? 2100000 : 74000000 + position.Document, false),
                    path, position.Line, position.Column, 1, 3, "unity_yaml_v1"));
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
