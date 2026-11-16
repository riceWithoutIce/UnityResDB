#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Security.Cryptography;
using System.Text;
using Rice.UnityResDB.FactAggregator;
using P = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class Task186MaterialIdentityControls
{
    private const string Epoch = "b28ba724-fd94-42a0-b3c0-46e33819e3a4";
    private const string LogicalPath = Task184SealedMaterialComparison.LogicalPath;
    private static readonly ResourceBaseRunIdentity Binding = new("material-control-project", "material-control-instance", Hash("material-control-config"), Epoch);

    internal static int Run(ProjectServicePaths paths)
    {
        var root = Path.Combine(paths.RunRoot, "task186-material-identity-controls");
        paths.AssertOwned(root);
        Directory.CreateDirectory(root);
        using var control = Task182RunControl.FromEnvironment(Path.GetFileName(paths.RunRoot), root);
        const string yaml = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &2100000\nMaterial:\n  m_Shader: {fileID: 1, guid: fedcba9876543210fedcba9876543210, type: 3}\n  m_SavedProperties: {m_TexEnvs: [], m_Floats: [{_Cutoff: 0.5}], m_Colors: [{_Color: {r: 1, g: 1, b: 1, a: 1}}]}\n";
        var original = new ResourceBaseIdentity("0123456789abcdef0123456789abcdef", LogicalPath, Hash(yaml), Epoch,
            "material-base-v1", "resdb-base-facts-v1", "resdb-enrichment-facts-v1");
        var providerIdentity = new P.UnityYamlResourceStrategyIdentity(original.ResourceGuid, original.SourceHash, Epoch,
            original.StrategyVersion, original.BaseSchemaVersion, original.EnrichmentSchemaVersion);
        var deferred = new[] {
            new ResourceBaseDeferredField(original.ResourceGuid, 0, "document[0]/object[21:2100000]/Material.m_SavedProperties.m_Floats"),
            new ResourceBaseDeferredField(original.ResourceGuid, 1, "document[0]/object[21:2100000]/Material.m_SavedProperties.m_Colors") };
        var names = new[] { "default-binding", "explicit-binding-roundtrip", "project-rejected", "instance-rejected", "config-rejected",
            "resource-guid-rejected", "resource-path-rejected", "resource-hash-rejected", "resource-epoch-rejected",
            "resource-strategy-rejected", "resource-base-schema-rejected", "resource-enrichment-schema-rejected",
            "original-epoch-oracle", "header-epoch-rejected" };
        Task182Evidence.WriteNew(root, "plan.json", new { schema = "task186-material-identity-controls-v1", control_ids = names,
            expected = original, run_identity = Binding, deferred, real_sample_reads = 0, expected_provider_calls = 1 });
        var passed = new List<string>();
        var observations = new List<object>();
        var serial = 0;
        void Report(string? failure) => Task182Evidence.WriteNew(root, $"progress-{serial++:D2}.json", new {
            status = failure != null ? "FAILURE_STOP" : passed.Count == names.Length ? "PASS" : "RUNNING",
            total = names.Length, passed = passed.ToArray(), pending = names.Skip(passed.Count).ToArray(), first_failure = failure,
            imported = 0, observations = observations.ToArray(), real_sample_reads = 0,
            source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256") });
        void Pass(string name, object observed)
        {
            control.Token.ThrowIfCancellationRequested();
            if (name != names[passed.Count]) throw new InvalidDataException("identity_control_order");
            observations.Add(observed); passed.Add(name); Report(null);
        }
        Report(null);
        try
        {
            var defaultIdentity = original with { BuildEpoch = "task186-build-epoch" };
            var defaultPath = Path.Combine(root, "default.sqlite");
            CreateEmptyCandidate(defaultPath, defaultIdentity, null, control.Token);
            using (var store = ResourceBaseSnapshotStore.OpenReadOnly(defaultPath))
            {
                var snapshot = store.ReadSnapshot("task186-generated-project", "task186-generated-instance", new string('0', 64));
                Require(snapshot.BuildEpoch == "task186-build-epoch" && snapshot.Results.Single().Identity == defaultIdentity, "default_binding_changed");
                Pass(names[0], snapshot);
            }

            using var reader = new StringReader(yaml);
            var run = P.UnityYamlSemanticCandidate.Execute(reader, LogicalPath, providerIdentity, providerIdentity, control.Token);
            Require(run.ProviderResult.Success && run.BaseResult.CanCommit && run.BaseResult.Facts.Count == 1 && run.Diagnostics.Count == 0,
                "generated_material_not_complete");
            var execution = new Task184SealedMaterialComparison.Execution(run.ProviderResult, run.Messages, run.Diagnostics, run.BaseResult, run.ObservedFacts);
            var identity = Task186MaterialBaseSnapshotQuery.ToBaseIdentity(run.BaseResult.Identity);
            Task186MaterialBaseSnapshotQuery.RequireOriginalIdentity(original, identity);
            var facts = run.BaseResult.Facts.Select(Task186MaterialBaseSnapshotQuery.ToBaseFact).ToArray();
            Require(run.BaseResult.DeferredSemantics is { } descriptor && descriptor.Identity == providerIdentity &&
                descriptor.DeferredFields.SequenceEqual(deferred.Select(field => field.FieldPath)), "generated_deferred_mismatch");
            var result = new ResourceBaseResult(identity, "Complete", "complete", true, false, facts.Length, 0, deferred.Length,
                identity, run.Messages.OfType<P.FileStarted>().Single().AttemptId, "completed");
            var db = Path.Combine(root, "explicit.sqlite"); var publication = Path.Combine(root, "publication");
            var snapshotExplicit = Task186MaterialBaseSnapshotQuery.WireCandidate(db, publication, Binding, identity, result, facts,
                Array.Empty<ResourceBaseDiagnostic>(), deferred, execution, Encoding.UTF8.GetByteCount(yaml), Hash("generated-meta"), control.Token);
            Require(snapshotExplicit.ProjectId == Binding.ProjectId && snapshotExplicit.InstanceId == Binding.InstanceId &&
                snapshotExplicit.ConfigHash == Binding.ConfigHash && snapshotExplicit.BuildEpoch == Epoch &&
                snapshotExplicit.Expected.Single().Identity == original && snapshotExplicit.Results.Single().Identity == original,
                "explicit_header_identity_mismatch");
            var publisher = new ResourceBaseSnapshotPublisher(publication);
            ResourceBaseQueryResult first;
            using (var session = publisher.OpenActive(Binding.ProjectId, Binding.InstanceId, Binding.ConfigHash) ?? throw new InvalidDataException("explicit_query_missing"))
                first = session.GetBase(original.ResourceGuid, original);
            using (var reopened = publisher.OpenActive(Binding.ProjectId, Binding.InstanceId, Binding.ConfigHash) ?? throw new InvalidDataException("explicit_reopen_missing"))
            {
                var actual = reopened.GetBase(original.ResourceGuid, original);
                Require(actual.Identity == original && first.Identity == original && actual.DescriptorIdentity == original &&
                    first.DescriptorIdentity == original && actual.Facts.SequenceEqual(facts) && first.Facts.SequenceEqual(facts) &&
                    actual.Diagnostics.Count == 0 && actual.DeferredFields.SequenceEqual(deferred) && first.DeferredFields.SequenceEqual(deferred),
                    "explicit_roundtrip_mismatch");
            }
            Pass(names[1], new { snapshot = snapshotExplicit, query = first });
            var protectedHash = HashFile(Path.Combine(publication, "active-generation.json"));
            for (var i = 0; i < 3; i++)
            {
                var input = i switch { 0 => Binding with { ProjectId = "wrong-project" }, 1 => Binding with { InstanceId = "wrong-instance" }, _ => Binding with { ConfigHash = Hash("wrong-config") } };
                var error = Reject(() => { using var ignored = publisher.OpenActive(input.ProjectId, input.InstanceId, input.ConfigHash); }, "resource_base_project_identity_mismatch");
                Pass(names[2 + i], new { input, error });
            }
            using (var query = publisher.OpenActive(Binding.ProjectId, Binding.InstanceId, Binding.ConfigHash) ?? throw new InvalidDataException("negative_query_missing"))
            {
                for (var i = 0; i < 7; i++)
                {
                    var changed = i switch {
                        0 => original with { ResourceGuid = "1123456789abcdef0123456789abcdef" },
                        1 => original with { LogicalPath = "Assets/Task184/wrong.mat" },
                        2 => original with { SourceHash = Hash("wrong-source") },
                        3 => original with { BuildEpoch = "e0c3815b-8a7d-423f-a26a-d0f39fa31c53" },
                        4 => original with { StrategyVersion = "wrong-strategy" },
                        5 => original with { BaseSchemaVersion = "wrong-base" },
                        _ => original with { EnrichmentSchemaVersion = "wrong-enrichment" } };
                    var error = Reject(() => query.GetBase(original.ResourceGuid, changed), "resource_identity_mismatch");
                    Pass(names[5 + i], new { input = changed, error });
                }
            }
            var replaced = original with { BuildEpoch = "task186-build-epoch" };
            Pass(names[12], new { input = replaced, error = Reject(() => Task186MaterialBaseSnapshotQuery.RequireOriginalIdentity(original, replaced), "material_original_identity_mismatch") });
            var wrongDb = Path.Combine(root, "wrong-epoch.sqlite");
            var wrongRun = Binding with { BuildEpoch = "e0c3815b-8a7d-423f-a26a-d0f39fa31c53" };
            var sealError = Reject(() => CreateEmptyCandidate(wrongDb, original, wrongRun, control.Token), "resource_base_identity_or_ordinal_mismatch");
            var wrongPublication = Path.Combine(root, "wrong-publication");
            using (var rejectedStore = ResourceBaseSnapshotStore.OpenReadOnly(wrongDb))
            {
                Reject(() => new ResourceBaseSnapshotPublisher(wrongPublication).Publish(rejectedStore, "g1"), "resource_base_hash_missing");
            }
            Require(!File.Exists(Path.Combine(wrongPublication, "active-generation.json")) &&
                (!Directory.Exists(Path.Combine(wrongPublication, "generations")) || !Directory.EnumerateFileSystemEntries(Path.Combine(wrongPublication, "generations")).Any()) &&
                protectedHash == HashFile(Path.Combine(publication, "active-generation.json")), "negative_publication_side_effect");
            using (var query = publisher.OpenActive(Binding.ProjectId, Binding.InstanceId, Binding.ConfigHash) ?? throw new InvalidDataException("g1_missing_after_negatives"))
                Require(query.GetBase(original.ResourceGuid, original).Identity == original, "g1_changed_after_negatives");
            Pass(names[13], new { wrong_run = wrongRun, identity = original, seal_error = sealError, active_unchanged = true });
            Task182Evidence.WriteNew(root, "receipt.json", new { status = "PASS", run_id = Path.GetFileName(paths.RunRoot), total = names.Length,
                passed = passed.Count, control_ids = names, imported = 0, pending = Array.Empty<string>(), provider_calls = 1, real_sample_reads = 0 });
            return 0;
        }
        catch (Exception error) { Report(error.ToString()); throw; }
    }

    private static void CreateEmptyCandidate(string db, ResourceBaseIdentity identity, ResourceBaseRunIdentity? binding, CancellationToken token)
    {
        Write().GetAwaiter().GetResult();
        async Task Write()
        {
            await using var aggregator = new SingleWriterFactAggregator(db, new AggregatorLimits(128, 8, new(16, 65536), new(16, 65536)),
                cancellationToken: token, coverageSchema: ResourceBaseSchema.CoverageSchema,
                batchFillSettings: AggregatorBatchFillSettings.Default, producerBatchSettings: AggregatorProducerBatchSettings.Default,
                resourceBaseRunIdentity: binding);
            await aggregator.PublishAsync(new AssetIdentityAccepted(new(identity.ResourceGuid, identity.LogicalPath, "Material",
                AssetNodeKind.Structured, OutgoingCoverageKind.Structured, Hash("generated-meta"), identity.SourceHash,
                SourceEvidenceKinds.ContentSha256V1, identity.SourceHash, 123)), token);
            await aggregator.PublishAsync(new ResourceBaseExpectedMessage(new(identity)), token);
            await aggregator.PublishAsync(new CandidateCatalogCompleted(1, 0, 0, 0), token);
            await aggregator.PublishAsync(new ProviderFileStarted("empty-material", identity.LogicalPath, identity.ResourceGuid, "unity_yaml_v1", "generated-registry-v1"), token);
            await aggregator.PublishAsync(new ProviderFileCompleted("empty-material", identity.LogicalPath, 0, 0, 0, new ProviderAttemptEvidence(1, 123, 0)), token);
            await aggregator.PublishAsync(new ResourceBaseResultMessage(new(identity, "Complete", "complete", true, false, 0, 0, 0, null, "empty-material", "completed")), token);
            await aggregator.CompleteAsync();
        }
    }
    private static string Reject(Action action, string expected)
    {
        try { action(); } catch (InvalidDataException error) when (error.Message == expected) { return error.Message; }
        throw new InvalidDataException("identity_expected_rejection_missing:" + expected);
    }
    private static void Require(bool condition, string reason) { if (!condition) throw new InvalidDataException(reason); }
    private static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    private static string HashFile(string path) { using var stream = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(); }
}
#endif
