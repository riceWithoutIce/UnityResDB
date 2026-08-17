using System.Text.RegularExpressions;

namespace Rice.UnityResDB.UnityYamlProvider;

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
                !args[index].StartsWith("--", StringComparison.Ordinal))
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

    public string CreateReportRunRoot()
    {
        var generatedRoot = Path.GetFullPath(Path.Combine(ProjectRoot, "Library", "ResDB"));
        var reportsRoot = Path.GetFullPath(
            Path.Combine(generatedRoot, "reports", "unity-yaml-provider-v1"));
        var reportRunRoot = Path.GetFullPath(Path.Combine(reportsRoot, "runs", RunId));
        if (!reportRunRoot.StartsWith(
            reportsRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Report path escaped the Provider POC root.");
        }

        AssertNoReparsePoint(generatedRoot, reportRunRoot);
        Directory.CreateDirectory(reportRunRoot);
        AssertNoReparsePoint(generatedRoot, reportRunRoot);
        return reportRunRoot;
    }

    public string CreateCorpusRunRoot()
    {
        var generatedRoot = Path.GetFullPath(Path.Combine(ProjectRoot, "Library", "ResDB"));
        var corpusRoot = Path.GetFullPath(
            Path.Combine(generatedRoot, "poc", "unity-yaml-provider-v1", "corpus"));
        var corpusRunRoot = Path.GetFullPath(Path.Combine(corpusRoot, "runs", RunId));
        if (!corpusRunRoot.StartsWith(
            corpusRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Corpus path escaped the Provider POC root.");
        }

        AssertNoReparsePoint(generatedRoot, corpusRunRoot);
        Directory.CreateDirectory(corpusRunRoot);
        AssertNoReparsePoint(generatedRoot, corpusRunRoot);
        return corpusRunRoot;
    }

    public string CreateDocumentRangeCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range",
            "runs");
    }

    public string CreateDocumentRangeReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range",
            "runs");
    }

    public string CreateDocumentRangeV2CorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v2",
            "runs");
    }

    public string CreateDocumentRangeV2ReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v2",
            "runs");
    }

    public string CreateDocumentRangeV3CorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v3",
            "runs");
    }

    public string CreateDocumentRangeV3ReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v3",
            "runs");
    }

    public string CreateDocumentRangeV4ProfileReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "profile-schema",
            "runs");
    }

    public string CreateDocumentRangeV4AdmissionReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "provider-admission",
            "runs");
    }

    public string CreateDocumentRangeV4PlanningCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "automatic-planning",
            "runs");
    }

    public string CreateDocumentRangeV4PlanningReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "automatic-planning",
            "runs");
    }

    public string CreateDocumentRangeV4CapacityAdmissionCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "capacity-admission",
            "runs");
    }

    public string CreateDocumentRangeV4CapacityAdmissionReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "capacity-admission",
            "runs");
    }

    public string CreateDocumentRangeV4RollbackCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "rollback-admission-receipt",
            "runs");
    }

    public string CreateDocumentRangeV4RollbackReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "rollback-admission-receipt",
            "runs");
    }

    public string CreateDocumentRangeV4IntegrityReductionCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "integrity-reduction",
            "runs");
    }

    public string CreateDocumentRangeV4IntegrityReductionReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "integrity-reduction",
            "runs");
    }

    public string CreateDocumentRangeV4CalibrationCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "generated-calibration",
            "runs");
    }

    public string CreateDocumentRangeV4CalibrationReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "generated-calibration",
            "runs");
    }

    public string CreateDocumentRangeV4SceneProfileV2ContractCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "scene-profile-v2-calibration-contract",
            "runs");
    }

    public string CreateDocumentRangeV4SceneProfileV2ContractReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "scene-profile-v2-calibration-contract",
            "runs");
    }

    public string CreateDocumentRangeV4SceneProfileV2CalibrationCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "scene-profile-v2-generated-calibration",
            "runs");
    }

    public string CreateDocumentRangeV4SceneProfileV2CalibrationReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "scene-profile-v2-generated-calibration",
            "runs");
    }

    public string CreateDocumentRangeV4SceneProfileV3ReplacementContractCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "scene-profile-v3-replacement-contract",
            "runs");
    }

    public string CreateDocumentRangeV4SceneProfileV3ReplacementContractReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "scene-profile-v3-replacement-contract",
            "runs");
    }

    public string CreateDocumentRangeV4SceneProfileV3CalibrationCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "scene-profile-v3-generated-calibration",
            "runs");
    }

    public string CreateDocumentRangeV4SceneProfileV3CalibrationReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "scene-profile-v3-generated-calibration",
            "runs");
    }

    public string CreateDocumentRangeV4CrossoverMeasurementContractCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "crossover-measurement-contract",
            "runs");
    }

    public string CreateDocumentRangeV4CrossoverMeasurementContractReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "crossover-measurement-contract",
            "runs");
    }

    public string CreateDocumentRangeV4CrossoverMeasurementCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "crossover-measurement",
            "runs");
    }

    public string CreateDocumentRangeV4CrossoverMeasurementReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "crossover-measurement",
            "runs");
    }

    public string CreateDocumentRangeV4LaneStepMeasurementContractCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "four-to-five-lane-measurement-contract",
            "runs");
    }

    public string CreateDocumentRangeV4LaneStepMeasurementContractReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "four-to-five-lane-measurement-contract",
            "runs");
    }

    public string CreateDocumentRangeV4LaneStepMeasurementCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "four-to-five-lane-measurement",
            "runs");
    }

    public string CreateDocumentRangeV4LaneStepMeasurementReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "four-to-five-lane-measurement",
            "runs");
    }

    public string CreateDocumentRangeV4RealSampleContractCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "representative-scene-entry-contract",
            "runs");
    }

    public string CreateDocumentRangeV4RealSampleContractReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "representative-scene-entry-contract",
            "runs");
    }

    public string CreateDocumentRangeV2RealSampleContractCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v2",
            "real-sample-entry-contract",
            "runs");
    }

    public string CreateDocumentRangeV2RealSampleContractReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v2",
            "real-sample-entry-contract",
            "runs");
    }

    public string CreateDocumentRangeV3RealSampleContractCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v3",
            "real-sample-entry-contract",
            "runs");
    }

    public string CreateDocumentRangeV3RealSampleContractReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v3",
            "real-sample-entry-contract",
            "runs");
    }

    public string CreateDocumentRangeV3ClosureCorpusRunRoot()
    {
        return CreateOwnedRunRoot(
            "poc",
            "unity-yaml-provider-v1",
            "document-range-v3",
            "four-worker-closure",
            "runs");
    }

    public string CreateDocumentRangeV3ClosureReportRunRoot()
    {
        return CreateOwnedRunRoot(
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v3",
            "four-worker-closure",
            "runs");
    }

    private static string Required(IReadOnlyDictionary<string, string> values, string name)
    {
        if (!values.TryGetValue(name, out var value) || string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"Required argument is missing: {name}");
        }

        return value;
    }

    private string CreateOwnedRunRoot(params string[] segments)
    {
        var generatedRoot = Path.GetFullPath(Path.Combine(ProjectRoot, "Library", "ResDB"));
        var parent = generatedRoot;
        foreach (var segment in segments)
        {
            parent = Path.Combine(parent, segment);
        }
        parent = Path.GetFullPath(parent);
        var runRoot = Path.GetFullPath(Path.Combine(parent, RunId));
        if (!runRoot.StartsWith(
            parent.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Document-range path escaped its POC root.");
        }

        AssertNoReparsePoint(generatedRoot, runRoot);
        Directory.CreateDirectory(runRoot);
        AssertNoReparsePoint(generatedRoot, runRoot);
        return runRoot;
    }

    private static void AssertNoReparsePoint(string generatedRoot, string target)
    {
        var relative = Path.GetRelativePath(generatedRoot, target);
        if (relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative))
        {
            throw new InvalidOperationException("Provider POC output escaped Library/ResDB.");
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
                throw new InvalidOperationException(
                    $"Provider POC output crosses a reparse point: {current}");
            }
        }
    }
}
