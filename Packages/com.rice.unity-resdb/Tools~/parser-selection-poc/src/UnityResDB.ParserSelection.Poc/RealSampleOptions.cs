using System.Globalization;
using System.Text.RegularExpressions;

namespace Rice.UnityResDB.ParserSelection;

internal sealed record RealSampleCreateOptions(
    string SourceProjectRoot,
    string OutputProjectRoot,
    string RunId,
    int MaxSamples,
    long MaxYamlScanBytes)
{
    public static RealSampleCreateOptions Parse(string[] args)
    {
        var values = RealSampleArguments.Parse(
            args,
            "--source-project-root",
            "--output-project-root",
            "--run-id",
            "--max-samples",
            "--max-yaml-scan-mib");
        return new RealSampleCreateOptions(
            RealSampleArguments.ProjectRoot(values, "--source-project-root"),
            RealSampleArguments.ProjectRoot(values, "--output-project-root"),
            RealSampleArguments.RunId(values),
            RealSampleArguments.Integer(values, "--max-samples", 16, 64),
            checked(
                (long)RealSampleArguments.Integer(
                    values,
                    "--max-yaml-scan-mib",
                    1,
                    64) * 1024L * 1024L));
    }
}

internal sealed record RealSampleVerifyOptions(
    string SourceProjectRoot,
    string OutputProjectRoot,
    string RunId,
    string ManifestPath)
{
    public static RealSampleVerifyOptions Parse(string[] args)
    {
        var values = RealSampleArguments.Parse(
            args,
            "--source-project-root",
            "--output-project-root",
            "--run-id",
            "--manifest-path");
        return new RealSampleVerifyOptions(
            RealSampleArguments.ProjectRoot(values, "--source-project-root"),
            RealSampleArguments.ProjectRoot(values, "--output-project-root"),
            RealSampleArguments.RunId(values),
            Path.GetFullPath(RealSampleArguments.Required(values, "--manifest-path")));
    }
}

internal sealed record RealSampleCompareOptions(
    string SourceProjectRoot,
    string OutputProjectRoot,
    string RunId,
    string ManifestPath,
    string AttemptId)
{
    public static RealSampleCompareOptions Parse(string[] args)
    {
        var values = RealSampleArguments.Parse(
            args,
            "--source-project-root",
            "--output-project-root",
            "--run-id",
            "--manifest-path",
            "--attempt-id");
        return new RealSampleCompareOptions(
            RealSampleArguments.ProjectRoot(values, "--source-project-root"),
            RealSampleArguments.ProjectRoot(values, "--output-project-root"),
            RealSampleArguments.RunId(values),
            Path.GetFullPath(RealSampleArguments.Required(values, "--manifest-path")),
            RealSampleArguments.TimestampIdentifier(values, "--attempt-id"));
    }
}

internal sealed record ParserWorkerOptions(
    string Candidate,
    string InputPath,
    string OutputProjectRoot,
    string ResultPath,
    long MaximumInputBytes)
{
    public static ParserWorkerOptions Parse(string[] args)
    {
        var values = RealSampleArguments.Parse(
            args,
            "--candidate",
            "--input-path",
            "--output-project-root",
            "--result-path",
            "--maximum-input-bytes");
        var candidate = RealSampleArguments.Required(values, "--candidate");
        if (candidate is not ("baseline" or "challenger"))
        {
            throw new ArgumentException("Worker candidate must be baseline or challenger.");
        }

        var outputProjectRoot = RealSampleArguments.ProjectRoot(values, "--output-project-root");
        var resultPath = Path.GetFullPath(RealSampleArguments.Required(values, "--result-path"));
        var generatedRoot = Path.GetFullPath(Path.Combine(outputProjectRoot, "Library", "ResDB"))
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (!resultPath.StartsWith(
                generatedRoot + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Worker result path escapes the output project Library/ResDB.");
        }

        return new ParserWorkerOptions(
            candidate,
            Path.GetFullPath(RealSampleArguments.Required(values, "--input-path")),
            outputProjectRoot,
            resultPath,
            RealSampleArguments.Long(
                values,
                "--maximum-input-bytes",
                1,
                4L * 1024L * 1024L * 1024L));
    }
}

internal static class RealSampleArguments
{
    private static readonly Regex RunIdPattern = new(
        "^[0-9]{8}T[0-9]{9}Z$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static IReadOnlyDictionary<string, string> Parse(
        string[] args,
        params string[] allowedArguments)
    {
        if (args.Length % 2 != 0)
        {
            throw new ArgumentException("Arguments must use --name value pairs.");
        }

        var allowed = new HashSet<string>(allowedArguments, StringComparer.Ordinal);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < args.Length; index += 2)
        {
            var name = args[index];
            if (!name.StartsWith("--", StringComparison.Ordinal))
            {
                throw new ArgumentException("Arguments must use --name value pairs.");
            }
            if (!allowed.Contains(name))
            {
                throw new ArgumentException($"Unknown argument: {name}");
            }
            if (!values.TryAdd(name, args[index + 1]))
            {
                throw new ArgumentException($"Duplicate argument: {name}");
            }
        }
        return values;
    }

    public static string Required(IReadOnlyDictionary<string, string> values, string name)
    {
        if (!values.TryGetValue(name, out var value) || string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"Required argument is missing: {name}");
        }
        return value;
    }

    public static string ProjectRoot(
        IReadOnlyDictionary<string, string> values,
        string name)
    {
        var root = Path.GetFullPath(Required(values, name)).TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);
        foreach (var directory in new[] { "Assets", "Packages", "ProjectSettings" })
        {
            if (!Directory.Exists(Path.Combine(root, directory)))
            {
                throw new InvalidOperationException(
                    $"{name} is not a Unity project. Missing: {directory}");
            }
        }
        return root;
    }

    public static string RunId(IReadOnlyDictionary<string, string> values)
    {
        return TimestampIdentifier(values, "--run-id");
    }

    public static string TimestampIdentifier(
        IReadOnlyDictionary<string, string> values,
        string name)
    {
        var value = Required(values, name);
        if (!RunIdPattern.IsMatch(value))
        {
            throw new ArgumentException($"{name} must use yyyyMMddTHHmmssfffZ.");
        }
        return value;
    }

    public static int Integer(
        IReadOnlyDictionary<string, string> values,
        string name,
        int minimum,
        int maximum)
    {
        var raw = Required(values, name);
        if (!int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ||
            value < minimum ||
            value > maximum)
        {
            throw new ArgumentException(
                $"{name} must be between {minimum} and {maximum}.");
        }
        return value;
    }

    public static long Long(
        IReadOnlyDictionary<string, string> values,
        string name,
        long minimum,
        long maximum)
    {
        var raw = Required(values, name);
        if (!long.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ||
            value < minimum ||
            value > maximum)
        {
            throw new ArgumentException(
                $"{name} must be between {minimum} and {maximum}.");
        }
        return value;
    }
}

