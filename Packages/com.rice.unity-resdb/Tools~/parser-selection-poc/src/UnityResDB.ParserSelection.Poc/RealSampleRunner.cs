using System.Buffers;
using System.Security.Cryptography;
using System.Text;

namespace Rice.UnityResDB.ParserSelection;

internal sealed class RealSampleRunner
{
    private const int ScreeningCandidatesPerYamlClass = 16;
    private const int MaximumScreeningFailureSamples = 4;
    private const int HashBufferBytes = 128 * 1024;
    private const int MetaGuidProbeCharacters = 64 * 1024;

    private static readonly (string Name, double Quantile)[] Quantiles =
    {
        ("min", 0d),
        ("p50", 0.5d),
        ("p90", 0.9d),
        ("max", 1d)
    };

    public int Create(RealSampleCreateOptions options)
    {
        var startedUtc = DateTimeOffset.UtcNow;
        var layout = RealSampleLayout.Create(options.OutputProjectRoot, options.RunId);
        var project = EnumerateProject(options.SourceProjectRoot);
        var adapter = new YamlDotNetEventAdapter();
        var screenings = ScreenYamlCandidates(
            project.Candidates,
            options.MaxYamlScanBytes,
            adapter);
        var selected = SelectCandidates(project.Candidates, screenings, options.MaxSamples);
        var entries = selected
            .OrderBy(value => value.Key, StringComparer.Ordinal)
            .Select(value => CreateEntry(value.Key, value.Value, screenings))
            .ToArray();

        var manifest = new RealSampleManifest(
            "parser-selection-real-sample-manifest-v1",
            options.RunId,
            DateTimeOffset.UtcNow,
            new DirectoryInfo(options.SourceProjectRoot).Name,
            "Assets",
            options.MaxSamples,
            options.MaxYamlScanBytes,
            ScreeningCandidatesPerYamlClass,
            project.EnumeratedSourceFileCount,
            project.Candidates.Count,
            project.MissingMetaFileCount,
            project.EnumeratedSourceBytes,
            SummarizeClasses(project.Candidates),
            entries,
            "captured_pending_independent_verification",
            "The source Unity project was read only. Only the selected output project's Library/ResDB report root was written. No source content is embedded; the manifest contains logical paths, size/hash evidence, resource classes, selection reasons, and bounded screening metrics.");
        var manifestSha256 = RealSampleReportWriter.WriteManifest(layout, manifest);
        var report = new RealSampleReport(
            "parser-selection-real-sample-report-v1",
            options.RunId,
            startedUtc,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("PARSER_SELECTION_RESDB_COMMIT") ?? "unknown",
            Environment.GetEnvironmentVariable("PARSER_SELECTION_SOURCE_STATE") ?? "unknown",
            manifestSha256,
            entries.Length,
            entries.Sum(value => value.Source.Bytes),
            entries.Sum(value => value.Meta.Bytes),
            screenings.Count,
            screenings.Count(value => value.Value.Screening.Status == "parsed"),
            screenings.Count(value => value.Value.Screening.Status == "failed"),
            screenings.Count(value => value.Value.Screening.Status == "skipped"),
            SummarizeSelectedClasses(entries),
            entries
                .SelectMany(value => value.SelectionReasons)
                .GroupBy(value => value, StringComparer.Ordinal)
                .Select(value => new RealSampleNamedCount(value.Key, value.Count()))
                .OrderBy(value => value.Name, StringComparer.Ordinal)
                .ToArray(),
            screenings.Values
                .Where(value => value.Screening.FailureCode != null)
                .GroupBy(value => value.Screening.FailureCode!, StringComparer.Ordinal)
                .Select(value => new RealSampleNamedCount(value.Key, value.Count()))
                .OrderBy(value => value.Name, StringComparer.Ordinal)
                .ToArray(),
            "manifest_created_pending_unity_type_and_hash_verification",
            "Bounded read-only sample discovery only. Whole-project build, production activation, numeric budget acceptance, old ResDB MCP calls, and source-project writes remain unapproved.");
        RealSampleReportWriter.WriteReport(layout, report);

        Console.WriteLine($"selected={entries.Length}/{options.MaxSamples}");
        Console.WriteLine($"manifest_sha256={manifestSha256}");
        Console.WriteLine($"screening={report.ScreeningPassedCount}/{report.ScreeningPoolCount}");
        Console.WriteLine($"report={Path.Combine(layout.ReportRunRoot, "real-sample-report.md")}");
        return 0;
    }

