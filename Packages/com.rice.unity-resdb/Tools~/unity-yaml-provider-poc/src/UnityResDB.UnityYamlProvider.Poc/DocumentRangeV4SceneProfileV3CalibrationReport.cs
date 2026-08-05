using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal static class DocumentRangeV4SceneProfileV3CalibrationCodes
{
    public const string ReadyForReview =
        "ready_for_document_range_v4_scene_profile_v3_review";
    public const string RejectCalibration =
        "reject_document_range_v4_scene_profile_v3_calibration";
    public const string StorageBlocked =
        "generated_calibration_storage_preflight_failed";
}

internal sealed record DocumentRangeV4SceneProfileV3StorageReceipt(
    int Sequence,
    string Phase,
    string WorkloadId,
    long SourceBytes,
    long AvailableBytes,
    long SourceReservationBytes,
    long SpillReservationBytes,
    long FixedHeadroomBytes,
    long RequiredAvailableBytes,
    bool Passed,
    string? ErrorCode);

internal sealed record DocumentRangeV4SceneProfileV3PlanningCell(
    string WorkloadId,
    string CoverageClass,
    long SourceBytes,
    string GeneratedSourceSha256,
    DocumentRangeV4CalibrationAxes Axes,
    bool ExpectedToHaveCandidate,
    bool Passed,
    string Decision,
    string? ErrorCode,
    string? ErrorMessage,
    long PlanningRangeEstimate,
    int FinalRangeCount,
    long LogicalProbeBytes,
    long UniqueProbeBytes,
    long MaximumSingleProbeBytes,
    string? PlanIdentity,
    IReadOnlyList<DocumentRangeV4BoundaryProbeReceipt> BoundaryProbes,
    IReadOnlyList<DocumentRangeV4PlannedRange> Ranges,
    int ProbeBufferRentCount,
    int ProbeBufferReturnCount,
    int SourceCopyCount,
    int YamlFragmentCount,
    int WorkerStartCount,
    int ParserStartCount,
    int FallbackCount);

internal sealed record DocumentRangeV4SceneProfileV3ExecutionStageReceipt(
    string StageId,
    long SourceBytes,
    int AttemptsPerRoute,
    string? RequiredStageId,
    double WorkloadWarmWallRatioLimit,
    double GeometricMeanWarmWallRatioLimit,
    double? MaximumWarmWallRatio,
    double? GeometricMeanWarmWallRatio,
    bool Passed,
    IReadOnlyList<DocumentRangeV4CalibrationCell> Cells,
    IReadOnlyList<string> GateFailures);

internal sealed record DocumentRangeV4SceneProfileV3SpillCellReceipt(
    DocumentRangeV4SceneProfileV3SpillMatrixCase Definition,
    long SourceBytes,
    int ExpectedFactCount,
    int ExpectedDiagnosticCount,
    bool Passed,
    DocumentRangeV4CalibrationCell Cell,
    IReadOnlyList<string> GateFailures);

internal sealed record DocumentRangeV4SceneProfileV3SpillCapacityReceipt(
    int LaneCount,
    long ExactSessionSpillBytes,
    long OneByteOverRequiredCapacitySessionSpillBytes,
    bool Passed,
    DocumentRangeV4CalibrationAttempt ExactLimitAttempt,
    DocumentRangeV4CalibrationAttempt OneByteOverRequiredCapacityAttempt,
    IReadOnlyList<string> GateFailures);

