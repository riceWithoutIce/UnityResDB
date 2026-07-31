using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class SettingsCoverageVersionTests
    {
        private const string ProjectId = "34f0f6af-c35a-4cc9-ab6d-58b8f7a3fc7c";
        private const string LegacySettingsHash =
            "4cc307e00ae188b5729539e42a8a9d72b450aef8ba8c6fc664b5e77bd35ca1ae";
        private const string LegacyCoverageJson =
            "{\"additional_excluded_extensions\":[],\"asset_identity\":\"main_asset_guid\"," +
            "\"dependency_extraction\":\"asset_database_get_dependencies_recursive_false\"," +
            "\"dependency_scope\":\"direct\",\"dependency_targets\":\"in_scope_targets_only\"," +
            "\"dynamic_references\":\"excluded\",\"excluded_main_types\":[],\"excludes\":[]," +
            "\"included_main_types\":[],\"included_text_extensions\":[]," +
            "\"policy\":\"unity_non_code_v1\",\"roots\":[\"Assets\"]," +
            "\"settings_schema_version\":1,\"sub_assets\":\"excluded\"}";

        private string projectRoot;

        [SetUp]
        public void SetUp()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        }

        [Test]
        public void LegacySettingsAndCoverageRemainByteAndHashCompatible()
        {
            var settings = ParseSettings(CreateSettingsObject(
                UnityResDBSettings.LegacySettingsSchemaVersion,
                UnityResDBSettings.LegacyPolicy,
                Array.Empty<string>()));
            var coverage = UnityResDBCoverage.FromSettings(settings);

            Assert.That(settings.SettingsSchemaVersion, Is.EqualTo(1));
            Assert.That(settings.ProtocolSchemaVersion, Is.EqualTo(1));
            Assert.That(settings.ReferenceTargetMainTypes, Is.Empty);
            Assert.That(settings.SettingsHash, Is.EqualTo(LegacySettingsHash));
            Assert.That(coverage.SettingsSchemaVersion, Is.EqualTo(1));
            Assert.That(coverage.ProtocolSchemaVersion, Is.EqualTo(1));
            Assert.That(coverage.ReferenceTargetMainTypes, Is.Empty);
            Assert.That(coverage.ComputeSettingsHash(), Is.EqualTo(LegacySettingsHash));
            Assert.That(
                Encoding.UTF8.GetString(UnityResDBJson.Serialize(coverage.ToJsonObject())),
                Is.EqualTo(LegacyCoverageJson));
            Assert.That(
                UnityResDBJson.Serialize(coverage.ToJsonObject()),
                Is.EqualTo(UnityResDBJson.Serialize(settings.CreateCoverageObject())));
        }

        [Test]
        public void ReferenceTargetCoverageClassifiesOnlyExactTargetTuples()
        {
            var monoScriptType = UnityResDBSettings.GetTypeId(typeof(MonoScript));
            var shaderType = UnityResDBSettings.GetTypeId(typeof(Shader));
            var monoImporterType = UnityResDBSettings.GetTypeId(typeof(MonoImporter));
            var shaderImporterType = UnityResDBSettings.GetTypeId(typeof(ShaderImporter));
            var settings = ParseSettings(CreateSettingsObject(
                UnityResDBSettings.ReferenceTargetSettingsSchemaVersion,
                UnityResDBSettings.ReferenceTargetPolicy,
                new[] { shaderType, monoScriptType },
                excludes: new[] { "Assets/Excluded" }));
            var coverage = UnityResDBCoverage.Parse(
                UnityResDBCoverage.FromSettings(settings).ToJsonObject());

            Assert.That(settings.ProtocolSchemaVersion, Is.EqualTo(2));
            Assert.That(coverage.ProtocolSchemaVersion, Is.EqualTo(2));
            Assert.That(coverage.Policy, Is.EqualTo(UnityResDBSettings.ReferenceTargetPolicy));
            CollectionAssert.AreEqual(
                new[] { monoScriptType, shaderType },
                coverage.ReferenceTargetMainTypes);
            Assert.That(coverage.ComputeSettingsHash(), Is.EqualTo(settings.SettingsHash));
            Assert.That(coverage.Matches(settings), Is.True);

            AssertReferenceTarget(
                settings,
                coverage,
                "Assets/Scripts/Example.cs",
                monoScriptType,
                monoImporterType);
            AssertReferenceTarget(
                settings,
                coverage,
                "Assets/Shaders/Example.shader",
                shaderType,
                shaderImporterType);

            AssertRejectedTargetTuple(
                settings,
                coverage,
                "Assets/Scripts/Example.txt",
                monoScriptType,
                monoImporterType);
            AssertRejectedTargetTuple(
                settings,
                coverage,
                "Assets/Scripts/Example.cs",
                monoScriptType,
                shaderImporterType);
            AssertRejectedTargetTuple(
                settings,
                coverage,
                "Assets/Shaders/Example.shader",
                shaderType,
                monoImporterType);
            AssertRejectedTargetTuple(
                settings,
                coverage,
                "Assets/Excluded/Example.cs",
                monoScriptType,
                monoImporterType);

            var materialType = UnityResDBSettings.GetTypeId(typeof(Material));
            var assetImporterType = UnityResDBSettings.GetTypeId(typeof(AssetImporter));
            Assert.That(
                settings.TryClassifyNode(
                    "Assets/Materials/Example.mat",
                    materialType,
                    assetImporterType,
                    out var resourceRole),
                Is.True);
            Assert.That(resourceRole, Is.EqualTo(UnityResDBAssetNodeRole.Resource));
        }

        [Test]
        public void ReferenceTargetCoverageFreezesBoundedMetadataAndNoOutgoingDependencies()
        {
            var settings = CreateReferenceTargetSettings();
            var json = UnityResDBCoverage.FromSettings(settings).ToJsonObject();

            Assert.That(json["asset_name"], Is.EqualTo("path_derived"));
            Assert.That(json["asset_labels"], Is.EqualTo("excluded"));
            Assert.That(json["dependency_targets"], Is.EqualTo("in_scope_resources_plus_reference_targets"));
            Assert.That(json["reference_target_metadata"], Is.EqualTo("identity_only"));
            Assert.That(json["reference_target_outgoing_dependencies"], Is.EqualTo("excluded"));

            AssertCoverageMutationRejected(settings, "asset_name", "loaded_main_asset");
            AssertCoverageMutationRejected(settings, "asset_labels", "included");
            AssertCoverageMutationRejected(
                settings,
                "reference_target_outgoing_dependencies",
                "included");
        }

        [Test]
        public void VersionTwoMayDisableAllReferenceTargets()
        {
            var settings = ParseSettings(CreateSettingsObject(
                UnityResDBSettings.ReferenceTargetSettingsSchemaVersion,
                UnityResDBSettings.ReferenceTargetPolicy,
                Array.Empty<string>()));
            var monoScriptType = UnityResDBSettings.GetTypeId(typeof(MonoScript));
            var monoImporterType = UnityResDBSettings.GetTypeId(typeof(MonoImporter));

            Assert.That(settings.ReferenceTargetMainTypes, Is.Empty);
            Assert.That(
                settings.TryClassifyNode(
                    "Assets/Scripts/Example.cs",
                    monoScriptType,
                    monoImporterType,
                    out _),
                Is.False);
        }

        [Test]
        public void SnapshotProtocolVersionMustMatchCoverageVersion()
        {
            var settings = CreateReferenceTargetSettings();
            var manifest = UnityResDBSnapshotManifest.Create(
                settings,
                "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
                new DateTime(2026, 7, 23, 0, 0, 0, DateTimeKind.Utc),
                UnityResDBPayloadDescriptor.FromBytes(
                    UnityResDBPayloadDescriptor.AssetsFileName,
                    0,
                    Array.Empty<byte>()),
                UnityResDBPayloadDescriptor.FromBytes(
                    UnityResDBPayloadDescriptor.EdgesFileName,
                    0,
                    Array.Empty<byte>()));

            Assert.That(manifest.ProtocolSchemaVersion, Is.EqualTo(2));
            Assert.That(
                UnityResDBSnapshotManifest.ParseCanonical(manifest.ToCanonicalBytes())
                    .ProtocolSchemaVersion,
                Is.EqualTo(2));

            var mismatched = manifest.ToJsonObject();
            mismatched["protocol_schema_version"] = 1;
            Assert.Throws<InvalidDataException>(() => UnityResDBSnapshotManifest.Parse(mismatched));
        }

        [Test]
        public void ProducerStateCarriesAndParsesTheSelectedProtocolVersion()
        {
            var legacySettings = ParseSettings(CreateSettingsObject(
                UnityResDBSettings.LegacySettingsSchemaVersion,
                UnityResDBSettings.LegacyPolicy,
                Array.Empty<string>()));
            var referenceTargetSettings = CreateReferenceTargetSettings();

            var legacyState = UnityResDBProducerState.CreateInitial(legacySettings);
            var referenceTargetState = UnityResDBProducerState.CreateInitial(referenceTargetSettings);
            Assert.That(legacyState.ProtocolSchemaVersion, Is.EqualTo(1));
            Assert.That(referenceTargetState.ProtocolSchemaVersion, Is.EqualTo(2));
            Assert.That(
                UnityResDBProducerState.ParseCanonical(legacyState.ToCanonicalBytes())
                    .ProtocolSchemaVersion,
                Is.EqualTo(1));
            Assert.That(
                UnityResDBProducerState.ParseCanonical(referenceTargetState.ToCanonicalBytes())
                    .ProtocolSchemaVersion,
                Is.EqualTo(2));

            var unsupported = referenceTargetState.ToJsonObject();
            unsupported["protocol_schema_version"] = 3;
            Assert.Throws<InvalidDataException>(() => UnityResDBProducerState.Parse(unsupported));
        }

        [Test]
        public void VersionTwoStateStoreTransitionUpgradesLegacyStateWithoutDowngrade()
        {
            var settings = CreateReferenceTargetSettings();
            var resDbRoot = Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "tests",
                "settings-coverage-version",
                Guid.NewGuid().ToString("N"));

            try
            {
                var store = new UnityResDBProducerStateStore(settings, resDbRoot);
                var initial = store.LoadOrCreate();
                var legacyState = new UnityResDBProducerState(
                    initial.ProducerVersion,
                    initial.ProjectId,
                    initial.InstanceId,
                    initial.SettingsHash,
                    initial.Phase,
                    initial.Dirty,
                    initial.PendingCount,
                    initial.Active,
                    initial.StagingGeneration,
                    initial.LastError);
                UnityResDBAtomicFile.Replace(
                    resDbRoot,
                    store.StatePath,
                    legacyState.ToCanonicalBytes());

                var loadedLegacyState = store.LoadOrCreate();
                var transitioned = store.WriteBulkDirtyFence(loadedLegacyState);
                var persisted = store.LoadOrCreate();

                Assert.That(loadedLegacyState.ProtocolSchemaVersion, Is.EqualTo(1));
                Assert.That(transitioned.ProtocolSchemaVersion, Is.EqualTo(2));
                Assert.That(persisted.ProtocolSchemaVersion, Is.EqualTo(2));
                Assert.That(persisted, Is.EqualTo(transitioned));
            }
            finally
            {
                if (Directory.Exists(resDbRoot))
                {
                    Directory.Delete(resDbRoot, recursive: true);
                }
            }
        }

        [TestCase(
            UnityResDBSettings.LegacySettingsSchemaVersion,
            UnityResDBSettings.ReferenceTargetPolicy)]
        [TestCase(
            UnityResDBSettings.ReferenceTargetSettingsSchemaVersion,
            UnityResDBSettings.LegacyPolicy)]
        public void SettingsRejectSchemaAndPolicyMismatch(int schemaVersion, string policy)
        {
            var targets = schemaVersion == UnityResDBSettings.ReferenceTargetSettingsSchemaVersion
                ? new[] { UnityResDBSettings.GetTypeId(typeof(MonoScript)) }
                : Array.Empty<string>();

            Assert.Throws<InvalidDataException>(() =>
                ParseSettings(CreateSettingsObject(schemaVersion, policy, targets)));
        }

        [Test]
        public void VersionTwoSettingsRequireReferenceTargetField()
        {
            var value = CreateSettingsObject(
                UnityResDBSettings.ReferenceTargetSettingsSchemaVersion,
                UnityResDBSettings.ReferenceTargetPolicy,
                new[] { UnityResDBSettings.GetTypeId(typeof(MonoScript)) });
            var coverage = (IDictionary<string, object>)value["coverage"];
            coverage.Remove("reference_target_main_types");

            Assert.Throws<InvalidDataException>(() => ParseSettings(value));
        }

        [Test]
        public void VersionTwoSettingsRejectDuplicateReferenceTargetTypes()
        {
            var monoScriptType = UnityResDBSettings.GetTypeId(typeof(MonoScript));
            var value = CreateSettingsObject(
                UnityResDBSettings.ReferenceTargetSettingsSchemaVersion,
                UnityResDBSettings.ReferenceTargetPolicy,
                new[] { monoScriptType, monoScriptType });

            Assert.Throws<InvalidDataException>(() => ParseSettings(value));
        }

        [TestCase(typeof(ComputeShader))]
        [TestCase(typeof(TextAsset))]
        public void VersionTwoSettingsRejectUnsupportedReferenceTargetTypes(Type type)
        {
            var value = CreateSettingsObject(
                UnityResDBSettings.ReferenceTargetSettingsSchemaVersion,
                UnityResDBSettings.ReferenceTargetPolicy,
                new[] { UnityResDBSettings.GetTypeId(type) });

            Assert.Throws<InvalidDataException>(() => ParseSettings(value));
        }

        [Test]
        public void VersionTwoSettingsRejectReferenceTargetExclusionOverlap()
        {
            var monoScriptType = UnityResDBSettings.GetTypeId(typeof(MonoScript));
            var value = CreateSettingsObject(
                UnityResDBSettings.ReferenceTargetSettingsSchemaVersion,
                UnityResDBSettings.ReferenceTargetPolicy,
                new[] { monoScriptType },
                new[] { monoScriptType });

            Assert.Throws<InvalidDataException>(() => ParseSettings(value));
        }

        private UnityResDBSettings CreateReferenceTargetSettings()
        {
            return ParseSettings(CreateSettingsObject(
                UnityResDBSettings.ReferenceTargetSettingsSchemaVersion,
                UnityResDBSettings.ReferenceTargetPolicy,
                new[]
                {
                    UnityResDBSettings.GetTypeId(typeof(MonoScript)),
                    UnityResDBSettings.GetTypeId(typeof(Shader))
                }));
        }

        private UnityResDBSettings ParseSettings(IDictionary<string, object> value)
        {
            return UnityResDBSettings.Parse(projectRoot, UnityResDBJson.Serialize(value));
        }

        private static IDictionary<string, object> CreateSettingsObject(
            int schemaVersion,
            string policy,
            string[] referenceTargetMainTypes,
            string[] excludedMainTypes = null,
            string[] excludes = null)
        {
            var coverageMembers = new List<KeyValuePair<string, object>>
            {
                UnityResDBJson.Member("policy", policy),
                UnityResDBJson.Member("roots", UnityResDBJson.Array(new[] { "Assets" })),
                UnityResDBJson.Member(
                    "excludes",
                    UnityResDBJson.Array(excludes ?? Array.Empty<string>())),
                UnityResDBJson.Member(
                    "included_main_types",
                    UnityResDBJson.Array(Array.Empty<string>())),
                UnityResDBJson.Member(
                    "excluded_main_types",
                    UnityResDBJson.Array(excludedMainTypes ?? Array.Empty<string>())),
                UnityResDBJson.Member(
                    "included_text_extensions",
                    UnityResDBJson.Array(Array.Empty<string>())),
                UnityResDBJson.Member(
                    "additional_excluded_extensions",
                    UnityResDBJson.Array(Array.Empty<string>()))
            };
            if (schemaVersion == UnityResDBSettings.ReferenceTargetSettingsSchemaVersion)
            {
                coverageMembers.Add(UnityResDBJson.Member(
                    "reference_target_main_types",
                    UnityResDBJson.Array(referenceTargetMainTypes)));
            }

            return UnityResDBJson.Object(
                UnityResDBJson.Member("settings_schema_version", schemaVersion),
                UnityResDBJson.Member("project_id", ProjectId),
                UnityResDBJson.Member("coverage", UnityResDBJson.Object(coverageMembers.ToArray())));
        }

        private static void AssertReferenceTarget(
            UnityResDBSettings settings,
            UnityResDBCoverage coverage,
            string path,
            string mainTypeId,
            string importerTypeId)
        {
            Assert.That(settings.Includes(path, mainTypeId, importerTypeId), Is.False);
            Assert.That(coverage.Includes(path, mainTypeId, importerTypeId), Is.False);
            Assert.That(settings.IsReferenceTarget(path, mainTypeId, importerTypeId), Is.True);
            Assert.That(coverage.IsReferenceTarget(path, mainTypeId, importerTypeId), Is.True);
            Assert.That(
                settings.TryClassifyNode(path, mainTypeId, importerTypeId, out var settingsRole),
                Is.True);
            Assert.That(settingsRole, Is.EqualTo(UnityResDBAssetNodeRole.ReferenceTarget));
            Assert.That(
                coverage.TryClassifyNode(path, mainTypeId, importerTypeId, out var coverageRole),
                Is.True);
            Assert.That(coverageRole, Is.EqualTo(UnityResDBAssetNodeRole.ReferenceTarget));
        }

        private static void AssertRejectedTargetTuple(
            UnityResDBSettings settings,
            UnityResDBCoverage coverage,
            string path,
            string mainTypeId,
            string importerTypeId)
        {
            Assert.That(settings.IsReferenceTarget(path, mainTypeId, importerTypeId), Is.False);
            Assert.That(coverage.IsReferenceTarget(path, mainTypeId, importerTypeId), Is.False);
            Assert.That(
                settings.TryClassifyNode(path, mainTypeId, importerTypeId, out _),
                Is.False);
            Assert.That(
                coverage.TryClassifyNode(path, mainTypeId, importerTypeId, out _),
                Is.False);
        }

        private static void AssertCoverageMutationRejected(
            UnityResDBSettings settings,
            string member,
            string value)
        {
            var json = UnityResDBCoverage.FromSettings(settings).ToJsonObject();
            json[member] = value;
            Assert.Throws<InvalidDataException>(() => UnityResDBCoverage.Parse(json));
        }
    }
}
