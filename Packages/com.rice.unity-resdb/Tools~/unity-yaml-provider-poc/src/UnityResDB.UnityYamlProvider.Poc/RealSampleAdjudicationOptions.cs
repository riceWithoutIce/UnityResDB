using System.Globalization;
using System.Text.RegularExpressions;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record ComparisonAddendumCreateOptions(
    string SourceProjectRoot,
    string OutputProjectRoot,
    string RunId,
    string ComparisonRequestPath,
    int PerFileTimeoutSeconds,
    int StageTimeoutSeconds,
    long MaximumWorkingSetBytes)
{
    public static ComparisonAddendumCreateOptions Parse(string[] args)
    {
        var values = RealSampleArguments.Parse(
            args,
            "--source-project-root",
            "--output-project-root",
            "--run-id",
            "--comparison-request-path",
            "--per-file-timeout-seconds",
            "--stage-timeout-seconds",
            "--max-working-set-mib");
        var outputRoot = RealSampleArguments.ProjectRoot(values, "--output-project-root");
        return new ComparisonAddendumCreateOptions(
            RealSampleArguments.ProjectRoot(values, "--source-project-root"),
            outputRoot,
            RealSampleArguments.RunId(values),
            RealSampleArguments.LibraryInputPath(
                outputRoot,
                RealSampleArguments.Required(values, "--comparison-request-path")),
            RealSampleArguments.Integer(values, "--per-file-timeout-seconds", 1, 120),
            RealSampleArguments.Integer(values, "--stage-timeout-seconds", 10, 600),
            RealSampleArguments.Mebibytes(values, "--max-working-set-mib", 64, 4096));
    }
}

internal sealed record RealSampleAdjudicationOptions(
    string SourceProjectRoot,
    string OutputProjectRoot,
    string RunId,
    string ManifestPath,
    string VerificationPath,
    string ComparisonAddendumPath,
    int MaximumSourceBytes,
    int LargeSourceBytes,
    int PerFileTimeoutSeconds,
    int StageTimeoutSeconds,
    long MaximumWorkingSetBytes)
{
    public static RealSampleAdjudicationOptions Parse(string[] args)
    {
        var values = RealSampleArguments.Parse(
            args,
            "--source-project-root",
            "--output-project-root",
            "--run-id",
            "--manifest-path",
            "--verification-path",
            "--comparison-addendum-path",
            "--max-source-mib",
            "--large-source-mib",
            "--per-file-timeout-seconds",
            "--stage-timeout-seconds",
            "--max-working-set-mib");
        var outputRoot = RealSampleArguments.ProjectRoot(values, "--output-project-root");
        var maximumSourceBytes = RealSampleArguments.Mebibytes(
            values,
            "--max-source-mib",
            1,
            2047);
        if (maximumSourceBytes > int.MaxValue)
        {
            throw new ArgumentException("--max-source-mib exceeds the supported byte range.");
        }
        var largeSourceBytes = RealSampleArguments.Mebibytes(
            values,
            "--large-source-mib",
            1,
            2047);
        if (largeSourceBytes > int.MaxValue)
        {
            throw new ArgumentException("--large-source-mib exceeds the supported byte range.");
        }

        return new RealSampleAdjudicationOptions(
            RealSampleArguments.ProjectRoot(values, "--source-project-root"),
            outputRoot,
            RealSampleArguments.RunId(values),
            RealSampleArguments.LibraryInputPath(
                outputRoot,
                RealSampleArguments.Required(values, "--manifest-path")),
            RealSampleArguments.LibraryInputPath(
                outputRoot,
                RealSampleArguments.Required(values, "--verification-path")),
            RealSampleArguments.LibraryInputPath(
                outputRoot,
                RealSampleArguments.Required(values, "--comparison-addendum-path")),
            checked((int)maximumSourceBytes),
            checked((int)largeSourceBytes),
            RealSampleArguments.Integer(values, "--per-file-timeout-seconds", 1, 120),
            RealSampleArguments.Integer(values, "--stage-timeout-seconds", 10, 600),
            RealSampleArguments.Mebibytes(values, "--max-working-set-mib", 64, 4096));
    }
}

internal static class RealSampleArguments
{
    private static readonly Regex RunIdPattern = new(
        "^[0-9]{8}T[0-9]{9}Z$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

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
            if (!name.StartsWith("--", StringComparison.Ordinal) || !allowed.Contains(name))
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
        var runId = Required(values, "--run-id");
        if (!RunIdPattern.IsMatch(runId))
        {
            throw new ArgumentException("RunId must use yyyyMMddTHHmmssfffZ.");
        }

        return runId;
    }

    public static int Integer(
        IReadOnlyDictionary<string, string> values,
        string name,
        int minimum,
        int maximum)
    {
        var raw = Required(values, name);
        if (!int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ||
            value < minimum || value > maximum)
        {
            throw new ArgumentException($"{name} must be between {minimum} and {maximum}.");
        }

        return value;
    }

    public static long Mebibytes(
        IReadOnlyDictionary<string, string> values,
        string name,
        int minimum,
        int maximum)
    {
        return checked((long)Integer(values, name, minimum, maximum) * 1024L * 1024L);
    }

    public static string LibraryInputPath(string outputProjectRoot, string value)
    {
        var libraryRoot = Path.GetFullPath(Path.Combine(outputProjectRoot, "Library", "ResDB"));
        var path = Path.GetFullPath(value);
        if (!path.StartsWith(
                libraryRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Real-sample inputs must remain below output Library/ResDB.");
        }

        AssertNoReparsePoint(outputProjectRoot, path);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Real-sample input is missing.", path);
        }

        return path;
    }

    public static void AssertNoReparsePoint(string root, string target)
    {
        var relative = Path.GetRelativePath(root, target);
        if (relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative))
        {
            throw new InvalidOperationException("Path escaped its owned root.");
        }

        var current = root;
        foreach (var segment in relative.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if ((Directory.Exists(current) || File.Exists(current)) &&
                (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidOperationException("Path crosses a reparse point.");
            }
        }
    }
}

internal sealed record RealSampleAdjudicationLayout(
    string OutputProjectRoot,
    string ReportsRoot,
    string ReportRunRoot)
{
    public static RealSampleAdjudicationLayout Create(string outputProjectRoot, string runId)
    {
        var reportsRoot = Path.GetFullPath(Path.Combine(
            outputProjectRoot,
            "Library",
            "ResDB",
            "reports",
            "unity-yaml-provider-v1"));
        var runRoot = Path.GetFullPath(Path.Combine(reportsRoot, "runs", runId));
        var layout = new RealSampleAdjudicationLayout(outputProjectRoot, reportsRoot, runRoot);
        layout.EnsureOwnedDirectory(runRoot);
        return layout;
    }

    public string AssertOwnedPath(string path)
    {
        var fullPath = Path.GetFullPath(path);
        if (!fullPath.StartsWith(
                ReportsRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Provider real-sample output escaped its report root.");
        }

        return fullPath;
    }

    private void EnsureOwnedDirectory(string path)
    {
        var ownedPath = AssertOwnedPath(path);
        RealSampleArguments.AssertNoReparsePoint(OutputProjectRoot, ownedPath);
        Directory.CreateDirectory(ownedPath);
        RealSampleArguments.AssertNoReparsePoint(OutputProjectRoot, ownedPath);
    }
}
