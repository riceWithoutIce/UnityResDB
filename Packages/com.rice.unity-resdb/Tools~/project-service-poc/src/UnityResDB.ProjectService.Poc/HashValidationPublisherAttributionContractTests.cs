#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using A = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

// Harness-only attribution. It observes existing validation, hash and publisher
// boundaries and deliberately does not alter production behavior.
internal static class HashValidationPublisherAttributionContractTests
{
    private static readonly List<object> Cases = new();
    private static readonly List<object> Publications = new();
    private static readonly List<string> Checks = new();
    private static string? originalError;

    public static int Run(ProjectServicePaths paths)
    {
        try
        {
            A.AggregatorRunResult? first = null;
            foreach (var rows in new[] { 64, 4096 })
            {
                var candidate = Build(paths, rows);
                first ??= candidate;
                Observe(paths, rows, candidate);
                Save(paths, false);
            }

            Publish(paths, first!);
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

    private static A.AggregatorRunResult Build(ProjectServicePaths paths, int rows)
    {
        var databasePath = Path.Combine(paths.RunRoot, $"attribution-{rows}.sqlite");
        var identity = new A.AssetIdentityInput(Guid(1), "Assets/Attribution.asset", "yaml_candidate",
            A.AssetNodeKind.Structured, A.OutgoingCoverageKind.Structured, Sha("meta"), Sha("source"),
            A.SourceEvidenceKinds.ContentSha256V1, Sha("source"), 1);
        var facts = Enumerable.Range(0, rows).Select(index => new A.ReferenceFactInput(
            identity.Guid, Guid(100 + index % 8), A.ReferenceRelation.SerializedReference,
            new A.ReferenceEvidenceInput(identity.SourcePath, "hash_validation_test", new(0, 114, 101, false),
                "field/" + index.ToString("D6", CultureInfo.InvariantCulture), index + 1, 5, 2100000, 2, null))).ToArray();
        var batches = facts.Chunk(64).Select((chunk, index) => A.FactBatchInput.Create(index, chunk)).ToArray();
        var aggregator = new A.SingleWriterFactAggregator(databasePath,
            new A.AggregatorLimits(128, 2, new(64, 256 * 1024), new(16, 64 * 1024)));
        try
        {
            Send(new A.AssetIdentityAccepted(identity));
            var catalog = A.TargetCatalogBatchInput.Create(0, Enumerable.Range(100, 8)
                .Select(index => new A.TargetCatalogEntryInput(Guid(index), A.TargetCatalogKind.ExcludedTarget)).ToArray());
            Send(new A.TargetCatalogBatchAccepted(catalog));
            Send(new A.CandidateCatalogCompleted(1, 1, 8, catalog.SerializedByteCount));
            Send(new A.ProviderFileStarted("attribution-attempt", identity.SourcePath, identity.Guid, "hash_validation_test", "v1"));
            foreach (var batch in batches) Send(new A.FactBatchProduced("attribution-attempt", identity.SourcePath, batch));
            Send(new A.ProviderFileCompleted("attribution-attempt", identity.SourcePath, batches.Length, rows,
                batches.Sum(value => value.SerializedByteCount), new(7, 13, 0)));
            return aggregator.CompleteAsync().GetAwaiter().GetResult();
        }
        finally { aggregator.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
        void Send(A.AggregatorMessage message) => aggregator.PublishAsync(message).AsTask().GetAwaiter().GetResult();
    }

    private static void Observe(ProjectServicePaths paths, int rows, A.AggregatorRunResult candidate)
    {
        Require(candidate.HasDetailedSnapshot, $"rows_{rows}_detailed_candidate_missing");
        var validation = candidate.Metrics.ValidationBreakdown ?? throw new InvalidOperationException("validation_missing");
        Require(validation.Detail != null && validation.InspectMicroseconds.HasValue,
            $"rows_{rows}_validation_attribution_missing");
        var costsDetailed = new A.InspectionCostDiagnostics();
        var costsSummary = new A.InspectionCostDiagnostics();
        var before = File.ReadAllBytes(candidate.DatabasePath);
        var detailed = A.AggregatorDatabase.Inspect(candidate.DatabasePath, costsDetailed, $"attribution.{rows}.detailed");
        var summary = A.AggregatorDatabase.InspectSummary(candidate.DatabasePath, costsSummary, $"attribution.{rows}.summary");
        var after = File.ReadAllBytes(candidate.DatabasePath);
        Require(before.SequenceEqual(after), $"rows_{rows}_database_changed");
        Require(detailed.LogicalContentSha256 == summary.Summary.LogicalContentSha256,
            $"rows_{rows}_logical_hash_changed");
        Require(summary.Detail == null && summary.Degradation != null, $"rows_{rows}_summary_detail_present");
        Require(Has(costsSummary.Snapshot(), $"attribution.{rows}.summary.logical_hash", "reference_evidence_query"),
            $"rows_{rows}_hash_not_observed");
        var detailStages = costsDetailed.Snapshot();
        Require(Has(detailStages, $"attribution.{rows}.detailed.snapshot", "logical_hash"), $"rows_{rows}_detailed_hash_missing");
        Cases.Add(new
        {
            rows,
            database_bytes = before.Length,
            database_sha256 = HashBytes(before),
            logical_content_sha256 = detailed.LogicalContentSha256,
            validation = new
            {
                validation.PreflightMicroseconds,
                validation.TargetResolutionMicroseconds,
                validation.CandidateFinalizationMicroseconds,
                validation.IntegrityCheckMicroseconds,
                validation.MetadataFinalizeMicroseconds,
                validation.InspectMicroseconds,
                validation.CloseAndDisposeGapMicroseconds,
                validation.ResultMode,
                validation.SummaryMicroseconds,
                detail = validation.Detail
            },
            detailed_hash = new { stages = detailStages, microseconds = Sum(detailStages, $"attribution.{rows}.detailed.snapshot", "logical_hash") },
            summary_hash = new { stages = costsSummary.Snapshot(), microseconds = Sum(costsSummary.Snapshot(), $"attribution.{rows}.summary", "logical_hash") },
            semantics = new { detailed = detailStages.Semantics, summary = costsSummary.Snapshot().Semantics }
        });
        Checks.Add($"same_file_summary_and_hash_{rows}");
        Checks.Add($"validation_components_attributed_{rows}");
        Console.WriteLine($"HASH_VALIDATION_CASE|rows={rows}|validation_us={validation.InspectMicroseconds}|detailed_hash_us=" +
            Sum(detailStages, $"attribution.{rows}.detailed.snapshot", "logical_hash") + "|summary_hash_us=" +
            Sum(costsSummary.Snapshot(), $"attribution.{rows}.summary", "logical_hash"));
    }

    private static void Publish(ProjectServicePaths paths, A.AggregatorRunResult candidate)
    {
        var root = Path.Combine(paths.RunRoot, "attribution-publication");
        var original = File.ReadAllBytes(candidate.DatabasePath);
        var firstCosts = new A.InspectionCostDiagnostics();
        var first = new A.ImmutableGenerationPublisher(paths.RunRoot, root, costs: firstCosts)
            .Publish(candidate, "11111111-1111-4111-8111-111111111111");
        Require(File.ReadAllBytes(first.DatabasePath).SequenceEqual(original), "first_copy_changed");
        CheckPublisher(firstCosts.Snapshot(), false);
        Publications.Add(new { kind = "new_generation", costs = firstCosts.Snapshot() });

        var replacementCosts = new A.InspectionCostDiagnostics();
        var replacement = new A.ImmutableGenerationPublisher(paths.RunRoot, root, costs: replacementCosts)
            .Publish(candidate, "22222222-2222-4222-8222-222222222222");
        Require(File.ReadAllBytes(replacement.DatabasePath).SequenceEqual(original), "replacement_copy_changed");
        CheckPublisher(replacementCosts.Snapshot(), true);
        Publications.Add(new { kind = "replacement_old_active", costs = replacementCosts.Snapshot() });

        var queryCosts = new A.InspectionCostDiagnostics();
        var active = new A.ImmutableGenerationPublisher(paths.RunRoot, root, costs: queryCosts).ReadActiveForQuery();
        Require(active?.Generation == "22222222-2222-4222-8222-222222222222", "query_generation_changed");
        Require(Has(queryCosts.Snapshot(), "query_entry.directory_validation", "database_validation"), "query_inspect_missing");
        Publications.Add(new { kind = "query_entry", costs = queryCosts.Snapshot() });
        Checks.Add("publisher_candidate_copy_staging_final_old_active_query_attributed");
    }

    private static void CheckPublisher(A.InspectionCostSnapshot costs, bool oldActive)
    {
        foreach (var stage in new[] { "candidate_acceptance", "candidate_file_sha", "durable_copy", "copy_validation" })
            Require(Has(costs, "publish", stage), "publisher_" + stage + "_missing");
        var inspectParents = new List<string> { "publish.candidate_acceptance.inspect", "publish.copy_validation.inspect",
            "publish.staging_directory_validation.inspect", "publish.final_generation_validation.inspect" };
        if (oldActive) inspectParents.AddRange(new[] {
            "publish.old_active_before_publication.old_active_generation.inspect",
            "publish.old_active_before_switch.old_active_generation.inspect" });
        foreach (var parent in inspectParents)
            Require(Has(costs, parent, "total"), "publisher_" + parent + "_missing");
        Require(costs.Stages.Where(value => value.Stage == "total" && value.Parent.EndsWith(".inspect", StringComparison.Ordinal))
            .Sum(value => value.Count) == inspectParents.Count, "publisher_inspect_count_changed");
        foreach (var parent in new[] { "publish.old_active_before_publication.old_active_generation", "publish.old_active_before_switch.old_active_generation" })
            if (!oldActive) Require(!costs.Stages.Any(value => value.Parent == parent), "unexpected_old_active_read");
    }

    private static void Save(ProjectServicePaths paths, bool complete)
    {
        var record = new
        {
            schema = "unity-resdb-hash-validation-publisher-attribution-v1",
            run_id = Path.GetFileName(paths.RunRoot),
            repository_identity = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY"),
            source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
            complete, original_error = originalError, cases = Cases, publications = Publications, checks = Checks,
            limitations = "generated_fixed_sqlite_same_file;inclusive_nested_timings;no_speedup_or_allocation_claim;publisher_observation_new_and_replacement"
        };
        var bytes = JsonSerializer.SerializeToUtf8Bytes(record, ProjectServiceJson.CanonicalOptions);
        Require(bytes.Length <= 2 * 1024 * 1024, "attribution_artifact_bound");
        var path = Path.Combine(paths.RunRoot, "hash-validation-publisher-attribution.json");
        paths.AssertOwned(path);
        using var output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
        output.Write(bytes); output.Flush(true);
    }

    private static long Sum(A.InspectionCostSnapshot snapshot, string parent, string stage) =>
        snapshot.Stages.Where(value => value.Parent == parent && value.Stage == stage).Sum(value => value.Microseconds);
    private static bool Has(A.InspectionCostSnapshot snapshot, string parent, string stage) =>
        snapshot.Stages.Any(value => value.Parent == parent && value.Stage == stage && value.CompletedCount > 0);
    private static string Guid(int value) => value.ToString("x32", CultureInfo.InvariantCulture);
    private static string Sha(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    private static string HashBytes(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}
#endif
