using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace RiceWithoutIce.ResDb.Scanner;

internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            string requestPath = ReadRequestPath(args);
            BuildRequest request = JsonSerializer.Deserialize<BuildRequest>(File.ReadAllText(requestPath), JsonDefaults.Options)
                ?? throw new InvalidDataException("request.json is empty.");
            request.Normalize(requestPath);

            using ScannerSession session = new(request);
            return session.Run();
        }
        catch (OperationCanceledException exception)
        {
            Console.Error.WriteLine(exception.Message);
            return 2;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    private static string ReadRequestPath(string[] args)
    {
        for (int index = 0; index + 1 < args.Length; index++)
        {
            if (string.Equals(args[index], "--request", StringComparison.OrdinalIgnoreCase))
            {
                return Path.GetFullPath(args[index + 1]);
            }
        }

        if (args.Length == 1 && File.Exists(args[0]))
        {
            return Path.GetFullPath(args[0]);
        }

        throw new ArgumentException("Usage: ResDb.Scanner --request <session/request.json>");
    }
}

internal sealed class BuildRequest
{
    [JsonPropertyName("projectRoot")]
    public string? ProjectRoot { get; set; }

    [JsonPropertyName("scope")]
    public string? Scope { get; set; }

    [JsonPropertyName("sessionDirectory")]
    public string? SessionDirectory { get; set; }

    [JsonPropertyName("includePackages")]
    public bool IncludePackages { get; set; } = true;

    [JsonPropertyName("useMetaCache")]
    public bool UseMetaCache { get; set; } = true;

    [JsonPropertyName("sqliteLibraryPath")]
    public string? SqliteLibraryPath { get; set; }

    [JsonPropertyName("mode")]
    public string? Mode { get; set; }

    [JsonPropertyName("pathConfigurationVersion")]
    public int PathConfigurationVersion { get; set; }

    [JsonPropertyName("metaCacheDirectory")]
    public string? MetaCacheDirectory { get; set; }

    [JsonPropertyName("excludedPaths")]
    public string[]? ExcludedPaths { get; set; }

    [JsonPropertyName("registeredPackages")]
    public RegisteredPackageRoot[]? RegisteredPackages { get; set; }

    [JsonPropertyName("baselinePath")]
    public string? BaselinePath { get; set; }

    [JsonPropertyName("changedPaths")]
    public string[]? ChangedPaths { get; set; }

    [JsonPropertyName("movedPaths")]
    public IncrementalMove[]? MovedPaths { get; set; }

    [JsonPropertyName("deletedPaths")]
    public string[]? DeletedPaths { get; set; }

    [JsonIgnore]
    public string RequestPath { get; private set; } = string.Empty;

