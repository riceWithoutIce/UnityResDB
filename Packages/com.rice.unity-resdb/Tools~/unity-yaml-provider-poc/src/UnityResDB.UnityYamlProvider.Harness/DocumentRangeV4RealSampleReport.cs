using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4RealSampleReport(
    string Schema,
    string ContractIdentity,
    string SuiteRevision,
    string ExecutionKind,
    bool MaximumSceneExecuted,
    string RunId,
    DateTimeOffset StartedUtc,
    DateTimeOffset FinishedUtc,
    string BaseCommit,
    string SourceState,
    string SourceProjectName,
    string LogicalPath,
    int ManifestEntryCount,
    int EligibleSceneCount,
    string DatasetManifestSha256,
    string DatasetVerificationSha256,
    string ComparisonAddendumSha256,
    LockedFileDigest ExpectedSource,
    LockedFileDigest ExpectedMeta,
    string ExpectedMetaGuid,
    string ProfileId,
    int ProfileVersion,
    string ConfigurationHash,
    long ProfileEpoch,
    DocumentRangeV4ProfileCandidate LockedProfile,
    bool SourceLockMatchedBefore,
    bool MetaLockMatchedBefore,
    bool MetaGuidMatchedBefore,
    bool SourceIdentityStableAfter,
    bool MetaIdentityStableAfter,
    long TotalAttemptElapsedMilliseconds,
    long PeakWorkingSetBytes,
    DocumentRangeV4AdmissionReceipt? Admission,
    DocumentRangeV4PlanningReceipt? Planning,
    DocumentRangeV4IntegrityReductionReceipt? Session,
    string Status,
    string? FailureCode,
    string? FailureMessage,
    IReadOnlyList<string> GateFailures,
    string Decision,
    string Scope);

