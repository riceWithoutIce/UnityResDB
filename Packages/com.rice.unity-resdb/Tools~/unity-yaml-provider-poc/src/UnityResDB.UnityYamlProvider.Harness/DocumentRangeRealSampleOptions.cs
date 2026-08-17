namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeRealSampleOptions(
    string SourceProjectRoot,
    string OutputProjectRoot,
    string RunId,
    string ManifestPath,
    string VerificationPath,
    string ComparisonAddendumPath)
{
    public static DocumentRangeRealSampleOptions Parse(string[] args)
    {
        var values = RealSampleArguments.Parse(
            args,
            "--source-project-root",
            "--output-project-root",
            "--run-id",
            "--manifest-path",
            "--verification-path",
            "--comparison-addendum-path");
        var outputRoot = RealSampleArguments.ProjectRoot(values, "--output-project-root");
        return new DocumentRangeRealSampleOptions(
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
                RealSampleArguments.Required(values, "--comparison-addendum-path")));
    }
}

internal sealed record DocumentRangeRealSampleLayout(
    string OutputProjectRoot,
    string ReportsRoot,
    string ReportRunRoot)
{
    public static DocumentRangeRealSampleLayout Create(string outputProjectRoot, string runId)
    {
        var reportsRoot = Path.GetFullPath(Path.Combine(
            outputProjectRoot,
            "Library",
            "ResDB",
            "reports",
            "unity-yaml-provider-v1",
            "document-range",
            "real-sample"));
        var runRoot = Path.GetFullPath(Path.Combine(reportsRoot, "runs", runId));
        var layout = new DocumentRangeRealSampleLayout(outputProjectRoot, reportsRoot, runRoot);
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
            throw new InvalidOperationException(
                "Document-range real-sample output escaped its report root.");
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
