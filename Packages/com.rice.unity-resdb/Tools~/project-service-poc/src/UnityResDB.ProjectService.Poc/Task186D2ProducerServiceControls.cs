#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Text.Json;
using Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class Task186D2ProducerServiceControls
{
    private const string Project = "11111111-1111-4111-8111-111111111111";
    private const string Instance = "2222222222222222222222222222222222222222222222222222222222222222";
    private const string Config = "3333333333333333333333333333333333333333333333333333333333333333";
    private const string Epoch = "44444444-4444-4444-8444-444444444444";

    internal static int Run(ProjectServicePaths paths)
    {
        paths.AssertOwned(paths.RunRoot);
        var root = Path.Combine(paths.RunRoot, "task186-d2-producer-service");
        Directory.CreateDirectory(root);
        var ids = Enumerable.Range(1, 10).Select(i => "D2-" + i.ToString("D2")).ToArray();
        var passed = new List<object>();
        var resources = new[] { Identity("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "Material"), Identity("bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "Animation") };
        var firstRoot = Path.Combine(root, "g1");
        var firstPublication = Path.Combine(firstRoot, "publication");
        try
        {
            var candidate = Path.Combine(firstRoot, "candidate.sqlite");
            CreateCandidate(candidate, resources, publication: null);
            Expect(() => FormalResourceBaseQuerySession.OpenActive(firstPublication, Project, Instance, Config), "formal_base_active_missing");
            passed.Add(new { id = ids[1], status = "PASS", unpublished_invisible = true });

            CreateCandidate(Path.Combine(firstRoot, "published.sqlite"), resources, publication: firstPublication);
            using (var session = FormalResourceBaseQuerySession.OpenActive(firstPublication, Project, Instance, Config))
            {
                foreach (var identity in resources)
                {
                    var payload = session.GetBase(identity.ResourceGuid, identity);
                    Require(payload.Generation == "g1" && payload.Identity == identity && payload.Result.Status == "Complete", "d2_roundtrip");
                }
            }
            passed.Add(new { id = ids[0], status = "PASS", resources = 2, generation = "g1", reopened = true });

            var emptyRoot = Path.Combine(root, "empty");
            var emptyPublication = Path.Combine(emptyRoot, "publication");
            var emptyCandidate = Path.Combine(emptyRoot, "candidate.sqlite");
            CreateCandidate(emptyCandidate, Array.Empty<FormalBaseIdentity>(), publication: emptyPublication);
            using (var empty = FormalResourceBaseQuerySession.OpenActive(emptyPublication, Project, Instance, Config))
            {
                var coverage = empty.ReadCoverage();
                Require(coverage.ExpectedCount == 0 && coverage.CompleteCount == 0, "d2_empty_coverage");
                Expect(() => empty.GetBase(new string('f', 32)), "resource_not_in_scope");
            }
            passed.Add(new { id = ids[2], status = "PASS", expected = 0, complete = 0, missing = "resource_not_in_scope" });

            var failed = Path.Combine(root, "failed.sqlite");
            Expect(() => CreateCandidate(failed, resources, failedResult: true), "formal_base_result_not_valid_complete");
            using (var preserved = FormalResourceBaseQuerySession.OpenActive(firstPublication, Project, Instance, Config))
                Require(preserved.Generation == "g1" && preserved.GetBase(resources[0].ResourceGuid, resources[0]).Generation == "g1", "d2_failed_candidate_preserved_active");
            passed.Add(new { id = ids[3], status = "PASS", failed_candidate_rejected = true, old_active_unchanged = true });

            using (var identitySession = FormalResourceBaseQuerySession.OpenActive(firstPublication, Project, Instance, Config))
                Expect(() => identitySession.GetBase(resources[0].ResourceGuid, resources[0] with { SourceHash = new string('c', 64) }), "resource_identity_mismatch");
            passed.Add(new { id = ids[4], status = "PASS", identity_fields = 7, exact_rejection = "resource_identity_mismatch" });

            var secondRoot = Path.Combine(root, "g2");
            var secondCandidate = Path.Combine(secondRoot, "candidate.sqlite");
            var secondPublication = Path.Combine(secondRoot, "publication");
            CreateCandidate(secondCandidate, resources.Select(r => r with { BuildEpoch = "55555555-5555-4555-8555-555555555555" }).ToArray(), publication: secondPublication, generation: "g2");
            using (var held = FormalResourceBaseQuerySession.OpenActive(firstPublication, Project, Instance, Config))
            using (var current = FormalResourceBaseQuerySession.OpenActive(secondPublication, Project, Instance, Config))
            {
                Require(held.Generation == "g1" && current.Generation == "g2", "d2_generation_binding");
                Require(held.GetBase(resources[0].ResourceGuid).Generation == "g1" && current.GetBase(resources[0].ResourceGuid).Generation == "g2", "d2_generation_mix");
            }
            passed.Add(new { id = ids[5], status = "PASS", held_generation = "g1", current_generation = "g2" });

            Expect(() => CreateCandidate(Path.Combine(firstRoot, "collision.sqlite"), resources, publication: firstPublication), "formal_base_generation_collision");
            using (var preserved = FormalResourceBaseQuerySession.OpenActive(firstPublication, Project, Instance, Config))
                Require(preserved.Generation == "g1", "d2_publisher_failure_old_active");
            passed.Add(new { id = ids[6], status = "PASS", injected_failure = "generation_collision", preserved_generation = "g1" });

            using (var reopened = FormalResourceBaseQuerySession.OpenActive(firstPublication, Project, Instance, Config))
                Require(reopened.GetBase(resources[1].ResourceGuid, resources[1]).Identity == resources[1], "d2_reopen_identity");
            Expect(() => FormalResourceBaseQuerySession.OpenActive(firstPublication, "99999999-9999-4999-8999-999999999999", Instance, Config), "formal_base_schema_or_identity_invalid");
            passed.Add(new { id = ids[7], status = "PASS", reopen = true, project_binding_rejected = true });

            var formalDb = Path.Combine(firstPublication, "generations", "g1", "resdb.sqlite");
            Expect(() => ResourceBaseQuerySession.Open(formalDb, "g1", Project, Instance, Config), "resource_base_schema_version_unsupported");
            passed.Add(new { id = ids[8], status = "PASS", legacy_entry_rejected_before_read = true });

            using (var cancelled = new CancellationTokenSource())
            {
                cancelled.Cancel();
                Expect(() => FormalResourceBaseQuerySession.OpenActive(firstPublication, Project, Instance, Config, cancelled.Token), "OperationCanceledException");
            }
            passed.Add(new { id = ids[9], status = "PASS", cancellation_closed = true });

            var receipt = new { status = "PASS", run_id = Path.GetFileName(paths.RunRoot), control_ids = ids, passed = passed.Count, controls = passed, provider_calls = 0, real_sample_reads = 0, source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"), harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256") };
            File.WriteAllText(Path.Combine(root, "receipt.json"), JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }
        catch (Exception error)
        {
            File.WriteAllText(Path.Combine(root, "STOP.json"), JsonSerializer.Serialize(new { status = "STOPPED", passed = passed.Count, error = error.ToString() }, new JsonSerializerOptions { WriteIndented = true }));
            throw;
        }
    }

    private static FormalBaseIdentity Identity(string guid, string type) => new(guid, "Assets/GameResources/" + guid + (type == "Material" ? ".mat" : ".anim"), new string('1', 64), Epoch, "strategy-v1", "base-v1", "enrichment-v1", type);
    private static void CreateCandidate(string path, FormalBaseIdentity[] identities, bool failedResult = false, string? publication = null, string generation = "g1")
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var lines = identities.OrderBy(i => i.ResourceGuid, StringComparer.Ordinal).Select(i => string.Join("|", i.ResourceGuid, i.LogicalPath, i.SourceHash, i.BuildEpoch, i.StrategyVersion, i.BaseSchemaVersion, i.EnrichmentSchemaVersion, i.ResourceType)).ToArray();
        var roots = new[] { "Assets/GameResources" }; var exclusions = new[] { "Assets/Excluded" };
        var coverage = new FormalBaseCoverage(new[] { "Material", "Animation" }, roots, exclusions, FormalBaseCoverage.HashStrings(roots, "formal-roots-v1"), FormalBaseCoverage.HashStrings(exclusions, "formal-exclusions-v1"), FormalBaseCoverage.HashStrings(lines, "formal-expected-v1"), identities.Length, identities.Length, 0, "not_observed");
        var store = new FormalBaseSnapshotStore(path, ResourceBaseStorageProfile.Formal, Project, Instance, Config, Epoch);
        store.SetCoverage(coverage);
        foreach (var identity in identities)
        {
            store.AddExpected(identity);
            store.AddResult(new(identity, failedResult ? "Incomplete" : "Complete", !failedResult));
            store.AddAttemptProof("attempt-" + identity.ResourceGuid, FormalBaseCoverage.HashText("proof-" + identity.ResourceGuid));
        }
        if (!failedResult)
        {
            store.Complete();
            if (publication == null) store.Dispose();
            else FormalBasePublisher.Publish(store, publication, generation);
        }
        else
        {
            try { store.Complete(); }
            finally { store.Dispose(); }
        }
    }
    private static void Expect(Action action, string code)
    {
        try { action(); throw new InvalidDataException("expected_rejection_missing:" + code); }
        catch (Exception error) when (error is InvalidDataException && error.Message == code || error is KeyNotFoundException && error.Message == code || error is IOException && error.Message == code || error is OperationCanceledException && code == "OperationCanceledException") { }
    }
    private static void Require(bool value, string code) { if (!value) throw new InvalidDataException(code); }
}
#endif

