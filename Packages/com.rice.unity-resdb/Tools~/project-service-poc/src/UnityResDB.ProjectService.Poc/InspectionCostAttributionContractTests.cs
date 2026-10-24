#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using A = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class InspectionCostAttributionContractTests
{
    private static readonly List<object> Cases = new();
    private static readonly List<object> Publications = new();
    private static readonly List<string> Checks = new();
    private static IReadOnlyList<ContractFixtureResult> adjacent = Array.Empty<ContractFixtureResult>();
    private static string? originalError;

    public static int Run(ProjectServicePaths paths)
    {
        try
        {
            A.AggregatorRunResult? first = null;
            foreach (var rows in new[] { 64, 4096 })
            foreach (var width in new[] { 16, 256 })
            {
                var result = Fixture(paths, rows, width);
                first ??= result;
                Save(paths, false);
            }
            Publication(paths, first!);
            Save(paths, false);
            adjacent = IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused(paths);
            foreach (var result in adjacent)
                Console.WriteLine($"INSPECTION_ADJACENT|{result.Name}|{result.Passed}|{result.Difference}");
            Require(adjacent.Count == 9 && adjacent.All(value => value.Passed), "ordinary_adjacent_failed");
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

    private static A.AggregatorRunResult Fixture(ProjectServicePaths paths, int rows, int width)
    {
        var name = $"rows-{rows}-field-{width}";
        var databasePath = Path.Combine(paths.RunRoot, name + ".sqlite");
        var identity = new A.AssetIdentityInput(Guid(1), "Assets/Inspection.asset", "yaml_candidate",
            A.AssetNodeKind.Structured, A.OutgoingCoverageKind.Structured, Sha("meta"), Sha("source"),
            A.SourceEvidenceKinds.ContentSha256V1, Sha("source"), 1);
        var facts = Enumerable.Range(0, rows).Select(index => new A.ReferenceFactInput(
            identity.Guid, Guid(100 + index % 8), A.ReferenceRelation.SerializedReference,
            new A.ReferenceEvidenceInput(identity.SourcePath, "inspection_test", new(0, 114, 101, false),
                new string('f', width), index + 1, 5, 2100000, 2, null))).ToArray();
        var expectedEvidence = facts.Select(fact => new A.StoredEvidence(identity.Guid, fact.TargetGuid,
            "serialized_reference", "excluded_target", identity.SourcePath, "inspection_test", 0, 114,
            101, false, fact.Evidence.FieldPath, fact.Evidence.SourceLine, 5, 2100000, 2, null, null, null))
            .OrderBy(value => value.TargetGuid, StringComparer.Ordinal).ThenBy(value => value.SourceLine).ToArray();
        var batches = facts.Chunk(64).Select((chunk, index) => A.FactBatchInput.Create(index, chunk)).ToArray();
        var started = Stopwatch.GetTimestamp();
        var aggregator = new A.SingleWriterFactAggregator(databasePath,
            new A.AggregatorLimits(128, 2, new(64, 256 * 1024), new(16, 64 * 1024)));
        A.AggregatorRunResult result;
        try
        {
            Publish(new A.AssetIdentityAccepted(identity));
            var catalog = A.TargetCatalogBatchInput.Create(0,
                Enumerable.Range(100, 8).Select(index => new A.TargetCatalogEntryInput(Guid(index), A.TargetCatalogKind.ExcludedTarget)).ToArray());
            Publish(new A.TargetCatalogBatchAccepted(catalog));
            Publish(new A.CandidateCatalogCompleted(1, 1, 8, catalog.SerializedByteCount));
            Publish(new A.ProviderFileStarted("inspection-attempt", identity.SourcePath, identity.Guid, "inspection_test", "v1"));
            foreach (var batch in batches) Publish(new A.FactBatchProduced("inspection-attempt", identity.SourcePath, batch));
            Publish(new A.ProviderFileCompleted("inspection-attempt", identity.SourcePath, batches.Length, rows,
                batches.Sum(value => value.SerializedByteCount), new(7, 13, 0)));
            result = aggregator.CompleteAsync().GetAwaiter().GetResult();
        }
        finally { aggregator.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
        var elapsed = Micros(started);
        var db = result.Database;
        Require(db.Evidence.SequenceEqual(expectedEvidence) && db.Assets.Count == 1 && db.Attempts.Count == 1 &&
            db.EdgeCount == 8 && db.TargetCatalogCount == 8 && db.CandidateStatus == "valid_complete" &&
            db.Attempts[0].CommittedFactCount == rows && db.ProvisionalFactCount == 0, name + "_exact_content");
        Require(db.Edges.SequenceEqual(Enumerable.Range(100, 8).Select(index => new A.StoredEdge(identity.Guid, Guid(index), "serialized_reference"))), name + "_exact_edges");
        var costs = new A.InspectionCostDiagnostics();
        var observed = A.AggregatorDatabase.Inspect(databasePath, costs, "fixture.inspect");
        var plain = A.AggregatorDatabase.Inspect(databasePath);
        Same(db, observed); Same(plain, observed);
        var validation = result.Metrics.ValidationBreakdown ?? throw new InvalidOperationException("validation_missing");
        Require(validation.Detail != null, "validation_detail_missing");
        foreach (var stage in new[] { "overlap_check", "transaction_begin", "update", "unresolved_verification", "transaction_commit" })
            Stage(validation.Detail!, "validation.target_resolution", stage, 1);
        Stage(validation.Detail!, "validation.metadata_finalize", "validated_state_update", 1);
        Stage(validation.Detail!, "validation.metadata_finalize", "pragma_optimize", 1);
        var detail = costs.Snapshot();
        foreach (var stage in new[] { "connection_open", "metadata_validation", "metadata_read", "assets_materialization", "attempts_materialization",
            "evidence_materialization", "edges_materialization", "coverage_checks", "counters", "logical_hash" })
            Stage(detail, "fixture.inspect.snapshot", stage, 1);
        foreach (var table in new[] { "staging_metadata", "assets", "target_catalog", "file_attempts", "reference_evidence", "reference_edges" })
            Stage(detail, "fixture.inspect.snapshot.logical_hash", table + "_query", 1);
        Stage(detail, "fixture.inspect.snapshot.logical_hash", "metadata_validation", 1);
        Cases.Add(new { name, evidence_rows = rows, ascii_field_path_characters = width,
            total_field_path_bytes = (long)rows * width, fact_batch_count = batches.Length,
            serialized_fact_bytes = batches.Sum(value => value.SerializedByteCount), elapsed_microseconds = elapsed,
            db.DatabaseBytes, db.AssetCount, db.AttemptCount, db.EvidenceCount, db.EdgeCount, db.TargetCatalogCount,
            db.LogicalContentSha256, corpus_sha256 = Sha(string.Join("\n", facts.Select(value => value.TargetGuid + "|" + value.Evidence.FieldPath + "|" + value.Evidence.SourceLine))),
            validation, inspect = detail });
        Checks.Add(name + "_content_hash_lists_and_stage_binding");
        Console.WriteLine($"INSPECTION_CASE|{name}|rows={rows}|field={width}|elapsed_us={elapsed}|validation_us={result.Metrics.ValidationMicroseconds}");
        return result;

        void Publish(A.AggregatorMessage message) => aggregator.PublishAsync(message).AsTask().GetAwaiter().GetResult();
    }

    private static void Publication(ProjectServicePaths paths, A.AggregatorRunResult candidate)
    {
        var root = Path.Combine(paths.RunRoot, "inspection-publication");
        var generation1 = "11111111-1111-4111-8111-111111111111";
        var generation2 = "22222222-2222-4222-8222-222222222222";
        var original = File.ReadAllBytes(candidate.DatabasePath);
        var firstCosts = new A.InspectionCostDiagnostics();
        var first = new A.ImmutableGenerationPublisher(paths.RunRoot, root, costs: firstCosts);
        var firstResult = first.Publish(candidate, generation1);
        CheckPublication(firstCosts.Snapshot(), false);
        Require(File.ReadAllBytes(firstResult.DatabasePath).SequenceEqual(original), "first_copy_bytes_changed");
        Publications.Add(new { kind = "new_generation_no_old_active", costs = firstCosts.Snapshot() });

        var replacementCosts = new A.InspectionCostDiagnostics();
        var replacement = new A.ImmutableGenerationPublisher(paths.RunRoot, root, costs: replacementCosts);
        var next = replacement.Publish(candidate, generation2);
        CheckPublication(replacementCosts.Snapshot(), true);
        Require(File.ReadAllBytes(next.DatabasePath).SequenceEqual(original), "replacement_copy_bytes_changed");
        Publications.Add(new { kind = "replacement_with_old_active", costs = replacementCosts.Snapshot() });
        var queryCosts = new A.InspectionCostDiagnostics();
        var query = new A.ImmutableGenerationPublisher(paths.RunRoot, root, costs: queryCosts).ReadActiveForQuery();
        Require(query?.Generation == generation2, "query_entry_generation");
        Stage(queryCosts.Snapshot(), "query_entry.directory_validation", "database_validation", 1);
        Publications.Add(new { kind = "query_entry", costs = queryCosts.Snapshot() });
        Checks.Add("publication_exact_copies_new_replacement_query_and_invocation_counts");

        // Mutate owned copies only. Preserve the original candidate and active immutable files.
        var sourceTamper = Path.Combine(paths.RunRoot, "inspection-source-tampered.sqlite");
        File.Copy(candidate.DatabasePath, sourceTamper);
        Tamper(sourceTamper);
        var sourceError = Throws<A.PublicationContractException>(() => replacement.Publish(candidate with { DatabasePath = sourceTamper }, "33333333-3333-4333-8333-333333333333"));
        Require(sourceError.Code == "publication_candidate_changed", "source_tamper_reason");
        Preserved(); Checks.Add("source_tamper_rejected_old_active_preserved");

        var copyInjector = new Injection(point =>
        {
            if (point == A.PublicationFailurePoint.AfterCandidateCopy)
                Tamper(Directory.GetFiles(Path.Combine(root, "staging"), "resdb.sqlite", SearchOption.AllDirectories).Single());
        });
        var copyError = Throws<A.PublicationContractException>(() => new A.ImmutableGenerationPublisher(paths.RunRoot, root, copyInjector)
            .Publish(candidate, "44444444-4444-4444-8444-444444444444"));
        Require(copyError.Code == "publication_generation_invalid", "copy_tamper_reason");
        Preserved(); Checks.Add("copy_tamper_rejected_old_active_preserved");

        using var cancel = new CancellationTokenSource();
        var cancellation = new Injection(point => { if (point == A.PublicationFailurePoint.BeforeGenerationCommit) cancel.Cancel(); });
        Throws<OperationCanceledException>(() => new A.ImmutableGenerationPublisher(paths.RunRoot, root, cancellation)
            .Publish(candidate, "55555555-5555-4555-8555-555555555555", cancel.Token));
        Preserved(); Checks.Add("publication_cancellation_old_active_preserved");

        void Preserved()
        {
            Require(replacement.ReadActive()!.Generation == generation2 &&
                File.ReadAllBytes(candidate.DatabasePath).SequenceEqual(original) &&
                File.ReadAllBytes(firstResult.DatabasePath).SequenceEqual(original) &&
                File.ReadAllBytes(next.DatabasePath).SequenceEqual(original), "original_or_active_changed");
        }
    }

    private static void CheckPublication(A.InspectionCostSnapshot costs, bool hasOldActive)
    {
        foreach (var stage in new[] { "candidate_acceptance", "candidate_file_sha", "durable_copy", "copy_validation" }) Stage(costs, "publish", stage, 1);
        foreach (var parent in new[] { "publish.staging_directory_validation", "publish.final_generation_validation",
            "publish.old_active_before_publication", "publish.old_active_before_switch" }) Stage(costs, parent, "total", 1);
        foreach (var parent in new[] { "publish.old_active_before_publication.old_active_generation", "publish.old_active_before_switch.old_active_generation" })
        {
            if (hasOldActive) Stage(costs, parent, "total", 1);
            else Require(!costs.Stages.Any(value => value.Parent == parent), "old_active_database_read_without_old_active");
        }
    }

    private static void Same(A.StagingDatabaseSnapshot expected, A.StagingDatabaseSnapshot actual)
    {
        // Full serialized snapshot checks scalars, list order and canonical logical hash.
        Require(JsonSerializer.Serialize(expected) == JsonSerializer.Serialize(actual), "snapshot_observation_changed_output");
    }

    private static void Stage(A.InspectionCostSnapshot costs, string parent, string name, long count)
    {
        var value = costs.Stages.Single(value => value.Parent == parent && value.Stage == name);
        Require(value.Count == count && value.CompletedCount == count && value.FailedCount == 0 && value.Microseconds >= 0, "stage_binding_" + parent + "." + name);
    }

    private static void Save(ProjectServicePaths paths, bool complete)
    {
        var record = new { schema = "unity-resdb-inspection-cost-attribution-v1", run_id = Path.GetFileName(paths.RunRoot),
            repository_identity = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY"),
            source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
            complete, original_error = originalError, cases = Cases, publications = Publications, checks = Checks, adjacent,
            limitations = "generated_only;one_formal_observation;inclusive_nested_timers;no_speedup_threshold;512KiB_and_4MiB_prior_cases_are_single_wide_field_not_row_scaling" };
        var bytes = JsonSerializer.SerializeToUtf8Bytes(record, ProjectServiceJson.CanonicalOptions);
        Require(bytes.Length <= 1048576, "inspection_artifact_bound");
        var path = Path.Combine(paths.RunRoot, "inspection-cost-attribution.json"); paths.AssertOwned(path);
        using var output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
        output.Write(bytes); output.Flush(true);
    }

    private static void Tamper(string path)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadWrite, Pooling = false }.ToString());
        connection.Open(); using var command = connection.CreateCommand();
        command.CommandText = "UPDATE reference_evidence SET field_path = 'tampered' WHERE evidence_id = (SELECT min(evidence_id) FROM reference_evidence);";
        Require(command.ExecuteNonQuery() == 1, "tamper_fixture_row_count");
    }
    private sealed class Injection(Action<A.PublicationFailurePoint> action) : A.IPublicationFailureInjector
    { public void Hit(A.PublicationFailurePoint point) => action(point); }
    private static T Throws<T>(Action action) where T : Exception
    { try { action(); } catch (T exception) { return exception; } throw new InvalidOperationException("expected_" + typeof(T).Name); }
    private static string Guid(int value) => value.ToString("x32", CultureInfo.InvariantCulture);
    private static string Sha(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    private static long Micros(long started) => (long)((Stopwatch.GetTimestamp() - started) * 1_000_000.0 / Stopwatch.Frequency);
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}
#endif