    public int Verify(RealSampleVerifyOptions options)
    {
        var layout = RealSampleLayout.Create(options.OutputProjectRoot, options.RunId);
        var (manifest, manifestSha256) = RealSampleReportWriter.ReadManifest(
            layout,
            options.ManifestPath);
        ValidateManifestIdentity(options, manifest);

        var mismatches = new List<RealSampleVerificationMismatch>();
        var verifiedEntries = 0;
        foreach (var entry in manifest.Entries.OrderBy(value => value.LogicalPath, StringComparer.Ordinal))
        {
            var entryMismatchCount = mismatches.Count;
            try
            {
                var candidate = ResolveCandidate(options.SourceProjectRoot, entry);
                var pair = HashPair(candidate);
                CompareDigest(entry.LogicalPath, "source", entry.Source, pair.Source, mismatches);
                CompareDigest(entry.LogicalPath, "meta", entry.Meta, pair.Meta, mismatches);
            }
            catch (IOException)
            {
                mismatches.Add(new RealSampleVerificationMismatch(
                    entry.LogicalPath,
                    "pair",
                    "read_failed"));
            }
            catch (UnauthorizedAccessException)
            {
                mismatches.Add(new RealSampleVerificationMismatch(
                    entry.LogicalPath,
                    "pair",
                    "read_failed"));
            }
            catch (InvalidOperationException)
            {
                mismatches.Add(new RealSampleVerificationMismatch(
                    entry.LogicalPath,
                    "pair",
                    "stability_failed"));
            }

            if (mismatches.Count == entryMismatchCount)
            {
                verifiedEntries++;
            }
        }

        var verification = new RealSampleVerification(
            "parser-selection-real-sample-verification-v1",
            options.RunId,
            DateTimeOffset.UtcNow,
            manifestSha256,
            manifest.Entries.Count,
            verifiedEntries,
            mismatches.Count,
            mismatches.Count == 0,
            mismatches,
            "Independent full source/meta streaming hashes were compared with the captured manifest. No source-project path was written, and no source content is embedded in this verification report.");
        RealSampleReportWriter.WriteVerification(layout, verification);
        Console.WriteLine($"verified={verifiedEntries}/{manifest.Entries.Count}");
        Console.WriteLine($"mismatches={mismatches.Count}");
        Console.WriteLine($"manifest_sha256={manifestSha256}");
        return mismatches.Count == 0 ? 0 : 4;
    }

