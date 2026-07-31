using System;
using System.Globalization;
using System.IO;
using System.Linq;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal enum UnityResDBDeltaPublicationFaultPoint
    {
        BeforeOperationsCommit,
        BeforeManifestCommit
    }

    internal sealed class UnityResDBPublishedDelta
    {
        public UnityResDBPublishedDelta(
            UnityResDBDeltaManifest manifest,
            string manifestSha256,
            UnityResDBProducerActive active,
            string directory)
        {
            Manifest = manifest ?? throw new ArgumentNullException(nameof(manifest));
            ManifestSha256 = UnityResDBProtocol.RequireSha256(
                manifestSha256,
                nameof(manifestSha256));
            Active = active ?? throw new ArgumentNullException(nameof(active));
            Directory = directory ?? throw new ArgumentNullException(nameof(directory));
        }

        public UnityResDBDeltaManifest Manifest { get; }

        public string ManifestSha256 { get; }

        public UnityResDBProducerActive Active { get; }

        public string Directory { get; }
    }

    internal sealed class UnityResDBDeltaPublisher
    {
        private readonly Action<UnityResDBDeltaPublicationFaultPoint> faultInjector;
        private readonly string resDbRoot;
        private readonly UnityResDBSettings settings;
        private readonly Func<DateTime> utcNow;

        public UnityResDBDeltaPublisher(
            UnityResDBSettings settings,
            string resDbRootOverride = null,
            Func<DateTime> utcNow = null,
            Action<UnityResDBDeltaPublicationFaultPoint> faultInjector = null)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.utcNow = utcNow ?? (() => DateTime.UtcNow);
            this.faultInjector = faultInjector;
            var defaultRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(settings.ProjectRoot);
            resDbRoot = resDbRootOverride == null
                ? defaultRoot
                : UnityResDBAtomicFile.RequireUnderOrEqual(
                    defaultRoot,
                    resDbRootOverride,
                    "ResDB delta publisher override");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                resDbRoot,
                settings.ProjectRoot,
                "ResDB delta publisher root");
        }

        public UnityResDBPublishedDelta Publish(
            UnityResDBDelta delta,
            UnityResDBProducerActive baseActive)
        {
            return PublishCore(delta, baseActive, recoverOrphan: false);
        }

        public UnityResDBPublishedDelta RecoverOrPublish(
            UnityResDBDelta delta,
            UnityResDBProducerActive baseActive)
        {
            return PublishCore(delta, baseActive, recoverOrphan: true);
        }

        private UnityResDBPublishedDelta PublishCore(
            UnityResDBDelta delta,
            UnityResDBProducerActive baseActive,
            bool recoverOrphan)
        {
            if (delta == null)
            {
                throw new ArgumentNullException(nameof(delta));
            }

            if (baseActive == null)
            {
                throw new ArgumentNullException(nameof(baseActive));
            }

            if (!string.Equals(
                baseActive.SettingsHash,
                settings.SettingsHash,
                StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Delta base settings do not match the selected producer target.");
            }

            if (baseActive.ProducedSequence >= UnityResDBProtocol.MaxSafeInteger)
            {
                throw new InvalidDataException("Delta sequence cannot advance past the safe-integer limit.");
            }

            var operationsBytes = delta.ToCanonicalBytes();
            var parsedDelta = UnityResDBDelta.ParseCanonical(
                operationsBytes,
                UnityResDBCoverage.FromSettings(settings));
            if (parsedDelta.Operations.Count != delta.Operations.Count)
            {
                throw new InvalidDataException("Delta changed during canonical validation.");
            }

            var descriptor = UnityResDBPayloadDescriptor.FromBytes(
                UnityResDBPayloadDescriptor.OperationsFileName,
                delta.Operations.Count,
                operationsBytes);
            var manifest = UnityResDBDeltaManifest.Create(
                settings,
                baseActive,
                utcNow(),
                descriptor);
            manifest.ValidateFor(settings, baseActive);
            var manifestBytes = manifest.ToCanonicalBytes();
            var manifestSha256 = UnityResDBJson.Sha256Hex(manifestBytes);
            var directory = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(
                    resDbRoot,
                    "export",
                    "deltas",
                    baseActive.Generation,
                    manifest.ToSequence.ToString(CultureInfo.InvariantCulture)),
                "delta sequence directory");
            var operationsPath = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(directory, UnityResDBPayloadDescriptor.OperationsFileName),
                "delta operations");
            var manifestPath = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(directory, "manifest.json"),
                "delta manifest");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                directory,
                settings.ProjectRoot,
                "delta sequence directory");
            if (Directory.Exists(directory))
            {
                if (!recoverOrphan)
                {
                    throw new IOException(
                        "Delta sequence directory already exists and is immutable: " + directory);
                }

                var recovered = TryReadExisting(
                    directory,
                    operationsPath,
                    manifestPath,
                    operationsBytes,
                    descriptor,
                    baseActive);
                if (recovered != null)
                {
                    return recovered;
                }

                QuarantineOrphan(directory, manifest.ToSequence);
            }

            Directory.CreateDirectory(directory);
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                directory,
                settings.ProjectRoot,
                "delta sequence directory");
            faultInjector?.Invoke(UnityResDBDeltaPublicationFaultPoint.BeforeOperationsCommit);
            UnityResDBAtomicFile.WriteNew(resDbRoot, operationsPath, operationsBytes);
            ValidateOperationsFile(operationsPath, descriptor, settings);
            faultInjector?.Invoke(UnityResDBDeltaPublicationFaultPoint.BeforeManifestCommit);
            UnityResDBAtomicFile.WriteNew(resDbRoot, manifestPath, manifestBytes);
            var persistedManifestBytes = File.ReadAllBytes(manifestPath);
            if (!manifestBytes.SequenceEqual(persistedManifestBytes))
            {
                throw new InvalidDataException("Persisted delta manifest bytes changed after commit.");
            }

            var persistedManifest = UnityResDBDeltaManifest.ParseCanonical(persistedManifestBytes);
            persistedManifest.ValidateFor(settings, baseActive);
            var active = new UnityResDBProducerActive(
                baseActive.Generation,
                baseActive.SettingsHash,
                baseActive.SnapshotManifestSha256,
                persistedManifest.ToSequence,
                manifestSha256);
            return new UnityResDBPublishedDelta(
                persistedManifest,
                manifestSha256,
                active,
                directory);
        }

        private UnityResDBPublishedDelta TryReadExisting(
            string directory,
            string operationsPath,
            string manifestPath,
            byte[] expectedOperations,
            UnityResDBPayloadDescriptor expectedDescriptor,
            UnityResDBProducerActive baseActive)
        {
            try
            {
                UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                    directory,
                    settings.ProjectRoot,
                    "orphan delta sequence directory");
                if (!File.Exists(operationsPath) || !File.Exists(manifestPath))
                {
                    return null;
                }

                var entries = Directory.EnumerateFileSystemEntries(
                        directory,
                        "*",
                        SearchOption.TopDirectoryOnly)
                    .Select(Path.GetFileName)
                    .OrderBy(value => value, StringComparer.Ordinal)
                    .ToArray();
                if (!entries.SequenceEqual(
                    new[] { "manifest.json", UnityResDBPayloadDescriptor.OperationsFileName },
                    StringComparer.Ordinal))
                {
                    return null;
                }

                var persistedOperations = File.ReadAllBytes(
                    UnityResDBAtomicFile.GetFileSystemPath(operationsPath));
                if (!expectedOperations.SequenceEqual(persistedOperations))
                {
                    return null;
                }

                ValidateOperationsFile(operationsPath, expectedDescriptor, settings);
                var persistedManifestBytes = File.ReadAllBytes(
                    UnityResDBAtomicFile.GetFileSystemPath(manifestPath));
                var persistedManifest = UnityResDBDeltaManifest.ParseCanonical(
                    persistedManifestBytes);
                persistedManifest.ValidateFor(settings, baseActive);
                if (!persistedManifest.Operations.Equals(expectedDescriptor))
                {
                    return null;
                }

                var manifestSha256 = UnityResDBJson.Sha256Hex(persistedManifestBytes);
                return new UnityResDBPublishedDelta(
                    persistedManifest,
                    manifestSha256,
                    new UnityResDBProducerActive(
                        baseActive.Generation,
                        baseActive.SettingsHash,
                        baseActive.SnapshotManifestSha256,
                        persistedManifest.ToSequence,
                        manifestSha256),
                    directory);
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is OverflowException)
            {
                return null;
            }
        }

        private void QuarantineOrphan(string directory, long sequence)
        {
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                directory,
                settings.ProjectRoot,
                "orphan delta sequence directory");
            var quarantineParent = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(
                    resDbRoot,
                    "watch",
                    "recovery",
                    "orphan-deltas",
                    Path.GetFileName(Path.GetDirectoryName(directory))),
                "orphan delta recovery root");
            Directory.CreateDirectory(quarantineParent);
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                quarantineParent,
                settings.ProjectRoot,
                "orphan delta recovery root");
            var quarantine = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(
                    quarantineParent,
                    sequence.ToString(CultureInfo.InvariantCulture) + "-" +
                    Guid.NewGuid().ToString("N")),
                "orphan delta recovery evidence");
            UnityResDBAtomicFile.MoveDirectory(
                resDbRoot,
                directory,
                quarantine);
        }

        private static void ValidateOperationsFile(
            string path,
            UnityResDBPayloadDescriptor descriptor,
            UnityResDBSettings settings)
        {
            var bytes = File.ReadAllBytes(path);
            if (bytes.LongLength != descriptor.ByteCount ||
                !string.Equals(
                    UnityResDBJson.Sha256Hex(bytes),
                    descriptor.Sha256,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Persisted delta operations do not match their descriptor.");
            }

            var parsed = UnityResDBDelta.ParseCanonical(
                bytes,
                UnityResDBCoverage.FromSettings(settings));
            if (parsed.Operations.Count != descriptor.RecordCount)
            {
                throw new InvalidDataException(
                    "Persisted delta operation count does not match its descriptor.");
            }
        }
    }
}
