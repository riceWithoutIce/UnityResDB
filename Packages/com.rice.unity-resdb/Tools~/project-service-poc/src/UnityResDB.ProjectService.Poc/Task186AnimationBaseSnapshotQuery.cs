#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Rice.UnityResDB.FactAggregator;
using P = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class Task186AnimationBaseSnapshotQuery
{
    private const string LogicalPath = Task185SealedAnimationComparison.LogicalPath;
    private static readonly P.FactBatchLimits ProviderLimits = Task185SealedAnimationComparison.Limits;
    private static readonly FactBatchLimits AggregatorFactLimits = new(16, 65536);
    private sealed record FileSeal(long Bytes, string Sha256, long LastWriteUtcTicks);
    private sealed record InputExpectation(long AssetBytes, string AssetHash, long MetaBytes, string MetaHash,
        string Guid, string StrategyVersion, string BaseSchemaVersion, string EnrichmentSchemaVersion, string[] OrderedPaths);

    internal static int Run(ProjectServicePaths paths)
    {
        var runId = Path.GetFileName(paths.RunRoot);
        if (Env("RESDB_TASK186_ANIMATION_ADMISSION") != runId) throw new InvalidOperationException("animation_wiring_not_admitted");
        var root = Path.Combine(paths.RunRoot, "task186-animation-base-query"); paths.AssertOwned(root); Directory.CreateDirectory(root);
        using (File.Open(Path.Combine(root, "invocation.marker"), FileMode.CreateNew, FileAccess.Write)) { }
        var asset = FullEnv("RESDB_TASK185_INPUT_ASSET"); var meta = FullEnv("RESDB_TASK185_INPUT_META");
        var expectationPath = FullEnv("RESDB_TASK185_EXPECTED_INPUT");
        var expected = JsonSerializer.Deserialize<InputExpectation>(File.ReadAllText(expectationPath)) ?? throw new InvalidDataException("animation_expected_input_missing");
        if (expected.AssetBytes != 1_133_130 || expected.AssetHash != "fd8f6d71f642103e1c9ec892ab76535f12189e2d8e644c00bf3ceaaa6f0c107a" ||
            expected.MetaBytes != 188 || expected.MetaHash != "8eab7efefa67220e4338c7c438079a5e9d8f7fe4bbc38bc1543e68bee8bb4997" ||
            expected.Guid != "d09636aeb22868a4ca3b91036e03419f" || expected.OrderedPaths.Length != 265 ||
            expected.StrategyVersion != "animation-base-v1" || expected.BaseSchemaVersion != "resdb-base-facts-v1" ||
            expected.EnrichmentSchemaVersion != "resdb-enrichment-facts-v1") throw new InvalidDataException("animation_unique_input_expectation");
        var before = Seal(asset); var metaBefore = Seal(meta);
        if (before.Bytes != expected.AssetBytes || before.Sha256 != expected.AssetHash || metaBefore.Bytes != expected.MetaBytes || metaBefore.Sha256 != expected.MetaHash) throw new InvalidDataException("animation_input_binding_mismatch");
        var guid = Regex.Match(File.ReadAllText(meta), @"(?m)^guid:\s*([0-9a-f]{32})\s*$").Groups[1].Value;
        if (guid != expected.Guid) throw new InvalidDataException("animation_input_guid_mismatch");
        var identity = new P.UnityYamlResourceStrategyIdentity(guid, before.Sha256, Env("RESDB_TASK185_BUILD_EPOCH"), expected.StrategyVersion, expected.BaseSchemaVersion, expected.EnrichmentSchemaVersion); identity.Validate();
        // Freeze the expected resource identity from admission inputs before either call.
        // Do not use ToBaseIdentity or a candidate result to construct this oracle.
        var originalIdentity = new ResourceBaseIdentity(expected.Guid, LogicalPath, expected.AssetHash,
            Env("RESDB_TASK185_BUILD_EPOCH"), expected.StrategyVersion, expected.BaseSchemaVersion, expected.EnrichmentSchemaVersion);
        var runIdentity = new ResourceBaseRunIdentity(Env("RESDB_TASK186_PROJECT_ID"), Env("RESDB_TASK186_INSTANCE_ID"),
            Env("RESDB_TASK186_CONFIG_HASH"), originalIdentity.BuildEpoch).Validate();
        var deferred = new Task185SealedAnimationComparison.DeferredExpectation(identity, expected.OrderedPaths);
        using var control = Task182RunControl.FromEnvironment(runId, root);
        Task182Evidence.WriteNew(root, "wiring-plan.json", new { schema = "task186-animation-base-snapshot-query-plan-v2", run_id = runId, input = new { asset = before, meta = metaBefore, guid, logical_path = LogicalPath }, identity, original_identity = originalIdentity, run_identity = runIdentity, deferred_fields = expected.OrderedPaths, expected_provider_calls = 2, imported = 0, generation = "g1", query_schema = ResourceBaseSchema.QuerySchema, boundaries = new[] { "sealed local input only", "candidate result after default complete", "no Unity", "no target dependency reads", "harness-only Base store", "original identity preserved" } });
        var lookup = P.UnityYamlResourceStrategyRegistry.CreateDefault().Lookup(LogicalPath, 74, "AnimationClip");
        var outcome = Task185SealedAnimationComparison.ExecutePair(token => ExecuteDefault(asset, meta, before, metaBefore, guid, lookup, token), token => ExecuteCandidate(asset, meta, before, metaBefore, identity, token), identity, deferred, control, (name, value) => Task182Evidence.WriteNew(root, name + ".semantic.json", Raw(value)));
        Task182Evidence.WriteNew(root, "semantic-comparison.json", outcome);
        if (outcome.Status != "PASS" || outcome.DefaultCalls != 1 || outcome.CandidateCalls != 1 || outcome.Candidate == null) throw new InvalidDataException("animation_semantic_pair_not_complete");
        foreach (var side in new[] { outcome.Default!, outcome.Candidate })
            if (side.Provider.FactCount != 2 || side.Provider.DiagnosticCount != 268 || side.Provider.OccurrenceCount != 270)
                throw new InvalidDataException("animation_independent_counts_mismatch");
        var candidate = outcome.Candidate;
        var baseIdentity = ToBaseIdentity(candidate.Base.Identity);
        RequireOriginalIdentity(originalIdentity, baseIdentity);
        var expectedResult = new ResourceBaseResult(baseIdentity, "Complete", "complete", true, false, candidate.Base.Facts.Count, candidate.Diagnostics.Count, candidate.Base.DeferredSemantics?.DeferredFields.Count ?? 0, candidate.Base.DeferredSemantics == null ? null : ToBaseIdentity(candidate.Base.DeferredSemantics.Identity), candidate.Messages.OfType<P.FileStarted>().Single().AttemptId, "completed");
        var baseFacts = candidate.Base.Facts.Select((fact, index) => ToBaseFact(fact, index)).ToArray();
        var baseDiagnostics = candidate.Diagnostics.Select((diagnostic, index) => ToBaseDiagnostic(diagnostic, index, baseIdentity.ResourceGuid)).ToArray();
        var baseDeferred = (candidate.Base.DeferredSemantics?.DeferredFields ?? Array.Empty<string>()).Select((field, index) => new ResourceBaseDeferredField(baseIdentity.ResourceGuid, index, field)).ToArray();
        var dbPath = Path.Combine(root, "candidate.sqlite"); var publicationRoot = Path.Combine(root, "publication");
        if (expectedResult.DescriptorIdentity is { } descriptor) RequireOriginalIdentity(originalIdentity, descriptor);
        var snapshot = WireCandidate(dbPath, publicationRoot, runIdentity, baseIdentity, expectedResult, baseFacts, baseDiagnostics, baseDeferred, candidate.Messages, before.Bytes, metaBefore.Sha256, control.Token);
        RequireSnapshotIdentity(snapshot, runIdentity, originalIdentity);
        Task182Evidence.WriteNew(root, "candidate-snapshot.json", snapshot);
        ResourceBaseQueryResult first;
        using (var query = new ResourceBaseSnapshotPublisher(publicationRoot).OpenActive(runIdentity.ProjectId, runIdentity.InstanceId, runIdentity.ConfigHash) ?? throw new InvalidDataException("animation_active_query_missing"))
        {
            first = query.GetBase(originalIdentity.ResourceGuid, originalIdentity); RequireOriginalIdentity(originalIdentity, first.Identity); if (!PayloadMatches(first, expectedResult, baseFacts, baseDiagnostics, baseDeferred)) throw new InvalidDataException("animation_query_payload_mismatch"); Task182Evidence.WriteNew(root, "query-first.json", first);
        }
        using (var reopened = new ResourceBaseSnapshotPublisher(publicationRoot).OpenActive(runIdentity.ProjectId, runIdentity.InstanceId, runIdentity.ConfigHash) ?? throw new InvalidDataException("animation_query_reopen_missing"))
        {
            var actual = reopened.GetBase(originalIdentity.ResourceGuid, originalIdentity); RequireOriginalIdentity(originalIdentity, actual.Identity); if (!PayloadMatches(actual, expectedResult, baseFacts, baseDiagnostics, baseDeferred)) throw new InvalidDataException("animation_query_reopen_payload_mismatch");
            Task182Evidence.WriteNew(root, "query-reopened.json", actual);
            Task182Evidence.WriteNew(root, "identity-comparison.json", new { status = "PASS", expected = originalIdentity, run_identity = runIdentity,
                provider_identity = candidate.Base.Identity, base_identity = baseIdentity, result_identity = expectedResult.Identity, descriptor_identity = expectedResult.DescriptorIdentity,
                snapshot_expected = snapshot.Expected.Single().Identity, snapshot_result = snapshot.Results.Single().Identity,
                first_query = first.Identity, reopened_query = actual.Identity, first_descriptor = first.DescriptorIdentity, reopened_descriptor = actual.DescriptorIdentity });
            Task182Evidence.WriteNew(root, "wiring-comparison.json", new { status = "PASS", reason = "base_snapshot_query_match", source_guid = baseIdentity.ResourceGuid, fact_count = baseFacts.Length, diagnostic_count = baseDiagnostics.Length, deferred_count = baseDeferred.Length, generation = actual.Generation, snapshot_logical_content_sha256 = reopened.SnapshotLogicalContentSha256, database_sha256 = HashFile(dbPath), active_pointer_sha256 = HashFile(Path.Combine(publicationRoot, "active-generation.json")) });
        }
        VerifySeal(asset, before); VerifySeal(meta, metaBefore); control.Token.ThrowIfCancellationRequested();
        Task182Evidence.WriteNew(root, "input-after.json", new { asset = Seal(asset), meta = Seal(meta), guid });
        Task182Evidence.WriteNew(root, "receipt.json", new { run_id = runId, status = "PASS", executed = 2, imported = 0, pending = Array.Empty<string>(), historical_reference_used = false, generation = "g1", query_reopened = true, source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"), harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256") });
        return 0;
    }

    private static Task185SealedAnimationComparison.Execution ExecuteDefault(string asset, string meta, FileSeal before, FileSeal metaBefore, string guid, P.UnityYamlResourceStrategyLookup lookup, CancellationToken token)
    {
        VerifySeal(asset, before); VerifySeal(meta, metaBefore); var messages = new List<P.ProviderFileMessage>(); var diagnostics = new List<P.ReferenceDiagnostic>();
        using var reader = new StreamReader(new FileStream(asset, FileMode.Open, FileAccess.Read, FileShare.Read));
        var provider = new P.UnityYamlReferenceProvider().Execute(reader, "task186-animation-default", LogicalPath, guid, ProviderLimits, messages.Add, diagnostics.Add, token, null);
        var identity = new P.UnityYamlResourceStrategyIdentity(guid, before.Sha256, Env("RESDB_TASK185_BUILD_EPOCH"), "animation-base-v1", "resdb-base-facts-v1", "resdb-enrichment-facts-v1");
        var adapted = P.UnityYamlBaseResultAdapter.Adapt(lookup, identity, identity, provider, messages, ProviderLimits);
        return new(provider, messages, diagnostics, adapted, messages.OfType<P.FactBatchProduced>().SelectMany(x => x.Batch.Facts).ToArray());
    }
    private static Task185SealedAnimationComparison.Execution ExecuteCandidate(string asset, string meta, FileSeal before, FileSeal metaBefore, P.UnityYamlResourceStrategyIdentity identity, CancellationToken token)
    {
        VerifySeal(asset, before); VerifySeal(meta, metaBefore); using var reader = new StreamReader(new FileStream(asset, FileMode.Open, FileAccess.Read, FileShare.Read)); var candidate = P.UnityYamlSemanticCandidate.Execute(reader, LogicalPath, identity, identity, token);
        return new(candidate.ProviderResult, candidate.Messages, candidate.Diagnostics, candidate.BaseResult, candidate.ObservedFacts);
    }
    internal static ResourceBaseSnapshot WireCandidate(string dbPath, string publicationRoot, ResourceBaseRunIdentity runIdentity, ResourceBaseIdentity identity, ResourceBaseResult result, IReadOnlyList<ResourceBaseFact> facts, IReadOnlyList<ResourceBaseDiagnostic> diagnostics, IReadOnlyList<ResourceBaseDeferredField> deferred, IReadOnlyList<P.ProviderFileMessage> candidateMessages, long sourceBytes, string metaHash, CancellationToken token = default)
    {
        ExecuteAsync().GetAwaiter().GetResult(); ResourceBaseSnapshot snapshot; using (var store = ResourceBaseSnapshotStore.OpenReadOnly(dbPath)) snapshot = store.ReadSnapshot(runIdentity.ProjectId, runIdentity.InstanceId, runIdentity.ConfigHash); using (var store = ResourceBaseSnapshotStore.OpenReadOnly(dbPath)) new ResourceBaseSnapshotPublisher(publicationRoot).Publish(store, "g1", token); return snapshot;
        async Task ExecuteAsync()
        {
            await using var aggregator = new SingleWriterFactAggregator(dbPath, new AggregatorLimits(128, 8, AggregatorFactLimits, new(16, 65536)), cancellationToken: token, transactionBatchPolicy: new AggregatorTransactionBatchPolicy(64, 524288), coverageSchema: ResourceBaseSchema.CoverageSchema, batchFillSettings: AggregatorBatchFillSettings.Default, producerBatchSettings: AggregatorProducerBatchSettings.Default, resourceBaseRunIdentity: runIdentity);
            await aggregator.PublishAsync(new AssetIdentityAccepted(new(identity.ResourceGuid, identity.LogicalPath, "AnimationClip", AssetNodeKind.Structured, OutgoingCoverageKind.Structured, metaHash, identity.SourceHash, SourceEvidenceKinds.ContentSha256V1, identity.SourceHash, sourceBytes)), token);
            await aggregator.PublishAsync(new ResourceBaseExpectedMessage(new(identity)), token); await aggregator.PublishAsync(new CandidateCatalogCompleted(1, 0, 0, 0), token);
            var bridge = new ProviderAttemptAggregatorBridge(aggregator, AggregatorFactLimits, token);
            foreach (var message in candidateMessages) bridge.Accept(message, message is P.FileCompleted ? new ProviderAttemptEvidence(1, sourceBytes, diagnostics.Count) : null);
            await aggregator.PublishAsync(new ResourceBaseResultMessage(result), token);
            foreach (var fact in facts.Reverse()) await aggregator.PublishAsync(new ResourceBaseFactMessage(fact), token);
            foreach (var diagnostic in diagnostics.Reverse()) await aggregator.PublishAsync(new ResourceBaseDiagnosticMessage(diagnostic), token);
            foreach (var field in deferred.Reverse()) await aggregator.PublishAsync(new ResourceBaseDeferredMessage(field), token);
            await aggregator.CompleteAsync();
        }
    }
    internal static ResourceBaseIdentity ToBaseIdentity(P.UnityYamlResourceStrategyIdentity value) => new(value.ResourceGuid, LogicalPath, value.SourceHash, value.BuildEpoch, value.StrategyVersion, value.BaseSchemaVersion, value.EnrichmentSchemaVersion);
    internal static void RequireOriginalIdentity(ResourceBaseIdentity expected, ResourceBaseIdentity actual)
    {
        if (expected != actual) throw new InvalidDataException("animation_original_identity_mismatch");
    }
    internal static void RequireSnapshotIdentity(ResourceBaseSnapshot snapshot, ResourceBaseRunIdentity runIdentity, ResourceBaseIdentity original)
    {
        if (snapshot.ProjectId != runIdentity.ProjectId || snapshot.InstanceId != runIdentity.InstanceId ||
            snapshot.ConfigHash != runIdentity.ConfigHash || snapshot.BuildEpoch != original.BuildEpoch)
            throw new InvalidDataException("animation_snapshot_run_identity_mismatch");
        RequireOriginalIdentity(original, snapshot.Expected.Single().Identity);
        RequireOriginalIdentity(original, snapshot.Results.Single().Identity);
        if (snapshot.Results.Single().DescriptorIdentity is { } descriptor) RequireOriginalIdentity(original, descriptor);
    }
    internal static ResourceBaseFact ToBaseFact(P.NormalizedReferenceFact fact, int ordinal) { var document = fact.Evidence.SourceDocument; return new(fact.SourceGuid, ordinal, fact.TargetGuid, fact.Relation.ToString(), EnumText(fact.TargetState), fact.Evidence.SourcePath, fact.Evidence.Provider, document?.DocumentIndex, document?.ClassId, document?.Anchor, document?.Stripped, fact.Evidence.FieldPath, fact.Evidence.SourceLine, fact.Evidence.SourceColumn, fact.Evidence.TargetFileId, fact.Evidence.SerializedType, null, null, null); }
    internal static ResourceBaseDiagnostic ToBaseDiagnostic(P.ReferenceDiagnostic diagnostic, int ordinal, string guid)
    {
        var document = diagnostic.SourceDocument;
        return new(guid, ordinal, diagnostic.Code, EnumText(diagnostic.Relation), diagnostic.SourcePath,
            document.DocumentIndex, document.ClassId, document.Anchor, document.Stripped,
            diagnostic.FieldPath, diagnostic.SourceLine, diagnostic.SourceColumn,
            diagnostic.RawGuid, diagnostic.RawFileId, diagnostic.RawSerializedType);
    }
    internal static bool PayloadMatches(ResourceBaseQueryResult actual, ResourceBaseResult expected, IReadOnlyList<ResourceBaseFact> facts, IReadOnlyList<ResourceBaseDiagnostic> diagnostics, IReadOnlyList<ResourceBaseDeferredField> deferred) => actual.QuerySchema == ResourceBaseSchema.QuerySchema && actual.ScopeKind == ResourceBaseSchema.ScopeKind && actual.Generation == "g1" && actual.Identity == expected.Identity && actual.Status == expected.Status && actual.Reason == expected.Reason && actual.DescriptorIdentity == expected.DescriptorIdentity && actual.Facts.SequenceEqual(facts) && actual.Diagnostics.SequenceEqual(diagnostics) && actual.DeferredFields.SequenceEqual(deferred);
    private static object Raw(Task185SealedAnimationComparison.Execution value) => new { value.Provider, messages = value.Messages.Cast<object>().ToArray(), value.Diagnostics, base_result = value.Base, value.ObservedFacts };
    private static string EnumText<TEnum>(TEnum value) where TEnum : struct, Enum => JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString());
    private static string FullEnv(string key) => Path.GetFullPath(Environment.GetEnvironmentVariable(key) ?? throw new InvalidOperationException(key + "_missing"));
    private static string Env(string key) => Environment.GetEnvironmentVariable(key) is { Length: > 0 } value ? value : throw new InvalidOperationException(key + "_missing");
    private static FileSeal Seal(string path) { var info = new FileInfo(path); using var stream = info.OpenRead(); return new(info.Length, Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(), info.LastWriteTimeUtc.Ticks); }
    private static void VerifySeal(string path, FileSeal seal) { if (Seal(path) != seal) throw new InvalidDataException("animation_input_changed"); }
    private static string HashFile(string path) { using var stream = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(); }
}
#endif
