#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using A = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class DirectCandidateSummaryContractTests
{
    private const int ExpectedPrimaryCount = 12;
    private static readonly List<ContractFixtureResult> Primary = new();
    private static readonly List<object> Cases = new();
    private static readonly List<object> Publications = new();
    private static readonly List<string> Checks = new();
    private static IReadOnlyList<ContractFixtureResult> adjacent = Array.Empty<ContractFixtureResult>();
    private static int ordinarySummaryObservations;

    public static int Run(ProjectServicePaths paths)
    {
        string? originalError = null;
        try
        {
            A.AggregatorRunResult? candidate = null;
            Check("empty_direct_candidate", () => Compare(Fixture(paths, "empty", empty: true)));
            Check("complete_repeated_evidence_exact_summary_and_structure", () =>
            {
                candidate = Fixture(paths, "complete"); Compare(candidate);
                Require(candidate.Summary.EvidenceCount == 2 && candidate.Summary.EdgeCount == 1, "duplicate_evidence_changed");
                IndexWorkerProcess.ValidateCandidateDegradationPolicy(candidate.Degradation, 25);
            });
            Check("default_detailed_mode_explicit_inspect_unchanged", () =>
            {
                var detailed = Fixture(paths, "default", mode: A.AggregatorResultMode.Detailed);
                Require(detailed.HasDetailedSnapshot && detailed.Database.Evidence.Count == 2, "default_detail_missing");
                Same(detailed.Database, A.AggregatorDatabase.Inspect(detailed.DatabasePath), "default_exact_detail");
                Compare(detailed);
            });
            Check("recorded_timeout_direct_degradation", () =>
            {
                var degraded = Fixture(paths, "degraded", failed: true); Compare(degraded);
                Require(degraded.Summary.CandidateStatus == "valid_degraded", "timeout_status");
                IndexWorkerProcess.ValidateCandidateDegradationPolicy(degraded.Degradation, 25);
                Throws<IndexWorkerContractException>(() => IndexWorkerProcess.ValidateCandidateDegradationPolicy(degraded.Degradation, 0));
            });
            Check("stale_last_known_good_direct_projection", () =>
            {
                var stale = Fixture(paths, "stale", failed: true, baseline: new(candidate!.DatabasePath, candidate.Summary.LogicalContentSha256));
                Compare(stale);
                Require(stale.Summary.RetainedLastKnownGoodAssetCount == 1 && stale.Summary.RetainedLastKnownGoodEvidenceCount == 2 &&
                    stale.Degradation.Assets[0].Freshness == "stale", "stale_retention");
                IndexWorkerProcess.ValidateCandidateDegradationPolicy(stale.Degradation, 25);
            });
            Check("v4_summary_reader_compatibility", () =>
            {
                var path = Path.Combine(paths.RunRoot, "legacy-v4.sqlite"); CreateLegacyV4Database(path);
                var read = A.AggregatorDatabase.InspectSummary(path); CompareRead(path, read);
                Require(read.Summary.SchemaVersion == 4 && read.Degradation!.Assets.Count == 1, "v4_branch_missing");
            });
            Check("v6_scoped_reader_compatibility", () => Compare(Fixture(paths, "scoped-v6", coverage: A.AggregatorDatabase.ScopedCoverageSchema)));
            Check("v7_coverage_bounded_summary_33_paths", () =>
            {
                var meta = Fixture(paths, "meta-v7", coverage: A.AggregatorDatabase.MetaCoverageSchema, conflicts: 33); Compare(meta);
                Require(meta.Summary.SchemaVersion == 7 && meta.Summary.ConflictedMetaSkippedCount == 33 &&
                    meta.Summary.ConflictedMetaPaths.Count == 32 && meta.Summary.ConflictedMetaPathsTruncated, "coverage_boundary");
                Throws<NotSupportedException>(() => ((IList<string>)meta.Summary.ConflictedMetaPaths).Clear());
                var malformed = Path.Combine(paths.RunRoot, "bad-coverage.sqlite"); File.Copy(meta.DatabasePath, malformed);
                Mutate(malformed, "PRAGMA ignore_check_constraints=ON; UPDATE meta_coverage_summary SET paths_truncated=0;");
                var left = Throws<InvalidDataException>(() => A.AggregatorDatabase.Inspect(malformed));
                var right = Throws<InvalidDataException>(() => A.AggregatorDatabase.InspectSummary(malformed));
                Require(left.Message == "SQLite meta coverage evidence is invalid." && right.Message == left.Message, "coverage_error_changed");
            });
            Check("malformed_rows_and_cardinality_fail_closed", () => Malformed(paths, candidate!));
            Check("summary_publication_safety_and_exact_inspection_counts", () => Publication(paths, candidate!));
            Check("retained_task128_eleven_primary", () => Require(SummaryDegradationProjectionContractTests.Run(paths, includeAdjacent: false) == 0, "task128_primary_failed"));
            Check("ordinary_worker_selects_direct_summary", () =>
            {
                DirectCandidateSummaryEvidenceObserver.Capture = result =>
                {
                    var evidence = result.DirectCandidateSummaryEvidence ?? throw new InvalidOperationException("ordinary_summary_evidence_missing");
                    Require(evidence.ResultMode == "summary" && evidence.DetailedInspectionAbsent &&
                        evidence.SummaryStagePresent && evidence.DetailedMaterializationAbsent &&
                        evidence.CanonicalHashExecuted && evidence.CompletedStages.Contains(
                            "validation.summary.logical_hash.reference_evidence_query", StringComparer.Ordinal),
                        "ordinary_summary_evidence_incomplete");
                    Interlocked.Increment(ref ordinarySummaryObservations);
                };
                try { adjacent = IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused(paths); }
                finally { DirectCandidateSummaryEvidenceObserver.Capture = null; }
                foreach (var value in adjacent) Console.WriteLine($"DIRECT_SUMMARY_ADJACENT|{value.Name}|{value.Passed}|{value.Difference}");
                Require(adjacent.Count == 9 && adjacent.All(value => value.Passed) && ordinarySummaryObservations > 0, "ordinary_adjacent_or_summary_branch_failed");
            });
            Save(true); return 0;
        }
        catch (Exception exception)
        {
            originalError = exception.ToString(); Save(false); Console.Error.WriteLine(originalError); return 1;
        }
        finally { DirectCandidateSummaryEvidenceObserver.Capture = null; }

        void Check(string name, Action action)
        {
            var timer = Stopwatch.StartNew();
            try { action(); Primary.Add(new(name, true, timer.ElapsedTicks * 1_000_000 / Stopwatch.Frequency, null)); }
            catch (Exception exception) { Primary.Add(new(name, false, timer.ElapsedTicks * 1_000_000 / Stopwatch.Frequency, exception.ToString())); Save(false); throw; }
            Save(false); Console.WriteLine("DIRECT_SUMMARY_PRIMARY|" + name + "|PASS");
        }
        void Save(bool complete)
        {
            var record = new { schema = "unity-resdb-direct-candidate-summary-v1", run_id = Path.GetFileName(paths.RunRoot),
                repository_identity = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY"),
                source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                production_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
                complete, original_error = originalError, expected_primary_count = ExpectedPrimaryCount, primary = Primary,
                cases = Cases, publications = Publications, checks = Checks, adjacent,
                ordinary_summary_observations = ordinarySummaryObservations,
                limitations = "generated_correctness_and_branch_evidence;canonical_hash_and_publisher_inspects_retained;materialization_absent_not_zero_measured;allocation_and_end_to_end_benefit_unmeasured" };
            var bytes = JsonSerializer.SerializeToUtf8Bytes(record, ProjectServiceJson.CanonicalOptions);
            Require(bytes.Length <= 1048576, "direct_summary_artifact_bound");
            var path = Path.Combine(paths.RunRoot, "direct-candidate-summary.json"); paths.AssertOwned(path);
            using var output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
            output.Write(bytes); output.Flush(true);
        }
    }

    private static A.AggregatorRunResult Fixture(ProjectServicePaths paths, string name,
        bool empty = false, bool failed = false, A.AggregatorResultMode mode = A.AggregatorResultMode.Summary,
        string coverage = A.AggregatorDatabase.CoverageSchema, int conflicts = 0, A.BaselineGenerationInput? baseline = null)
    {
        var databasePath = Path.Combine(paths.RunRoot, name + ".sqlite");
        var guid = new string('a', 32); var metaSha = new string('b', 64); var sourceSha = new string(baseline == null ? 'c' : 'd', 64);
        var identity = new A.AssetIdentityInput(guid, "Assets/Summary.unity", "unity_yaml_scene",
            A.AssetNodeKind.Structured, A.OutgoingCoverageKind.Structured, metaSha, sourceSha,
            A.SourceEvidenceKinds.ContentSha256V1, sourceSha, 1);
        var aggregator = new A.SingleWriterFactAggregator(databasePath, new(8, 2, new(4, 65536), new(4, 65536)),
            baseline, coverageSchema: coverage, resultMode: mode);
        A.AggregatorRunResult result;
        try
        {
            if (!empty)
            {
                Send(new A.AssetIdentityAccepted(identity));
                Send(new A.ProviderFileStarted("summary-attempt", identity.SourcePath, guid, "unity_yaml_v1", "v1"));
                if (failed) Send(new A.ProviderFileFailed("summary-attempt", identity.SourcePath, "file_timeout", "Recorded timeout", true, 0, 0, new(25, 0, 1)));
                else
                {
                    var fact = new A.ReferenceFactInput(guid, guid, A.ReferenceRelation.SerializedReference,
                        new(identity.SourcePath, "unity_yaml_v1", new(0, 114, 101, false), "m_Reference", 1, 5, 2100000, 2, null));
                    var batch = A.FactBatchInput.Create(0, new[] { fact, fact });
                    Send(new A.FactBatchProduced("summary-attempt", identity.SourcePath, batch));
                    Send(new A.ProviderFileCompleted("summary-attempt", identity.SourcePath, 1, 2, batch.SerializedByteCount, new(1, 1, 0)));
                }
            }
            var completion = new A.CandidateCatalogCompleted(empty ? 0 : 1, 0, 0, 0);
            if (coverage == A.AggregatorDatabase.MetaCoverageSchema)
            {
                var conflictPaths = Enumerable.Range(0, conflicts).Select(index => $"Assets/Conflict-{index:000}.asset").ToArray();
                completion = completion with { MetaCoverage = new(conflicts, conflictPaths.Take(32).ToArray(), conflicts > 32)
                    { CompleteConflictedMetaPaths = conflictPaths } };
            }
            Send(completion); result = aggregator.CompleteAsync().GetAwaiter().GetResult();
        }
        finally { aggregator.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
        if (mode == A.AggregatorResultMode.Summary)
        {
            Require(!result.HasDetailedSnapshot, "summary_contains_detail");
            Throws<InvalidOperationException>(() => { _ = result.Database; });
            AssertSummaryStructure(new(result.Summary, null, result.Degradation), result.Metrics.ValidationBreakdown!);
        }
        Cases.Add(new { name, mode = mode.ToString(), summary = result.Summary, degradation = result.Degradation,
            validation = result.Metrics.ValidationBreakdown, detailed_present = result.HasDetailedSnapshot,
            corpus = new { asset_rows = empty ? 0 : 1, attempted_facts = empty || failed ? 0 : 2, repeated_fact = true, conflicts, baseline = baseline?.LogicalContentSha256 } });
        return result;
        void Send(A.AggregatorMessage message) => aggregator.PublishAsync(message).AsTask().GetAwaiter().GetResult();
    }

    private static void Compare(A.AggregatorRunResult result) => CompareRead(result.DatabasePath,
        new(result.Summary, result.HasDetailedSnapshot ? result.Database : null, result.Degradation));

    private static void CompareRead(string path, A.CandidateInspection direct)
    {
        // Both adapters inspect exactly the same read-only SQLite content, never two independently built files.
        var originalBytes = File.ReadAllBytes(path);
        var detailed = A.AggregatorDatabase.Inspect(path);
        var costs = new A.InspectionCostDiagnostics();
        var reread = A.AggregatorDatabase.InspectSummary(path, costs, "compatibility.summary");
        Same(A.CandidateSummary.FromSnapshot(detailed), direct.Summary, "summary_scalars_changed");
        Same(direct.Summary, reread.Summary, "summary_reread_changed");
        Same(detailed.CreateDegradationView(), direct.Degradation!, "projection_changed");
        Same(direct.Degradation!, reread.Degradation!, "projection_reread_changed");
        Require(originalBytes.SequenceEqual(File.ReadAllBytes(path)), "inspection_mutated_file");
        Require(!costs.Snapshot().Stages.Any(value => value.Stage.EndsWith("_materialization", StringComparison.Ordinal)), "summary_reread_materialized_detail");
        Stage(costs.Snapshot(), "compatibility.summary", "logical_hash", 1);
        Cases.Add(new { kind = "fixed_database_exact_comparison", schema = detailed.SchemaVersion,
            detailed.LogicalContentSha256, detailed.AssetCount, detailed.AttemptCount, detailed.EvidenceCount, detail = costs.Snapshot() });
    }

    private static void AssertSummaryStructure(A.CandidateInspection value, A.AggregatorValidationBreakdown validation)
    {
        Require(value.Detail == null && value.Degradation != null, "summary_branch_detail_or_projection");
        Require(validation.ResultMode == A.AggregatorResultMode.Summary && validation.InspectMicroseconds == null &&
            validation.SummaryMicroseconds.HasValue, "omitted_detail_reported_as_measured_work");
        var costs = validation.Detail ?? throw new InvalidOperationException("summary_diagnostics_missing");
        Require(!costs.Stages.Any(stage => stage.Stage.EndsWith("_materialization", StringComparison.Ordinal) ||
            stage.Parent.StartsWith("validation.inspect", StringComparison.Ordinal)), "summary_executed_full_inspect");
        Stage(costs, "validation.summary", "assets_projection", 1);
        Stage(costs, "validation.summary", "attempts_projection", 1);
        Stage(costs, "validation.summary", "logical_hash", 1);
        Stage(costs, "validation.summary.logical_hash", "reference_evidence_query", 1);
    }

    private static void Malformed(ProjectServicePaths paths, A.AggregatorRunResult candidate)
    {
        var malformed = Path.Combine(paths.RunRoot, "bad-projection.sqlite"); File.Copy(candidate.DatabasePath, malformed);
        Mutate(malformed, "PRAGMA ignore_check_constraints=ON; UPDATE staging_metadata SET candidate_status='valid_degraded'; UPDATE assets SET completeness='invalid';");
        var detailed = A.AggregatorDatabase.Inspect(malformed);
        var left = Throws<A.AggregatorContractException>(() => detailed.CreateDegradationView());
        var right = Throws<A.AggregatorContractException>(() => A.AggregatorDatabase.InspectSummary(malformed));
        Require(left.Code == right.Code && right.Code == "candidate_degradation_projection_invalid", "projection_error_changed");
        var valid = candidate.Degradation;
        var cardinality = Throws<A.AggregatorContractException>(() => A.DegradationView.Create(
            candidate.Summary.CandidateStatus, 0, candidate.Summary.AssetCount + 1, candidate.Summary.AttemptCount,
            candidate.Summary.CompletedAttemptCount, 0, 0, valid.Assets, valid.Attempts));
        Require(cardinality.Code == right.Code, "shared_cardinality_check_missing");
        var states = Throws<A.AggregatorContractException>(() => A.DegradationView.Create(
            candidate.Summary.CandidateStatus, 0, candidate.Summary.AssetCount, candidate.Summary.AttemptCount,
            0, 0, 0, valid.Assets, valid.Attempts));
        Require(states.Code == right.Code, "shared_attempt_state_check_missing");
    }

    private static void Same<T>(T expected, T actual, string error) => Require(JsonSerializer.Serialize(expected) == JsonSerializer.Serialize(actual), error);
    private static void Stage(A.InspectionCostSnapshot costs, string parent, string stage, long count)
    {
        var value = costs.Stages.Single(value => value.Parent == parent && value.Stage == stage);
        Require(value.Count == count && value.CompletedCount == count && value.FailedCount == 0, "stage_" + parent + "." + stage);
    }
    private static void Mutate(string path, string sql)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = SqliteOpenMode.ReadWrite, Pooling = false }.ToString());
        connection.Open(); Execute(connection, sql);
    }
    private static void Execute(SqliteConnection connection, string sql)
    { using var command = connection.CreateCommand(); command.CommandText = sql; command.ExecuteNonQuery(); }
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
        var inspectParents = new List<string> { "publish.candidate_acceptance.inspect", "publish.copy_validation.inspect",
            "publish.staging_directory_validation.inspect", "publish.final_generation_validation.inspect" };
        if (hasOldActive) inspectParents.AddRange(new[] {
            "publish.old_active_before_publication.old_active_generation.inspect",
            "publish.old_active_before_switch.old_active_generation.inspect" });
        foreach (var parent in inspectParents) Stage(costs, parent, "total", 1);
        Require(costs.Stages.Where(value => value.Stage == "total" && value.Parent.EndsWith(".inspect", StringComparison.Ordinal))
            .Sum(value => value.Count) == inspectParents.Count, "publisher_inspect_count_changed");
        foreach (var parent in new[] { "publish.old_active_before_publication.old_active_generation", "publish.old_active_before_switch.old_active_generation" })
        {
            if (hasOldActive) Stage(costs, parent, "total", 1);
            else Require(!costs.Stages.Any(value => value.Parent == parent), "old_active_database_read_without_old_active");
        }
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
    private static void CreateLegacyV4Database(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        A.SqliteRuntime.Initialize();
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false
        }.ToString());
        connection.Open();
        Execute(connection, """
            PRAGMA application_id = 0x52534442;
            PRAGMA user_version = 4;
            CREATE TABLE staging_metadata (
              singleton INTEGER PRIMARY KEY, schema_identity TEXT, fact_schema TEXT,
              coverage_schema TEXT, state TEXT, candidate_status TEXT,
              baseline_logical_sha256 TEXT, baseline_asset_count INTEGER,
              removed_baseline_asset_count INTEGER);
            INSERT INTO staging_metadata VALUES (
              1, 'external-fact-staging-v4', 'normalized-reference-v2',
              'external-source-coverage-v1', 'validated', 'valid_complete', NULL, 0, 0);
            CREATE TABLE assets (
              guid TEXT PRIMARY KEY, source_path TEXT, resource_class TEXT, node_kind TEXT,
              outgoing_coverage TEXT, meta_sha256 TEXT, source_sha256 TEXT,
              fact_meta_sha256 TEXT, fact_source_sha256 TEXT, validity TEXT,
              completeness TEXT, freshness TEXT, last_failure_code TEXT);
            INSERT INTO assets VALUES (
              '11111111111111111111111111111111', 'Assets/legacy.asset', 'asset',
              'identity_only', 'identity_only',
              'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa',
              'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb',
              'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa',
              'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb',
              'valid', 'complete', 'candidate', NULL);
            CREATE TABLE target_catalog (guid TEXT PRIMARY KEY, target_state TEXT);
            CREATE TABLE file_attempts (
              attempt_id TEXT PRIMARY KEY, source_guid TEXT, source_path TEXT,
              attempt_class TEXT, provider TEXT, registry_version TEXT, state TEXT,
              provisional_batch_count INTEGER, provisional_fact_count INTEGER,
              provisional_serialized_fact_bytes INTEGER, committed_fact_count INTEGER,
              failure_code TEXT, failure_message TEXT, elapsed_milliseconds INTEGER,
              source_bytes_read INTEGER, diagnostic_count INTEGER);
            CREATE TABLE provisional_reference_facts (
              attempt_id TEXT, batch_sequence INTEGER, fact_ordinal INTEGER,
              source_guid TEXT, target_guid TEXT, relation TEXT, target_state TEXT,
              source_path TEXT, provider TEXT, document_index INTEGER,
              document_class_id INTEGER, document_anchor INTEGER,
              document_stripped INTEGER, field_path TEXT, source_line INTEGER,
              source_column INTEGER, target_file_id INTEGER, serialized_type INTEGER,
              meta_first_type TEXT, meta_first_assembly TEXT, meta_first_name TEXT);
            CREATE TABLE reference_evidence (
              evidence_id INTEGER PRIMARY KEY, source_guid TEXT, target_guid TEXT,
              relation TEXT, target_state TEXT, source_path TEXT, provider TEXT,
              document_index INTEGER, document_class_id INTEGER, document_anchor INTEGER,
              document_stripped INTEGER, field_path TEXT, source_line INTEGER,
              source_column INTEGER, target_file_id INTEGER, serialized_type INTEGER,
              meta_first_type TEXT, meta_first_assembly TEXT, meta_first_name TEXT);
            CREATE TABLE reference_edges (
              source_guid TEXT, target_guid TEXT, relation TEXT,
              PRIMARY KEY (source_guid, target_guid, relation));
            """);
    }


    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}
#endif