internal sealed record DocumentRangeV4SceneProfileV3CalibrationReport(
    string Schema,
    string SuiteRevision,
    string ContractIdentity,
    string MatrixIdentity,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset CompletedUtc,
    string BaseCommit,
    string SourceState,
    string RunStatus,
    string? Decision,
    string? ErrorCode,
    string? ErrorMessage,
    bool RepresentativeSourceExecuted,
    bool UnityExecuted,
    bool ProfileCandidateEmitted,
    string CandidateProfileId,
    int CandidateProfileVersion,
    long CandidateActivationThresholdBytes,
    DocumentRangeV4CalibrationAxes CandidateAxes,
    DocumentRangeV4ReplacementFormulaInputs FormulaInputs,
    double WorkloadWarmWallRatioLimit,
    double StageGeometricMeanWarmWallRatioLimit,
    long EngineMaximumDeadlineMilliseconds,
    long MaximumGeneratedSourceBytes,
    DocumentRangeV4CalibrationEnvironment Environment,
    IReadOnlyList<DocumentRangeV4SceneProfileV3StorageReceipt> StorageReceipts,
    IReadOnlyList<DocumentRangeV4GeneratedSourceReleaseReceipt> SourceReleaseReceipts,
    bool FaultCorpusReleased,
    IReadOnlyList<DocumentRangeV4SceneProfileV3PlanningCell> PlanningCells,
    DocumentRangeV4FaultMatrixReceipt? FaultMatrix,
    IReadOnlyList<DocumentRangeV4SceneProfileV3ExecutionStageReceipt> ExecutionStages,
    IReadOnlyList<DocumentRangeV4SceneProfileV3SpillCellReceipt> SpillMatrixCells,
    IReadOnlyList<DocumentRangeV4SceneProfileV3SpillCapacityReceipt>
        SpillCapacityReceipts,
    DocumentRangeV4ProfileProposal ProfileProposal,
    IReadOnlyList<string> GateFailures,
    string Scope);

