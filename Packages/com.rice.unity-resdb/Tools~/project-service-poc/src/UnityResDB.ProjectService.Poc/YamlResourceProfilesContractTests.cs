#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Text.Json;
using Provider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

// This is the profile contract stage. Profiles are selected and passed through
// the existing provider, but all profiles intentionally retain the current
// projection behavior until a later focused optimization slice is authorized.
internal static class YamlResourceProfilesContractTests
{
    private const string SourceGuid = "0123456789abcdef0123456789abcdef";
    private const string TargetGuid = "fedcba9876543210fedcba9876543210";

    private sealed record Fixture(
        string Name,
        string LogicalPath,
        long ClassId,
        string RootType,
        string Yaml,
        Provider.UnityYamlResourceProfile ExpectedProfile);

    public static int Run(ProjectServicePaths paths)
    {
        var fixtures = new[]
        {
            new Fixture("animation_clip_value_dense", "Assets/Test.anim", 74, "AnimationClip",
                AnimationClip(), Provider.UnityYamlResourceProfile.ValueDenseCandidate),
            new Fixture("material_hybrid", "Assets/Test.mat", 21, "Material",
                Material(), Provider.UnityYamlResourceProfile.MaterialHybrid),
            new Fixture("prefab_graph", "Assets/Test.prefab", 1, "GameObject",
                Prefab(), Provider.UnityYamlResourceProfile.GraphReference),
            new Fixture("scene_graph", "Assets/Test.unity", 29, "OcclusionCullingSettings",
                Scene(), Provider.UnityYamlResourceProfile.GraphReference),
            new Fixture("animator_controller_graph", "Assets/Test.controller", 91,
                "AnimatorController", Controller(), Provider.UnityYamlResourceProfile.GraphReference),
            new Fixture("script_defined_asset_default", "Assets/Test.asset", 114,
                "MonoBehaviour", ScriptAsset(), Provider.UnityYamlResourceProfile.Default)
        };

        var passed = new List<string>();
        foreach (var fixture in fixtures)
        {
            Console.WriteLine("YAML_RESOURCE_PROFILE|" + fixture.Name + "|starting");
            var selected = Provider.UnityYamlResourceProfileSelector.Select(
                fixture.LogicalPath, fixture.ClassId, fixture.RootType);
            Require(selected == fixture.ExpectedProfile,
                fixture.Name + ": profile selection was " + selected + ", expected " + fixture.ExpectedProfile);

            var baseline = Execute(fixture, Provider.UnityYamlResourceProfile.Default);
            var profiled = Execute(fixture, selected);
            Require(baseline.Success && profiled.Success &&
                    baseline.FailureCode == profiled.FailureCode &&
                    baseline.FactCount == profiled.FactCount &&
                    baseline.Facts.SequenceEqual(profiled.Facts) &&
                    baseline.Diagnostics.SequenceEqual(profiled.Diagnostics) &&
                    baseline.Summary!.Documents.SequenceEqual(profiled.Summary!.Documents) &&
                    baseline.Messages.SequenceEqual(profiled.Messages),
                fixture.Name + ": profile changed provider semantics.");
            AssertGolden(fixture, profiled.Facts);
            AssertDiagnosticStreams(fixture, selected);

            passed.Add(fixture.Name);
            Console.WriteLine("YAML_RESOURCE_PROFILE|" + fixture.Name + "|passed");
        }
        SelectionGuards();
        passed.Add("profile_selection_guards_and_document_isolation");
        FailureControls();
        passed.Add("profile_failures_cancellation_and_utf8");

        paths.AssertOwned(paths.RunRoot);
        File.WriteAllText(Path.Combine(paths.RunRoot, "yaml-resource-profiles.json"),
            JsonSerializer.Serialize(new
            {
                schema = "unity-resdb-yaml-resource-profiles-v1",
                repository_identity = Env("REPOSITORY_IDENTITY"),
                source_snapshot_sha256 = Env("SOURCE_SHA256"),
                harness_build_sha256 = Env("HARNESS_BUILD_SHA256"),
                production_build_sha256 = Env("PRODUCTION_BUILD_SHA256"),
                expected_fixture_count = fixtures.Length + 2,
                completed_fixture_names = passed,
                profile_behavior = "selection_and_provider_plumbing_only",
                claim = "resource-family classification and default semantic equivalence; no speedup"
            }));
        Console.WriteLine($"YAML resource profile fixtures: {passed.Count}/{fixtures.Length + 2}");
        return 0;
    }

