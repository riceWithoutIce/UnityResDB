using System.Diagnostics;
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
        Action<string, string>? policyExclusionObserver = null,
        StartupPrefixDiagnostics? diagnostics = null,
        int preparationWidth = 0)
    {
        if (preparationWidth != 0)
        {
            foreach (var record in PrepareBounded(entries, roots, excludes, cancellationToken,
                readObserver, conflictedMetaObserver, policyExclusionObserver, diagnostics, preparationWidth))
                yield return record;
            yield break;
        }
        diagnostics?.AddSpan("collection.inventory_scan.started", 0);
        // Only MoveNext is measured: a scope must never survive yield and charge
        // the downstream manifest writer to collection path work.
        using var iterator = entries.OrderBy(value => value.LogicalPath, StringComparer.Ordinal).GetEnumerator();
        while (true)
        {
            bool moved;
            using (var cost = diagnostics?.Measure("collection.cost.path_enumeration", cpu: false))
            { moved = iterator.MoveNext(); cost?.Complete(); }
            if (!moved)
            { diagnostics?.AddSpan("collection.inventory_scan.exhausted", 0); break; }
            var entry = iterator.Current;
            using var entryCost = diagnostics?.Measure("collection.entry", cpu: false);
            cancellationToken.ThrowIfCancellationRequested();
            ResourceObservation observation;
            using (var cost = diagnostics?.Measure("collection.cost.path_enumeration", cpu: false))
            { observation = ResolveObservation(roots, excludes, entry.LogicalPath); cost?.Complete(); }
            ValidateInventoryIdentity(entry, observation, diagnostics);
            var record = ObserveResolvedPath(observation, cancellationToken,
                readObserver, excludeMissingAndConflictedMeta: true,
                conflictedMetaObserver: conflictedMetaObserver,
                policyExclusionObserver: policyExclusionObserver, diagnostics: diagnostics);
            ValidateInventoryIdentity(entry, observation, diagnostics);
            entryCost?.Complete();
            entryCost?.Dispose();
            diagnostics?.AddSpan(record == null ? "collection.outcome.excluded" : "collection.outcome.record", 0);
            if (record != null)
            {
                yield return record;
            }
        }
    }

    private static void ValidateInventoryIdentity(
        SourceEpochInventoryEntry entry,
        ResourceObservation observation,
        StartupPrefixDiagnostics? diagnostics = null)
    {
        using var cost = diagnostics?.Measure("collection.cost.outer_checks", cpu: false);
#if RESDB_PROVIDER_VALIDATION_HARNESS
        using var profile = PreparationAttributionProfile.Start("inventory_validation");
#endif
        var (sourcePath, metaPath) = (observation.SourcePath, observation.MetaPath);
        var presence = ObservePresence(observation, diagnostics);
        if (presence.Source != entry.SourcePresent ||
            presence.Meta != entry.MetaPresent ||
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
        cost?.Complete();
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
        var observation = ResolveObservation(roots, excludes, logicalPath);
        return ObserveResolvedPath(observation, cancellationToken,
            readObserver, excludeMissingAndConflictedMeta, conflictedMetaObserver, policyExclusionObserver);
    }

    // Only deterministic path data lives here. Presence, attributes and identities
    // are acquired again at every required temporal boundary.
    private sealed record ResourceObservation(
        string LogicalPath, ProductionSourceRoot Root, string PhysicalRoot,
        string SourcePath, string MetaPath);

    private static ResourceObservation ResolveObservation(
        IReadOnlyList<ProductionSourceRoot> roots,
        ProductionExcludeMatcher excludes,
        string logicalPath)
    {
#if RESDB_PROVIDER_VALIDATION_HARNESS
        using var profile = PreparationAttributionProfile.Start("path_resolution");
#endif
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

        return new ResourceObservation(normalized, root, physicalRoot, sourcePath, sourcePath + ".meta");
    }

    private static (bool Source, bool Meta) ObservePresence(ResourceObservation observation, StartupPrefixDiagnostics? diagnostics = null)
    {
#if RESDB_PROVIDER_VALIDATION_HARNESS
        using var profile = PreparationAttributionProfile.Start("presence_reparse");
#endif
        // Source and meta share all ancestors. Walk them once at this boundary,
        // then inspect both distinct leaves; never reuse attributes across reads.
        var presence = new PresenceDetail();
        try
        {
            var source = ObservePathPresenceNoReparse(observation.PhysicalRoot, observation.SourcePath, diagnostics, ref presence);
            var meta = ObserveLeafPresenceNoReparse(observation.MetaPath, diagnostics, ref presence);
            return (source, meta);
        }
        finally { if (diagnostics != null) diagnostics.AddPreparation(new(AttributeSuccess: presence.Success,
            AttributeMissing: presence.Missing, AttributeAccessSecurity: presence.Access, ReparseCompatibility: presence.Reparse,
            FileExistsCalls: presence.FileExists, DirectoryExistsCalls: presence.DirectoryExists, CompatibilityTicks: presence.Ticks)); }
    }

    private static ManifestRecord? ObserveResolvedPath(
        ResourceObservation observation,
        CancellationToken cancellationToken,
        Action<ProductionManifestReadObservation>? readObserver,
        bool excludeMissingAndConflictedMeta,
        Action<string>? conflictedMetaObserver,
        Action<string, string>? policyExclusionObserver,
        StartupPrefixDiagnostics? diagnostics = null)
    {
        var (normalized, root, _, sourcePath, metaPath) = observation;
        cancellationToken.ThrowIfCancellationRequested();
        // This is the read-start boundary. Inventory validation above and the
        // post-read validation below retain their own temporal observations;
        // neither may stand in for this independent presence/reparse check.
        bool sourceExists, metaExists;
        using (var cost = diagnostics?.Measure("collection.cost.outer_checks", cpu: false))
        { (sourceExists, metaExists) = ObservePresence(observation, diagnostics); cost?.Complete(); }
        if (!sourceExists && !metaExists)
        {
            return null;
        }

        if (!sourceExists)
        {
            var orphanMeta = ReadMeta(metaPath, cancellationToken, readObserver, diagnostics: diagnostics);
            if (!orphanMeta.Success)
            {
                throw MetaFailure(orphanMeta);
            }

            using var recordCost = diagnostics?.Measure("collection.cost.source_record", cpu: false);
            var orphanRecord = new ManifestRecord(
                normalized,
                root.Scope.LogicalRoot,
                orphanMeta.Identity!.Guid,
                StableReader.StableResourceClassPolicy.Classify(sourcePath),
                ManifestRecordState.OrphanMeta,
                SourceFingerprint: null,
                MetaFingerprint: FinalMetaFingerprint(metaPath, diagnostics));
            recordCost?.Complete();
            return orphanRecord;
        }

        if (!metaExists)
        {
            if (excludeMissingAndConflictedMeta)
            {
                return null;
            }
            using var recordCost = diagnostics?.Measure("collection.cost.source_record", cpu: false);
            var missingMetaSource = ObserveSource(sourcePath, cancellationToken, readObserver, diagnostics);
            var missingRecord = new ManifestRecord(
                normalized,
                root.Scope.LogicalRoot,
                Guid: null,
                missingMetaSource.ResourceClass,
                ManifestRecordState.MissingMeta,
                missingMetaSource.Fingerprint,
                MetaFingerprint: null);
            recordCost?.Complete();
            return missingRecord;
        }

        var meta = ReadMeta(metaPath, cancellationToken, readObserver, excludeMissingAndConflictedMeta, diagnostics);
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

        using var sourceRecordCost = diagnostics?.Measure("collection.cost.source_record", cpu: false);
        var source = ObserveSource(sourcePath, cancellationToken, readObserver, diagnostics);
        var indexedRecord = new ManifestRecord(
            normalized,
            root.Scope.LogicalRoot,
            meta.Identity!.Guid,
            source.ResourceClass,
            ManifestRecordState.Indexed,
            source.Fingerprint,
            FinalMetaFingerprint(metaPath, diagnostics),
            MetaProjection: meta.Projection);
        sourceRecordCost?.Complete();
        return indexedRecord;
    }

    private static ManifestFileFingerprint FinalMetaFingerprint(string path, StartupPrefixDiagnostics? diagnostics)
    {
        var clock = diagnostics == null ? 0 : Stopwatch.GetTimestamp();
        try { return Fingerprint(path); }
        finally { if (diagnostics != null) diagnostics.AddPreparation(new(FinalMetaFingerprintTicks: Stopwatch.GetTimestamp()-clock, FingerprintCalls: 1)); }
    }
    private struct PresenceDetail { public long Success, Missing, Access, Reparse, FileExists, DirectoryExists, Ticks; }
    private static bool ObservePathPresenceNoReparse(string root, string path, StartupPrefixDiagnostics? diagnostics, ref PresenceDetail detail)
    {
        var relative = Path.GetRelativePath(root, path);
        var current = root;
        var filePresent = false;
        foreach (var segment in relative.Split(
                     new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                     StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            filePresent = ObserveLeafPresenceNoReparse(current, diagnostics, ref detail);
        }
        return filePresent;
    }

    private static bool ObserveLeafPresenceNoReparse(string path, StartupPrefixDiagnostics? diagnostics, ref PresenceDetail detail)
    {
        FileAttributes attributes;
        try
        {
#if RESDB_PROVIDER_VALIDATION_HARNESS
            PreparationWriterHarnessControl.PresenceQuery.Value?.Invoke("attributes", path);
            attributes = PreparationWriterHarnessControl.PresenceAttributes.Value is { } read
                ? read(path) : File.GetAttributes(path);
#else
            attributes = File.GetAttributes(path);
#endif
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException or
            UnauthorizedAccessException or System.Security.SecurityException)
        {
            // Exists historically suppresses these failures. Keep that compatibility
            // only when both old presence predicates also say absent. If either
            // observes a node, preserve the failed attributes observation; do not
            // retry it. Unknown I/O failures never become an absent resource.
            if (diagnostics != null) { if (error is FileNotFoundException or DirectoryNotFoundException) detail.Missing++; else detail.Access++; }
            if (ObserveCompatibilityNodeExists(path, diagnostics, ref detail)) throw;
            return false;
        }
        if (diagnostics != null) detail.Success++;
        if ((attributes & FileAttributes.ReparsePoint) != 0)
        {
            // Preserve the old Exists gate for links whose target is absent.
            // Reparse nodes are never part of the successful normal-path shortcut.
            if (diagnostics != null) detail.Reparse++;
            if (!ObserveCompatibilityNodeExists(path, diagnostics, ref detail)) return false;
            throw new ProjectServiceContractException("source_reparse_boundary",
                "A dirty source path crosses a reparse point.");
        }
        return (attributes & FileAttributes.Directory) == 0;
    }

    private static bool ObserveCompatibilityNodeExists(string path, StartupPrefixDiagnostics? diagnostics, ref PresenceDetail detail)
    {
        var clock = diagnostics == null ? 0 : Stopwatch.GetTimestamp();
        try
        {
#if RESDB_PROVIDER_VALIDATION_HARNESS
        PreparationWriterHarnessControl.PresenceQuery.Value?.Invoke("file_exists", path);
#endif
        if (diagnostics != null) detail.FileExists++;
        if (File.Exists(path)) return true;
#if RESDB_PROVIDER_VALIDATION_HARNESS
        PreparationWriterHarnessControl.PresenceQuery.Value?.Invoke("directory_exists", path);
#endif
        if (diagnostics != null) detail.DirectoryExists++;
        return Directory.Exists(path);
        }
        finally { if (diagnostics != null) detail.Ticks += Stopwatch.GetTimestamp()-clock; }
    }
}