internal static class DocumentRangeV4SceneProfileV3CalibrationReportWriter
{
    public const string JsonFileName =
        "document-range-v4-scene-profile-v3-calibration.json";
    public const string MarkdownFileName =
        "document-range-v4-scene-profile-v3-calibration.md";
    public const string CandidateFileName = "scene-profile-review-v3-candidate.json";

    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public static void Write(
        string reportRoot,
        DocumentRangeV4SceneProfileV3CalibrationReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, JsonFileName),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, MarkdownFileName),
            BuildMarkdown(report),
            new UTF8Encoding(false, true));
        if (report.RunStatus == "completed" &&
            report.Decision == DocumentRangeV4SceneProfileV3CalibrationCodes.ReadyForReview &&
            report.GateFailures.Count == 0 &&
            report.ProfileProposal is
            {
                Candidate.ProfileId:
                    DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateProfileId,
                Candidate.ProfileVersion:
                    DocumentRangeV4SceneProfileV3ReplacementMatrix.CandidateProfileVersion,
                CanonicalJson: not null
            } proposal)
        {
            File.WriteAllText(
                Path.Combine(reportRoot, CandidateFileName),
                proposal.CanonicalJson + "\n",
                new UTF8Encoding(false, true));
        }
    }

    private static string BuildMarkdown(
        DocumentRangeV4SceneProfileV3CalibrationReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine(
            "# Unity YAML Document-Range v4 Scene Profile v3 Calibration");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Status: `{report.RunStatus}`");
        builder.AppendLine($"- Decision: `{report.Decision ?? "not_reached"}`");
        builder.AppendLine($"- Error: `{report.ErrorCode ?? "none"}`");
        builder.AppendLine($"- Matrix: `{report.MatrixIdentity}`");
        builder.AppendLine($"- Contract: `{report.ContractIdentity}`");
        builder.AppendLine(
            $"- Candidate: `{report.CandidateProfileId}` v{report.CandidateProfileVersion}");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine(
            $"- Maximum generated source: `{FormatMiB(report.MaximumGeneratedSourceBytes)} MiB`");
        builder.AppendLine(
            $"- Workload warm wall ratio limit: `" +
            $"{report.WorkloadWarmWallRatioLimit.ToString("F3", CultureInfo.InvariantCulture)}`");
        builder.AppendLine(
            $"- Stage geometric mean ratio limit: `" +
            $"{report.StageGeometricMeanWarmWallRatioLimit.ToString("F3", CultureInfo.InvariantCulture)}`");
        builder.AppendLine("- Representative source executed: `false`");
        builder.AppendLine("- Unity executed: `false`");
        builder.AppendLine();
        builder.AppendLine("## Storage and lifecycle");
        builder.AppendLine();
        builder.AppendLine(
            $"- Storage checks: `{report.StorageReceipts.Count(value => value.Passed)}/" +
            $"{report.StorageReceipts.Count}`");
        builder.AppendLine(
            $"- Source releases: `{report.SourceReleaseReceipts.Count(value =>
                value.DirectoryReleased && value.SourceUnchanged && value.MetaUnchanged)}/" +
            $"{report.SourceReleaseReceipts.Count}`");
        builder.AppendLine($"- Fault corpus released: `{Pass(report.FaultCorpusReleased)}`");
        builder.AppendLine();
        builder.AppendLine("## Planning and faults");
        builder.AppendLine();
        builder.AppendLine(
            $"- Planning cells: `{report.PlanningCells.Count(value => value.Passed)}/" +
            $"{report.PlanningCells.Count}`");
        builder.AppendLine(
            $"- Fault cases: `{report.FaultMatrix?.PassedCount ?? 0}/" +
            $"{report.FaultMatrix?.CaseCount ?? 0}`");
        builder.AppendLine();
        builder.AppendLine("## Staged execution");
        builder.AppendLine();
        builder.AppendLine(
            "| Stage | Cells | Max ratio | Cell limit | Geometric mean | Mean limit | Result |");
        builder.AppendLine("| --- | ---: | ---: | ---: | ---: | ---: | --- |");
        foreach (var stage in report.ExecutionStages)
        {
            builder.AppendLine(
                $"| `{Escape(stage.StageId)}` | {stage.Cells.Count} | " +
                $"{FormatRatio(stage.MaximumWarmWallRatio)} | " +
                $"{stage.WorkloadWarmWallRatioLimit.ToString("F3", CultureInfo.InvariantCulture)} | " +
                $"{FormatRatio(stage.GeometricMeanWarmWallRatio)} | " +
                $"{stage.GeometricMeanWarmWallRatioLimit.ToString("F3", CultureInfo.InvariantCulture)} | " +
                $"{Pass(stage.Passed)} |");
        }
        builder.AppendLine();
        builder.AppendLine("## Spill matrix");
        builder.AppendLine();
        builder.AppendLine(
            $"- Density cells: `{report.SpillMatrixCells.Count(value => value.Passed)}/" +
            $"{report.SpillMatrixCells.Count}`");
        builder.AppendLine(
            $"- Exact/one-byte-over cells: `" +
            $"{report.SpillCapacityReceipts.Count(value => value.Passed)}/" +
            $"{report.SpillCapacityReceipts.Count}`");
        builder.AppendLine();
        builder.AppendLine("## Profile proposal");
        builder.AppendLine();
        builder.AppendLine(
            $"- Selection: `{report.ProfileProposal.SelectionDecision}`");
        builder.AppendLine(
            $"- Configuration hash: `" +
            $"{report.ProfileProposal.ConfigurationHash ?? "not_proposed"}`");
        builder.AppendLine(
            $"- Reviewed deadline: `" +
            $"{report.ProfileProposal.Candidate?.DeadlineMilliseconds.ToString(
                CultureInfo.InvariantCulture) ?? "not_proposed"}`");
        builder.AppendLine(
            $"- Session spill: `" +
            $"{report.ProfileProposal.Candidate?.MaximumSessionSpillBytes.ToString(
                CultureInfo.InvariantCulture) ?? "not_proposed"}`");
        foreach (var reason in report.ProfileProposal.Reasons)
        {
            builder.AppendLine($"- `{Escape(reason)}`");
        }
        builder.AppendLine();
        builder.AppendLine("## Gate failures");
        builder.AppendLine();
        if (report.GateFailures.Count == 0)
        {
            builder.AppendLine("No global gate failures.");
        }
        else
        {
            foreach (var failure in report.GateFailures)
            {
                builder.AppendLine($"- `{Escape(failure)}`");
            }
        }
        builder.AppendLine();
        builder.AppendLine("## Scope boundary");
        builder.AppendLine();
        builder.AppendLine(report.Scope);
        return builder.ToString();
    }

    private static string Pass(bool value) => value ? "pass" : "fail";

    private static string FormatMiB(long bytes)
    {
        return (bytes / 1024d / 1024d).ToString("F2", CultureInfo.InvariantCulture);
    }

    private static string FormatRatio(double? value)
    {
        return value?.ToString("F3", CultureInfo.InvariantCulture) ?? "n/a";
    }

    private static string Escape(string value)
    {
        return value.Replace("|", "\\|", StringComparison.Ordinal)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal);
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            WriteIndented = true
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        return options;
    }
}
