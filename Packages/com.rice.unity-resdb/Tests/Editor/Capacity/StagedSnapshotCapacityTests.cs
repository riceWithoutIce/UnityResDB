using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    // This suite is discovered by the ordinary gate but runs only by explicit approval.
    public sealed class StagedSnapshotCapacityTests
    {
        private const int AssetCount = 100000;
        private const int DependenciesPerAsset = 5;
        private const long ManagedGrowthLimitBytes = 512L * 1024L * 1024L;

        private string projectRoot;
        private string resDbRoot;

        [SetUp]
        public void SetUp()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            resDbRoot = StagedSnapshotTestSupport.CreateTestRoot(projectRoot);
        }

        [TearDown]
        public void TearDown()
        {
            StagedSnapshotTestSupport.DeleteTestRoot(resDbRoot);
        }

        [Test]
        [Explicit("Run explicitly for the 100k asset / 500k edge producer acceptance gate.")]
        [Category("Capacity")]
        public void HundredThousandAssetsAndFiveHundredThousandEdgesStayBounded()
        {
            var settings = StagedSnapshotTestSupport.CreateVersionTwoSettings(projectRoot);
            var database = new GeneratedAssetDatabase(AssetCount);
            var telemetry = new ConstantTelemetry();
            var baselineManagedBytes = GC.GetTotalMemory(forceFullCollection: true);
            var peakManagedBytes = baselineManagedBytes;
            var stopwatch = Stopwatch.StartNew();
            UnityResDBStagedSnapshot snapshot;
            long processedUnits;

            using (var kernel = new UnityResDBStagedSnapshotKernel(
                settings,
                Guid.NewGuid().ToString("D"),
                database,
                new GeneratedPathEnumerator(AssetCount),
                UnityResDBNullProgressSink.Instance,
                StagedSnapshotTestSupport.CreatePolicy(
                    maintenanceInterval: 64,
                    runRecordLimit: 4096,
                    mergeFanIn: 16),
                telemetry,
                resDbRoot))
            {
                var steps = 0;
                while (!kernel.IsComplete && !kernel.IsFailed && !kernel.IsResourceLimited &&
                    steps < 1000)
                {
                    kernel.Step(TimeSpan.FromSeconds(5), 8192);
                    peakManagedBytes = Math.Max(peakManagedBytes, GC.GetTotalMemory(false));
                    steps++;
                }

                Assert.That(kernel.IsComplete, Is.True, kernel.LastError);
                snapshot = kernel.GetResult();
                processedUnits = kernel.ProcessedUnitCount;
            }

            stopwatch.Stop();
            peakManagedBytes = Math.Max(peakManagedBytes, GC.GetTotalMemory(false));
            var managedGrowthBytes = Math.Max(0, peakManagedBytes - baselineManagedBytes);
            TestContext.Progress.WriteLine(
                "producer_capacity assets={0} edges={1} elapsed_ms={2} " +
                "managed_baseline={3} managed_peak={4} managed_growth={5} " +
                "telemetry_captures={6} processed_units={7}",
                snapshot.Assets.RecordCount,
                snapshot.DependencyEdges.RecordCount,
                stopwatch.ElapsedMilliseconds,
                baselineManagedBytes,
                peakManagedBytes,
                managedGrowthBytes,
                telemetry.CaptureCount,
                processedUnits);

            Assert.That(snapshot.Assets.RecordCount, Is.EqualTo(AssetCount));
            Assert.That(
                snapshot.DependencyEdges.RecordCount,
                Is.EqualTo((long)AssetCount * DependenciesPerAsset));
            Assert.That(managedGrowthBytes, Is.LessThan(ManagedGrowthLimitBytes));
            Assert.That(telemetry.CaptureCount, Is.LessThan(20000));
            Assert.That(database.LoadMainAssetCallCount, Is.Zero);
            Assert.That(database.GetLabelsCallCount, Is.Zero);
            Assert.That(database.DependencyCallCount, Is.EqualTo(AssetCount));
        }

        private sealed class GeneratedPathEnumerator : IUnityResDBAssetPathEnumerator
        {
            private readonly int count;

            public GeneratedPathEnumerator(int count)
            {
                this.count = count;
            }

            public IEnumerable<string> EnumerateFiles(string root)
            {
                for (var index = 0; index < count; index++)
                {
                    yield return GeneratedAssetDatabase.FormatPath(index);
                }
            }
        }

        private sealed class GeneratedAssetDatabase : IUnityResDBAssetDatabase
        {
            private const string PathPrefix = "Assets/Capacity/Asset";
            private const string PathSuffix = ".png";

            private readonly int count;

            public GeneratedAssetDatabase(int count)
            {
                this.count = count;
            }

            public int DependencyCallCount { get; private set; }

            public int LoadMainAssetCallCount { get; private set; }

            public int GetLabelsCallCount { get; private set; }

            public string[] FindAssets(string root)
            {
                return Array.Empty<string>();
            }

            public string GuidToAssetPath(string guid)
            {
                if (guid == null || guid.Length != 32)
                {
                    return string.Empty;
                }

                var value = int.Parse(
                    guid.Substring(24, 8),
                    NumberStyles.AllowHexSpecifier,
                    CultureInfo.InvariantCulture) - 1;
                return value >= 0 && value < count ? FormatPath(value) : string.Empty;
            }

            public bool IsValidFolder(string path)
            {
                return false;
            }

            public Type GetMainAssetTypeAtPath(string path)
            {
                return TryParsePath(path, out _) ? typeof(Texture2D) : null;
            }

            public Type GetImporterType(string path)
            {
                return TryParsePath(path, out _) ? typeof(UnityEditor.TextureImporter) : null;
            }

            public string AssetPathToGuid(string path)
            {
                return TryParsePath(path, out var index) ? FormatGuid(index) : string.Empty;
            }

            public UnityEngine.Object LoadMainAssetAtPath(string path)
            {
                LoadMainAssetCallCount++;
                throw new InvalidOperationException("Protocol v2 must not load capacity assets.");
            }

            public string[] GetLabels(UnityEngine.Object asset)
            {
                GetLabelsCallCount++;
                throw new InvalidOperationException("Protocol v2 must not read capacity labels.");
            }

            public string[] GetDependencies(string path)
            {
                if (!TryParsePath(path, out var index))
                {
                    return Array.Empty<string>();
                }

                DependencyCallCount++;
                var result = new string[DependenciesPerAsset + 1];
                result[0] = path;
                for (var offset = 1; offset <= DependenciesPerAsset; offset++)
                {
                    result[offset] = FormatPath((index + offset) % count);
                }

                return result;
            }

            public static string FormatPath(int index)
            {
                return PathPrefix + index.ToString("D6", CultureInfo.InvariantCulture) + PathSuffix;
            }

            private static string FormatGuid(int index)
            {
                return (index + 1).ToString("x32", CultureInfo.InvariantCulture);
            }

            private bool TryParsePath(string path, out int index)
            {
                index = -1;
                if (path == null || !path.StartsWith(PathPrefix, StringComparison.Ordinal) ||
                    !path.EndsWith(PathSuffix, StringComparison.Ordinal))
                {
                    return false;
                }

                var digits = path.Substring(
                    PathPrefix.Length,
                    path.Length - PathPrefix.Length - PathSuffix.Length);
                return int.TryParse(
                        digits,
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out index) &&
                    index >= 0 && index < count &&
                    string.Equals(path, FormatPath(index), StringComparison.Ordinal);
            }
        }
    }
}
