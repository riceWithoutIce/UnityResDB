#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using A = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

// Harness-only diagnostic. It compares the same validated SQLite bytes through
// the detailed and summary readers; it deliberately makes no production change.
internal static class SummaryCriticalPathReassessmentContractTests
{
    private static readonly List<object> Cases = new();
    private static readonly List<object> Publications = new();
    private static readonly List<string> Checks = new();
    private static string? originalError;

    public static int Run(ProjectServicePaths paths)
    {
        try
        {
            A.AggregatorRunResult? publicationCandidate = null;
            foreach (var rows in new[] { 64, 4096 })
            {
                var detailed = Build(paths, rows, A.AggregatorResultMode.Detailed, "detailed");
                publicationCandidate ??= detailed;
                Compare(paths, rows, detailed);
                Save(paths, false);
            }

            Publish(paths, publicationCandidate!);
            Save(paths, true);
            return 0;
        }
        catch (Exception exception)
        {
            originalError = exception.ToString();
            Save(paths, false);
            Console.Error.WriteLine(originalError);
            return 1;
        }
    }

    private static A.AggregatorRunResult Build(ProjectServicePaths paths, int rows,
        A.AggregatorResultMode mode, string flavor)
    {
        var path = Path.Combine(paths.RunRoot, $"critical-path-{rows}-{flavor}.sqlite");
        var identity = new A.AssetIdentityInput(Guid(1), "Assets/CriticalPath.asset", "yaml_candidate",
            A.AssetNodeKind.Structured, A.OutgoingCoverageKind.Structured, Sha("meta"), Sha("source"),
            A.SourceEvidenceKinds.ContentSha256V1, Sha("source"), 1);
        var facts = Enumerable.Range(0, rows).Select(index => new A.ReferenceFactInput(
            identity.Guid, Guid(100 + index % 8), A.ReferenceRelation.SerializedReference,
            new A.ReferenceEvidenceInput(identity.SourcePath, "critical_path_test",
                new(0, 114, 101, false), "field/" + index.ToString("D6", CultureInfo.InvariantCulture),
                index + 1, 5, 2100000, 2, null))).ToArray();
        var batches = facts.Chunk(64).Select((chunk, index) => A.FactBatchInput.Create(index, chunk)).ToArray();
        var aggregator = new A.SingleWriterFactAggregator(path,
            new A.AggregatorLimits(128, 2, new(64, 256 * 1024), new(16, 64 * 1024)),
            resultMode: mode);
        try
        {
            Send(aggregator, new A.AssetIdentityAccepted(identity));
            var catalog = A.TargetCatalogBatchInput.Create(0,
                Enumerable.Range(100, 8).Select(index => new A.TargetCatalogEntryInput(
                    Guid(index), A.TargetCatalogKind.ExcludedTarget)).ToArray());
            Send(aggregator, new A.TargetCatalogBatchAccepted(catalog));
            Send(aggregator, new A.CandidateCatalogCompleted(1, 1, 8, catalog.SerializedByteCount));
            Send(aggregator, new A.ProviderFileStarted("critical-path-attempt", identity.SourcePath,
                identity.Guid, "critical_path_test", "v1"));
            foreach (var batch in batches) Send(aggregator, new A.FactBatchProduced(
                "critical-path-attempt", identity.SourcePath, batch));
            Send(aggregator, new A.ProviderFileCompleted("critical-path-attempt", identity.SourcePath,
                batches.Length, rows, batches.Sum(value => value.SerializedByteCount), new(7, 13, 0)));
            return aggregator.CompleteAsync().GetAwaiter().GetResult();
        }
        finally { aggregator.DisposeAsync().AsTask().GetAwaiter().GetResult(); }

        static void Send(A.SingleWriterFactAggregator aggregator, A.AggregatorMessage message) =>
            aggregator.PublishAsync(message).AsTask().GetAwaiter().GetResult();
    }

