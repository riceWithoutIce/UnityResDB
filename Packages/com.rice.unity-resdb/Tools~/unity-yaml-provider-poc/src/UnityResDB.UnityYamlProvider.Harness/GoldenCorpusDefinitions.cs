using System.Text;

namespace Rice.UnityResDB.UnityYamlProvider;

internal enum GoldenTerminalOutcome
{
    Completed,
    Failed,
    Cancelled
}

internal sealed record GoldenExpectedFact(
    string SourceGuid,
    string TargetGuid,
    ReferenceRelation Relation,
    ReferenceTargetState TargetState,
    SourceDocumentIdentity SourceDocument,
    string FieldPath,
    long SourceLine,
    long SourceColumn,
    long? TargetFileId,
    int? SerializedType);

internal sealed record GoldenFixtureDefinition(
    string Name,
    string SourcePath,
    string SourceGuid,
    string ResourceClass,
    string Content,
    GoldenTerminalOutcome ExpectedTerminal,
    string? ExpectedFailureCode,
    IReadOnlyList<GoldenExpectedFact> ExpectedFacts,
    IReadOnlyList<string> ExpectedDiagnosticCodes,
    int ExpectedProvisionalFactCount,
    bool CancelAfterFirstBatch,
    bool ReviewedExtensionFixture);

internal sealed record GoldenTargetDefinition(
    string LogicalPath,
    string Guid,
    string ResourceClass,
    byte[] Content);

internal sealed record GoldenReverseQueryDefinition(
    string Name,
    string TargetGuid,
    IReadOnlyList<string> ExpectedSourcePaths);

internal static class GoldenCorpusDefinitions
{
    public const string MaterialGuid = "10000000000000000000000000000001";
    public const string PrefabGuid = "10000000000000000000000000000002";
    public const string SceneGuid = "10000000000000000000000000000003";
    public const string ScriptableObjectGuid = "10000000000000000000000000000004";
    public const string AnimationGuid = "10000000000000000000000000000005";
    public const string ControllerGuid = "10000000000000000000000000000006";

    public const string ShaderGuid = "20000000000000000000000000000001";
    public const string ScriptGuid = "20000000000000000000000000000002";
    public const string TextureGuid = "20000000000000000000000000000003";
    public const string AuxiliaryOpaqueGuid = "20000000000000000000000000000004";

