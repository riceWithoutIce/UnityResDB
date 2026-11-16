#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Security.Cryptography;
using System.Text;
using Rice.UnityResDB.FactAggregator;
using P = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class Task186AnimationWiringControls
{
    private const string Epoch = "10d05425-31b8-4a61-86a3-dc7b1b72ae0c";
    private const string LogicalPath = "Assets/Task185/dadian_jiesuo1.anim";

    internal static int Run(ProjectServicePaths paths)
    {
        var runId = Path.GetFileName(paths.RunRoot);
        var root = Path.Combine(paths.RunRoot, "task186-animation-wiring-controls");
        paths.AssertOwned(root); Directory.CreateDirectory(root);
        using (File.Open(Path.Combine(root, "invocation.marker"), FileMode.CreateNew, FileAccess.Write)) { }
        using var control = Task182RunControl.FromEnvironment(runId, root);
        var ids = new[] { "AW01", "AW02", "AW03" };
        var identity = new ResourceBaseIdentity("0123456789abcdef0123456789abcdef", LogicalPath, Hash("generated-animation"),
            Epoch, "animation-base-v1", "resdb-base-facts-v1", "resdb-enrichment-facts-v1");
        var binding = new ResourceBaseRunIdentity("animation-control-project", "animation-control-instance", Hash("animation-control-config"), Epoch);
        var facts = Enumerable.Range(0, 2).Select(i => new ResourceBaseFact(identity.ResourceGuid, i,
            i == 0 ? "fedcba9876543210fedcba9876543210" : "abcdef0123456789abcdef0123456789",
            "SerializedReference", "unresolved", LogicalPath, "unity_yaml_v1", 0, 74, 7400000, false,
            $"AnimationClip.m_ClipBindingConstant.genericBindings[{i}].script", 20 + i, 3, 11500000, 3, null, null, null)).ToArray();
        var diagnostics = Enumerable.Range(0, 160).Select(i => new ResourceBaseDiagnostic(identity.ResourceGuid, i,
            "null_reference", "serialized_reference", LogicalPath, 0, 74, 7400000, false,
            $"AnimationClip.m_ClipBindingConstant.genericBindings[{i + 2}].script", 30 + i, 3, null, "0", null)).ToArray();
        var deferred = Enumerable.Range(0, 160).Select(i => new ResourceBaseDeferredField(identity.ResourceGuid, i,
            $"document[0]/object[74:7400000]/AnimationClip.m_PositionCurves[{i}].curve.m_Curve")).ToArray();
        var result = new ResourceBaseResult(identity, "Complete", "complete", true, false, 2, 160, 160, identity, "aw01-generated", "completed");
        // Freeze a full independent Base oracle before constructing the Provider stream.
        var expected = new ResourceBaseQueryResult(ResourceBaseSchema.QuerySchema, ResourceBaseSchema.ScopeKind, "g1",
            identity, "Complete", "complete", facts, diagnostics, deferred, identity);
        Task182Evidence.WriteNew(root, "plan.json", new { schema = "task186-animation-wiring-controls-v1", control_ids = ids,
            identity, binding, expected, queue_capacity = 128, real_sample_reads = 0, provider_calls = 0, candidate_calls = 0 });
        var passed = new List<string>(); var observations = new List<object>(); var serial = 0;
        void Report(string? failure) => Task182Evidence.WriteNew(root, $"progress-{serial++:D2}.json", new {
            status = failure != null ? "FAILURE_STOP" : passed.Count == ids.Length ? "PASS" : "RUNNING",
            passed = passed.ToArray(), control_ids = ids, pending = ids.Skip(passed.Count).ToArray(), first_failure = failure,
            imported = 0, observations = observations.ToArray(), real_sample_reads = 0 });
        void Pass(string id, object observation)
        {
            control.Token.ThrowIfCancellationRequested();
            Require(ids[passed.Count] == id, "control_order"); observations.Add(observation); passed.Add(id); Report(null);
        }
        Report(null);
        try
        {
            var messages = new List<P.ProviderFileMessage>();
            var attempt = new P.ProviderFileAttempt("aw01-generated", LogicalPath, identity.ResourceGuid, "unity_yaml_v1",
                new P.FactBatchLimits(1, 1_000_000), messages.Add);
            for (var i = 0; i < 2; i++)
            {
                var fact = new P.NormalizedReferenceFact(identity.ResourceGuid,
                    i == 0 ? "fedcba9876543210fedcba9876543210" : "abcdef0123456789abcdef0123456789",
                    P.ReferenceRelation.SerializedReference,
                    new(LogicalPath, new(0, 74, 7400000, false),
                        $"AnimationClip.m_ClipBindingConstant.genericBindings[{i}].script", 20 + i, 3, 11500000, 3, "unity_yaml_v1"));
                Require(Task186AnimationBaseSnapshotQuery.ToBaseFact(fact, i) == facts[i], "generated_fact_mapping");
                attempt.WriteFact(fact);
            }
            attempt.Complete();
            var validator = new P.ProviderAttemptLifecycleValidator(new(1, 1_000_000));
            P.ProviderAttemptTerminal? terminal = null;
            foreach (var message in messages) terminal = validator.Accept(message) ?? terminal;
            Require(terminal is { CanCommit: true, FactCount: 2, BatchCount: 2 }, "generated_terminal");
            Task182Evidence.WriteNew(root, "aw01-provider-messages.json", messages.Cast<object>().ToArray());
            var db = Path.Combine(root, "aw01.sqlite"); var publication = Path.Combine(root, "aw01-publication");
            var snapshot = Task186AnimationBaseSnapshotQuery.WireCandidate(db, publication, binding, identity, result,
                facts, diagnostics, deferred, messages, 19, Hash("generated-meta"), control.Token);
            Task186AnimationBaseSnapshotQuery.RequireSnapshotIdentity(snapshot, binding, identity);
            Require(snapshot.Results.SequenceEqual(new[] { result }) && snapshot.Facts.SequenceEqual(facts) &&
                snapshot.Diagnostics.SequenceEqual(diagnostics) && snapshot.DeferredFields.SequenceEqual(deferred), "aw01_snapshot_payload");
            Task182Evidence.WriteNew(root, "aw01-snapshot.json", snapshot);
            var publisher = new ResourceBaseSnapshotPublisher(publication);
            ResourceBaseQueryResult first;
            using (var query = publisher.OpenActive(binding.ProjectId, binding.InstanceId, binding.ConfigHash) ?? throw new InvalidDataException("aw01_query_missing"))
            {
                first = query.GetBase(identity.ResourceGuid, identity);
                Require(Task185SealedAnimationComparison.FirstDifference(expected, first, "AW01") == null, "aw01_full_query");
                Task182Evidence.WriteNew(root, "aw01-query-first.json", first);
            }
            using (var query = publisher.OpenActive(binding.ProjectId, binding.InstanceId, binding.ConfigHash) ?? throw new InvalidDataException("aw01_reopen_missing"))
            {
                var reopened = query.GetBase(identity.ResourceGuid, identity);
                Require(Task185SealedAnimationComparison.FirstDifference(expected, reopened, "AW01") == null, "aw01_full_reopen");
                Task182Evidence.WriteNew(root, "aw01-query-reopened.json", reopened);
            }
            Pass("AW01", new { status = "PASS", facts = 2, diagnostics = 160, deferred = 160, terminal, snapshot.LogicalContentSha256,
                full_snapshot_and_queries_equal = true, result.EnrichmentJobCreated, writer_start = "immediate", queue_capacity = 128 });

            var providerIdentity = new P.UnityYamlResourceStrategyIdentity(identity.ResourceGuid, identity.SourceHash, Epoch,
                identity.StrategyVersion, identity.BaseSchemaVersion, identity.EnrichmentSchemaVersion);
            var mapped = Task186AnimationBaseSnapshotQuery.ToBaseIdentity(providerIdentity);
            Task186AnimationBaseSnapshotQuery.RequireOriginalIdentity(identity, mapped);
            var subitems = new List<object>();
            var members = new[] { "ResourceGuid", "LogicalPath", "SourceHash", "BuildEpoch", "StrategyVersion", "BaseSchemaVersion", "EnrichmentSchemaVersion" };
            for (var i = 0; i < members.Length; i++)
            {
                var changed = i switch {
                    0 => mapped with { ResourceGuid = "1123456789abcdef0123456789abcdef" },
                    1 => mapped with { LogicalPath = "Assets/Task184/kun_mat.mat" },
                    2 => mapped with { SourceHash = Hash("wrong-source") },
                    3 => mapped with { BuildEpoch = "task186-build-epoch" },
                    4 => mapped with { StrategyVersion = "material-base-v1" },
                    5 => mapped with { BaseSchemaVersion = "wrong-base" },
                    _ => mapped with { EnrichmentSchemaVersion = "wrong-enrichment" } };
                var rejected = false;
                try { Task186AnimationBaseSnapshotQuery.RequireOriginalIdentity(identity, changed); }
                catch (InvalidDataException error) when (error.Message == "animation_original_identity_mismatch") { rejected = true; }
                Require(rejected, "aw02_drift_not_rejected:" + members[i]);
                subitems.Add(new { member = members[i], status = "PASS", changed });
            }
            Task182Evidence.WriteNew(root, "aw02-identity-rejections.json", subitems);
            Pass("AW02", new { status = "PASS", expected = identity, mapped, subitems });
            var cancelled = CancelFullQueue(root, binding, control.Token).GetAwaiter().GetResult();
            Task182Evidence.WriteNew(root, "aw03-cancellation.json", cancelled);
            Pass("AW03", cancelled);
            Task182Evidence.WriteNew(root, "receipt.json", new { run_id = runId, status = "PASS", total = 3, passed = 3,
                control_ids = passed.ToArray(), pending = Array.Empty<string>(), first_failure = (string?)null, imported = 0,
                real_sample_reads = 0, provider_calls = 0, candidate_calls = 0,
                source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256") });
            return 0;
        }
        catch (Exception error) { Report(error.GetType().FullName + ":" + error.Message); throw; }
    }

    private static async Task<object> CancelFullQueue(string root, ResourceBaseRunIdentity binding, CancellationToken outer)
    {
        using var source = CancellationTokenSource.CreateLinkedTokenSource(outer);
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var waitObserved = false; var publishCancelled = false; var workerCancelled = false;
        var publication = Path.Combine(root, "aw03-publication");
        var aggregator = new SingleWriterFactAggregator(Path.Combine(root, "aw03.sqlite"), new(128, 8, new(16, 65536), new(16, 65536)),
            cancellationToken: source.Token, writerStartGate: gate.Task, coverageSchema: ResourceBaseSchema.CoverageSchema,
            batchFillSettings: AggregatorBatchFillSettings.Default, producerBatchSettings: AggregatorProducerBatchSettings.Default,
            backpressureWaitStarted: () => waitObserved = true, resourceBaseRunIdentity: binding);
        try
        {
            // Writer cannot drain while this fixture-only gate is closed.
            for (var i = 0; i < 128; i++) await aggregator.PublishAsync(new CandidateCatalogCompleted(0, 0, 0, 0), source.Token);
            var waiting = aggregator.PublishAsync(new CandidateCatalogCompleted(0, 0, 0, 0), source.Token).AsTask();
            Require(waitObserved && !waiting.IsCompleted, "aw03_wait_not_observed");
            source.Cancel();
            try { await waiting; }
            catch (OperationCanceledException error) when (source.IsCancellationRequested && error.CancellationToken.IsCancellationRequested)
            {
                // The bounded queue links the supplied token with its own completion token.
                publishCancelled = true;
            }
            try { await aggregator.CompleteAsync(); }
            catch (OperationCanceledException error) when (error.CancellationToken == source.Token) { workerCancelled = true; }
            Require(publishCancelled && workerCancelled && !File.Exists(Path.Combine(publication, "active-generation.json")), "aw03_cancel_not_closed");
        }
        finally
        {
            if (!source.IsCancellationRequested) source.Cancel();
            gate.TrySetResult(); await aggregator.DisposeAsync();
        }
        // Reopen exclusively after Dispose to establish that this fixture released its DB handle.
        using (File.Open(Path.Combine(root, "aw03.sqlite"), FileMode.Open, FileAccess.Read, FileShare.None)) { }
        return new { status = "PASS", queue_capacity = 128, filled = 128, waiting_publish = 129, wait_observed = waitObserved,
            cancellation_count = 1, publish_cancelled = publishCancelled, worker_cancelled = workerCancelled,
            publication_token = "queue linked token cancelled", worker_token = "exact supplied token", disposed = true, active_published = false };
    }

    private static void Require(bool value, string code) { if (!value) throw new InvalidDataException(code); }
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}
#endif
