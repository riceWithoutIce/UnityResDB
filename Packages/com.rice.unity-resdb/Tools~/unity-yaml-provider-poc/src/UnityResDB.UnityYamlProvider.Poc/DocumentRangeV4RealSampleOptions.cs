using System.Text.Json;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4RealSampleOptions(
    string SourceProjectRoot,
    string OutputProjectRoot,
    string RunId,
    string ManifestPath,
    string VerificationPath,
    string ComparisonAddendumPath,
    string ProfilePath)
{
    public const string LockedAcknowledgement =
        "run_locked_document_range_v4_profile_v2_" +
        DocumentRangeV4SceneProfileLock.ConfigurationHash + "_" +
        "maximum_scene_once";

    public static DocumentRangeV4RealSampleOptions Parse(string[] args)
    {
        var values = RealSampleArguments.Parse(
            args,
            "--source-project-root",
            "--output-project-root",
            "--run-id",
            "--manifest-path",
            "--verification-path",
            "--comparison-addendum-path",
            "--profile-path",
            "--acknowledgement");
        if (!string.Equals(
                RealSampleArguments.Required(values, "--acknowledgement"),
                LockedAcknowledgement,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "The locked document-range v4 maximum-Scene acknowledgement is invalid.");
        }

        var outputRoot = RealSampleArguments.ProjectRoot(values, "--output-project-root");
        var profilePath = Path.GetFullPath(
            RealSampleArguments.Required(values, "--profile-path"));
        if (!File.Exists(profilePath))
        {
            throw new FileNotFoundException("The locked v4 profile is missing.", profilePath);
        }

        return new DocumentRangeV4RealSampleOptions(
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
            profilePath);
    }
}

internal sealed record DocumentRangeV4RealSamplePolicy(
    string ReportSegment,
    string ExecutionKind,
    bool MaximumSceneExecuted,
    bool EnforceSingleAttempt,
    string SuccessDecision,
    string FailureDecision,
    int MaximumMetaBytes,
    int QuietWindowMilliseconds)
{
    public static DocumentRangeV4RealSamplePolicy Locked()
    {
        return new DocumentRangeV4RealSamplePolicy(
            "representative-scene",
            "locked_maximum_scene",
            MaximumSceneExecuted: true,
            EnforceSingleAttempt: true,
            "ready_for_document_range_v4_scene_profile_v2_adjudication",
            "reject_document_range_v4_scene_profile_v2",
            MaximumMetaBytes: 4 * 1024 * 1024,
            QuietWindowMilliseconds: 25).Validate();
    }

    public static DocumentRangeV4RealSamplePolicy Synthetic(
        string reportSegment = "representative-scene-entry-contract")
    {
        return new DocumentRangeV4RealSamplePolicy(
            reportSegment,
            "generated_entry_contract",
            MaximumSceneExecuted: false,
            EnforceSingleAttempt: false,
            "ready_for_locked_document_range_v4_profile_v2_maximum_scene",
            "reject_document_range_v4_profile_v2_generated_entry_contract",
            MaximumMetaBytes: 1024 * 1024,
            QuietWindowMilliseconds: 1).Validate();
    }

    public DocumentRangeV4RealSamplePolicy Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ReportSegment);
        ArgumentException.ThrowIfNullOrWhiteSpace(ExecutionKind);
        ArgumentException.ThrowIfNullOrWhiteSpace(SuccessDecision);
        ArgumentException.ThrowIfNullOrWhiteSpace(FailureDecision);
        if (ReportSegment.Any(value => !char.IsAsciiLetterOrDigit(value) && value != '-'))
        {
            throw new ArgumentException("The v4 real-sample report segment is invalid.");
        }
        if (MaximumMetaBytes < 1 || QuietWindowMilliseconds < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumMetaBytes),
                "V4 real-sample admission limits must be bounded.");
        }
        if (MaximumSceneExecuted != EnforceSingleAttempt)
        {
            throw new InvalidOperationException(
                "Only the locked maximum-Scene policy may claim the one-attempt marker.");
        }
        return this;
    }
}

internal sealed record DocumentRangeV4RealSampleAttemptMarker(
    string Schema,
    string RunId,
    DateTimeOffset ClaimedUtc,
    string ProfileId,
    int ProfileVersion,
    string ConfigurationHash,
    long ProfileEpoch,
    string ManifestSha256,
    string VerificationSha256,
    string ComparisonAddendumSha256,
    string LogicalPath,
    long SourceBytes);

internal sealed record DocumentRangeV4RealSampleLayout(
    string OutputProjectRoot,
    string ReportsRoot,
    string ReportRunRoot,
    string AttemptMarkerPath)
{
    public static DocumentRangeV4RealSampleLayout Create(
        string outputProjectRoot,
        string runId,
        DocumentRangeV4RealSamplePolicy policy,
        DocumentRangeV4ActiveProfile activeProfile)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(activeProfile);
        policy.Validate();
        var reportsRoot = Path.GetFullPath(Path.Combine(
            outputProjectRoot,
            "Library",
            "ResDB",
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            policy.ReportSegment));
        var runRoot = Path.GetFullPath(Path.Combine(reportsRoot, "runs", runId));
        var layout = new DocumentRangeV4RealSampleLayout(
            outputProjectRoot,
            reportsRoot,
            runRoot,
            Path.GetFullPath(Path.Combine(
                reportsRoot,
                LockedAttemptFileName(activeProfile))));
        layout.EnsureOwnedDirectory(runRoot);
        return layout;
    }

    public static string LockedAttemptFileName(DocumentRangeV4ActiveProfile activeProfile)
    {
        ArgumentNullException.ThrowIfNull(activeProfile);
        DocumentRangeV4SceneProfileLock.Validate(activeProfile);
        return $"locked-attempt-v{activeProfile.Profile.ProfileVersion}-" +
            $"{activeProfile.ConfigurationHash}.json";
    }

    public string AssertOwnedPath(string path)
    {
        var fullPath = Path.GetFullPath(path);
        if (!fullPath.StartsWith(
                ReportsRoot.TrimEnd(Path.DirectorySeparatorChar) +
                    Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Document-range v4 real-sample output escaped its report root.");
        }
        RealSampleArguments.AssertNoReparsePoint(OutputProjectRoot, fullPath);
        return fullPath;
    }

    public void ClaimLockedAttempt(DocumentRangeV4RealSampleAttemptMarker marker)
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
                "The locked document-range v4 maximum-Scene attempt was already claimed.",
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
