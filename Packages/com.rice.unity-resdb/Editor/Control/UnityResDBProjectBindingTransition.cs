#nullable disable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal enum UnityResDBProjectBindingTransitionPoint
    {
        AfterHistoryPreserved,
        BeforeDestructiveReset,
        AfterQueueReset,
        AfterResetPrepared,
        BeforeActiveCommit,
        AfterActiveCommit,
        BeforeAuxiliaryRetirement,
        AfterCommandAckDiscarded,
        AfterProfileActiveRetired,
        AfterAuxiliaryRetirement,
        AfterScopeBackupPreserved
    }

    internal sealed class UnityResDBProjectBindingTransitionResult
    {
        public UnityResDBProjectBindingTransitionResult(
            UnityResDBExternalProjectConfiguration configuration,
            bool bindingCommitted,
            bool auxiliaryStateChanged,
            IEnumerable<string> retirementDiagnostics = null,
            bool publishedScopeReplacement = false,
            bool requiresFullBaseline = false,
            bool requiresProfileReactivation = false)
        {
            Configuration = configuration ??
                throw new ArgumentNullException(nameof(configuration));
            BindingCommitted = bindingCommitted;
            AuxiliaryStateChanged = auxiliaryStateChanged;
            RetirementDiagnostics = (retirementDiagnostics ?? new string[0]).ToArray();
            PublishedScopeReplacement = publishedScopeReplacement;
            RequiresFullBaseline = requiresFullBaseline;
            RequiresProfileReactivation = requiresProfileReactivation;
        }

        public UnityResDBExternalProjectConfiguration Configuration { get; }

        public bool BindingCommitted { get; }

        public bool AuxiliaryStateChanged { get; }

        public IReadOnlyList<string> RetirementDiagnostics { get; }

        public bool AuxiliaryStateComplete => true;

        public bool PublishedScopeReplacement { get; }

        public bool RequiresFullBaseline { get; }

        public bool RequiresProfileReactivation { get; }
    }

    /// <summary>
    /// Explicit project-binding transition. Incompatible unreleased development
    /// queue/application state is reset under the existing ownership locks; the
    /// original canonical binding remains retained by its actual-byte digest.
    /// </summary>
    internal sealed class UnityResDBProjectBindingTransition
    {
        private const int MaximumApplicationEvidenceBytes = 256 * 1024;
        private const int MaximumScopeBackupEntries = 4096;
        private const int MaximumScopeBackupFileBytes = 1024 * 1024;
        private const long MaximumScopeBackupTotalBytes = 32L * 1024 * 1024;

        private readonly UnityResDBExternalControlPaths paths;
        private readonly string historyRoot;
        private readonly string commandHistoryRoot;
        private readonly string transitionLockPath;
        private readonly string profileRetirementPath;
        private readonly string serviceLockPath;
        private readonly string workerLaunchLockPath;
        private readonly string workerLockPath;
        private readonly string applicationRoot;
        private readonly string applicationIntentsRoot;
        private readonly string applicationOutcomesRoot;
        private readonly string applicationLockPath;
        private readonly string serviceOwnerPath;
        private bool allowPublishedScopeReplacement;

        public UnityResDBProjectBindingTransition(UnityResDBExternalControlPaths paths)
        {
            this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
            historyRoot = Owned(
                Path.Combine(paths.ControlRoot, "binding-history"),
                "project binding history");
            commandHistoryRoot = Owned(
                Path.Combine(paths.ControlRoot, "command-history"),
                "external command acknowledgement history");
            transitionLockPath = Owned(
                Path.Combine(paths.ControlRoot, "binding-transition.lock"),
                "project binding transition lock");
            profileRetirementPath = Owned(
                Path.Combine(paths.ControlRoot, "profile-retirement.json"),
                "Build Profile retirement intent");
            var serviceRoot = Owned(
                Path.Combine(paths.ResDbRoot, "service", "external-v1"),
                "Project Service state root");
            serviceLockPath = Owned(
                Path.Combine(serviceRoot, "service.lock"),
                "Project Service lease");
            serviceOwnerPath = Owned(
                Path.Combine(serviceRoot, "service-owner.json"),
                "Project Service owner");
            var runtimeRoot = Owned(
                Path.Combine(serviceRoot, "runtime"),
                "Project Service runtime root");
            var workerRoot = Owned(
                Path.Combine(runtimeRoot, "worker"),
                "Index Worker ownership root");
            workerLaunchLockPath = Owned(
                Path.Combine(workerRoot, "index-worker-launch.lock"),
                "Index Worker launch lock");
            workerLockPath = Owned(
                Path.Combine(workerRoot, "index-worker.lock"),
                "Index Worker lock");
            applicationRoot = Owned(
                Path.Combine(runtimeRoot, "incremental-v2"),
                "incremental application state");
            applicationIntentsRoot = Owned(
                Path.Combine(applicationRoot, "intents"),
                "incremental application intents");
            applicationOutcomesRoot = Owned(
                Path.Combine(applicationRoot, "outcomes"),
                "incremental application outcomes");
            applicationLockPath = Owned(
                Path.Combine(applicationRoot, "incremental.lock"),
                "incremental application lock");
        }

        public UnityResDBExternalProjectConfiguration Commit(
            byte[] currentBytes,
            UnityResDBExternalProjectConfiguration target,
            Action<UnityResDBProjectBindingTransitionPoint> faultInjector = null)
        {
            return Complete(currentBytes, target, faultInjector).Configuration;
        }

        public UnityResDBProjectBindingTransitionResult Complete(
            byte[] currentBytes,
            UnityResDBExternalProjectConfiguration target,
            Action<UnityResDBProjectBindingTransitionPoint> faultInjector = null,
            bool reviewedScopeTransition = false)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            if (!target.IsFormalBinding ||
                !target.MatchesProject(paths.ProjectRoot, target.UnityVersion))
            {
                throw new InvalidDataException(
                    "The target project binding is not an owned formal v2 binding.");
            }

            var targetBytes = target.ToCanonicalBytes();
            var reparsedTarget = UnityResDBExternalProjectConfiguration.ParseCanonical(targetBytes);
            if (reparsedTarget.RecordSha256 != target.RecordSha256)
            {
                throw new InvalidDataException(
                    "The target project binding failed canonical validation.");
            }

            UnityResDBExternalProjectConfiguration initialSource = null;
            if (currentBytes != null)
            {
                initialSource = UnityResDBExternalProjectConfiguration.ParseCanonical(
                    currentBytes);
            }
            if (reviewedScopeTransition)
            {
                RequireReviewedScopeIdentity(initialSource, target);
            }
            var initialKnown = LoadKnownPriorBindings(initialSource, target);
            var initialAuxiliary = InspectAuxiliaryState(target, initialKnown);
            if (currentBytes != null && currentBytes.SequenceEqual(targetBytes) &&
                !initialAuxiliary.RequiresRetirement)
            {
                return new UnityResDBProjectBindingTransitionResult(
                    target,
                    bindingCommitted: false,
                    auxiliaryStateChanged: false);
            }

            Directory.CreateDirectory(UnityResDBAtomicFile.GetFileSystemPath(paths.ControlRoot));
            paths.RequireSafe(transitionLockPath, "project binding transition lock");
            using (AcquireExclusive(
                transitionLockPath,
                "Another binding transition is active."))
            {
                UnityResDBExternalProjectConfiguration source = null;
                if (currentBytes != null)
                {
                    var admittedSourceBytes =
                        UnityResDBExternalControlProtocol.ReadBoundedCanonicalFile(
                            paths.ConfigurationPath,
                            paths.ProjectRoot,
                            "active project binding");
                    if (!admittedSourceBytes.SequenceEqual(currentBytes))
                    {
                        throw new InvalidOperationException(
                            "The active project binding changed before transition admission.");
                    }

                    source = UnityResDBExternalProjectConfiguration.ParseCanonical(currentBytes);
                    if (!source.MatchesProject(paths.ProjectRoot, source.UnityVersion))
                    {
                        throw new InvalidDataException(
                            "The source project binding is not owned by this directory copy.");
                    }
                }

                var resetRequired = source != null && !SameEffectiveBinding(source, target);
                var requireEmpty = source == null;
                var knownPriorBindings = LoadKnownPriorBindings(source, target);
                var auxiliary = InspectAuxiliaryState(target, knownPriorBindings);
                var queueOwner = source ?? target;
                var queue = new UnityResDBImportQueueV2(ToQueueConfiguration(queueOwner));

                using (AcquireOwnedExclusive(
                    serviceLockPath,
                    "A Project Service owner is active; binding transition is not quiescent."))
                using (AcquireOwnedExclusive(
                    workerLaunchLockPath,
                    "An Index Worker launch is active; binding transition is not quiescent."))
                using (AcquireOwnedExclusive(
                    workerLockPath,
                    "An Index Worker is active; binding transition is not quiescent."))
                using (var queueWindow = queue.AcquireDevelopmentResetWindow(
                    ToQueueConfiguration(target),
                    resetRequired,
                    requireEmpty))
                using (AcquireOwnedExclusive(
                    applicationLockPath,
                    "An incremental application writer is active; binding transition is not quiescent."))
                using (var handover = allowPublishedScopeReplacement
                    ? UnityResDBScopeHandover.Prepare(paths.ResDbRoot, currentBytes, targetBytes) : null)
                {
                    RequireControlSlotsEmpty();
                    ValidateApplicationResetLayout();
                    if (requireEmpty)
                    {
                        RequireEmptyApplicationState();
                    }
                    else if (resetRequired)
                    {
                        ValidateApplicationState(source);
                    }

                    if (resetRequired)
                    {
                        faultInjector?.Invoke(
                            UnityResDBProjectBindingTransitionPoint.BeforeDestructiveReset);
                    }

                    if (reviewedScopeTransition)
                    {
                        if (!allowPublishedScopeReplacement)
                        {
                            RequireNoPublishedBase();
                        }
                        PreserveScopeTransitionState(source, target);
                        handover?.Preserve();
                        faultInjector?.Invoke(
                            UnityResDBProjectBindingTransitionPoint.AfterScopeBackupPreserved);
                    }

                    if (source != null)
                    {
                        PreserveHistory(currentBytes, source.RecordSha256);
                        faultInjector?.Invoke(
                            UnityResDBProjectBindingTransitionPoint.AfterHistoryPreserved);
                    }

                    if (resetRequired)
                    {
                        queueWindow.PrepareTarget();
                        faultInjector?.Invoke(
                            UnityResDBProjectBindingTransitionPoint.AfterQueueReset);
                        ResetApplicationState();
                        faultInjector?.Invoke(
                            UnityResDBProjectBindingTransitionPoint.AfterResetPrepared);
                    }

                    RequireControlSlotsEmpty();
                    var bindingCommitted = currentBytes == null ||
                        !targetBytes.SequenceEqual(currentBytes);
                    if (bindingCommitted)
                    {
                        faultInjector?.Invoke(
                            UnityResDBProjectBindingTransitionPoint.BeforeActiveCommit);
                        if (source == null)
                        {
                            UnityResDBAtomicFile.WriteNew(
                                paths.ResDbRoot,
                                paths.ConfigurationPath,
                                targetBytes);
                        }
                        else
                        {
                            UnityResDBAtomicFile.Replace(
                                paths.ResDbRoot,
                                paths.ConfigurationPath,
                                targetBytes);
                        }
                    }

                    if (resetRequired)
                    {
                        queueWindow.CompleteCommittedTarget();
                    }
                    faultInjector?.Invoke(
                        UnityResDBProjectBindingTransitionPoint.AfterActiveCommit);
                    var auxiliaryChanged = false;
                    if (auxiliary.RequiresRetirement)
                    {
                        faultInjector?.Invoke(
                            UnityResDBProjectBindingTransitionPoint.BeforeAuxiliaryRetirement);
                        auxiliary.Apply(faultInjector);
                        auxiliaryChanged = true;
                        faultInjector?.Invoke(
                            UnityResDBProjectBindingTransitionPoint.AfterAuxiliaryRetirement);
                    }
                    handover?.RetireProducer();
                    handover?.Dispose();
                    UnityResDBFormalImportCapture.Invalidate(paths.ResDbRoot);
                    return new UnityResDBProjectBindingTransitionResult(
                        ReadCommitted(targetBytes),
                        bindingCommitted,
                        auxiliaryChanged,
                        auxiliary.RetirementDiagnostics,
                        publishedScopeReplacement: allowPublishedScopeReplacement,
                        requiresFullBaseline: allowPublishedScopeReplacement,
                        requiresProfileReactivation: allowPublishedScopeReplacement);
                }
            }
        }

        /// <summary>
        /// Explicit published-scope replacement. The old immutable Base and its
        /// readers remain owned and readable; the caller must perform a new Full.
        /// </summary>
        public UnityResDBProjectBindingTransitionResult CompletePublishedScopeReplacement(
            byte[] currentBytes,
            UnityResDBExternalProjectConfiguration target,
            Action<UnityResDBProjectBindingTransitionPoint> faultInjector = null)
        {
            allowPublishedScopeReplacement = true;
            try
            {
                return Complete(currentBytes, target, faultInjector, reviewedScopeTransition: true);
            }
            finally
            {
                allowPublishedScopeReplacement = false;
            }
        }

        private static void RequireReviewedScopeIdentity(
            UnityResDBExternalProjectConfiguration source,
            UnityResDBExternalProjectConfiguration target)
        {
            if (source == null || !source.IsFormalBinding ||
                source.ProjectId != target.ProjectId ||
                source.InstanceId != target.InstanceId ||
                source.UnityVersion != target.UnityVersion ||
                source.PackageVersion != target.PackageVersion ||
                source.InitializedUtc != target.InitializedUtc ||
                source.InstanceRuleVersion != target.InstanceRuleVersion ||
                source.CaptureEnabled != target.CaptureEnabled ||
                source.LimitsProfile != target.LimitsProfile ||
                !source.Providers.SequenceEqual(target.Providers) ||
                source.Roots.SequenceEqual(target.Roots) &&
                source.Excludes.SequenceEqual(target.Excludes))
            {
                throw new InvalidOperationException(
                    "Reviewed scope transition requires the same formal identity and a changed scope only.");
            }
        }

        private void RequireNoPublishedBase()
        {
            // ProjectServicePaths.Production.PublicationRoot and the immutable
            // publisher place the production pointer at this exact location.
            var activePath = Owned(Path.Combine(
                paths.ResDbRoot, "service", "external-v1", "runtime", "worker",
                "index", "active-generation.json"), "published Base pointer");
            paths.RequireSafe(activePath, "published Base pointer");
            var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(activePath);
            if (File.Exists(fileSystemPath) || Directory.Exists(fileSystemPath))
            {
                throw new InvalidOperationException(
                    "Reviewed scope transition is available only before the first published Base.");
            }
        }

        private void PreserveScopeTransitionState(
            UnityResDBExternalProjectConfiguration source,
            UnityResDBExternalProjectConfiguration target)
        {
            var archive = Owned(Path.Combine(paths.ControlRoot, "scope-transition-history",
                source.RecordSha256, target.RecordSha256), "scope transition archive");
            paths.RequireSafe(archive, "scope transition archive");
            if (Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(archive)) ||
                File.Exists(UnityResDBAtomicFile.GetFileSystemPath(archive)))
            {
                throw new InvalidOperationException(
                    "This scope transition already has a retained archive; inspect it before another attempt.");
            }

            var snapshot = CaptureScopeTransitionState();
            var pending = Owned(archive + ".pending-" + Guid.NewGuid().ToString("N"),
                "pending scope transition archive");
            paths.RequireSafe(pending, "pending scope transition archive");
            Directory.CreateDirectory(UnityResDBAtomicFile.GetFileSystemPath(pending));
            foreach (var entry in snapshot)
            {
                if (entry.Bytes == null)
                {
                    continue;
                }
                var destination = Owned(Path.Combine(pending, "files",
                    entry.RelativePath.Replace('/', Path.DirectorySeparatorChar)),
                    "scope transition backup file");
                paths.RequireSafe(destination, "scope transition backup file");
                UnityResDBAtomicFile.WriteNew(paths.ResDbRoot, destination, entry.Bytes);
                if (!ReadScopeBackupFile(destination).SequenceEqual(entry.Bytes))
                {
                    throw new InvalidDataException("Scope transition backup verification failed.");
                }
            }
            var manifest = ScopeBackupManifest(source, target, snapshot);
            var manifestPath = Owned(Path.Combine(pending, "manifest.json"),
                "scope transition backup manifest");
            UnityResDBAtomicFile.WriteNew(paths.ResDbRoot, manifestPath, manifest);
            if (!File.ReadAllBytes(UnityResDBAtomicFile.GetFileSystemPath(manifestPath))
                    .SequenceEqual(manifest) ||
                !ScopeBackupManifest(source, target, CaptureScopeTransitionState())
                    .SequenceEqual(manifest))
            {
                throw new InvalidOperationException(
                    "Scope transition source state changed while preserving its backup.");
            }
            if (!allowPublishedScopeReplacement)
            {
                RequireNoPublishedBase();
            }
            paths.RequireSafe(archive, "scope transition archive");
            UnityResDBAtomicFile.MoveDirectory(paths.ResDbRoot, pending, archive);
        }

        private List<ScopeBackupEntry> CaptureScopeTransitionState()
        {
            var queueRoot = Owned(Path.Combine(paths.ResDbRoot, "control", "import-queue-v2"),
                "scope transition queue root");
            var profileStore = new UnityResDBProductionExecutionProfileStore(
                paths.ProjectRoot, paths.ResDbRoot);
            var roots = new[]
            {
                paths.ConfigurationPath,
                Path.Combine(queueRoot, "observations"),
                Path.Combine(queueRoot, "acknowledgements"),
                Path.Combine(queueRoot, "fences"),
                Path.Combine(queueRoot, "head.json"),
                applicationIntentsRoot,
                applicationOutcomesRoot,
                paths.GetAckPath(UnityResDBExternalCommandSlot.Index),
                paths.GetAckPath(UnityResDBExternalCommandSlot.Cancel),
                paths.GetAckPath(UnityResDBExternalCommandSlot.RunControl),
                paths.ProfileActivationAckPath,
                paths.ServiceStatusPath,
                paths.EditorSessionPath,
                serviceOwnerPath,
                profileStore.ActivePath,
                profileRetirementPath,
                new UnityResDBParallelSettingsStore(paths.ProjectRoot, paths.ResDbRoot).SettingsPath
            };
            var result = new List<ScopeBackupEntry>();
            long totalBytes = 0;
            foreach (var root in roots)
            {
                CaptureScopeBackupEntry(root, result, ref totalBytes, 0);
            }
            return result.OrderBy(value => value.RelativePath, StringComparer.Ordinal).ToList();
        }

        private void CaptureScopeBackupEntry(
            string path, List<ScopeBackupEntry> entries, ref long totalBytes, int depth)
        {
            path = Owned(path, "scope transition backup source");
            paths.RequireSafe(path, "scope transition backup source");
            if (entries.Count >= MaximumScopeBackupEntries || depth > 8)
            {
                throw new InvalidDataException("Scope transition backup entry budget exceeded.");
            }
            var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(path);
            var relative = path.Substring(paths.ResDbRoot.TrimEnd('\\', '/').Length + 1)
                .Replace('\\', '/');
            if (Directory.Exists(fileSystemPath))
            {
                entries.Add(new ScopeBackupEntry(relative, "directory", null));
                foreach (var child in Directory.EnumerateFileSystemEntries(fileSystemPath))
                {
                    CaptureScopeBackupEntry(child, entries, ref totalBytes, depth + 1);
                }
            }
            else if (File.Exists(fileSystemPath))
            {
                var bytes = ReadScopeBackupFile(path);
                totalBytes += bytes.Length;
                if (totalBytes > MaximumScopeBackupTotalBytes)
                {
                    throw new InvalidDataException("Scope transition backup byte budget exceeded.");
                }
                entries.Add(new ScopeBackupEntry(relative, "file", bytes));
            }
            else
            {
                entries.Add(new ScopeBackupEntry(relative, "missing", null));
            }
        }

        private byte[] ReadScopeBackupFile(string path)
        {
            paths.RequireSafe(path, "scope transition backup file");
            var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(path);
            using (var stream = new FileStream(fileSystemPath, FileMode.Open,
                FileAccess.Read, FileShare.Read))
            {
                if (stream.Length > MaximumScopeBackupFileBytes)
                {
                    throw new InvalidDataException("Scope transition backup file is oversized.");
                }
                var bytes = new byte[checked((int)stream.Length)];
                var offset = 0;
                while (offset < bytes.Length)
                {
                    var read = stream.Read(bytes, offset, bytes.Length - offset);
                    if (read == 0)
                    {
                        throw new EndOfStreamException("Scope transition backup source changed.");
                    }
                    offset += read;
                }
                if (stream.ReadByte() != -1)
                {
                    throw new InvalidDataException("Scope transition backup source grew while reading.");
                }
                return bytes;
            }
        }

        private static byte[] ScopeBackupManifest(
            UnityResDBExternalProjectConfiguration source,
            UnityResDBExternalProjectConfiguration target,
            IEnumerable<ScopeBackupEntry> entries)
        {
            return UnityResDBJson.Serialize(UnityResDBJson.OrderedObject(
                UnityResDBJson.Member("schema", "resdb-scope-transition-backup-v1"),
                UnityResDBJson.Member("source_record_sha256", source.RecordSha256),
                UnityResDBJson.Member("target_record_sha256", target.RecordSha256),
                UnityResDBJson.Member("entries", entries.Select(entry =>
                    UnityResDBJson.OrderedObject(
                        UnityResDBJson.Member("relative_path", entry.RelativePath),
                        UnityResDBJson.Member("kind", entry.Kind),
                        UnityResDBJson.Member("byte_count", entry.Bytes == null ? 0 : entry.Bytes.Length),
                        UnityResDBJson.Member("sha256", entry.Bytes == null ? "" :
                            UnityResDBJson.Sha256Hex(entry.Bytes)))).ToList())), appendLf: true);
        }

        private sealed class ScopeBackupEntry
        {
            public ScopeBackupEntry(string relativePath, string kind, byte[] bytes)
            {
                RelativePath = relativePath;
                Kind = kind;
                Bytes = bytes;
            }
            public string RelativePath { get; }
            public string Kind { get; }
            public byte[] Bytes { get; }
        }

        private UnityResDBExternalProjectConfiguration ReadCommitted(byte[] expectedBytes)
        {
            var actual = UnityResDBExternalControlProtocol.ReadBoundedCanonicalFile(
                paths.ConfigurationPath,
                paths.ProjectRoot,
                "committed project binding");
            if (!actual.SequenceEqual(expectedBytes))
            {
                throw new InvalidDataException(
                    "The committed project binding differs from the prepared canonical record.");
            }
            return UnityResDBExternalProjectConfiguration.ParseCanonical(actual);
        }

        private IReadOnlyList<UnityResDBExternalProjectConfiguration> LoadKnownPriorBindings(
            UnityResDBExternalProjectConfiguration source,
            UnityResDBExternalProjectConfiguration target)
        {
            var result = new Dictionary<string, UnityResDBExternalProjectConfiguration>(
                StringComparer.Ordinal);
            if (source != null && source.RecordSha256 != target.RecordSha256)
            {
                result[source.RecordSha256] = source;
            }
            paths.RequireSafe(historyRoot, "project binding history");
            var root = UnityResDBAtomicFile.GetFileSystemPath(historyRoot);
            if (!Directory.Exists(root))
            {
                return result.Values.ToArray();
            }
            foreach (var entry in Directory.EnumerateFileSystemEntries(root))
            {
                paths.RequireSafe(entry, "project binding history record");
                if (Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(entry)) ||
                    !entry.EndsWith(".project.json", StringComparison.Ordinal))
                {
                    throw new InvalidDataException(
                        "Project binding history contains an unknown entry.");
                }
                var bytes = UnityResDBExternalControlProtocol.ReadBoundedCanonicalFile(
                    entry,
                    paths.ProjectRoot,
                    "project binding history record");
                var configuration =
                    UnityResDBExternalProjectConfiguration.ParseCanonical(bytes);
                if (!configuration.MatchesProject(
                        paths.ProjectRoot,
                        configuration.UnityVersion))
                {
                    throw new InvalidDataException(
                        "Project binding history record is not owned by this directory copy.");
                }
                var expectedName = configuration.RecordSha256 + ".project.json";
                if (!string.Equals(
                        Path.GetFileName(entry),
                        expectedName,
                        StringComparison.Ordinal))
                {
                    throw new InvalidDataException(
                        "Project binding history record name does not match its digest.");
                }
                if (configuration.RecordSha256 != target.RecordSha256)
                {
                    result[configuration.RecordSha256] = configuration;
                }
            }
            return result.Values.ToArray();
        }

        private AuxiliaryRetirementPlan InspectAuxiliaryState(
            UnityResDBExternalProjectConfiguration target,
            IReadOnlyList<UnityResDBExternalProjectConfiguration> knownPriorBindings)
        {
            var plan = new AuxiliaryRetirementPlan(paths);
            InspectCommandSlots(target, knownPriorBindings, plan);
            InspectParallelSettings(target, knownPriorBindings, plan);
            InspectExecutionProfile(target, knownPriorBindings, plan);
            InspectBoundRecord(
                paths.ServiceStatusPath,
                "external Project Service status",
                UnityResDBExternalServiceStatus.ParseCanonical,
                value => value.Matches(target),
                value => knownPriorBindings.Any(value.Matches),
                plan);
            InspectBoundRecord(
                paths.EditorSessionPath,
                "external Editor session",
                UnityResDBExternalEditorSession.ParseCanonical,
                value => value.Matches(target),
                value => knownPriorBindings.Any(value.Matches),
                plan);
            InspectServiceOwner(target, knownPriorBindings, plan);
            return plan;
        }

        private void InspectCommandSlots(
            UnityResDBExternalProjectConfiguration target,
            IReadOnlyList<UnityResDBExternalProjectConfiguration> knownPriorBindings,
            AuxiliaryRetirementPlan plan)
        {
            var targetIdentity = ToCommandIdentity(target);
            var priorIdentities = knownPriorBindings.Select(ToCommandIdentity).ToArray();
            foreach (UnityResDBExternalCommandSlot slot in Enum.GetValues(
                typeof(UnityResDBExternalCommandSlot)))
            {
                foreach (var live in new[]
                {
                    new { Path = paths.GetRequestPath(slot), Description = "request" },
                    new { Path = paths.GetClaimPath(slot), Description = "claim" }
                })
                {
                    var bytes = ReadOptional(
                        live.Path,
                        "external " + slot + " " + live.Description);
                    if (bytes == null)
                    {
                        continue;
                    }
                    var command = UnityResDBExternalCommand.ParseCanonical(bytes);
                    if (command.Slot != slot)
                    {
                        throw new InvalidDataException(
                            "External command is stored in the wrong fixed slot.");
                    }
                    var ownership = UnityResDBCommandSlotOwnershipPolicy.Classify(
                        ToCommandIdentity(command),
                        targetIdentity,
                        priorIdentities);
                    if (ownership == UnityResDBCommandSlotOwnership.Unknown)
                    {
                        throw new InvalidDataException(
                            "External " + slot + " " + live.Description +
                            " has unknown or foreign project ownership.");
                    }
                    throw new InvalidOperationException(
                        "Project binding transition refuses in-flight external " +
                        slot + " " + live.Description + ".");
                }

                var ackPath = paths.GetAckPath(slot);
                var ackBytes = ReadOptional(
                    ackPath,
                    "external " + slot + " acknowledgement");
                if (ackBytes == null)
                {
                    continue;
                }
                var ack = UnityResDBExternalCommandAck.ParseCanonical(ackBytes);
                if (ack.Slot != slot)
                {
                    throw new InvalidDataException(
                        "External command acknowledgement is stored in the wrong fixed slot.");
                }
                var ackOwnership = UnityResDBCommandSlotOwnershipPolicy.Classify(
                    ack.Identity,
                    targetIdentity,
                    priorIdentities);
                if (ackOwnership == UnityResDBCommandSlotOwnership.Target)
                {
                    continue;
                }
                if (ackOwnership == UnityResDBCommandSlotOwnership.Unknown)
                {
                    throw new InvalidDataException(
                        "External " + slot +
                        " acknowledgement has unknown or foreign project ownership.");
                }
                var acknowledgementSha256 = UnityResDBJson.Sha256Hex(ackBytes);
                var diagnostic = new UnityResDBCommandAckRetirementDiagnostic(
                    acknowledgementSha256,
                    ack.CommandId,
                    ack.ConfigurationHash,
                    ack.Disposition,
                    ack.InstanceId,
                    ack.PackageVersion,
                    ack.ProjectId,
                    slot == UnityResDBExternalCommandSlot.Index
                        ? "index"
                        : slot == UnityResDBExternalCommandSlot.RunControl
                            ? "run_control"
                            : "cancel");
                var diagnosticPath = Owned(
                    Path.Combine(
                        commandHistoryRoot,
                        slot.ToString().ToLowerInvariant(),
                        acknowledgementSha256 + ".retired.json"),
                    "external command acknowledgement retirement diagnostic");
                plan.DiscardKnownPriorAck(
                    ackPath,
                    ackBytes,
                    diagnosticPath,
                    diagnostic.ToCanonicalBytes(),
                    "external " + slot + " acknowledgement",
                    diagnostic.Description);
            }
        }

        private static UnityResDBCommandSlotIdentity ToCommandIdentity(
            UnityResDBExternalProjectConfiguration configuration)
        {
            return new UnityResDBCommandSlotIdentity(
                configuration.ProjectId,
                configuration.InstanceId,
                configuration.ConfigurationHash,
                configuration.PackageVersion);
        }

        private static UnityResDBCommandSlotIdentity ToCommandIdentity(
            UnityResDBExternalCommand command)
        {
            return new UnityResDBCommandSlotIdentity(
                command.ProjectId,
                command.InstanceId,
                command.ConfigurationHash,
                command.PackageVersion);
        }

        private void InspectParallelSettings(
            UnityResDBExternalProjectConfiguration target,
            IReadOnlyList<UnityResDBExternalProjectConfiguration> knownPriorBindings,
            AuxiliaryRetirementPlan plan)
        {
            var store = new UnityResDBParallelSettingsStore(
                paths.ProjectRoot,
                paths.ResDbRoot);
            var bytes = ReadOptional(store.SettingsPath, "parallel settings");
            if (bytes == null)
            {
                return;
            }
            var settings = UnityResDBParallelSettingsSnapshot.ParseCanonical(bytes);
            if (settings.ProjectId == target.ProjectId)
            {
                return;
            }
            if (!knownPriorBindings.Any(value => value.ProjectId == settings.ProjectId))
            {
                throw new InvalidDataException(
                    "Parallel settings have unknown or foreign project ownership.");
            }
            plan.Replace(
                store.SettingsPath,
                bytes,
                UnityResDBParallelSettingsSnapshot.CreateDefault(target.ProjectId)
                    .ToCanonicalBytes(),
                "parallel settings");
        }

        private void InspectExecutionProfile(
            UnityResDBExternalProjectConfiguration target,
            IReadOnlyList<UnityResDBExternalProjectConfiguration> knownPriorBindings,
            AuxiliaryRetirementPlan plan)
        {
            var store = new UnityResDBProductionExecutionProfileStore(
                paths.ProjectRoot,
                paths.ResDbRoot);
            var activeBytes = ReadOptional(
                store.ActivePath,
                "active production execution profile");
            var ackBytes = ReadOptional(
                paths.ProfileActivationAckPath,
                "production profile activation acknowledgement");
            var retirementBytes = ReadOptional(
                profileRetirementPath,
                "Build Profile retirement intent");
            if (retirementBytes != null)
            {
                var retirement = ProfileRetirementIntent.ParseCanonical(
                    retirementBytes);
                if (retirement.TargetRecordSha256 != target.RecordSha256 ||
                    !knownPriorBindings.Any(value =>
                        value.RecordSha256 == retirement.PriorRecordSha256))
                {
                    throw new InvalidDataException(
                        "Build Profile retirement intent has unknown or foreign binding ownership.");
                }
                retirement.RequireExpectedResidual(activeBytes, ackBytes);
                plan.ResumeProfileRetirement(
                    profileRetirementPath,
                    retirementBytes,
                    store.ActivePath,
                    activeBytes,
                    paths.ProfileActivationAckPath,
                    ackBytes);
                return;
            }

            var active = activeBytes == null
                ? null
                : UnityResDBProductionExecutionProfileActiveBinding.ParseCanonical(
                    activeBytes).Active;
            if (ackBytes == null)
            {
                if (active == null)
                {
                    return;
                }
                if (!UnityResDBProductionExecutionProfileRegistry.Bootstrap.Target.Matches(
                        active))
                {
                    throw new InvalidDataException(
                        "The active Build Profile has no attributable activation acknowledgement.");
                }
                plan.Delete(
                    store.ActivePath,
                    activeBytes,
                    "active production execution profile");
                return;
            }

            var ack =
                UnityResDBProductionExecutionProfileActivationAck.ParseCanonical(ackBytes);
            if (active == null && ack.Active.ActivationEpoch != 0 ||
                active != null && !active.Matches(ack.Active))
            {
                throw new InvalidDataException(
                    "The active Build Profile and activation acknowledgement are inconsistent.");
            }
            if (ack.Matches(target))
            {
                return;
            }
            if (!knownPriorBindings.Any(ack.Matches))
            {
                throw new InvalidDataException(
                    "Build Profile activation has unknown or foreign project ownership.");
            }
            var prior = knownPriorBindings.First(ack.Matches);
            var retirementIntent = new ProfileRetirementIntent(
                target.RecordSha256,
                prior.RecordSha256,
                activeBytes == null
                    ? string.Empty
                    : UnityResDBJson.Sha256Hex(activeBytes),
                UnityResDBJson.Sha256Hex(ackBytes));
            plan.BeginProfileRetirement(
                profileRetirementPath,
                retirementIntent.ToCanonicalBytes(),
                store.ActivePath,
                activeBytes,
                paths.ProfileActivationAckPath,
                ackBytes);
        }

        private void InspectBoundRecord<T>(
            string path,
            string description,
            Func<byte[], T> parser,
            Func<T, bool> matchesTarget,
            Func<T, bool> matchesPrior,
            AuxiliaryRetirementPlan plan)
        {
            var bytes = ReadOptional(path, description);
            if (bytes == null)
            {
                return;
            }
            var value = parser(bytes);
            if (matchesTarget(value))
            {
                return;
            }
            if (!matchesPrior(value))
            {
                throw new InvalidDataException(
                    description + " has unknown or foreign project ownership.");
            }
            plan.Delete(path, bytes, description);
        }

        private void InspectServiceOwner(
            UnityResDBExternalProjectConfiguration target,
            IReadOnlyList<UnityResDBExternalProjectConfiguration> knownPriorBindings,
            AuxiliaryRetirementPlan plan)
        {
            var bytes = UnityResDBOwnerSnapshot.With(serviceOwnerPath, () => ReadOptional(serviceOwnerPath, "Project Service owner"));
            if (bytes == null)
            {
                return;
            }
            var value = UnityResDBJson.RequireObject(
                UnityResDBJson.Parse(bytes),
                "project_service_owner");
            UnityResDBJson.RequireExactMembers(
                value,
                "project_service_owner",
                "schema", "projectId", "instanceId", "processId",
                "processStartUtcTicks", "launchId", "heartbeatUtc",
                "heartbeatSequence", "leaseState");
            UnityResDBProtocol.RequireConstant(
                value,
                "schema",
                "project-service-owner-v1",
                "project_service_owner");
            var projectId = UnityResDBProtocol.RequireUuidV4(
                value,
                "projectId",
                "project_service_owner");
            var instanceId = UnityResDBProtocol.RequireSha256(
                value,
                "instanceId",
                "project_service_owner");
            var leaseState = UnityResDBJson.RequireString(
                value,
                "leaseState",
                "project_service_owner");
            var processId = UnityResDBProtocol.RequireSafeInteger(
                value,
                "processId",
                "project_service_owner");
            var processStartUtcTicks = UnityResDBJson.RequireInteger(
                value,
                "processStartUtcTicks",
                "project_service_owner");
            UnityResDBProtocol.RequireUuidV4(
                UnityResDBJson.RequireString(
                    value,
                    "launchId",
                    "project_service_owner"),
                "project_service_owner.launchId");
            UnityResDBProtocol.RequireSafeInteger(
                value,
                "heartbeatSequence",
                "project_service_owner");
            if (processId <= 0 || processId > int.MaxValue ||
                processStartUtcTicks <= 0 || string.IsNullOrEmpty(
                    UnityResDBJson.RequireString(
                        value,
                        "heartbeatUtc",
                        "project_service_owner")))
            {
                throw new InvalidDataException(
                    "Project Service owner process identity is invalid.");
            }
            if (leaseState != "active" && leaseState != "stopped")
            {
                throw new InvalidDataException(
                    "Project Service owner lease state is invalid.");
            }
            if (projectId == target.ProjectId && instanceId == target.InstanceId)
            {
                return;
            }
            if (!knownPriorBindings.Any(value =>
                    value.ProjectId == projectId && value.InstanceId == instanceId))
            {
                throw new InvalidDataException(
                    "Project Service owner has unknown or foreign project ownership.");
            }
            plan.Delete(serviceOwnerPath, bytes, "Project Service owner");
        }

        private byte[] ReadOptional(string path, string description)
        {
            paths.RequireSafe(path, description);
            return File.Exists(UnityResDBAtomicFile.GetFileSystemPath(path))
                ? UnityResDBExternalControlProtocol.ReadBoundedCanonicalFile(
                    path,
                    paths.ProjectRoot,
                    description)
                : null;
        }

        private void PreserveHistory(byte[] sourceBytes, string sourceDigest)
        {
            Directory.CreateDirectory(UnityResDBAtomicFile.GetFileSystemPath(historyRoot));
            var historyPath = Owned(
                Path.Combine(historyRoot, sourceDigest + ".project.json"),
                "project binding history record");
            if (File.Exists(UnityResDBAtomicFile.GetFileSystemPath(historyPath)))
            {
                var retained = UnityResDBExternalControlProtocol.ReadBoundedCanonicalFile(
                    historyPath,
                    paths.ProjectRoot,
                    "project binding history record");
                if (!retained.SequenceEqual(sourceBytes))
                {
                    throw new InvalidDataException(
                        "Project binding history digest collides with different bytes.");
                }
                return;
            }
            UnityResDBAtomicFile.WriteNew(paths.ResDbRoot, historyPath, sourceBytes);
        }

        private void RequireControlSlotsEmpty()
        {
            foreach (var root in new[] { paths.RequestsRoot, paths.ClaimsRoot })
            {
                paths.RequireSafe(root, "project binding transition control root");
                if (Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(root)) &&
                    Directory.EnumerateFileSystemEntries(
                        UnityResDBAtomicFile.GetFileSystemPath(root)).Take(1).Any())
                {
                    throw new InvalidOperationException(
                        "Project binding transition requires empty request and claim slots.");
                }
            }
        }

        private void ValidateApplicationResetLayout()
        {
            paths.RequireSafe(applicationRoot, "incremental application reset root");
            if (!Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(applicationRoot)))
            {
                return;
            }
            var allowed = new HashSet<string>(StringComparer.Ordinal)
            {
                "incremental.lock",
                "intents",
                "outcomes"
            };
            foreach (var entry in Directory.EnumerateFileSystemEntries(
                UnityResDBAtomicFile.GetFileSystemPath(applicationRoot)))
            {
                paths.RequireSafe(entry, "incremental application reset entry");
                var name = Path.GetFileName(entry);
                if (!allowed.Contains(name))
                {
                    throw new InvalidDataException(
                        "The incremental application root contains unknown reset state.");
                }
                var expectedDirectory = name == "intents" || name == "outcomes";
                var fileSystemEntry = UnityResDBAtomicFile.GetFileSystemPath(entry);
                if (Directory.Exists(fileSystemEntry) != expectedDirectory ||
                    File.Exists(fileSystemEntry) == expectedDirectory)
                {
                    throw new InvalidDataException(
                        "The incremental application reset layout has an unexpected entry type.");
                }
            }
            foreach (var directory in new[]
            {
                applicationIntentsRoot,
                applicationOutcomesRoot
            })
            {
                if (!Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(directory)))
                {
                    continue;
                }
                paths.RequireSafe(directory, "incremental application reset directory");
                foreach (var entry in Directory.EnumerateFileSystemEntries(
                    UnityResDBAtomicFile.GetFileSystemPath(directory)))
                {
                    paths.RequireSafe(entry, "incremental application reset evidence");
                    if (Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(entry)))
                    {
                        throw new InvalidDataException(
                            "Incremental application reset directories may contain files only.");
                    }
                }
            }
        }

        private void RequireEmptyApplicationState()
        {
            if (HasEntries(applicationIntentsRoot) || HasEntries(applicationOutcomesRoot))
            {
                throw new InvalidDataException(
                    "Incremental application state exists without an attributable active binding.");
            }
        }

        private void ValidateApplicationState(
            UnityResDBExternalProjectConfiguration source)
        {
            var intents = new Dictionary<long, ApplicationIntent>();
            if (Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(
                    applicationIntentsRoot)))
            {
                foreach (var path in Directory.EnumerateFiles(
                    UnityResDBAtomicFile.GetFileSystemPath(applicationIntentsRoot)))
                {
                    var intent = ReadApplicationIntent(path, source);
                    if (!intents.TryAdd(intent.Sequence, intent))
                    {
                        throw new InvalidDataException(
                            "Incremental application reset state has a duplicate sequence.");
                    }
                }
            }

            if (!Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(
                    applicationOutcomesRoot)))
            {
                return;
            }
            foreach (var path in Directory.EnumerateFiles(
                UnityResDBAtomicFile.GetFileSystemPath(applicationOutcomesRoot)))
            {
                var bytes = ReadApplicationEvidence(path);
                var value = UnityResDBJson.RequireObject(
                    UnityResDBJson.Parse(bytes),
                    "incremental reset outcome");
                UnityResDBJson.RequireExactMembers(
                    value,
                    "incremental reset outcome",
                    "schema", "sequence", "observation_sha256", "parent_generation",
                    "successor_generation", "outcome");
                var sequence = UnityResDBJson.RequireInteger(
                    value, "sequence", "incremental reset outcome");
                ApplicationIntent intent;
                if (!intents.TryGetValue(sequence, out intent) ||
                    Path.GetFileName(path) != sequence.ToString("D20") + ".json")
                {
                    throw new InvalidDataException(
                        "Incremental application outcome has no owned source intent.");
                }
                var expected = UnityResDBJson.Serialize(
                    UnityResDBJson.OrderedObject(
                        UnityResDBJson.Member(
                            "schema", "resdb-import-incremental-outcome-v3"),
                        UnityResDBJson.Member("sequence", sequence),
                        UnityResDBJson.Member(
                            "observation_sha256", intent.ObservationSha256),
                        UnityResDBJson.Member(
                            "parent_generation", intent.ParentGeneration),
                        UnityResDBJson.Member(
                            "successor_generation", intent.SuccessorGeneration),
                        UnityResDBJson.Member("outcome", "accepted")),
                    appendLf: true);
                if (UnityResDBJson.RequireString(
                        value, "schema", "incremental reset outcome") !=
                        "resdb-import-incremental-outcome-v3" ||
                    UnityResDBJson.RequireString(
                        value, "observation_sha256", "incremental reset outcome") !=
                        intent.ObservationSha256 ||
                    UnityResDBJson.RequireString(
                        value, "parent_generation", "incremental reset outcome") !=
                        intent.ParentGeneration ||
                    UnityResDBJson.RequireString(
                        value, "successor_generation", "incremental reset outcome") !=
                        intent.SuccessorGeneration ||
                    UnityResDBJson.RequireString(
                        value, "outcome", "incremental reset outcome") != "accepted" ||
                    !bytes.SequenceEqual(expected))
                {
                    throw new InvalidDataException(
                        "Incremental application outcome is not canonical source-owned state.");
                }
            }
        }

        private ApplicationIntent ReadApplicationIntent(
            string path,
            UnityResDBExternalProjectConfiguration source)
        {
            var bytes = ReadApplicationEvidence(path);
            var value = UnityResDBJson.RequireObject(
                UnityResDBJson.Parse(bytes),
                "incremental reset intent");
            UnityResDBJson.RequireExactMembers(
                value,
                "incremental reset intent",
                "schema", "project_id", "instance_id", "config_hash", "sequence",
                "observation_sha256", "parent_generation", "successor_generation",
                "job_id");
            var sequence = UnityResDBJson.RequireInteger(
                value, "sequence", "incremental reset intent");
            var observationSha256 = UnityResDBProtocol.RequireSha256(
                value, "observation_sha256", "incremental reset intent");
            var parentGeneration = RequireGeneration(
                UnityResDBJson.RequireString(
                    value, "parent_generation", "incremental reset intent"));
            var successorGeneration = RequireGeneration(
                UnityResDBJson.RequireString(
                    value, "successor_generation", "incremental reset intent"));
            var jobId = UnityResDBJson.RequireString(
                value, "job_id", "incremental reset intent");
            var expected = UnityResDBJson.Serialize(
                UnityResDBJson.OrderedObject(
                    UnityResDBJson.Member(
                        "schema", "resdb-import-incremental-intent-v1"),
                    UnityResDBJson.Member("project_id", source.ProjectId),
                    UnityResDBJson.Member("instance_id", source.InstanceId),
                    UnityResDBJson.Member("config_hash", source.ConfigurationHash),
                    UnityResDBJson.Member("sequence", sequence),
                    UnityResDBJson.Member("observation_sha256", observationSha256),
                    UnityResDBJson.Member("parent_generation", parentGeneration),
                    UnityResDBJson.Member("successor_generation", successorGeneration),
                    UnityResDBJson.Member("job_id", jobId)),
                appendLf: true);
            if (UnityResDBJson.RequireString(
                    value, "schema", "incremental reset intent") !=
                    "resdb-import-incremental-intent-v1" ||
                UnityResDBJson.RequireString(
                    value, "project_id", "incremental reset intent") != source.ProjectId ||
                UnityResDBJson.RequireString(
                    value, "instance_id", "incremental reset intent") != source.InstanceId ||
                UnityResDBJson.RequireString(
                    value, "config_hash", "incremental reset intent") !=
                    source.ConfigurationHash ||
                sequence < 1 || sequence > 100000 ||
                parentGeneration == successorGeneration ||
                !IsJobId(jobId) ||
                Path.GetFileName(path) != sequence.ToString("D20") + ".json" ||
                !bytes.SequenceEqual(expected))
            {
                throw new InvalidDataException(
                    "Incremental application intent is not canonical source-owned state.");
            }
            return new ApplicationIntent(
                sequence,
                observationSha256,
                parentGeneration,
                successorGeneration);
        }

        private byte[] ReadApplicationEvidence(string path)
        {
            paths.RequireSafe(path, "incremental application reset evidence");
            var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(path);
            var info = new FileInfo(fileSystemPath);
            if (!info.Exists || info.Length < 2 ||
                info.Length > MaximumApplicationEvidenceBytes)
            {
                throw new InvalidDataException(
                    "Incremental application reset evidence is missing or oversized.");
            }
            return File.ReadAllBytes(fileSystemPath);
        }

        private void ResetApplicationState()
        {
            foreach (var directory in new[]
            {
                applicationOutcomesRoot,
                applicationIntentsRoot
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
        }

        private FileStream AcquireOwnedExclusive(string path, string message)
        {
            paths.RequireSafe(path, "project binding transition ownership lock");
            var directory = Path.GetDirectoryName(path);
            if (string.IsNullOrEmpty(directory))
            {
                throw new InvalidDataException(
                    "A project binding transition ownership lock has no parent.");
            }
            paths.RequireSafe(directory, "project binding transition ownership root");
            Directory.CreateDirectory(UnityResDBAtomicFile.GetFileSystemPath(directory));
            paths.RequireSafe(path, "project binding transition ownership lock");
            return AcquireExclusive(path, message);
        }

        private string Owned(string path, string description)
        {
            return UnityResDBAtomicFile.RequireUnder(paths.ResDbRoot, path, description);
        }

        private UnityResDBImportQueueV2Configuration ToQueueConfiguration(
            UnityResDBExternalProjectConfiguration configuration)
        {
            return new UnityResDBImportQueueV2Configuration(
                paths.ProjectRoot,
                paths.ResDbRoot,
                configuration.ProjectId,
                configuration.InstanceId,
                configuration.ConfigurationHash,
                configuration.Roots,
                configuration.Excludes);
        }

        private static bool SameEffectiveBinding(
            UnityResDBExternalProjectConfiguration source,
            UnityResDBExternalProjectConfiguration target)
        {
            return source.IsFormalBinding &&
                source.ProjectId == target.ProjectId &&
                source.InstanceId == target.InstanceId &&
                source.ConfigurationHash == target.ConfigurationHash;
        }

        private static bool HasEntries(string directory)
        {
            return Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(directory)) &&
                Directory.EnumerateFileSystemEntries(
                    UnityResDBAtomicFile.GetFileSystemPath(directory)).Any();
        }

        private static string RequireGeneration(string value)
        {
            Guid parsed;
            if (!Guid.TryParseExact(value, "D", out parsed) ||
                parsed.ToString("D") != value ||
                value[14] != '4' || "89ab".IndexOf(value[19]) < 0)
            {
                throw new InvalidDataException(
                    "Incremental application generation is not a canonical UUIDv4.");
            }
            return value;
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

        private static FileStream AcquireExclusive(string path, string message)
        {
            try
            {
                return new FileStream(
                    UnityResDBAtomicFile.GetFileSystemPath(path),
                    FileMode.OpenOrCreate,
                    FileAccess.ReadWrite,
                    FileShare.None,
                    1,
                    FileOptions.WriteThrough);
            }
            catch (IOException exception)
            {
                throw new InvalidOperationException(message, exception);
            }
        }

        private sealed class ProfileRetirementIntent
        {
            private const string Schema = "resdb-profile-retirement-v1";

            public ProfileRetirementIntent(
                string targetRecordSha256,
                string priorRecordSha256,
                string activeSha256,
                string acknowledgementSha256)
            {
                TargetRecordSha256 = UnityResDBProtocol.RequireSha256(
                    targetRecordSha256,
                    nameof(targetRecordSha256));
                PriorRecordSha256 = UnityResDBProtocol.RequireSha256(
                    priorRecordSha256,
                    nameof(priorRecordSha256));
                ActiveSha256 = activeSha256 == string.Empty
                    ? string.Empty
                    : UnityResDBProtocol.RequireSha256(
                        activeSha256,
                        nameof(activeSha256));
                AcknowledgementSha256 = UnityResDBProtocol.RequireSha256(
                    acknowledgementSha256,
                    nameof(acknowledgementSha256));
                if (TargetRecordSha256 == PriorRecordSha256)
                {
                    throw new InvalidDataException(
                        "Build Profile retirement intent must cross binding records.");
                }
            }

            public string TargetRecordSha256 { get; }
            public string PriorRecordSha256 { get; }
            public string ActiveSha256 { get; }
            public string AcknowledgementSha256 { get; }

            public byte[] ToCanonicalBytes()
            {
                return UnityResDBJson.Serialize(
                    UnityResDBJson.OrderedObject(
                        UnityResDBJson.Member("schema", Schema),
                        UnityResDBJson.Member(
                            "target_record_sha256",
                            TargetRecordSha256),
                        UnityResDBJson.Member(
                            "prior_record_sha256",
                            PriorRecordSha256),
                        UnityResDBJson.Member("active_sha256", ActiveSha256),
                        UnityResDBJson.Member(
                            "acknowledgement_sha256",
                            AcknowledgementSha256)),
                    appendLf: true);
            }

            public static ProfileRetirementIntent ParseCanonical(byte[] bytes)
            {
                const string context = "build_profile_retirement_intent";
                var root = UnityResDBJson.RequireObject(
                    UnityResDBJson.Parse(bytes),
                    context);
                UnityResDBJson.RequireExactMembers(
                    root,
                    context,
                    "schema",
                    "target_record_sha256",
                    "prior_record_sha256",
                    "active_sha256",
                    "acknowledgement_sha256");
                UnityResDBProtocol.RequireConstant(root, "schema", Schema, context);
                var activeSha256 = UnityResDBJson.RequireString(
                    root,
                    "active_sha256",
                    context);
                var result = new ProfileRetirementIntent(
                    UnityResDBProtocol.RequireSha256(
                        root,
                        "target_record_sha256",
                        context),
                    UnityResDBProtocol.RequireSha256(
                        root,
                        "prior_record_sha256",
                        context),
                    activeSha256,
                    UnityResDBProtocol.RequireSha256(
                        root,
                        "acknowledgement_sha256",
                        context));
                if (!bytes.SequenceEqual(result.ToCanonicalBytes()))
                {
                    throw new InvalidDataException(
                        "Build Profile retirement intent is not canonical.");
                }
                return result;
            }

            public void RequireExpectedResidual(byte[] activeBytes, byte[] ackBytes)
            {
                if (activeBytes != null &&
                    (ActiveSha256 == string.Empty ||
                     UnityResDBJson.Sha256Hex(activeBytes) != ActiveSha256) ||
                    ackBytes != null &&
                    UnityResDBJson.Sha256Hex(ackBytes) != AcknowledgementSha256)
                {
                    throw new InvalidDataException(
                        "Build Profile retirement residual differs from its owned intent.");
                }
            }
        }

        private sealed class AuxiliaryRetirementPlan
        {
            private readonly UnityResDBExternalControlPaths paths;
            private readonly List<RetirementMutation> mutations =
                new List<RetirementMutation>();
            private readonly List<CommandAckDiscardMutation> commandAckDiscards =
                new List<CommandAckDiscardMutation>();
            private readonly List<string> retirementDiagnostics = new List<string>();
            private ProfileRetirementMutation profileRetirement;

            public AuxiliaryRetirementPlan(UnityResDBExternalControlPaths paths)
            {
                this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
            }

            public bool RequiresRetirement =>
                mutations.Count != 0 || commandAckDiscards.Count != 0 ||
                profileRetirement != null;

            public IReadOnlyList<string> RetirementDiagnostics => retirementDiagnostics;

            public void DiscardKnownPriorAck(
                string path,
                byte[] expectedBytes,
                string diagnosticPath,
                byte[] diagnosticBytes,
                string description,
                string diagnostic)
            {
                commandAckDiscards.Add(new CommandAckDiscardMutation(
                    path,
                    expectedBytes,
                    diagnosticPath,
                    diagnosticBytes,
                    description));
                retirementDiagnostics.Add(diagnostic);
            }

            public void BeginProfileRetirement(
                string intentPath,
                byte[] intentBytes,
                string activePath,
                byte[] activeBytes,
                string acknowledgementPath,
                byte[] acknowledgementBytes)
            {
                SetProfileRetirement(
                    intentPath,
                    intentBytes,
                    markerExists: false,
                    activePath,
                    activeBytes,
                    acknowledgementPath,
                    acknowledgementBytes);
            }

            public void ResumeProfileRetirement(
                string intentPath,
                byte[] intentBytes,
                string activePath,
                byte[] activeBytes,
                string acknowledgementPath,
                byte[] acknowledgementBytes)
            {
                SetProfileRetirement(
                    intentPath,
                    intentBytes,
                    markerExists: true,
                    activePath,
                    activeBytes,
                    acknowledgementPath,
                    acknowledgementBytes);
            }

            public void Delete(string path, byte[] expectedBytes, string description)
            {
                mutations.Add(new RetirementMutation(
                    path,
                    expectedBytes,
                    null,
                    description));
            }

            public void Replace(
                string path,
                byte[] expectedBytes,
                byte[] replacementBytes,
                string description)
            {
                mutations.Add(new RetirementMutation(
                    path,
                    expectedBytes,
                    replacementBytes,
                    description));
            }

            public void Apply(
                Action<UnityResDBProjectBindingTransitionPoint> faultInjector)
            {
                foreach (var mutation in mutations)
                {
                    paths.RequireSafe(mutation.Path, mutation.Description);
                    var fileSystemPath =
                        UnityResDBAtomicFile.GetFileSystemPath(mutation.Path);
                    if (!File.Exists(fileSystemPath) ||
                        !File.ReadAllBytes(fileSystemPath).SequenceEqual(
                            mutation.ExpectedBytes))
                    {
                        throw new InvalidOperationException(
                            mutation.Description +
                            " changed during binding transition admission.");
                    }
                }
                foreach (var discard in commandAckDiscards)
                {
                    discard.Verify(paths);
                }
                profileRetirement?.Verify(paths);
                foreach (var discard in commandAckDiscards)
                {
                    discard.Apply(paths);
                    faultInjector?.Invoke(
                        UnityResDBProjectBindingTransitionPoint.AfterCommandAckDiscarded);
                }
                if (profileRetirement != null)
                {
                    profileRetirement.Apply(paths, faultInjector);
                }
                foreach (var mutation in mutations)
                {
                    if (mutation.ReplacementBytes == null)
                    {
                        File.Delete(UnityResDBAtomicFile.GetFileSystemPath(
                            mutation.Path));
                    }
                    else
                    {
                        UnityResDBAtomicFile.Replace(
                            paths.ResDbRoot,
                            mutation.Path,
                            mutation.ReplacementBytes);
                    }
                }
            }

            private void SetProfileRetirement(
                string intentPath,
                byte[] intentBytes,
                bool markerExists,
                string activePath,
                byte[] activeBytes,
                string acknowledgementPath,
                byte[] acknowledgementBytes)
            {
                if (profileRetirement != null)
                {
                    throw new InvalidOperationException(
                        "Build Profile retirement was planned more than once.");
                }
                profileRetirement = new ProfileRetirementMutation(
                    intentPath,
                    intentBytes,
                    markerExists,
                    activePath,
                    activeBytes,
                    acknowledgementPath,
                    acknowledgementBytes);
            }
        }

        private sealed class CommandAckDiscardMutation
        {
            public CommandAckDiscardMutation(
                string path,
                byte[] expectedBytes,
                string diagnosticPath,
                byte[] diagnosticBytes,
                string description)
            {
                Path = path;
                ExpectedBytes = expectedBytes;
                DiagnosticPath = diagnosticPath;
                DiagnosticBytes = diagnosticBytes;
                Description = description;
            }

            public string Path { get; }
            public byte[] ExpectedBytes { get; }
            public string DiagnosticPath { get; }
            public byte[] DiagnosticBytes { get; }
            public string Description { get; }

            public void Verify(UnityResDBExternalControlPaths paths)
            {
                paths.RequireSafe(Path, Description);
                paths.RequireSafe(DiagnosticPath, Description + " retirement diagnostic");
                var current = UnityResDBAtomicFile.GetFileSystemPath(Path);
                var diagnostic = UnityResDBAtomicFile.GetFileSystemPath(DiagnosticPath);
                if (!File.Exists(current) ||
                    !File.ReadAllBytes(current).SequenceEqual(ExpectedBytes) ||
                    File.Exists(diagnostic) &&
                    !File.ReadAllBytes(diagnostic).SequenceEqual(DiagnosticBytes))
                {
                    throw new InvalidOperationException(
                        Description + " changed during retirement admission.");
                }
            }

            public void Apply(UnityResDBExternalControlPaths paths)
            {
                var diagnostic = UnityResDBAtomicFile.GetFileSystemPath(DiagnosticPath);
                if (!File.Exists(diagnostic))
                {
                    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(diagnostic));
                    UnityResDBAtomicFile.WriteNew(
                        paths.ResDbRoot,
                        DiagnosticPath,
                        DiagnosticBytes);
                }
                File.Delete(UnityResDBAtomicFile.GetFileSystemPath(Path));
            }
        }

        private sealed class ProfileRetirementMutation
        {
            public ProfileRetirementMutation(
                string intentPath,
                byte[] intentBytes,
                bool markerExists,
                string activePath,
                byte[] activeBytes,
                string acknowledgementPath,
                byte[] acknowledgementBytes)
            {
                IntentPath = intentPath;
                IntentBytes = intentBytes;
                MarkerExists = markerExists;
                ActivePath = activePath;
                ActiveBytes = activeBytes;
                AcknowledgementPath = acknowledgementPath;
                AcknowledgementBytes = acknowledgementBytes;
            }

            public string IntentPath { get; }
            public byte[] IntentBytes { get; }
            public bool MarkerExists { get; }
            public string ActivePath { get; }
            public byte[] ActiveBytes { get; }
            public string AcknowledgementPath { get; }
            public byte[] AcknowledgementBytes { get; }

            public void Verify(UnityResDBExternalControlPaths paths)
            {
                RequireExpected(paths, IntentPath, IntentBytes, MarkerExists);
                RequireExpected(paths, ActivePath, ActiveBytes, ActiveBytes != null);
                RequireExpected(
                    paths,
                    AcknowledgementPath,
                    AcknowledgementBytes,
                    AcknowledgementBytes != null);
            }

            public void Apply(
                UnityResDBExternalControlPaths paths,
                Action<UnityResDBProjectBindingTransitionPoint> faultInjector)
            {
                if (!MarkerExists)
                {
                    UnityResDBAtomicFile.WriteNew(
                        paths.ResDbRoot,
                        IntentPath,
                        IntentBytes);
                }
                if (ActiveBytes != null)
                {
                    File.Delete(UnityResDBAtomicFile.GetFileSystemPath(ActivePath));
                    faultInjector?.Invoke(
                        UnityResDBProjectBindingTransitionPoint.AfterProfileActiveRetired);
                }
                if (AcknowledgementBytes != null)
                {
                    File.Delete(UnityResDBAtomicFile.GetFileSystemPath(
                        AcknowledgementPath));
                }
                File.Delete(UnityResDBAtomicFile.GetFileSystemPath(IntentPath));
            }

            private static void RequireExpected(
                UnityResDBExternalControlPaths paths,
                string path,
                byte[] expectedBytes,
                bool shouldExist)
            {
                paths.RequireSafe(path, "Build Profile retirement state");
                var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(path);
                if (File.Exists(fileSystemPath) != shouldExist ||
                    shouldExist && !File.ReadAllBytes(fileSystemPath).SequenceEqual(
                        expectedBytes))
                {
                    throw new InvalidOperationException(
                        "Build Profile retirement state changed during transition admission.");
                }
            }
        }

        private sealed class RetirementMutation
        {
            public RetirementMutation(
                string path,
                byte[] expectedBytes,
                byte[] replacementBytes,
                string description)
            {
                Path = path ?? throw new ArgumentNullException(nameof(path));
                ExpectedBytes = expectedBytes ??
                    throw new ArgumentNullException(nameof(expectedBytes));
                ReplacementBytes = replacementBytes;
                Description = description ??
                    throw new ArgumentNullException(nameof(description));
            }

            public string Path { get; }
            public byte[] ExpectedBytes { get; }
            public byte[] ReplacementBytes { get; }
            public string Description { get; }
        }

        private sealed class ApplicationIntent
        {
            public ApplicationIntent(
                long sequence,
                string observationSha256,
                string parentGeneration,
                string successorGeneration)
            {
                Sequence = sequence;
                ObservationSha256 = observationSha256;
                ParentGeneration = parentGeneration;
                SuccessorGeneration = successorGeneration;
            }

            public long Sequence { get; }
            public string ObservationSha256 { get; }
            public string ParentGeneration { get; }
            public string SuccessorGeneration { get; }
        }
    }
}
