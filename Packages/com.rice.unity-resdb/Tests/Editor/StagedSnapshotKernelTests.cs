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
    public sealed class StagedSnapshotKernelTests
    {
        private const string AssetGuidA = "11111111111111111111111111111111";
        private const string AssetGuidB = "22222222222222222222222222222222";
        private const string ScriptGuid = "33333333333333333333333333333333";

        private string projectRoot;
        private string resDbRoot;
        private UnityResDBSettings settings;

        [SetUp]
        public void SetUp()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            resDbRoot = StagedSnapshotTestSupport.CreateTestRoot(projectRoot);
            settings = StagedSnapshotTestSupport.CreateVersionTwoSettings(projectRoot);
        }

        [TearDown]
        public void TearDown()
        {
            StagedSnapshotTestSupport.DeleteTestRoot(resDbRoot);
        }

        [Test]
        public void ExternalMergeDeduplicatesAcrossPassesAndRejectsConflicts()
        {
            var runRoot = Path.Combine(resDbRoot, "external-runs");
            var paths = new List<string>();
            WriteCandidateRun(runRoot, paths, 0,
                new UnityResDBCandidate(AssetGuidB, "Assets/B.png"),
                new UnityResDBCandidate(AssetGuidA, "Assets/A.png"));
            WriteCandidateRun(runRoot, paths, 1,
                new UnityResDBCandidate(ScriptGuid, "Assets/C.cs"),
                new UnityResDBCandidate(AssetGuidA, "Assets/A.png"));
            WriteCandidateRun(runRoot, paths, 2,
                new UnityResDBCandidate(AssetGuidB, "Assets/B.png"));

            var merged = Path.Combine(runRoot, "merged.jsonl");
            UnityResDBExternalRuns.MergeBounded(
                resDbRoot,
                paths,
                Path.Combine(runRoot, "merge-work"),
                merged,
                2,
                UnityResDBExternalRuns.CandidateCodec);

            CollectionAssert.AreEqual(
                new[] { AssetGuidA, AssetGuidB, ScriptGuid },
                File.ReadLines(merged).Select(ParseCandidate).Select(value => value.Guid));

            var conflictPaths = new List<string>();
            WriteCandidateRun(runRoot, conflictPaths, 10,
                new UnityResDBCandidate(AssetGuidA, "Assets/A.png"));
            WriteCandidateRun(runRoot, conflictPaths, 11,
                new UnityResDBCandidate(AssetGuidA, "Assets/Changed.png"));
            Assert.Throws<InvalidDataException>(() => UnityResDBExternalRuns.MergeBounded(
                resDbRoot,
                conflictPaths,
                Path.Combine(runRoot, "conflict-work"),
                Path.Combine(runRoot, "conflict.jsonl"),
                2,
                UnityResDBExternalRuns.CandidateCodec));

            var legacyBudgetRoot = CreateLegacyPathBudgetDirectory(resDbRoot);
            var legacyBudgetPath = Path.Combine(legacyBudgetRoot, "run.jsonl");
            UnityResDBExternalRuns.WriteSortedRun(
                resDbRoot,
                legacyBudgetPath,
                new[] { new UnityResDBCandidate(AssetGuidA, "Assets/A.png") },
                UnityResDBExternalRuns.CandidateCodec);
            Assert.That(File.Exists(legacyBudgetPath), Is.True);
        }

        [Test]
        public void ExternalMergeAcceptsLegalBracketAndBraceCharactersInUnityPaths()
        {
            var runRoot = Path.Combine(resDbRoot, "legal-path-runs");
            var paths = new List<string>();
            WriteCandidateRun(
                runRoot,
                paths,
                0,
                new UnityResDBCandidate(
                    AssetGuidA,
                    "Assets/Role/dy_xjy_lod1(02}.prefab"));
            WriteCandidateRun(
                runRoot,
                paths,
                1,
                new UnityResDBCandidate(
                    AssetGuidB,
                    "Assets/Role/[Variant]{01}.prefab"));

            var merged = Path.Combine(runRoot, "merged.jsonl");
            UnityResDBExternalRuns.MergeBounded(
                resDbRoot,
                paths,
                Path.Combine(runRoot, "merge-work"),
                merged,
                2,
                UnityResDBExternalRuns.CandidateCodec);

            CollectionAssert.AreEqual(
                new[]
                {
                    "Assets/Role/dy_xjy_lod1(02}.prefab",
                    "Assets/Role/[Variant]{01}.prefab"
                },
                File.ReadLines(merged).Select(ParseCandidate).Select(value => value.Path));
            Assert.Throws<InvalidDataException>(() =>
                UnityResDBProtocol.RequireAssetPath("Assets/Role/Invalid:Name.prefab", "path"));
        }

        [Test]
        public void CurrentProcessMemoryTelemetryReturnsPositiveHardLimitSignals()
        {
            var sample = new UnityResDBResourceTelemetry().Capture();

            Assert.That(sample.WorkingSetBytes, Is.GreaterThan(0L));
            Assert.That(sample.PrivateBytes, Is.GreaterThan(0L));
        }

        [Test]
        public void PhaseFiveMeasurementStopsAtTheFiveMinuteBoundary()
        {
            Assert.That(
                UnityResDBMeasurementRun.PackageVersion,
                Is.EqualTo(UnityResDBExternalControlProtocol.PackageVersion));
            Assert.That(UnityResDBMeasurementRun.EndToEndBudget, Is.EqualTo(TimeSpan.FromMinutes(5d)));
            Assert.That(
                UnityResDBMeasurementRun.HasExceededEndToEndBudget(
                    UnityResDBMeasurementRun.EndToEndBudget - TimeSpan.FromTicks(1L)),
                Is.False);
            Assert.That(
                UnityResDBMeasurementRun.HasExceededEndToEndBudget(
                    UnityResDBMeasurementRun.EndToEndBudget),
                Is.True);
            Assert.That(
                UnityResDBMeasurementRun.HasExceededEndToEndBudget(
                    UnityResDBMeasurementRun.EndToEndBudget + TimeSpan.FromSeconds(1d)),
                Is.True);
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                UnityResDBMeasurementRun.HasExceededEndToEndBudget(TimeSpan.FromTicks(-1L)));
            Assert.That(
                UnityResDBMeasurementRun.EndToEndBudgetFailure,
                Is.EqualTo("end_to_end_time_budget_exceeded"));
        }

        private static string CreateLegacyPathBudgetDirectory(string root)
        {
            const int targetParentLength = 223;
            var prefix = Path.Combine(root, "legacy-path-budget");
            var paddingLength = Math.Max(1, targetParentLength - prefix.Length - 1);
            return Path.Combine(prefix, new string('p', paddingLength));
        }

        [Test]
        public void RecoveryDeletesOrphanAndTemporarySegmentsButKeepsCommittedRun()
        {
            var generation = Guid.NewGuid().ToString("D");
            var store = new UnityResDBStagedBuildStateStore(settings, generation, resDbRoot);
            var state = store.LoadOrCreate().With(candidateRunCount: 1);
            store.Save(state);

            var runDirectory = Path.Combine(store.StagingRoot, "candidates", "runs");
            var committed = Path.Combine(
                runDirectory,
                UnityResDBStagedPayload.FormatSegmentName(0));
            UnityResDBExternalRuns.WriteSortedRun(
                resDbRoot,
                committed,
                new List<UnityResDBCandidate>
                {
                    new UnityResDBCandidate(AssetGuidA, "Assets/A.png")
                },
                UnityResDBExternalRuns.CandidateCodec);
            var orphan = Path.Combine(
                runDirectory,
                UnityResDBStagedPayload.FormatSegmentName(1));
            File.WriteAllText(orphan, "orphan");
            var temporary = Path.Combine(runDirectory, ".tmp-interrupted");
            File.WriteAllText(temporary, "temporary");
            var merged = Path.Combine(store.StagingRoot, "candidates", "merged.jsonl");
            File.WriteAllText(merged, "stale");

            using (new UnityResDBStagedSnapshotKernel(
                settings,
                generation,
                new SmallGraphAssetDatabase(),
                new FixedPathEnumerator(Array.Empty<string>()),
                UnityResDBNullProgressSink.Instance,
                StagedSnapshotTestSupport.CreatePolicy(maintenanceInterval: 4),
                new ConstantTelemetry(),
                resDbRoot))
            {
            }

            Assert.That(File.Exists(committed), Is.True);
            Assert.That(File.Exists(orphan), Is.False);
            Assert.That(File.Exists(temporary), Is.False);
            Assert.That(File.Exists(merged), Is.False);
        }

        [Test]
        public void VersionTwoUsesPathMetadataAndNeverReadsTargetOutgoingDependencies()
        {
            var database = new SmallGraphAssetDatabase();
            var enumerator = new FixedPathEnumerator(new[]
            {
                "Assets/B.png",
                "Assets/A.png",
                "Assets/Target.cs",
                "Assets/A.png"
            });
            var generation = Guid.NewGuid().ToString("D");
            var measurement = new UnityResDBMeasurementRecorder();
            UnityResDBStagedSnapshot snapshot;
            using (var kernel = new UnityResDBStagedSnapshotKernel(
                settings,
                generation,
                new UnityResDBMeasuredAssetDatabase(database, measurement),
                new UnityResDBMeasuredAssetPathEnumerator(enumerator, measurement),
                new UnityResDBMeasurementProgressSink(measurement),
                StagedSnapshotTestSupport.CreatePolicy(
                    maintenanceInterval: 2,
                    runRecordLimit: 1,
                    mergeFanIn: 2),
                new ConstantTelemetry(),
                resDbRoot))
            {
                RunToComplete(kernel, 1000, 64);
                snapshot = kernel.GetResult();
            }

            var assets = File.ReadLines(snapshot.AssetsPath)
                .Select(line => UnityResDBAssetRecord.ParseCanonical(
                    Encoding.UTF8.GetBytes(line + "\n"),
                    UnityResDBProtocol.ReferenceTargetSchemaVersion))
                .ToArray();
            Assert.That(assets, Has.Length.EqualTo(3));
            Assert.That(assets.Single(value => value.Guid == AssetGuidA).Name, Is.EqualTo("A"));
            Assert.That(assets.Single(value => value.Guid == AssetGuidB).Name, Is.EqualTo("B"));
            var target = assets.Single(value => value.Guid == ScriptGuid);
            Assert.That(target.Name, Is.EqualTo("Target"));
            Assert.That(target.NodeRole, Is.EqualTo(UnityResDBAssetNodeRole.ReferenceTarget));
            Assert.That(target.Labels, Is.Empty);

            CollectionAssert.AreEqual(
                new[]
                {
                    AssetGuidA + ">" + ScriptGuid,
                    AssetGuidB + ">" + AssetGuidA,
                    AssetGuidB + ">" + ScriptGuid
                },
                ReadEdges(snapshot.EdgesPath));
            Assert.That(database.LoadMainAssetCallCount, Is.Zero);
            Assert.That(database.GetLabelsCallCount, Is.Zero);
            CollectionAssert.AreEquivalent(
                new[] { "Assets/A.png", "Assets/B.png" },
                database.DependencySourcePaths);
            Assert.That(database.DependencySourcePaths, Does.Not.Contain("Assets/Target.cs"));

            var telemetry = measurement.ToJsonObject();
            var calls = (IDictionary<string, object>)telemetry["asset_database_calls"];
            Assert.That(calls.ContainsKey("AssetDatabase.GetDependencies"), Is.True);
            Assert.That(calls.ContainsKey("AssetDatabase.GetMainAssetTypeAtPath"), Is.True);
            Assert.That(calls.ContainsKey("FileEnumeration.MoveNext"), Is.True);
            var dependencyCalls =
                (IDictionary<string, object>)calls["AssetDatabase.GetDependencies"];
            Assert.That(Convert.ToInt64(dependencyCalls["count"]), Is.EqualTo(2L));
            Assert.That(dependencyCalls.ContainsKey("p99_us"), Is.True);

            var scalar = new UnityResDBMeasurementDurationSeries(sampleCapacity: 4);
            scalar.Observe(5000L);
            var basisPoints = scalar.ToJsonObject("basis_points");
            Assert.That(basisPoints.ContainsKey("p50_basis_points"), Is.True);
            Assert.That(basisPoints.ContainsKey("p50_us"), Is.False);
        }

        [Test]
        public void LegacyProtocolCannotEnterTheStagedProductionKernel()
        {
            var legacySettings = StagedSnapshotTestSupport.CreateLegacySettings(projectRoot);

            var error = Assert.Throws<InvalidDataException>(() =>
                new UnityResDBStagedSnapshotKernel(
                    legacySettings,
                    Guid.NewGuid().ToString("D"),
                    new SmallGraphAssetDatabase(),
                    new FixedPathEnumerator(Array.Empty<string>()),
                    UnityResDBNullProgressSink.Instance,
                    StagedSnapshotTestSupport.CreatePolicy(maintenanceInterval: 1),
                    new ConstantTelemetry(),
                    resDbRoot));

            Assert.That(error.Message, Does.Contain("require settings schema v2"));
        }

        [Test]
        public void ResourceLimitPersistsAndDoesNotResumeOnLaterSteps()
        {
            var telemetry = new SequenceTelemetry(
                new UnityResDBResourceSample(100, 100, 100, 100, 10000),
                new UnityResDBResourceSample(1000, 1000, 100, 100, 10000));
            var policy = UnityResDBBuildPolicy.CreateForTests(
                maximumWorkingSetBytes: 500,
                maximumWorkingSetGrowthBytes: 500,
                maximumManagedGrowthBytes: 500,
                minimumAvailableSystemBytes: 1,
                maintenanceAssetInterval: 1,
                runRecordLimit: 4,
                runByteLimit: 4096,
                mergeFanIn: 2,
                dependencyRecordLimit: 4,
                dependencyByteLimit: 4096);
            var database = new SmallGraphAssetDatabase();
            var generation = Guid.NewGuid().ToString("D");
            using (var kernel = new UnityResDBStagedSnapshotKernel(
                settings,
                generation,
                database,
                new FixedPathEnumerator(new[] { "Assets/A.png" }),
                UnityResDBNullProgressSink.Instance,
                policy,
                telemetry,
                resDbRoot))
            {
                kernel.Step(TimeSpan.FromSeconds(1), 10);
                Assert.That(kernel.IsResourceLimited, Is.True);
                Assert.That(kernel.LastError, Does.Contain("working_set_absolute"));
                var captureCount = telemetry.CaptureCount;
                kernel.Step(TimeSpan.FromSeconds(1), 10);
                kernel.Step(TimeSpan.FromSeconds(1), 10);
                Assert.That(telemetry.CaptureCount, Is.EqualTo(captureCount));
                Assert.That(kernel.IsResourceLimited, Is.True);
            }

            var statusPath = Path.Combine(resDbRoot, "control", "resource-limit.json");
            Assert.That(File.Exists(statusPath), Is.True);
            Assert.That(File.ReadAllText(statusPath), Does.Contain("\"status\":\"resource_limit\""));
            Assert.That(database.AssetPathToGuidCallCount, Is.Zero);
        }

        [Test]
        public void DependencyCallChecksResourceLimitImmediatelyAfterTheUnityApiReturns()
        {
            var database = new SmallGraphAssetDatabase();
            var normal = new UnityResDBResourceSample(100, 100, 100, 100, 10000);
            var overLimit = new UnityResDBResourceSample(1000, 1000, 100, 100, 10000);
            var telemetry = new CallbackTelemetry(() =>
                database.DependencySourcePaths.Count == 0 ? normal : overLimit);
            var policy = UnityResDBBuildPolicy.CreateForTests(
                maximumWorkingSetBytes: 500,
                maximumWorkingSetGrowthBytes: 500,
                maximumManagedGrowthBytes: 500,
                minimumAvailableSystemBytes: 1,
                maintenanceAssetInterval: int.MaxValue,
                runRecordLimit: 4,
                runByteLimit: 4096,
                mergeFanIn: 2,
                dependencyRecordLimit: 4,
                dependencyByteLimit: 4096);
            using (var kernel = new UnityResDBStagedSnapshotKernel(
                settings,
                Guid.NewGuid().ToString("D"),
                database,
                new FixedPathEnumerator(new[] { "Assets/A.png" }),
                UnityResDBNullProgressSink.Instance,
                policy,
                telemetry,
                resDbRoot))
            {
                RunUntilTerminal(kernel, 1000, 64);
                Assert.That(kernel.IsResourceLimited, Is.True);
                Assert.That(kernel.LastError, Does.Contain("GetDependencies.after"));
                Assert.That(telemetry.CaptureCount, Is.GreaterThanOrEqualTo(2));
            }

            CollectionAssert.AreEqual(
                new[] { "Assets/A.png" },
                database.DependencySourcePaths);
        }

        [Test]
        public void PrivateBytesAbsoluteLimitUsesItsOwnTelemetrySignal()
        {
            var policy = UnityResDBBuildPolicy.CreateForTests(
                maximumWorkingSetBytes: 5000,
                maximumWorkingSetGrowthBytes: 5000,
                maximumManagedGrowthBytes: 5000,
                minimumAvailableSystemBytes: 1,
                maximumPrivateBytes: 500,
                maximumPrivateGrowthBytes: 5000,
                maximumUnityAllocatedGrowthBytes: 5000);
            var guard = new UnityResDBResourceGuard(
                projectRoot,
                resDbRoot,
                policy,
                new SequenceTelemetry(
                    new UnityResDBResourceSample(100, 100, 100, 100, 10000),
                    new UnityResDBResourceSample(100, 1000, 100, 100, 10000)));

            var error = Assert.Throws<UnityResDBResourceLimitException>(() =>
                guard.Check("metadata", "private-test"));

            Assert.That(error.Reason, Is.EqualTo("private_bytes_absolute"));
            Assert.That(File.ReadAllText(
                Path.Combine(resDbRoot, "control", "resource-limit.json")),
                Does.Contain("\"reason\":\"private_bytes_absolute\""));
        }

        [Test]
        public void UnityAllocatedGrowthLimitUsesProfilerTelemetrySignal()
        {
            var policy = UnityResDBBuildPolicy.CreateForTests(
                maximumWorkingSetBytes: 5000,
                maximumWorkingSetGrowthBytes: 5000,
                maximumManagedGrowthBytes: 5000,
                minimumAvailableSystemBytes: 1,
                maximumPrivateBytes: 5000,
                maximumPrivateGrowthBytes: 5000,
                maximumUnityAllocatedGrowthBytes: 500);
            var guard = new UnityResDBResourceGuard(
                projectRoot,
                resDbRoot,
                policy,
                new SequenceTelemetry(
                    new UnityResDBResourceSample(100, 100, 100, 100, 10000),
                    new UnityResDBResourceSample(100, 100, 100, 1000, 10000)));

            var error = Assert.Throws<UnityResDBResourceLimitException>(() =>
                guard.Check("metadata", "unity-allocated-test"));

            Assert.That(error.Reason, Is.EqualTo("unity_allocated_growth"));
            Assert.That(File.ReadAllText(
                Path.Combine(resDbRoot, "control", "resource-limit.json")),
                Does.Contain("\"reason\":\"unity_allocated_growth\""));
        }

        private void WriteCandidateRun(
            string runRoot,
            ICollection<string> paths,
            int index,
            params UnityResDBCandidate[] records)
        {
            var path = Path.Combine(runRoot, "run-" + index.ToString("D4") + ".jsonl");
            UnityResDBExternalRuns.WriteSortedRun(
                resDbRoot,
                path,
                records,
                UnityResDBExternalRuns.CandidateCodec);
            paths.Add(path);
        }

        private static UnityResDBCandidate ParseCandidate(string line)
        {
            return UnityResDBCandidate.Parse(Encoding.UTF8.GetBytes(line + "\n"));
        }

        private static string[] ReadEdges(string path)
        {
            return File.ReadLines(path).Select(line =>
            {
                var value = UnityResDBProtocol.ParseCanonicalObject(
                    Encoding.UTF8.GetBytes(line + "\n"),
                    "edge");
                return UnityResDBJson.RequireString(value, "source_guid", "edge") + ">" +
                    UnityResDBJson.RequireString(value, "target_guid", "edge");
            }).ToArray();
        }

        private static void RunToComplete(
            UnityResDBStagedSnapshotKernel kernel,
            int maximumSteps,
            int maxOperationsPerStep)
        {
            var steps = 0;
            while (!kernel.IsComplete && !kernel.IsFailed && !kernel.IsResourceLimited &&
                steps < maximumSteps)
            {
                kernel.Step(TimeSpan.FromSeconds(10), maxOperationsPerStep);
                steps++;
            }

            Assert.That(kernel.IsComplete, Is.True, kernel.LastError);
        }

        private static void RunUntilTerminal(
            UnityResDBStagedSnapshotKernel kernel,
            int maximumSteps,
            int maxOperationsPerStep)
        {
            var steps = 0;
            while (!kernel.IsComplete && !kernel.IsFailed && !kernel.IsResourceLimited &&
                steps < maximumSteps)
            {
                kernel.Step(TimeSpan.FromSeconds(10), maxOperationsPerStep);
                steps++;
            }

            Assert.That(steps, Is.LessThan(maximumSteps), kernel.LastError);
        }

        private sealed class FixedPathEnumerator : IUnityResDBAssetPathEnumerator
        {
            private readonly IEnumerable<string> paths;

            public FixedPathEnumerator(IEnumerable<string> paths)
            {
                this.paths = paths;
            }

            public IEnumerable<string> EnumerateFiles(string root)
            {
                return paths;
            }
        }

        private sealed class SmallGraphAssetDatabase : IUnityResDBAssetDatabase
        {
            private readonly Dictionary<string, string> pathsByGuid =
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    { AssetGuidA, "Assets/A.png" },
                    { AssetGuidB, "Assets/B.png" },
                    { ScriptGuid, "Assets/Target.cs" }
                };

            public int AssetPathToGuidCallCount { get; private set; }

            public int LoadMainAssetCallCount { get; private set; }

            public int GetLabelsCallCount { get; private set; }

            public List<string> DependencySourcePaths { get; } = new List<string>();

            public string[] FindAssets(string root)
            {
                return pathsByGuid.Keys.ToArray();
            }

            public string GuidToAssetPath(string guid)
            {
                return pathsByGuid.TryGetValue(guid, out var path) ? path : string.Empty;
            }

            public bool IsValidFolder(string path)
            {
                return false;
            }

            public Type GetMainAssetTypeAtPath(string path)
            {
                return string.Equals(path, "Assets/Target.cs", StringComparison.Ordinal)
                    ? typeof(MonoScript)
                    : pathsByGuid.ContainsValue(path) ? typeof(Texture2D) : null;
            }

            public Type GetImporterType(string path)
            {
                return string.Equals(path, "Assets/Target.cs", StringComparison.Ordinal)
                    ? typeof(MonoImporter)
                    : pathsByGuid.ContainsValue(path) ? typeof(TextureImporter) : null;
            }

            public string AssetPathToGuid(string path)
            {
                AssetPathToGuidCallCount++;
                return pathsByGuid.FirstOrDefault(pair =>
                    string.Equals(pair.Value, path, StringComparison.Ordinal)).Key ?? string.Empty;
            }

            public UnityEngine.Object LoadMainAssetAtPath(string path)
            {
                LoadMainAssetCallCount++;
                throw new InvalidOperationException("Protocol v2 must not load main assets.");
            }

            public string[] GetLabels(UnityEngine.Object asset)
            {
                GetLabelsCallCount++;
                throw new InvalidOperationException("Protocol v2 must not read labels.");
            }

            public string[] GetDependencies(string path)
            {
                DependencySourcePaths.Add(path);
                switch (path)
                {
                    case "Assets/A.png":
                        return new[] { path, "Assets/Target.cs" };
                    case "Assets/B.png":
                        return new[]
                        {
                            path,
                            "Assets/A.png",
                            "Assets/A.png",
                            "Assets/Target.cs"
                        };
                    default:
                        throw new InvalidOperationException(
                            "Reference targets must not expose outgoing dependencies.");
                }
            }
        }
    }

    internal static class StagedSnapshotTestSupport
    {
        private const string ProjectId = "34f0f6af-c35a-4cc9-ab6d-58b8f7a3fc7c";
        private const long GiB = 1024L * 1024L * 1024L;

        public static string CreateTestRoot(string projectRoot)
        {
            var root = Path.Combine(
                UnityResDBAtomicFile.GetDefaultResDbRoot(projectRoot),
                "tests",
                "staged-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return root;
        }

        public static void DeleteTestRoot(string root)
        {
            if (!string.IsNullOrEmpty(root) && Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }

        public static UnityResDBSettings CreateVersionTwoSettings(string projectRoot)
        {
            var value = UnityResDBJson.Object(
                UnityResDBJson.Member(
                    "settings_schema_version",
                    UnityResDBSettings.ReferenceTargetSettingsSchemaVersion),
                UnityResDBJson.Member("project_id", ProjectId),
                UnityResDBJson.Member(
                    "coverage",
                    UnityResDBJson.Object(
                        UnityResDBJson.Member("policy", UnityResDBSettings.ReferenceTargetPolicy),
                        UnityResDBJson.Member(
                            "roots",
                            UnityResDBJson.Array(new[] { "Assets" })),
                        UnityResDBJson.Member(
                            "excludes",
                            UnityResDBJson.Array(Array.Empty<string>())),
                        UnityResDBJson.Member(
                            "included_main_types",
                            UnityResDBJson.Array(Array.Empty<string>())),
                        UnityResDBJson.Member(
                            "excluded_main_types",
                            UnityResDBJson.Array(Array.Empty<string>())),
                        UnityResDBJson.Member(
                            "included_text_extensions",
                            UnityResDBJson.Array(Array.Empty<string>())),
                        UnityResDBJson.Member(
                            "additional_excluded_extensions",
                            UnityResDBJson.Array(Array.Empty<string>())),
                        UnityResDBJson.Member(
                            "reference_target_main_types",
                            UnityResDBJson.Array(new[]
                            {
                                UnityResDBSettings.GetTypeId(typeof(MonoScript)),
                                UnityResDBSettings.GetTypeId(typeof(Shader))
                            })))));
            return UnityResDBSettings.Parse(projectRoot, UnityResDBJson.Serialize(value));
        }

        public static UnityResDBSettings CreateLegacySettings(string projectRoot)
        {
            var value = UnityResDBJson.Object(
                UnityResDBJson.Member(
                    "settings_schema_version",
                    UnityResDBSettings.LegacySettingsSchemaVersion),
                UnityResDBJson.Member("project_id", ProjectId),
                UnityResDBJson.Member(
                    "coverage",
                    UnityResDBJson.Object(
                        UnityResDBJson.Member("policy", UnityResDBSettings.LegacyPolicy),
                        UnityResDBJson.Member(
                            "roots",
                            UnityResDBJson.Array(new[] { "Assets" })),
                        UnityResDBJson.Member(
                            "excludes",
                            UnityResDBJson.Array(Array.Empty<string>())),
                        UnityResDBJson.Member(
                            "included_main_types",
                            UnityResDBJson.Array(Array.Empty<string>())),
                        UnityResDBJson.Member(
                            "excluded_main_types",
                            UnityResDBJson.Array(Array.Empty<string>())),
                        UnityResDBJson.Member(
                            "included_text_extensions",
                            UnityResDBJson.Array(Array.Empty<string>())),
                        UnityResDBJson.Member(
                            "additional_excluded_extensions",
                            UnityResDBJson.Array(Array.Empty<string>())))));
            return UnityResDBSettings.Parse(projectRoot, UnityResDBJson.Serialize(value));
        }

        public static UnityResDBBuildPolicy CreatePolicy(
            int maintenanceInterval,
            int runRecordLimit = 4,
            int mergeFanIn = 4)
        {
            return UnityResDBBuildPolicy.CreateForTests(
                maximumWorkingSetBytes: 8L * GiB,
                maximumWorkingSetGrowthBytes: 1L * GiB,
                maximumManagedGrowthBytes: 512L * 1024L * 1024L,
                minimumAvailableSystemBytes: 1L * GiB,
                maintenanceAssetInterval: maintenanceInterval,
                runRecordLimit: runRecordLimit,
                runByteLimit: 8L * 1024L * 1024L,
                mergeFanIn: mergeFanIn,
                dependencyRecordLimit: 4096,
                dependencyByteLimit: 8L * 1024L * 1024L);
        }
    }

    internal sealed class ConstantTelemetry : IUnityResDBResourceTelemetry
    {
        private static readonly UnityResDBResourceSample Sample =
            new UnityResDBResourceSample(
                128L * 1024L * 1024L,
                128L * 1024L * 1024L,
                32L * 1024L * 1024L,
                32L * 1024L * 1024L,
                16L * 1024L * 1024L * 1024L);

        public int CaptureCount { get; private set; }

        public UnityResDBResourceSample Capture()
        {
            CaptureCount++;
            return Sample;
        }
    }

    internal sealed class SequenceTelemetry : IUnityResDBResourceTelemetry
    {
        private readonly Queue<UnityResDBResourceSample> samples;
        private UnityResDBResourceSample last;

        public SequenceTelemetry(params UnityResDBResourceSample[] samples)
        {
            if (samples == null || samples.Length == 0)
            {
                throw new ArgumentException("At least one telemetry sample is required.", nameof(samples));
            }

            this.samples = new Queue<UnityResDBResourceSample>(samples);
            last = samples[samples.Length - 1];
        }

        public int CaptureCount { get; private set; }

        public UnityResDBResourceSample Capture()
        {
            CaptureCount++;
            if (samples.Count > 0)
            {
                last = samples.Dequeue();
            }

            return last;
        }
    }

    internal sealed class CallbackTelemetry : IUnityResDBResourceTelemetry
    {
        private readonly Func<UnityResDBResourceSample> capture;

        public CallbackTelemetry(Func<UnityResDBResourceSample> capture)
        {
            this.capture = capture ?? throw new ArgumentNullException(nameof(capture));
        }

        public int CaptureCount { get; private set; }

        public UnityResDBResourceSample Capture()
        {
            CaptureCount++;
            return capture();
        }
    }
}
