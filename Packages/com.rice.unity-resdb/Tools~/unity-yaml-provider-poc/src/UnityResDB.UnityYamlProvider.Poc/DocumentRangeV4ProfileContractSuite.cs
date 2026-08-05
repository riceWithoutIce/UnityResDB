using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4ProfileContractRunner
{
    private const string SuiteRevision =
        "unity-yaml-automatic-document-range-parallelism-v4-profile-slice-2";
    private const string ReportSchema =
        "unity-yaml-document-range-v4-profile-contract-report-v2";
    private const string SchemaFileName =
        "unity-yaml-document-range-profile-v4.schema.json";

    private readonly List<DocumentRangeV4ProfileUpdateReceipt> updates = new();

    public int Run(PocOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var started = DateTimeOffset.UtcNow;
        var fixtures = RunFixtures();
        var decision = fixtures.All(value => value.Passed)
            ? "ready_for_provider_capability_admission"
            : "stop_document_range_v4_profile_contract_failure";
        var report = new DocumentRangeV4ProfileContractReport(
            ReportSchema,
            SuiteRevision,
            DocumentRangeV4ProfileCodec.ContractIdentity,
            DocumentRangeV4ProfileCodec.ProfileSchema,
            options.RunId,
            started,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ?? "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ?? "unknown",
            DocumentRangeV4ProfileCodec.StructuralLaneLimit,
            DocumentRangeV4ProfileCodec.MaximumCandidateBytes,
            DocumentRangeV4ProfileCodec.MaximumProviderProfiles,
            DocumentRangeV4ProfileCodec.MaximumDeadlineMilliseconds,
            NumericDefaultsDefined: false,
            decision,
            fixtures,
            updates.ToArray(),
            "This generated-only suite validates the strict v4 profile candidate shape, " +
            "canonical hash, immutable version semantics, and atomic candidate/active " +
            "promotion. Its scaled numeric values are contract fixtures, not defaults or " +
            "calibration proposals. It does not read source assets, start a Parser, select " +
            "a Provider, create workers, change fallback policy, activate Scene or Prefab, " +
            "run Unity or AssetDatabase, publish a generation, or execute representative " +
            "project evidence. Reports remain below the selected output project's " +
            "Library/ResDB and contain no consumer identity, path, or source content.");
        var reportRoot = options.CreateDocumentRangeV4ProfileReportRunRoot();
        DocumentRangeV4ProfileContractReportWriter.Write(reportRoot, report);

        Console.WriteLine(
            $"Document-range v4 profile fixtures: " +
            $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine(
            $"Report JSON: " +
            $"{Path.Combine(reportRoot, "document-range-v4-profile-report.json")}");
        Console.WriteLine(
            $"Report Markdown: " +
            $"{Path.Combine(reportRoot, "document-range-v4-profile-report.md")}");
        return fixtures.All(value => value.Passed) ? 0 : 1;
    }

    private IReadOnlyList<ContractFixtureResult> RunFixtures()
    {
        return new (string Name, Action Test)[]
        {
            ("schema_matches_runtime_shape_without_defaults", SchemaMatchesRuntimeShape),
            ("valid_candidate_has_canonical_sha256", ValidCandidateHasCanonicalSha256),
            ("json_and_provider_order_do_not_change_identity", OrderDoesNotChangeIdentity),
            ("unknown_and_missing_candidate_fields_fail_closed", ForbiddenFieldsFailClosed),
            ("duplicate_json_and_provider_keys_fail_closed", DuplicateKeysFailClosed),
            ("numeric_and_cross_field_invariants_fail_closed", NumericInvariantsFailClosed),
            ("deadline_ceiling_preserves_old_active_with_zero_parser_activity",
                DeadlineCeilingPreservesActive),
            ("candidate_active_promotion_is_atomic_and_versioned", PromotionIsAtomicAndVersioned),
            ("same_version_drift_preserves_active_profile", SameVersionDriftPreservesActive),
            ("concurrent_identical_candidates_create_one_epoch", ConcurrentCandidatesCreateOneEpoch),
            ("profile_updates_have_zero_parse_or_fallback_activity", NoParseOrFallbackActivity)
        }.Select(value => RunOne(value.Name, value.Test)).ToArray();
    }

    private static ContractFixtureResult RunOne(string name, Action test)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            test();
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                true,
                ToMicroseconds(stopwatch.ElapsedTicks),
                null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch.ElapsedTicks),
                exception.ToString());
        }
    }

    private static void SchemaMatchesRuntimeShape()
    {
        Require(DocumentRangeV4ProfileCodec.StructuralLaneLimit == 32,
            "The v4 structural lane limit changed.");
        var path = Path.Combine(AppContext.BaseDirectory, "contracts", SchemaFileName);
        Require(File.Exists(path), "The published v4 profile JSON Schema is missing.");
        using var document = JsonDocument.Parse(File.ReadAllBytes(path));
        var root = document.RootElement;
        Require(root.GetProperty("$id").GetString() ==
            "urn:unity-resdb:schema:unity-yaml-document-range-profile:4",
            "The v4 profile JSON Schema identity changed.");
        Require(root.GetProperty("additionalProperties").ValueKind == JsonValueKind.False,
            "The v4 profile root must reject unknown properties.");

        var expected = RequiredCandidateProperties();
        var required = root.GetProperty("required").EnumerateArray()
            .Select(value => value.GetString() ?? string.Empty)
            .ToHashSet(StringComparer.Ordinal);
        var properties = root.GetProperty("properties").EnumerateObject()
            .Select(value => value.Name)
            .ToHashSet(StringComparer.Ordinal);
        Require(required.SetEquals(expected) && properties.SetEquals(expected),
            "The JSON Schema and runtime candidate property sets differ.");
        Require(!ContainsPropertyName(root, "default"),
            "The v4 profile schema must not define numeric defaults.");
        foreach (var forbidden in new[]
        {
            "worker_count",
            "parser_count",
            "maximum_parallel_lanes",
            "target_range_percent",
            "configuration_hash",
            "profile_epoch"
        })
        {
            Require(!properties.Contains(forbidden),
                $"The candidate schema exposed forbidden field {forbidden}.");
        }
        Require(root.GetProperty("properties")
                .GetProperty("provider_profiles")
                .GetProperty("maxItems")
                .GetInt32() == DocumentRangeV4ProfileCodec.MaximumProviderProfiles,
            "The Provider profile structural limit differs from runtime validation.");
        Require(root.GetProperty("properties")
                .GetProperty("deadline_milliseconds")
                .GetProperty("maximum")
                .GetInt64() == DocumentRangeV4ProfileCodec.MaximumDeadlineMilliseconds,
            "The JSON Schema deadline maximum differs from the engine constant.");
    }

    private static void ValidCandidateHasCanonicalSha256()
    {
        var json = CandidateJson();
        var validated = DocumentRangeV4ProfileCodec.ReadCandidate(json);
        var expectedHash = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(validated.CanonicalJson))).ToLowerInvariant();
        Require(validated.ConfigurationHash == expectedHash &&
            validated.ConfigurationHash.Length == 64 &&
            validated.ConfigurationHash.All(character =>
                character is (>= '0' and <= '9') or (>= 'a' and <= 'f')),
            "The v4 configuration hash is not canonical lowercase SHA-256.");
        Require(!validated.Profile.Enabled &&
            validated.Profile.ProviderProfiles.All(value => !value.Enabled),
            "The schema fixture unexpectedly enabled a Provider.");
        Require(!validated.CanonicalJson.Contains("configuration_hash", StringComparison.Ordinal) &&
            !validated.CanonicalJson.Contains("profile_epoch", StringComparison.Ordinal),
            "Derived active metadata leaked into candidate JSON.");
    }

    private static void OrderDoesNotChangeIdentity()
    {
        var canonical = CandidateJson();
        var root = JsonNode.Parse(canonical)?.AsObject()
            ?? throw new InvalidOperationException("Candidate JSON did not parse as an object.");
        var reordered = new JsonObject();
        foreach (var property in root.Reverse())
        {
            reordered.Add(property.Key, property.Value?.DeepClone());
        }
        var providers = reordered["provider_profiles"]?.AsArray()
            ?? throw new InvalidOperationException("Provider profiles are missing.");
        var reversedProviders = new JsonArray();
        foreach (var provider in providers.Reverse())
        {
            reversedProviders.Add(provider?.DeepClone());
        }
        reordered["provider_profiles"] = reversedProviders;

        var first = DocumentRangeV4ProfileCodec.ReadCandidate(canonical);
        var second = DocumentRangeV4ProfileCodec.ReadCandidate(reordered.ToJsonString());
        Require(first.ConfigurationHash == second.ConfigurationHash &&
            first.CanonicalJson == second.CanonicalJson,
            "JSON or Provider entry order changed the canonical profile identity.");
        Require(second.Profile.ProviderProfiles.Select(value => value.ProviderKind)
            .SequenceEqual(new[] { "unity_yaml_prefab", "unity_yaml_scene" }),
            "Canonical Provider profiles are not ordinally sorted.");
    }

    private static void ForbiddenFieldsFailClosed()
    {
        foreach (var field in new[]
        {
            "worker_count",
            "parser_count",
            "maximum_parallel_lanes",
            "target_range_percent",
            "configuration_hash",
            "profile_epoch",
            "Target_range_bytes"
        })
        {
            RequireRejected(Mutate(CandidateJson(), root => root[field] = 1));
        }

        RequireRejected(Mutate(CandidateJson(), root =>
        {
            var provider = root["provider_profiles"]?.AsArray()[0]?.AsObject()
                ?? throw new InvalidOperationException("Provider fixture is missing.");
            provider["worker_count"] = 1;
        }));
        RequireRejected(Mutate(CandidateJson(), root => root.Remove("enabled")));
        RequireRejected(Mutate(CandidateJson(), root => root.Remove("contract_id")));
        RequireRejected(Mutate(CandidateJson(), root =>
        {
            var provider = root["provider_profiles"]?.AsArray()[0]?.AsObject()
                ?? throw new InvalidOperationException("Provider fixture is missing.");
            provider.Remove("enabled");
        }));
        RequireRejected(CandidateJson() + " // comment");
        RequireRejected(CandidateJson().Insert(CandidateJson().Length - 1, ","));
    }

    private static void DuplicateKeysFailClosed()
    {
        var canonical = CandidateJson();
        var duplicateRoot = canonical.Insert(
            1,
            "\"profile_schema\":\"unity-yaml-document-range-profile/v4\",");
        RequireRejected(duplicateRoot);

        RequireRejected(Mutate(canonical, root =>
        {
            var providers = root["provider_profiles"]?.AsArray()
                ?? throw new InvalidOperationException("Provider fixture is missing.");
            providers.Add(providers[0]?.DeepClone());
        }));
    }

    private static void NumericInvariantsFailClosed()
    {
        RequireRejected(Mutate(CandidateJson(), root => root["profile_version"] = 0));
        RequireRejected(Mutate(CandidateJson(), root => root["target_range_bytes"] = 0));
        RequireRejected(Mutate(CandidateJson(), root =>
            root["deadline_milliseconds"] = long.MaxValue));
        RequireRejected(Mutate(CandidateJson(), root =>
            root["deadline_milliseconds"] =
                DocumentRangeV4ProfileCodec.MaximumDeadlineMilliseconds + 1));
        RequireRejected(Mutate(CandidateJson(), root =>
            root["boundary_search_before_bytes"] = root["target_range_bytes"]?.DeepClone()));
        RequireRejected(Mutate(CandidateJson(), root => root["small_tail_bytes"] = 32768));
        RequireRejected(Mutate(CandidateJson(), root =>
            root["maximum_merged_range_bytes"] = 8192));
        RequireRejected(Mutate(CandidateJson(), root =>
            root["maximum_merged_range_bytes"] = 32769));
        RequireRejected(Mutate(CandidateJson(), root =>
            root["per_lane_memory_reservation_bytes"] = 1024));
        RequireRejected(Mutate(CandidateJson(), root =>
            root["maximum_session_spill_bytes"] = 1024));
        RequireRejected(Mutate(CandidateJson(), root =>
            root["maximum_process_working_set_bytes"] = 4096));
        RequireRejected(Mutate(CandidateJson(), root =>
        {
            root["coordinator_memory_reservation_bytes"] = long.MaxValue;
            root["integrity_memory_reservation_bytes"] = 1;
            root["reduction_memory_reservation_bytes"] = 1;
        }));
        RequireRejected(Mutate(CandidateJson(), root =>
        {
            var provider = root["provider_profiles"]?.AsArray()[0]?.AsObject()
                ?? throw new InvalidOperationException("Provider fixture is missing.");
            provider["parallel_activation_threshold_bytes"] = 0;
        }));
        RequireRejected(Mutate(CandidateJson(), root => root["provider_profiles"] = null));
        RequireRejected(Mutate(CandidateJson(), root => root["profile_id"] = "Invalid Profile"));
        RequireRejected(Mutate(CandidateJson(), root => root["target_range_bytes"] = 1.5));

        RequireRejected(Mutate(CandidateJson(), root =>
        {
            var providers = new JsonArray();
            for (var index = 0;
                 index < DocumentRangeV4ProfileCodec.MaximumProviderProfiles + 1;
                 index++)
            {
                providers.Add(new JsonObject
                {
                    ["provider_kind"] = $"generated_provider_{index}",
                    ["enabled"] = false,
                    ["parallel_activation_threshold_bytes"] = 1024 + index
                });
            }
            root["provider_profiles"] = providers;
        }));
    }

    private void DeadlineCeilingPreservesActive()
    {
        var minimum = DocumentRangeV4ProfileCodec.ReadCandidate(Mutate(
            CandidateJson(),
            root => root["deadline_milliseconds"] = 30_000));
        var maximum = DocumentRangeV4ProfileCodec.ReadCandidate(Mutate(
            CandidateJson(profileVersion: 2),
            root => root["deadline_milliseconds"] =
                DocumentRangeV4ProfileCodec.MaximumDeadlineMilliseconds));
        Require(minimum.Profile.DeadlineMilliseconds == 30_000 &&
            maximum.Profile.DeadlineMilliseconds == 600_000,
            "A reviewed deadline at the minimum or engine maximum was rejected.");

        var store = new DocumentRangeV4ProfileStore();
        var active = store.TryPromote(CandidateJson());
        var rejected = store.TryPromote(Mutate(
            CandidateJson(profileVersion: 2),
            root => root["deadline_milliseconds"] =
                DocumentRangeV4ProfileCodec.MaximumDeadlineMilliseconds + 1));
        updates.AddRange(new[] { active, rejected });
        Require(active.Accepted && active.Changed &&
            !rejected.Accepted && !rejected.Changed &&
            rejected.ErrorCode == DocumentRangeV4ProfileException.InvalidProfileCode &&
            rejected.ActiveEpochBefore == rejected.ActiveEpochAfter &&
            rejected.ActiveConfigurationHashBefore ==
                rejected.ActiveConfigurationHashAfter &&
            store.Active?.ConfigurationHash == active.ActiveConfigurationHashAfter,
            "An above-ceiling deadline replaced or disturbed the old active profile.");
        Require(rejected.ParserStartCount == 0 &&
            rejected.SourceAttemptCount == 0 &&
            rejected.FallbackCount == 0,
            "An invalid deadline started Parser, source, or fallback work.");
    }

    private void PromotionIsAtomicAndVersioned()
    {
        var store = new DocumentRangeV4ProfileStore();
        var first = store.TryPromote(CandidateJson());
        var unchanged = store.TryPromote(ReverseCandidateJson());
        var second = store.TryPromote(CandidateJson(profileVersion: 2));
        updates.AddRange(new[] { first, unchanged, second });

        Require(first is { Accepted: true, Changed: true, Decision: "promoted" } &&
            first.ActiveEpochBefore == 0 && first.ActiveEpochAfter == 1,
            "The initial candidate did not atomically create epoch 1.");
        Require(unchanged is { Accepted: true, Changed: false, Decision: "unchanged" } &&
            unchanged.ActiveEpochBefore == 1 && unchanged.ActiveEpochAfter == 1,
            "A semantic no-op unexpectedly changed the active epoch.");
        Require(second is { Accepted: true, Changed: true, Decision: "promoted" } &&
            second.ActiveEpochBefore == 1 && second.ActiveEpochAfter == 2,
            "The versioned candidate did not atomically create epoch 2.");
        Require(store.Active?.Profile.ProfileVersion == 2 &&
            store.Active.ProfileEpoch == 2 &&
            store.Active.ConfigurationHash == second.ActiveConfigurationHashAfter,
            "The active profile does not match the accepted versioned candidate.");
    }

    private void SameVersionDriftPreservesActive()
    {
        var store = new DocumentRangeV4ProfileStore();
        var first = store.TryPromote(CandidateJson());
        var drifted = Mutate(CandidateJson(), root => root["deadline_milliseconds"] = 31000);
        var rejected = store.TryPromote(drifted);
        var invalid = store.TryPromote(Mutate(
            CandidateJson(profileVersion: 2),
            root => root["worker_count"] = 4));
        updates.AddRange(new[] { first, rejected, invalid });

        Require(!rejected.Accepted && !rejected.Changed &&
            rejected.ErrorCode == DocumentRangeV4ProfileException.InvalidProfileCode &&
            rejected.ActiveEpochBefore == 1 && rejected.ActiveEpochAfter == 1 &&
            rejected.ActiveConfigurationHashBefore ==
                rejected.ActiveConfigurationHashAfter,
            "Same-version profile drift did not fail closed.");
        Require(!invalid.Accepted && !invalid.Changed &&
            invalid.ErrorCode == DocumentRangeV4ProfileException.InvalidProfileCode &&
            invalid.CandidateConfigurationHash == null &&
            store.Active?.ConfigurationHash == first.ActiveConfigurationHashAfter,
            "An invalid candidate changed the active profile.");
    }

    private void ConcurrentCandidatesCreateOneEpoch()
    {
        var store = new DocumentRangeV4ProfileStore();
        var receipts = new ConcurrentBag<DocumentRangeV4ProfileUpdateReceipt>();
        var candidate = CandidateJson();
        Parallel.For(0, 16, _ => receipts.Add(store.TryPromote(candidate)));
        updates.AddRange(receipts.OrderBy(value => value.Decision, StringComparer.Ordinal));

        Require(receipts.Count(value => value.Changed) == 1 &&
            receipts.Count(value => value.Decision == "unchanged") == 15 &&
            receipts.All(value => value.Accepted && value.ActiveEpochAfter == 1) &&
            store.Active?.ProfileEpoch == 1,
            "Concurrent identical candidates did not converge on one active epoch.");
    }

    private void NoParseOrFallbackActivity()
    {
        Require(updates.Count > 0 && updates.All(value =>
            value.ParserStartCount == 0 &&
            value.SourceAttemptCount == 0 &&
            value.FallbackCount == 0),
            "A profile-only update reported Parser, source, or fallback activity.");
    }

    private static DocumentRangeV4ProfileCandidate Candidate(int profileVersion = 1)
    {
        return new DocumentRangeV4ProfileCandidate(
            DocumentRangeV4ProfileCodec.ProfileSchema,
            DocumentRangeV4ProfileCodec.ContractIdentity,
            "generated-profile-schema-fixture",
            profileVersion,
            Enabled: false,
            TargetRangeBytes: 16 * 1024,
            BoundarySearchBeforeBytes: 4 * 1024,
            BoundarySearchAfterBytes: 4 * 1024,
            SmallTailBytes: 8 * 1024,
            MaximumMergedRangeBytes: 24 * 1024,
            DeadlineMilliseconds: 30_000,
            MaximumProcessWorkingSetBytes: 64L * 1024 * 1024,
            MaximumSessionSpillBytes: 16L * 1024 * 1024,
            WorkerBatchTargetBytes: 4 * 1024,
            WorkerBatchItemLimit: 64,
            PerLaneMemoryReservationBytes: 4L * 1024 * 1024,
            CoordinatorMemoryReservationBytes: 2L * 1024 * 1024,
            IntegrityMemoryReservationBytes: 2L * 1024 * 1024,
            ReductionMemoryReservationBytes: 2L * 1024 * 1024,
            new[]
            {
                new DocumentRangeV4ProviderProfile(
                    "unity_yaml_scene",
                    Enabled: false,
                    ParallelActivationThresholdBytes: 32 * 1024),
                new DocumentRangeV4ProviderProfile(
                    "unity_yaml_prefab",
                    Enabled: false,
                    ParallelActivationThresholdBytes: 64 * 1024)
            });
    }

    private static string CandidateJson(int profileVersion = 1)
    {
        return DocumentRangeV4ProfileCodec.SerializeCandidate(Candidate(profileVersion));
    }

    private static string ReverseCandidateJson()
    {
        var root = JsonNode.Parse(CandidateJson())?.AsObject()
            ?? throw new InvalidOperationException("Candidate JSON did not parse as an object.");
        var reversed = new JsonObject();
        foreach (var property in root.Reverse())
        {
            reversed.Add(property.Key, property.Value?.DeepClone());
        }
        return reversed.ToJsonString();
    }

    private static string Mutate(string json, Action<JsonObject> mutation)
    {
        var root = JsonNode.Parse(json)?.AsObject()
            ?? throw new InvalidOperationException("Candidate JSON did not parse as an object.");
        mutation(root);
        return root.ToJsonString();
    }

    private static void RequireRejected(string json)
    {
        try
        {
            _ = DocumentRangeV4ProfileCodec.ReadCandidate(json);
        }
        catch (DocumentRangeV4ProfileException exception)
            when (exception.Code == DocumentRangeV4ProfileException.InvalidProfileCode)
        {
            return;
        }
        throw new InvalidOperationException("An invalid v4 profile candidate was accepted.");
    }

    private static HashSet<string> RequiredCandidateProperties()
    {
        return new HashSet<string>(StringComparer.Ordinal)
        {
            "profile_schema",
            "contract_id",
            "profile_id",
            "profile_version",
            "enabled",
            "target_range_bytes",
            "boundary_search_before_bytes",
            "boundary_search_after_bytes",
            "small_tail_bytes",
            "maximum_merged_range_bytes",
            "deadline_milliseconds",
            "maximum_process_working_set_bytes",
            "maximum_session_spill_bytes",
            "worker_batch_target_bytes",
            "worker_batch_item_limit",
            "per_lane_memory_reservation_bytes",
            "coordinator_memory_reservation_bytes",
            "integrity_memory_reservation_bytes",
            "reduction_memory_reservation_bytes",
            "provider_profiles"
        };
    }

    private static bool ContainsPropertyName(JsonElement element, string name)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.Ordinal) ||
                    ContainsPropertyName(property.Value, name))
                {
                    return true;
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                if (ContainsPropertyName(item, name))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static long ToMicroseconds(long elapsedTicks)
    {
        return checked(elapsedTicks * 1_000_000L / Stopwatch.Frequency);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
