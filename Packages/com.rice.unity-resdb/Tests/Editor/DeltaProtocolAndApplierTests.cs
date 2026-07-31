using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class DeltaProtocolAndApplierTests
    {
        private const string Generation = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
        private const string SnapshotManifestSha256 =
            "e70ac528a267c197016333319649869e5217facf0b44bc508f135af0185cbe0b";
        private const string OperationsSha256 =
            "069ae6985d08b543174a1d85e64a2f43acaea88506c360b1c3330f97053e7e5d";
        private const string DeltaManifestSha256 =
            "eb70436605aaaa3712951888da2da84a97f5893c4e4b093c23faefd7664ef05f";

        private const string DeltaOperationsJsonl =
            "{\"guid\":\"11111111111111111111111111111111\",\"previous_path\":\"Assets/ResDBFixtures/Textures/Example.png\",\"reason\":\"guid_replaced\",\"record_type\":\"delete_asset\"}\n" +
            "{\"guid\":\"22222222222222222222222222222222\",\"previous_path\":\"Assets/ResDBFixtures/Materials/Example.mat\",\"reason\":\"deleted\",\"record_type\":\"delete_asset\"}\n" +
            "{\"asset\":{\"extension\":\".prefab\",\"guid\":\"33333333333333333333333333333333\",\"importer_type\":\"UnityEditor.CoreModule:UnityEditor.PrefabImporter\",\"labels\":[\"fixture\",\"prefab\"],\"main_type\":\"UnityEngine.CoreModule:UnityEngine.GameObject\",\"name\":\"Example\",\"normalized_path\":\"assets/resdbfixtures/prefabs/movedexample.prefab\",\"path\":\"Assets/ResDBFixtures/Prefabs/MovedExample.prefab\",\"record_type\":\"asset\",\"state\":\"present\"},\"direct_dependency_guids\":[],\"previous_path\":\"Assets/ResDBFixtures/Prefabs/Example.prefab\",\"record_type\":\"put_asset\"}\n" +
            "{\"asset\":{\"extension\":\".png\",\"guid\":\"55555555555555555555555555555555\",\"importer_type\":\"UnityEditor.CoreModule:UnityEditor.TextureImporter\",\"labels\":[\"fixture\",\"texture\"],\"main_type\":\"UnityEngine.CoreModule:UnityEngine.Texture2D\",\"name\":\"Example\",\"normalized_path\":\"assets/resdbfixtures/textures/example.png\",\"path\":\"Assets/ResDBFixtures/Textures/Example.png\",\"record_type\":\"asset\",\"state\":\"present\"},\"direct_dependency_guids\":[],\"previous_path\":null,\"record_type\":\"put_asset\"}\n";

        private const string DeltaManifestJson =
            "{\"coverage\":{\"additional_excluded_extensions\":[],\"asset_identity\":\"main_asset_guid\",\"dependency_extraction\":\"asset_database_get_dependencies_recursive_false\",\"dependency_scope\":\"direct\",\"dependency_targets\":\"in_scope_targets_only\",\"dynamic_references\":\"excluded\",\"excluded_main_types\":[],\"excludes\":[],\"included_main_types\":[],\"included_text_extensions\":[],\"policy\":\"unity_non_code_v1\",\"roots\":[\"Assets\"],\"settings_schema_version\":1,\"sub_assets\":\"excluded\"},\"created_utc\":\"2026-07-21T00:00:02Z\",\"delta_kind\":\"declarative_final_state\",\"from_sequence\":0,\"generation\":\"aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa\",\"instance_id\":\"77609e4220cd6f3be50af2fbff5a49ecbb2866da495901cdf2ed3260d8ad36a5\",\"manifest_type\":\"delta\",\"operations\":{\"byte_count\":1324,\"file\":\"operations.jsonl\",\"record_count\":4,\"sha256\":\"069ae6985d08b543174a1d85e64a2f43acaea88506c360b1c3330f97053e7e5d\"},\"previous_manifest_sha256\":\"e70ac528a267c197016333319649869e5217facf0b44bc508f135af0185cbe0b\",\"producer_version\":\"0.1.0\",\"project_id\":\"34f0f6af-c35a-4cc9-ab6d-58b8f7a3fc7c\",\"protocol_schema_version\":1,\"settings_hash\":\"4cc307e00ae188b5729539e42a8a9d72b450aef8ba8c6fc664b5e77bd35ca1ae\",\"to_sequence\":1}\n";

        private UnityResDBCoverage coverage;
        private UnityResDBSettings settings;

        [SetUp]
        public void SetUp()
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            settings = UnityResDBSettings.Load(projectRoot);
            coverage = UnityResDBCoverage.FromSettings(settings);
        }

        [Test]
        public void ContractDeltaFixtureParsesAndRoundTripsExactCanonicalBytes()
        {
            var operationsBytes = Encoding.UTF8.GetBytes(DeltaOperationsJsonl);
            var manifestBytes = Encoding.UTF8.GetBytes(DeltaManifestJson);

            Assert.That(operationsBytes.LongLength, Is.EqualTo(1324));
            Assert.That(UnityResDBJson.Sha256Hex(operationsBytes), Is.EqualTo(OperationsSha256));
            Assert.That(manifestBytes.LongLength, Is.EqualTo(1162));
            Assert.That(UnityResDBJson.Sha256Hex(manifestBytes), Is.EqualTo(DeltaManifestSha256));

            var manifest = UnityResDBDeltaManifest.ParseCanonical(manifestBytes);
            var delta = UnityResDBDelta.ParseCanonical(operationsBytes, manifest.Coverage);

            Assert.That(manifest.FromSequence, Is.Zero);
            Assert.That(manifest.ToSequence, Is.EqualTo(1));
            Assert.That(manifest.Operations.RecordCount, Is.EqualTo(4));
            Assert.That(manifest.Operations.ByteCount, Is.EqualTo(1324));
            Assert.That(manifest.Operations.Sha256, Is.EqualTo(OperationsSha256));
            Assert.That(delta.Operations.Count, Is.EqualTo(4));
            Assert.That(delta.Operations[0], Is.TypeOf<UnityResDBDeleteAssetOperation>());
            Assert.That(delta.Operations[2], Is.TypeOf<UnityResDBPutAssetOperation>());
            CollectionAssert.AreEqual(operationsBytes, delta.ToCanonicalBytes());
            CollectionAssert.AreEqual(manifestBytes, manifest.ToCanonicalBytes());
        }

        [Test]
        public void EmptyDeltaUsesAZeroByteCanonicalPayload()
        {
            var delta = new UnityResDBDelta(Array.Empty<IUnityResDBDeltaOperation>());

            var bytes = delta.ToCanonicalBytes();
            var parsed = UnityResDBDelta.ParseCanonical(bytes, coverage);
            var descriptor = UnityResDBPayloadDescriptor.FromBytes(
                UnityResDBPayloadDescriptor.OperationsFileName,
                0,
                bytes);

            Assert.That(bytes, Is.Empty);
            Assert.That(parsed.Operations, Is.Empty);
            Assert.That(descriptor.RecordCount, Is.Zero);
            Assert.That(descriptor.ByteCount, Is.Zero);
            Assert.That(
                descriptor.Sha256,
                Is.EqualTo("e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855"));
        }

        [Test]
        public void DeltaManifestRequiresOneConsecutiveSequenceStep()
        {
            var baseActive = new UnityResDBProducerActive(
                Generation,
                settings.SettingsHash,
                SnapshotManifestSha256,
                7,
                new string('b', 64));
            var descriptor = UnityResDBPayloadDescriptor.FromBytes(
                UnityResDBPayloadDescriptor.OperationsFileName,
                0,
                Array.Empty<byte>());
            var manifest = UnityResDBDeltaManifest.Create(
                settings,
                baseActive,
                new DateTime(2026, 7, 21, 0, 0, 2, DateTimeKind.Utc),
                descriptor);

            Assert.That(manifest.FromSequence, Is.EqualTo(7));
            Assert.That(manifest.ToSequence, Is.EqualTo(8));
            manifest.ValidateFor(settings, baseActive);

            var invalid = manifest.ToJsonObject();
            invalid["to_sequence"] = 9L;
            var invalidBytes = UnityResDBJson.Serialize(invalid, appendLf: true);
            Assert.Throws<InvalidDataException>(() =>
                UnityResDBDeltaManifest.ParseCanonical(invalidBytes));

            var wrongBase = new UnityResDBProducerActive(
                Generation,
                settings.SettingsHash,
                SnapshotManifestSha256,
                6,
                new string('b', 64));
            Assert.Throws<InvalidDataException>(() => manifest.ValidateFor(settings, wrongBase));
        }

        [Test]
        public void DeltaApplierAllowsTwoExistingGuidsToExchangePaths()
        {
            const string firstGuid = "11111111111111111111111111111111";
            const string secondGuid = "22222222222222222222222222222222";
            var firstPath = "Assets/Swap/First.asset";
            var secondPath = "Assets/Swap/Second.asset";
            var baseAssets = new[]
            {
                CreateAsset(firstGuid, firstPath),
                CreateAsset(secondGuid, secondPath)
            };
            var delta = new UnityResDBDelta(new IUnityResDBDeltaOperation[]
            {
                new UnityResDBPutAssetOperation(
                    firstPath,
                    CreateAsset(firstGuid, secondPath),
                    Array.Empty<string>()),
                new UnityResDBPutAssetOperation(
                    secondPath,
                    CreateAsset(secondGuid, firstPath),
                    Array.Empty<string>())
            });

            var result = UnityResDBGraphDeltaApplier.Apply(
                baseAssets,
                Array.Empty<UnityResDBDependencyEdge>(),
                delta,
                coverage);

            Assert.That(result.Assets.Single(asset => asset.Guid == firstGuid).Path, Is.EqualTo(secondPath));
            Assert.That(result.Assets.Single(asset => asset.Guid == secondGuid).Path, Is.EqualTo(firstPath));
            Assert.That(result.DependencyEdges, Is.Empty);
        }

        [Test]
        public void PutAssetCompletelyReplacesItsOutgoingDependencies()
        {
            const string sourceGuid = "11111111111111111111111111111111";
            const string oldTargetGuid = "22222222222222222222222222222222";
            const string newTargetGuid = "33333333333333333333333333333333";
            var source = CreateAsset(sourceGuid, "Assets/Dependencies/Source.asset");
            var oldTarget = CreateAsset(oldTargetGuid, "Assets/Dependencies/Old.asset");
            var newTarget = CreateAsset(newTargetGuid, "Assets/Dependencies/New.asset");
            var delta = new UnityResDBDelta(new IUnityResDBDeltaOperation[]
            {
                new UnityResDBPutAssetOperation(
                    source.Path,
                    source,
                    new[] { newTargetGuid })
            });

            var result = UnityResDBGraphDeltaApplier.Apply(
                new[] { source, oldTarget, newTarget },
                new[]
                {
                    new UnityResDBDependencyEdge(sourceGuid, oldTargetGuid),
                    new UnityResDBDependencyEdge(newTargetGuid, oldTargetGuid)
                },
                delta,
                coverage);

            CollectionAssert.AreEqual(
                new[]
                {
                    sourceGuid + ">" + newTargetGuid,
                    newTargetGuid + ">" + oldTargetGuid
                },
                result.DependencyEdges.Select(edge => edge.SourceGuid + ">" + edge.TargetGuid));
        }

        [Test]
        public void GuidReplacementRemovesIncomingEdgesWithoutTransferringThem()
        {
            const string oldGuid = "11111111111111111111111111111111";
            const string sourceGuid = "22222222222222222222222222222222";
            const string replacementGuid = "55555555555555555555555555555555";
            var replacedPath = "Assets/Replacement/Target.asset";
            var oldAsset = CreateAsset(oldGuid, replacedPath);
            var source = CreateAsset(sourceGuid, "Assets/Replacement/Source.asset");
            var delta = new UnityResDBDelta(new IUnityResDBDeltaOperation[]
            {
                new UnityResDBDeleteAssetOperation(
                    oldGuid,
                    replacedPath,
                    UnityResDBDeleteReasons.GuidReplaced),
                new UnityResDBPutAssetOperation(
                    null,
                    CreateAsset(replacementGuid, replacedPath),
                    Array.Empty<string>())
            });

            var result = UnityResDBGraphDeltaApplier.Apply(
                new[] { oldAsset, source },
                new[] { new UnityResDBDependencyEdge(sourceGuid, oldGuid) },
                delta,
                coverage);

            CollectionAssert.AreEqual(
                new[] { sourceGuid, replacementGuid },
                result.Assets.Select(asset => asset.Guid));
            Assert.That(result.DependencyEdges, Is.Empty);
        }

        [Test]
        public void PutAssetRejectsDependencyMissingFromTheFinalGraph()
        {
            const string sourceGuid = "11111111111111111111111111111111";
            const string missingGuid = "ffffffffffffffffffffffffffffffff";
            var source = CreateAsset(sourceGuid, "Assets/Dangling/Source.asset");
            var delta = new UnityResDBDelta(new IUnityResDBDeltaOperation[]
            {
                new UnityResDBPutAssetOperation(
                    source.Path,
                    source,
                    new[] { missingGuid })
            });

            Assert.Throws<InvalidDataException>(() => UnityResDBGraphDeltaApplier.Apply(
                new[] { source },
                Array.Empty<UnityResDBDependencyEdge>(),
                delta,
                coverage));
        }

        [Test]
        public void DeltaOperationsRejectMismatchedBasePreconditions()
        {
            const string guid = "11111111111111111111111111111111";
            var asset = CreateAsset(guid, "Assets/Preconditions/Asset.asset");

            AssertPreconditionRejected(new UnityResDBPutAssetOperation(
                "Assets/Preconditions/Wrong.asset",
                asset,
                Array.Empty<string>()), asset);
            AssertPreconditionRejected(new UnityResDBPutAssetOperation(
                null,
                asset,
                Array.Empty<string>()), asset);
            AssertPreconditionRejected(new UnityResDBDeleteAssetOperation(
                guid,
                "Assets/Preconditions/Wrong.asset",
                UnityResDBDeleteReasons.Deleted), asset);
        }

        private void AssertPreconditionRejected(
            IUnityResDBDeltaOperation operation,
            UnityResDBAssetRecord baseAsset)
        {
            var delta = new UnityResDBDelta(new[] { operation });
            Assert.Throws<InvalidDataException>(() => UnityResDBGraphDeltaApplier.Apply(
                new[] { baseAsset },
                Array.Empty<UnityResDBDependencyEdge>(),
                delta,
                coverage));
        }

        private static UnityResDBAssetRecord CreateAsset(string guid, string path)
        {
            return new UnityResDBAssetRecord(
                guid,
                path,
                path.ToLowerInvariant(),
                Path.GetFileNameWithoutExtension(path),
                Path.GetExtension(path).ToLowerInvariant(),
                "UnityEngine.CoreModule:UnityEngine.Material",
                "UnityEditor.CoreModule:UnityEditor.AssetImporter",
                Array.Empty<string>());
        }
    }
}
