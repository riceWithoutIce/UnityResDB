#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Text.Json;

namespace Rice.UnityResDB.ProjectService;

internal static partial class StartupPrefixDiagnosticsContractTests
{
    internal static readonly AsyncLocal<Func<string, long, string?>?> SceneTimeoutAfterProvider = new();
    public static int Run(ProjectServicePaths parent)
    {
        var tests = new (string Name, Action Body)[]
        {
            ("default_off_and_real_startup_manifest_route_binding", () => Integration(parent)),
            ("bounded_partial_aggregate_cpu_semantics", () => Aggregation(parent)),
            ("slow_writer_actual_callback_lock_attribution", () => SlowWriter(parent)),
            ("status_callback_failure_and_partial_replace_cleanup", () => StatusFailure(parent)),
            ("cancelled_terminal_binding_and_order", () => Cancelled(parent)),
            ("receipt_failure_preserves_success_cleanup", () => ReceiptFailure(parent)),
            ("production_collection_groups_off_on_reads_exclusions", () => CollectionParity(parent)),
            ("collection_interruption_partial_and_lease_cleanup", () => CollectionInterrupted(parent)),
            ("collection_diagnostic_fault_preserves_result_and_primary_error", () => CollectionFault(parent)),
            ("same_point_traversal_partial_bounds_and_faults", () => Traversal(parent)),
            ("allowed_scene_local_timeout_facts_partial", () => SceneTimeout(parent,"local")),
            ("allowed_scene_provider_timeout_facts_partial", () => SceneTimeout(parent,"provider")),
            ("scene_success_facts_complete", () => SceneTimeout(parent,"success")),
            ("resource_samples_bounded_deterministic_and_committed_only", () => ResourceSamples(parent)),
            ("provider_attribution_off_on_facts_errors_and_event_counts", ProviderAttribution),
            ("resource_cost_boundaries_are_attempt_local_nested_and_opt_in", ResourceCostBoundaries)
        };
        var passed = 0;
        foreach (var test in tests)
        {
            try { test.Body(); Console.WriteLine("Startup diagnostics " + test.Name + ": PASS"); passed++; }
            catch (Exception error) { Console.Error.WriteLine(test.Name + ": " + error); break; }
        }
        Console.WriteLine($"Focused startup diagnostics fixtures: {passed}/{tests.Length}");
        return passed == tests.Length ? 0 : 1;
    }
    private sealed class OptIn : IDisposable
    {
        private readonly string? previous = Environment.GetEnvironmentVariable("RESDB_STARTUP_PREFIX_DIAGNOSTICS");
        public OptIn(bool enabled) => Environment.SetEnvironmentVariable("RESDB_STARTUP_PREFIX_DIAGNOSTICS", enabled ? "1" : null);
        public void Dispose() => Environment.SetEnvironmentVariable("RESDB_STARTUP_PREFIX_DIAGNOSTICS", previous);
    }
    private static SourceEpochWorkerFastHandoff Handoff(FullRebuildV2ActivationContractTests.ActivationHarness fixture) =>
        fixture.WriteHandoff(Guid.NewGuid().ToString("D"), SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
    private static StartupPrefixDiagnostics Create(FullRebuildV2ActivationContractTests.ActivationHarness fixture,
        SourceEpochWorkerFastHandoff handoff)
    {
        var worker = new SourceEpochWorkerPaths(fixture.Paths, handoff.JobId);
        var diagnostics = StartupPrefixDiagnostics.TryCreate(handoff.JobId, handoff.WorkerLaunchId,
            IndexWorkerProtocol.ComputeSha256(worker.HandoffPath),
            new IndexWorkerPaths(fixture.Paths, handoff.JobId).StartupPrefixDiagnosticsPath)!;
        Require(diagnostics != null, "Opt-in was not admitted.");
        diagnostics!.Bind(handoff); return diagnostics;
    }
    private static StartupPrefixDiagnosticsReceipt Read(FullRebuildV2ActivationContractTests.ActivationHarness fixture,
        SourceEpochWorkerFastHandoff handoff) => JsonSerializer.Deserialize<StartupPrefixDiagnosticsReceipt>(
            File.ReadAllBytes(new IndexWorkerPaths(fixture.Paths, handoff.JobId).StartupPrefixDiagnosticsPath),
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower })!;
    internal static int RunPreparationIntegration(ProjectServicePaths parent)
    {
        Integration(parent);
        return 0;
    }
    private static void Integration(ProjectServicePaths parent)
    {
        foreach (var enabled in new[] { false, true })
        {
            using var opt = new OptIn(enabled);
            using var fixture = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "sd-" + enabled);
            fixture.AddDuplicateEvidenceProjectionInput();
            var handoff = Handoff(fixture);
            var paths = new IndexWorkerPaths(fixture.Paths, handoff.JobId);
            if (!enabled) Require(StartupPrefixDiagnostics.TryCreate(handoff.JobId, handoff.WorkerLaunchId,
                new string('a', 64), paths.StartupPrefixDiagnosticsPath) == null, "Default-off created diagnostics.");
            var code = FastFullRebuildWorkerProcess.RunAsync(fixture.Paths,
                new SourceEpochWorkerPaths(fixture.Paths, handoff.JobId).HandoffPath).GetAwaiter().GetResult();
            var result = IndexWorkerProtocol.ReadFastResult(fixture.Paths,
                new SourceEpochWorkerPaths(fixture.Paths, handoff.JobId).ResultPath, handoff);
            Require(code == 0 && result.Published && result.ProcessedRecords == 3,
                "Generated real production route changed result or processed records.");
            Require(File.Exists(paths.StartupPrefixDiagnosticsPath) == enabled,
                "Receipt existence disagreed with explicit opt-in: " + enabled);
            if (!enabled) continue;
            var receipt = Read(fixture, handoff);
            var resource = receipt.ResourceSamples.Single();
            Require(resource.LogicalPath == "Assets/DiagnosticsDuplicate.prefab" &&
                resource.Owner == IndexWorkerProductionRouteOwners.OrdinaryYaml && resource.Extension == ".prefab" &&
                resource.SourceBytes == new FileInfo(Path.Combine(fixture.ProjectRoot, resource.LogicalPath)).Length &&
                resource.SourceReadBytes == resource.SourceBytes && resource.Facts == 2 &&
                resource.ParserEventCount > 0 && resource.ScalarCount > 0 && resource.DocumentCount > 0 &&
                resource.ClassIds.Count > 0 && resource.ProviderCoreMicroseconds > 0 &&
                resource.IdentityMetaFinalizationMicroseconds > 0 && resource.InclusiveMicroseconds > 0,
                "Bound production resource sample lost source/read/fact/parser/class/cost identity.");
            Require(!receipt.SnapshotInvalid() && receipt.HandoffSha256 == IndexWorkerProtocol.ComputeSha256(
                new SourceEpochWorkerPaths(fixture.Paths, handoff.JobId).HandoffPath) &&
                receipt.ResultSha256 == IndexWorkerProtocol.ComputeSha256(
                    new SourceEpochWorkerPaths(fixture.Paths, handoff.JobId).ResultPath) &&
                receipt.ScopeSha256 == handoff.ScopeSha256 && receipt.ConfigurationSha256 == handoff.ConfigurationSha256 &&
                receipt.ExecutionProfileIdentity == handoff.ExecutionProfileIdentity && receipt.InventoryIdentity != null &&
                receipt.BinarySha256.Length == 64 && receipt.SourceSnapshotSha256.Length == 64,
                "Receipt lost source/binary/request/result/config/profile/scope binding.");
            foreach (var name in new[] { "inventory.capture", "inventory.enumerate", "inventory.sort",
                "inventory.presence", "inventory.identity_capture", "proof.configuration_fence",
                "proof.initial_inventory", "manifest.publish_inclusive", "status.write.flush", "status.snapshot" })
                Require(receipt.Spans.Any(v => v.Name == name && v.Count > 0 && v.CompletedCount == v.Count),
                    "Real startup integration missing " + name);
            Require(receipt.Milestones.Any(v => v.Name == "first_ordinary_provider_completed" &&
                v.Capacity != null && v.QueueWaitCount.HasValue) && receipt.ManifestPreparation != null &&
                receipt.Spans.Any(v => v.Name == "manifest.observed_bytes.meta" && v.Bytes > 0) &&
                receipt.Spans.Any(v => v.Name.StartsWith("manifest.classification.", StringComparison.Ordinal)),
                "Manifest/provider/queue observations were not on the actual production route.");
            Require(receipt.Spans.Single(v => v.Name == "inventory.identity_capture").CpuMicroseconds == null,
                "Per-file identity work sampled process CPU.");
            Require(receipt.CollectionCost is { Coverage: "inventory_parallel_collection_exhausted",
                EnteredEntries: 3, CompletedEntries: 3, Records: 3, ExcludedEntries: 0,
                IncompleteGroupScopes: 0, UnattributedResidualTicks: null } &&
                receipt.PreparationConcurrency is { Width: 2, Started: 3, Finished: 3, Accepted: 3, Unaccepted: 0 } work && !work.Invalid(),
                "Real production collection lost total/residual/entry coverage.");
            Require(receipt.CollectionDetail is { FingerprintCalls: > 0, PrefixBytes: > 0,
                AttributeSuccess: > 0, SourceRecordUnassignedClassifyRecordTicks: >= 0,
                MetaAcquisitionUnassignedTicks: >= 0 } && receipt.DiagnosticUpdateTicks > 0 &&
                receipt.TraversalSamples.Count >= 2 && receipt.TraversalSamples.Last() is
                    { Processed: 3, Total: 3, Lifecycle: "complete", Inflight: 0, Uncommitted: 0 } final &&
                final.Routes.Sum(v => v.Completed) == 3 && final.Routes.Sum(v => v.SourceReadBytes) > 0 &&
                final.Routes.Sum(v => v.Facts) > 0 && final.Routes.All(v => !v.FactsPartial),
                "Preparation detail or production completed-work snapshots lost actual route work.");
            foreach (var name in CollectionGroups)
                Require(receipt.Spans.Any(v => v.Name == name && v.Count > 0 && v.CpuMicroseconds == null &&
                    v.CompletedCount == v.Count), "Real production collection missing group " + name);
        }
    }
    private static readonly string[] CollectionGroups = {
        "collection.cost.path_enumeration", "collection.cost.outer_checks", "collection.cost.meta_acquisition",
        "collection.cost.meta_decode_parse", "collection.cost.meta_final_identity",
        "collection.cost.meta_projection_hash", "collection.cost.source_record" };
    private sealed class CollectionInput
    {
        private readonly string root;
        public ProductionSourceRoot Root { get; }
        public ProductionExcludeMatcher Matcher { get; } = new(Array.Empty<string>());
        public CollectionInput(ProjectServicePaths parent, string name)
        {
            root = parent.CreateCaseRoot("collection-diagnostic-" + name); Directory.CreateDirectory(root);
            var stamp = new string('b', 64);
            Root = new(new("Assets", ManifestRootKind.Assets, stamp),
                new("Assets", root, ManifestRootKind.Assets, stamp, SyntheticFixture: true));
        }
        public string Physical(string name) => Path.Combine(root, name);
        public void Add(string name, int id)
        {
            File.WriteAllText(Physical(name), "source");
            File.WriteAllText(Physical(name + ".meta"), "fileFormatVersion: 2\nguid: " + id.ToString("x32") + "\n");
        }
        public SourceEpochInventoryCapture Capture() => new SourceEpochProductionInventory(new[] { Root }, Matcher,
            NullSourceEpochProductionObserver.Instance).CaptureAsync(SourceEpochKernel.FreezeBindingForIntegration(
                new(new[] { "Assets" }, Array.Empty<string>(), SourceEpochPathComparison.OrdinalIgnoreCase,
                    "coverage_policy", "coverage_profile", new string('a', 64))), CancellationToken.None).AsTask().GetAwaiter().GetResult();
        public ManifestRecord[] Scan(SourceEpochInventoryCapture inventory, StartupPrefixDiagnostics? diagnostics,
            Action<ProductionManifestReadObservation>? observer = null, CancellationToken token = default) =>
            ProductionManifestScanner.EnumerateFromInventory(inventory.Entries, new[] { Root }, Matcher, token,
                observer, diagnostics: diagnostics).ToArray();
    }
    private static void CollectionParity(ProjectServicePaths parent)
    {
        using var opt = new OptIn(true);
        using var fixture = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "sd-collection");
        using var diagnostics = Create(fixture, Handoff(fixture));
        var input = new CollectionInput(fixture.Paths, "parity");
        input.Add("One.cs", 1); input.Add("Two.asset", 2); input.Add("Missing.cs", 3);
        File.Delete(input.Physical("Missing.cs.meta"));
        input.Add("Conflict.asset", 4);
        File.WriteAllText(input.Physical("Conflict.asset.meta"), "<<<<<<< ours\nguid: " + 4.ToString("x32") +
            "\n=======\nguid: " + 5.ToString("x32") + "\n>>>>>>> theirs\n");
        input.Add("Overflow.asset", 6);
        File.WriteAllText(input.Physical("Overflow.asset.meta"), "fileFormatVersion: 2\nguid: " + 6.ToString("x32") +
            "\nNativeFormatImporter:\n  externalObjects:\n" +
            string.Concat(Enumerable.Range(0, ManifestMetaProjection.MaximumExternalObjects + 1).Select(i =>
                "  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: Entry" + i +
                "\n    second: {fileID: 2100000, guid: " + 90.ToString("x32") + ", type: 2}\n")));
        input.Add("Orphan.cs", 7); File.Delete(input.Physical("Orphan.cs"));
        var inventory = input.Capture();
        var offReads = new List<ProductionManifestReadObservation>(); var onReads = new List<ProductionManifestReadObservation>();
        var opens = 0; var borrowed = 0;
        PreparationWriterHarnessControl.MetaAcquisition.Value = (_, _) => opens++;
        PreparationWriterHarnessControl.MetaContentStreamAcquired.Value = (_, _, _) => borrowed++;
        ManifestRecord[] off, on;
        try
        {
            off = input.Scan(inventory, null, offReads.Add);
            var offOpens = opens; var offBorrowed = borrowed;
            on = input.Scan(inventory, diagnostics, onReads.Add);
            Require(opens == 2 * offOpens && borrowed == 2 * offBorrowed && offOpens == 5 && offBorrowed == 5,
                "Diagnostics changed meta lease/open/read acquisition counts.");
        }
        finally
        {
            PreparationWriterHarnessControl.MetaAcquisition.Value = null;
            PreparationWriterHarnessControl.MetaContentStreamAcquired.Value = null;
        }
        Require(JsonSerializer.Serialize(off) == JsonSerializer.Serialize(on) && off.Length == 3 &&
            offReads.SequenceEqual(onReads) && offReads.Count(v => v.ContentKind == "meta") == 5,
            "Off/on changed manifest, exclusions, fingerprints/projection or observed read bytes.");
        var receipt = diagnostics.Snapshot(SourceEpochOutcome.Cancelled, "fixture", 0, 0);
        Require(receipt.CollectionDetail is { YamlPrefixEntries: 1, NonPrefixEntries: 1,
            FingerprintCalls: 16, PrefixOpenCalls: 1, PrefixReadCalls: 1, PrefixBytes: 6,
            AttributeMissing: > 0, FileExistsCalls: > 0, DirectoryExistsCalls: > 0 } &&
            receipt.CollectionDetail.AttributeAccessSecurity == 0 && receipt.CollectionDetail.ReparseCompatibility == 0,
            "Nested preparation counters do not match the generated work or compatibility fallbacks.");
        var summary = StartupPrefixCollectionCost.Create(receipt);
        Require(summary is { EnteredEntries: 6, CompletedEntries: 6, Records: 3, ExcludedEntries: 3,
            IncompleteGroupScopes: 0, AuthoritativeCollectionTicks: null, Coverage: "partial_inventory_collection" } &&
            receipt.Spans.Single(v => v.Name == "collection.cost.meta_acquisition").Count == 5 &&
            receipt.Spans.Single(v => v.Name == "collection.cost.meta_final_identity").Count == 3 &&
            receipt.Spans.Where(v => v.Name.StartsWith("collection.cost.", StringComparison.Ordinal)).All(v => v.CpuMicroseconds == null),
            "Policy exclusions or orphan short path fabricated full measurement or downstream work.");
    }
    private static void CollectionInterrupted(ProjectServicePaths parent)
    {
        foreach (var mode in new[] { "cancel", "io", "parse" })
        {
            using var opt = new OptIn(true);
            using var fixture = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "sd-partial-" + mode);
            using var diagnostics = Create(fixture, Handoff(fixture));
            var input = new CollectionInput(fixture.Paths, mode); input.Add("One.cs", 1);
            if (mode == "parse") File.WriteAllText(input.Physical("One.cs.meta"), "guid: invalid\n");
            var inventory = input.Capture(); using var cancellation = new CancellationTokenSource();
            FileStream? stream = null;
            PreparationWriterHarnessControl.MetaAcquisition.Value = (_, lease) =>
            {
                stream = lease!.ContentStream;
                if (mode == "cancel") cancellation.Cancel();
                if (mode == "io") throw new IOException("collection-primary-io");
            };
            var expected = false;
            try { input.Scan(inventory, diagnostics, token: cancellation.Token); }
            catch (OperationCanceledException) when (mode == "cancel") { expected = true; }
            catch (IOException error) when (mode == "io" && error.Message == "collection-primary-io") { expected = true; }
            catch (ProjectServiceContractException) when (mode == "parse") { expected = true; }
            finally { PreparationWriterHarnessControl.MetaAcquisition.Value = null; }
            var snapshot = diagnostics.Snapshot(SourceEpochOutcome.Cancelled, "original", 0, 0);
            var summary = StartupPrefixCollectionCost.Create(snapshot);
            Require(expected && stream != null && !stream.CanRead && summary.CompletedEntries == 0 &&
                summary.EnteredEntries == 1 && summary.Coverage == "partial_inventory_collection" &&
                !snapshot.Spans.Any(v => v.Name == "collection.inventory_scan.exhausted") &&
                !snapshot.Spans.Any(v => v.Name == "collection.cost.meta_final_identity"),
                "Interrupted collection lost original error, lease cleanup or partial coverage.");
            Require(snapshot.Spans.Single(v => v.Name == "collection.cost.meta_acquisition").CompletedCount == (mode == "parse" ? 1 : 0),
                "Failed acquisition fabricated completion.");
            if (mode == "parse") Require(snapshot.Spans.Single(v => v.Name == "collection.cost.meta_decode_parse").CompletedCount == 1,
                "Returned parse rejection was confused with an uncompleted diagnostic boundary.");
        }
    }
    private static void CollectionFault(ProjectServicePaths parent)
    {
        foreach (var failProduct in new[] { false, true })
        {
            using var opt = new OptIn(true);
            using var fixture = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "sd-fault-" + failProduct);
            using var diagnostics = Create(fixture, Handoff(fixture));
            var input = new CollectionInput(fixture.Paths, "fault"); input.Add("One.cs", 1);
            var inventory = input.Capture(); FileStream? stream = null;
            PreparationWriterHarnessControl.MetaAcquisition.Value = (_, lease) =>
            { stream = lease!.ContentStream; if (failProduct) throw new IOException("original-acquisition-error"); };
            // Permit scope creation but throw in aggregation/disposal, as well as
            // for the event counters. This exercises the cleanup-unwind path.
            var calls = new Dictionary<string, int>();
            StartupPrefixDiagnostics.ObservationFaultForTest = name =>
            {
                calls.TryGetValue(name, out var count); calls[name] = count + 1;
                if (!name.StartsWith("collection.cost.", StringComparison.Ordinal) || count % 2 == 1)
                    throw new InvalidOperationException("secondary-diagnostic-failure");
            };
            var original = false;
            try { var records = input.Scan(inventory, diagnostics); Require(!failProduct && records.Length == 1, "Diagnostic fault changed success."); }
            catch (IOException error) when (failProduct && error.Message == "original-acquisition-error") { original = true; }
            finally { StartupPrefixDiagnostics.ObservationFaultForTest = null; PreparationWriterHarnessControl.MetaAcquisition.Value = null; }
            Require((!failProduct || original) && stream != null && !stream.CanRead &&
                diagnostics.Snapshot(SourceEpochOutcome.Failed, "fixture", 0, 0).DroppedObservations > 0,
                "Diagnostic fault masked the primary error, leaked a lease or claimed complete observations.");
        }
    }
    private static void Traversal(ProjectServicePaths parent)
    {
        using var opt = new OptIn(true);
        using var fixture = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "sd-traversal");
        using var diagnostics = Create(fixture, Handoff(fixture));
        var input = new CollectionInput(fixture.Paths, "traversal"); input.Add("One.cs",1);
        var record=input.Scan(input.Capture(),null).Single();
        var first=diagnostics.BeginTraversalRoute(record,IndexWorkerProductionRouteOwners.IdentityOnly)!;
        var second=diagnostics.BeginTraversalRoute(record,IndexWorkerProductionRouteOwners.OrdinaryYaml)!;
        first.Attempts=2; first.Facts=7; first.ReadBytes=13; first.ExecutionMicroseconds=17; first.ElapsedTicks=19;
        diagnostics.FinishTraversalRoute(first,true);
        diagnostics.CommitTraversalProgress(1,3,first);
        var sample=diagnostics.Snapshot(SourceEpochOutcome.Cancelled,"fixture",1,3).TraversalSamples.Single();
        Require(sample is {Processed:1,Inflight:1,Uncommitted:0,Lifecycle:"inflight"} && sample.Routes.Single() is
            {Completed:1,ProviderAttempts:2,Facts:7,SourceReadBytes:13,ProviderExecutionMicroseconds:17,InclusiveTicks:19},
            "Concurrent inflight work leaked into committed progress bundle.");
        diagnostics.FinishTraversalRoute(second,false);
        diagnostics.CommitTraversalProgress(2,3,null); // excluded/non-indexed record has no route bundle
        for(var i=0;i<100;i++) diagnostics.SampleTraversalForTest();
        var bounded=diagnostics.Snapshot(SourceEpochOutcome.Cancelled,"fixture",2,3);
        Require(bounded.TraversalSamples.Count==StartupPrefixDiagnostics.MaximumTraversalSamples-1 &&
            bounded.TraversalTruncated && bounded.TraversalSamples.All(v=>!v.Invalid()) &&
            bounded.TraversalSamples.Last().Routes.Sum(v=>v.Completed)==1,
            "Fixed-capacity sampling grew or invented completed routes for excluded work.");
        var prior=bounded.DroppedObservations;
        diagnostics.CommitTraversalProgress(-1,3,null);
        diagnostics.AddPreparation(new(PrefixBytes:-1));
        StartupPrefixDiagnostics.ObservationFaultForTest = name => { if(name=="traversal.commit" || name=="collection.detail") throw new IOException("secondary"); };
        try { diagnostics.CommitTraversalProgress(3,3,null); diagnostics.AddPreparation(new(PrefixBytes:1)); }
        finally { StartupPrefixDiagnostics.ObservationFaultForTest=null; }
        var failed=diagnostics.Snapshot(SourceEpochOutcome.Cancelled,"original",2,3);
        Require(failed.DroppedObservations>=prior+4 && failed.TerminalReason=="original" &&
            (failed with { TraversalSamples=new[] { sample with { Processed=-1 } } }).SnapshotInvalid(),
            "Malformed/faulting diagnostic updates escaped or invalid receipt was admitted.");
    }
    private static void SceneTimeout(ProjectServicePaths parent, string mode)
    {
        using var opt = new OptIn(true);
        using var fixture = new FullRebuildV2ActivationContractTests.ActivationHarness(parent,"sd-timeout-"+mode);
        fixture.AddDuplicateEvidenceProjectionInput();
        var assets=Path.Combine(fixture.ProjectRoot,"Assets");
        File.Move(Path.Combine(assets,"DiagnosticsDuplicate.prefab"),Path.Combine(assets,"DiagnosticsDuplicate.unity"));
        File.Move(Path.Combine(assets,"DiagnosticsDuplicate.prefab.meta"),Path.Combine(assets,"DiagnosticsDuplicate.unity.meta"));
        var profile=ProductionIndexJob.ObserveExecutionProfile(fixture.Paths);
        var handoff=fixture.WriteHandoff(Guid.NewGuid().ToString("D"),
            SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity,
            ProductionExecutionProfileSnapshot.CreatePoc(profile.Limits with {YamlFileTimeoutMilliseconds=60000}));
        long emitted=-1; var hooks=0;
        SceneTimeoutAfterProvider.Value=(path,facts)=>
        {
            if (!path.EndsWith(".unity",StringComparison.Ordinal)) return null;
            emitted=facts; hooks++;
            return mode=="success" ? null : mode;
        };
        int code;
        try { code=FastFullRebuildWorkerProcess.RunAsync(fixture.Paths,
            new SourceEpochWorkerPaths(fixture.Paths,handoff.JobId).HandoffPath).GetAwaiter().GetResult(); }
        finally { SceneTimeoutAfterProvider.Value=null; }
        var result=IndexWorkerProtocol.ReadFastResult(fixture.Paths,
            new SourceEpochWorkerPaths(fixture.Paths,handoff.JobId).ResultPath,handoff);
        var expectedPublished = mode == "success";
        var expectedCode = expectedPublished ? 0 : 1;
        Require(code == expectedCode && result.Published == expectedPublished &&
            result.ProcessedRecords == 3 && emitted == 2 && hooks == 1 &&
            (expectedPublished || result.Reason == "source_epoch_candidate_invalid"),
            "Generated scene did not preserve the existing publication policy after the selected timeout/success branch: " + mode +
            "; code=" + code + " reason=" + result.Reason + " emitted=" + emitted + " hooks=" + hooks);
        var receipt=Read(fixture,handoff);
        var final=receipt.TraversalSamples.Last();
        var ordinary=final.Routes.Single(v=>v.Owner==IndexWorkerProductionRouteOwners.OrdinaryYaml);
        Require(!receipt.SnapshotInvalid() && final is {Processed:3,Total:3,Lifecycle:"complete",Inflight:0,Uncommitted:0} &&
            ordinary.Completed==1 && ordinary.FactsPartial==(mode!="success") &&
            (mode=="success" ? ordinary.Facts==emitted : ordinary.Facts<emitted),
            "Allowed scene timeout omitted emitted facts without partial coverage, or adjacent success became partial: "+mode);
        Console.WriteLine("Scene diagnostic branch "+mode+": emitted_yaml_facts="+emitted+
            "; observed_facts="+ordinary.Facts+"; facts_partial="+ordinary.FactsPartial+"; published="+result.Published);
    }
    private static void Aggregation(ProjectServicePaths parent)
    {
        using var opt = new OptIn(true);
        using var fixture = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "sd-agg");
        var handoff = Handoff(fixture);
        using var diagnostics = Create(fixture, handoff);
        using (diagnostics.Measure("interrupted", cpu: false)) { }
        for (var i = 0; i < 200; i++) { diagnostics.AddSpan("bounded." + i, 1); diagnostics.RecordMilestone("bounded." + i); }
        var snapshot = diagnostics.Snapshot(SourceEpochOutcome.Cancelled, "original-cancel", 2, 3);
        Require(snapshot.Spans.Count == StartupPrefixDiagnostics.MaximumSpans &&
            snapshot.Milestones.Count == StartupPrefixDiagnostics.MaximumMilestones && snapshot.DroppedObservations > 0 &&
            snapshot.ObservationCompleteness == "partial" && !snapshot.SnapshotInvalid(), "Aggregation was unbounded or fabricated complete evidence.");
        var partial = snapshot.Spans.Single(v => v.Name == "interrupted");
        Require(partial.CompletedCount == 0 && partial.Count == 1 && partial.CpuMicroseconds == null,
            "Partial elapsed or missing CPU semantics were lost.");
    }
    private static void SlowWriter(ProjectServicePaths parent)
    {
        using var opt = new OptIn(true);
        using var fixture = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "sd-lock");
        using var diagnostics = Create(fixture, Handoff(fixture));
        using var held = new ManualResetEventSlim(); using var release = new ManualResetEventSlim();
        using var waiter = new ManualResetEventSlim();
        var first = 0;
        var progress = new FastFullRebuildProgressObserver(_ =>
        { if (Interlocked.Increment(ref first) == 1) { held.Set(); Require(release.Wait(5000), "Writer release missing."); } }, diagnostics);
        var writer = Task.Run(() => progress.Observe(SourceEpochProductionPhases.CandidateValidation));
        Require(held.Wait(5000), "Writer did not acquire progress lock.");
        var heartbeat = Task.Run(() => { waiter.Set(); progress.PublishHeartbeat(); });
        Require(waiter.Wait(5000), "Waiter was not scheduled.");
        Thread.Sleep(75); release.Set(); Task.WaitAll(writer, heartbeat);
        var snapshot = diagnostics.Snapshot(SourceEpochOutcome.Failed, "fixture", 0, 0);
        Require(snapshot.Spans.Single(v => v.Name == "status.lock_wait.heartbeat").ElapsedMicroseconds >= 25000 &&
            snapshot.Spans.Any(v => v.Name == "status.lock_wait.phase"), "Blocked callback was attributed to the wrong lock kind.");
        CandidateTailRecoveryContractTests.DurablePhaseAndAck(parent);
    }
    private static void StatusFailure(ProjectServicePaths parent)
    {
        using var fixture = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "sd-status");
        var handoff = Handoff(fixture); using var process = Process.GetCurrentProcess();
        var path = new IndexWorkerPaths(fixture.Paths, handoff.JobId).StatusPath;
        var status = new IndexWorkerStatus(IndexWorkerStatus.ExpectedSchema, handoff.JobId, handoff.WorkerLaunchId,
            process.Id, process.StartTime.ToUniversalTime().Ticks, "fixture", 1, DateTimeOffset.UtcNow, 0, 0, false);
        IndexWorkerProtocol.WriteStatus(fixture.Paths, path, status, _ => throw new IOException("observer-only"));
        Require(IndexWorkerProtocol.ReadStatus(fixture.Paths, path).HeartbeatSequence == 1,
            "Timing callback failed an otherwise durable status.");
        StartupPrefixStatusWriteTiming? timing = null;
        using (var held = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            try { IndexWorkerProtocol.WriteStatus(fixture.Paths, path, status with { HeartbeatSequence = 2 }, value => { timing = value; throw new Exception("secondary"); });
                throw new InvalidOperationException("Expected locked Replace failure."); }
            catch (IOException) { }
        }
        Require(timing is { Serialized: true, Flushed: true, CommitEntered: true, Committed: false, ReplaceTicks: > 0 } &&
            IndexWorkerProtocol.ReadStatus(fixture.Paths, path).HeartbeatSequence == 1 &&
            Directory.GetFiles(Path.GetDirectoryName(path)!, "*.tmp").Length == 0,
            "Failed Replace lost partial duration, masked initiating I/O or skipped cleanup.");
    }
    private static void Cancelled(ProjectServicePaths parent)
    {
        using var opt = new OptIn(true);
        using var fixture = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "sd-cancel");
        var handoff = Handoff(fixture); var worker = new SourceEpochWorkerPaths(fixture.Paths, handoff.JobId);
        var cancelPath = new IndexWorkerPaths(fixture.Paths, handoff.JobId).CancelPath;
        Directory.CreateDirectory(Path.GetDirectoryName(cancelPath)!);
        File.WriteAllText(cancelPath, "cancel");
        var code = FastFullRebuildWorkerProcess.RunAsync(fixture.Paths, worker.HandoffPath).GetAwaiter().GetResult();
        var result = IndexWorkerProtocol.ReadFastResult(fixture.Paths, worker.ResultPath, handoff);
        var receipt = Read(fixture, handoff);
        Require(code == 2 && result.Outcome == SourceEpochOutcome.Cancelled && !result.Published &&
            result.FirstObservedCancellation != null && receipt.TerminalOutcome == result.Outcome &&
            receipt.ResultSha256 == IndexWorkerProtocol.ComputeSha256(worker.ResultPath) &&
            !Directory.Exists(worker.CandidateRoot) && receipt.ResourceSamples.Count == 0,
            "Cancelled terminal ordering/binding/cleanup changed or fabricated resource completion.");
    }
    private static void ReceiptFailure(ProjectServicePaths parent)
    {
        using var opt = new OptIn(true);
        using var fixture = new FullRebuildV2ActivationContractTests.ActivationHarness(parent, "sd-output");
        var handoff = Handoff(fixture); var worker = new SourceEpochWorkerPaths(fixture.Paths, handoff.JobId);
        var output = new IndexWorkerPaths(fixture.Paths, handoff.JobId).StartupPrefixDiagnosticsPath;
        Directory.CreateDirectory(output);
        var code = FastFullRebuildWorkerProcess.RunAsync(fixture.Paths, worker.HandoffPath).GetAwaiter().GetResult();
        var result = IndexWorkerProtocol.ReadFastResult(fixture.Paths, worker.ResultPath, handoff);
        Require(code == 0 && result.Published && !Directory.Exists(worker.CandidateRoot) && !File.Exists(output),
            "Receipt failure replaced initiating result or skipped cleanup.");
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