    private static string Env(string suffix) =>
        Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_" + suffix) ?? "unavailable";

    private static (bool Success, string? FailureCode, int FactCount,
        Provider.NormalizedReferenceFact[] Facts, Provider.ReferenceDiagnostic[] Diagnostics,
        Provider.UnityYamlParseSummary? Summary, string[] Messages) Execute(
        Fixture fixture, Provider.UnityYamlResourceProfile profile)
    {
        var messages = new List<Provider.ProviderFileMessage>();
        var diagnostics = new List<Provider.ReferenceDiagnostic>();
        var result = new Provider.UnityYamlReferenceProvider().Execute(
            new StringReader(fixture.Yaml), fixture.Name, fixture.LogicalPath, SourceGuid,
            new(1, 1_000_000), messages.Add, diagnostics.Add, CancellationToken.None,
            coordinateMap: null, retainDocumentSummaries: true, resourceProfile: profile);
        var facts = messages.OfType<Provider.FactBatchProduced>()
            .SelectMany(value => value.Batch.Facts).ToArray();
        var lifecycle = new Provider.ProviderAttemptLifecycleValidator(new(1, 1_000_000));
        Provider.ProviderAttemptTerminal? terminal = null;
        foreach (var message in messages) terminal = lifecycle.Accept(message) ?? terminal;
        Require(terminal is { CanCommit: true } && messages.Last() is Provider.FileCompleted,
            fixture.Name + ": success lifecycle did not close.");
        return (result.Success, result.FailureCode, result.FactCount, facts, diagnostics.ToArray(),
            result.SyntaxSummary, messages.Select(value => value.GetType().Name).ToArray());
    }

    private static string Header(long classId, long anchor, string root) =>
        $"%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!{classId} &{anchor}\n{root}:\n";

    private static string AnimationClip() => Header(74, 7400000, "AnimationClip") +
        "  m_Name: dense\n" +
        "  m_RotationCurves:\n" +
        "  - curve:\n      serializedVersion: 2\n      m_Curve:\n" +
        "      - time: 0\n        value: {x: 0, y: 0, z: 0, w: 1}\n" +
        "        inSlope: {x: 0, y: 0, z: 0, w: 0}\n" +
        "      - time: 1\n        value: {x: 0, y: 1, z: 0, w: 0}\n" +
        "        outSlope: {x: 0, y: 0, z: 0, w: 0}\n" +
        "    path: root\n  m_PPtrCurves:\n  - curve:\n    - time: 0\n" +
        "      value: {fileID: 1, guid: " + TargetGuid + ", type: 3}\n" +
        "  m_Events:\n  - time: 1\n    functionName: Event\n" +
        "    objectReferenceParameter: {fileID: 1, guid: " + TargetGuid + ", type: 3}\n";

    private static string Material() => Header(21, 2100000, "Material") +
        "  m_Name: material\n" +
        "  m_Shader: {fileID: 4800000, guid: " + TargetGuid + ", type: 3}\n" +
        "  m_SavedProperties:\n" +
        "    m_TexEnvs:\n" +
        "      data: {m_Texture: {fileID: 2800000, guid: " + TargetGuid + ", type: 3}}\n" +
        "      data: {m_Texture: {fileID: 2800000, guid: " + TargetGuid + ", type: 3}}\n" +
        "    m_Floats:\n" +
        "      data: 1\n      data: 2\n" +
        "    m_Colors:\n" +
        "      data: {r: 1, g: 0, b: 0, a: 1}\n";

    private static string Prefab() =>
        Header(1, 1, "GameObject") +
        "  m_Name: prefab\n  external: {fileID: 1, guid: " + TargetGuid + ", type: 3}\n  m_Component:\n  - component: {fileID: 4}\n" +
        "--- !u!4 &4\nTransform:\n  m_GameObject: {fileID: 1}\n  m_Father: {fileID: 0}\n";