    private static void Compare(ProjectServicePaths paths, int rows,
        A.AggregatorRunResult detailedRun)
    {
        var beforeInfo = new FileInfo(detailedRun.DatabasePath);
        var beforeSize = beforeInfo.Length;
        var beforeHash = HashFile(detailedRun.DatabasePath);
        var detailedCosts = new A.InspectionCostDiagnostics();
        var summaryCosts = new A.InspectionCostDiagnostics();
        var detailed = A.AggregatorDatabase.Inspect(detailedRun.DatabasePath, detailedCosts,
            "critical_path.detailed");
        var summary = A.AggregatorDatabase.InspectSummary(detailedRun.DatabasePath, summaryCosts,
            "critical_path.summary");
        var afterInfo = new FileInfo(detailedRun.DatabasePath);
        var afterSize = afterInfo.Length;
        var afterHash = HashFile(detailedRun.DatabasePath);
        Require(beforeSize == afterSize && beforeHash == afterHash,
            $"rows_{rows}_same_fixed_database_changed");
        var detailedSummary = A.CandidateSummary.FromSnapshot(detailed);
        Require(JsonSerializer.Serialize(detailedSummary) == JsonSerializer.Serialize(summary.Summary),
            $"rows_{rows}_summary_scalars_changed");
        Require(detailed.LogicalContentSha256 == summary.Summary.LogicalContentSha256,
            $"rows_{rows}_logical_hash_changed");
        Require(summary.Detail == null && summary.Degradation != null,
            $"rows_{rows}_summary_detail_not_omitted");
        Require(detailedRun.HasDetailedSnapshot && detailedRun.Metrics.ValidationBreakdown?.ResultMode ==
            A.AggregatorResultMode.Detailed, $"rows_{rows}_worker_mode_materialization_changed");
        Require(HasStage(summaryCosts.Snapshot(), "critical_path.summary.logical_hash", "reference_evidence_query"),
            $"rows_{rows}_summary_hash_not_observed");
        Require(HasStage(detailedCosts.Snapshot(), "critical_path.detailed.snapshot", "evidence_materialization"),
            $"rows_{rows}_detailed_materialization_not_observed");

        var detailSnapshot = detailedCosts.Snapshot();
        var summarySnapshot = summaryCosts.Snapshot();
        Cases.Add(new
        {
            rows,
            database_bytes = new { before = beforeSize, after = afterSize },
            database_sha256 = new { before = beforeHash, after = afterHash },
            logical_hash = detailed.LogicalContentSha256,
            detailed_worker_validation = detailedRun.Metrics.ValidationBreakdown,
            detailed_read = detailSnapshot,
            summary_read = summarySnapshot,
            detail_materialization_microseconds = Sum(detailSnapshot, "critical_path.detailed.snapshot",
                "assets_materialization", "attempts_materialization", "evidence_materialization", "edges_materialization"),
            summary_projection_microseconds = Sum(summarySnapshot, "critical_path.summary",
                "assets_projection", "attempts_projection"),
            detailed_hash_microseconds = Sum(detailSnapshot, "critical_path.detailed.snapshot", "logical_hash"),
            summary_hash_microseconds = Sum(summarySnapshot, "critical_path.summary", "logical_hash"),
            semantics = new { detailed = detailSnapshot.Semantics, summary = summarySnapshot.Semantics }
        });
        Checks.Add($"same_fixed_logical_content_{rows}");
        Checks.Add($"summary_omits_detail_and_preserves_degradation_{rows}");
        Checks.Add($"canonical_hash_remains_in_summary_{rows}");
        Console.WriteLine($"SUMMARY_CRITICAL_CASE|rows={rows}|detailed_materialization_us=" +
            Sum(detailSnapshot, "critical_path.detailed.snapshot", "evidence_materialization") +
            "|summary_hash_us=" + Sum(summarySnapshot, "critical_path.summary", "logical_hash"));
    }

    private static void Publish(ProjectServicePaths paths, A.AggregatorRunResult candidate)
    {
        var root = Path.Combine(paths.RunRoot, "critical-path-publication");
        var costs = new A.InspectionCostDiagnostics();
        var result = new A.ImmutableGenerationPublisher(paths.RunRoot, root, costs: costs).Publish(
            candidate, "11111111-1111-4111-8111-111111111111");
        Require(File.Exists(result.DatabasePath), "publisher_generation_missing");
        Require(HasStage(costs.Snapshot(), "publish.candidate_acceptance.inspect", "total"),
            "publisher_candidate_inspect_not_observed");
        Require(HasStage(costs.Snapshot(), "publish.copy_validation.inspect", "total"),
            "publisher_copy_inspect_not_observed");
        Publications.Add(new { kind = "new_generation", costs = costs.Snapshot() });
        Checks.Add("publisher_fresh_inspect_boundaries_preserved");
    }

    private static void Save(ProjectServicePaths paths, bool complete)
    {
        var record = new
        {
            schema = "unity-resdb-summary-critical-path-reassessment-v1",
            run_id = Path.GetFileName(paths.RunRoot),
            repository_identity = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY"),
            source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
            complete, original_error = originalError, cases = Cases, publications = Publications, checks = Checks,
            limitations = "generated_fixed_sqlite_same_file_diagnostic;inclusive_nested_timings;no_allocation_or_speedup_claim;publisher_observation_is_one_new_generation"
        };
        var bytes = JsonSerializer.SerializeToUtf8Bytes(record, ProjectServiceJson.CanonicalOptions);
        Require(bytes.Length <= 2 * 1024 * 1024, "critical_path_artifact_bound");
        var path = Path.Combine(paths.RunRoot, "summary-critical-path-reassessment.json");
        paths.AssertOwned(path);
        using var output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
        output.Write(bytes); output.Flush(true);
    }

    private static bool HasStage(A.InspectionCostSnapshot snapshot, string parent, string stage) =>
        snapshot.Stages.Any(value => value.Parent == parent && value.Stage == stage && value.CompletedCount > 0);

    private static long Sum(A.InspectionCostSnapshot snapshot, string parent, params string[] stages) =>
        snapshot.Stages.Where(value => value.Parent == parent && stages.Contains(value.Stage, StringComparer.Ordinal))
            .Sum(value => value.Microseconds);

    private static string Guid(int value) => value.ToString("x32", CultureInfo.InvariantCulture);
    private static string Sha(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    private static string HashFile(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}
#endif
