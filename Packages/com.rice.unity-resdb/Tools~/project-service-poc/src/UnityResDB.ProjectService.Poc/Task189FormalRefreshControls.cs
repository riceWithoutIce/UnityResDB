#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Text;
using System.Text.Json;
using Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

// Generated sources -> production scanner -> ordinary worker process -> formal reader.
// Expected records below are constructed from the fixed fixture text, not the provider.
internal static class Task189FormalRefreshControls
{
    private const string Project = "11111111-1111-4111-8111-111111111111";
    private const string Scope = "Assets/Refresh";
    private const string RequestId = "77777777-7777-4777-8777-777777777777";
    private static readonly string Config = new('3', 64);
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private sealed record Spec(string Path, string Guid, string Target)
    {
        internal bool Material => Path.EndsWith(".mat", StringComparison.Ordinal);
        internal string Kind => Material ? "Material" : "Animation";
        internal long Class => Material ? 21 : 74;
        internal long Anchor => Material ? 2100000 : 7400000;
        internal string Owner => Material ? "Material" : "AnimationClip";
        internal string Field => Material ? "m_Shader" : "m_Reference";
        internal long FileId => Material ? 4800000 : 1;
        internal string Text => "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!" + Class + " &" + Anchor +
            "\n" + Owner + ":\n  m_Name: Generated\n  " + Field + ": {fileID: " + FileId + ", guid: " + Target + ", type: 3}\n" +
            "  m_Null: {fileID: 0}\n" + (Material ? "  m_SavedProperties:\n    m_Floats:\n    - _Value: Infinity\n" :
            "  m_FloatCurves:\n  - curve:\n      m_Curve:\n      - time: 0\n        value: Infinity\n        inSlope: -Infinity\n        outSlope: 1\n    attribute: localPosition.x\n    path: Bone\n");
    }
    private sealed record Oracle(FormalBaseIdentity Identity, FormalBaseFact[] Facts,
        FormalBaseDiagnostic[] Diagnostics, FormalBaseDeferred[] Deferred);
    private sealed record Built(IndexWorkerRequest Request, IndexWorkerResult Result, Oracle[] Resources, FormalBaseCoverage Coverage);

    internal static int Run(ProjectServicePaths paths) => RunAsync(paths).GetAwaiter().GetResult();
    private static void Need(bool ok, string code) { if (!ok) throw new InvalidDataException("task189_" + code); }
    private static void Equal<T>(T actual, T expected, string code) => Need(JsonSerializer.Serialize(actual) == JsonSerializer.Serialize(expected), code);
    private static string Hash(byte[] bytes) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();
    private static string Env(string name) => Environment.GetEnvironmentVariable(name) ?? throw new InvalidDataException(name + "_missing");

    private static Oracle Expected(Spec spec, string epoch)
    {
        var lines = spec.Text.Split('\n');
        var identity = new FormalBaseIdentity(spec.Guid, spec.Path, Hash(Encoding.UTF8.GetBytes(spec.Text)), epoch,
            spec.Kind.ToLowerInvariant() + "-base-v1", "resdb-base-facts-v1", "resdb-enrichment-facts-v1", spec.Kind);
        return new(identity,
            new[] { new FormalBaseFact(spec.Guid, 0, spec.Target, spec.Material ? "MaterialShader" : "SerializedReference", "unresolved",
                spec.Path, "unity_yaml_v1", 0, spec.Class, spec.Anchor, false, spec.Owner + "." + spec.Field,
                6, lines[5].IndexOf(spec.Target, StringComparison.Ordinal) + 1, spec.FileId, 3) },
            new[] { new FormalBaseDiagnostic(spec.Guid, 0, "null_reference", "serialized_reference", spec.Path, 0,
                spec.Class, spec.Anchor, false, spec.Owner + ".m_Null", 7, lines[6].IndexOf("0}", StringComparison.Ordinal) + 1, null, "0", null) },
            new[] { new FormalBaseDeferred(spec.Guid, 0, "document[0]/object[" + spec.Class + ":" + spec.Anchor + "]/" + spec.Owner +
                (spec.Material ? ".m_SavedProperties.m_Floats" : ".m_FloatCurves[0].curve.m_Curve")) });
    }