    private static string Scene() =>
        Header(29, 1, "OcclusionCullingSettings") +
        "  serializedVersion: 2\n  m_OcclusionCullingData: {fileID: 0}\n" +
        "--- !u!1 &2\nGameObject:\n  m_Name: sceneObject\n  m_Component:\n  - component: {fileID: 4}\n" +
        "  external: {fileID: 1, guid: " + TargetGuid + ", type: 3}\n" +
        "--- !u!4 &4\nTransform:\n  m_GameObject: {fileID: 2}\n";

    private static string Controller() =>
        Header(91, 9100000, "AnimatorController") +
        "  m_Name: controller\n  m_AnimatorLayers:\n  - m_StateMachine: {fileID: 1107}\n" +
        "--- !u!1107 &1107\nAnimatorStateMachine:\n  m_Name: Base Layer\n" +
        "  external: {fileID: 1, guid: " + TargetGuid + ", type: 3}\n";

    private static string ScriptAsset() => Header(114, 11400000, "MonoBehaviour") +
        "  m_Name: scriptAsset\n" +
        "  m_Script: {fileID: 11500000, guid: " + TargetGuid + ", type: 3}\n" +
        "  value: 1\n";

    private static void AssertGolden(Fixture fixture, Provider.NormalizedReferenceFact[] facts)
    {
        var expected = fixture.Name switch
        {
            "animation_clip_value_dense" => new[]
            {
                ("AnimationClip.m_PPtrCurves[0].curve[0].value", 0, 74L, 7400000L, 1L, Provider.ReferenceRelation.SerializedReference),
                ("AnimationClip.m_Events[0].objectReferenceParameter", 0, 74L, 7400000L, 1L, Provider.ReferenceRelation.SerializedReference)
            },
            "material_hybrid" => new[]
            {
                ("Material.m_Shader", 0, 21L, 2100000L, 4800000L, Provider.ReferenceRelation.MaterialShader),
                ("Material.m_SavedProperties.m_TexEnvs.data[0].m_Texture", 0, 21L, 2100000L, 2800000L, Provider.ReferenceRelation.SerializedReference),
                ("Material.m_SavedProperties.m_TexEnvs.data[1].m_Texture", 0, 21L, 2100000L, 2800000L, Provider.ReferenceRelation.SerializedReference)
            },
            "prefab_graph" => new[] { ("GameObject.external", 0, 1L, 1L, 1L, Provider.ReferenceRelation.SerializedReference) },
            "scene_graph" => new[] { ("GameObject.external", 1, 1L, 2L, 1L, Provider.ReferenceRelation.SerializedReference) },
            "animator_controller_graph" => new[] { ("AnimatorStateMachine.external", 1, 1107L, 1107L, 1L, Provider.ReferenceRelation.SerializedReference) },
            "script_defined_asset_default" => new[] { ("MonoBehaviour.m_Script", 0, 114L, 11400000L, 11500000L, Provider.ReferenceRelation.ComponentScript) },
            _ => throw new InvalidOperationException("Missing independent fixture golden.")
        };
        var positions = fixture.Yaml.Split('\n').Select((line, index) => (line, index))
            .Where(value => value.line.Contains(TargetGuid, StringComparison.Ordinal)).ToArray();
        Require(facts.Length == expected.Length && positions.Length == expected.Length,
            fixture.Name + ": missing or extra external references.");
        for (var i = 0; i < expected.Length; i++)
        {
            var (path, doc, classId, anchor, fileId, relation) = expected[i];
            var golden = new Provider.NormalizedReferenceFact(SourceGuid, TargetGuid, relation,
                new(fixture.LogicalPath, new(doc, classId, anchor, false), path,
                    positions[i].index + 1, positions[i].line.IndexOf(TargetGuid, StringComparison.Ordinal) + 1,
                    fileId, 3, "unity_yaml_v1"));
            Require(facts[i] == golden, fixture.Name + ": independent ordered Fact/coordinate mismatch " + i);
        }
    }

