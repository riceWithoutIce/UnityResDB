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
    public const string CompletionBaselineAcknowledgement =
        "run_v3_four_parser_completion_baseline_once";

    public static DocumentRangeV3RealSampleOptions Parse(string[] args)
    {
        return ParseCore(
            args,
            LockedAcknowledgement,
            "The locked maximum-Scene acknowledgement is missing or invalid.");
    }

    public static DocumentRangeV3RealSampleOptions ParseCompletionBaseline(string[] args)
    {
        return ParseCore(
            args,
            CompletionBaselineAcknowledgement,
            "The v3 completion-baseline acknowledgement is missing or invalid.");
    }

    private static DocumentRangeV3RealSampleOptions ParseCore(
        string[] args,
        string expectedAcknowledgement,
        string acknowledgementError)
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
            expectedAcknowledgement,
            StringComparison.Ordinal))
        {
            throw new ArgumentException(acknowledgementError);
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
    bool CompletionMeasurement,
    string AttemptMarkerSchema,
    string AttemptMarkerFileName,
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
            CompletionMeasurement: false,
            "unity-yaml-document-range-v3-locked-attempt-v1",
            "locked-attempt.json",
            "unity-yaml-document-range-parallelism-v3-isolated-size128m-workers4-deadline120s",
            "eligible_for_integration_planning",
            "reject_document_range_parallelism_v3",
            MaximumMetaBytes: 4 * 1024 * 1024,
            QuietWindowMilliseconds: 25,
            DocumentRangeV3Limits.Locked()).Validate();
    }

    public static DocumentRangeV3RealSampleProfile CompletionBaseline()
    {
        return new DocumentRangeV3RealSampleProfile(
            "completion-baseline",
            "four_parser_completion_measurement",
            MaximumSceneExecuted: true,
            EnforceSingleAttempt: true,
            CompletionMeasurement: true,
            "unity-yaml-document-range-v3-completion-baseline-attempt-v1",
            "completion-attempt.json",
            "unity-yaml-document-range-v3-completion-baseline-size128m-workers4-deadline600s-v1",
            "record_v3_four_parser_completion_baseline",
            "stop_v3_four_parser_completion_baseline",
            MaximumMetaBytes: 4 * 1024 * 1024,
            QuietWindowMilliseconds: 25,
            DocumentRangeV3Limits.CompletionMeasurement()).Validate();
    }

    public static DocumentRangeV3RealSampleProfile Synthetic(
        string reportSegment = "real-sample-contract")
    {
        return new DocumentRangeV3RealSampleProfile(
            reportSegment,
            "scaled_synthetic_entry_contract",
            MaximumSceneExecuted: false,
            EnforceSingleAttempt: false,
            CompletionMeasurement: false,
            "unity-yaml-document-range-v3-locked-attempt-v1",
            "locked-attempt.json",
            "unity-yaml-document-range-parallelism-v3-scaled-entry-contract",
            "synthetic_entry_validated",
            "reject_synthetic_entry_contract",
            MaximumMetaBytes: 1024 * 1024,
            QuietWindowMilliseconds: 1,
            SyntheticLimits(TimeSpan.FromSeconds(30))).Validate();
    }

    public static DocumentRangeV3RealSampleProfile CompletionSynthetic(
        string reportSegment = "completion-baseline-contract")
    {
        return new DocumentRangeV3RealSampleProfile(
            reportSegment,
            "scaled_synthetic_completion_measurement_contract",
            MaximumSceneExecuted: false,
            EnforceSingleAttempt: false,
            CompletionMeasurement: true,
            "unity-yaml-document-range-v3-completion-baseline-attempt-v1",
            "completion-attempt.json",
            "unity-yaml-document-range-v3-scaled-completion-baseline-contract",
            "synthetic_completion_baseline_validated",
            "stop_synthetic_completion_baseline",
            MaximumMetaBytes: 1024 * 1024,
            QuietWindowMilliseconds: 1,
            SyntheticLimits(TimeSpan.FromSeconds(
                DocumentRangeV3Limits.CompletionMeasurementDeadlineSeconds))).Validate();
    }

    private static DocumentRangeV3Limits SyntheticLimits(TimeSpan deadline)
    {
        return new DocumentRangeV3Limits(
                WorkerCount: 4,
                FileDeadline: deadline,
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
                FactBatchLimits: new FactBatchLimits(8, 256 * 1024));
    }

    public DocumentRangeV3RealSampleProfile Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ReportSegment);
        ArgumentException.ThrowIfNullOrWhiteSpace(ExecutionKind);
        ArgumentException.ThrowIfNullOrWhiteSpace(AttemptMarkerSchema);
        ArgumentException.ThrowIfNullOrWhiteSpace(AttemptMarkerFileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(ConfigurationIdentity);
        ArgumentException.ThrowIfNullOrWhiteSpace(SuccessDecision);
        ArgumentException.ThrowIfNullOrWhiteSpace(FailureDecision);
        if (ReportSegment.Any(value => !char.IsAsciiLetterOrDigit(value) && value != '-'))
        {
            throw new ArgumentException("The v3 real-sample report segment is invalid.");
        }
        if (!string.Equals(
                Path.GetFileName(AttemptMarkerFileName),
                AttemptMarkerFileName,
                StringComparison.Ordinal) ||
            !AttemptMarkerFileName.EndsWith(".json", StringComparison.Ordinal))
        {
            throw new ArgumentException("The v3 attempt marker file name is invalid.");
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
                "Only an explicit representative profile may enforce the one-attempt guard.");
        }

        if (CompletionMeasurement)
        {
            Limits.ValidateCompletionMeasurement();
        }
        else
        {
            Limits.Validate();
        }
        if (MaximumSceneExecuted && CompletionMeasurement &&
            Limits.FileDeadline != TimeSpan.FromSeconds(
                DocumentRangeV3Limits.CompletionMeasurementDeadlineSeconds))
        {
            throw new InvalidOperationException(
                "The v3 completion baseline must retain its fixed safety deadline.");
        }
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
            Path.GetFullPath(Path.Combine(reportsRoot, profile.AttemptMarkerFileName)));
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
                "The document-range v3 attempt was already claimed.",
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