internal static class DocumentRangeV4RealSampleReportWriter
{
    public static void Write(
        DocumentRangeV4RealSampleLayout layout,
        DocumentRangeV4RealSampleReport report)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(report);
        var jsonPath = layout.AssertOwnedPath(Path.Combine(
            layout.ReportRunRoot,
            "document-range-v4-real-sample.json"));
        var markdownPath = layout.AssertOwnedPath(Path.Combine(
            layout.ReportRunRoot,
            "document-range-v4-real-sample.md"));
        RealSampleAdjudicationReportWriter.WriteNewFile(
            jsonPath,
            JsonSerializer.SerializeToUtf8Bytes(
                report,
                RealSampleAdjudicationReportWriter.JsonOptions));
        RealSampleAdjudicationReportWriter.WriteNewFile(
            markdownPath,
            new UTF8Encoding(false, true).GetBytes(BuildMarkdown(report)));
    }

    private static string BuildMarkdown(DocumentRangeV4RealSampleReport report)
    {
        var session = report.Session;
        var admission = session?.Admission;
        var builder = new StringBuilder();
        builder.AppendLine("# Unity YAML Document-Range v4 Real-Sample Adjudication");
        builder.AppendLine();
        builder.AppendLine($"- Run: `{report.RunId}`");
        builder.AppendLine($"- Execution: `{report.ExecutionKind}`");
        builder.AppendLine($"- Maximum Scene executed: `{report.MaximumSceneExecuted}`");
        builder.AppendLine($"- Decision: `{report.Decision}`");
        builder.AppendLine($"- Status: `{report.Status}`");
        builder.AppendLine($"- Failure: `{Escape(report.FailureCode ?? string.Empty)}`");
        builder.AppendLine($"- Failure detail: {Escape(report.FailureMessage ?? string.Empty)}");
        builder.AppendLine($"- Source: `{Escape(report.LogicalPath)}`");
        builder.AppendLine(
            $"- Eligible Scenes: `{report.EligibleSceneCount}/{report.ManifestEntryCount}`");
        builder.AppendLine(
            $"- Profile: `{report.ProfileId}` v{report.ProfileVersion}, " +
            $"epoch `{report.ProfileEpoch}`");
        builder.AppendLine($"- Configuration hash: `{report.ConfigurationHash}`");
        builder.AppendLine(
            $"- Target/threshold: `{FormatMiB(report.LockedProfile.TargetRangeBytes)}` / " +
            $"`{FormatMiB(SceneThreshold(report.LockedProfile))} MiB`");
        builder.AppendLine(
            $"- Deadline: `{report.LockedProfile.DeadlineMilliseconds} ms`");
        builder.AppendLine(
            $"- Total attempt elapsed: `{report.TotalAttemptElapsedMilliseconds} ms`");
        builder.AppendLine(
            $"- Peak Working Set: `{FormatMiB(report.PeakWorkingSetBytes)} MiB` / " +
            $"`{FormatMiB(report.LockedProfile.MaximumProcessWorkingSetBytes)} MiB`");
        builder.AppendLine(
            $"- Plan ranges/workers/Parsers: " +
            $"`{report.Planning?.FinalRangeCount ?? 0}/" +
            $"{report.Planning?.WorkerCount ?? 0}/" +
            $"{report.Planning?.ParserCount ?? 0}`");
        builder.AppendLine(
            $"- Started/completed Parsers: " +
            $"`{admission?.StartedParserCount ?? 0}/" +
            $"{admission?.CompletedWorkerCount ?? 0}`");
        builder.AppendLine(
            $"- Maximum concurrent Parser lanes: " +
            $"`{admission?.MaximumConcurrentParserLanes ?? 0}`");
        builder.AppendLine(
            $"- Documents/Facts/diagnostics: " +
            $"`{session?.Integrity.DocumentCount ?? 0}/" +
            $"{session?.CommittedFactCount ?? 0}/" +
            $"{session?.CommittedDiagnosticCount ?? 0}`");
        builder.AppendLine(
            $"- Probe/Parser/integrity bytes: " +
            $"`{session?.ReadAccounting.PlanningProbeLogicalBytes ?? 0}/" +
            $"{session?.ReadAccounting.ParserRangeLogicalBytes ?? 0}/" +
            $"{session?.ReadAccounting.IntegrityLogicalBytes ?? 0}`");
        builder.AppendLine(
            $"- Source/meta stable after: " +
            $"`{report.SourceIdentityStableAfter}/{report.MetaIdentityStableAfter}`");
        builder.AppendLine(
            $"- Terminal ownership: " +
            $"`{(admission?.TerminalOwnership.Balanced == true ? "balanced" : "not-balanced")}`");
        builder.AppendLine();
        builder.AppendLine("## Acceptance gates");
        builder.AppendLine();
        if (report.GateFailures.Count == 0)
        {
            builder.AppendLine("All locked gates passed.");
        }
        else
        {
            foreach (var failure in report.GateFailures)
            {
                builder.AppendLine($"- `{Escape(failure)}`");
            }
        }
        builder.AppendLine();
        builder.AppendLine("## Input evidence");
        builder.AppendLine();
        builder.AppendLine($"- Dataset manifest SHA-256: `{report.DatasetManifestSha256}`");
        builder.AppendLine(
            $"- Dataset verification SHA-256: `{report.DatasetVerificationSha256}`");
        builder.AppendLine(
            $"- Comparison addendum SHA-256: `{report.ComparisonAddendumSha256}`");
        builder.AppendLine();
        builder.AppendLine("## Scope boundary");
        builder.AppendLine();
        builder.AppendLine(report.Scope);
        return builder.ToString();
    }

    private static long SceneThreshold(DocumentRangeV4ProfileCandidate profile)
    {
        return profile.ProviderProfiles.Single(value => string.Equals(
            value.ProviderKind,
            DocumentRangeV4ProviderKinds.Scene,
            StringComparison.Ordinal)).ParallelActivationThresholdBytes;
    }

    private static string Escape(string value)
    {
        return value.Replace("|", "\\|", StringComparison.Ordinal)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal);
    }

    private static string FormatMiB(long bytes)
    {
        return (bytes / 1024d / 1024d).ToString("F2", CultureInfo.InvariantCulture);
    }
}
