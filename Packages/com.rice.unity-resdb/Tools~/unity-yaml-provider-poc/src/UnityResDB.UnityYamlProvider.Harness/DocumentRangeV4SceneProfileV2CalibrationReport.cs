using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.UnityYamlProvider;

internal static class DocumentRangeV4SceneProfileV2CalibrationCodes
{
    public const string ReadyForReview =
        "ready_for_document_range_v4_scene_profile_v2_review";
    public const string DeferNoCandidate =
        "defer_document_range_v4_scene_profile_v2_no_candidate";
    public const string RejectCalibration =
        "reject_document_range_v4_scene_profile_v2_calibration";
    public const string StorageBlocked =
        "generated_calibration_storage_preflight_failed";
}

internal sealed record DocumentRangeV4SceneProfileV2StorageReceipt(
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

internal sealed record DocumentRangeV4SceneProfileV2PlanningCell(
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

internal sealed record DocumentRangeV4SceneProfileV2Candidate(
    string CandidateId,
    DocumentRangeV4CalibrationAxes Axes);

internal sealed record DocumentRangeV4SceneProfileV2ExecutionCell(
    string CandidateId,
    DocumentRangeV4CalibrationCell Cell);

internal sealed record DocumentRangeV4SceneProfileV2CandidateResult(
    string CandidateId,
    DocumentRangeV4CalibrationAxes Axes,
    bool Passed,
    double? GeometricMeanWarmWallRatio,
    double AverageRangeCount,
    long PeakWorkingSetBytes,
    double AverageLogicalReadAmplification,
    long MaximumSpillWriteBytes,
    long MaximumWallMicroseconds,
    IReadOnlyList<string> GateFailures);

internal sealed record DocumentRangeV4SceneProfileV2ExecutionStageReceipt(
    string StageId,
    long SourceBytes,
    int AttemptsPerRoute,
    string? RequiredStageId,
    string PromotionPolicy,
    IReadOnlyList<string> InputCandidateIds,
    IReadOnlyList<DocumentRangeV4SceneProfileV2ExecutionCell> Cells,
    IReadOnlyList<DocumentRangeV4SceneProfileV2CandidateResult> CandidateResults,
    IReadOnlyList<string> PromotedCandidateIds);

internal sealed record DocumentRangeV4SceneProfileV2CalibrationReport(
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
    long FixedCompleteFileDeadlineMilliseconds,
    long MaximumGeneratedSourceBytes,
    DocumentRangeV4CalibrationEnvironment Environment,
    IReadOnlyList<DocumentRangeV4SceneProfileV2StorageReceipt> StorageReceipts,
    IReadOnlyList<DocumentRangeV4GeneratedSourceReleaseReceipt> SourceReleaseReceipts,
    bool FaultCorpusReleased,
    IReadOnlyList<DocumentRangeV4SceneProfileV2PlanningCell> PlanningCells,
    IReadOnlyList<DocumentRangeV4SceneProfileV2Candidate> PlanningCandidates,
    DocumentRangeV4FaultMatrixReceipt? FaultMatrix,
    IReadOnlyList<DocumentRangeV4SceneProfileV2ExecutionStageReceipt> ExecutionStages,
    DocumentRangeV4ProfileProposal ProfileProposal,
    IReadOnlyList<string> GateFailures,
    string Scope);

internal static class DocumentRangeV4SceneProfileV2CalibrationReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public static void Write(
        string reportRoot,
        DocumentRangeV4SceneProfileV2CalibrationReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reportRoot);
        ArgumentNullException.ThrowIfNull(report);
        File.WriteAllBytes(
            Path.Combine(reportRoot, "document-range-v4-scene-profile-v2-calibration.json"),
            JsonSerializer.SerializeToUtf8Bytes(report, JsonOptions));
        File.WriteAllText(
            Path.Combine(reportRoot, "document-range-v4-scene-profile-v2-calibration.md"),
            BuildMarkdown(report),
            new UTF8Encoding(false, true));
        if (report.RunStatus == "completed" &&
            report.Decision == DocumentRangeV4SceneProfileV2CalibrationCodes.ReadyForReview &&
            report.GateFailures.Count == 0 &&
            report.ProfileProposal is
            {
                Candidate.ProfileId:
                    DocumentRangeV4SceneProfileV2CalibrationMatrix.CandidateProfileId,
                Candidate.ProfileVersion:
                    DocumentRangeV4SceneProfileV2CalibrationMatrix.CandidateProfileVersion,
                CanonicalJson: not null
            } proposal)
        {
            File.WriteAllText(
                Path.Combine(reportRoot, "scene-profile-review-v2-candidate.json"),
                proposal.CanonicalJson + "\n",
                new UTF8Encoding(false, true));
        }
    }

    private static string BuildMarkdown(
        DocumentRangeV4SceneProfileV2CalibrationReport report)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Document-Range v4 Scene Profile v2 Calibration");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Status: `{report.RunStatus}`");
        builder.AppendLine($"- Decision: `{report.Decision ?? "not_reached"}`");
        builder.AppendLine($"- Error: `{report.ErrorCode ?? "none"}`");
        builder.AppendLine($"- Matrix: `{report.MatrixIdentity}`");
        builder.AppendLine($"- Contract: `{report.ContractIdentity}`");
        builder.AppendLine($"- Base commit: `{report.BaseCommit}` ({report.SourceState})");
        builder.AppendLine(
            $"- Maximum generated source: `{FormatMiB(report.MaximumGeneratedSourceBytes)} MiB`");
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
        builder.AppendLine("## Planning");
        builder.AppendLine();
        builder.AppendLine($"- Cells: `{report.PlanningCells.Count}`");
        builder.AppendLine(
            $"- Passing cells: `{report.PlanningCells.Count(value => value.Passed)}`");
        builder.AppendLine($"- Surviving axes: `{report.PlanningCandidates.Count}`");
        builder.AppendLine();
        builder.AppendLine("## Staged execution");
        builder.AppendLine();
        builder.AppendLine("| Stage | Inputs | Passed | Promoted | Cells | Policy |");
        builder.AppendLine("| --- | ---: | ---: | ---: | ---: | --- |");
        foreach (var stage in report.ExecutionStages)
        {
            builder.AppendLine(
                $"| `{Escape(stage.StageId)}` | {stage.InputCandidateIds.Count} | " +
                $"{stage.CandidateResults.Count(value => value.Passed)} | " +
                $"{stage.PromotedCandidateIds.Count} | {stage.Cells.Count} | " +
                $"{Escape(stage.PromotionPolicy)} |");
        }
        builder.AppendLine();
        builder.AppendLine("## Fault matrix");
        builder.AppendLine();
        if (report.FaultMatrix == null)
        {
            builder.AppendLine("Not reached.");
        }
        else
        {
            builder.AppendLine(
                $"- Cases: `{report.FaultMatrix.PassedCount}/" +
                $"{report.FaultMatrix.CaseCount}`");
            builder.AppendLine(
                $"- N=32 / N=33 / competition: `" +
                $"{Pass(report.FaultMatrix.Capacity32Passed)}/" +
                $"{Pass(report.FaultMatrix.Capacity33Passed)}/" +
                $"{Pass(report.FaultMatrix.SessionCompetitionPassed)}`");
        }
        builder.AppendLine();
        builder.AppendLine("## Profile proposal");
        builder.AppendLine();
        builder.AppendLine(
            $"- Selection: `{report.ProfileProposal.SelectionDecision}`");
        builder.AppendLine(
            $"- Activation threshold: `" +
            $"{FormatOptionalMiB(report.ProfileProposal.ActivationThresholdBytes)}`");
        builder.AppendLine(
            $"- Configuration hash: `" +
            $"{report.ProfileProposal.ConfigurationHash ?? "not_proposed"}`");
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

    private static string FormatOptionalMiB(long? bytes)
    {
        return bytes == null ? "not_proposed" : FormatMiB(bytes.Value) + " MiB";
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
