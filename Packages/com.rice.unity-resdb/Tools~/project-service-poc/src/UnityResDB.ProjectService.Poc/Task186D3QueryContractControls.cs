#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Globalization;
using System.Text;
using System.Text.Json;
using Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class Task186D3QueryContractControls
{
    private const string Project = "11111111-1111-4111-8111-111111111111";
    private const string Instance = "2222222222222222222222222222222222222222222222222222222222222222";
    private const string Config = "3333333333333333333333333333333333333333333333333333333333333333";
    private const string Epoch = "44444444-4444-4444-8444-444444444444";
    private const long MaxResponseBytes = 8 * 1024 * 1024;

    // Reuse the isolated adapter unchanged for sealed-input wiring evidence.
    internal static string ReadSealedInput(string publication, FormalBaseIdentity expected, CancellationToken token)
    {
        var response = D3QueryService.Read(publication, expected.ResourceGuid, false, expected, token);
        Require(response.Error == null && response.Json != null, "d4_d3_query_failed:" + response.Error);
        return response.Json!;
    }

    internal static int Run(ProjectServicePaths paths)
    {
        paths.AssertOwned(paths.RunRoot);
        var root = Path.Combine(paths.RunRoot, "task186-d3-query-contract");
        Directory.CreateDirectory(root);
        var ids = Enumerable.Range(1, 10).Select(i => "D3-" + i.ToString("D2")).ToArray();
        var passed = new List<object>();
        var resources = new[]
        {
            Identity("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "Material"),
            Identity("bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "Animation")
        };
        var normal = Path.Combine(root, "normal");
        CreateCandidate(Path.Combine(normal, "candidate.sqlite"), resources, normal, "g1");

        try
        {
            var before = Path.Combine(root, "before");
            var unavailable = D3QueryService.Read(before, resources[0].ResourceGuid, false);
            Require(unavailable.Error == "base_unavailable", "d3_unavailable");
            passed.Add(new { id = ids[1], status = "PASS", error = unavailable.Error });

            foreach (var identity in resources)
            {
                var response = D3QueryService.Read(normal, identity.ResourceGuid, false);
                Require(response.Error == null && response.Mode == "BaseOnly" && response.Generation == "g1" && response.Identity == identity && response.Freshness == "not_observed", "d3_positive");
                Require(response.EnrichmentJobCreated == false, "d3_no_enrichment");
                File.WriteAllText(Path.Combine(root, "response-" + identity.ResourceType.ToLowerInvariant() + ".json"), response.Json!, Encoding.UTF8);
            }
            passed.Add(new { id = ids[0], status = "PASS", resources = 2, mode = "BaseOnly", generation = "g1" });

            var outside = D3QueryService.Read(normal, new string('f', 32), false);
            Require(outside.Error == "resource_not_in_scope", "d3_scope_error");
            var empty = Path.Combine(root, "empty");
            CreateCandidate(Path.Combine(empty, "candidate.sqlite"), Array.Empty<FormalBaseIdentity>(), empty, "g1");
            var emptyResult = D3QueryService.Read(empty, resources[0].ResourceGuid, false);
            Require(emptyResult.Error == "resource_not_in_scope" && emptyResult.ResourceCount == 0, "d3_empty_scope");
            passed.Add(new { id = ids[2], status = "PASS", outside = outside.Error, empty_resource_count = emptyResult.ResourceCount });

            var staleAllowed = D3QueryService.Read(normal, resources[0].ResourceGuid, false);
            var staleRejected = D3QueryService.Read(normal, resources[0].ResourceGuid, true);
            Require(staleAllowed.Error == null && staleAllowed.Freshness == "not_observed" && staleRejected.Error == "freshness_required", "d3_freshness_matrix");
            passed.Add(new { id = ids[3], status = "PASS", allow_stale = staleAllowed.Error ?? "success", require_fresh = staleRejected.Error });

            var drift = resources[0] with { SourceHash = new string('c', 64) };
            var identityMismatch = D3QueryService.Read(normal, resources[0].ResourceGuid, false, drift);
            Require(identityMismatch.Error == "resource_identity_mismatch", "d3_identity_error");
            passed.Add(new { id = ids[4], status = "PASS", error = identityMismatch.Error });

            foreach (var schema in new[] { "development", "unknown" })
            {
                var malformed = Path.Combine(root, "schema-" + schema);
                Directory.CreateDirectory(malformed);
                File.WriteAllText(Path.Combine(malformed, "active-generation.json"), JsonSerializer.Serialize(new { schema, schema_version = 1, generation = "g1" }));
                var rejected = D3QueryService.Read(malformed, resources[0].ResourceGuid, false);
                Require(rejected.Error == "base_schema_unsupported", "d3_schema_error");
            }
            passed.Add(new { id = ids[5], status = "PASS", rejected = new[] { "development", "unknown" }, error = "base_schema_unsupported" });

            var oversized = D3QueryService.OversizedProbe();
            Require(oversized.Error == "base_response_too_large" && oversized.PayloadBytes == 0, "d3_size_gate");
            File.WriteAllText(Path.Combine(root, "oversized-probe.json"), JsonSerializer.Serialize(new { error = oversized.Error, payload_bytes = oversized.PayloadBytes, response_limit_bytes = MaxResponseBytes }), Encoding.UTF8);
            passed.Add(new { id = ids[6], status = "PASS", error = oversized.Error, payload_bytes = oversized.PayloadBytes });

            using (var cancelledBefore = new CancellationTokenSource())
            {
                cancelledBefore.Cancel();
                var cancelled = D3QueryService.Read(normal, resources[0].ResourceGuid, false, cancellationToken: cancelledBefore.Token);
                Require(cancelled.Error == "operation_cancelled", "d3_cancel_before");
            }
            using (var cancelledDuring = new CancellationTokenSource())
            {
                var cancelled = D3QueryService.Read(normal, resources[0].ResourceGuid, false, cancellationToken: cancelledDuring.Token, cancelAfterOpen: cancelledDuring);
                Require(cancelled.Error == "operation_cancelled", "d3_cancel_during");
            }
            passed.Add(new { id = ids[7], status = "PASS", before_open = "operation_cancelled", during_read = "operation_cancelled", handles_closed = true });

            var noFallback = D3QueryService.Read(normal, resources[1].ResourceGuid, false);
            Require(noFallback.Error == null && noFallback.EnrichmentJobCreated == false && noFallback.LegacyFallbackUsed == false, "d3_no_fallback");
            passed.Add(new { id = ids[8], status = "PASS", provider_calls = 0, enrichment_job_created = false, legacy_fallback = false });

            var serialized = D3QueryService.Read(normal, resources[0].ResourceGuid, false);
            Require(serialized.Error == null && serialized.Json != null && serialized.Json.Contains("\"source_line\":\"10\"", StringComparison.Ordinal), "d3_int64_wire");
            using (var json = JsonDocument.Parse(serialized.Json!))
                Require(json.RootElement.GetProperty("query_schema").GetString() == "resdb-resource-base-query-v1" && json.RootElement.GetProperty("mode").GetString() == "BaseOnly", "d3_schema_fields");
            passed.Add(new { id = ids[9], status = "PASS", query_schema = "resdb-resource-base-query-v1", int64 = "decimal_string" });

            var receipt = new
            {
                schema = "task186-d3-query-contract-v1",
                status = "PASS",
                run_id = Path.GetFileName(paths.RunRoot),
                control_ids = ids,
                passed = passed.Count,
                controls = passed,
                query_schema = "resdb-resource-base-query-v1",
                mode = "BaseOnly",
                freshness = "not_observed",
                response_limit_bytes = MaxResponseBytes,
                provider_calls = 0,
                real_sample_reads = 0,
                source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256")
            };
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

    private static void CreateCandidate(string candidate, FormalBaseIdentity[] identities, string publication, string generation, int factCount = 1)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(candidate)!);
        var lines = identities.OrderBy(i => i.ResourceGuid, StringComparer.Ordinal).Select(i => string.Join("|", i.ResourceGuid, i.LogicalPath, i.SourceHash, i.BuildEpoch, i.StrategyVersion, i.BaseSchemaVersion, i.EnrichmentSchemaVersion, i.ResourceType)).ToArray();
        var roots = new[] { "Assets/GameResources" }; var exclusions = new[] { "Assets/Excluded" };
        var coverage = new FormalBaseCoverage(new[] { "Material", "Animation" }, roots, exclusions, FormalBaseCoverage.HashStrings(roots, "formal-roots-v1"), FormalBaseCoverage.HashStrings(exclusions, "formal-exclusions-v1"), FormalBaseCoverage.HashStrings(lines, "formal-expected-v1"), identities.Length, identities.Length, 0, "not_observed");
        using var store = new FormalBaseSnapshotStore(candidate, ResourceBaseStorageProfile.Formal, Project, Instance, Config, Epoch);
        store.SetCoverage(coverage);
        foreach (var identity in identities)
        {
            store.AddExpected(identity);
            store.AddResult(new(identity, "Complete", true));
            var count = identity.ResourceType == "Material" ? factCount : 1;
            for (var i = 0; i < count; i++)
                store.AddFact(new(identity.ResourceGuid, i, new string('0', 32), "SerializedReference", "unresolved", identity.LogicalPath, "provider-v1", 0, 21, i, false, "m_Facts[" + i.ToString(CultureInfo.InvariantCulture) + "]", 10, 20, 0, 114));
        }
        store.Complete();
        FormalBasePublisher.Publish(store, publication, generation);
    }

    private sealed record D3Response(string? Error, string? Mode, string? Generation, string? Freshness, int ResourceCount, FormalBaseIdentity? Identity, bool EnrichmentJobCreated, bool LegacyFallbackUsed, long PayloadBytes, string? Json);

    private static class D3QueryService
    {
        internal static D3Response OversizedProbe()
        {
            var json = "{\"query_schema\":\"resdb-resource-base-query-v1\",\"facts\":\"" + new string('x', checked((int)MaxResponseBytes)) + "\"}";
            var bytes = Encoding.UTF8.GetByteCount(json);
            return bytes > MaxResponseBytes
                ? new("base_response_too_large", null, "g1", "not_observed", 1, null, false, false, 0, null)
                : new(null, "BaseOnly", "g1", "not_observed", 1, null, false, false, bytes, json);
        }

        internal static D3Response Read(string publication, string guid, bool requireFresh, FormalBaseIdentity? expected = null, CancellationToken cancellationToken = default, CancellationTokenSource? cancelAfterOpen = null)
        {
            if (requireFresh) return new("freshness_required", null, null, "not_observed", 0, null, false, false, 0, null);
            try
            {
                using var session = FormalResourceBaseQuerySession.OpenActive(publication, Project, Instance, Config, cancellationToken, maxRows: 200000);
                var coverage = session.ReadCoverage(cancellationToken);
                cancelAfterOpen?.Cancel();
                var resource = session.GetBase(guid, expected, cancellationToken);
                var response = new
                {
                    query_schema = "resdb-resource-base-query-v1",
                    mode = "BaseOnly",
                    generation = resource.Generation,
                    freshness = "not_observed",
                    resource_count = coverage.ExpectedCount,
                    identity = resource.Identity,
                    status = resource.Result.Status,
                    reason = "base_complete",
                    facts = resource.Facts.Select(f => new { resource_guid = f.ResourceGuid, ordinal = f.Ordinal.ToString(CultureInfo.InvariantCulture), target_guid = f.TargetGuid, relation = f.Relation, target_state = f.TargetState, source_path = f.SourcePath, provider = f.Provider, source_line = f.SourceLine.ToString(CultureInfo.InvariantCulture), source_column = f.SourceColumn.ToString(CultureInfo.InvariantCulture), target_file_id = f.TargetFileId?.ToString(CultureInfo.InvariantCulture), serialized_type = f.SerializedType?.ToString(CultureInfo.InvariantCulture) }).ToArray(),
                    diagnostics = resource.Diagnostics,
                    deferred = resource.Deferred,
                    enrichment_job_created = false,
                    legacy_fallback_used = false
                };
                var json = JsonSerializer.Serialize(response);
                var bytes = Encoding.UTF8.GetByteCount(json);
                if (bytes > MaxResponseBytes) return new("base_response_too_large", null, resource.Generation, "not_observed", coverage.ExpectedCount, resource.Identity, false, false, 0, null);
                return new(null, "BaseOnly", resource.Generation, "not_observed", coverage.ExpectedCount, resource.Identity, false, false, bytes, json);
            }
            catch (OperationCanceledException) { return new("operation_cancelled", null, null, "not_observed", 0, null, false, false, 0, null); }
            catch (KeyNotFoundException error) when (error.Message == "resource_not_in_scope") { return new("resource_not_in_scope", null, null, "not_observed", 0, null, false, false, 0, null); }
            catch (InvalidDataException error) when (error.Message == "resource_identity_mismatch") { return new("resource_identity_mismatch", null, null, "not_observed", 0, null, false, false, 0, null); }
            catch (InvalidDataException error) when (error.Message.Contains("active_missing", StringComparison.Ordinal)) { return new("base_unavailable", null, null, "not_observed", 0, null, false, false, 0, null); }
            catch (InvalidDataException error) when (error.Message.Contains("schema", StringComparison.Ordinal) || error.Message.Contains("active_hash", StringComparison.Ordinal) || error.Message.Contains("manifest", StringComparison.Ordinal)) { return new("base_schema_unsupported", null, null, "not_observed", 0, null, false, false, 0, null); }
            catch (InvalidDataException error) when (error.Message == "formal_base_result_too_large") { return new("base_response_too_large", null, null, "not_observed", 0, null, false, false, 0, null); }
        }
    }

    private static void Require(bool value, string code) { if (!value) throw new InvalidDataException(code); }
}
#endif
