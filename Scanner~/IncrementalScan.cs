using System.Diagnostics;

namespace RiceWithoutIce.ResDb.Scanner;

internal sealed partial class ScannerSession
{
    private const int IncrementalChangeSetVersion = 1;

    private int RunIncremental()
    {
        string baselinePath = request.BaselinePath ?? string.Empty;
        string databasePath = Path.Combine(request.SessionDirectory!, "index.sqlite");
        if (!Path.IsPathFullyQualified(baselinePath) || !File.Exists(baselinePath)
            || Path.GetFullPath(baselinePath).Equals(databasePath, StringComparison.OrdinalIgnoreCase))
        {
            throw new RequiresRebuildException("A separate committed scanner index is required for an incremental update.");
        }

        string libraryPath = request.SqliteLibraryPath ?? string.Empty;
        if (!Path.IsPathFullyQualified(libraryPath))
        {
            throw new InvalidDataException("sqliteLibraryPath must be an absolute path.");
        }

        Dictionary<string, string> paths = ReadIncrementalPaths();
        List<string> deletedPaths = ReadIncrementalDeletions(paths);
        Stopwatch scanClock = Stopwatch.StartNew();
        CopyIncrementalBaseline(baselinePath, databasePath);
        using SqliteIndexWriter writer = new(libraryPath, databasePath);
        writer.RequireBaseline(request.Scope!);
        bool hasUnresolvedTable = writer.HasUnresolvedDependencies();
        List<AssetRecord> deletedAssets = ReadDeletedAssets(writer, deletedPaths, hasUnresolvedTable);
        HashSet<string> deletedGuids = deletedAssets.Select(asset => asset.Guid).ToHashSet(StringComparer.OrdinalIgnoreCase);

        List<AssetRecord> newAssets = new();
        bool loadedInventory = false;
        void EnsureInventory()
        {
            if (loadedInventory)
            {
                return;
            }

            int priorTotal = total;
            Stopwatch inventoryClock = Stopwatch.StartNew();
            List<MetaFile> metaFiles = EnumerateMetaFiles();
            total = metaFiles.Count;
            progress.Write(new ScanProgress("ReadingMeta", string.Empty, 0, total, 0, total, DiagnosticCount));
            MetaGuidCache metaCache = MetaGuidCache.Load(request.MetaCacheDirectory!, request.UseMetaCache);
            BuildMetaIndex(metaFiles, metaCache);
            phaseTimings.Add(new ScanTiming("ReadIncrementalMeta", inventoryClock.ElapsedMilliseconds, metaFiles.Count));
            total = priorTotal;
            loadedInventory = true;
        }

        List<AssetRecord> sources = ReadIncrementalSources(writer, paths, hasUnresolvedTable, newAssets, EnsureInventory);
        if (deletedAssets.Count > 0)
        {
            EnsureInventory();
        }

        foreach (AssetRecord deletedAsset in deletedAssets)
        {
            if (assetsByGuid.ContainsKey(deletedAsset.Guid) || excludedCodeGuids.Contains(deletedAsset.Guid)
                || conflictingGuids.Contains(deletedAsset.Guid))
            {
                throw new RequiresRebuildException("The deleted resource GUID also exists at another path: " + deletedAsset.Path);
            }
        }

        Dictionary<string, AssetRecord> targets = sources.ToDictionary(source => source.Guid, StringComparer.OrdinalIgnoreCase);
        HashSet<string> verifiedCodeGuids = new(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, string>? packageRoots = null;
        Dictionary<string, string>? codeTargetCandidates = null;

        IReadOnlyDictionary<string, string>? GetPackageRoots(string path)
        {
            if (!path.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            packageRoots ??= PackageRoots.Read(request.ProjectRoot!, AddDiagnostic, request.IsExcluded, request.RegisteredPackages)
                .ToDictionary(pair => pair.LogicalPath, pair => pair.PhysicalPath, StringComparer.OrdinalIgnoreCase);
            return packageRoots;
        }

        total = sources.Count;
        foreach (AssetRecord source in sources)
        {
            CheckCancellation();
            ReportIncrementalProgress("ParsingYaml", source.Path);
            ParseSource(source, reference =>
            {
                if (deletedGuids.Contains(reference.Guid))
                {
                    RecordUnresolved(source, reference);
                    return null;
                }

                if (targets.TryGetValue(reference.Guid, out AssetRecord? target))
                {
                    return target;
                }

                target = writer.FindAssetByGuid(reference.Guid.ToLowerInvariant());
                if (target != null)
                {
                    RequireMatchingGuid(target.Path, target.Guid, GetPackageRoots(target.Path));
                    targets.Add(target.Guid, target);
                    return target;
                }

                if (verifiedCodeGuids.Contains(reference.Guid))
                {
                    return null;
                }

                // A warm cache can locate excluded code, with its GUID read again from the current file.
                codeTargetCandidates ??= MetaGuidCache.Load(request.MetaCacheDirectory!, request.UseMetaCache).GetAssetCandidates(ResDbAssetPolicy.IsExcludedCodeExtension);
                if (codeTargetCandidates.TryGetValue(reference.Guid, out string? codePath))
                {
                    RequireMatchingGuid(codePath, reference.Guid, GetPackageRoots(codePath));
                    verifiedCodeGuids.Add(reference.Guid);
                    return null;
                }

                if (hasUnresolvedTable)
                {
                    EnsureInventory();
                    if (excludedCodeGuids.Contains(reference.Guid))
                    {
                        return null;
                    }

                    if (!assetsByGuid.ContainsKey(reference.Guid))
                    {
                        RecordUnresolved(source, reference);
                        return null;
                    }
                }

                throw new RequiresRebuildException($"{source.Path} references GUID {reference.Guid} outside the committed index at line {reference.LineNumber}.");
            });
            processed++;
        }

        phaseTimings.Add(new ScanTiming("ParseIncremental", scanClock.ElapsedMilliseconds, sources.Count + deletedAssets.Count));
        ReportIncrementalProgress("Writing", string.Empty);
        Stopwatch writeClock = Stopwatch.StartNew();
        (int assetCount, int dependencyCount) = writer.ApplyIncremental(sources, newAssets, deletedAssets, dependencies,
            unresolvedDependencies, hasUnresolvedTable, CheckCancellation,
            (path, guid, line) => AddDiagnostic("UNRESOLVED_REFERENCE", path, $"Deleted target GUID {guid} at line {line}."));
        phaseTimings.Add(new ScanTiming("WriteSqlite", writeClock.ElapsedMilliseconds, sources.Count + deletedAssets.Count + dependencies.Count + unresolvedDependencies.Count));
        ReportIncrementalProgress("IntegrityCheck", string.Empty);
        Stopwatch verifyClock = Stopwatch.StartNew();
        writer.Verify();
        phaseTimings.Add(new ScanTiming("Verify", verifyClock.ElapsedMilliseconds, assetCount + dependencyCount));
        CheckCancellation();
        WriteDiagnostics();
        WriteResult(new ScanResult("Completed", databasePath, assetCount, dependencyCount, DiagnosticCount, null, phaseTimings, null, request.Mode, IncrementalChangeSetVersion));
        ReportIncrementalProgress("Completed", string.Empty);
        return 0;
    }

    private Dictionary<string, string> ReadIncrementalPaths()
    {
        Dictionary<string, string> paths = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> destinations = new(StringComparer.OrdinalIgnoreCase);
        foreach (IncrementalMove move in request.MovedPaths ?? [])
        {
            string from = RequireIncrementalPath(move.FromPath);
            string to = RequireIncrementalPath(move.ToPath);
            if (from == to || !paths.TryAdd(from, to) || !destinations.Add(to))
            {
                throw new RequiresRebuildException("The move paths are ambiguous: " + from + " → " + to);
            }
        }

        foreach ((string from, string to) in paths)
        {
            if (!from.Equals(to, StringComparison.OrdinalIgnoreCase) && paths.ContainsKey(to))
            {
                throw new RequiresRebuildException("Chained moves require rebuilding: " + from + " → " + to);
            }
        }

        foreach (string changedPath in request.ChangedPaths ?? [])
        {
            string path = RequireIncrementalPath(changedPath);
            if (paths.TryGetValue(path, out string? destination) && !destination.Equals(path, StringComparison.OrdinalIgnoreCase))
            {
                throw new RequiresRebuildException("A move source is also reported as modified: " + path);
            }

            if (!destinations.Contains(path))
            {
                paths.TryAdd(path, path);
            }
        }

        if (paths.Count == 0 && !(request.DeletedPaths?.Length > 0))
        {
            throw new RequiresRebuildException("The incremental request has no supported file changes.");
        }

        return paths;
    }

    private List<string> ReadIncrementalDeletions(Dictionary<string, string> paths)
    {
        HashSet<string> deleted = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> movePaths = (request.MovedPaths ?? [])
            .SelectMany(move => new[] { RequireIncrementalPath(move.FromPath), RequireIncrementalPath(move.ToPath) })
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (string value in request.DeletedPaths ?? [])
        {
            string path = RequireIncrementalPath(value);
            if (movePaths.Contains(path))
            {
                throw new RequiresRebuildException("The same path is reported as moved and deleted: " + path);
            }

            string file = Path.Combine(request.ProjectRoot!, path);
            if (paths.ContainsKey(path) && File.Exists(file))
            {
                continue;
            }

            if (PathStillExists(file))
            {
                throw new RequiresRebuildException("The deleted resource or its sidecar still exists: " + path);
            }

            paths.Remove(path);
            deleted.Add(path);
        }

        return deleted.OrderBy(path => path, StringComparer.Ordinal).ToList();
    }

    private static bool PathStillExists(string path) => File.Exists(path) || Directory.Exists(path) || File.Exists(path + ".meta");

    private static List<AssetRecord> ReadDeletedAssets(SqliteIndexWriter writer, List<string> paths, bool hasUnresolvedTable)
    {
        if (paths.Count > 0 && !hasUnresolvedTable)
        {
            throw new RequiresRebuildException("Rebuild the committed index once to track references across deletions and restorations.");
        }

        List<AssetRecord> assets = new(paths.Count);
        foreach (string path in paths)
        {
            AssetRecord? asset = writer.FindAssetByPath(path);
            if (asset == null || !asset.InScope || asset.ReadOnly)
            {
                throw new RequiresRebuildException("The deleted resource does not identify a file in the committed index: " + path);
            }

            assets.Add(asset);
        }

        return assets;
    }

    private string RequireIncrementalPath(string value)
    {
        string path = BuildRequest.NormalizeLogicalPath(value);
        if (!IsSourceInScope(path) || !IsIndexableAsset(path) || path.Split('/').Any(segment => segment.Length == 0 || IsIgnoredName(segment) || segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
        {
            throw new RequiresRebuildException("A changed path does not identify an in-scope resource file: " + value);
        }

        return path;
    }

    private List<AssetRecord> ReadIncrementalSources(SqliteIndexWriter writer, Dictionary<string, string> paths,
        bool hasUnresolvedTable, List<AssetRecord> newAssets, Action ensureInventory)
    {
        List<AssetRecord> sources = new(paths.Count);
        foreach ((string oldPath, string newPath) in paths.OrderBy(pair => pair.Value, StringComparer.Ordinal))
        {
            CheckCancellation();
            AssetRecord? previous = writer.FindAssetByPath(oldPath);
            if (previous == null && oldPath == newPath)
            {
                if (!hasUnresolvedTable)
                {
                    throw new RequiresRebuildException("Rebuild the committed index once to track references to newly imported resources.");
                }

                ensureInventory();
                if (!assetsByPath.TryGetValue(newPath, out AssetRecord? added) || added.Path != newPath
                    || !added.InScope || added.ReadOnly || excludedCodeGuids.Contains(added.Guid)
                    || writer.FindAssetByGuid(added.Guid) != null)
                {
                    throw new RequiresRebuildException("The imported resource has no unique new GUID: " + newPath);
                }

                RequireMatchingGuid(newPath, added.Guid, packageRoots: null);
                newAssets.Add(added);
                sources.Add(added);
                continue;
            }

            if (previous == null || !previous.InScope || previous.ReadOnly)
            {
                throw new RequiresRebuildException("The changed resource does not exist in the committed index: " + oldPath);
            }

            if (!(OperatingSystem.IsWindows() && oldPath.Equals(newPath, StringComparison.OrdinalIgnoreCase)) && oldPath != newPath)
            {
                string previousFile = Path.Combine(request.ProjectRoot!, oldPath);
                if (writer.FindAssetByPath(newPath) != null || PathStillExists(previousFile))
                {
                    throw new RequiresRebuildException("The move has an occupied destination or a remaining source: " + oldPath + " → " + newPath);
                }
            }

            RequireMatchingGuid(newPath, previous.Guid, packageRoots: null);
            sources.Add(previous with { Path = newPath, Name = Path.GetFileNameWithoutExtension(newPath), Type = GetTypeName(newPath) });
        }

        return sources;
    }

    private void RequireMatchingGuid(string path, string guid, IReadOnlyDictionary<string, string>? packageRoots)
    {
        string root = request.ProjectRoot!;
        string relative = path;
        if (path.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase))
        {
            int slash = path.IndexOf('/', "Packages/".Length);
            if (slash < 0 || packageRoots == null || !packageRoots.TryGetValue(path[..slash], out string? packageRoot))
            {
                throw new RequiresRebuildException("A referenced package root is unavailable: " + path);
            }

            root = packageRoot;
            relative = path[(slash + 1)..];
        }

        string physicalPath = Path.Combine(root, relative);
        try
        {
            if (File.Exists(physicalPath) && IsRegularProjectFile(root, relative)
                && File.Exists(physicalPath + ".meta") && IsRegularProjectFile(root, relative + ".meta")
                && ReadGuid(physicalPath + ".meta").Equals(guid, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new RequiresRebuildException("The GUID could not be verified for " + path + ". " + exception.Message);
        }

        throw new RequiresRebuildException("The resource was removed or its GUID changed: " + path);
    }

    private static bool IsRegularProjectFile(string root, string relative)
    {
        string physicalPath = root;
        foreach (string segment in relative.Split('/'))
        {
            physicalPath = Path.Combine(physicalPath, segment);
            if ((File.GetAttributes(physicalPath) & FileAttributes.ReparsePoint) != 0)
            {
                return false;
            }
        }

        return true;
    }

    private void CopyIncrementalBaseline(string baselinePath, string databasePath)
    {
        using FileStream baseline = new(baselinePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (File.Exists(baselinePath + "-wal") || File.Exists(baselinePath + "-journal"))
        {
            throw new RequiresRebuildException("The committed index has a SQLite journal and cannot be copied safely.");
        }

        using FileStream candidate = new(databasePath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        byte[] buffer = new byte[128 * 1024];
        int count;
        while ((count = baseline.Read(buffer)) != 0)
        {
            CheckCancellation();
            candidate.Write(buffer, 0, count);
        }
    }

    private void ReportIncrementalProgress(string step, string path) =>
        progress.Write(new ScanProgress(step, path, processed, total, GetPercent(), total - processed, DiagnosticCount));
}

internal sealed record IncrementalMove(string FromPath, string ToPath);
internal sealed class RequiresRebuildException(string message) : Exception(message);
