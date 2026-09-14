using StableReader = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal static partial class ProductionManifestScanner
{
    public static ManifestRecord? ObservePath(
        IReadOnlyList<ProductionSourceRoot> roots,
        ProductionExcludeMatcher excludes,
        string logicalPath,
        CancellationToken cancellationToken,
        Action<ProductionManifestReadObservation>? readObserver = null)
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

        var source = ObserveSource(sourcePath, cancellationToken, readObserver);
        if (!metaExists)
        {
            return new ManifestRecord(
                normalized,
                root.Scope.LogicalRoot,
                Guid: null,
                source.ResourceClass,
                ManifestRecordState.MissingMeta,
                source.Fingerprint,
                MetaFingerprint: null);
        }

        var meta = ReadMeta(metaPath, cancellationToken, readObserver);
        if (!meta.Success)
        {
            throw MetaFailure(meta);
        }

        return new ManifestRecord(
            normalized,
            root.Scope.LogicalRoot,
            meta.Identity!.Guid,
            source.ResourceClass,
            ManifestRecordState.Indexed,
            source.Fingerprint,
            Fingerprint(metaPath));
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
