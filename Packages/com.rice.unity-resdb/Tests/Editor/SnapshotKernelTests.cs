using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class SnapshotKernelTests
    {
        private const string ExpectedProjectId = "34f0f6af-c35a-4cc9-ab6d-58b8f7a3fc7c";

        private static readonly string[] ExpectedResourcePaths =
        {
            "Assets/ResDBFixtures/Materials/Example.mat",
            "Assets/ResDBFixtures/Prefabs/Example.prefab",
            "Assets/ResDBFixtures/Scenes/Example.unity",
            "Assets/ResDBFixtures/Textures/Example.png",
            "Assets/Scenes/SampleScene.unity"
        };

        private string projectRoot;
        private UnityResDBSettings settings;
        private UnityResDBSnapshot snapshot;
        private IDictionary<string, string> bytesBefore;
        private IDictionary<string, string> bytesAfter;

        [OneTimeSetUp]
        public void BuildSnapshotOneOperationAtATime()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            settings = UnityResDBSettings.Load(projectRoot);
            Assert.That(
                settings.ProjectId,
                Is.EqualTo(ExpectedProjectId),
                "The snapshot fixture suite may only run in the UnityResDB FixtureProject. " +
                "Refusing to scan consumer project: " + projectRoot);
            bytesBefore = HashBusinessFiles();

            var kernel = new UnityResDBSnapshotKernel(settings);
            var stepCount = 0;
            while (!kernel.IsComplete && kernel.Phase != UnityResDBSnapshotPhase.Failed && stepCount < 10000)
            {
                kernel.Step(TimeSpan.Zero, 1);
                stepCount++;
            }

            Assert.That(kernel.Phase, Is.EqualTo(UnityResDBSnapshotPhase.Complete), kernel.LastError);
            Assert.That(stepCount, Is.GreaterThan(1), "The kernel must advance through bounded steps.");
            snapshot = kernel.GetResult();
            bytesAfter = HashBusinessFiles();
        }

        [Test]
        public void TrackedSettingsMatchIdentityAndHashContract()
        {
            Assert.That(settings.ProjectId, Is.EqualTo(ExpectedProjectId));
            Assert.That(settings.InstanceId, Does.Match("^[0-9a-f]{64}$"));
            var expectedNormalizedRoot = Path.GetFullPath(projectRoot);
            var filesystemRoot = Path.GetPathRoot(expectedNormalizedRoot);
            if (!string.Equals(expectedNormalizedRoot, filesystemRoot, StringComparison.OrdinalIgnoreCase))
            {
                expectedNormalizedRoot = expectedNormalizedRoot.TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar);
            }

            expectedNormalizedRoot = expectedNormalizedRoot
                .Replace('\\', '/')
                .Normalize(NormalizationForm.FormC);
            if (Path.DirectorySeparatorChar == '\\')
            {
                expectedNormalizedRoot = expectedNormalizedRoot.ToLowerInvariant();
            }

            Assert.That(settings.NormalizedProjectRoot, Is.EqualTo(expectedNormalizedRoot));
            var currentInstance = UnityResDBJson.Object(
                UnityResDBJson.Member("algorithm", "unity_resdb_instance_v1"),
                UnityResDBJson.Member("project_id", settings.ProjectId),
                UnityResDBJson.Member("unity_project_root", expectedNormalizedRoot));
            Assert.That(
                settings.InstanceId,
                Is.EqualTo(UnityResDBJson.Sha256Hex(UnityResDBJson.Serialize(currentInstance))));
            Assert.That(
                settings.SettingsHash,
                Is.EqualTo("35c3abd808af1efb32f794a7d7379d8ce2d9ab15a251a139616b951a011dba6c"));
            Assert.That(
                settings.SettingsSchemaVersion,
                Is.EqualTo(UnityResDBSettings.ReferenceTargetSettingsSchemaVersion));
            Assert.That(settings.Policy, Is.EqualTo(UnityResDBSettings.ReferenceTargetPolicy));
            CollectionAssert.AreEqual(
                new[]
                {
                    UnityResDBSettings.GetTypeId(typeof(MonoScript)),
                    UnityResDBSettings.GetTypeId(typeof(Shader))
                },
                settings.ReferenceTargetMainTypes);
            CollectionAssert.AreEqual(new[] { "Assets" }, settings.Roots);
            Assert.That(settings.Excludes, Is.Empty);
            Assert.That(settings.IncludedMainTypes, Is.Empty);
            Assert.That(settings.ExcludedMainTypes, Is.Empty);
            Assert.That(settings.IncludedTextExtensions, Is.Empty);
            Assert.That(settings.AdditionalExcludedExtensions, Is.Empty);

            var instanceVector = UnityResDBJson.Object(
                UnityResDBJson.Member("algorithm", "unity_resdb_instance_v1"),
                UnityResDBJson.Member("project_id", "34f0f6af-c35a-4cc9-ab6d-58b8f7a3fc7c"),
                UnityResDBJson.Member(
                    "unity_project_root",
                    "c:/workspace/repository/fixtureproject"));
            Assert.That(
                UnityResDBJson.Sha256Hex(UnityResDBJson.Serialize(instanceVector)),
                Is.EqualTo("77609e4220cd6f3be50af2fbff5a49ecbb2866da495901cdf2ed3260d8ad36a5"));

            var roots = settings.Roots as IList<string>;
            Assert.That(roots, Is.Not.Null);
            Assert.Throws<NotSupportedException>(() => roots[0] = "Assets/Changed");
        }

        [Test]
        public void SettingsReaderRejectsDuplicateUnknownAndBomInput()
        {
            var settingsPath = Path.Combine(projectRoot, "ProjectSettings", "UnityResDBSettings.json");
            var source = File.ReadAllText(settingsPath, Encoding.UTF8);
            var duplicate = source.Replace(
                "\"project_id\":",
                "\"project_id\": \"34f0f6af-c35a-4cc9-ab6d-58b8f7a3fc7c\",\n  \"project_id\":");
            var unknown = source.Replace(
                "\"coverage\":",
                "\"unknown\": true,\n  \"coverage\":");
            var invalidExtension = source.Replace(
                "\"included_text_extensions\": []",
                "\"included_text_extensions\": [\".+\"]");
            var withBom = new byte[] { 0xef, 0xbb, 0xbf }
                .Concat(Encoding.UTF8.GetBytes(source))
                .ToArray();

            Assert.Throws<InvalidDataException>(() =>
                UnityResDBSettings.Parse(projectRoot, Encoding.UTF8.GetBytes(duplicate)));
            Assert.Throws<InvalidDataException>(() =>
                UnityResDBSettings.Parse(projectRoot, Encoding.UTF8.GetBytes(unknown)));
            Assert.Throws<InvalidDataException>(() =>
                UnityResDBSettings.Parse(projectRoot, Encoding.UTF8.GetBytes(invalidExtension)));
            Assert.Throws<InvalidDataException>(() => UnityResDBSettings.Parse(projectRoot, withBom));
        }

        [Test]
        public void CanonicalJsonMatchesCjkSettingsHashVector()
        {
            var value = UnityResDBJson.Object(
                UnityResDBJson.Member("algorithm", "unity_resdb_settings_v1"),
                UnityResDBJson.Member("settings_schema_version", 1),
                UnityResDBJson.Member("policy", "unity_non_code_v1"),
                UnityResDBJson.Member("roots", UnityResDBJson.Array(new[] { "Assets/\u7f8e\u672f" })),
                UnityResDBJson.Member("excludes", UnityResDBJson.Array(Array.Empty<string>())),
                UnityResDBJson.Member("included_main_types", UnityResDBJson.Array(Array.Empty<string>())),
                UnityResDBJson.Member("excluded_main_types", UnityResDBJson.Array(Array.Empty<string>())),
                UnityResDBJson.Member("included_text_extensions", UnityResDBJson.Array(Array.Empty<string>())),
                UnityResDBJson.Member(
                    "additional_excluded_extensions",
                    UnityResDBJson.Array(Array.Empty<string>())));
            var bytes = UnityResDBJson.Serialize(value);

            Assert.That(Encoding.UTF8.GetString(bytes), Does.Contain("Assets/\u7f8e\u672f"));
            Assert.That(
                UnityResDBJson.Sha256Hex(bytes),
                Is.EqualTo("5bb7fe9e41f16c5eb82669901a83cbaae32d8f365edd4de3880995ac4a76f361"));

            var duplicateAfterNormalization = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                { "e\u0301", 1 },
                { "\u00e9", 2 }
            };
            Assert.Throws<InvalidDataException>(() =>
                UnityResDBJson.Serialize(duplicateAfterNormalization));
        }

        [Test]
        public void SnapshotAssetsMatchCompleteAssetDatabaseOracle()
        {
            var oraclePaths = GetOracleResourcePaths();
            var actualPaths = snapshot.Assets
                .Select(asset => asset.Path)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
            CollectionAssert.AreEqual(ExpectedResourcePaths, oraclePaths);
            CollectionAssert.AreEqual(oraclePaths, actualPaths);
            Assert.That(actualPaths, Does.Not.Contain("Assets/Editor/UnityResDBValidationWindow.cs"));

            foreach (var record in snapshot.Assets)
            {
                var asset = AssetDatabase.LoadMainAssetAtPath(record.Path);
                Assert.That(asset, Is.Not.Null, record.Path);
                Assert.That(record.RecordType, Is.EqualTo("asset"), record.Path);
                Assert.That(record.Guid, Is.EqualTo(AssetDatabase.AssetPathToGUID(record.Path)), record.Path);
                Assert.That(record.Path, Is.EqualTo(AssetDatabase.GUIDToAssetPath(record.Guid)), record.Path);
                Assert.That(record.NormalizedPath, Is.EqualTo(record.Path.ToLowerInvariant()), record.Path);
                Assert.That(record.Name, Is.EqualTo(asset.name), record.Path);
                Assert.That(record.Extension, Is.EqualTo(Path.GetExtension(record.Path).ToLowerInvariant()), record.Path);
                Assert.That(
                    record.MainType,
                    Is.EqualTo(UnityResDBSettings.GetTypeId(AssetDatabase.GetMainAssetTypeAtPath(record.Path))),
                    record.Path);
                Assert.That(
                    record.ImporterType,
                    Is.EqualTo(UnityResDBSettings.GetTypeId(AssetDatabase.GetImporterType(record.Path))),
                    record.Path);
                CollectionAssert.AreEqual(
                    AssetDatabase.GetLabels(asset).OrderBy(label => label, StringComparer.Ordinal),
                    record.Labels,
                    record.Path);
                Assert.That(record.State, Is.EqualTo("present"), record.Path);
            }

            CollectionAssert.AreEqual(
                snapshot.Assets.Select(asset => asset.Guid).OrderBy(value => value, StringComparer.Ordinal),
                snapshot.Assets.Select(asset => asset.Guid));
        }

        [Test]
        public void SnapshotDirectEdgesMatchAssetDatabaseOracle()
        {
            var oraclePaths = GetOracleResourcePaths();
            var guidByPath = oraclePaths.ToDictionary(
                path => path,
                AssetDatabase.AssetPathToGUID,
                StringComparer.Ordinal);
            var expected = new List<string>();
            foreach (var sourcePath in oraclePaths)
            {
                var sourceGuid = guidByPath[sourcePath];
                foreach (var dependencyPath in AssetDatabase.GetDependencies(sourcePath, false))
                {
                    if (string.Equals(dependencyPath, sourcePath, StringComparison.Ordinal) ||
                        !guidByPath.TryGetValue(dependencyPath, out var targetGuid))
                    {
                        continue;
                    }

                    expected.Add(sourceGuid + ">" + targetGuid + ">asset_database_direct");
                }
            }

            expected = expected.Distinct(StringComparer.Ordinal).OrderBy(value => value, StringComparer.Ordinal).ToList();
            var actual = snapshot.DependencyEdges
                .Select(edge => edge.SourceGuid + ">" + edge.TargetGuid + ">" + edge.RelationKind)
                .ToArray();
            CollectionAssert.AreEqual(expected, actual);
            Assert.That(snapshot.DependencyEdges.All(edge => edge.RecordType == "dependency_edge"), Is.True);
        }

        [Test]
        public void PauseStopsProgressAndSnapshotDoesNotMutateBusinessFiles()
        {
            var kernel = new UnityResDBSnapshotKernel(settings);
            kernel.Pause();
            kernel.Step(TimeSpan.FromMilliseconds(100), 10);
            Assert.That(kernel.ProcessedUnitCount, Is.Zero);
            Assert.That(kernel.Phase, Is.EqualTo(UnityResDBSnapshotPhase.Enumerating));

            kernel.Resume();
            kernel.Step(TimeSpan.Zero, 1);
            Assert.That(kernel.ProcessedUnitCount, Is.EqualTo(1));
            CollectionAssert.AreEqual(bytesBefore, bytesAfter);

            using (var fake = new DelayingAssetDatabase())
            {
                var budgetedKernel = new UnityResDBSnapshotKernel(settings, fake);
                var stepCount = 0;
                while (!budgetedKernel.IsComplete &&
                    budgetedKernel.Phase != UnityResDBSnapshotPhase.Failed &&
                    stepCount < 100)
                {
                    var callsBefore = fake.CallCount;
                    budgetedKernel.Step(TimeSpan.FromMilliseconds(1));
                    Assert.That(
                        fake.CallCount - callsBefore,
                        Is.LessThanOrEqualTo(1),
                        "A budgeted step crossed more than one AssetDatabase call boundary.");
                    stepCount++;
                }

                Assert.That(
                    budgetedKernel.Phase,
                    Is.EqualTo(UnityResDBSnapshotPhase.Complete),
                    budgetedKernel.LastError);
            }
        }

        private string[] GetOracleResourcePaths()
        {
            var paths = new HashSet<string>(StringComparer.Ordinal);
            foreach (var root in settings.Roots)
            {
                foreach (var guid in AssetDatabase.FindAssets(string.Empty, new[] { root }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    var insideRoot = settings.Roots.Any(candidate =>
                        string.Equals(path, candidate, StringComparison.Ordinal) ||
                        path.StartsWith(candidate + "/", StringComparison.Ordinal));
                    var excluded = settings.Excludes.Any(candidate =>
                        string.Equals(path, candidate, StringComparison.Ordinal) ||
                        path.StartsWith(candidate + "/", StringComparison.Ordinal));
                    if (!insideRoot || excluded || AssetDatabase.IsValidFolder(path))
                    {
                        continue;
                    }

                    switch (Path.GetExtension(path).ToLowerInvariant())
                    {
                        case ".cs":
                            Assert.That(
                                AssetDatabase.GetMainAssetTypeAtPath(path),
                                Is.EqualTo(typeof(MonoScript)),
                                path);
                            break;
                        case ".shader":
                            Assert.That(
                                AssetDatabase.GetMainAssetTypeAtPath(path),
                                Is.EqualTo(typeof(Shader)),
                                path);
                            break;
                        case ".mat":
                        case ".png":
                        case ".prefab":
                        case ".unity":
                            paths.Add(path);
                            break;
                        default:
                            Assert.Fail(
                                "The independent FixtureProject oracle has no classification for " + path + ".");
                            break;
                    }
                }
            }

            return paths.OrderBy(path => path, StringComparer.Ordinal).ToArray();
        }

        private IDictionary<string, string> HashBusinessFiles()
        {
            var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var diskPath in Directory.GetFiles(Application.dataPath, "*", SearchOption.AllDirectories)
                .OrderBy(path => path, StringComparer.Ordinal))
            {
                var relativePath = diskPath.Substring(projectRoot.Length + 1).Replace('\\', '/');
                result.Add(relativePath, UnityResDBJson.Sha256Hex(File.ReadAllBytes(diskPath)));
            }

            return result;
        }

        private sealed class DelayingAssetDatabase : IUnityResDBAssetDatabase, IDisposable
        {
            private const string Guid = "55555555555555555555555555555555";
            private const string Path = "Assets/Fake.png";

            private readonly Texture2D asset = new Texture2D(1, 1) { name = "Fake" };

            public int CallCount { get; private set; }

            public string[] FindAssets(string root)
            {
                return Delay(new[] { Guid });
            }

            public string GuidToAssetPath(string guid)
            {
                return Delay(Path);
            }

            public bool IsValidFolder(string path)
            {
                return Delay(false);
            }

            public Type GetMainAssetTypeAtPath(string path)
            {
                return Delay(typeof(Texture2D));
            }

            public Type GetImporterType(string path)
            {
                return Delay(typeof(TextureImporter));
            }

            public string AssetPathToGuid(string path)
            {
                return Delay(Guid);
            }

            public UnityEngine.Object LoadMainAssetAtPath(string path)
            {
                return Delay<UnityEngine.Object>(asset);
            }

            public string[] GetLabels(UnityEngine.Object value)
            {
                return Delay(Array.Empty<string>());
            }

            public string[] GetDependencies(string path)
            {
                return Delay(new[] { Path });
            }

            public void Dispose()
            {
                UnityEngine.Object.DestroyImmediate(asset);
            }

            private T Delay<T>(T value)
            {
                Thread.Sleep(3);
                CallCount++;
                return value;
            }
        }
    }
}
