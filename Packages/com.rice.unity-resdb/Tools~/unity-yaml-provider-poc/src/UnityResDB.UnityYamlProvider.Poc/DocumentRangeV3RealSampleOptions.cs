using System.Text.Json;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV3RealSampleOptions(
    string SourceProjectRoot,
    string OutputProjectRoot,
    string RunId,
    string ManifestPath,
    string VerificationPath,
    string ComparisonAddendumPath)
{
    public const string LockedAcknowledgement = "run_locked_maximum_scene_once";

    public static DocumentRangeV3RealSampleOptions Parse(string[] args)
    {
        var values = RealSampleArguments.Parse(
            args,
            "--source-project-root",
            "--output-project-root",
            "--run-id",
            "--manifest-path",
            "--verification-path",
            "--comparison-addendum-path",
            "--acknowledgement");
        if (!string.Equals(
            RealSampleArguments.Required(values, "--acknowledgement"),
            LockedAcknowledgement,
            StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "The locked maximum-Scene acknowledgement is missing or invalid.");
        }

        var outputRoot = RealSampleArguments.ProjectRoot(values, "--output-project-root");
        return new DocumentRangeV3RealSampleOptions(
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

internal sealed record DocumentRangeV3RealSampleProfile(
    string ReportSegment,
    string ExecutionKind,
    bool MaximumSceneExecuted,
    bool EnforceSingleAttempt,
    string ConfigurationIdentity,
    string SuccessDecision,
    string FailureDecision,
    int MaximumMetaBytes,
    int QuietWindowMilliseconds,
    DocumentRangeV3Limits Limits)
{
    public static DocumentRangeV3RealSampleProfile Locked()
    {
        return new DocumentRangeV3RealSampleProfile(
            "real-sample",
            "locked_maximum_scene",
            MaximumSceneExecuted: true,
            EnforceSingleAttempt: true,
            "unity-yaml-document-range-parallelism-v3-isolated-size128m-workers4-deadline120s",
            "eligible_for_integration_planning",
            "reject_document_range_parallelism_v3",
            MaximumMetaBytes: 4 * 1024 * 1024,
            QuietWindowMilliseconds: 25,
            DocumentRangeV3Limits.Locked()).Validate();
    }

    public static DocumentRangeV3RealSampleProfile Synthetic(
        string reportSegment = "real-sample-contract")
    {
        return new DocumentRangeV3RealSampleProfile(
            reportSegment,
            "scaled_synthetic_entry_contract",
            MaximumSceneExecuted: false,
            EnforceSingleAttempt: false,
            "unity-yaml-document-range-parallelism-v3-scaled-entry-contract",
            "synthetic_entry_validated",
            "reject_synthetic_entry_contract",
            MaximumMetaBytes: 1024 * 1024,
            QuietWindowMilliseconds: 1,
            new DocumentRangeV3Limits(
                WorkerCount: 4,
                FileDeadline: TimeSpan.FromSeconds(30),
                ActivationThresholdBytes: 8L * 1024,
                TargetRangeBytes: 4L * 1024,
                BoundarySearchRadiusBytes: 1024,
                SmallTailBytes: 2L * 1024,
                MaximumMergedRangeBytes: 6L * 1024,
                MaximumLogicalRanges: 32,
                MaximumSourceBytes: 4L * 1024 * 1024,
                MaximumDocumentCount: 10_000,
                MaximumSpillBytes: 64L * 1024 * 1024,
                ReadBufferBytes: 4096,
                MaximumRetainedFactsPerRange: 64,
                MaximumRetainedDiagnosticsPerRange: 64,
                MaximumWorkingSetBytes: 1024L * 1024 * 1024,
                LocalBatchTargetBytes: 4096,
                MaximumLocalBatchItems: 16,
                FactBatchLimits: new FactBatchLimits(8, 256 * 1024))).Validate();
    }

    public DocumentRangeV3RealSampleProfile Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ReportSegment);
        ArgumentException.ThrowIfNullOrWhiteSpace(ExecutionKind);
        ArgumentException.ThrowIfNullOrWhiteSpace(ConfigurationIdentity);
        ArgumentException.ThrowIfNullOrWhiteSpace(SuccessDecision);
        ArgumentException.ThrowIfNullOrWhiteSpace(FailureDecision);
        if (ReportSegment.Any(value => !char.IsAsciiLetterOrDigit(value) && value != '-'))
        {
            throw new ArgumentException("The v3 real-sample report segment is invalid.");
        }
        if (MaximumMetaBytes < 1 || QuietWindowMilliseconds < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumMetaBytes),
                "V3 real-sample admission limits must be non-negative and bounded.");
        }
        if (MaximumSceneExecuted != EnforceSingleAttempt)
        {
            throw new InvalidOperationException(
                "Only the locked maximum-Scene profile may enforce the one-attempt guard.");
        }

        Limits.Validate();
        if (Limits.WorkerCount != DocumentRangeV3Limits.MaximumWorkers)
        {
            throw new InvalidOperationException(
                "V3 real-sample execution requires exactly four fixed workers.");
        }
        return this;
    }
}

internal sealed record DocumentRangeV3RealSampleAttemptMarker(
    string Schema,
    string RunId,
    DateTimeOffset ClaimedUtc,
    string ConfigurationIdentity,
    string ManifestSha256,
    string VerificationSha256,
    string ComparisonAddendumSha256,
    string LogicalPath);

internal sealed record DocumentRangeV3RealSampleLayout(
    string OutputProjectRoot,
    string ReportsRoot,
    string ReportRunRoot,
    string AttemptMarkerPath)
{
    public static DocumentRangeV3RealSampleLayout Create(
        string outputProjectRoot,
        string runId,
        DocumentRangeV3RealSampleProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        profile.Validate();
        var reportsRoot = Path.GetFullPath(Path.Combine(
            outputProjectRoot,
            "Library",
            "ResDB",
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v3",
            profile.ReportSegment));
        var runRoot = Path.GetFullPath(Path.Combine(reportsRoot, "runs", runId));
        var layout = new DocumentRangeV3RealSampleLayout(
            outputProjectRoot,
            reportsRoot,
            runRoot,
            Path.GetFullPath(Path.Combine(reportsRoot, "locked-attempt.json")));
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
                "Document-range v3 real-sample output escaped its report root.");
        }
        RealSampleArguments.AssertNoReparsePoint(OutputProjectRoot, fullPath);
        return fullPath;
    }

    public void ClaimLockedAttempt(DocumentRangeV3RealSampleAttemptMarker marker)
    {
        ArgumentNullException.ThrowIfNull(marker);
        var path = AssertOwnedPath(AttemptMarkerPath);
        try
        {
            RealSampleAdjudicationReportWriter.WriteNewFile(
                path,
                JsonSerializer.SerializeToUtf8Bytes(
                    marker,
                    RealSampleAdjudicationReportWriter.JsonOptions));
        }
        catch (IOException exception)
        {
            throw new InvalidOperationException(
                "The locked document-range v3 maximum-Scene attempt was already claimed.",
                exception);
        }
    }

    private void EnsureOwnedDirectory(string path)
    {
        var ownedPath = AssertOwnedPath(path);
        Directory.CreateDirectory(ownedPath);
        RealSampleArguments.AssertNoReparsePoint(OutputProjectRoot, ownedPath);
    }
}
