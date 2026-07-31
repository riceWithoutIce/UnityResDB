using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor.Tests
{
    public sealed class BuildRetentionTests
    {
        private string projectRoot;
        private string resDbRoot;
        private string checkpointRoot;
        private UnityResDBSettings settings;

        [SetUp]
        public void SetUp()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            resDbRoot = StagedSnapshotTestSupport.CreateTestRoot(projectRoot);
            checkpointRoot = Path.Combine(resDbRoot, "checkpoints");
            settings = StagedSnapshotTestSupport.CreateVersionTwoSettings(projectRoot);
        }

        [TearDown]
        public void TearDown()
        {
            StagedSnapshotTestSupport.DeleteTestRoot(resDbRoot);
        }

        [Test]
        public void ActiveBuildKeepsOneCheckpointFallbackAndOneStagingGeneration()
        {
            var activeGeneration = Guid.NewGuid().ToString("D");
            var staleGeneration = Guid.NewGuid().ToString("D");
            CreateStagingGeneration(activeGeneration);
            CreateStagingGeneration(staleGeneration);
            CreateCheckpointAttempt(1);
            CreateCheckpointAttempt(2);
            CreateCheckpointAttempt(3);

            UnityResDBBuildRetention.PruneForActiveAttempt(
                settings,
                activeGeneration,
                checkpointRoot,
                resDbRoot);

            Assert.That(GetStagingGenerations(), Is.EqualTo(new[] { activeGeneration }));
            Assert.That(GetCheckpointAttemptNumbers(), Is.EqualTo(new long[] { 2, 3 }));
        }

        [Test]
        public void SuccessfulBuildRemovesItsRecoveryDataWithoutTouchingOtherResDbData()
        {
            var completedGeneration = Guid.NewGuid().ToString("D");
            CreateStagingGeneration(completedGeneration);
            CreateCheckpointAttempt(1);
            CreateCheckpointAttempt(2);
            var reports = Path.Combine(resDbRoot, "reports");
            Directory.CreateDirectory(reports);
            File.WriteAllText(Path.Combine(reports, "keep.txt"), "keep");

            UnityResDBBuildRetention.CleanupCompletedBuild(
                settings,
                completedGeneration,
                checkpointRoot,
                resDbRoot);

            Assert.That(GetStagingGenerations(), Is.Empty);
            Assert.That(GetCheckpointAttemptNumbers(), Is.Empty);
            Assert.That(File.Exists(Path.Combine(reports, "keep.txt")), Is.True);
        }

        private void CreateStagingGeneration(string generation)
        {
            var directory = Path.Combine(resDbRoot, "staging", "producer", generation);
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "state.txt"), generation);
        }

        private void CreateCheckpointAttempt(long number)
        {
            var directory = Path.Combine(
                checkpointRoot,
                "attempt-" + number.ToString("D16") + "-" + Guid.NewGuid().ToString("D"));
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "checkpoint.txt"), number.ToString());
        }

        private string[] GetStagingGenerations()
        {
            var root = Path.Combine(resDbRoot, "staging", "producer");
            return Directory.Exists(root)
                ? Directory.EnumerateDirectories(root)
                    .Select(Path.GetFileName)
                    .OrderBy(value => value, StringComparer.Ordinal)
                    .ToArray()
                : Array.Empty<string>();
        }

        private long[] GetCheckpointAttemptNumbers()
        {
            return Directory.Exists(checkpointRoot)
                ? Directory.EnumerateDirectories(checkpointRoot, "attempt-*")
                    .Select(path => long.Parse(Path.GetFileName(path).Substring(8, 16)))
                    .OrderBy(value => value)
                    .ToArray()
                : Array.Empty<long>();
        }
    }
}