    public void Normalize(string requestPath)
    {
        RequestPath = Path.GetFullPath(requestPath);
        string requestDirectory = Path.GetDirectoryName(RequestPath) ?? Directory.GetCurrentDirectory();
        if (string.IsNullOrWhiteSpace(ProjectRoot) || !Path.IsPathFullyQualified(ProjectRoot))
        {
            throw new InvalidDataException("projectRoot must be an absolute path.");
        }

        ProjectRoot = Path.GetFullPath(ProjectRoot);
        Scope = NormalizeLogicalPath(Scope ?? "Assets");
        if (!(Scope == "Assets" || Scope.StartsWith("Assets/", StringComparison.Ordinal))
            || Scope.Split('/').Any(segment => segment is "" or "." or ".."))
        {
            throw new InvalidDataException("scope must be a project-relative directory under Assets.");
        }

        SessionDirectory = Path.GetFullPath(SessionDirectory ?? requestDirectory);
        if (!string.Equals(SessionDirectory, requestDirectory, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("sessionDirectory must match the request file directory.");
        }

        if (PathConfigurationVersion == 0)
        {
            // Legacy XSG layout for version-0 offline requests only. Current Editor
            // requests use version 1 with explicit ricewithoutice paths; no data migration.
            MetaCacheDirectory ??= Path.Combine(ProjectRoot, "Assets", "XSG", "ResDB", "Temp~", "MetaCache");
            ExcludedPaths ??= new[] { "Assets/XSG/ResDB" };
        }
        else if (PathConfigurationVersion != 1 || MetaCacheDirectory == null || ExcludedPaths == null)
            throw new InvalidDataException("Unsupported or incomplete path configuration.");

        if (PathConfigurationVersion == 1)
        {
            string sessionRelative = Path.GetRelativePath(ProjectRoot, SessionDirectory).Replace('\\', '/');
            if (sessionRelative == "." || sessionRelative == ".." || sessionRelative.StartsWith("../", StringComparison.Ordinal) || Path.IsPathRooted(sessionRelative))
                throw new InvalidDataException("sessionDirectory must be inside the selected project.");
        }

        if (!Path.IsPathFullyQualified(MetaCacheDirectory))
            throw new InvalidDataException("metaCacheDirectory must be absolute.");
        MetaCacheDirectory = Path.GetFullPath(MetaCacheDirectory);
        string cacheRelative = Path.GetRelativePath(ProjectRoot, MetaCacheDirectory).Replace('\\', '/');
        if (cacheRelative == "." || cacheRelative == ".." || cacheRelative.StartsWith("../", StringComparison.Ordinal) || Path.IsPathRooted(cacheRelative))
            throw new InvalidDataException("metaCacheDirectory must be inside the selected project.");
        ExcludedPaths = ExcludedPaths.Select(path =>
        {
            string value = path.Replace('\\', '/').TrimEnd('/');
            if (!(value.StartsWith("Assets/", StringComparison.Ordinal) || value.StartsWith("Packages/", StringComparison.Ordinal)) ||
                value.Split('/').Any(segment => segment is "" or "." or ".."))
                throw new InvalidDataException("excludedPaths must contain logical Assets or Packages descendants.");
            return value;
        }).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public bool IsExcluded(string path) => ExcludedPaths!.Any(excluded =>
        path.Equals(excluded, StringComparison.OrdinalIgnoreCase) || path.StartsWith(excluded + "/", StringComparison.OrdinalIgnoreCase));

    public static string NormalizeLogicalPath(string value)
    {
        string normalized = (value ?? string.Empty).Replace('\\', '/').Trim('/');
        return normalized.Length == 0 ? string.Empty : normalized;
    }
}

internal sealed partial class ScannerSession : IDisposable
{
    private readonly BuildRequest request;
    private readonly ProgressWriter progress;
    private readonly List<DiagnosticRecord> diagnostics = new();
    private readonly CancellationTokenSource cancellation = new();
    private readonly Dictionary<string, AssetRecord> assetsByGuid = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, AssetRecord> assetsByPath = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> excludedCodeGuids = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> conflictingGuids = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> conflictingPaths = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<DependencyRecord> dependencies = new();
    private readonly List<DependencyRecord> unresolvedDependencies = new();
    /// <summary>
    /// 当前扫描会话各阶段的耗时和处理数量。
    /// </summary>
    private readonly List<ScanTiming> phaseTimings = new();
    private readonly HashSet<(string Source, string Target)> dependencyKeys = new();
    private readonly Dictionary<string, int> diagnosticTotals = new(StringComparer.Ordinal);
    private DateTime startedUtc;
    private int processed;
    private int total;
    private int parsedYaml;
    private int skippedByType;
    private int skippedByHeader;
    private int sourceReadErrors;

    public ScannerSession(BuildRequest buildRequest)
    {
        request = buildRequest;
        progress = new ProgressWriter(request.SessionDirectory!);
    }

    public int Run()
    {
        startedUtc = DateTime.UtcNow;
        progress.Write(new ScanProgress("Starting", string.Empty, 0, 0, 0, 0, DiagnosticCount));
        WriteHeartbeat();
        using Timer heartbeat = new(_ => MaintainHeartbeat(), null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
        MetaGuidCache? metaCache = null;

        try
        {
            CheckCancellation();
            if (request.Mode == "Incremental")
            {
                return RunIncremental();
            }

            if (!string.IsNullOrEmpty(request.Mode) && request.Mode != "Full")
            {
                throw new InvalidDataException("Unknown scanner mode: " + request.Mode);
            }

            string scopedRoot = Path.Combine(request.ProjectRoot!, request.Scope!.Replace('/', Path.DirectorySeparatorChar));
            if (!Directory.Exists(scopedRoot))
            {
                throw new DirectoryNotFoundException("Scan scope does not exist: " + request.Scope);
            }

            Stopwatch enumerateClock = Stopwatch.StartNew();
            List<MetaFile> metaFiles = EnumerateMetaFiles();
            enumerateClock.Stop();
            // Meta 文件枚举包含 Assets 与 Packages 根目录发现，记录文件总数用于后续优化判断。
            phaseTimings.Add(new ScanTiming("EnumerateMeta", enumerateClock.ElapsedMilliseconds, metaFiles.Count));
            total = metaFiles.Count;
            progress.Write(new ScanProgress("ReadingMeta", string.Empty, 0, total, 0, 0, DiagnosticCount));
            Stopwatch metaClock = Stopwatch.StartNew();
            metaCache = MetaGuidCache.Load(request.MetaCacheDirectory!, request.UseMetaCache);
            BuildMetaIndex(metaFiles, metaCache);
            foreach (string path in EnumerateFiles(scopedRoot))
            {
                CheckCancellation();
                if (IsIndexableAsset(path) && !File.Exists(path + ".meta"))
                {
                    AddDiagnostic("MISSING_META", ToLogicalPath(path), "Resource has no .meta file.");
                }
            }
            metaClock.Stop();
            phaseTimings.Add(new ScanTiming("ReadMeta", metaClock.ElapsedMilliseconds, metaFiles.Count));

            List<AssetRecord> sources = assetsByPath.Values
                .Where(IsSourceInScope)
                .OrderBy(asset => asset.Path, StringComparer.OrdinalIgnoreCase)
                .ToList();
            total = sources.Count;
            processed = 0;
            progress.Write(new ScanProgress("ParsingYaml", string.Empty, 0, total, total == 0 ? 100 : 0, total, DiagnosticCount));
            Stopwatch yamlClock = Stopwatch.StartNew();
            foreach (AssetRecord source in sources)
            {
                CheckCancellation();
                ParseSource(source);
                processed++;
                if (processed % 16 == 0 || processed == total)
                {
                    progress.Write(new ScanProgress("ParsingYaml", source.Path, processed, total, GetPercent(), total - processed, DiagnosticCount));
                }
            }
            yamlClock.Stop();
            phaseTimings.Add(new ScanTiming("ParseYaml", yamlClock.ElapsedMilliseconds, sources.Count));

            CheckCancellation();
            progress.Write(new ScanProgress("Writing", string.Empty, 0, 0, 0, dependencies.Count, DiagnosticCount));
            string libraryPath = request.SqliteLibraryPath ?? throw new InvalidDataException("sqliteLibraryPath is required.");
            if (!Path.IsPathFullyQualified(libraryPath))
            {
                throw new InvalidDataException("sqliteLibraryPath must be an absolute path.");
            }

            string databasePath = Path.Combine(request.SessionDirectory!, "index.sqlite");
            using (SqliteIndexWriter writer = new(libraryPath, databasePath))
            {
                HashSet<string> targetGuids = dependencies.Select(edge => edge.TargetGuid).ToHashSet(StringComparer.Ordinal);
                List<AssetRecord> indexedAssets = assetsByPath.Values.Where(asset => asset.InScope || targetGuids.Contains(asset.Guid)).ToList();
                Stopwatch writeClock = Stopwatch.StartNew();
                writer.Write(request.Scope!, indexedAssets, dependencies, unresolvedDependencies, CheckCancellation,
                    (path, written, rows) => progress.Write(new ScanProgress("Writing", path, written, rows, rows == 0 ? 100 : written * 100 / rows, rows - written, DiagnosticCount)));
                writeClock.Stop();
                phaseTimings.Add(new ScanTiming("WriteSqlite", writeClock.ElapsedMilliseconds, indexedAssets.Count + dependencies.Count + unresolvedDependencies.Count));
                progress.Write(new ScanProgress("IntegrityCheck", string.Empty, processed, total, 100, 0, DiagnosticCount));
                Stopwatch verifyClock = Stopwatch.StartNew();
                writer.Verify();
                verifyClock.Stop();
                phaseTimings.Add(new ScanTiming("Verify", verifyClock.ElapsedMilliseconds, indexedAssets.Count + dependencies.Count));
            }

            CheckCancellation();
            Stopwatch cacheClock = Stopwatch.StartNew();
            metaCache.Save();
            phaseTimings.Add(new ScanTiming("SaveMetaCache", cacheClock.ElapsedMilliseconds, metaFiles.Count));
            CheckCancellation();
            WriteDiagnostics();
            WriteResult(new ScanResult("Completed", databasePath, sources.Count, dependencies.Count, DiagnosticCount, null, phaseTimings, metaCache.GetStatistics()));
            progress.Write(new ScanProgress("Completed", string.Empty, total, total, 100, 0, DiagnosticCount));
            return 0;
        }
        catch (RequiresRebuildException exception)
        {
            AddDiagnostic("INCREMENTAL_REBUILD_REQUIRED", string.Empty, exception.Message);
            WriteDiagnostics();
            WriteResult(new ScanResult("RequiresRebuild", null, 0, 0, DiagnosticCount, exception.Message, phaseTimings, null, request.Mode, IncrementalChangeSetVersion));
            progress.Write(new ScanProgress("RequiresRebuild", string.Empty, processed, total, GetPercent(), 0, DiagnosticCount));
            return 0;
        }
        catch (OperationCanceledException exception)
        {
            WriteDiagnostics();
            WriteResult(new ScanResult("Cancelled", null, 0, dependencies.Count, DiagnosticCount, exception.Message, phaseTimings, metaCache?.GetStatistics(), request.Mode));
            progress.Write(new ScanProgress("Cancelled", string.Empty, processed, total, GetPercent(), 0, DiagnosticCount));
            return 2;
        }
        catch (Exception exception)
        {
            AddDiagnostic("SCANNER_FAILURE", string.Empty, exception.ToString());
            WriteDiagnostics();
            WriteResult(new ScanResult("Failed", null, 0, dependencies.Count, DiagnosticCount, exception.Message, phaseTimings, metaCache?.GetStatistics(), request.Mode));
            progress.Write(new ScanProgress("Failed", string.Empty, processed, total, GetPercent(), 0, DiagnosticCount));
            return 1;
        }
    }

    private List<MetaFile> EnumerateMetaFiles()
    {
        progress.Write(new ScanProgress("Enumerating", string.Empty, 0, 0, 0, 0, DiagnosticCount));
        List<MetaFile> result = new();
        AddMetaFiles(Path.Combine(request.ProjectRoot!, "Assets"), "Assets", result);
        if (request.IncludePackages)
        {
            foreach ((string logicalPath, string physicalPath) in PackageRoots.Read(request.ProjectRoot!, AddDiagnostic,
                         request.IsExcluded, request.RegisteredPackages))
            {
                AddMetaFiles(physicalPath, logicalPath, result);
            }
        }

        return result;
    }

    private void AddMetaFiles(string root, string logicalRoot, List<MetaFile> result)
    {
        if (!Directory.Exists(root))
        {
            AddDiagnostic("MISSING_ROOT", logicalRoot, "Directory does not exist.");
            return;
        }

        root = Path.GetFullPath(root);
        uint? volumeSerial = request.UseMetaCache ? WindowsDirectoryEntries.GetNtfsVolumeSerial(root) : null;
        using WindowsDirectoryEntries? nativeDirectory = volumeSerial.HasValue ? new WindowsDirectoryEntries() : null;
        StringComparison extensionComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        Stack<string> pending = new();
        pending.Push(root);
        while (pending.TryPop(out string? directory))
        {
            cancellation.Token.ThrowIfCancellationRequested();
            // The same directory listing supplies sidecar existence and file statistics on Windows.
            HashSet<string> assetNames = new(StringComparer.Ordinal);
            List<WindowsDirectoryEntries.Entry> sidecars = new();
            IEnumerable<WindowsDirectoryEntries.Entry> entries = nativeDirectory?.Read(directory, volumeSerial.GetValueOrDefault(), cancellation.Token)
                ?? ReadManagedDirectory(directory);
            foreach (WindowsDirectoryEntries.Entry entry in entries)
            {
                cancellation.Token.ThrowIfCancellationRequested();
                if ((entry.Attributes & FileAttributes.ReparsePoint) != 0)
                {
                    continue;
                }

                if ((entry.Attributes & FileAttributes.Directory) != 0)
                {
                    string child = Path.Combine(directory, entry.Name);
                    string logicalChild = logicalRoot + "/" + Path.GetRelativePath(root, child).Replace('\\', '/');
                    if (!IsIgnoredName(entry.Name) && !IsToolPath(logicalChild))
                    {
                        pending.Push(child);
                    }
                }
                else
                {
                    assetNames.Add(entry.Name);
                    if (entry.Name.EndsWith(".meta", extensionComparison))
                    {
                        sidecars.Add(entry);
                    }
                }
            }

            foreach (WindowsDirectoryEntries.Entry sidecar in sidecars)
            {
                cancellation.Token.ThrowIfCancellationRequested();
                string assetName = sidecar.Name[..^5];
                string assetPath = Path.Combine(directory, assetName);
                // An exact same-directory match needs no extra file lookup. Resolve exceptional casing and links as before.
                if (IsIgnoredName(assetName) || (!assetNames.Contains(assetName) && !File.Exists(assetPath)))
                {
                    continue;
                }

                string logicalPath = logicalRoot + "/" + Path.GetRelativePath(root, assetPath).Replace('\\', '/');
                result.Add(new MetaFile(Path.Combine(directory, sidecar.Name), logicalPath, root, sidecar.Stamp));
                if (result.Count % 512 == 0)
                {
                    progress.Write(new ScanProgress("Enumerating", logicalPath, result.Count, 0, 0, 0, DiagnosticCount));
                }
            }
        }
    }

    private static IEnumerable<WindowsDirectoryEntries.Entry> ReadManagedDirectory(string path)
    {
        EnumerationOptions options = new() { AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true };
        foreach (FileSystemInfo entry in new DirectoryInfo(path).EnumerateFileSystemInfos("*", options))
        {
            yield return new WindowsDirectoryEntries.Entry(entry.Name, entry.Attributes, null);
        }
    }

    private void BuildMetaIndex(IEnumerable<MetaFile> metaFiles, MetaGuidCache metaCache)
    {
        int read = 0;
        foreach (MetaFile metaFile in metaFiles.OrderBy(entry => entry.LogicalPath, StringComparer.OrdinalIgnoreCase).ThenBy(entry => entry.LogicalPath, StringComparer.Ordinal))
        {
            cancellation.Token.ThrowIfCancellationRequested();
            string logicalPath = metaFile.LogicalPath;
            read++;
            if (read % 512 == 0 || read == total)
            {
                progress.Write(new ScanProgress("ReadingMeta", logicalPath, read, total, (int)Math.Round(read * 100d / total), total - read, DiagnosticCount));
            }

            string rawGuid;
            try
            {
                rawGuid = metaCache.ReadGuid(logicalPath, metaFile.PhysicalRoot, metaFile.PhysicalPath, metaFile.Stamp, ReadGuid);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                AddDiagnostic("META_READ_ERROR", logicalPath, exception.Message);
                continue;
            }
            if (!GuidRules.IsValid(rawGuid))
            {
                AddDiagnostic("INVALID_GUID", logicalPath, string.IsNullOrWhiteSpace(rawGuid) ? "Missing GUID in .meta." : "Invalid GUID " + rawGuid + ".");
                continue;
            }

            if (ResDbAssetPolicy.IsExcludedCode(logicalPath))
            {
                excludedCodeGuids.Add(rawGuid);
                continue;
            }

            AssetRecord record = new(rawGuid.ToLowerInvariant(), logicalPath, Path.GetFileNameWithoutExtension(logicalPath), GetTypeName(logicalPath), IsSourceInScope(logicalPath), logicalPath.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase));
            if (conflictingGuids.Contains(record.Guid) || conflictingPaths.Contains(record.Path))
            {
                AddDiagnostic("ASSET_CONFLICT", logicalPath, "GUID or path is ambiguous: " + record.Guid + ".");
                continue;
            }

            if (assetsByGuid.TryGetValue(record.Guid, out AssetRecord? duplicate))
            {
                conflictingGuids.Add(record.Guid);
                assetsByGuid.Remove(duplicate.Guid);
                assetsByPath.Remove(duplicate.Path);
                AddDiagnostic("GUID_CONFLICT", logicalPath, "GUID " + record.Guid + " also belongs to " + duplicate.Path + ".");
                continue;
            }

            if (assetsByPath.TryGetValue(record.Path, out AssetRecord? pathDuplicate))
            {
                conflictingPaths.Add(record.Path);
                assetsByGuid.Remove(pathDuplicate.Guid);
                assetsByPath.Remove(pathDuplicate.Path);
                AddDiagnostic("PATH_CONFLICT", logicalPath, "Path also belongs to GUID " + pathDuplicate.Guid + ".");
                continue;
            }

            assetsByGuid.Add(record.Guid, record);
            assetsByPath[record.Path] = record;
        }
    }

    private void ParseSource(AssetRecord source, Func<YamlReference, AssetRecord?>? resolveTarget = null)
    {
        if (!YamlReferenceParser.CanHaveYamlBody(source.Path))
        {
            skippedByType++;
            return;
        }

        string absolutePath = Path.Combine(request.ProjectRoot!, source.Path);
        List<YamlReference> references;
        try
        {
            using StreamReader reader = new(absolutePath);
            if (!YamlReferenceParser.ReadHeader(reader))
            {
                skippedByHeader++;
                return;
            }

            // Complete the read before adding edges so a partial read does not publish partial dependencies.
            references = YamlReferenceParser.Parse(reader, cancellation.Token).ToList();
            parsedYaml++;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            sourceReadErrors++;
            AddDiagnostic("SOURCE_READ_ERROR", source.Path, exception.Message);
            if (request.Mode == "Incremental")
            {
                throw new RequiresRebuildException("The changed source could not be read: " + source.Path);
            }
            return;
        }

        foreach (YamlReference reference in references)
        {
            if (GuidRules.IsBuiltIn(reference.Guid))
            {
                AddDiagnostic("BUILTIN_GUID", source.Path, "Built-in GUID " + reference.Guid + " at line " + reference.LineNumber + ".");
                continue;
            }

            if (!GuidRules.IsValid(reference.Guid))
            {
                AddDiagnostic("INVALID_REFERENCE_GUID", source.Path, "Invalid GUID " + reference.Guid + " at line " + reference.LineNumber + ".");
                continue;
            }

            if (string.Equals(source.Guid, reference.Guid, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            AssetRecord? target;
            if (resolveTarget != null)
            {
                target = resolveTarget(reference);
                if (target == null)
                {
                    continue;
                }
            }
            else if (!assetsByGuid.TryGetValue(reference.Guid, out target))
            {
                if (excludedCodeGuids.Contains(reference.Guid))
                {
                    continue;
                }

                RecordUnresolved(source, reference);
                continue;
            }

            if (dependencyKeys.Add((source.Guid, target.Guid)))
            {
                dependencies.Add(new DependencyRecord(source.Guid, target.Guid, reference.FileId, reference.Type, reference.LineNumber));
            }
        }
    }

    private void RecordUnresolved(AssetRecord source, YamlReference reference)
    {
        AddDiagnostic("UNRESOLVED_REFERENCE", source.Path, "GUID " + reference.Guid + " at line " + reference.LineNumber + " has no .meta target.");
        string targetGuid = reference.Guid.ToLowerInvariant();
        if (dependencyKeys.Add((source.Guid, targetGuid)))
        {
            unresolvedDependencies.Add(new DependencyRecord(source.Guid, targetGuid, reference.FileId, reference.Type, reference.LineNumber));
        }
    }

    private void CheckCancellation()
    {
        if (File.Exists(Path.Combine(request.SessionDirectory!, "cancel.request")))
        {
            cancellation.Cancel();
        }

        cancellation.Token.ThrowIfCancellationRequested();
    }

    private void WriteHeartbeat()
    {
        progress.WriteHeartbeat(startedUtc);
    }

    private void MaintainHeartbeat()
    {
        try
        {
            WriteHeartbeat();
            CheckCancellation();
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private int GetPercent()
    {
        return total <= 0 ? 0 : Math.Clamp((int)Math.Round(processed * 100d / total), 0, 100);
    }

    private bool IsSourceInScope(AssetRecord asset)
    {
        return IsSourceInScope(asset.Path);
    }

    private bool IsSourceInScope(string path)
    {
        string normalized = BuildRequest.NormalizeLogicalPath(path);
        string scope = request.Scope!;
        return normalized.StartsWith(scope + "/", StringComparison.OrdinalIgnoreCase)
            && !IsToolPath(normalized)
            && !normalized.EndsWith(".meta", StringComparison.OrdinalIgnoreCase);
    }

    private bool IsToolPath(string path) => request.IsExcluded(path);

    private string ToLogicalPath(string absolutePath)
    {
        string relative = Path.GetRelativePath(request.ProjectRoot!, absolutePath).Replace('\\', '/');
        return BuildRequest.NormalizeLogicalPath(relative);
    }

    private static string ReadGuid(string path)
    {
        foreach (string line in File.ReadLines(path))
        {
            Match match = Regex.Match(line, "^guid:\\s*([^\\s#]+)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
            if (match.Success)
            {
                return match.Groups[1].Value.Trim();
            }
        }

        return string.Empty;
    }

    private static string GetTypeName(string path)
    {
        string extension = Path.GetExtension(path).TrimStart('.');
        return string.IsNullOrWhiteSpace(extension) ? "Unknown" : extension.ToLowerInvariant();
    }

    private IEnumerable<string> EnumerateFiles(string root)
    {
        if (IsToolPath(request.Scope!))
        {
            yield break;
        }
        Stack<string> pending = new();
        pending.Push(root);
        EnumerationOptions options = new() { AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true };
        while (pending.TryPop(out string? directory))
        {
            foreach (string file in Directory.EnumerateFiles(directory, "*", options))
            {
                yield return file;
            }

            foreach (string child in Directory.EnumerateDirectories(directory, "*", options))
            {
                if (!IsIgnoredName(Path.GetFileName(child)) && !IsToolPath(ToLogicalPath(child)))
                {
                    pending.Push(child);
                }
            }
        }
    }

    private static bool IsIndexableAsset(string path)
    {
        return ResDbAssetPolicy.IsIndexableAsset(path);
    }

    private static bool IsIgnoredName(string name) => ResDbAssetPolicy.IsIgnoredName(name);

    private void AddDiagnostic(string code, string path, string message)
    {
        diagnosticTotals.TryGetValue(code, out int count);
        diagnosticTotals[code] = count + 1;
        DiagnosticCount++;
        if (count < 250)
        {
            diagnostics.Add(new DiagnosticRecord(code, path, message));
        }
    }

    private int DiagnosticCount { get; set; }

    private void WriteDiagnostics()
    {
        progress.WriteDiagnostics(diagnostics, diagnosticTotals);
    }

    private void WriteResult(ScanResult result)
    {
        progress.WriteResult(result with
        {
            BodyScan = new BodyScanStatistics(parsedYaml, skippedByType, skippedByHeader, sourceReadErrors),
            PathConfigurationVersion = request.PathConfigurationVersion
        });
    }

    public void Dispose()
    {
        cancellation.Dispose();
    }

    private sealed record MetaFile(string PhysicalPath, string LogicalPath, string PhysicalRoot, MetaGuidCache.FileStamp? Stamp);
}

internal sealed record AssetRecord(string Guid, string Path, string Name, string Type, bool InScope, bool ReadOnly);
internal sealed record DependencyRecord(string SourceGuid, string TargetGuid, long FileId, int Type, int LineNumber);
internal sealed record DiagnosticRecord(string Code, string Path, string Message);
internal sealed record YamlReference(string Guid, long FileId, int Type, int LineNumber);

internal static class GuidRules
{
    public const string BuiltInGuid = "0000000000000000e000000000000000";

    public static bool IsValid(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length != 32)
        {
            return false;
        }

        return value.All(character => Uri.IsHexDigit(character));
    }

    public static bool IsBuiltIn(string value)
    {
        return string.Equals(value, BuiltInGuid, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "0000000000000000f000000000000000", StringComparison.OrdinalIgnoreCase);
    }
}

internal static class YamlReferenceParser
{
    private static readonly Regex MappingPattern = new("\\{(?<fields>[^{}]+)\\}", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly HashSet<string> YamlExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".asset", ".anim", ".controller", ".mat", ".overrideController", ".playable", ".prefab", ".scene", ".unity", ".spriteatlas", ".terrainlayer", ".vfx"
    };

    public static bool CanHaveYamlBody(string path) => YamlExtensions.Contains(Path.GetExtension(path));

    public static bool ReadHeader(StreamReader reader)
    {
        // StreamReader recognizes the BOM before the fixed-length YAML directive.
        const string directive = "%YAML 1.1";
        Span<char> header = stackalloc char[directive.Length + 1];
        if (reader.ReadBlock(header) != header.Length || !header[..^1].SequenceEqual(directive)
            || header[^1] is not ('\r' or '\n'))
        {
            return false;
        }

        if (header[^1] == '\r' && reader.Peek() == '\n')
        {
            reader.Read();
        }
        return true;
    }

    public static IEnumerable<YamlReference> Parse(StreamReader reader, CancellationToken cancellationToken)
    {
        int lineNumber = 1;
        while (reader.ReadLine() is string line)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lineNumber++;
            if (!line.Contains("guid:", StringComparison.Ordinal))
            {
                continue;
            }

            foreach (Match mapping in MappingPattern.Matches(line))
            {
                // Unity serializes file references as flow mappings with these keys.
                string? guid = null;
                long? fileId = null;
                int type = 0;
                foreach (string field in mapping.Groups["fields"].Value.Split(','))
                {
                    int separator = field.IndexOf(':');
                    if (separator < 0)
                    {
                        continue;
                    }

                    string key = field[..separator].Trim();
                    string value = field[(separator + 1)..].Trim();
                    if (key == "guid")
                    {
                        guid = value.Trim('"', '\'');
                    }
                    else if (key == "fileID" && long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsedFileId))
                    {
                        fileId = parsedFileId;
                    }
                    else if (key == "type")
                    {
                        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out type);
                    }
                }

                if (guid != null && fileId.HasValue)
                {
                    yield return new YamlReference(guid, fileId.Value, type, lineNumber);
                }
            }
        }
    }
}

internal sealed class ProgressWriter
{
    private const int ReplaceAttempts = 10;
    private readonly string directory;
    private readonly JsonSerializerOptions options = new(JsonDefaults.Options) { WriteIndented = true };
    private readonly object heartbeatLock = new();

    public ProgressWriter(string sessionDirectory)
    {
        directory = sessionDirectory;
        Directory.CreateDirectory(directory);
    }

    public void Write(ScanProgress value)
    {
        WriteAtomic("progress.json", value, required: false);
    }

    public void WriteHeartbeat(DateTime startedUtc)
    {
        lock (heartbeatLock)
        {
            WriteAtomic("heartbeat.json", new Heartbeat(DateTime.UtcNow, startedUtc, Environment.ProcessId), required: false);
        }
    }

    public void WriteResult(ScanResult value)
    {
        WriteAtomic("result.json", value, required: true);
    }

    public void WriteDiagnostics(IEnumerable<DiagnosticRecord> values, IReadOnlyDictionary<string, int> totals)
    {
        StringBuilder builder = new();
        foreach ((string code, int count) in totals.OrderBy(pair => pair.Key))
        {
            builder.Append(code).Append('\t').Append(count).AppendLine(" occurrences (up to 250 examples below)");
        }

        foreach (DiagnosticRecord value in values)
        {
            builder.Append(value.Code).Append('\t').Append(value.Path).Append('\t').AppendLine(value.Message);
        }

        File.WriteAllText(Path.Combine(directory, "diagnostics.log"), builder.ToString(), new UTF8Encoding(false));
    }

    private void WriteAtomic<T>(string name, T value, bool required)
    {
        string target = Path.Combine(directory, name);
        string temporary = target + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(value, options), new UTF8Encoding(false));
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                File.Move(temporary, target, true);
                return;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                if (attempt == ReplaceAttempts)
                {
                    if (required)
                    {
                        throw;
                    }

                    // The next snapshot can replace this optional update.
                    return;
                }

                Thread.Sleep(20);
            }
        }
    }
}

internal sealed record ScanProgress(string Step, string CurrentPath, int Processed, int Total, int Percent, int QueueLength, int Diagnostics);
internal sealed record Heartbeat(DateTime Utc, DateTime StartedUtc, int ProcessId);
internal sealed record ScanTiming(string Name, long ElapsedMilliseconds, int Items);
internal sealed record BodyScanStatistics(int ParsedYaml, int SkippedByType, int SkippedByHeader, int ReadErrors);
internal sealed record ScanResult(string Status, string? SqlitePath, int AssetCount, int DependencyCount, int DiagnosticCount, string? Error, IReadOnlyList<ScanTiming> Timings, MetaGuidCache.Statistics? MetaCache, string? Mode = null, int ChangeSetVersion = 0)
{
    public BodyScanStatistics? BodyScan { get; init; }
    public int PathConfigurationVersion { get; init; }
}

internal static class JsonDefaults
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip
    };
}