    private static EnumeratedProject EnumerateProject(string sourceProjectRoot)
    {
        var assetsRoot = Path.Combine(sourceProjectRoot, "Assets");
        AssertNotReparsePoint(sourceProjectRoot);
        AssertNotReparsePoint(assetsRoot);

        var candidates = new List<RealSampleCandidate>();
        long sourceFileCount = 0;
        long missingMetaFileCount = 0;
        long sourceBytes = 0;
        foreach (var path in EnumerateFilesWithoutReparsePoints(assetsRoot))
        {
            if (path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var source = CaptureSignature(path);
            sourceFileCount++;
            sourceBytes = checked(sourceBytes + source.Bytes);
            var metaPath = path + ".meta";
            if (!File.Exists(metaPath))
            {
                missingMetaFileCount++;
                continue;
            }
            AssertNotReparsePoint(metaPath);
            var meta = CaptureSignature(metaPath);
            var logicalPath = NormalizeLogicalPath(Path.GetRelativePath(sourceProjectRoot, path));
            var classification = ResourceClassify(path);
            candidates.Add(new RealSampleCandidate(
                logicalPath,
                path,
                metaPath,
                Path.GetExtension(path).ToLowerInvariant(),
                classification.ResourceClass,
                classification.IsYaml,
                source.Bytes,
                meta.Bytes));
        }

        return new EnumeratedProject(
            candidates,
            sourceFileCount,
            missingMetaFileCount,
            sourceBytes);
    }

    private static Dictionary<string, ScreenedCandidate> ScreenYamlCandidates(
        IReadOnlyList<RealSampleCandidate> candidates,
        long maximumBytes,
        YamlDotNetEventAdapter adapter)
    {
        var pool = candidates
            .Where(value => value.IsYaml)
            .GroupBy(value => value.ResourceClass, StringComparer.Ordinal)
            .SelectMany(value => SelectEvenly(
                value.OrderBy(item => item.SourceBytes)
                    .ThenBy(item => item.LogicalPath, StringComparer.Ordinal)
                    .ToArray(),
                ScreeningCandidatesPerYamlClass))
            .DistinctBy(value => value.LogicalPath, StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value.LogicalPath, StringComparer.Ordinal)
            .ToArray();

        var results = new Dictionary<string, ScreenedCandidate>(StringComparer.OrdinalIgnoreCase);
        foreach (var candidate in pool)
        {
            RealSampleScreening screening;
            if (candidate.SourceBytes > maximumBytes)
            {
                screening = new RealSampleScreening(
                    "skipped",
                    "input_size_limit",
                    null,
                    null,
                    null,
                    null,
                    null);
            }
            else
            {
                var before = CaptureSignature(candidate.SourcePath);
                var outcome = adapter.Parse(
                    candidate.SourcePath,
                    CancellationToken.None,
                    maximumBytes);
                var after = CaptureSignature(candidate.SourcePath);
                if (before != after)
                {
                    screening = new RealSampleScreening(
                        "failed",
                        "changed_during_screening",
                        null,
                        null,
                        null,
                        null,
                        null);
                }
                else if (outcome.Success && outcome.Summary != null)
                {
                    var summary = outcome.Summary;
                    screening = new RealSampleScreening(
                        "parsed",
                        null,
                        summary.EventCount,
                        summary.DocumentCount,
                        summary.MaxScalarChars,
                        summary.GuidTokenCount,
                        summary.GuidTokenCount * 1024d * 1024d /
                        Math.Max(1L, candidate.SourceBytes));
                }
                else
                {
                    screening = new RealSampleScreening(
                        "failed",
                        outcome.FailureCode ?? "unknown_parser_failure",
                        null,
                        null,
                        null,
                        null,
                        null);
                }
            }
            results.Add(candidate.LogicalPath, new ScreenedCandidate(candidate, screening));
        }
        return results;
    }

    private static Dictionary<string, SelectedCandidate> SelectCandidates(
        IReadOnlyList<RealSampleCandidate> candidates,
        IReadOnlyDictionary<string, ScreenedCandidate> screenings,
        int maximumSamples)
    {
        var selected = new Dictionary<string, SelectedCandidate>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in candidates
                     .GroupBy(value => value.ResourceClass, StringComparer.Ordinal)
                     .OrderBy(value => value.Key, StringComparer.Ordinal))
        {
            var ordered = group.OrderBy(value => value.SourceBytes)
                .ThenBy(value => value.LogicalPath, StringComparer.Ordinal)
                .ToArray();
            foreach (var (name, quantile) in Quantiles)
            {
                AddSelection(selected, AtQuantile(ordered, quantile), "size_" + name);
            }
        }

        var parsed = screenings.Values
            .Where(value => value.Screening.Status == "parsed")
            .ToArray();
        AddScreeningQuantiles(
            selected,
            parsed.OrderBy(value => value.Screening.MaxScalarChars)
                .ThenBy(value => value.Candidate.SourceBytes)
                .ThenBy(value => value.Candidate.LogicalPath, StringComparer.Ordinal)
                .ToArray(),
            "scalar");
        AddScreeningQuantiles(
            selected,
            parsed.OrderBy(value => value.Screening.GuidTokensPerMiB)
                .ThenBy(value => value.Screening.GuidTokenCount)
                .ThenBy(value => value.Candidate.LogicalPath, StringComparer.Ordinal)
                .ToArray(),
            "reference_density");

        var failureSamples = screenings.Values
            .Where(value => value.Screening.FailureCode != null)
            .GroupBy(value => value.Screening.FailureCode!, StringComparer.Ordinal)
            .OrderBy(value => value.Key, StringComparer.Ordinal)
            .Select(value => value
                .OrderByDescending(item => item.Candidate.SourceBytes)
                .ThenBy(item => item.Candidate.LogicalPath, StringComparer.Ordinal)
                .First())
            .Take(MaximumScreeningFailureSamples);
        foreach (var failure in failureSamples)
        {
            AddSelection(
                selected,
                failure.Candidate,
                "parser_screen_failure:" + failure.Screening.FailureCode);
        }

        if (selected.Count > maximumSamples)
        {
            throw new InvalidOperationException(
                $"Required stratified sample has {selected.Count} entries, exceeding max {maximumSamples}.");
        }
        return selected;
    }

