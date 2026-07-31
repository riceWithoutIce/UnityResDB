using System.Globalization;
using System.Text.RegularExpressions;

namespace Rice.UnityResDB.StableReader;

internal sealed record PocOptions(
    string ProjectRoot,
    string RunId,
    int LargeFileMiB,
    int QuietWindowMilliseconds,
    int MaxRetries)
{
    private static readonly Regex RunIdPattern = new(
        "^[0-9]{8}T[0-9]{9}Z$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static PocOptions Parse(string[] args)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < args.Length; index += 2)
        {
            if (index + 1 >= args.Length || !args[index].StartsWith("--", StringComparison.Ordinal))
            {
                throw new ArgumentException("Arguments must use --name value pairs.");
            }

            if (!values.TryAdd(args[index], args[index + 1]))
            {
                throw new ArgumentException($"Duplicate argument: {args[index]}");
            }
        }

        var allowed = new HashSet<string>(StringComparer.Ordinal)
        {
            "--project-root",
            "--run-id",
            "--large-file-mib",
            "--quiet-window-ms",
            "--max-retries"
        };
        var unknown = values.Keys.Where(value => !allowed.Contains(value)).ToArray();
        if (unknown.Length != 0)
        {
            throw new ArgumentException("Unknown arguments: " + string.Join(", ", unknown));
        }

        var projectRoot = Path.GetFullPath(Required(values, "--project-root"))
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var runId = Required(values, "--run-id");
        if (!RunIdPattern.IsMatch(runId))
        {
            throw new ArgumentException("RunId must use yyyyMMddTHHmmssfffZ.");
        }

        return new PocOptions(
            projectRoot,
            runId,
            ParseInteger(values, "--large-file-mib", 1, 64),
            ParseInteger(values, "--quiet-window-ms", 1, 5000),
            ParseInteger(values, "--max-retries", 0, 8));
    }

    private static string Required(IReadOnlyDictionary<string, string> values, string name)
    {
        if (!values.TryGetValue(name, out var value) || string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"Required argument is missing: {name}");
        }

        return value;
    }

    private static int ParseInteger(
        IReadOnlyDictionary<string, string> values,
        string name,
        int minimum,
        int maximum)
    {
        var text = Required(values, name);
        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ||
            value < minimum || value > maximum)
        {
            throw new ArgumentException($"{name} must be between {minimum} and {maximum}.");
        }

        return value;
    }
}

internal sealed record PocLayout(
    string ProjectRoot,
    string PocRoot,
    string ReportsRoot,
    string FixtureRunRoot,
    string ReportRunRoot)
{
    public static PocLayout Create(PocOptions options)
    {
        foreach (var directory in new[] { "Assets", "Packages", "ProjectSettings" })
        {
            if (!Directory.Exists(Path.Combine(options.ProjectRoot, directory)))
            {
                throw new InvalidOperationException(
                    $"ProjectRoot is not a Unity project. Missing: {directory}");
            }
        }

        var generatedRoot = Path.Combine(options.ProjectRoot, "Library", "ResDB");
        var pocRoot = Path.GetFullPath(Path.Combine(generatedRoot, "poc", "stable-reader-v1"));
        var reportsRoot = Path.GetFullPath(Path.Combine(generatedRoot, "reports", "stable-reader-v1"));
        var layout = new PocLayout(
            options.ProjectRoot,
            pocRoot,
            reportsRoot,
            Path.Combine(pocRoot, "fixtures", "runs", options.RunId),
            Path.Combine(reportsRoot, "runs", options.RunId));
        layout.EnsureOwnedDirectory(layout.FixtureRunRoot);
        layout.EnsureOwnedDirectory(layout.ReportRunRoot);
        return layout;
    }

    public string AssertOwnedPath(string path)
    {
        var fullPath = Path.GetFullPath(path);
        if (!IsWithin(fullPath, PocRoot) && !IsWithin(fullPath, ReportsRoot))
        {
            throw new InvalidOperationException(
                $"Stable Reader POC path escapes project Library/ResDB: {fullPath}");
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

    private void AssertNoReparsePoint(string target)
    {
        var generatedRoot = Path.GetFullPath(Path.Combine(ProjectRoot, "Library", "ResDB"));
        var relative = Path.GetRelativePath(generatedRoot, target);
        if (relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative))
        {
            throw new InvalidOperationException($"POC target escapes Library/ResDB: {target}");
        }

        var current = generatedRoot;
        foreach (var segment in relative.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if ((Directory.Exists(current) || File.Exists(current)) &&
                (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidOperationException($"POC path crosses a reparse point: {current}");
            }
        }
    }

    private static bool IsWithin(string path, string root)
    {
        var normalizedRoot = Path.GetFullPath(root)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return path.StartsWith(
            normalizedRoot + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase);
    }
}
