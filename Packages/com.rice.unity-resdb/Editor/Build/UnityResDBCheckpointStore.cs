using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBCheckpointRestore
    {
        public UnityResDBCheckpointRestore(
            UnityResDBBuildEpoch epoch,
            UnityResDBCheckpointReplayState replayState,
            long attemptNumber,
            string buildId,
            long revision)
        {
            Epoch = epoch;
            ReplayState = replayState;
            AttemptNumber = attemptNumber;
            BuildId = buildId;
            Revision = revision;
        }

        public UnityResDBBuildEpoch Epoch { get; }

        public UnityResDBCheckpointReplayState ReplayState { get; }

        public long AttemptNumber { get; }

        public string BuildId { get; }

        public long Revision { get; }
    }

    internal sealed class UnityResDBCheckpointStore
    {
        private const string CheckpointDirectoryName = "static-snapshot-v2";

        private static readonly Regex AttemptNamePattern = new Regex(
            @"^attempt-(?<number>[0-9]{16})-(?<build>[0-9a-f-]{36})$",
            RegexOptions.CultureInvariant);
        private static readonly Regex DescriptorNamePattern = new Regex(
            @"^(?<revision>[0-9]{16})\.checkpoint\.json$",
            RegexOptions.CultureInvariant);
        private static readonly Regex RevisionFilePattern = new Regex(
            @"^(?<revision>[0-9]{16})\.(records\.jsonl|checkpoint\.json)$",
            RegexOptions.CultureInvariant);

        private readonly UnityResDBSettings settings;

        private string activeAttemptDirectory;
        private long activeAttemptNumber;
        private string activeBuildId;
        private UnityResDBBuildEpoch activeEpoch;
        private UnityResDBCheckpointReplayState activeReplayState;
        private string previousDescriptorSha256;
        private long nextRevision;

        public UnityResDBCheckpointStore(UnityResDBSettings settings, string checkpointRoot = null)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            var allowedRoot = Path.GetFullPath(Path.Combine(
                settings.ProjectRoot,
                "Library",
                "ResDB",
                "checkpoints"));
            CheckpointRoot = Path.GetFullPath(
                checkpointRoot ?? Path.Combine(allowedRoot, CheckpointDirectoryName));
            RequirePathUnderOrEqual(CheckpointRoot, allowedRoot, "checkpoint root");
            RequireNoReparsePointsBelow(
                CheckpointRoot,
                settings.ProjectRoot,
                "checkpoint root");
        }

        public string CheckpointRoot { get; }

        public string ActiveAttemptDirectory => activeAttemptDirectory;

        public string ActiveBuildId => activeBuildId;

        public long ActiveRevision { get; private set; }

        public UnityResDBCheckpointReplayState ActiveReplayState => activeReplayState;

        public string LastLoadError { get; private set; }

        public bool HasCheckpointData
        {
            get
            {
                try
                {
                    return Directory.Exists(CheckpointRoot) &&
                        Directory.EnumerateDirectories(CheckpointRoot, "attempt-*", SearchOption.TopDirectoryOnly)
                            .Any();
                }
                catch (IOException)
                {
                    return true;
                }
                catch (UnauthorizedAccessException)
                {
                    return true;
                }
            }
        }

        public static string GetDefaultCheckpointRoot(string projectRoot)
        {
            return Path.GetFullPath(Path.Combine(
                projectRoot,
                "Library",
                "ResDB",
                "checkpoints",
                CheckpointDirectoryName));
        }

        public static bool HasDefaultCheckpointData(string projectRoot)
        {
            var root = GetDefaultCheckpointRoot(projectRoot);
            RequireNoReparsePointsBelow(root, projectRoot, "checkpoint root");
            try
            {
                return Directory.Exists(root) &&
                    Directory.EnumerateDirectories(root, "attempt-*", SearchOption.TopDirectoryOnly)
                        .Any();
            }
            catch (IOException)
            {
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return true;
            }
        }

        public void StartNewAttempt(UnityResDBBuildEpoch epoch)
        {
            ValidateEpochIdentity(epoch);
            RequireNoReparsePointsBelow(
                CheckpointRoot,
                settings.ProjectRoot,
                "checkpoint root");
            Directory.CreateDirectory(CheckpointRoot);
            RequireNoReparsePointsBelow(
                CheckpointRoot,
                settings.ProjectRoot,
                "checkpoint root");
            activeAttemptNumber = FindNextAttemptNumber();
            activeBuildId = Guid.NewGuid().ToString("D").ToLowerInvariant();
            activeAttemptDirectory = Path.Combine(
                CheckpointRoot,
                FormatAttemptName(activeAttemptNumber, activeBuildId));
            RequirePathUnder(activeAttemptDirectory, CheckpointRoot, "attempt directory");
            Directory.CreateDirectory(activeAttemptDirectory);
            RequireNoReparsePointsBelow(
                activeAttemptDirectory,
                settings.ProjectRoot,
                "attempt directory");
            activeEpoch = epoch;
            activeReplayState = new UnityResDBCheckpointReplayState();
            previousDescriptorSha256 = string.Empty;
            ActiveRevision = 0;
            nextRevision = 1;
        }

        public void Commit(IReadOnlyList<UnityResDBCheckpointRecord> records)
        {
            if (activeReplayState == null || activeEpoch == null || activeAttemptDirectory == null)
            {
                throw new InvalidOperationException("No checkpoint attempt is active.");
            }

            records = records ?? Array.Empty<UnityResDBCheckpointRecord>();
            foreach (var record in records)
            {
                if (record == null)
                {
                    throw new InvalidDataException("Checkpoint record batch contains null.");
                }
            }

            var revision = nextRevision;
            var revisionText = revision.ToString("D16", CultureInfo.InvariantCulture);
            var recordsFileName = revisionText + ".records.jsonl";
            var descriptorFileName = revisionText + ".checkpoint.json";
            var recordsPath = Path.Combine(activeAttemptDirectory, recordsFileName);
            var descriptorPath = Path.Combine(activeAttemptDirectory, descriptorFileName);
            RequireNoReparsePointsBelow(
                activeAttemptDirectory,
                settings.ProjectRoot,
                "attempt directory");
            RequirePathUnder(recordsPath, activeAttemptDirectory, "records file");
            RequirePathUnder(descriptorPath, activeAttemptDirectory, "checkpoint descriptor");

            byte[] descriptorBytes = null;
            var recordsBytes = SerializeRecords(records);
            activeReplayState.ApplyTransaction(records, settings, () =>
            {
                WriteNewFileAtomically(recordsPath, recordsBytes);
                nextRevision = checked(revision + 1);

                var descriptor = new UnityResDBCheckpointDescriptor(
                    activeAttemptNumber,
                    activeBuildId,
                    activeEpoch,
                    revision,
                    previousDescriptorSha256,
                    recordsFileName,
                    records.Count,
                    recordsBytes.LongLength,
                    UnityResDBJson.Sha256Hex(recordsBytes),
                    activeReplayState.CreateSummaryObject());
                descriptorBytes = UnityResDBJson.Serialize(
                    descriptor.ToJsonObject(),
                    appendLf: true);
                WriteNewFileAtomically(descriptorPath, descriptorBytes);
            });

            previousDescriptorSha256 = UnityResDBJson.Sha256Hex(descriptorBytes);
            ActiveRevision = revision;
        }

        public bool TryRestoreLatest(out UnityResDBCheckpointRestore restore)
        {
            var session = BeginRestoreLatest();
            while (!session.IsComplete)
            {
                session.Step(TimeSpan.MaxValue, int.MaxValue);
            }

            restore = session.Restore;
            return restore != null;
        }

        public RestoreSession BeginRestoreLatest()
        {
            LastLoadError = null;
            return new RestoreSession(this);
        }

        private void AdoptLoadedAttempt(AttemptLocation attempt, LoadedAttempt loaded)
        {
            activeAttemptDirectory = attempt.Directory;
            activeAttemptNumber = attempt.Number;
            activeBuildId = attempt.BuildId;
            activeEpoch = loaded.Epoch;
            activeReplayState = loaded.ReplayState;
            previousDescriptorSha256 = loaded.DescriptorSha256;
            ActiveRevision = loaded.Revision;
            nextRevision = FindNextRevision(attempt.Directory);
        }

        private void ValidateEpochIdentity(UnityResDBBuildEpoch epoch)
        {
            if (epoch == null ||
                !string.Equals(epoch.ProjectId, settings.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(epoch.InstanceId, settings.InstanceId, StringComparison.Ordinal) ||
                !string.Equals(epoch.SettingsHash, settings.SettingsHash, StringComparison.Ordinal) ||
                !string.Equals(
                    epoch.PackageVersionValue,
                    UnityResDBBuildEpoch.PackageVersion,
                    StringComparison.Ordinal) ||
                epoch.KernelVersionValue != UnityResDBBuildEpoch.KernelVersion ||
                epoch.CheckpointSchemaVersionValue != UnityResDBBuildEpoch.CheckpointSchemaVersion)
            {
                throw new InvalidDataException(
                    "Checkpoint project identity, settings, package, or kernel version is incompatible.");
            }
        }

        private long FindNextAttemptNumber()
        {
            var maximum = 0L;
            foreach (var directory in Directory.EnumerateDirectories(
                CheckpointRoot,
                "attempt-*",
                SearchOption.TopDirectoryOnly))
            {
                if (TryParseAttemptDirectory(directory, out var attempt))
                {
                    maximum = Math.Max(maximum, attempt.Number);
                }
            }

            return checked(maximum + 1);
        }

        private static long FindNextRevision(string attemptDirectory)
        {
            var maximum = 0L;
            foreach (var path in Directory.EnumerateFiles(
                attemptDirectory,
                "*",
                SearchOption.TopDirectoryOnly))
            {
                var match = RevisionFilePattern.Match(Path.GetFileName(path));
                if (match.Success && long.TryParse(
                    match.Groups["revision"].Value,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var revision))
                {
                    maximum = Math.Max(maximum, revision);
                }
            }

            return checked(maximum + 1);
        }

        private static bool TryParseAttemptDirectory(string directory, out AttemptLocation attempt)
        {
            attempt = null;
            var match = AttemptNamePattern.Match(Path.GetFileName(directory));
            if (!match.Success || !long.TryParse(
                match.Groups["number"].Value,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var number) || number <= 0)
            {
                return false;
            }

            var buildId = match.Groups["build"].Value;
            if (!Guid.TryParseExact(buildId, "D", out var parsed) ||
                !string.Equals(parsed.ToString("D"), buildId, StringComparison.Ordinal))
            {
                return false;
            }

            attempt = new AttemptLocation(directory, number, buildId);
            return true;
        }

        private static string FormatAttemptName(long attemptNumber, string buildId)
        {
            return "attempt-" + attemptNumber.ToString("D16", CultureInfo.InvariantCulture) + "-" + buildId;
        }

        private static long ParseRevisionOrMax(string fileName)
        {
            var match = DescriptorNamePattern.Match(fileName);
            return match.Success && long.TryParse(
                match.Groups["revision"].Value,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var revision)
                ? revision
                : long.MaxValue;
        }

        private static byte[] SerializeRecords(IReadOnlyList<UnityResDBCheckpointRecord> records)
        {
            using (var stream = new MemoryStream())
            {
                foreach (var record in records)
                {
                    var bytes = UnityResDBJson.Serialize(record.ToJsonObject(), appendLf: true);
                    stream.Write(bytes, 0, bytes.Length);
                }

                return stream.ToArray();
            }
        }

        private static List<UnityResDBCheckpointRecord> ParseRecords(byte[] bytes)
        {
            var result = new List<UnityResDBCheckpointRecord>();
            if (bytes.Length == 0)
            {
                return result;
            }

            var lineStart = 0;
            for (var index = 0; index < bytes.Length; index++)
            {
                if (bytes[index] != (byte)'\n')
                {
                    continue;
                }

                var lineLength = index - lineStart;
                if (lineLength <= 0)
                {
                    throw new InvalidDataException("Checkpoint records contain an empty JSONL line.");
                }

                var line = new byte[lineLength];
                Buffer.BlockCopy(bytes, lineStart, line, 0, lineLength);
                var parsed = UnityResDBJson.Parse(line);
                if (!line.SequenceEqual(UnityResDBJson.Serialize(parsed)))
                {
                    throw new InvalidDataException("Checkpoint record is not canonical JSON.");
                }

                result.Add(UnityResDBCheckpointRecord.Parse(parsed));
                lineStart = index + 1;
            }

            if (lineStart != bytes.Length)
            {
                throw new InvalidDataException("Checkpoint JSONL must end with LF.");
            }

            return result;
        }

        private static void WriteNewFileAtomically(string finalPath, byte[] bytes)
        {
            if (File.Exists(finalPath))
            {
                throw new IOException("Checkpoint revision file already exists: " + finalPath);
            }

            var tempPath = Path.Combine(
                Path.GetDirectoryName(finalPath),
                UnityResDBAtomicFile.CreateTemporaryFileName());
            try
            {
                using (var stream = new FileStream(
                    tempPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    4096,
                    FileOptions.WriteThrough))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(flushToDisk: true);
                }

                File.Move(tempPath, finalPath);
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
        }

        private static void RequirePathUnder(string path, string root, string description)
        {
            var fullPath = Path.GetFullPath(path);
            var fullRoot = Path.GetFullPath(root).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            var comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            if (!fullPath.StartsWith(fullRoot + Path.DirectorySeparatorChar, comparison))
            {
                throw new InvalidDataException(description + " escapes its project-local root.");
            }
        }

        private static void RequirePathUnderOrEqual(string path, string root, string description)
        {
            var fullPath = Path.GetFullPath(path).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            var fullRoot = Path.GetFullPath(root).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            var comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            if (!string.Equals(fullPath, fullRoot, comparison) &&
                !fullPath.StartsWith(fullRoot + Path.DirectorySeparatorChar, comparison))
            {
                throw new InvalidDataException(description + " escapes Library/ResDB/checkpoints.");
            }
        }

        private static void RequireNoReparsePointsBelow(
            string path,
            string projectRoot,
            string description)
        {
            var fullPath = Path.GetFullPath(path).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            var fullProjectRoot = Path.GetFullPath(projectRoot).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            RequirePathUnderOrEqual(fullPath, fullProjectRoot, description);
            var relative = fullPath.Substring(fullProjectRoot.Length).TrimStart(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            var current = fullProjectRoot;
            foreach (var segment in relative.Split(new[]
            {
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar
            }, StringSplitOptions.RemoveEmptyEntries))
            {
                current = Path.Combine(current, segment);
                if ((Directory.Exists(current) || File.Exists(current)) &&
                    (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                {
                    throw new InvalidDataException(
                        description + " crosses a symbolic link or junction: " + current);
                }
            }
        }

        internal sealed class RestoreSession
        {
            private readonly List<AttemptLocation> attempts = new List<AttemptLocation>();
            private readonly UnityResDBCheckpointStore owner;

            private long acceptedRevision;
            private string acceptedDescriptorSha;
            private int attemptIndex = -1;
            private AttemptLocation currentAttempt;
            private string[] descriptorPaths;
            private int descriptorIndex;
            private UnityResDBBuildEpoch epoch;
            private string expectedPreviousSha;
            private UnityResDBCheckpointReplayState replayState;

            public RestoreSession(UnityResDBCheckpointStore owner)
            {
                this.owner = owner;
                RequireNoReparsePointsBelow(
                    owner.CheckpointRoot,
                    owner.settings.ProjectRoot,
                    "checkpoint root");
                if (!Directory.Exists(owner.CheckpointRoot))
                {
                    IsComplete = true;
                    return;
                }

                try
                {
                    foreach (var directory in Directory.EnumerateDirectories(
                        owner.CheckpointRoot,
                        "attempt-*",
                        SearchOption.TopDirectoryOnly))
                    {
                        if (TryParseAttemptDirectory(directory, out var attempt))
                        {
                            attempts.Add(attempt);
                        }
                    }

                    attempts.Sort((left, right) => right.Number.CompareTo(left.Number));
                }
                catch (Exception exception) when (
                    exception is IOException || exception is UnauthorizedAccessException)
                {
                    owner.LastLoadError = exception.Message;
                    IsComplete = true;
                }
            }

            public bool IsComplete { get; private set; }

            public UnityResDBCheckpointRestore Restore { get; private set; }

            public bool Step(TimeSpan budget, int maxRevisions = 1)
            {
                if (budget < TimeSpan.Zero)
                {
                    throw new ArgumentOutOfRangeException(nameof(budget));
                }

                if (maxRevisions <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(maxRevisions));
                }

                if (IsComplete)
                {
                    return true;
                }

                var stopwatch = Stopwatch.StartNew();
                var operations = 0;
                do
                {
                    if (currentAttempt == null)
                    {
                        if (!BeginNextAttempt())
                        {
                            IsComplete = true;
                            return true;
                        }

                        if (descriptorPaths.Length == 0)
                        {
                            currentAttempt = null;
                            operations++;
                            continue;
                        }
                    }

                    if (descriptorIndex < descriptorPaths.Length)
                    {
                        ProcessDescriptor(descriptorPaths[descriptorIndex++]);
                        operations++;
                        continue;
                    }

                    if (acceptedRevision > 0)
                    {
                        var loaded = new LoadedAttempt(
                            epoch,
                            replayState,
                            acceptedRevision,
                            acceptedDescriptorSha);
                        owner.AdoptLoadedAttempt(currentAttempt, loaded);
                        Restore = new UnityResDBCheckpointRestore(
                            epoch,
                            replayState,
                            currentAttempt.Number,
                            currentAttempt.BuildId,
                            acceptedRevision);
                        IsComplete = true;
                        return true;
                    }

                    currentAttempt = null;
                    descriptorPaths = null;
                    operations++;
                }
                while (operations < maxRevisions && stopwatch.Elapsed < budget);

                return false;
            }

            private bool BeginNextAttempt()
            {
                attemptIndex++;
                if (attemptIndex >= attempts.Count)
                {
                    return false;
                }

                currentAttempt = attempts[attemptIndex];
                RequireNoReparsePointsBelow(
                    currentAttempt.Directory,
                    owner.settings.ProjectRoot,
                    "attempt directory");
                replayState = new UnityResDBCheckpointReplayState();
                epoch = null;
                expectedPreviousSha = string.Empty;
                acceptedRevision = 0;
                acceptedDescriptorSha = string.Empty;
                descriptorIndex = 0;
                try
                {
                    descriptorPaths = Directory.EnumerateFiles(
                            currentAttempt.Directory,
                            "*.checkpoint.json",
                            SearchOption.TopDirectoryOnly)
                        .OrderBy(path => ParseRevisionOrMax(Path.GetFileName(path)))
                        .ToArray();
                }
                catch (Exception exception) when (
                    exception is IOException || exception is UnauthorizedAccessException)
                {
                    owner.LastLoadError = exception.Message;
                    descriptorPaths = Array.Empty<string>();
                }

                return true;
            }

            private void ProcessDescriptor(string descriptorPath)
            {
                try
                {
                    var descriptorName = Path.GetFileName(descriptorPath);
                    var nameMatch = DescriptorNamePattern.Match(descriptorName);
                    if (!nameMatch.Success)
                    {
                        return;
                    }

                    var nameRevision = long.Parse(
                        nameMatch.Groups["revision"].Value,
                        CultureInfo.InvariantCulture);
                    var descriptorBytes = File.ReadAllBytes(descriptorPath);
                    var parsedRoot = UnityResDBJson.RequireObject(
                        UnityResDBJson.Parse(descriptorBytes),
                        "checkpoint");
                    if (!descriptorBytes.SequenceEqual(
                        UnityResDBJson.Serialize(parsedRoot, appendLf: true)))
                    {
                        throw new InvalidDataException("Checkpoint descriptor is not canonical JSON.");
                    }

                    var descriptor = UnityResDBCheckpointDescriptor.Parse(parsedRoot);
                    if (descriptor.AttemptNumber != currentAttempt.Number ||
                        !string.Equals(
                            descriptor.BuildId,
                            currentAttempt.BuildId,
                            StringComparison.Ordinal) ||
                        descriptor.Revision != nameRevision ||
                        descriptor.Revision <= acceptedRevision ||
                        !string.Equals(
                            descriptor.PreviousCheckpointSha256,
                            expectedPreviousSha,
                            StringComparison.Ordinal))
                    {
                        return;
                    }

                    owner.ValidateEpochIdentity(descriptor.Epoch);
                    if (epoch != null && !epoch.Equals(descriptor.Epoch))
                    {
                        return;
                    }

                    var expectedRecordsName = descriptor.Revision.ToString(
                        "D16",
                        CultureInfo.InvariantCulture) + ".records.jsonl";
                    if (!string.Equals(
                        descriptor.RecordsFileName,
                        expectedRecordsName,
                        StringComparison.Ordinal))
                    {
                        throw new InvalidDataException("Checkpoint records filename is invalid.");
                    }

                    var recordsPath = Path.Combine(
                        currentAttempt.Directory,
                        descriptor.RecordsFileName);
                    RequirePathUnder(
                        recordsPath,
                        currentAttempt.Directory,
                        "checkpoint records file");
                    var recordsBytes = File.ReadAllBytes(recordsPath);
                    if (recordsBytes.LongLength != descriptor.RecordsByteCount ||
                        !string.Equals(
                            UnityResDBJson.Sha256Hex(recordsBytes),
                            descriptor.RecordsSha256,
                            StringComparison.Ordinal))
                    {
                        throw new InvalidDataException(
                            "Checkpoint records checksum or byte count is invalid.");
                    }

                    var records = ParseRecords(recordsBytes);
                    if (records.Count != descriptor.RecordCount)
                    {
                        throw new InvalidDataException("Checkpoint records count is invalid.");
                    }

                    replayState.ApplyTransaction(records, owner.settings, () =>
                    {
                        replayState.ValidateSummary(descriptor.State);
                    });
                    epoch = descriptor.Epoch;
                    expectedPreviousSha = UnityResDBJson.Sha256Hex(descriptorBytes);
                    acceptedDescriptorSha = expectedPreviousSha;
                    acceptedRevision = descriptor.Revision;
                }
                catch (Exception exception) when (
                    exception is IOException ||
                    exception is UnauthorizedAccessException ||
                    exception is InvalidDataException ||
                    exception is DecoderFallbackException ||
                    exception is OverflowException ||
                    exception is FormatException)
                {
                    owner.LastLoadError = exception.Message;
                }
            }
        }

        private sealed class AttemptLocation
        {
            public AttemptLocation(string directory, long number, string buildId)
            {
                Directory = directory;
                Number = number;
                BuildId = buildId;
            }

            public string Directory { get; }

            public long Number { get; }

            public string BuildId { get; }
        }

        private sealed class LoadedAttempt
        {
            public LoadedAttempt(
                UnityResDBBuildEpoch epoch,
                UnityResDBCheckpointReplayState replayState,
                long revision,
                string descriptorSha256)
            {
                Epoch = epoch;
                ReplayState = replayState;
                Revision = revision;
                DescriptorSha256 = descriptorSha256;
            }

            public UnityResDBBuildEpoch Epoch { get; }

            public UnityResDBCheckpointReplayState ReplayState { get; }

            public long Revision { get; }

            public string DescriptorSha256 { get; }
        }
    }

    internal sealed class UnityResDBCheckpointDescriptor
    {
        public UnityResDBCheckpointDescriptor(
            long attemptNumber,
            string buildId,
            UnityResDBBuildEpoch epoch,
            long revision,
            string previousCheckpointSha256,
            string recordsFileName,
            int recordCount,
            long recordsByteCount,
            string recordsSha256,
            object state)
        {
            AttemptNumber = attemptNumber;
            BuildId = buildId;
            Epoch = epoch;
            Revision = revision;
            PreviousCheckpointSha256 = previousCheckpointSha256;
            RecordsFileName = recordsFileName;
            RecordCount = recordCount;
            RecordsByteCount = recordsByteCount;
            RecordsSha256 = recordsSha256;
            State = state;
        }

        public long AttemptNumber { get; }

        public string BuildId { get; }

        public UnityResDBBuildEpoch Epoch { get; }

        public long Revision { get; }

        public string PreviousCheckpointSha256 { get; }

        public string RecordsFileName { get; }

        public int RecordCount { get; }

        public long RecordsByteCount { get; }

        public string RecordsSha256 { get; }

        public object State { get; }

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("attempt_number", AttemptNumber),
                UnityResDBJson.Member("build_epoch", Epoch.ToJsonObject()),
                UnityResDBJson.Member("build_id", BuildId),
                UnityResDBJson.Member(
                    "checkpoint_schema_version",
                    UnityResDBBuildEpoch.CheckpointSchemaVersion),
                UnityResDBJson.Member("previous_checkpoint_sha256", PreviousCheckpointSha256),
                UnityResDBJson.Member(
                    "records",
                    UnityResDBJson.Object(
                        UnityResDBJson.Member("byte_count", RecordsByteCount),
                        UnityResDBJson.Member("file", RecordsFileName),
                        UnityResDBJson.Member("record_count", RecordCount),
                        UnityResDBJson.Member("sha256", RecordsSha256))),
                UnityResDBJson.Member("revision", Revision),
                UnityResDBJson.Member("state", State));
        }

        public static UnityResDBCheckpointDescriptor Parse(IDictionary<string, object> root)
        {
            const string context = "checkpoint";
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "attempt_number",
                "build_epoch",
                "build_id",
                "checkpoint_schema_version",
                "previous_checkpoint_sha256",
                "records",
                "revision",
                "state");
            var schemaVersion = RequirePositiveLong(root, "checkpoint_schema_version", context);
            if (schemaVersion != UnityResDBBuildEpoch.CheckpointSchemaVersion)
            {
                throw new InvalidDataException(
                    "Unsupported checkpoint_schema_version: " + schemaVersion + ".");
            }

            var buildId = UnityResDBJson.RequireString(root, "build_id", context);
            if (!Guid.TryParseExact(buildId, "D", out var parsedBuildId) ||
                !string.Equals(parsedBuildId.ToString("D"), buildId, StringComparison.Ordinal))
            {
                throw new InvalidDataException("checkpoint.build_id must be a lowercase UUID.");
            }

            const string recordsContext = "checkpoint.records";
            var records = UnityResDBJson.RequireObject(
                UnityResDBJson.RequireMember(root, "records", context),
                recordsContext);
            UnityResDBJson.RequireExactMembers(
                records,
                recordsContext,
                "byte_count",
                "file",
                "record_count",
                "sha256");
            var recordCountLong = UnityResDBJson.RequireInteger(records, "record_count", recordsContext);
            if (recordCountLong < 0 || recordCountLong > int.MaxValue)
            {
                throw new InvalidDataException("checkpoint.records.record_count is invalid.");
            }

            var byteCount = UnityResDBJson.RequireInteger(records, "byte_count", recordsContext);
            if (byteCount < 0)
            {
                throw new InvalidDataException("checkpoint.records.byte_count is invalid.");
            }

            return new UnityResDBCheckpointDescriptor(
                RequirePositiveLong(root, "attempt_number", context),
                buildId,
                UnityResDBBuildEpoch.Parse(UnityResDBJson.RequireMember(root, "build_epoch", context)),
                RequirePositiveLong(root, "revision", context),
                UnityResDBBuildEpoch.RequireSha256(
                    root,
                    "previous_checkpoint_sha256",
                    context,
                    allowEmpty: true),
                UnityResDBJson.RequireString(records, "file", recordsContext),
                (int)recordCountLong,
                byteCount,
                UnityResDBBuildEpoch.RequireSha256(records, "sha256", recordsContext),
                UnityResDBJson.RequireMember(root, "state", context));
        }

        private static long RequirePositiveLong(
            IDictionary<string, object> value,
            string name,
            string context)
        {
            var result = UnityResDBJson.RequireInteger(value, name, context);
            if (result <= 0)
            {
                throw new InvalidDataException(context + "." + name + " must be positive.");
            }

            return result;
        }
    }
}
