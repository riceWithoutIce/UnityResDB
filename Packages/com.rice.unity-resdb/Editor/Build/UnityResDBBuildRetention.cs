using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal static class UnityResDBBuildRetention
    {
        internal const int MaximumCheckpointAttempts = 2;

        private static readonly Regex AttemptNamePattern = new Regex(
            @"^attempt-(?<number>[0-9]{16})-(?<build>[0-9a-f-]{36})$",
            RegexOptions.CultureInvariant);

        public static void PruneForActiveAttempt(
            UnityResDBSettings settings,
            string activeGeneration,
            string checkpointRoot,
            string resDbRootOverride = null)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            activeGeneration = UnityResDBProtocol.RequireUuidV4(
                activeGeneration,
                nameof(activeGeneration));
            var resDbRoot = ResolveResDbRoot(settings, resDbRootOverride);
            PruneProducerStaging(settings.ProjectRoot, resDbRoot, activeGeneration);
            PruneCheckpointAttempts(
                settings.ProjectRoot,
                checkpointRoot,
                MaximumCheckpointAttempts);
        }

        public static void CleanupCompletedBuild(
            UnityResDBSettings settings,
            string completedGeneration,
            string checkpointRoot,
            string resDbRootOverride = null)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            completedGeneration = UnityResDBProtocol.RequireUuidV4(
                completedGeneration,
                nameof(completedGeneration));
            var resDbRoot = ResolveResDbRoot(settings, resDbRootOverride);
            var generationPath = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(resDbRoot, "staging", "producer", completedGeneration),
                "completed producer staging generation");
            DeleteTreeIfExists(
                settings.ProjectRoot,
                generationPath,
                "completed producer staging generation");
            PruneCheckpointAttempts(settings.ProjectRoot, checkpointRoot, keepCount: 0);
        }

        private static void PruneProducerStaging(
            string projectRoot,
            string resDbRoot,
            string activeGeneration)
        {
            var root = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(resDbRoot, "staging", "producer"),
                "producer staging root");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                root,
                projectRoot,
                "producer staging root");
            if (!Directory.Exists(root))
            {
                return;
            }

            foreach (var entry in Directory.EnumerateFileSystemEntries(root))
            {
                if (!Directory.Exists(entry))
                {
                    throw new InvalidDataException(
                        "Producer staging root contains an unexpected file: " + entry);
                }

                var name = Path.GetFileName(entry);
                UnityResDBProtocol.RequireUuidV4(name, "producer staging generation");
                if (!string.Equals(name, activeGeneration, StringComparison.Ordinal))
                {
                    DeleteTree(projectRoot, entry, "stale producer staging generation");
                }
            }
        }

        private static void PruneCheckpointAttempts(
            string projectRoot,
            string checkpointRoot,
            int keepCount)
        {
            if (string.IsNullOrWhiteSpace(checkpointRoot))
            {
                throw new ArgumentException("Checkpoint root is required.", nameof(checkpointRoot));
            }

            if (keepCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(keepCount));
            }

            checkpointRoot = Path.GetFullPath(checkpointRoot);
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                checkpointRoot,
                projectRoot,
                "checkpoint retention root");
            if (!Directory.Exists(checkpointRoot))
            {
                return;
            }

            var attempts = new List<CheckpointAttempt>();
            foreach (var directory in Directory.EnumerateDirectories(
                checkpointRoot,
                "attempt-*",
                SearchOption.TopDirectoryOnly))
            {
                attempts.Add(ParseAttempt(directory));
            }

            foreach (var attempt in attempts
                .OrderByDescending(value => value.Number)
                .Skip(keepCount))
            {
                DeleteTree(projectRoot, attempt.Path, "stale checkpoint attempt");
            }
        }

        private static CheckpointAttempt ParseAttempt(string path)
        {
            var match = AttemptNamePattern.Match(Path.GetFileName(path));
            if (!match.Success || !long.TryParse(
                    match.Groups["number"].Value,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var number) ||
                number <= 0)
            {
                throw new InvalidDataException("Checkpoint attempt name is invalid: " + path);
            }

            var buildId = match.Groups["build"].Value;
            if (!Guid.TryParseExact(buildId, "D", out var parsed) ||
                !string.Equals(parsed.ToString("D"), buildId, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Checkpoint attempt build id is invalid: " + path);
            }

            return new CheckpointAttempt(path, number);
        }

        private static void DeleteTreeIfExists(
            string projectRoot,
            string path,
            string description)
        {
            if (Directory.Exists(path))
            {
                DeleteTree(projectRoot, path, description);
            }
        }

        private static void DeleteTree(string projectRoot, string path, string description)
        {
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(path, projectRoot, description);
            var attributes = File.GetAttributes(path);
            if ((attributes & FileAttributes.ReparsePoint) != 0 ||
                (attributes & FileAttributes.Directory) == 0)
            {
                throw new InvalidDataException(
                    description + " is not a regular project-local directory: " + path);
            }

            foreach (var entry in Directory.EnumerateFileSystemEntries(path))
            {
                var entryAttributes = File.GetAttributes(entry);
                if ((entryAttributes & FileAttributes.ReparsePoint) != 0)
                {
                    throw new InvalidDataException(
                        description + " contains a symbolic link or junction: " + entry);
                }

                if ((entryAttributes & FileAttributes.Directory) != 0)
                {
                    DeleteTree(projectRoot, entry, description);
                }
                else
                {
                    File.Delete(entry);
                }
            }

            Directory.Delete(path, recursive: false);
        }

        private static string ResolveResDbRoot(
            UnityResDBSettings settings,
            string resDbRootOverride)
        {
            var defaultRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(settings.ProjectRoot);
            return resDbRootOverride == null
                ? defaultRoot
                : UnityResDBAtomicFile.RequireUnderOrEqual(
                    defaultRoot,
                    resDbRootOverride,
                    "ResDB retention test override");
        }

        private sealed class CheckpointAttempt
        {
            public CheckpointAttempt(string path, long number)
            {
                Path = path;
                Number = number;
            }

            public string Path { get; }

            public long Number { get; }
        }
    }
}