    private static void AssertDiagnosticStreams(Fixture fixture, Provider.UnityYamlResourceProfile selected)
    {
        var parser = new Provider.YamlDotNetUnitySyntaxParser();
        var baseline = new List<Provider.UnityYamlSyntaxEvent>();
        var profiled = new List<Provider.UnityYamlSyntaxEvent>();
        var first = parser.Parse(new StringReader(fixture.Yaml), Provider.UnityYamlParsePurpose.StructureValidation,
            new(true, true, true), null, baseline.Add, CancellationToken.None);
        var second = parser.Parse(new StringReader(fixture.Yaml), Provider.UnityYamlParsePurpose.ReferenceExtraction,
            new(true, true, true), _ => { }, profiled.Add, CancellationToken.None, resourceProfile: selected);
        Require(first.Success && second.Success && baseline.SequenceEqual(profiled) &&
            first.Summary!.EventSha256 == second.Summary!.EventSha256 &&
            first.Summary.EventCount == second.Summary.EventCount,
            fixture.Name + ": full diagnostics or fingerprint changed.");
    }

    private static void SelectionGuards()
    {
        foreach (var (path, classId, root) in new[]
        {
            ("Assets/Test.anim", 114L, "AnimationClip"),
            ("Assets/Test.anim", 74L, "Custom"),
            ("Assets/Test.asset", 74L, "AnimationClip"),
            ("Assets/Test.mat", 114L, "Material"),
            ("Assets/Test.mat", 21L, "Custom"),
            ("Assets/Test.prefab", 114L, "MonoBehaviour"),
            ("Assets/Test.controller", 999L, "AnimatorController"),
            ("Assets/Test.playable", 21L, "Material")
        }) Require(Provider.UnityYamlResourceProfileSelector.Select(path, classId, root) ==
            Provider.UnityYamlResourceProfile.Default, "Profile leaked into unknown class/root/extension.");
        // Selection is stateless and receives each document's own identity.
        var classes = new[] { (21L, "Material"), (114L, "MonoBehaviour"), (74L, "AnimationClip"), (999L, "Unknown") };
        var profiles = classes.Select(value => Provider.UnityYamlResourceProfileSelector.Select(
            "Assets/Mixed.anim", value.Item1, value.Item2)).ToArray();
        Require(profiles.SequenceEqual(new[] { Provider.UnityYamlResourceProfile.MaterialHybrid,
            Provider.UnityYamlResourceProfile.Default, Provider.UnityYamlResourceProfile.ValueDenseCandidate,
            Provider.UnityYamlResourceProfile.Default }), "Profile selector retained previous document state.");
    }

    private static void FailureControls()
    {
        foreach (var profile in Enum.GetValues<Provider.UnityYamlResourceProfile>())
        {
            var parser = new Provider.YamlDotNetUnitySyntaxParser();
            foreach (var (body, code) in new[] { ("  x: 1\n  x: 2\n", "duplicate_key"),
                ("  x: [1,\n", "yaml_syntax_error"), ("  x: *missing\n", "alias_not_supported") })
            {
                var result = parser.ParseReferences(new StringReader(Header(74, 1, "AnimationClip") + body),
                    _ => { }, CancellationToken.None, resourceProfile: profile);
                Require(!result.Success && result.FailureCode == code, "Profile changed failure " + code);
            }
            using var cancellation = new CancellationTokenSource();
            var messages = new List<Provider.ProviderFileMessage>();
            var cancelled = new Provider.UnityYamlReferenceProvider().Execute(new StringReader(AnimationClip()),
                "profile-cancel", "Assets/Test.anim", SourceGuid, new(1, 1_000_000),
                message => { messages.Add(message); if (message is Provider.FileStarted) cancellation.Cancel(); },
                null, cancellation.Token, null, resourceProfile: profile);
            Require(!cancelled.Success && cancelled.FailureCode == "cancelled" &&
                messages.Last() is Provider.FileFailed { Cancelled: true } &&
                !messages.OfType<Provider.FileCompleted>().Any(), "Profile lost cancelled terminal.");
            var bytes = System.Text.Encoding.UTF8.GetBytes(Header(74, 1, "AnimationClip") + "  x: ")
                .Concat(new byte[] { 0xff }).ToArray();
            using var stream = new MemoryStream(bytes);
            using var reader = new StreamReader(stream, new System.Text.UTF8Encoding(false, true));
            var encoding = parser.ParseReferences(reader, _ => { }, CancellationToken.None, resourceProfile: profile);
            Require(!encoding.Success && encoding.FailureCode == "invalid_utf8", "Profile hid invalid UTF-8.");
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
#endif
