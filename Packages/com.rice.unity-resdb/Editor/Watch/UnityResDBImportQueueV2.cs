#nullable disable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal enum UnityResDBCaptureOutcome
    {
        Recorded,
        Ignored,
        NotEnabled,
        Failed
    }

    internal sealed class UnityResDBFormalCaptureBinding
    {
        public UnityResDBFormalCaptureBinding(
            string projectRoot,
            string projectId,
            string instanceId,
            string settingsHash,
            IEnumerable<string> roots,
            IEnumerable<string> excludes)
        {
            ProjectRoot = Path.GetFullPath(projectRoot ??
                throw new ArgumentNullException(nameof(projectRoot))).TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar);
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            InstanceId = UnityResDBProtocol.RequireSha256(instanceId, nameof(instanceId));
            SettingsHash = UnityResDBProtocol.RequireSha256(settingsHash, nameof(settingsHash));
            Roots = Freeze(roots, nameof(roots), true);
            Excludes = Freeze(excludes, nameof(excludes), false);
            UnityResDBCoverageExclusion.RequireRulesWithinRoots(
                Excludes,
                Roots,
                nameof(excludes));
        }

        public string ProjectRoot { get; }
        public string ProjectId { get; }
        public string InstanceId { get; }
        public string SettingsHash { get; }
        public IReadOnlyList<string> Roots { get; }
        public IReadOnlyList<string> Excludes { get; }

        public static UnityResDBFormalCaptureBinding FromSettings(
            UnityResDBProjectBindingSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            settings.RequireFormalProducerProtocol();
            return new UnityResDBFormalCaptureBinding(
                settings.ProjectRoot,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                settings.Roots,
                settings.Excludes);
        }

        private static IReadOnlyList<string> Freeze(
            IEnumerable<string> values,
            string name,
            bool requireNonEmpty)
        {
            if (values == null) throw new ArgumentNullException(name);
            var result = values.ToArray();
            if (requireNonEmpty && result.Length == 0 ||
                result.Any(value => string.IsNullOrEmpty(value) ||
                    value != value.Normalize(NormalizationForm.FormC)) ||
                !result.SequenceEqual(result.OrderBy(value => value, StringComparer.Ordinal)) ||
                result.Distinct(StringComparer.Ordinal).Count() != result.Length)
            {
                throw new InvalidDataException(
                    name + " must contain sorted, unique canonical values.");
            }
            return Array.AsReadOnly(result);
        }
    }

    internal sealed class UnityResDBFormalCaptureResult
    {
        public UnityResDBFormalCaptureResult(
            UnityResDBCaptureOutcome outcome,
            string reason,
            long? observationSequence)
        {
            if (outcome == UnityResDBCaptureOutcome.Recorded !=
                    observationSequence.HasValue ||
                observationSequence.HasValue && observationSequence.Value <= 0 ||
                string.IsNullOrEmpty(reason))
            {
                throw new InvalidDataException("Formal capture result is inconsistent.");
            }
            Outcome = outcome;
            Reason = reason;
            ObservationSequence = observationSequence;
        }

        public UnityResDBCaptureOutcome Outcome { get; }
        public string Reason { get; }
        public long? ObservationSequence { get; }
    }

    internal static class UnityResDBFormalImportCapture
    {
        private static readonly object Sync = new object();
        private static readonly Dictionary<string, CachedAdmission> Entries =
            new Dictionary<string, CachedAdmission>(
                Path.DirectorySeparatorChar == '\\'
                    ? StringComparer.OrdinalIgnoreCase
                    : StringComparer.Ordinal);

        public static UnityResDBFormalCaptureResult Record(
            UnityResDBFormalCaptureBinding binding,
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths,
            string resDbRootOverride = null,
            Action recordedNotifier = null)
        {
            if (binding == null) throw new ArgumentNullException(nameof(binding));
            var paths = new UnityResDBExternalControlPaths(
                binding.ProjectRoot,
                resDbRootOverride);
            if (!File.Exists(UnityResDBAtomicFile.GetFileSystemPath(
                    paths.ConfigurationPath)))
            {
                return Result(
                    UnityResDBCaptureOutcome.NotEnabled,
                    "project_not_initialized");
            }

            UnityResDBExternalProjectConfiguration configuration;
            UnityResDBCaptureOutcome outcome;
            string reason;
            if (!TryResolve(binding, paths, out configuration, out outcome, out reason))
            {
                return Result(outcome, reason);
            }

            try
            {
                var writerConfiguration = new UnityResDBImportQueueV2Configuration(
                    binding.ProjectRoot,
                    paths.ResDbRoot,
                    configuration.ProjectId,
                    configuration.InstanceId,
                    configuration.ConfigurationHash,
                    configuration.Roots,
                    configuration.Excludes);
                var sequence = new UnityResDBImportQueueV2(writerConfiguration).Append(
                    importedAssets,
                    deletedAssets,
                    movedAssets,
                    movedFromAssetPaths);
                if (sequence == 0)
                {
                    return Result(
                        UnityResDBCaptureOutcome.Ignored,
                        "no_relevant_in_scope_change");
                }
                try
                {
                    recordedNotifier?.Invoke();
                }
                catch
                {
                    // The durable observation is authoritative. A best-effort
                    // wakeup failure cannot relabel an already committed record.
                }
                return new UnityResDBFormalCaptureResult(
                    UnityResDBCaptureOutcome.Recorded,
                    "observation_committed",
                    sequence);
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is OverflowException ||
                exception is ArgumentException)
            {
                return Result(
                    UnityResDBCaptureOutcome.Failed,
                    "queue_persistence_failed:" + exception.GetType().Name);
            }
        }

        private static bool TryResolve(
            UnityResDBFormalCaptureBinding binding,
            UnityResDBExternalControlPaths paths,
            out UnityResDBExternalProjectConfiguration configuration,
            out UnityResDBCaptureOutcome outcome,
            out string reason)
        {
            try
            {
                var bytes = UnityResDBExternalControlProtocol.ReadBoundedCanonicalFile(
                    paths.ConfigurationPath,
                    binding.ProjectRoot,
                    "formal project binding");
                var recordSha256 = UnityResDBJson.Sha256Hex(bytes);
                var settingsKey = binding.ProjectId + ":" + binding.InstanceId + ":" +
                    binding.SettingsHash;
                CachedAdmission cached;
                lock (Sync)
                {
                    Entries.TryGetValue(paths.ResDbRoot, out cached);
                }
                if (cached == null || cached.RecordSha256 != recordSha256 ||
                    cached.SettingsKey != settingsKey)
                {
                    configuration =
                        UnityResDBExternalProjectConfiguration.ParseCanonical(bytes);
                    cached = new CachedAdmission(
                        settingsKey,
                        recordSha256,
                        configuration);
                    lock (Sync)
                    {
                        Entries[paths.ResDbRoot] = cached;
                    }
                }
                else
                {
                    configuration = cached.Configuration;
                }

                if (!configuration.IsFormalBinding)
                {
                    outcome = UnityResDBCaptureOutcome.NotEnabled;
                    reason = "formal_binding_not_initialized";
                    return false;
                }
                if (!configuration.MatchesSettings(
                        binding.ProjectId,
                        binding.InstanceId,
                        binding.SettingsHash,
                        binding.Roots,
                        binding.Excludes) ||
                    !configuration.MatchesProject(
                        binding.ProjectRoot,
                        configuration.UnityVersion))
                {
                    outcome = UnityResDBCaptureOutcome.Failed;
                    reason = "binding_or_settings_mismatch";
                    return false;
                }
                if (configuration.CaptureEnabled != true)
                {
                    outcome = UnityResDBCaptureOutcome.NotEnabled;
                    reason = "capture_disabled";
                    return false;
                }

                outcome = UnityResDBCaptureOutcome.Recorded;
                reason = null;
                return true;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is OverflowException ||
                exception is ArgumentException)
            {
                configuration = null;
                outcome = UnityResDBCaptureOutcome.Failed;
                reason = "binding_invalid:" + exception.GetType().Name;
                return false;
            }
        }

        private static UnityResDBFormalCaptureResult Result(
            UnityResDBCaptureOutcome outcome,
            string reason)
        {
            return new UnityResDBFormalCaptureResult(outcome, reason, null);
        }

        internal static void ClearForTests()
        {
            lock (Sync)
            {
                Entries.Clear();
            }
        }

        internal static void Invalidate(string resDbRoot)
        {
            if (string.IsNullOrWhiteSpace(resDbRoot))
            {
                throw new ArgumentException(
                    "Unity ResDB root is required.",
                    nameof(resDbRoot));
            }
            lock (Sync)
            {
                Entries.Remove(resDbRoot);
            }
        }

        private sealed class CachedAdmission
        {
            public CachedAdmission(
                string settingsKey,
                string recordSha256,
                UnityResDBExternalProjectConfiguration configuration)
            {
                SettingsKey = settingsKey;
                RecordSha256 = recordSha256;
                Configuration = configuration;
            }

            public string SettingsKey { get; }
            public string RecordSha256 { get; }
            public UnityResDBExternalProjectConfiguration Configuration { get; }
        }
    }

    internal sealed class UnityResDBImportQueueV2Configuration
    {
        public UnityResDBImportQueueV2Configuration(
            string projectRoot,
            string resDbRoot,
            string projectId,
            string instanceId,
            string configurationHash,
            IEnumerable<string> roots,
            IEnumerable<string> excludes)
        {
            if (string.IsNullOrWhiteSpace(projectRoot))
            {
                throw new ArgumentException("Unity project root is required.", nameof(projectRoot));
            }

            ProjectRoot = Path.GetFullPath(projectRoot).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            ResDbRoot = UnityResDBAtomicFile.RequireUnderOrEqual(
                UnityResDBAtomicFile.GetDefaultResDbRoot(ProjectRoot),
                resDbRoot,
                "v2 import queue root");
            ProjectId = RequireUuidV4(projectId, nameof(projectId));
            InstanceId = RequireSha256(instanceId, nameof(instanceId));
            ConfigurationHash = RequireSha256(configurationHash, nameof(configurationHash));
            Roots = FreezeSorted(roots, nameof(roots), requireNonEmpty: true);
            Excludes = FreezeSorted(excludes, nameof(excludes), requireNonEmpty: false);
            UnityResDBCoverageExclusion.RequireRulesWithinRoots(
                Excludes,
                Roots,
                nameof(excludes));
        }

        public string ProjectRoot { get; }

        public string ResDbRoot { get; }

        public string ProjectId { get; }

        public string InstanceId { get; }

        public string ConfigurationHash { get; }

        public IReadOnlyList<string> Roots { get; }

        public IReadOnlyList<string> Excludes { get; }

        private static string RequireUuidV4(string value, string name)
        {
            if (!Guid.TryParseExact(value, "D", out var parsed) ||
                !string.Equals(parsed.ToString("D"), value, StringComparison.Ordinal) ||
                value[14] != '4' || "89ab".IndexOf(value[19]) < 0)
            {
                throw new InvalidDataException(name + " must be a canonical UUIDv4.");
            }
            return value;
        }

        private static string RequireSha256(string value, string name)
        {
            if (value == null || value.Length != 64 ||
                value.Any(character => !((character >= '0' && character <= '9') ||
                    (character >= 'a' && character <= 'f'))))
            {
                throw new InvalidDataException(name + " must be a lowercase SHA-256 digest.");
            }
            return value;
        }

        private static IReadOnlyList<string> FreezeSorted(
            IEnumerable<string> values,
            string name,
            bool requireNonEmpty)
        {
            if (values == null) throw new ArgumentNullException(name);
            var result = values.ToArray();
            if (requireNonEmpty && result.Length == 0)
            {
                throw new InvalidDataException(name + " must not be empty.");
            }
            if (result.Any(value => string.IsNullOrEmpty(value) ||
                    value != value.Normalize(NormalizationForm.FormC)) ||
                !result.SequenceEqual(result.OrderBy(value => value, StringComparer.Ordinal)) ||
                result.Distinct(StringComparer.Ordinal).Count() != result.Length)
            {
                throw new InvalidDataException(name + " must be sorted, unique canonical strings.");
            }
            return Array.AsReadOnly(result);
        }
    }

    internal sealed class UnityResDBImportQueueV2
    {
        internal const string HeadSchema = "resdb-import-queue-head-v2";
        internal const string ObservationSchema = "resdb-import-observation-v2";
        private const int MaximumPaths = 4096;
        private const long MaximumSequence = 100000;
        private const int MaximumObservationBytes = 256 * 1024;

        private readonly UnityResDBImportQueueV2Configuration configuration;
        private readonly string resDbRoot;
        private readonly string root;
        private readonly string observations;
        private readonly string headPath;
        private readonly string lockPath;
        private readonly UnityResDBCoverageExclusionMatcher exclusions;

        public UnityResDBImportQueueV2(UnityResDBImportQueueV2Configuration configuration)
        {
            this.configuration = configuration ??
                throw new ArgumentNullException(nameof(configuration));
            exclusions = new UnityResDBCoverageExclusionMatcher(configuration.Excludes);
            resDbRoot = configuration.ResDbRoot;
            root = UnityResDBAtomicFile.RequireUnder(
                resDbRoot, Path.Combine(resDbRoot, "control", "import-queue-v2"),
                "v2 import queue root");
            observations = Path.Combine(root, "observations");
            headPath = Path.Combine(root, "head.json");
            lockPath = Path.Combine(root, "queue.lock");
        }

        public long Append(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            if (importedAssets == null || deletedAssets == null || movedAssets == null ||
                movedFromAssetPaths == null || movedAssets.Length != movedFromAssetPaths.Length ||
                (long)importedAssets.Length + deletedAssets.Length + movedAssets.Length > MaximumPaths)
            {
                throw new InvalidDataException("The v2 import observation exceeds its bounded envelope.");
            }
            var imported = new SortedSet<string>(StringComparer.Ordinal);
            var deleted = new SortedSet<string>(StringComparer.Ordinal);
            var moved = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var path in importedAssets)
            {
                var canonical = NormalizeCallbackPath(path);
                if (IsInScope(canonical)) imported.Add(canonical);
            }
            foreach (var path in deletedAssets)
            {
                var canonical = NormalizeCallbackPath(path);
                if (IsInScope(canonical)) deleted.Add(canonical);
            }
            for (var index = 0; index < movedAssets.Length; index++)
            {
                var from = NormalizeCallbackPath(movedFromAssetPaths[index]);
                var to = NormalizeCallbackPath(movedAssets[index]);
                if (from == to) throw new InvalidDataException("A v2 import move has no transition.");
                var fromOwned = IsInScope(from);
                var toOwned = IsInScope(to);
                if (fromOwned && toOwned) moved.Add(from + "\n" + to);
                else if (fromOwned) deleted.Add(from);
                else if (toOwned) imported.Add(to);
            }
            if (imported.Count + deleted.Count + moved.Count == 0) return 0;
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                root, configuration.ProjectRoot, "v2 import queue root");
            Directory.CreateDirectory(UnityResDBAtomicFile.GetFileSystemPath(root));
            Directory.CreateDirectory(UnityResDBAtomicFile.GetFileSystemPath(observations));
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                observations, configuration.ProjectRoot, "v2 import observations");

            using (AcquireLock())
            {
                RequireCurrentBinding();
                var highWatermark = ReadHead();
                if (highWatermark >= MaximumSequence)
                {
                    throw new InvalidDataException("The v2 import sequence exhausted its safe range.");
                }
                var sequence = highWatermark + 1;
                var moveValues = moved.Select(value =>
                    UnityResDBJson.OrderedObject(
                        UnityResDBJson.Member("from_path", value.Split('\n')[0]),
                        UnityResDBJson.Member("to_path", value.Split('\n')[1]))).ToArray();
                var observation = UnityResDBJson.OrderedObject(
                    UnityResDBJson.Member("schema", ObservationSchema),
                    UnityResDBJson.Member("project_id", configuration.ProjectId),
                    UnityResDBJson.Member("instance_id", configuration.InstanceId),
                    UnityResDBJson.Member("config_hash", configuration.ConfigurationHash),
                    UnityResDBJson.Member("sequence", sequence),
                    UnityResDBJson.Member("imported", UnityResDBJson.Array(imported)),
                    UnityResDBJson.Member("deleted", UnityResDBJson.Array(deleted)),
                    UnityResDBJson.Member("moved", moveValues));
                var observationPath = Path.Combine(
                    observations, sequence.ToString("D20") + ".json");
                var bytes = UnityResDBJson.Serialize(observation, appendLf: true);
                if (bytes.Length > MaximumObservationBytes)
                {
                    throw new InvalidDataException("The v2 import observation is oversized.");
                }
                UnityResDBAtomicFile.WriteNew(resDbRoot, observationPath, bytes);
                WriteHead(sequence, replaceExisting: File.Exists(headPath));
                return sequence;
            }
        }

        internal DevelopmentResetWindow AcquireDevelopmentResetWindow(
            UnityResDBImportQueueV2Configuration target,
            bool resetRequired,
            bool requireEmpty)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            if (!string.Equals(
                    configuration.ProjectRoot,
                    target.ProjectRoot,
                    StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(
                    configuration.ResDbRoot,
                    target.ResDbRoot,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(
                    "A development queue reset cannot cross its project-local root.");
            }

            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                root,
                configuration.ProjectRoot,
                "v2 import queue reset root");
            Directory.CreateDirectory(UnityResDBAtomicFile.GetFileSystemPath(root));
            Directory.CreateDirectory(UnityResDBAtomicFile.GetFileSystemPath(observations));
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                observations,
                configuration.ProjectRoot,
                "v2 import queue reset observations");

            var resetLock = AcquireResetLock();
            try
            {
                ValidateKnownResetLayout();
                if (requireEmpty)
                {
                    RequireEmptyResetState();
                }
                else if (resetRequired)
                {
                    ValidateOwnedResetState();
                }
                return new DevelopmentResetWindow(this, target, resetLock, resetRequired);
            }
            catch
            {
                resetLock.Dispose();
                throw;
            }
        }

        private void RequireCurrentBinding()
        {
            var configurationPath = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(resDbRoot, "control", "external-v1", "project.json"),
                "active v2 import queue binding");
            var bytes = UnityResDBExternalControlProtocol.ReadBoundedCanonicalFile(
                configurationPath,
                configuration.ProjectRoot,
                "active v2 import queue binding");
            var active = UnityResDBExternalProjectConfiguration.ParseCanonical(bytes);
            if (active.ProjectId != configuration.ProjectId ||
                active.InstanceId != configuration.InstanceId ||
                active.ConfigurationHash != configuration.ConfigurationHash ||
                active.IsFormalBinding && active.CaptureEnabled != true)
            {
                throw new InvalidDataException(
                    "The active project binding changed before the v2 queue commit.");
            }
        }

        private FileStream AcquireResetLock()
        {
            try
            {
                return new FileStream(
                    UnityResDBAtomicFile.GetFileSystemPath(lockPath),
                    FileMode.OpenOrCreate,
                    FileAccess.ReadWrite,
                    FileShare.None,
                    1,
                    FileOptions.WriteThrough);
            }
            catch (IOException exception)
            {
                throw new InvalidOperationException(
                    "An import queue reader or writer is active; development reset refused.",
                    exception);
            }
        }

        private void ValidateKnownResetLayout()
        {
            var allowed = new HashSet<string>(StringComparer.Ordinal)
            {
                "queue.lock",
                "head.json",
                "observations",
                "fences",
                "acknowledgements"
            };
            foreach (var entry in Directory.EnumerateFileSystemEntries(
                UnityResDBAtomicFile.GetFileSystemPath(root)))
            {
                UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                    entry,
                    configuration.ProjectRoot,
                    "v2 import queue reset entry");
                var name = Path.GetFileName(entry);
                if (!allowed.Contains(name))
                {
                    throw new InvalidDataException(
                        "The v2 import queue contains unknown reset state.");
                }
                var expectedDirectory = name == "observations" ||
                    name == "fences" || name == "acknowledgements";
                var fileSystemEntry = UnityResDBAtomicFile.GetFileSystemPath(entry);
                if (Directory.Exists(fileSystemEntry) != expectedDirectory ||
                    File.Exists(fileSystemEntry) == expectedDirectory)
                {
                    throw new InvalidDataException(
                        "The v2 import queue reset layout has an unexpected entry type.");
                }
            }
            foreach (var directory in new[]
            {
                observations,
                Path.Combine(root, "fences"),
                Path.Combine(root, "acknowledgements")
            })
            {
                if (!Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(directory)))
                {
                    continue;
                }
                UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                    directory,
                    configuration.ProjectRoot,
                    "v2 import queue reset directory");
                foreach (var entry in Directory.EnumerateFileSystemEntries(
                    UnityResDBAtomicFile.GetFileSystemPath(directory)))
                {
                    UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                        entry,
                        configuration.ProjectRoot,
                        "v2 import queue reset evidence");
                    if (Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(entry)))
                    {
                        throw new InvalidDataException(
                            "The v2 import queue reset directories may contain files only.");
                    }
                }
            }
        }

        private void RequireEmptyResetState()
        {
            if (File.Exists(UnityResDBAtomicFile.GetFileSystemPath(headPath)) ||
                HasFiles(observations) ||
                HasFiles(Path.Combine(root, "fences")) ||
                HasFiles(Path.Combine(root, "acknowledgements")))
            {
                throw new InvalidDataException(
                    "Generated queue state exists without an attributable active binding.");
            }
        }

        private void ValidateOwnedResetState()
        {
            if (!File.Exists(UnityResDBAtomicFile.GetFileSystemPath(headPath)))
            {
                if (HasFiles(observations) ||
                    HasFiles(Path.Combine(root, "fences")) ||
                    HasFiles(Path.Combine(root, "acknowledgements")))
                {
                    throw new InvalidDataException(
                        "The v2 import queue has effective state without its owned head.");
                }
                return;
            }

            var highWatermark = ReadHead();
            ValidateCanonicalHead(configuration, highWatermark);
            var observationDigests = new Dictionary<long, string>();
            for (long sequence = 1; sequence <= highWatermark; sequence++)
            {
                var path = Path.Combine(
                    observations,
                    sequence.ToString("D20") + ".json");
                observationDigests.Add(sequence, ValidateCanonicalObservation(path, sequence));
            }
            if (Directory.EnumerateFileSystemEntries(
                    UnityResDBAtomicFile.GetFileSystemPath(observations)).Any(path =>
                    !long.TryParse(Path.GetFileNameWithoutExtension(path), out var sequence) ||
                    sequence < 1 || sequence > highWatermark ||
                    Path.GetFileName(path) != sequence.ToString("D20") + ".json"))
            {
                throw new InvalidDataException(
                    "The v2 import queue has an unowned reset observation.");
            }
            ValidateCanonicalFences(highWatermark);
            ValidateCanonicalAcknowledgements(highWatermark, observationDigests);
        }

        private void ValidateCanonicalHead(
            UnityResDBImportQueueV2Configuration owner,
            long highWatermark)
        {
            var expected = UnityResDBJson.Serialize(
                UnityResDBJson.OrderedObject(
                    UnityResDBJson.Member("schema", HeadSchema),
                    UnityResDBJson.Member("project_id", owner.ProjectId),
                    UnityResDBJson.Member("instance_id", owner.InstanceId),
                    UnityResDBJson.Member("config_hash", owner.ConfigurationHash),
                    UnityResDBJson.Member("high_watermark", highWatermark)),
                appendLf: true);
            if (!ReadBoundedResetFile(headPath, 64 * 1024).SequenceEqual(expected))
            {
                throw new InvalidDataException(
                    "The v2 import queue head is not canonical owned reset state.");
            }
        }

        private string ValidateCanonicalObservation(string path, long expectedSequence)
        {
            var bytes = ReadBoundedResetFile(path, MaximumObservationBytes);
            var value = UnityResDBJson.RequireObject(
                UnityResDBJson.Parse(bytes),
                "v2 import reset observation");
            UnityResDBJson.RequireExactMembers(
                value,
                "v2 import reset observation",
                "schema", "project_id", "instance_id", "config_hash", "sequence",
                "imported", "deleted", "moved");
            var imported = UnityResDBJson.RequireStringArray(
                value, "imported", "v2 import reset observation");
            var deleted = UnityResDBJson.RequireStringArray(
                value, "deleted", "v2 import reset observation");
            var movedValues = UnityResDBJson.RequireArray(
                UnityResDBJson.RequireMember(value, "moved", "v2 import reset observation"),
                "v2 import reset observation.moved");
            var moved = new List<object>();
            foreach (var item in movedValues)
            {
                var move = UnityResDBJson.RequireObject(item, "v2 import reset move");
                UnityResDBJson.RequireExactMembers(
                    move, "v2 import reset move", "from_path", "to_path");
                moved.Add(UnityResDBJson.OrderedObject(
                    UnityResDBJson.Member("from_path", UnityResDBJson.RequireString(
                        move, "from_path", "v2 import reset move")),
                    UnityResDBJson.Member("to_path", UnityResDBJson.RequireString(
                        move, "to_path", "v2 import reset move"))));
            }
            var sequence = UnityResDBJson.RequireInteger(
                value, "sequence", "v2 import reset observation");
            var expected = UnityResDBJson.Serialize(
                UnityResDBJson.OrderedObject(
                    UnityResDBJson.Member("schema", ObservationSchema),
                    UnityResDBJson.Member("project_id", configuration.ProjectId),
                    UnityResDBJson.Member("instance_id", configuration.InstanceId),
                    UnityResDBJson.Member("config_hash", configuration.ConfigurationHash),
                    UnityResDBJson.Member("sequence", sequence),
                    UnityResDBJson.Member("imported", UnityResDBJson.Array(imported)),
                    UnityResDBJson.Member("deleted", UnityResDBJson.Array(deleted)),
                    UnityResDBJson.Member("moved", moved.ToArray())),
                appendLf: true);
            if (UnityResDBJson.RequireString(value, "schema", "v2 import reset observation") !=
                    ObservationSchema ||
                UnityResDBJson.RequireString(value, "project_id", "v2 import reset observation") !=
                    configuration.ProjectId ||
                UnityResDBJson.RequireString(value, "instance_id", "v2 import reset observation") !=
                    configuration.InstanceId ||
                UnityResDBJson.RequireString(value, "config_hash", "v2 import reset observation") !=
                    configuration.ConfigurationHash ||
                sequence != expectedSequence ||
                !bytes.SequenceEqual(expected))
            {
                throw new InvalidDataException(
                    "The v2 import observation is not canonical source-owned reset state.");
            }
            return UnityResDBJson.Sha256Hex(bytes);
        }

        private void ValidateCanonicalFences(long highWatermark)
        {
            var fences = Path.Combine(root, "fences");
            if (!Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(fences)))
            {
                return;
            }
            foreach (var path in Directory.EnumerateFiles(
                UnityResDBAtomicFile.GetFileSystemPath(fences)))
            {
                var bytes = ReadBoundedResetFile(path, 64 * 1024);
                var value = UnityResDBJson.RequireObject(
                    UnityResDBJson.Parse(bytes), "v2 import reset fence");
                UnityResDBJson.RequireExactMembers(
                    value, "v2 import reset fence", "schema", "job_id", "project_id",
                    "instance_id", "config_hash", "high_watermark", "head_sha256");
                var jobId = UnityResDBJson.RequireString(value, "job_id", "v2 import reset fence");
                var watermark = UnityResDBJson.RequireInteger(
                    value, "high_watermark", "v2 import reset fence");
                var headSha256 = UnityResDBProtocol.RequireSha256(
                    value, "head_sha256", "v2 import reset fence");
                var fencedHeadBytes = UnityResDBJson.Serialize(
                    UnityResDBJson.OrderedObject(
                        UnityResDBJson.Member("schema", HeadSchema),
                        UnityResDBJson.Member("project_id", configuration.ProjectId),
                        UnityResDBJson.Member("instance_id", configuration.InstanceId),
                        UnityResDBJson.Member("config_hash", configuration.ConfigurationHash),
                        UnityResDBJson.Member("high_watermark", watermark)),
                    appendLf: true);
                var expected = UnityResDBJson.Serialize(
                    UnityResDBJson.OrderedObject(
                        UnityResDBJson.Member("schema", "resdb-import-queue-fence-v2"),
                        UnityResDBJson.Member("job_id", jobId),
                        UnityResDBJson.Member("project_id", configuration.ProjectId),
                        UnityResDBJson.Member("instance_id", configuration.InstanceId),
                        UnityResDBJson.Member("config_hash", configuration.ConfigurationHash),
                        UnityResDBJson.Member("high_watermark", watermark),
                        UnityResDBJson.Member("head_sha256", headSha256)),
                    appendLf: true);
                if (UnityResDBJson.RequireString(value, "schema", "v2 import reset fence") !=
                        "resdb-import-queue-fence-v2" ||
                    UnityResDBJson.RequireString(value, "project_id", "v2 import reset fence") !=
                        configuration.ProjectId ||
                    UnityResDBJson.RequireString(value, "instance_id", "v2 import reset fence") !=
                        configuration.InstanceId ||
                    UnityResDBJson.RequireString(value, "config_hash", "v2 import reset fence") !=
                        configuration.ConfigurationHash ||
                    !IsJobId(jobId) || watermark < 0 || watermark > highWatermark ||
                    headSha256 != UnityResDBJson.Sha256Hex(fencedHeadBytes) ||
                    Path.GetFileName(path) != jobId + ".json" ||
                    !bytes.SequenceEqual(expected))
                {
                    throw new InvalidDataException(
                        "The v2 import fence is not canonical source-owned reset state.");
                }
            }
        }

        private void ValidateCanonicalAcknowledgements(
            long highWatermark,
            IDictionary<long, string> observationDigests)
        {
            var acknowledgements = Path.Combine(root, "acknowledgements");
            if (!Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(acknowledgements)))
            {
                return;
            }
            foreach (var path in Directory.EnumerateFiles(
                UnityResDBAtomicFile.GetFileSystemPath(acknowledgements)))
            {
                long sequence;
                if (!long.TryParse(Path.GetFileNameWithoutExtension(path), out sequence) ||
                    sequence < 1 || sequence > highWatermark ||
                    Path.GetFileName(path) != sequence.ToString("D20") + ".json" ||
                    !observationDigests.ContainsKey(sequence))
                {
                    throw new InvalidDataException(
                        "The v2 import queue has an unowned reset acknowledgement.");
                }
                var bytes = ReadBoundedResetFile(path, MaximumObservationBytes);
                var value = UnityResDBJson.RequireObject(
                    UnityResDBJson.Parse(bytes), "v2 import reset acknowledgement");
                var schema = UnityResDBJson.RequireString(
                    value, "schema", "v2 import reset acknowledgement");
                object expected;
                var generationIdentityValid = false;
                if (schema == "resdb-import-incremental-outcome-v2")
                {
                    UnityResDBJson.RequireExactMembers(
                        value, "v2 import reset acknowledgement", "schema", "sequence",
                        "observation_sha256", "generation", "outcome");
                    var generation = UnityResDBJson.RequireString(
                        value, "generation", "v2 import reset acknowledgement");
                    generationIdentityValid = IsCanonicalUuidV4(generation);
                    expected = UnityResDBJson.OrderedObject(
                        UnityResDBJson.Member("schema", schema),
                        UnityResDBJson.Member("sequence", sequence),
                        UnityResDBJson.Member("observation_sha256", observationDigests[sequence]),
                        UnityResDBJson.Member("generation", generation),
                        UnityResDBJson.Member("outcome", "accepted"));
                }
                else if (schema == "resdb-import-incremental-outcome-v3")
                {
                    UnityResDBJson.RequireExactMembers(
                        value, "v2 import reset acknowledgement", "schema", "sequence",
                        "observation_sha256", "parent_generation", "successor_generation",
                        "outcome");
                    var parentGeneration = UnityResDBJson.RequireString(
                        value, "parent_generation", "v2 import reset acknowledgement");
                    var successorGeneration = UnityResDBJson.RequireString(
                        value, "successor_generation", "v2 import reset acknowledgement");
                    generationIdentityValid = parentGeneration != successorGeneration &&
                        IsCanonicalUuidV4(parentGeneration) &&
                        IsCanonicalUuidV4(successorGeneration);
                    expected = UnityResDBJson.OrderedObject(
                        UnityResDBJson.Member("schema", schema),
                        UnityResDBJson.Member("sequence", sequence),
                        UnityResDBJson.Member("observation_sha256", observationDigests[sequence]),
                        UnityResDBJson.Member("parent_generation", parentGeneration),
                        UnityResDBJson.Member("successor_generation", successorGeneration),
                        UnityResDBJson.Member("outcome", "accepted"));
                }
                else
                {
                    throw new InvalidDataException(
                        "The v2 import reset acknowledgement schema is unsupported.");
                }
                if (UnityResDBJson.RequireInteger(
                        value, "sequence", "v2 import reset acknowledgement") != sequence ||
                    !generationIdentityValid ||
                    UnityResDBJson.RequireString(
                        value, "observation_sha256", "v2 import reset acknowledgement") !=
                        observationDigests[sequence] ||
                    UnityResDBJson.RequireString(
                        value, "outcome", "v2 import reset acknowledgement") != "accepted" ||
                    !bytes.SequenceEqual(UnityResDBJson.Serialize(expected, appendLf: true)))
                {
                    throw new InvalidDataException(
                        "The v2 import acknowledgement is not canonical owned reset state.");
                }
            }
        }

        private byte[] ReadBoundedResetFile(string path, int maximumBytes)
        {
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                path,
                configuration.ProjectRoot,
                "v2 import queue reset evidence");
            var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(path);
            var info = new FileInfo(fileSystemPath);
            if (!info.Exists || info.Length < 2 || info.Length > maximumBytes)
            {
                throw new InvalidDataException(
                    "The v2 import queue reset evidence is missing or oversized.");
            }
            return File.ReadAllBytes(fileSystemPath);
        }

        private static bool HasFiles(string directory)
        {
            return Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(directory)) &&
                Directory.EnumerateFileSystemEntries(
                    UnityResDBAtomicFile.GetFileSystemPath(directory)).Any();
        }

        private static bool IsCanonicalUuidV4(string value)
        {
            Guid parsed;
            return value != null && Guid.TryParseExact(value, "D", out parsed) &&
                parsed.ToString("D") == value && value[14] == '4' &&
                "89ab".IndexOf(value[19]) >= 0;
        }

        private static bool IsJobId(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 64 ||
                !IsLowerAlphaNumeric(value[0]) ||
                !IsLowerAlphaNumeric(value[value.Length - 1]))
            {
                return false;
            }
            return value.All(character => IsLowerAlphaNumeric(character) ||
                character == '_' || character == '-');
        }

        private static bool IsLowerAlphaNumeric(char value)
        {
            return value >= 'a' && value <= 'z' || value >= '0' && value <= '9';
        }

        private void ResetAndPrepareTarget(UnityResDBImportQueueV2Configuration target)
        {
            foreach (var directory in new[]
            {
                Path.Combine(root, "acknowledgements"),
                Path.Combine(root, "fences"),
                observations
            })
            {
                if (!Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(directory)))
                {
                    continue;
                }
                foreach (var path in Directory.EnumerateFiles(
                    UnityResDBAtomicFile.GetFileSystemPath(directory)))
                {
                    File.Delete(UnityResDBAtomicFile.GetFileSystemPath(path));
                }
                Directory.Delete(UnityResDBAtomicFile.GetFileSystemPath(directory), false);
            }
            if (File.Exists(UnityResDBAtomicFile.GetFileSystemPath(headPath)))
            {
                File.Delete(UnityResDBAtomicFile.GetFileSystemPath(headPath));
            }
            Directory.CreateDirectory(UnityResDBAtomicFile.GetFileSystemPath(observations));
            var bytes = UnityResDBJson.Serialize(
                UnityResDBJson.OrderedObject(
                    UnityResDBJson.Member("schema", HeadSchema),
                    UnityResDBJson.Member("project_id", target.ProjectId),
                    UnityResDBJson.Member("instance_id", target.InstanceId),
                    UnityResDBJson.Member("config_hash", target.ConfigurationHash),
                    UnityResDBJson.Member("high_watermark", 0L)),
                appendLf: true);
            UnityResDBAtomicFile.WriteNew(resDbRoot, headPath, bytes);
        }

        private void CompleteCommittedTarget(UnityResDBImportQueueV2Configuration target)
        {
            ValidateCanonicalHead(target, 0);
            if (HasFiles(observations))
            {
                throw new InvalidDataException(
                    "The prepared target queue changed before binding commit completion.");
            }
            File.Delete(UnityResDBAtomicFile.GetFileSystemPath(headPath));
        }

        internal sealed class DevelopmentResetWindow : IDisposable
        {
            private readonly UnityResDBImportQueueV2 queue;
            private readonly UnityResDBImportQueueV2Configuration target;
            private FileStream resetLock;
            private readonly bool resetRequired;
            private bool prepared;

            internal DevelopmentResetWindow(
                UnityResDBImportQueueV2 queue,
                UnityResDBImportQueueV2Configuration target,
                FileStream resetLock,
                bool resetRequired)
            {
                this.queue = queue;
                this.target = target;
                this.resetLock = resetLock;
                this.resetRequired = resetRequired;
            }

            public void PrepareTarget()
            {
                if (!resetRequired || prepared)
                {
                    throw new InvalidOperationException(
                        "The development queue reset window is not preparable.");
                }
                queue.ResetAndPrepareTarget(target);
                prepared = true;
            }

            public void CompleteCommittedTarget()
            {
                if (!prepared)
                {
                    throw new InvalidOperationException(
                        "The development queue target was not prepared.");
                }
                queue.CompleteCommittedTarget(target);
            }

            public void Dispose()
            {
                if (resetLock != null)
                {
                    resetLock.Dispose();
                    resetLock = null;
                }
            }
        }

        private static string NormalizeCallbackPath(string path)
        {
            if (path == null || path.Length == 0 || path.Length > 4096 ||
                path != path.Normalize(NormalizationForm.FormC) ||
                path.IndexOf('\\') >= 0 || path.IndexOf(':') >= 0 ||
                path.Any(char.IsControl) || path.Contains("//") ||
                path.Split('/').Any(segment => segment.Length == 0 ||
                    segment == "." || segment == "..") ||
                !(path.StartsWith("Assets/", StringComparison.Ordinal) ||
                    path.StartsWith("Packages/", StringComparison.Ordinal)))
            {
                throw new InvalidDataException("A v2 import callback path is not canonical.");
            }
            return path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)
                ? path.Substring(0, path.Length - 5)
                : path;
        }

        private bool IsInScope(string path)
        {
            if (!configuration.Roots.Any(root => path.StartsWith(
                    root + "/", StringComparison.OrdinalIgnoreCase))) return false;
            return !exclusions.IsExcluded(path);
        }

        private long ReadHead()
        {
            if (!File.Exists(headPath))
            {
                if (Directory.EnumerateFileSystemEntries(observations).Any())
                {
                    throw new InvalidDataException("The v2 import queue lost its head.");
                }
                return 0;
            }
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                headPath, configuration.ProjectRoot, "v2 import queue head");
            var head = UnityResDBJson.RequireObject(
                UnityResDBJson.ParseFile(headPath), "v2 import queue head");
            UnityResDBJson.RequireExactMembers(head, "v2 import queue head",
                "schema", "project_id", "instance_id", "config_hash", "high_watermark");
            if (UnityResDBJson.RequireString(head, "schema", "head") != HeadSchema ||
                UnityResDBJson.RequireString(head, "project_id", "head") !=
                    configuration.ProjectId ||
                UnityResDBJson.RequireString(head, "instance_id", "head") !=
                    configuration.InstanceId ||
                UnityResDBJson.RequireString(head, "config_hash", "head") !=
                    configuration.ConfigurationHash)
            {
                throw new InvalidDataException("The v2 import queue belongs to another configuration.");
            }
            var sequence = UnityResDBJson.RequireInteger(head, "high_watermark", "head");
            if (sequence < 0 || sequence > MaximumSequence ||
                sequence > 0 && !File.Exists(Path.Combine(
                    observations, sequence.ToString("D20") + ".json")))
            {
                throw new InvalidDataException("The v2 import queue head has a missing observation.");
            }
            if (Directory.EnumerateFileSystemEntries(observations).Any(path =>
                    !long.TryParse(Path.GetFileNameWithoutExtension(path), out var observed) ||
                    observed < 1 || observed > sequence ||
                    Path.GetFileName(path) != observed.ToString("D20") + ".json"))
            {
                throw new InvalidDataException("The v2 import queue has an uncommitted observation.");
            }
            return sequence;
        }

        private void WriteHead(long sequence, bool replaceExisting)
        {
            var head = UnityResDBJson.OrderedObject(
                UnityResDBJson.Member("schema", HeadSchema),
                UnityResDBJson.Member("project_id", configuration.ProjectId),
                UnityResDBJson.Member("instance_id", configuration.InstanceId),
                UnityResDBJson.Member("config_hash", configuration.ConfigurationHash),
                UnityResDBJson.Member("high_watermark", sequence));
            var bytes = UnityResDBJson.Serialize(head, appendLf: true);
            if (replaceExisting)
            {
                UnityResDBAtomicFile.Replace(resDbRoot, headPath, bytes);
            }
            else
            {
                UnityResDBAtomicFile.WriteNew(resDbRoot, headPath, bytes);
            }
        }

        private FileStream AcquireLock()
        {
            for (var attempt = 0; attempt < 20; attempt++)
            {
                try
                {
                    return new FileStream(lockPath, FileMode.OpenOrCreate,
                        FileAccess.ReadWrite, FileShare.None);
                }
                catch (IOException exception) when (
                    (exception.HResult & 0xffff) == 32 ||
                    (exception.HResult & 0xffff) == 33)
                {
                    if (attempt == 19) throw;
                    Thread.Sleep(10);
                }
            }
            throw new IOException("The v2 import queue lock could not be acquired.");
        }
    }
}