    private static void AddScreeningQuantiles(
        IDictionary<string, SelectedCandidate> selected,
        IReadOnlyList<ScreenedCandidate> ordered,
        string prefix)
    {
        if (ordered.Count == 0)
        {
            return;
        }
        foreach (var (name, quantile) in Quantiles)
        {
            AddSelection(
                selected,
                AtQuantile(ordered, quantile).Candidate,
                prefix + "_" + name);
        }
    }

    private static void AddSelection(
        IDictionary<string, SelectedCandidate> selected,
        RealSampleCandidate candidate,
        string reason)
    {
        if (!selected.TryGetValue(candidate.LogicalPath, out var existing))
        {
            existing = new SelectedCandidate(candidate, new HashSet<string>(StringComparer.Ordinal));
            selected.Add(candidate.LogicalPath, existing);
        }
        existing.Reasons.Add(reason);
    }

    private static RealSampleEntry CreateEntry(
        string logicalPath,
        SelectedCandidate selected,
        IReadOnlyDictionary<string, ScreenedCandidate> screenings)
    {
        var pair = HashPair(selected.Candidate);
        screenings.TryGetValue(logicalPath, out var screened);
        return new RealSampleEntry(
            logicalPath,
            selected.Candidate.Extension,
            selected.Candidate.ResourceClass,
            pair.MetaGuid,
            selected.Reasons.OrderBy(value => value, StringComparer.Ordinal).ToArray(),
            pair.Source,
            pair.Meta,
            screened?.Screening);
    }

    private static HashedPair HashPair(RealSampleCandidate candidate)
    {
        var firstMeta = HashStable(candidate.MetaPath);
        var metaGuid = ProbeMetaGuid(candidate.MetaPath);
        var source = HashStable(candidate.SourcePath);
        var secondMeta = HashStable(candidate.MetaPath);
        if (!DigestMatches(firstMeta, secondMeta))
        {
            throw new InvalidOperationException("Meta changed while the source/meta pair was captured.");
        }
        return new HashedPair(source, firstMeta, metaGuid);
    }