    private static async Task<int> RunAsync(ProjectServicePaths paths)
    {
        var root = Path.Combine(paths.RunRoot, "task189-formal-refresh"); paths.AssertOwned(root); Directory.CreateDirectory(root);
        using (File.Open(Path.Combine(root, "invocation.marker"), FileMode.CreateNew, FileAccess.Write)) { }
        void Save(string name, object value) => File.WriteAllText(Path.Combine(root, name), JsonSerializer.Serialize(value, Json) + "\n");
        var groups = new List<string>(); var jobs = new List<object>(); var launches = new List<IndexWorkerLaunchObservation>();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(240)); var token = deadline.Token;
        var project = Path.Combine(root, "generated-project");
        foreach (var folder in new[] { Scope, "Assets/Outside", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(project, folder));
        var workerProject = new ProjectServicePaths(project, Path.GetFileName(paths.RunRoot));
        Directory.CreateDirectory(workerProject.RunRoot);
        var instance = FormalBaseCoverage.HashText("task189:" + Path.GetFileName(paths.RunRoot));
        var publication = new IndexWorkerPaths(workerProject, "probe").PublicationRoot;
        var specs = new List<Spec>(); var immutable = new Dictionary<string, string>(StringComparer.Ordinal);
        string Physical(string logical)
        {
            var result = Path.GetFullPath(Path.Combine(project, logical.Replace('/', Path.DirectorySeparatorChar)));
            Need(result.StartsWith(project + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), "fixture_escape"); return result;
        }
        void Write(Spec spec)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Physical(spec.Path))!);
            File.WriteAllText(Physical(spec.Path), spec.Text, new UTF8Encoding(false));
            File.WriteAllText(Physical(spec.Path) + ".meta", "fileFormatVersion: 2\nguid: " + spec.Guid + "\nNativeFormatImporter:\n  externalObjects: {}\n", new UTF8Encoding(false));
        }
        void Add(Spec spec) { specs.Add(spec); Write(spec); }
        void Change(int index, Spec spec) { specs[index] = spec; Write(spec); }
        void Move(int index, string destination)
        {
            var before = specs[index]; Directory.CreateDirectory(Path.GetDirectoryName(Physical(destination))!);
            File.Move(Physical(before.Path), Physical(destination)); File.Move(Physical(before.Path) + ".meta", Physical(destination) + ".meta");
            specs[index] = before with { Path = destination };
        }
        void Delete(int index)
        {
            var spec = specs[index]; File.Delete(Physical(spec.Path)); File.Delete(Physical(spec.Path) + ".meta"); specs.RemoveAt(index);
        }
        byte[] Active() => File.ReadAllBytes(Path.Combine(publication, "active-generation.json"));
        void Immutable()
        {
            foreach (var pair in immutable) Need(Hash(File.ReadAllBytes(pair.Key)) == pair.Value, "immutable_generation_drift");
        }
        FormalBaseQueryEnvelope PageCall(string op, string? guid = null, string? cursor = null, int limit = 200, bool fresh = false) =>
            FormalBaseQueryCodec.Decode(FormalBasePageQueryService.Execute(RequestId, publication, Project, instance, Config,
                op, op == "search_base" ? Scope : null, null, guid, limit, cursor, fresh, new(token)), new(token));
        FormalBaseWirePage Page(FormalBaseQueryEnvelope value) { Need(value.Ok && value.Result is FormalBaseWirePage, "page_error:" + value.Error?.Code); return (FormalBaseWirePage)value.Result!; }
        void Error(FormalBaseQueryEnvelope value, string code) => Need(!value.Ok && value.Error?.Code == code, "expected_error:" + code);
        FormalBaseWirePage ExpectedPage(Built built, string operation, string? guid, FormalBaseWirePageItem[] items, bool? inBase) =>
            new("resdb-resource-base-page-v1", operation, "BaseOnly", "published", built.Request.Generation, Project, instance, Config,
                FormalBaseWireCoverage.From(built.Coverage), "stored_base_facts", operation == "search_base" ? Scope : null, null,
                guid, 200, items, items.Length, false, null, inBase, "not_observed");
        void Verify(Built built, string label)
        {
            var generation = built.Request.Generation;
            using var reader = FormalResourceBaseQuerySession.OpenActive(publication, Project, instance, Config, token);
            Need(reader.Generation == generation && reader.BuildEpoch == built.Request.FormalBase!.BuildEpoch, "read_identity:" + label);
            Equal(reader.ReadCoverage(token), built.Coverage, "coverage:" + label);
            var values = new List<FormalBaseResource>();
            foreach (var resource in built.Resources)
            {
                var expected = new FormalBaseResource(ResourceBaseStorageProfile.Formal, generation, resource.Identity,
                    new(resource.Identity, "Complete", true), resource.Facts, resource.Diagnostics, resource.Deferred);
                var actual = reader.GetBase(resource.Identity.ResourceGuid, token: token);
                Equal(actual, expected, "full_resource:" + label); values.Add(actual);
                var v2 = FormalBaseQueryCodec.Decode(FormalBaseQueryService.GetBase(RequestId, publication, Project, instance, Config,
                    resource.Identity.ResourceGuid, budget: new(token)), new(token));
                Need(v2.Ok, "get_v2:" + label);
                Equal((FormalBaseWireResource)v2.Result!, FormalBaseWireResource.From(expected, built.Coverage, Project, instance, Config), "full_v2:" + label);
                var outgoing = Page(PageCall("base_dependencies", resource.Identity.ResourceGuid));
                Equal(outgoing, ExpectedPage(built, "base_dependencies", resource.Identity.ResourceGuid,
                    new[] { new FormalBaseWirePageItem(FormalBaseWireIdentity.From(resource.Identity), ((FormalBaseWireResource)v2.Result!).Facts.Single()) }, true), "outgoing:" + label);
                Need(outgoing.Generation == generation && outgoing.TargetInBase == true && !outgoing.HasMore && outgoing.NextCursor == null, "outgoing_context:" + label);
            }
            var search = Page(PageCall("search_base"));
            var ordered = built.Resources.OrderBy(r => r.Identity.LogicalPath, StringComparer.Ordinal).ThenBy(r => r.Identity.ResourceGuid, StringComparer.Ordinal).ToArray();
            Equal(search, ExpectedPage(built, "search_base", null,
                ordered.Select(r => new FormalBaseWirePageItem(FormalBaseWireIdentity.From(r.Identity), null)).ToArray(), null), "search_items:" + label);
            Need(search.Generation == generation && !search.HasMore && search.NextCursor == null && search.ReturnedCount == ordered.Length && search.WatermarkState == "not_observed", "search_context:" + label);
            foreach (var target in new[] { new string('a',32), new string('b',32), new string('c',32), new string('d',32), new string('e',32) })
            {
                var incoming = Page(PageCall("base_references", target));
                var expected = values.SelectMany(v => FormalBaseWireResource.From(v, built.Coverage, Project, instance, Config).Facts
                    .Where(f => f.TargetGuid == target).Select(f => new FormalBaseWirePageItem(FormalBaseWireIdentity.From(v.Identity), f)))
                    .OrderBy(v => v.Identity.ResourceGuid, StringComparer.Ordinal).ThenBy(v => v.Fact!.Ordinal).ToArray();
                Equal(incoming, ExpectedPage(built, "base_references", target, expected,
                    built.Resources.Any(r => r.Identity.ResourceGuid == target)), "incoming:" + label + ":" + target);
                Need(incoming.Generation == generation && incoming.TargetInBase == built.Resources.Any(r => r.Identity.ResourceGuid == target) &&
                    !incoming.HasMore && incoming.NextCursor == null, "incoming_context:" + label);
            }
            foreach (var missing in new[] { new string('a',32), new string('b',32), new string('c',32), new string('e',32) }.Except(built.Resources.Select(r => r.Identity.ResourceGuid)))
            {
                Error(FormalBaseQueryCodec.Decode(FormalBaseQueryService.GetBase(RequestId, publication, Project, instance, Config, missing, budget: new(token)), new(token)), "resource_not_in_scope");
                Error(PageCall("base_dependencies", missing), "resource_not_in_scope");
            }
            Error(PageCall("search_base", fresh: true), "freshness_required");
            var status = FormalBaseQueryCodec.Decode(FormalBaseQueryService.Status(RequestId, publication, Project, instance, Config, new(token)), new(token));
            Need(status.Result is FormalBaseWireStatus { Available: true, WatermarkState: "not_observed" } s && s.Generation == generation, "status:" + label);
            Equal((FormalBaseWireStatus)status.Result!, new("resdb-resource-base-status-v1", "BaseOnly", Project, instance, Config, true,
                "base_available", new[] { "Material", "Animation" }, "published", generation, FormalBaseWireCoverage.From(built.Coverage), "not_observed"), "full_status:" + label);
            Save(label + "-read.json", new { coverage = reader.ReadCoverage(token), resources = values, search, status }); Immutable();
        }
        var count = 0;
        async Task<Built> Build(string label, string? failure = null, bool cancel = false, bool drift = false)
        {
            token.ThrowIfCancellationRequested(); var n = ++count; Need(n <= 24, "worker_count");
            var job = "refresh-" + n.ToString("D2"); var generation = Guid.NewGuid().ToString("D"); var epoch = Guid.NewGuid().ToString("D");
            var roots = ProductionSourceRootResolver.Resolve(project, new[] { Scope });
            var plan = new ManifestReconcilePlan(ManifestReconcileMode.Full, new[] { ManifestReconcileReason.ManualFull }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
            var manifest = ReconcileManifestStore.Publish(workerProject, Path.Combine(workerProject.ManifestJobsRoot, job), new(Config, roots.Select(r => r.Scope).ToArray()),
                ProductionManifestScanner.Enumerate(roots, new ProductionExcludeMatcher(new[] { Scope + "/skip" }), token, continueOnInvalidMeta: true),
                new(new ExternalSortOptions(16, 4, 262144)));
            var receipt = new IndexWorkerManifestReceipt(IndexWorkerManifestReceipt.ExpectedSchema, ManifestInvariant.ComputeScopeHash(manifest.Descriptor.Scope),
                ManifestReconcilePlanner.ComputePlanHash(plan), IndexWorkerProtocol.ComputeSha256(manifest.DescriptorPath), manifest.Descriptor.RecordCount, manifest.Descriptor.IndexedRecordCount, true, null);
            var limits = new IndexWorkerLimits(1,16,4,1,65536,16,65536,67108864,33554432,1073741824,0,0,30000,1073741824,1073741824,1073741824,60000,60000,0,50,5000,0);
            var request = new IndexWorkerRequest(IndexWorkerRequest.FormalSchema, job, generation, manifest.DescriptorPath, plan, receipt, roots.Select(r => r.Binding).ToArray(),
                IndexWorkerPreviewProfileComposer.Compose(IndexWorkerParallelSettingsDocument.CreateDefault(Project)), ProductionExecutionProfileSnapshot.CreatePoc(limits), true)
            {
                WorkerLaunchId = IndexWorkerProtocol.DeriveValidationLaunchId(job),
                FormalBase = new(Project, instance, Config, epoch, new[] { "Material", "Animation" }, new[] { Scope }, new[] { Scope + "/skip" }, receipt.DescriptorSha256, receipt.ScopeHash)
            };
            var resources = specs.Where(s => s.Path.StartsWith(Scope + "/", StringComparison.Ordinal)).Select(s => Expected(s, epoch)).OrderBy(r => r.Identity.ResourceGuid, StringComparer.Ordinal).ToArray();
            var coverage = new FormalBaseCoverage(new[] { "Material", "Animation" }, new[] { Scope }, new[] { Scope + "/skip" }, FormalBaseCoverage.HashStrings(new[] { Scope }, "formal-roots-v1"),
                FormalBaseCoverage.HashStrings(new[] { Scope + "/skip" }, "formal-exclusions-v1"), FormalBaseCoverage.HashStrings(resources.Select(r => string.Join("|", r.Identity.ResourceGuid, r.Identity.LogicalPath,
                    r.Identity.SourceHash, r.Identity.BuildEpoch, r.Identity.StrategyVersion, r.Identity.BaseSchemaVersion, r.Identity.EnrichmentSchemaVersion, r.Identity.ResourceType)), "formal-expected-v1"), resources.Length, resources.Length, 1, "not_observed");
            var worker = new IndexWorkerPaths(workerProject, job);
            var before = File.Exists(Path.Combine(publication, "active-generation.json")) ? Active() : null;
            if (cancel) { Directory.CreateDirectory(Path.GetDirectoryName(worker.CancelPath)!); File.WriteAllText(worker.CancelPath, "cancel\n"); }
            if (drift) File.AppendAllText(Physical(specs[0].Path), "# accepted-manifest drift\n");
            Save(label + "-oracle.json", new { request, resources, coverage });
            var result = await new IndexWorkerLauncher(workerProject, Env("RESDB_TASK189_PRODUCTION_DLL")).ExecuteAsync(request, token, launches.Add);
            Save(label + "-result.json", result); jobs.Add(new { label, request, result, worker_root = worker.WorkerRoot });
            Need(result.Schema == IndexWorkerResult.FormalSchema, "ordinary_worker_schema");
            var built = new Built(request, result, resources, coverage);
            if (failure == null && !cancel)
            {
                Need(result.Published && result.State == IndexWorkerTerminalState.Published && result.Generation == generation, "publish:" + label + ":" + result.FailureCode);
                Need(result.FormalBase != null, "formal_summary"); Equal(result.FormalBase!.Coverage, coverage, "worker_coverage:" + label);
                Verify(built, label);
                foreach (var file in Directory.GetFiles(Path.Combine(publication, "generations", generation), "*")) immutable[file] = Hash(File.ReadAllBytes(file));
            }
            else
            {
                Need(!result.Published && result.State == (cancel ? IndexWorkerTerminalState.Cancelled : IndexWorkerTerminalState.Failed), "terminal:" + label);
                Need(result.FailureCode == (cancel ? "cancelled" : failure), "failure_code:" + label + ":" + result.FailureCode);
                Need(before != null && before.SequenceEqual(Active()), "failed_active:" + label); Immutable();
            }
            return built;
        }
        try
        {
            File.WriteAllText(Physical(Scope + "/other.txt"), "outside supported types\n");
            File.WriteAllText(Physical(Scope + "/other.txt.meta"), "fileFormatVersion: 2\nguid: " + new string('f',32) + "\n");
            Directory.CreateDirectory(Physical(Scope + "/skip")); File.WriteAllText(Physical(Scope + "/skip/bad.mat"), "not yaml");
            File.WriteAllText(Physical(Scope + "/skip/bad.mat.meta"), "fileFormatVersion: 2\nguid: " + new string('9',32) + "\n");
            Add(new(Scope + "/a.mat", new string('a',32), new string('b',32)));
            Add(new(Scope + "/b.anim", new string('b',32), new string('d',32)));
            var baseline = await Build("01-baseline"); groups.Add("baseline_full_pipeline");
            var oldCursor = Page(PageCall("search_base", limit: 1)).NextCursor; Need(oldCursor != null, "baseline_cursor");
            using (var held = FormalResourceBaseQuerySession.OpenActive(publication, Project, instance, Config, token))
            {
                var heldValues = baseline.Resources.Select(r => held.GetBase(r.Identity.ResourceGuid, token: token)).ToArray();
                var material = specs[0]; var stamp = File.GetLastWriteTimeUtc(Physical(material.Path)); var length = new FileInfo(Physical(material.Path)).Length;
                Change(0, material with { Target = new string('c',32) }); File.SetLastWriteTimeUtc(Physical(material.Path), stamp);
                Need(new FileInfo(Physical(material.Path)).Length == length && File.GetLastWriteTimeUtc(Physical(material.Path)) == stamp, "same_fingerprint_fixture");
                var modified = await Build("02-material-modified");
                Need(modified.Resources[0].Identity.SourceHash != baseline.Resources[0].Identity.SourceHash, "same_stamp_content_hash");
                Equal(heldValues, baseline.Resources.Select(r => held.GetBase(r.Identity.ResourceGuid, token: token)).ToArray(), "held_old_full_payload");
                Need(held.Generation == baseline.Request.Generation, "held_old_generation");
                Error(PageCall("search_base", cursor: oldCursor, limit: 1), "generation_changed");
            }
            groups.Add("material_same_stamp_change_held_reader_cursor");
            Change(1, specs[1] with { Target = new string('a',32) }); await Build("03-animation-modified"); groups.Add("animation_change");
            Add(new(Scope + "/c.mat", new string('c',32), new string('a',32))); await Build("04-added");
            Move(2, Scope + "/moved/c.mat"); await Build("05-moved");
            Move(2, "Assets/Outside/c.mat"); await Build("06-out-of-scope");
            Move(2, Scope + "/returned.mat"); await Build("07-returned"); groups.Add("add_move_scope_roundtrip");
            Change(2, specs[2] with { Guid = new string('e',32) }); await Build("08-guid-replaced"); groups.Add("guid_replacement");
            Delete(0); await Build("09-source-target-deleted"); groups.Add("deleted_source_surviving_unresolved_incoming");
            var last = await Build("10-unchanged"); groups.Add("unchanged_no_duplicate_facts");
            // Failed candidates do not replace or mutate the last complete generation.
            var good = specs[0]; File.WriteAllText(Physical(good.Path), "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!74 &7400000\nAnimationClip:\n  broken: [\n");
            await Build("11-bad-yaml", "formal_base_provider_invalid"); Write(good);
            await Build("12-cancel", cancel: true);
            await Build("13-manifest-drift", "manifest_source_drift", drift: true); Write(good);
            File.WriteAllText(Physical(good.Path), good.Text + "#" + new string('x', 1048576));
            await Build("13b-input-budget", "formal_base_input_limit"); Write(good);
            Add(new(Scope + "/duplicate.mat", specs[1].Guid, new string('d',32)));
            var duplicateBefore = Active(); var duplicateRejected = false;
            try { await Build("14-duplicate"); } catch (ProjectServiceContractException e) when (e.Code == "manifest_duplicate_guid") { duplicateRejected = true; Save("14-duplicate-error.json", new { e.Code, e.Message }); }
            Need(duplicateRejected && duplicateBefore.SequenceEqual(Active()), "duplicate_rejected"); Delete(specs.Count - 1);
            Verify(last, "after-failed-candidates"); groups.Add("candidate_failure_cancel_drift_duplicate_preserves_active");
            foreach (var point in Enum.GetValues<PublicationFailurePoint>())
            {
                var before = Active(); var injected = false;
                using var store = FormalBaseSnapshotStore.OpenReadOnly(Path.Combine(publication, "generations", last.Request.Generation, "resdb.sqlite"), token);
                try { new ImmutableGenerationPublisher(workerProject.RunRoot, publication, new Fault(point)).PublishFormalBase(store, Guid.NewGuid().ToString("D"), token); }
                catch (InjectedPublicationException e) when (e.Point == point) { injected = true; }
                Need(injected && before.SequenceEqual(Active()), "publication_fault:" + point); Immutable();
                Save("fault-" + point + ".json", new { injected, active_sha256 = Hash(Active()) });
            }
            groups.Add("four_pre_pointer_publication_faults");
            while (specs.Count > 1) Delete(0);
            await Build("15-last-resource"); Delete(0);
            var empty = await Build("16-empty-after-delete"); Need(empty.Resources.Length == 0, "empty_oracle");
            await Build("17-empty-repeat"); groups.Add("last_delete_empty_publication_and_repeat");
            Need(launches.Count == count - 1 && launches.Count <= 24, "launch_count");
            Save("jobs.json", jobs); Save("launches.json", launches);
            Save("receipt.json", new { status = "PASS", run_id = Path.GetFileName(paths.RunRoot), groups, passed = groups.Count,
                actual_workers = launches.Count, source_scanner = "ProductionManifestScanner", worker_binary_sha256 = IndexWorkerProtocol.ComputeSha256(Env("RESDB_TASK189_PRODUCTION_DLL")),
                real_sample_reads = 0, queue_acknowledgements = 0, freshness_enabled = false,
                source_snapshot_sha256 = Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"), harness_build_sha256 = Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256") });
            return 0;
        }
        catch (Exception error) { Save("STOP.json", new { status = "STOP", error = error.ToString(), groups, jobs, launches }); throw; }
    }
    private sealed class Fault(PublicationFailurePoint selected) : IPublicationFailureInjector
    { public void Hit(PublicationFailurePoint point) { if (point == selected) throw new InjectedPublicationException(point); } }
}
#endif
