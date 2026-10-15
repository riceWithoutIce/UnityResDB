using StableReader = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal static partial class ProductionManifestScanner
{
    public static IEnumerable<ManifestRecord> EnumerateFromInventory(
        IReadOnlyList<SourceEpochInventoryEntry> entries,
        IReadOnlyList<ProductionSourceRoot> roots,
        ProductionExcludeMatcher excludes,
        CancellationToken cancellationToken,
        Action<ProductionManifestReadObservation>? readObserver = null,
        Action<string>? conflictedMetaObserver = null,
        Action<string, string>? policyExclusionObserver = null)
    {
        foreach (var entry in entries.OrderBy(value => value.LogicalPath, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            ValidateInventoryIdentity(entry, roots);
            var record = ObservePath(roots, excludes, entry.LogicalPath, cancellationToken,
                readObserver, excludeMissingAndConflictedMeta: true,
                conflictedMetaObserver: conflictedMetaObserver,
                policyExclusionObserver: policyExclusionObserver);
            ValidateInventoryIdentity(entry, roots);
            if (record != null)
            {
                yield return record;
            }
        }
    }

    private static void ValidateInventoryIdentity(
        SourceEpochInventoryEntry entry,
        IReadOnlyList<ProductionSourceRoot> roots)
    {
        var root = roots.SingleOrDefault(value =>
            ManifestInvariant.IsUnder(entry.LogicalPath, value.Scope.LogicalRoot)) ??
            throw new ProjectServiceContractException("source_epoch_path_unowned",
                "An Inventory path has no frozen source root.");
        var relative = entry.LogicalPath[(root.Scope.LogicalRoot.Length + 1)..]
            .Replace('/', Path.DirectorySeparatorChar);
        var physicalRoot = Path.GetFullPath(root.Binding.PhysicalRoot).TrimEnd('\\', '/');
        var sourcePath = Path.GetFullPath(Path.Combine(physicalRoot, relative));
        if (!sourcePath.StartsWith(physicalRoot + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ProjectServiceContractException("source_epoch_path_escape",
                "An Inventory path escaped its source root.");
        }
        var metaPath = sourcePath + ".meta";
        RequireObservedPathNoReparse(physicalRoot, sourcePath);
        RequireObservedPathNoReparse(physicalRoot, metaPath);
        if (File.Exists(sourcePath) != entry.SourcePresent ||
            File.Exists(metaPath) != entry.MetaPresent ||
            entry.SourcePresent && (entry.SourceIdentity == null ||
                !entry.SourceIdentity.EquivalentTo(
                    StableReader.WindowsFileIdentity.CapturePath(sourcePath))) ||
            entry.MetaPresent && (entry.MetaIdentity == null ||
                !entry.MetaIdentity.EquivalentTo(
                    StableReader.WindowsFileIdentity.CapturePath(metaPath))))
        {
            throw new ProjectServiceContractException("source_epoch_identity_drift",
                "A source or meta identity changed after the initial Inventory.");
        }
    }

    public static ManifestRecord? ObservePath(
        IReadOnlyList<ProductionSourceRoot> roots,
        ProductionExcludeMatcher excludes,
        string logicalPath,
        CancellationToken cancellationToken,
        Action<ProductionManifestReadObservation>? readObserver = null,
        bool excludeMissingAndConflictedMeta = false,
        Action<string>? conflictedMetaObserver = null,
        Action<string, string>? policyExclusionObserver = null)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(excludes);
        var normalized = ManifestInvariant.NormalizeResourcePath(logicalPath);
        if (excludes.IsExcluded(normalized))
        {
            throw new ProjectServiceContractException(
                "source_epoch_path_excluded",
                "A dirty path crossed the frozen exclusion boundary.");
        }

        var root = roots.SingleOrDefault(value =>
            ManifestInvariant.IsUnder(normalized, value.Scope.LogicalRoot)) ??
            throw new ProjectServiceContractException(
                "source_epoch_path_unowned",
                "A dirty path has no frozen physical source binding.");
        var relative = normalized[(root.Scope.LogicalRoot.Length + 1)..]
            .Replace('/', Path.DirectorySeparatorChar);
        var physicalRoot = Path.GetFullPath(root.Binding.PhysicalRoot).TrimEnd('\\', '/');
        var sourcePath = Path.GetFullPath(Path.Combine(physicalRoot, relative));
        if (!sourcePath.StartsWith(
                physicalRoot + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ProjectServiceContractException(
                "source_epoch_path_escape",
                "A dirty path escaped its frozen physical source binding.");
        }

        RequireObservedPathNoReparse(physicalRoot, sourcePath);
        RequireObservedPathNoReparse(physicalRoot, sourcePath + ".meta");
        cancellationToken.ThrowIfCancellationRequested();
        var sourceExists = File.Exists(sourcePath);
        var metaPath = sourcePath + ".meta";
        var metaExists = File.Exists(metaPath);
        if (!sourceExists && !metaExists)
        {
            return null;
        }

        if (!sourceExists)
        {
            var orphanMeta = ReadMeta(metaPath, cancellationToken, readObserver);
            if (!orphanMeta.Success)
            {
                throw MetaFailure(orphanMeta);
            }

            return new ManifestRecord(
                normalized,
                root.Scope.LogicalRoot,
                orphanMeta.Identity!.Guid,
                StableReader.StableResourceClassPolicy.Classify(sourcePath),
                ManifestRecordState.OrphanMeta,
                SourceFingerprint: null,
                MetaFingerprint: Fingerprint(metaPath));
        }

        if (!metaExists)
        {
            if (excludeMissingAndConflictedMeta)
            {
                return null;
            }
            var missingMetaSource = ObserveSource(sourcePath, cancellationToken, readObserver);
            return new ManifestRecord(
                normalized,
                root.Scope.LogicalRoot,
                Guid: null,
                missingMetaSource.ResourceClass,
                ManifestRecordState.MissingMeta,
                missingMetaSource.Fingerprint,
                MetaFingerprint: null);
        }

        var meta = ReadMeta(metaPath, cancellationToken, readObserver, excludeMissingAndConflictedMeta);
        if (!meta.Success)
        {
            if (excludeMissingAndConflictedMeta && meta.RecognizedConflict)
            {
                conflictedMetaObserver?.Invoke(normalized);
                return null;
            }
            if (excludeMissingAndConflictedMeta && meta.ProjectionOverflow)
            {
                policyExclusionObserver?.Invoke("meta_projection_overflow", normalized);
                return null;
            }
            throw MetaFailure(meta);
        }

        var source = ObserveSource(sourcePath, cancellationToken, readObserver);
        return new ManifestRecord(
            normalized,
            root.Scope.LogicalRoot,
            meta.Identity!.Guid,
            source.ResourceClass,
            ManifestRecordState.Indexed,
            source.Fingerprint,
            Fingerprint(metaPath),
            MetaProjection: meta.Projection);
    }

    private static void RequireObservedPathNoReparse(string root, string path)
    {
        var relative = Path.GetRelativePath(root, path);
        var current = root;
        foreach (var segment in relative.Split(
                     new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                     StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if ((File.Exists(current) || Directory.Exists(current)) &&
                (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
            {
                throw new ProjectServiceContractException(
                    "source_reparse_boundary",
                    "A dirty source path crosses a reparse point.");
            }
        }
    }
}
