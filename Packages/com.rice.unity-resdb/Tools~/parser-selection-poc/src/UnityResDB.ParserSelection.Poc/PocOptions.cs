using System.Globalization;
using System.Text.RegularExpressions;

namespace Rice.UnityResDB.ParserSelection;

internal sealed record PocOptions(
    string ProjectRoot,
    string RunId,
    int[] LargeScalarMiB,
    int CancellationScalarMiB)
{
    private static readonly Regex RunIdPattern = new(
        "^[0-9]{8}T[0-9]{9}Z$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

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
            "--large-scalar-mib",
            "--cancellation-scalar-mib"
        };
        var unknown = values.Keys.Where(value => !allowed.Contains(value)).ToArray();
        if (unknown.Length != 0)
        {
            throw new ArgumentException("Unknown arguments: " + string.Join(", ", unknown));
        }

        var projectRoot = Required(values, "--project-root");
        var runId = Required(values, "--run-id");
        if (!RunIdPattern.IsMatch(runId))
        {
            throw new ArgumentException("RunId must use yyyyMMddTHHmmssfffZ.");
        }

        var sizes = Required(values, "--large-scalar-mib")
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(value => ParseSize(value, "large scalar"))
            .Distinct()
            .Order()
            .ToArray();
        if (sizes.Length == 0)
        {
            throw new ArgumentException("At least one large scalar size is required.");
        }

        var cancellationSize = ParseSize(
            Required(values, "--cancellation-scalar-mib"),
            "cancellation scalar");
        return new PocOptions(
            Path.GetFullPath(projectRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            runId,
            sizes,
            cancellationSize);
    }

    private static string Required(IReadOnlyDictionary<string, string> values, string name)
    {
        if (!values.TryGetValue(name, out var value) || string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"Required argument is missing: {name}");
        }
        return value;
    }

    private static int ParseSize(string value, string context)
    {
        if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var size) ||
            size is < 1 or > 64)
        {
            throw new ArgumentException($"{context} size must be between 1 and 64 MiB.");
        }
        return size;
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
        var pocRoot = Path.GetFullPath(Path.Combine(generatedRoot, "poc", "parser-selection-v1"));
        var reportsRoot = Path.GetFullPath(Path.Combine(generatedRoot, "reports", "parser-selection-v1"));
        var fixtureRunRoot = Path.Combine(pocRoot, "fixtures", "runs", options.RunId);
        var reportRunRoot = Path.Combine(reportsRoot, "runs", options.RunId);
        var layout = new PocLayout(
            options.ProjectRoot,
            pocRoot,
            reportsRoot,
            fixtureRunRoot,
            reportRunRoot);

        layout.EnsureOwnedDirectory(fixtureRunRoot);
        layout.EnsureOwnedDirectory(reportRunRoot);
        return layout;
    }

    public string AssertOwnedPath(string path)
    {
        var fullPath = Path.GetFullPath(path);
        if (!IsWithin(fullPath, PocRoot) && !IsWithin(fullPath, ReportsRoot))
        {
            throw new InvalidOperationException($"POC path escapes project Library/ResDB: {fullPath}");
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
        var relative = Path.GetRelativePath(ProjectRoot, target);
        if (relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative))
        {
            throw new InvalidOperationException($"POC target escapes project root: {target}");
        }

        var current = ProjectRoot;
        foreach (var segment in relative.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if (Directory.Exists(current) || File.Exists(current))
            {
                var attributes = File.GetAttributes(current);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    throw new InvalidOperationException($"POC path crosses a reparse point: {current}");
                }
            }
        }
    }

    private static bool IsWithin(string path, string root)
    {
        var fullRoot = Path.GetFullPath(root).TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);
        return path.StartsWith(
            fullRoot + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase);
    }
}