internal sealed record RealSampleLayout(
    string OutputProjectRoot,
    string ReportsRoot,
    string ReportRunRoot)
{
    public static RealSampleLayout Create(string outputProjectRoot, string runId)
    {
        var reportsRoot = Path.GetFullPath(Path.Combine(
            outputProjectRoot,
            "Library",
            "ResDB",
            "reports",
            "parser-selection-v1"));
        var reportRunRoot = Path.Combine(reportsRoot, "runs", runId);
        var layout = new RealSampleLayout(outputProjectRoot, reportsRoot, reportRunRoot);
        layout.EnsureOwnedDirectory(reportRunRoot);
        return layout;
    }

    public string AssertOwnedPath(string path)
    {
        var fullPath = Path.GetFullPath(path);
        var fullRoot = ReportsRoot.TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);
        if (!fullPath.StartsWith(
            fullRoot + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Real-sample report path escapes project Library/ResDB: {fullPath}");
        }
        return fullPath;
    }

    public void EnsureOwnedDirectory(string path)
    {
        var fullPath = AssertOwnedPath(path);
        AssertNoReparsePoint(fullPath);
        Directory.CreateDirectory(fullPath);
        AssertNoReparsePoint(fullPath);
    }

    public string CreateComparisonAttemptRoot(string baseCommit, string attemptId)
    {
        if (!string.Equals(baseCommit, "unknown", StringComparison.Ordinal) &&
            (baseCommit.Length != 40 || baseCommit.Any(value => !Uri.IsHexDigit(value))))
        {
            throw new InvalidOperationException(
                "Comparison attempt commit identity must be a full Git object ID or unknown.");
        }
        if (!Regex.IsMatch(
                attemptId,
                "^[0-9]{8}T[0-9]{9}Z$",
                RegexOptions.CultureInvariant))
        {
            throw new InvalidOperationException(
                "Comparison attempt ID must use yyyyMMddTHHmmssfffZ.");
        }

        var parent = AssertOwnedPath(Path.Combine(
            ReportRunRoot,
            "comparison-attempts",
            baseCommit.ToLowerInvariant()));
        EnsureOwnedDirectory(parent);
        var attemptRoot = AssertOwnedPath(Path.Combine(parent, attemptId));
        if (Directory.Exists(attemptRoot) || File.Exists(attemptRoot))
        {
            throw new InvalidOperationException(
                "Comparison attempt evidence already exists and will not be overwritten.");
        }
        Directory.CreateDirectory(attemptRoot);
        AssertNoReparsePoint(attemptRoot);
        return attemptRoot;
    }

    private void AssertNoReparsePoint(string target)
    {
        var relative = Path.GetRelativePath(OutputProjectRoot, target);
        if (relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative))
        {
            throw new InvalidOperationException(
                $"Real-sample report target escapes output project: {target}");
        }

        var current = OutputProjectRoot;
        foreach (var segment in relative.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if ((Directory.Exists(current) || File.Exists(current)) &&
                (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidOperationException(
                    $"Real-sample report path crosses a reparse point: {current}");
            }
        }
    }
}
