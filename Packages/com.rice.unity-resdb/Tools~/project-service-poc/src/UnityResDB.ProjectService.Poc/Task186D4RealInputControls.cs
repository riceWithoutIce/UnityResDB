#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Rice.UnityResDB.FactAggregator;
using P = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class Task186D4RealInputControls
{
    private sealed record Seal(long Bytes, string Sha256, long LastWriteUtcTicks);
    private sealed record Expected(long AssetBytes, string AssetHash, long MetaBytes, string MetaHash,
        string Guid, string StrategyVersion, string BaseSchemaVersion, string EnrichmentSchemaVersion, string[] OrderedPaths);
    private sealed record Input(string Type, string Path, string Asset, string Meta, Expected Expected,
        Seal AssetSeal, Seal MetaSeal, FormalBaseIdentity Identity, int Facts, int Diagnostics, int Deferred);
    private sealed record Mapped(Input Input, Task184SealedMaterialComparison.Execution Candidate,
        FormalBaseFact[] Facts, FormalBaseDiagnostic[] Diagnostics, FormalBaseDeferred[] Deferred);
    private static readonly P.FactBatchLimits Limits = new(1, 1_000_000);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    internal static int Run(ProjectServicePaths paths)
    {
        var runId = Path.GetFileName(paths.RunRoot);
        Require(Env("RESDB_TASK186_MATERIAL_ADMISSION") == runId && Env("RESDB_TASK186_ANIMATION_ADMISSION") == runId, "d4_not_admitted");
        var root = Path.Combine(paths.RunRoot, "task186-d4-real-input");
        paths.AssertOwned(root);
        Directory.CreateDirectory(root);
        using (File.Open(Path.Combine(root, "invocation.marker"), FileMode.CreateNew, FileAccess.Write)) { }
        var controls = new List<object>();
        var providerCalls = 0;
        using var control = new Task182RunControl(runId, Path.Combine(root, "cancel.json"), Stopwatch.GetTimestamp() + 180 * Stopwatch.Frequency);
        try
        {
            var inputs = new[]
            {
                Load("Material", Task184SealedMaterialComparison.LogicalPath, "RESDB_TASK184", 2, 3, 2),
                Load("Animation", Task185SealedAnimationComparison.LogicalPath, "RESDB_TASK185", 2, 268, 265)
            };
            Require(inputs[0].Identity.BuildEpoch == inputs[1].Identity.BuildEpoch, "d4_epoch_binding");
            Write(root, "input-before.json", inputs);
            var mapped = new List<Mapped>();
            foreach (var input in inputs)
            {
                var directory = Path.Combine(root, input.Type.ToLowerInvariant());
                Directory.CreateDirectory(directory);
                var identity = new P.UnityYamlResourceStrategyIdentity(input.Identity.ResourceGuid, input.Identity.SourceHash,
                    input.Identity.BuildEpoch, input.Identity.StrategyVersion, input.Identity.BaseSchemaVersion, input.Identity.EnrichmentSchemaVersion);
                Task184SealedMaterialComparison.Execution First(CancellationToken token)
                {
                    Verify(input); providerCalls++;
                    var messages = new List<P.ProviderFileMessage>(); var diagnostics = new List<P.ReferenceDiagnostic>();
                    using var reader = new StreamReader(new FileStream(input.Asset, FileMode.Open, FileAccess.Read, FileShare.Read));
                    var result = new P.UnityYamlReferenceProvider().Execute(reader, "d4-default-" + input.Type, input.Path,
                        identity.ResourceGuid, Limits, messages.Add, diagnostics.Add, token, null);
                    var lookup = P.UnityYamlResourceStrategyRegistry.CreateDefault().Lookup(input.Path,
                        input.Type == "Material" ? 21 : 74, input.Type == "Material" ? "Material" : "AnimationClip");
                    var adapted = P.UnityYamlBaseResultAdapter.Adapt(lookup, identity, identity, result, messages, Limits);
                    return new(result, messages, diagnostics, adapted, messages.OfType<P.FactBatchProduced>().SelectMany(m => m.Batch.Facts).ToArray());
                }
                Task184SealedMaterialComparison.Execution Second(CancellationToken token)
                {
                    Verify(input); providerCalls++;
                    using var reader = new StreamReader(new FileStream(input.Asset, FileMode.Open, FileAccess.Read, FileShare.Read));
                    var result = P.UnityYamlSemanticCandidate.Execute(reader, input.Path, identity, identity, token);
                    return new(result.ProviderResult, result.Messages, result.Diagnostics, result.BaseResult, result.ObservedFacts);
                }
                // Each pair uses its existing validator and type-specific independent deferred-path oracle.
                Task184SealedMaterialComparison.Execution candidate;
                if (input.Type == "Material")
                {
                    var pair = Task184SealedMaterialComparison.ExecutePair(First, Second, identity,
                        new(identity, input.Expected.OrderedPaths), control,
                        (name, value) => Write(directory, name + ".json", Task184SealedMaterialComparison.Raw(value)), TimeSpan.FromSeconds(60));
                    Write(directory, "comparison.json", new { pair.Status, pair.Reason, pair.DefaultCalls, pair.CandidateCalls, pair.Comparison });
                    Require(pair.Status == "PASS" && pair.DefaultCalls == 1 && pair.CandidateCalls == 1 && pair.Candidate != null, "d4_material_pair:" + pair.Reason);
                    candidate = pair.Candidate!;
                }
                else
                {
                    static Task185SealedAnimationComparison.Execution Convert(Task184SealedMaterialComparison.Execution value) => new(value.Provider, value.Messages, value.Diagnostics, value.Base, value.ObservedFacts);
                    var pair = Task185SealedAnimationComparison.ExecutePair(t => Convert(First(t)), t => Convert(Second(t)), identity,
                        new(identity, input.Expected.OrderedPaths), control,
                        (name, value) => Write(directory, name + ".json", Task185SealedAnimationComparison.Raw(value)), TimeSpan.FromSeconds(60));
                    Write(directory, "comparison.json", new { pair.Status, pair.Reason, pair.DefaultCalls, pair.CandidateCalls, pair.Comparison });
                    Require(pair.Status == "PASS" && pair.DefaultCalls == 1 && pair.CandidateCalls == 1 && pair.Candidate != null, "d4_animation_pair:" + pair.Reason);
                    var value = pair.Candidate!;
                    candidate = new(value.Provider, value.Messages, value.Diagnostics, value.Base, value.ObservedFacts);
                }
                Require(candidate.Base.Facts.Count == input.Facts && candidate.Diagnostics.Count == input.Diagnostics &&
                    candidate.Base.DeferredSemantics?.DeferredFields.Count == input.Deferred && !candidate.Base.EnrichmentJobCreated, "d4_counts");
                var facts = candidate.Base.Facts.Select((f, i) => new FormalBaseFact(f.SourceGuid, i, f.TargetGuid, f.Relation.ToString(),
                    Snake(f.TargetState), f.Evidence.SourcePath, f.Evidence.Provider, f.Evidence.SourceDocument?.DocumentIndex,
                    f.Evidence.SourceDocument?.ClassId, f.Evidence.SourceDocument?.Anchor, f.Evidence.SourceDocument?.Stripped,
                    f.Evidence.FieldPath, f.Evidence.SourceLine, f.Evidence.SourceColumn, f.Evidence.TargetFileId, f.Evidence.SerializedType)).ToArray();
                var diagnostics = candidate.Diagnostics.Select((d, i) => new FormalBaseDiagnostic(input.Identity.ResourceGuid, i, d.Code,
                    Snake(d.Relation), d.SourcePath, d.SourceDocument.DocumentIndex, d.SourceDocument.ClassId,
                    d.SourceDocument.Anchor, d.SourceDocument.Stripped, d.FieldPath, d.SourceLine, d.SourceColumn,
                    d.RawGuid, d.RawFileId, d.RawSerializedType)).ToArray();
                var deferred = input.Expected.OrderedPaths.Select((p, i) => new FormalBaseDeferred(input.Identity.ResourceGuid, i, p)).ToArray();
                mapped.Add(new(input, candidate, facts, diagnostics, deferred));
                controls.Add(new { id = input.Type == "Material" ? "D4-01" : "D4-02", status = "PASS", type = input.Type,
                    default_calls = 1, candidate_calls = 1, facts = facts.Length, diagnostics = diagnostics.Length, deferred = deferred.Length });
            }

            var project = Env("RESDB_TASK186_PROJECT_ID"); var instance = Env("RESDB_TASK186_INSTANCE_ID"); var config = Env("RESDB_TASK186_CONFIG_HASH");
            var publication = Path.Combine(root, "publication");
            var roots = new[] { "Assets/Task184", "Assets/Task185" }; var exclusions = Array.Empty<string>();
            var lines = inputs.OrderBy(i => i.Identity.ResourceGuid, StringComparer.Ordinal).Select(i => string.Join("|",
                i.Identity.ResourceGuid, i.Path, i.Identity.SourceHash, i.Identity.BuildEpoch, i.Identity.StrategyVersion,
                i.Identity.BaseSchemaVersion, i.Identity.EnrichmentSchemaVersion, i.Type)).ToArray();
            using (var store = new FormalBaseSnapshotStore(Path.Combine(root, "candidate.sqlite"), ResourceBaseStorageProfile.Formal,
                project, instance, config, inputs[0].Identity.BuildEpoch))
            {
                store.SetCoverage(new(new[] { "Material", "Animation" }, roots, exclusions,
                    FormalBaseCoverage.HashStrings(roots, "formal-roots-v1"), FormalBaseCoverage.HashStrings(exclusions, "formal-exclusions-v1"),
                    FormalBaseCoverage.HashStrings(lines, "formal-expected-v1"), 2, 2, 0, "not_observed"));
                foreach (var value in mapped)
                {
                    control.Token.ThrowIfCancellationRequested();
                    store.AddExpected(value.Input.Identity);
                    store.AddResult(new(value.Input.Identity, "Complete", value.Candidate.Base.CanCommit));
                    foreach (var f in value.Facts) store.AddFact(f);
                    foreach (var d in value.Diagnostics) store.AddDiagnostic(d);
                    foreach (var d in value.Deferred) store.AddDeferred(d);
                }
                store.Complete();
                FormalBasePublisher.Publish(store, publication, "g1");
            }
            foreach (var value in mapped)
            {
                var directory = Path.Combine(root, value.Input.Type.ToLowerInvariant());
                // Two separately opened sessions prove first read and reopen, including every persisted field.
                for (var pass = 0; pass < 2; pass++)
                {
                    using var session = FormalResourceBaseQuerySession.OpenActive(publication, project, instance, config, control.Token);
                    var result = session.GetBase(value.Input.Identity.ResourceGuid, value.Input.Identity, control.Token);
                    Require(result.Profile == ResourceBaseStorageProfile.Formal && result.Generation == "g1" && result.Identity == value.Input.Identity &&
                        result.Result.Status == "Complete" && result.Result.CanCommit && result.Facts.SequenceEqual(value.Facts) &&
                        result.Diagnostics.SequenceEqual(value.Diagnostics) && result.Deferred.SequenceEqual(value.Deferred), "d4_formal_payload_mismatch");
                    Write(directory, pass == 0 ? "query-first.json" : "query-reopened.json", result);
                }
                var json = Task186D3QueryContractControls.ReadSealedInput(publication, value.Input.Identity, control.Token);
                using var response = JsonDocument.Parse(json);
                var envelope = response.RootElement;
                Require(envelope.GetProperty("query_schema").GetString() == "resdb-resource-base-query-v1" &&
                    envelope.GetProperty("mode").GetString() == "BaseOnly" && envelope.GetProperty("generation").GetString() == "g1" &&
                    envelope.GetProperty("freshness").GetString() == "not_observed" &&
                    !envelope.GetProperty("enrichment_job_created").GetBoolean() && !envelope.GetProperty("legacy_fallback_used").GetBoolean(), "d4_d3_envelope");
                File.WriteAllText(Path.Combine(directory, "response.json"), json, new UTF8Encoding(false));
            }
            controls.Add(new { id = "D4-03", status = "PASS", formal_schema_version = 1, generation = "g1", reopened = true });
            controls.Add(new { id = "D4-04", status = "PASS", bound_identities = inputs.Select(i => i.Identity).ToArray(), project, instance, config });
            controls.Add(new { id = "D4-05", status = "PASS", full_internal_payload_preserved = true, d3_projection_reused = true, enrichment_job_created = false, legacy_fallback_used = false });
            foreach (var input in inputs) Verify(input);
            control.Token.ThrowIfCancellationRequested();
            Write(root, "input-after.json", inputs.Select(i => new { i.Type, asset = FileSeal(i.Asset), meta = FileSeal(i.Meta) }).ToArray());
            Require(providerCalls == 4, "d4_call_count");
            controls.Add(new { id = "D4-06", status = "PASS", provider_calls = providerCalls, input_seals_unchanged = true });
            Write(root, "receipt.json", new { schema = "task186-d4-real-input-v1", status = "PASS", run_id = runId,
                control_ids = Enumerable.Range(1, 6).Select(i => "D4-" + i.ToString("D2", CultureInfo.InvariantCulture)).ToArray(), passed = controls.Count, controls,
                query_schema = "resdb-resource-base-query-v1", mode = "BaseOnly", freshness = "not_observed", provider_calls = providerCalls,
                sealed_external_project_reads = 0, enrichment_job_created = false, legacy_fallback_used = false,
                event_object_reference_samples = "DEFERRED_BY_USER", pptrcurve_samples = "DEFERRED_BY_USER",
                source_snapshot_sha256 = Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"), harness_build_sha256 = Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256") });
            return 0;
        }
        catch (Exception error)
        {
            Write(root, "STOP.json", new { status = "STOPPED", passed = controls.Count, provider_calls = providerCalls, error = error.ToString() });
            throw;
        }
    }

    private static Input Load(string type, string logicalPath, string prefix, int facts, int diagnostics, int deferred)
    {
        var asset = Path.GetFullPath(Env(prefix + "_INPUT_ASSET")); var meta = Path.GetFullPath(Env(prefix + "_INPUT_META"));
        var expected = JsonSerializer.Deserialize<Expected>(File.ReadAllBytes(Env(prefix + "_EXPECTED_INPUT"))) ?? throw new InvalidDataException("d4_expected_missing");
        var a = FileSeal(asset); var m = FileSeal(meta);
        Require(a.Bytes == expected.AssetBytes && a.Sha256 == expected.AssetHash && m.Bytes == expected.MetaBytes && m.Sha256 == expected.MetaHash, "d4_input_seal");
        Require(Regex.Match(File.ReadAllText(meta), @"(?m)^guid:\s*([0-9a-f]{32})\s*$").Groups[1].Value == expected.Guid, "d4_meta_guid");
        var identity = new FormalBaseIdentity(expected.Guid, logicalPath, expected.AssetHash, Env(prefix + "_BUILD_EPOCH"),
            expected.StrategyVersion, expected.BaseSchemaVersion, expected.EnrichmentSchemaVersion, type).Validate();
        return new(type, logicalPath, asset, meta, expected, a, m, identity, facts, diagnostics, deferred);
    }
    private static void Verify(Input value) => Require(FileSeal(value.Asset) == value.AssetSeal && FileSeal(value.Meta) == value.MetaSeal, "d4_input_changed");
    private static Seal FileSeal(string path) { var info = new FileInfo(path); using var stream = info.OpenRead(); return new(info.Length, Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(), info.LastWriteTimeUtc.Ticks); }
    private static string Snake<T>(T value) where T : struct, Enum => JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString());
    private static string Env(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : throw new InvalidOperationException(name + "_missing");
    private static void Write(string root, string name, object value) => File.WriteAllText(Path.Combine(root, name), JsonSerializer.Serialize(value, JsonOptions) + "\n", new UTF8Encoding(false));
    private static void Require(bool condition, string code) { if (!condition) throw new InvalidDataException(code); }
}
#endif
