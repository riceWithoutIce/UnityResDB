#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text.Json;
using A = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class SummaryDegradationProjectionContractTests
{
    public const int ExpectedPrimaryCount = 11;

    public static int Run(ProjectServicePaths paths, bool includeAdjacent = true)
    {
        var primary = new List<ContractFixtureResult>();
        IReadOnlyList<ContractFixtureResult> adjacent = Array.Empty<ContractFixtureResult>();
        try
        {
            Check("complete_candidate", () => Admit(Snapshot("valid_complete", "complete", "candidate", "completed")));
            Check("recorded_scene_timeout", () => Admit(Snapshot()));
            Check("allow_reject_predicates_match_original", PredicateEquivalence);
            Check("missing_incomplete_and_malformed_projection", Malformed);
            Check("asset_attempt_path_mismatch", () => Reject(Snapshot() with
                { Attempts = new[] { Attempt() with { SourcePath = "Assets/Other.unity" } } }));
            Check("unexpected_failure_states", UnexpectedFailures);
            Check("row_order_and_duplicate_policy_preserved", OrderingAndDuplicates);
            Check("immutable_projection_owns_rows", ImmutableOwnership);
            Check("current_snapshot_reprojects_without_stale_cache", FreshProjection);
            Check("detailed_snapshot_digest_and_publication_unchanged", () => DetailedCompatibility(paths));
            Check("projection_contains_only_policy_fields", Shape);
            if (includeAdjacent)
            {
                adjacent = IndexWorkerContractTests.RunOrdinaryYamlSingleStreamFocused(paths);
                foreach (var value in adjacent)
                    Console.WriteLine($"SUMMARY_DEGRADATION_ADJACENT|{value.Name}|{value.Passed}|{value.Difference}");
                Require(adjacent.Count == 9 && adjacent.All(value => value.Passed), "ordinary_adjacent_failed");
            }
            Save(true, null);
            return 0;
        }
        catch (Exception exception)
        {
            Save(false, exception.ToString());
            Console.Error.WriteLine(exception);
            return 1;
        }

        void Check(string name, Action action)
        {
            var timer = Stopwatch.StartNew();
            try { action(); primary.Add(new(name, true, timer.ElapsedTicks * 1_000_000 / Stopwatch.Frequency, null)); }
            catch (Exception exception)
            {
                primary.Add(new(name, false, timer.ElapsedTicks * 1_000_000 / Stopwatch.Frequency, exception.ToString()));
                throw;
            }
            Console.WriteLine("SUMMARY_DEGRADATION_PRIMARY|" + name + "|PASS");
        }

        void Save(bool complete, string? error)
        {
            var record = new { schema = "unity-resdb-summary-degradation-projection-v1", run_id = Path.GetFileName(paths.RunRoot),
                repository_identity = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY"),
                source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                production_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
                complete, error, expected_primary_count = ExpectedPrimaryCount, primary, adjacent,
                limitations = "correctness_only;detailed_materialization_retained;no_performance_claim;no_proof_reuse" };
            var path = Path.Combine(paths.RunRoot, "summary-degradation-projection.json"); paths.AssertOwned(path);
            using var output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
            output.Write(JsonSerializer.SerializeToUtf8Bytes(record, ProjectServiceJson.CanonicalOptions)); output.Flush(true);
        }
    }

    private static void PredicateEquivalence()
    {
        var basis = Snapshot();
        var values = new[]
        {
            basis, Snapshot("valid_complete", "complete", "candidate", "completed"),
            basis with { CandidateStatus = "valid_complete" },
            basis with { ProvisionalFactCount = 1 },
            basis with { Attempts = new[] { Attempt() with { AttemptClass = "unity_yaml_asset" } } },
            basis with { Attempts = new[] { Attempt() with { Provider = "other" } } },
            basis with { Attempts = new[] { Attempt() with { FailureCode = "other" } } },
            basis with { Attempts = new[] { Attempt() with { FailureMessage = " " } } },
            basis with { Attempts = new[] { Attempt() with { ElapsedMilliseconds = 0 } } },
            basis with { Attempts = new[] { Attempt() with { CommittedFactCount = 1 } } },
            basis with { Assets = new[] { Asset("complete", "candidate") } },
            basis with { Assets = new[] { Asset("complete", "stale") } }
        };
        foreach (var value in values)
        foreach (var timeout in new[] { 0, 25 })
            Require(Original(value, timeout) == Allowed(value, timeout), "old_policy_predicate_changed");
    }

    private static void Malformed()
    {
        Throws<IndexWorkerContractException>(() => IndexWorkerProcess.ValidateCandidateDegradationPolicy(null!, 25));
        foreach (var value in new[]
        {
            Snapshot() with { Assets = Array.Empty<A.StoredAssetState>() },
            Snapshot() with { Attempts = Array.Empty<A.StoredFileAttempt>() },
            Snapshot() with { Assets = null! }, Snapshot() with { Attempts = null! },
            Snapshot() with { Assets = new A.StoredAssetState[] { null! } },
            Snapshot() with { Attempts = new A.StoredFileAttempt[] { null! } },
            Snapshot() with { AssetCount = 2 }, Snapshot() with { AttemptCount = 2 },
            Snapshot() with { CancelledAttemptCount = 0 },
            Snapshot() with { CandidateStatus = "pending" }, Snapshot() with { ProvisionalFactCount = -1 },
            Snapshot() with { Assets = new[] { Asset() with { Completeness = "invalid" } } },
            Snapshot() with { Assets = new[] { Asset() with { SourcePath = " " } } },
            Snapshot() with { Attempts = new[] { Attempt() with { State = "invalid" } } }
        }) Throws<A.AggregatorContractException>(() => value.CreateDegradationView());
    }

    private static void UnexpectedFailures()
    {
        Reject(Snapshot("valid_degraded", "unknown", "candidate", "failed"));
        Reject(Snapshot("valid_degraded", "unknown", "candidate", "started"));
        Reject(Snapshot() with { Attempts = new[] { Attempt() with { FailureCode = "parse_failed" } } });
        Reject(Snapshot(), 0);
    }

    private static void OrderingAndDuplicates()
    {
        var first = Attempt(); var second = first with { SourcePath = "Assets/Second.unity" };
        var value = Snapshot() with { AssetCount = 3, AttemptCount = 3, CancelledAttemptCount = 3,
            Assets = new[] { Asset() with { SourcePath = second.SourcePath }, Asset(), Asset() },
            Attempts = new[] { second, first, first } };
        var projection = value.CreateDegradationView();
        Require(projection.Assets.Select(row => row.SourcePath).SequenceEqual(value.Assets.Select(row => row.SourcePath)) &&
            projection.Attempts.Select(row => row.SourcePath).SequenceEqual(value.Attempts.Select(row => row.SourcePath)), "projection_reordered_or_deduplicated");
        Require(Allowed(value) == Original(value, 25) && Allowed(value), "duplicate_set_semantics_changed");
    }

    private static void ImmutableOwnership()
    {
        var assets = new List<A.StoredAssetState> { Asset() };
        var attempts = new List<A.StoredFileAttempt> { Attempt() };
        var value = (Snapshot() with { Assets = assets, Attempts = attempts }).CreateDegradationView();
        assets.Clear(); attempts.Clear();
        Require(value.Assets.Count == 1 && value.Attempts.Count == 1, "projection_borrows_mutable_rows");
        Throws<NotSupportedException>(() => ((IList<A.DegradationAssetState>)value.Assets)[0] = new("changed", "complete", "candidate"));
        Throws<NotSupportedException>(() => ((IList<A.DegradationAttemptState>)value.Attempts).Clear());
    }

    private static void FreshProjection()
    {
        var snapshot = Snapshot(); var old = snapshot.CreateDegradationView();
        var updated = snapshot with { Attempts = new[] { Attempt() with { FailureCode = "parse_failed" } } };
        Require(!ReferenceEquals(old, snapshot.CreateDegradationView()) &&
            updated.CreateDegradationView().Attempts[0].FailureCode == "parse_failed", "projection_was_cached");
        Reject(updated);
    }

    private static void DetailedCompatibility(ProjectServicePaths paths)
    {
        var dbPath = Path.Combine(paths.RunRoot, "summary-detail.sqlite");
        var aggregator = new A.SingleWriterFactAggregator(dbPath, new(4, 2, new(4, 65536), new(4, 65536)));
        A.AggregatorRunResult candidate;
        try
        {
            var guid = new string('a', 32); var sha = new string('b', 64);
            Send(new A.AssetIdentityAccepted(new(guid, "Assets/Summary.unity", "unity_yaml_scene", A.AssetNodeKind.Structured,
                A.OutgoingCoverageKind.Structured, sha, sha, A.SourceEvidenceKinds.ContentSha256V1, sha, 1)));
            Send(new A.ProviderFileStarted("summary-attempt", "Assets/Summary.unity", guid, "unity_yaml_v1", "v1"));
            var batch = A.FactBatchInput.Create(0, new[] { new A.ReferenceFactInput(guid, guid,
                A.ReferenceRelation.SerializedReference, new("Assets/Summary.unity", "unity_yaml_v1", new(0, 114, 101, false),
                    "m_Reference", 1, 5, 2100000, 2, null)) });
            Send(new A.FactBatchProduced("summary-attempt", "Assets/Summary.unity", batch));
            Send(new A.ProviderFileCompleted("summary-attempt", "Assets/Summary.unity", 1, 1, batch.SerializedByteCount, new(1, 1, 0)));
            Send(new A.CandidateCatalogCompleted(1, 0, 0, 0));
            candidate = aggregator.CompleteAsync().GetAwaiter().GetResult();
        }
        finally { aggregator.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
        var before = JsonSerializer.Serialize(candidate.Database); var bytes = File.ReadAllBytes(dbPath);
        Require(candidate.Database.AssetCount == 1 && candidate.Database.AttemptCount == 1 && candidate.Database.EvidenceCount == 1 &&
            candidate.Database.EdgeCount == 1 && candidate.Database.ProvisionalFactCount == 0, "detail_fixture_counts");
        IndexWorkerProcess.ValidateCandidateDegradationPolicy(candidate.Database.CreateDegradationView(), 25);
        Require(before == JsonSerializer.Serialize(candidate.Database) && before == JsonSerializer.Serialize(A.AggregatorDatabase.Inspect(dbPath)) &&
            bytes.SequenceEqual(File.ReadAllBytes(dbPath)), "projection_changed_detail_digest_or_database");
        var publisher = new A.ImmutableGenerationPublisher(paths.RunRoot, Path.Combine(paths.RunRoot, "summary-publication"));
        var published = publisher.Publish(candidate, "12812812-8128-4128-8128-128128128128");
        Require(published.LogicalContentSha256 == candidate.Database.LogicalContentSha256 &&
            bytes.SequenceEqual(File.ReadAllBytes(published.DatabasePath)), "projection_changed_publication");
        void Send(A.AggregatorMessage message) => aggregator.PublishAsync(message).AsTask().GetAwaiter().GetResult();
    }

    private static void Shape()
    {
        Require(typeof(A.DegradationView).GetProperties().Select(value => value.Name).Order().SequenceEqual(
            new[] { "Assets", "Attempts", "CandidateStatus", "ProvisionalFactCount" }.Order()), "projection_field_scope");
        Require(typeof(A.DegradationView).GetConstructors().Length == 0, "projection_public_constructor");
    }

    private static bool Original(A.StagingDatabaseSnapshot candidate, int timeout)
    {
        var incomplete = candidate.Attempts.Where(value => value.State != "completed").ToArray();
        if (candidate.CandidateStatus == "valid_complete") return incomplete.Length == 0;
        var assets = candidate.Assets.Where(value => value.Completeness != "complete" || value.Freshness == "stale")
            .Select(value => value.SourcePath).ToHashSet(StringComparer.Ordinal);
        return candidate.CandidateStatus == "valid_degraded" && timeout > 0 && incomplete.Length > 0 && candidate.ProvisionalFactCount == 0 &&
            assets.SetEquals(incomplete.Select(value => value.SourcePath)) && incomplete.All(value => value.AttemptClass == "unity_yaml_scene" &&
                value.Provider == "unity_yaml_v1" && value.State == "cancelled" && value.FailureCode == "file_timeout" &&
                !string.IsNullOrWhiteSpace(value.FailureMessage) && value.ElapsedMilliseconds > 0 && value.CommittedFactCount == 0);
    }

    private static bool Allowed(A.StagingDatabaseSnapshot value, int timeout = 25)
    { try { Admit(value, timeout); return true; } catch (IndexWorkerContractException) { return false; } }
    private static void Admit(A.StagingDatabaseSnapshot value, int timeout = 25) => IndexWorkerProcess.ValidateCandidateDegradationPolicy(value.CreateDegradationView(), timeout);
    private static void Reject(A.StagingDatabaseSnapshot value, int timeout = 25) => Throws<IndexWorkerContractException>(() => Admit(value, timeout));
    private static A.StoredAssetState Asset(string completeness = "unknown", string freshness = "candidate") =>
        new(new string('a', 32), "Assets/Summary.unity", new string('b', 64), new string('c', 64), "content_sha256_v1", new string('c', 64), 1,
            null, null, "valid", completeness, freshness, "file_timeout");
    private static A.StoredFileAttempt Attempt(string state = "cancelled") => new(new string('a', 32), "Assets/Summary.unity", "unity_yaml_scene", "unity_yaml_v1", "v1",
        state, 0, 0, 0, 0, "file_timeout", "Recorded timeout", 25, 0, 1);
    private static A.StagingDatabaseSnapshot Snapshot(string status = "valid_degraded", string completeness = "unknown", string freshness = "candidate", string state = "cancelled") =>
        new("external-fact-staging-v5", 5, status, null, 0, 0, 0, 0, 1, 0, 1, state == "completed" ? 1 : 0,
            state == "failed" ? 1 : 0, state == "cancelled" ? 1 : 0, 0, 0, 0, new string('d', 64), 1, 0, 0,
            new[] { Asset(completeness, freshness) }, new[] { Attempt(state) }, Array.Empty<A.StoredEvidence>(), Array.Empty<A.StoredEdge>(), new[] { "ok" });
    private static T Throws<T>(Action action) where T : Exception
    { try { action(); } catch (T exception) { return exception; } throw new InvalidOperationException("expected_" + typeof(T).Name); }
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}
#endif