    private static readonly IReadOnlyList<GoldenTargetDefinition> targets =
        new GoldenTargetDefinition[]
        {
            new(
                "Assets/Golden/Targets/Golden.shader",
                ShaderGuid,
                "shader_identity",
                Encoding.UTF8.GetBytes(
                    "Shader \"Rice/Golden\" { SubShader { Pass { } } }\n")),
            new(
                "Assets/Golden/Targets/GoldenBehaviour.cs",
                ScriptGuid,
                "monoscript_identity",
                Encoding.UTF8.GetBytes(
                    "using UnityEngine;\n\n" +
                    "public sealed class GoldenBehaviour : MonoBehaviour { }\n")),
            new(
                "Assets/Golden/Targets/GoldenTexture.png",
                TextureGuid,
                "opaque_texture_identity",
                new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }),
            new(
                "Assets/Golden/Targets/Auxiliary.wav",
                AuxiliaryOpaqueGuid,
                "opaque_audio_identity",
                new byte[] { 0x52, 0x49, 0x46, 0x46, 0x00, 0x00, 0x00, 0x00 })
        };

    private static readonly IReadOnlyList<GoldenFixtureDefinition> fixtures = CreateFixtures();

    private static readonly IReadOnlyList<GoldenReverseQueryDefinition> reverseQueries =
        new GoldenReverseQueryDefinition[]
        {
            new(
                "shader_to_material",
                ShaderGuid,
                new[] { "Assets/Golden/Materials/Golden.mat" }),
            new(
                "monoscript_to_prefab",
                ScriptGuid,
                new[] { "Assets/Golden/Prefabs/Golden.prefab" }),
            new(
                "material_to_prefab",
                MaterialGuid,
                new[] { "Assets/Golden/Prefabs/Golden.prefab" }),
            new(
                "texture_to_material_and_prefab",
                TextureGuid,
                new[]
                {
                    "Assets/Golden/Materials/Golden.mat",
                    "Assets/Golden/Prefabs/Golden.prefab"
                })
        };

    public static IReadOnlyList<GoldenTargetDefinition> Targets => targets;

    public static IReadOnlyList<GoldenFixtureDefinition> Fixtures => fixtures;

    public static IReadOnlyList<GoldenReverseQueryDefinition> ReverseQueries => reverseQueries;

    public static IReadOnlyList<string> ProjectTargetGuids => fixtures
        .Select(value => value.SourceGuid)
        .Concat(targets.Select(value => value.Guid))
        .Distinct(StringComparer.Ordinal)
        .OrderBy(value => value, StringComparer.Ordinal)
        .ToArray();

    public static void Validate()
    {
        RequireUnique(fixtures.Select(value => value.Name), "fixture name");
        RequireUnique(
            fixtures.Select(value => value.SourcePath).Concat(targets.Select(value => value.LogicalPath)),
            "logical path");
        RequireUnique(
            fixtures.Select(value => value.SourceGuid).Concat(targets.Select(value => value.Guid)),
            "GUID");

        var reviewedExtensions = fixtures
            .Where(value => value.ReviewedExtensionFixture)
            .Select(value => Path.GetExtension(value.SourcePath).ToLowerInvariant())
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();
        if (!reviewedExtensions.SequenceEqual(
                UnityYamlExtensionRegistry.ReviewedUnityYamlExtensions,
                StringComparer.Ordinal))
        {
            throw new InvalidOperationException(
                "Golden reviewed extensions do not exactly match the Provider registry.");
        }

        var projectGuids = ProjectTargetGuids.ToHashSet(StringComparer.Ordinal);
        var completedPaths = fixtures
            .Where(value => value.ExpectedTerminal == GoldenTerminalOutcome.Completed)
            .Select(value => value.SourcePath)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var fixture in fixtures)
        {
            var route = UnityYamlExtensionRegistry.Select(fixture.SourcePath);
            if (route.SourceProvider != SourceProviderKind.UnityYaml)
            {
                throw new InvalidOperationException(
                    $"Golden Provider fixture does not route as Unity YAML: {fixture.SourcePath}");
            }

            if (fixture.ExpectedFacts.Any(value =>
                    !string.Equals(value.SourceGuid, fixture.SourceGuid, StringComparison.Ordinal) ||
                    !projectGuids.Contains(value.TargetGuid) ||
                    value.TargetState != ReferenceTargetState.Unresolved))
            {
                throw new InvalidOperationException(
                    $"Golden expected facts escaped the fixture/catalog contract: {fixture.Name}");
            }

            if (fixture.ExpectedTerminal == GoldenTerminalOutcome.Completed)
            {
                if (fixture.ExpectedFailureCode != null ||
                    fixture.ExpectedProvisionalFactCount != 0 ||
                    fixture.CancelAfterFirstBatch)
                {
                    throw new InvalidOperationException(
                        $"Completed Golden fixture has failure-only expectations: {fixture.Name}");
                }
            }
            else if (string.IsNullOrWhiteSpace(fixture.ExpectedFailureCode))
            {
                throw new InvalidOperationException(
                    $"Failed Golden fixture has no expected failure code: {fixture.Name}");
            }
        }

        foreach (var target in targets)
        {
            var route = UnityYamlExtensionRegistry.Select(target.LogicalPath);
            if (route.SourceProvider == SourceProviderKind.UnityYaml || route.ReadsSourceContent)
            {
                throw new InvalidOperationException(
                    $"Golden identity/opaque target entered a content Provider: {target.LogicalPath}");
            }
        }

        foreach (var query in reverseQueries)
        {
            if (!projectGuids.Contains(query.TargetGuid) ||
                query.ExpectedSourcePaths.Any(value => !completedPaths.Contains(value)))
            {
                throw new InvalidOperationException(
                    $"Golden reverse query escaped the completed corpus: {query.Name}");
            }
        }
    }

    private static IReadOnlyList<GoldenFixtureDefinition> CreateFixtures()
    {
        const string materialPath = "Assets/Golden/Materials/Golden.mat";
        const string prefabPath = "Assets/Golden/Prefabs/Golden.prefab";
        const string scenePath = "Assets/Golden/Scenes/Golden.unity";
        const string assetPath = "Assets/Golden/Data/Golden.asset";
        const string animationPath = "Assets/Golden/Animations/Golden.anim";
        const string controllerPath = "Assets/Golden/Animations/Golden.controller";

        return new GoldenFixtureDefinition[]
        {
            Completed(
                "reviewed_material",
                materialPath,
                MaterialGuid,
                "material",
                $$"""
                %YAML 1.1
                %TAG !u! tag:unity3d.com,2011:
                --- !u!21 &2100000
                Material:
                  m_Name: Golden Material
                  m_Shader: {fileID: 4800000, guid: {{ShaderGuid}}, type: 3}
                  m_SavedProperties:
                    m_TexEnvs:
                    - _MainTex:
                        m_Texture: {fileID: 2800000, guid: {{TextureGuid}}, type: 3}
                """,
                new[]
                {
                    Fact(
                        MaterialGuid,
                        ShaderGuid,
                        ReferenceRelation.MaterialShader,
                        21,
                        2_100_000,
                        "Material.m_Shader",
                        6,
                        37,
                        4_800_000,
                        3),
                    Fact(
                        MaterialGuid,
                        TextureGuid,
                        ReferenceRelation.SerializedReference,
                        21,
                        2_100_000,
                        "Material.m_SavedProperties.m_TexEnvs[0]._MainTex.m_Texture",
                        10,
                        44,
                        2_800_000,
                        3)
                },
                reviewedExtensionFixture: true),
            Completed(
                "reviewed_prefab",
                prefabPath,
                PrefabGuid,
                "prefab",
                $$"""
                %YAML 1.1
                %TAG !u! tag:unity3d.com,2011:
                --- !u!1 &1000
                GameObject:
                  m_Name: Golden Prefab
                --- !u!114 &11400000
                MonoBehaviour:
                  m_Script: {fileID: 11500000, guid: {{ScriptGuid}}, type: 3}
                  m_Material: {fileID: 2100000, guid: {{MaterialGuid}}, type: 2}
                  m_Texture:
                    fileID: 2800000
                    guid: {{TextureGuid}}
                    type: 3
                """,
                new[]
                {
                    Fact(
                        PrefabGuid,
                        ScriptGuid,
                        ReferenceRelation.ComponentScript,
                        114,
                        11_400_000,
                        "MonoBehaviour.m_Script",
                        8,
                        38,
                        11_500_000,
                        3,
                        documentIndex: 1),
                    Fact(
                        PrefabGuid,
                        MaterialGuid,
                        ReferenceRelation.SerializedReference,
                        114,
                        11_400_000,
                        "MonoBehaviour.m_Material",
                        9,
                        39,
                        2_100_000,
                        2,
                        documentIndex: 1),
                    Fact(
                        PrefabGuid,
                        TextureGuid,
                        ReferenceRelation.SerializedReference,
                        114,
                        11_400_000,
                        "MonoBehaviour.m_Texture",
                        12,
                        11,
                        2_800_000,
                        3,
                        documentIndex: 1)
                },
                reviewedExtensionFixture: true),
            Completed(
                "reviewed_scene",
                scenePath,
                SceneGuid,
                "scene",
                $$"""
                %YAML 1.1
                %TAG !u! tag:unity3d.com,2011:
                --- !u!1001 &100100000
                PrefabInstance:
                  m_SourcePrefab: {fileID: 100100000, guid: {{PrefabGuid}}, type: 3}
                """,
                new[]
                {
                    Fact(
                        SceneGuid,
                        PrefabGuid,
                        ReferenceRelation.PrefabSource,
                        1001,
                        100_100_000,
                        "PrefabInstance.m_SourcePrefab",
                        5,
                        45,
                        100_100_000,
                        3)
                },
                reviewedExtensionFixture: true),
            Completed(
                "reviewed_scriptable_object",
                assetPath,
                ScriptableObjectGuid,
                "scriptable_object",
                $$"""
                %YAML 1.1
                %TAG !u! tag:unity3d.com,2011:
                --- !u!114 &11400000
                MonoBehaviour:
                  m_Audio:
                    fileID: 8300000
                    guid: {{AuxiliaryOpaqueGuid}}
                    type: 3
                """,
                new[]
                {
                    Fact(
                        ScriptableObjectGuid,
                        AuxiliaryOpaqueGuid,
                        ReferenceRelation.SerializedReference,
                        114,
                        11_400_000,
                        "MonoBehaviour.m_Audio",
                        7,
                        11,
                        8_300_000,
                        3)
                },
                reviewedExtensionFixture: true),
            Completed(
                "reviewed_animation",
                animationPath,
                AnimationGuid,
                "animation_clip",
                $$"""
                %YAML 1.1
                %TAG !u! tag:unity3d.com,2011:
                --- !u!74 &7400000
                AnimationClip:
                  m_Events:
                  - time: 0
                    objectReferenceParameter: {fileID: 8300000, guid: {{AuxiliaryOpaqueGuid}}, type: 3}
                """,
                new[]
                {
                    Fact(
                        AnimationGuid,
                        AuxiliaryOpaqueGuid,
                        ReferenceRelation.SerializedReference,
                        74,
                        7_400_000,
                        "AnimationClip.m_Events[0].objectReferenceParameter",
                        7,
                        55,
                        8_300_000,
                        3)
                },
                reviewedExtensionFixture: true),
            Completed(
                "reviewed_controller",
                controllerPath,
                ControllerGuid,
                "animator_controller",
                $$"""
                %YAML 1.1
                %TAG !u! tag:unity3d.com,2011:
                --- !u!91 &9100000
                AnimatorController:
                  m_AnimationClips:
                  - {fileID: 7400000, guid: {{AnimationGuid}}, type: 2}
                """,
                new[]
                {
                    Fact(
                        ControllerGuid,
                        AnimationGuid,
                        ReferenceRelation.SerializedReference,
                        91,
                        9_100_000,
                        "AnimatorController.m_AnimationClips[0]",
                        6,
                        29,
                        7_400_000,
                        2)
                },
                reviewedExtensionFixture: true),
            Completed(
                "pseudo_guid_zero_false_positive",
                "Assets/Golden/Negative/PseudoGuid.asset",
                "10000000000000000000000000000011",
                "negative_pseudo_guid",
                $$"""
                %YAML 1.1
                %TAG !u! tag:unity3d.com,2011:
                --- !u!114 &1
                MonoBehaviour:
                  quoted: "guid: {{TextureGuid}}"
                  block: |
                    guid: {{TextureGuid}}
                  unrelated: {guid: {{TextureGuid}}, label: not-a-pptr}
                  renamed: {guid_text: {{TextureGuid}}, fileID: 7}
                  # guid: {{TextureGuid}}
                """,
                Array.Empty<GoldenExpectedFact>()),
            Failed(
                "duplicate_key_rejected",
                "Assets/Golden/Negative/Duplicate.asset",
                "10000000000000000000000000000012",
                "duplicate_key",
                "duplicate_key",
                "Root:\n  value: 1\n  value: 2\n"),
            Failed(
                "alias_rejected",
                "Assets/Golden/Negative/Alias.asset",
                "10000000000000000000000000000013",
                "forbidden_alias",
                "alias_not_supported",
                "Root:\n  value: *shared\n"),
            Failed(
                "merge_key_rejected",
                "Assets/Golden/Negative/Merge.asset",
                "10000000000000000000000000000014",
                "forbidden_merge",
                "merge_key_not_supported",
                "Root:\n  <<: {value: 1}\n"),
            Failed(
                "malformed_yaml_rejected",
                "Assets/Golden/Negative/Malformed.asset",
                "10000000000000000000000000000015",
                "malformed_yaml",
                "yaml_syntax_error",
                "Root:\n  broken: [one, two\n"),
            Failed(
                "failed_after_batch_rolls_back",
                "Assets/Golden/Negative/FailedAfterBatch.asset",
                "10000000000000000000000000000016",
                "rollback_failure",
                "invalid_guid",
                $$"""
                Root:
                  refs:
                  - {fileID: 2800000, guid: {{TextureGuid}}, type: 3}
                  - {fileID: 2100000, guid: {{MaterialGuid}}, type: 2}
                  - {fileID: 1, guid: not-a-guid, type: 3}
                """,
                expectedProvisionalFactCount: 1),
            Failed(
                "cancelled_after_batch_rolls_back",
                "Assets/Golden/Negative/CancelledAfterBatch.asset",
                "10000000000000000000000000000017",
                "rollback_cancellation",
                "cancelled",
                $$"""
                Root:
                  refs:
                  - {fileID: 2800000, guid: {{TextureGuid}}, type: 3}
                  - {fileID: 2100000, guid: {{MaterialGuid}}, type: 2}
                  - {fileID: 8300000, guid: {{AuxiliaryOpaqueGuid}}, type: 3}
                """,
                expectedProvisionalFactCount: 1,
                cancelAfterFirstBatch: true)
        };
    }

    private static GoldenFixtureDefinition Completed(
        string name,
        string sourcePath,
        string sourceGuid,
        string resourceClass,
        string content,
        IReadOnlyList<GoldenExpectedFact> expectedFacts,
        bool reviewedExtensionFixture = false)
    {
        return new GoldenFixtureDefinition(
            name,
            sourcePath,
            sourceGuid,
            resourceClass,
            EnsureUnityEnvelope(content),
            GoldenTerminalOutcome.Completed,
            null,
            expectedFacts,
            Array.Empty<string>(),
            0,
            false,
            reviewedExtensionFixture);
    }

    private static GoldenFixtureDefinition Failed(
        string name,
        string sourcePath,
        string sourceGuid,
        string resourceClass,
        string expectedFailureCode,
        string content,
        int expectedProvisionalFactCount = 0,
        bool cancelAfterFirstBatch = false)
    {
        return new GoldenFixtureDefinition(
            name,
            sourcePath,
            sourceGuid,
            resourceClass,
            EnsureUnityEnvelope(content),
            cancelAfterFirstBatch
                ? GoldenTerminalOutcome.Cancelled
                : GoldenTerminalOutcome.Failed,
            expectedFailureCode,
            Array.Empty<GoldenExpectedFact>(),
            Array.Empty<string>(),
            expectedProvisionalFactCount,
            cancelAfterFirstBatch,
            false);
    }

    private static GoldenExpectedFact Fact(
        string sourceGuid,
        string targetGuid,
        ReferenceRelation relation,
        long classId,
        long anchor,
        string fieldPath,
        long line,
        long column,
        long? fileId,
        int? serializedType,
        int documentIndex = 0)
    {
        return new GoldenExpectedFact(
            sourceGuid,
            targetGuid,
            relation,
            ReferenceTargetState.Unresolved,
            new SourceDocumentIdentity(documentIndex, classId, anchor, false),
            fieldPath,
            line,
            column,
            fileId,
            serializedType);
    }

    private static string EnsureUnityEnvelope(string content)
    {
        if (content.StartsWith("%YAML 1.1", StringComparison.Ordinal))
        {
            return content;
        }

        return "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &1\n" + content;
    }

    private static void RequireUnique(IEnumerable<string> values, string description)
    {
        var duplicate = values
            .GroupBy(value => value, StringComparer.Ordinal)
            .FirstOrDefault(value => value.Count() != 1);
        if (duplicate != null)
        {
            throw new InvalidOperationException(
                $"Golden corpus contains duplicate {description}: {duplicate.Key}");
        }
    }
}
