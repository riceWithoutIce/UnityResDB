using System.Text.RegularExpressions;

namespace Rice.UnityResDB.FactAggregator;

internal sealed record PocOptions(string ProjectRoot, string RunId)
{
    private static readonly Regex RunIdPattern = new(
        "^[0-9]{8}T[0-9]{9}Z$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static PocOptions Parse(string[] args)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < args.Length; index += 2)
        {
            if (index + 1 >= args.Length ||
                !args[index].StartsWith("--", StringComparison.Ordinal) ||
                !values.TryAdd(args[index], args[index + 1]))
            {
                throw new ArgumentException("Arguments must use unique --name value pairs.");
            }
        }

        var allowed = new HashSet<string>(StringComparer.Ordinal)
        {
            "--project-root",
            "--run-id"
        };
        var unknown = values.Keys.Where(value => !allowed.Contains(value)).ToArray();
        if (unknown.Length != 0)
        {
            throw new ArgumentException("Unknown arguments: " + string.Join(", ", unknown));
        }

        var projectRoot = Path.GetFullPath(Required(values, "--project-root"))
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        foreach (var directory in new[] { "Assets", "Packages", "ProjectSettings" })
        {
            if (!Directory.Exists(Path.Combine(projectRoot, directory)))
            {
                throw new ArgumentException(
                    $"ProjectRoot is not a Unity project. Missing: {directory}");
            }
        }

        var runId = Required(values, "--run-id");
        if (!RunIdPattern.IsMatch(runId))
        {
            throw new ArgumentException("RunId must use yyyyMMddTHHmmssfffZ.");
        }

        return new PocOptions(projectRoot, runId);
    }

    public string CreateFixtureRunRoot()
    {
        return CreateRunRoot("poc", "fact-aggregator-v1");
    }

    public string CreateReportRunRoot()
    {
        return CreateRunRoot("reports", "fact-aggregator-v1");
    }

    public string ConfigureFixtureRuntimeEnvironment(string fixtureRunRoot)
    {
        var expectedRunRoot = Path.GetFullPath(Path.Combine(
            ProjectRoot,
            "Library",
            "ResDB",
            "poc",
            "fact-aggregator-v1",
            "runs",
            RunId));
        var actualRunRoot = Path.GetFullPath(fixtureRunRoot);
        if (!string.Equals(expectedRunRoot, actualRunRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Fixture runtime root differs from the selected run.");
        }

        var tempRoot = Path.GetFullPath(Path.Combine(actualRunRoot, "temp"));
        AssertNoReparsePoint(ProjectRoot, tempRoot);
        Directory.CreateDirectory(tempRoot);
        AssertNoReparsePoint(ProjectRoot, tempRoot);
        foreach (var name in new[] { "TEMP", "TMP", "TMPDIR" })
        {
            Environment.SetEnvironmentVariable(name, tempRoot);
        }

        var observed = Path.GetFullPath(Path.GetTempPath())
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (!string.Equals(observed, tempRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Runtime temp path escaped the fixture run root.");
        }

        return tempRoot;
    }

    private string CreateRunRoot(string category, string suite)
    {
        var generatedRoot = Path.GetFullPath(Path.Combine(ProjectRoot, "Library", "ResDB"));
        var suiteRoot = Path.GetFullPath(Path.Combine(generatedRoot, category, suite));
        var runRoot = Path.GetFullPath(Path.Combine(suiteRoot, "runs", RunId));
        if (!runRoot.StartsWith(
            suiteRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Fact Aggregator output escaped its suite root.");
        }

        AssertNoReparsePoint(ProjectRoot, runRoot);
        Directory.CreateDirectory(runRoot);
        AssertNoReparsePoint(ProjectRoot, runRoot);
        return runRoot;
    }

    private static string Required(IReadOnlyDictionary<string, string> values, string name)
    {
        if (!values.TryGetValue(name, out var value) || string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"Required argument is missing: {name}");
        }

        return value;
    }

    private static void AssertNoReparsePoint(string projectRoot, string target)
    {
        var relative = Path.GetRelativePath(projectRoot, target);
        if (relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative))
        {
            throw new InvalidOperationException("Fact Aggregator output escaped the selected project.");
        }

        var current = projectRoot;
        foreach (var segment in relative.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if ((Directory.Exists(current) || File.Exists(current)) &&
                (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidOperationException(
                    $"Fact Aggregator output crosses a reparse point: {current}");
            }
        }
    }
}
