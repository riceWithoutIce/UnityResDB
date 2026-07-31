using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class IncrementalReconcileSessionTests
    {
        private const string Generation = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
        private const string ManifestSha256 =
            "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        private const string BatchSha256 =
            "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

        private const string GuidA = "11111111111111111111111111111111";
        private const string GuidB = "22222222222222222222222222222222";
        private const string GuidC = "33333333333333333333333333333333";
        private const string GuidD = "44444444444444444444444444444444";

        private string projectRoot;
        private UnityResDBSettings settings;
        private UnityResDBProducerActive active;
        private int nextBatchId;

        [SetUp]
        public void SetUp()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            settings = UnityResDBSettings.Load(projectRoot);
            active = UnityResDBProducerActive.ForSnapshot(
                Generation,
                settings.SettingsHash,
                ManifestSha256);
            nextBatchId = 1;
        }

        [Test]
        public void RepeatedImportWithUnchangedFinalFactProducesNoOperations()
        {
            const string path = "Assets/Incremental/A.asset";
            var baseAsset = CreateAsset(GuidA, path, "A");
            using (var database = new FakeAssetDatabase())
            {
                database.Add(GuidA, path, "A", path);
                var batches = new[]
                {
                    CreateBatch(imported: new[] { path }),
                    CreateBatch(imported: new[] { path })
                };

                var session = RunSession(database, new[] { baseAsset }, Array.Empty<UnityResDBDependencyEdge>(), batches);

                Assert.That(session.Delta.Operations, Is.Empty);
                Assert.That(session.Delta.ToCanonicalBytes(), Is.Empty);
                Assert.That(session.FinalGraph.Assets.Count, Is.EqualTo(1));
                Assert.That(session.FinalGraph.Assets[0].Path, Is.EqualTo(path));
            }
        }

        [Test]
        public void MoveChainCollapsesToOnePutFromBasePathToFinalPath()
        {
            const string pathA = "Assets/Incremental/A.asset";
            const string pathB = "Assets/Incremental/B.asset";
            const string pathC = "Assets/Incremental/C.asset";
            var baseAsset = CreateAsset(GuidA, pathA, "Moved");
            using (var database = new FakeAssetDatabase())
            {
                database.Add(GuidA, pathC, "Moved", pathC);
                var batches = new[]
                {
                    CreateBatch(moved: new[] { new UnityResDBChangeMove(pathA, pathB) }),
                    CreateBatch(moved: new[] { new UnityResDBChangeMove(pathB, pathC) })
                };

                var session = RunSession(database, new[] { baseAsset }, Array.Empty<UnityResDBDependencyEdge>(), batches);

                Assert.That(session.Delta.Operations.Count, Is.EqualTo(1));
                var put = session.Delta.Operations[0] as UnityResDBPutAssetOperation;
                Assert.That(put, Is.Not.Null);
                Assert.That(put.AffectedGuid, Is.EqualTo(GuidA));
                Assert.That(put.PreviousPath, Is.EqualTo(pathA));
                Assert.That(put.Asset.Path, Is.EqualTo(pathC));
                Assert.That(put.DirectDependencyGuids, Is.Empty);
            }
        }

        [Test]
        public void MissingExcludedAndReplacedAssetsUseDistinctDeleteReasons()
        {
            const string deletedPath = "Assets/Incremental/Deleted.asset";
            const string excludedOldPath = "Assets/Incremental/Excluded.asset";
            const string excludedNewPath = "Packages/com.example/Excluded.asset";
            const string replacedPath = "Assets/Incremental/Replaced.asset";
            var baseAssets = new[]
            {
                CreateAsset(GuidA, deletedPath, "Deleted"),
                CreateAsset(GuidB, excludedOldPath, "Excluded"),
                CreateAsset(GuidC, replacedPath, "Old")
            };

            using (var database = new FakeAssetDatabase())
            {
                database.Add(GuidB, excludedNewPath, "Excluded", excludedNewPath);
                database.Add(GuidD, replacedPath, "New", replacedPath);
                var batch = CreateBatch(
                    imported: new[] { replacedPath },
                    deleted: new[] { deletedPath, replacedPath },
                    moved: new[] { new UnityResDBChangeMove(excludedOldPath, excludedNewPath) });

                var session = RunSession(
                    database,
                    baseAssets,
                    Array.Empty<UnityResDBDependencyEdge>(),
                    new[] { batch });

                var deletes = session.Delta.Operations
                    .OfType<UnityResDBDeleteAssetOperation>()
                    .ToDictionary(operation => operation.Guid, StringComparer.Ordinal);
                Assert.That(deletes.Count, Is.EqualTo(3));
                Assert.That(deletes[GuidA].Reason, Is.EqualTo(UnityResDBDeleteReasons.Deleted));
                Assert.That(deletes[GuidB].Reason, Is.EqualTo(UnityResDBDeleteReasons.OutOfScope));
                Assert.That(deletes[GuidC].Reason, Is.EqualTo(UnityResDBDeleteReasons.GuidReplaced));

                var replacement = session.Delta.Operations
                    .OfType<UnityResDBPutAssetOperation>()
                    .Single(operation => operation.AffectedGuid == GuidD);
                Assert.That(replacement.PreviousPath, Is.Null);
                Assert.That(replacement.Asset.Path, Is.EqualTo(replacedPath));
            }
        }

        [Test]
        public void CreateThenDeleteWithNoBaseOrFinalAssetProducesEmptyDelta()
        {
            const string path = "Assets/Incremental/Transient.asset";
            using (var database = new FakeAssetDatabase())
            {
                var batches = new[]
                {
                    CreateBatch(imported: new[] { path }),
                    CreateBatch(deleted: new[] { path })
                };

                var session = RunSession(
                    database,
                    Array.Empty<UnityResDBAssetRecord>(),
                    Array.Empty<UnityResDBDependencyEdge>(),
                    batches);

                Assert.That(session.Delta.Operations, Is.Empty);
                Assert.That(session.Delta.ToCanonicalBytes(), Is.Empty);
                Assert.That(session.FinalGraph.Assets, Is.Empty);
                Assert.That(session.FinalGraph.DependencyEdges, Is.Empty);
            }
        }

        [Test]
        public void NewInScopeGuidScansExistingSourcesAndPutsNewlyVisibleIncomingEdge()
        {
            const string sourcePath = "Assets/Incremental/Source.asset";
            const string targetPath = "Assets/Incremental/NewTarget.asset";
            var source = CreateAsset(GuidA, sourcePath, "Source");
            using (var database = new FakeAssetDatabase())
            {
                database.Add(GuidA, sourcePath, "Source", sourcePath, targetPath);
                database.Add(GuidB, targetPath, "NewTarget", targetPath);

                var session = RunSession(
                    database,
                    new[] { source },
                    Array.Empty<UnityResDBDependencyEdge>(),
                    new[] { CreateBatch(imported: new[] { targetPath }) });

                CollectionAssert.Contains(database.DependencyReadPaths, sourcePath);
                var puts = session.Delta.Operations
                    .OfType<UnityResDBPutAssetOperation>()
                    .ToDictionary(operation => operation.AffectedGuid, StringComparer.Ordinal);
                Assert.That(puts.Count, Is.EqualTo(2));
                Assert.That(puts[GuidA].PreviousPath, Is.EqualTo(sourcePath));
                CollectionAssert.AreEqual(new[] { GuidB }, puts[GuidA].DirectDependencyGuids);
                Assert.That(puts[GuidB].PreviousPath, Is.Null);
                Assert.That(puts[GuidB].Asset.Path, Is.EqualTo(targetPath));

                Assert.That(session.FinalGraph.DependencyEdges.Count, Is.EqualTo(1));
                Assert.That(session.FinalGraph.DependencyEdges[0].SourceGuid, Is.EqualTo(GuidA));
                Assert.That(session.FinalGraph.DependencyEdges[0].TargetGuid, Is.EqualTo(GuidB));
            }
        }

        private UnityResDBIncrementalReconcileSession RunSession(
            IUnityResDBAssetDatabase database,
            IReadOnlyList<UnityResDBAssetRecord> assets,
            IReadOnlyList<UnityResDBDependencyEdge> edges,
            IReadOnlyList<UnityResDBCommittedChangeBatch> batches)
        {
            var published = CreatePublishedBase(assets, edges, batches.Count);
            var session = new UnityResDBIncrementalReconcileSession(
                settings,
                database,
                published,
                batches);
            var stepCount = 0;
            while (!session.IsComplete && !session.IsFailed && stepCount < 10000)
            {
                session.Step(TimeSpan.Zero, 1);
                stepCount++;
            }

            Assert.That(session.IsComplete, Is.True, session.LastError);
            Assert.That(session.IsFailed, Is.False, session.LastError);
            Assert.That(stepCount, Is.GreaterThan(1));
            return session;
        }

        private UnityResDBPublishedSnapshot CreatePublishedBase(
            IReadOnlyList<UnityResDBAssetRecord> assets,
            IReadOnlyList<UnityResDBDependencyEdge> edges,
            int pendingCount)
        {
            var emptyDescriptor = UnityResDBPayloadDescriptor.FromBytes(
                UnityResDBPayloadDescriptor.AssetsFileName,
                0,
                Array.Empty<byte>());
            var emptyEdgesDescriptor = UnityResDBPayloadDescriptor.FromBytes(
                UnityResDBPayloadDescriptor.EdgesFileName,
                0,
                Array.Empty<byte>());
            var manifest = UnityResDBSnapshotManifest.Create(
                settings,
                Generation,
                new DateTime(2026, 7, 22, 0, 0, 0, DateTimeKind.Utc),
                emptyDescriptor,
                emptyEdgesDescriptor);
            var state = new UnityResDBProducerState(
                UnityResDBBuildEpoch.PackageVersion,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                UnityResDBProducerPhases.Ready,
                dirty: true,
                pendingCount: pendingCount,
                active: active,
                stagingGeneration: null,
                lastError: null);
            return new UnityResDBPublishedSnapshot(
                state,
                manifest,
                ManifestSha256,
                producerStateStable: true,
                assets.OrderBy(asset => asset.Guid, StringComparer.Ordinal).ToList(),
                edges.OrderBy(edge => edge.SourceGuid, StringComparer.Ordinal)
                    .ThenBy(edge => edge.TargetGuid, StringComparer.Ordinal)
                    .ToList());
        }

        private UnityResDBCommittedChangeBatch CreateBatch(
            string[] imported = null,
            string[] deleted = null,
            UnityResDBChangeMove[] moved = null)
        {
            var id = "10000000-0000-4000-8000-" +
                nextBatchId++.ToString("D12");
            var batch = new UnityResDBChangeBatch(
                UnityResDBBuildEpoch.PackageVersion,
                id,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                active,
                imported ?? Array.Empty<string>(),
                deleted ?? Array.Empty<string>(),
                moved ?? Array.Empty<UnityResDBChangeMove>(),
                Array.Empty<string>());
            return new UnityResDBCommittedChangeBatch(batch, id + ".json", BatchSha256);
        }

        private static UnityResDBAssetRecord CreateAsset(string guid, string path, string name)
        {
            return new UnityResDBAssetRecord(
                guid,
                path,
                path.Normalize(NormalizationForm.FormC).ToLowerInvariant(),
                name,
                Path.GetExtension(path).ToLowerInvariant(),
                UnityResDBSettings.GetTypeId(typeof(Texture2D)),
                UnityResDBSettings.GetTypeId(typeof(TextureImporter)),
                Array.Empty<string>());
        }

        private sealed class FakeAssetDatabase : IUnityResDBAssetDatabase, IDisposable
        {
            private sealed class Entry
            {
                public Entry(string guid, string path, Texture2D asset, string[] dependencies)
                {
                    Guid = guid;
                    Path = path;
                    Asset = asset;
                    Dependencies = dependencies;
                }

                public string Guid { get; }
                public string Path { get; }
                public Texture2D Asset { get; }
                public string[] Dependencies { get; }
            }

            private readonly Dictionary<string, Entry> byGuid =
                new Dictionary<string, Entry>(StringComparer.Ordinal);
            private readonly Dictionary<string, Entry> byPath =
                new Dictionary<string, Entry>(StringComparer.Ordinal);

            public List<string> DependencyReadPaths { get; } = new List<string>();

            public void Add(string guid, string path, string name, params string[] dependencies)
            {
                var asset = new Texture2D(1, 1) { name = name };
                var entry = new Entry(guid, path, asset, dependencies ?? Array.Empty<string>());
                byGuid.Add(guid, entry);
                byPath.Add(path, entry);
            }

            public string[] FindAssets(string root)
            {
                return byGuid.Keys.OrderBy(value => value, StringComparer.Ordinal).ToArray();
            }

            public string GuidToAssetPath(string guid)
            {
                return byGuid.TryGetValue(guid, out var entry) ? entry.Path : string.Empty;
            }

            public bool IsValidFolder(string path)
            {
                return false;
            }

            public Type GetMainAssetTypeAtPath(string path)
            {
                return byPath.ContainsKey(path) ? typeof(Texture2D) : null;
            }

            public Type GetImporterType(string path)
            {
                return byPath.ContainsKey(path) ? typeof(TextureImporter) : null;
            }

            public string AssetPathToGuid(string path)
            {
                return byPath.TryGetValue(path, out var entry) ? entry.Guid : string.Empty;
            }

            public UnityEngine.Object LoadMainAssetAtPath(string path)
            {
                return byPath.TryGetValue(path, out var entry) ? entry.Asset : null;
            }

            public string[] GetLabels(UnityEngine.Object asset)
            {
                return Array.Empty<string>();
            }

            public string[] GetDependencies(string path)
            {
                DependencyReadPaths.Add(path);
                return byPath.TryGetValue(path, out var entry)
                    ? entry.Dependencies.ToArray()
                    : Array.Empty<string>();
            }

            public void Dispose()
            {
                foreach (var entry in byGuid.Values)
                {
                    UnityEngine.Object.DestroyImmediate(entry.Asset);
                }

                byGuid.Clear();
                byPath.Clear();
            }
        }
    }
}