    private static RealSampleFileDigest HashStable(string path)
    {
        var before = CaptureSignature(path);
        var buffer = ArrayPool<byte>.Shared.Rent(HashBufferBytes);
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            long totalBytes = 0;
            using (var stream = new FileStream(
                       path,
                       FileMode.Open,
                       FileAccess.Read,
                       FileShare.ReadWrite | FileShare.Delete,
                       HashBufferBytes,
                       FileOptions.SequentialScan))
            {
                if (stream.Length != before.Bytes)
                {
                    throw new InvalidOperationException("File changed before streaming hash began.");
                }
                while (true)
                {
                    var read = stream.Read(buffer, 0, buffer.Length);
                    if (read == 0)
                    {
                        break;
                    }
                    hash.AppendData(buffer, 0, read);
                    totalBytes = checked(totalBytes + read);
                }
                if (stream.Length != before.Bytes || totalBytes != before.Bytes)
                {
                    throw new InvalidOperationException("File length changed during streaming hash.");
                }
            }

            var after = CaptureSignature(path);
            if (before != after)
            {
                throw new InvalidOperationException("File path signature changed during streaming hash.");
            }
            return new RealSampleFileDigest(
                before.Bytes,
                Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant(),
                new DateTimeOffset(before.LastWriteUtcTicks, TimeSpan.Zero));
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }
    }

    private static string? ProbeMetaGuid(string path)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            4096,
            FileOptions.SequentialScan);
        using var reader = new StreamReader(
            stream,
            new UTF8Encoding(false, true),
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 4096,
            leaveOpen: false);
        var line = new StringBuilder(128);
        var lineOverflow = false;
        for (var count = 0; count < MetaGuidProbeCharacters; count++)
        {
            var value = reader.Read();
            if (value < 0)
            {
                return lineOverflow ? null : ParseMetaGuid(line.ToString());
            }
            if (value == '\n')
            {
                if (!lineOverflow && ParseMetaGuid(line.ToString()) is { } guid)
                {
                    return guid;
                }
                line.Clear();
                lineOverflow = false;
                continue;
            }
            if (value == '\r')
            {
                continue;
            }
            if (line.Length < 128)
            {
                line.Append((char)value);
            }
            else
            {
                lineOverflow = true;
            }
        }
        return null;
    }

    private static string? ParseMetaGuid(string line)
    {
        const string prefix = "guid: ";
        if (!line.StartsWith(prefix, StringComparison.Ordinal) ||
            line.Length != prefix.Length + 32)
        {
            return null;
        }
        var value = line[prefix.Length..];
        return value.All(Uri.IsHexDigit) ? value.ToLowerInvariant() : null;
    }

    private static void CompareDigest(
        string logicalPath,
        string input,
        RealSampleFileDigest expected,
        RealSampleFileDigest actual,
        ICollection<RealSampleVerificationMismatch> mismatches)
    {
        if (expected.Bytes != actual.Bytes)
        {
            mismatches.Add(new RealSampleVerificationMismatch(logicalPath, input, "length_drift"));
        }
        if (expected.LastWriteUtc != actual.LastWriteUtc)
        {
            mismatches.Add(new RealSampleVerificationMismatch(logicalPath, input, "time_drift"));
        }
        if (!string.Equals(expected.Sha256, actual.Sha256, StringComparison.Ordinal))
        {
            mismatches.Add(new RealSampleVerificationMismatch(logicalPath, input, "hash_drift"));
        }
    }

    private static void ValidateManifestIdentity(
        RealSampleVerifyOptions options,
        RealSampleManifest manifest)
    {
        if (!string.Equals(
                manifest.Schema,
                "parser-selection-real-sample-manifest-v1",
                StringComparison.Ordinal) ||
            !string.Equals(manifest.RunId, options.RunId, StringComparison.Ordinal) ||
            !string.Equals(manifest.LogicalRoot, "Assets", StringComparison.Ordinal) ||
            !string.Equals(
                manifest.SourceProjectName,
                new DirectoryInfo(options.SourceProjectRoot).Name,
                StringComparison.Ordinal) ||
            manifest.Entries.Count > manifest.MaximumSamples ||
            manifest.Entries.Select(value => value.LogicalPath)
                .Distinct(StringComparer.OrdinalIgnoreCase).Count() != manifest.Entries.Count)
        {
            throw new InvalidOperationException("Real-sample manifest identity or bounds are invalid.");
        }
    }

    private static RealSampleCandidate ResolveCandidate(
        string sourceProjectRoot,
        RealSampleEntry entry)
    {
        if (!entry.LogicalPath.StartsWith("Assets/", StringComparison.Ordinal) ||
            entry.LogicalPath.Contains('\\'))
        {
            throw new InvalidOperationException("Manifest logical path is invalid.");
        }
        var assetsRoot = Path.GetFullPath(Path.Combine(sourceProjectRoot, "Assets"));
        var sourcePath = Path.GetFullPath(Path.Combine(
            sourceProjectRoot,
            entry.LogicalPath.Replace('/', Path.DirectorySeparatorChar)));
        if (!sourcePath.StartsWith(
                assetsRoot + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Manifest logical path escapes Assets.");
        }
        var metaPath = sourcePath + ".meta";
        AssertPathHasNoReparsePoint(sourceProjectRoot, sourcePath);
        AssertPathHasNoReparsePoint(sourceProjectRoot, metaPath);
        return new RealSampleCandidate(
            entry.LogicalPath,
            sourcePath,
            metaPath,
            entry.Extension,
            entry.ResourceClass,
            entry.ResourceClass.StartsWith("unity_yaml_", StringComparison.Ordinal),
            entry.Source.Bytes,
            entry.Meta.Bytes);
    }

    private static IReadOnlyList<RealSampleClassDistribution> SummarizeClasses(
        IEnumerable<RealSampleCandidate> candidates)
    {
        return candidates.GroupBy(value => value.ResourceClass, StringComparer.Ordinal)
            .Select(value => new RealSampleClassDistribution(
                value.Key,
                value.LongCount(),
                value.Sum(item => item.SourceBytes)))
            .OrderBy(value => value.ResourceClass, StringComparer.Ordinal)
            .ToArray();
    }

    private static IReadOnlyList<RealSampleClassDistribution> SummarizeSelectedClasses(
        IEnumerable<RealSampleEntry> entries)
    {
        return entries.GroupBy(value => value.ResourceClass, StringComparer.Ordinal)
            .Select(value => new RealSampleClassDistribution(
                value.Key,
                value.LongCount(),
                value.Sum(item => item.Source.Bytes)))
            .OrderBy(value => value.ResourceClass, StringComparer.Ordinal)
            .ToArray();
    }

    private static IEnumerable<string> EnumerateFilesWithoutReparsePoints(string root)
    {
        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            foreach (var directory in Directory.EnumerateDirectories(current))
            {
                AssertNotReparsePoint(directory);
                pending.Push(directory);
            }
            foreach (var file in Directory.EnumerateFiles(current))
            {
                AssertNotReparsePoint(file);
                yield return file;
            }
        }
    }

    private static IEnumerable<T> SelectEvenly<T>(IReadOnlyList<T> values, int maximum)
    {
        if (values.Count <= maximum)
        {
            return values;
        }
        return Enumerable.Range(0, maximum)
            .Select(index => AtQuantile(values, index / (double)(maximum - 1)))
            .ToArray();
    }

    private static T AtQuantile<T>(IReadOnlyList<T> values, double quantile)
    {
        if (values.Count == 0)
        {
            throw new InvalidOperationException("Cannot select a quantile from an empty set.");
        }
        var index = (int)Math.Round(
            (values.Count - 1) * quantile,
            MidpointRounding.AwayFromZero);
        return values[index];
    }

    private static string NormalizeLogicalPath(string relativePath)
    {
        var normalized = relativePath.Replace(Path.DirectorySeparatorChar, '/');
        if (!normalized.StartsWith("Assets/", StringComparison.Ordinal) ||
            normalized.Contains("../", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Enumerated source path escaped Assets.");
        }
        return normalized;
    }

    private static FileSignature CaptureSignature(string path)
    {
        var info = new FileInfo(path);
        info.Refresh();
        if (!info.Exists)
        {
            throw new IOException("File is missing during real-sample capture.");
        }
        if ((info.Attributes & FileAttributes.ReparsePoint) != 0)
        {
            throw new InvalidOperationException("Real-sample input is a reparse point.");
        }
        return new FileSignature(info.Length, info.LastWriteTimeUtc.Ticks);
    }

    private static void AssertNotReparsePoint(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
        {
            throw new InvalidOperationException("Real-sample scope crosses a reparse point.");
        }
    }

    private static void AssertPathHasNoReparsePoint(string projectRoot, string path)
    {
        var relative = Path.GetRelativePath(projectRoot, path);
        if (relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative))
        {
            throw new InvalidOperationException("Real-sample input path escapes the source project.");
        }
        var current = projectRoot;
        foreach (var segment in relative.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            AssertNotReparsePoint(current);
        }
    }

    private static (string ResourceClass, bool IsYaml) ResourceClassify(string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();
        return extension switch
        {
            ".prefab" => ("unity_yaml_prefab", true),
            ".unity" => ("unity_yaml_scene", true),
            ".mat" => ("unity_yaml_material", true),
            ".asset" => ("unity_yaml_asset", true),
            ".anim" => ("unity_yaml_animation", true),
            ".controller" => ("unity_yaml_controller", true),
            ".cs" => ("code_target_monoscript", false),
            ".shader" or ".compute" or ".cginc" or ".hlsl" or ".glslinc" or
                ".raytrace" or ".shadergraph" or ".shadersubgraph" =>
                ("code_target_shader", false),
            ".png" or ".tga" or ".jpg" or ".jpeg" or ".psd" or ".tif" or
                ".tiff" or ".exr" or ".hdr" or ".dds" or ".bmp" or ".gif" =>
                ("opaque_texture", false),
            ".fbx" or ".obj" or ".dae" or ".blend" or ".3ds" =>
                ("opaque_model", false),
            ".wav" or ".mp3" or ".ogg" or ".aiff" or ".aif" or ".mod" or
                ".it" or ".s3m" or ".xm" =>
                ("opaque_audio", false),
            ".mp4" or ".mov" or ".webm" or ".avi" or ".asf" or ".mpeg" or
                ".mpg" or ".ogv" =>
                ("opaque_video", false),
            _ => ("opaque_other", false)
        };
    }

    private static bool DigestMatches(RealSampleFileDigest first, RealSampleFileDigest second)
    {
        return first.Bytes == second.Bytes &&
               first.LastWriteUtc == second.LastWriteUtc &&
               string.Equals(first.Sha256, second.Sha256, StringComparison.Ordinal);
    }

    private sealed record EnumeratedProject(
        IReadOnlyList<RealSampleCandidate> Candidates,
        long EnumeratedSourceFileCount,
        long MissingMetaFileCount,
        long EnumeratedSourceBytes);

    private sealed record RealSampleCandidate(
        string LogicalPath,
        string SourcePath,
        string MetaPath,
        string Extension,
        string ResourceClass,
        bool IsYaml,
        long SourceBytes,
        long MetaBytes);

    private sealed record ScreenedCandidate(
        RealSampleCandidate Candidate,
        RealSampleScreening Screening);

    private sealed record SelectedCandidate(
        RealSampleCandidate Candidate,
        HashSet<string> Reasons);

    private sealed record HashedPair(
        RealSampleFileDigest Source,
        RealSampleFileDigest Meta,
        string? MetaGuid);

    private readonly record struct FileSignature(
        long Bytes,
        long LastWriteUtcTicks);
}
