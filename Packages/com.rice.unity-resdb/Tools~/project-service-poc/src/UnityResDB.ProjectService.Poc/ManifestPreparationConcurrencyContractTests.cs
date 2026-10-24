#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.ProjectService;

internal static class ManifestPreparationConcurrencyContractTests
{
    public static int Run(ProjectServicePaths parent)
    {
        CandidateCostDiagnosticsContractTests.PrepareV2Configuration(parent);
        var cases = new (string Name, Action Body)[]
        {
            ("canonical_manifest_bytes_projection_and_order", () => Equivalence(parent)),
            ("actual_two_workers_inversion_bounded_and_disposed", () => Inversion(parent)),
            ("width_one_same_core_serial", () => WidthOne(parent)),
            ("low_profile_width_policy", WidthPolicy),
            ("empty_single_and_invalid_width", () => Empty(parent)),
            ("ordered_dual_failure_stops_admission_preserves_stack", () => Failures(parent)),
            ("known_business_failure_survives_external_cancellation", () => FailureAndCancellation(parent)),
            ("cancellation_joins_and_disposes", () => Cancelled(parent)),
            ("early_enumerator_disposal_joins", () => EarlyDispose(parent, false)),
            ("consumer_callback_failure_joins", () => EarlyDispose(parent, true)),
            ("pre_inventory_drift_rejected", () => Mutation(parent, false)),
            ("post_inventory_drift_rejected", () => Mutation(parent, true)),
            ("read_start_reparse_rejected", () => ReadStart(parent)),
            ("two_large_meta_buffers_at_limit_and_overflow", () => LargeMeta(parent)),
            ("missing_conflict_overflow_and_unknown_failure", () => Exclusions(parent)),
            ("parallel_diagnostics_wall_work_partial_and_fault", () => Diagnostics(parent)),
            ("worker_sorter_overlap_timing_reconciliation", () => SorterOverlap(parent)),
            ("real_v2_production_wiring_and_default_off", () => Production(parent))
        };
        var passed = 0;
        foreach (var test in cases)
        {
            try { test.Body(); passed++; Console.WriteLine("Manifest preparation " + test.Name + ": PASS"); }
            catch (Exception error) { Console.Error.WriteLine(test.Name + ": " + error); break; }
            finally
            {
                PreparationWriterHarnessControl.PreparationStarted.Value = null;
                PreparationWriterHarnessControl.PreparationFinished.Value = null;
                PreparationWriterHarnessControl.MetaAcquisition.Value = null;
                PreparationWriterHarnessControl.PresenceQuery.Value = null;
                StartupPrefixDiagnostics.ObservationFaultForTest = null;
            }
        }
        Console.WriteLine($"Focused manifest preparation concurrency fixtures: {passed}/{cases.Length}");
        return passed == cases.Length ? 0 : 1;
    }

    private sealed class Input
    {
        private readonly string root;
        internal readonly ProductionSourceRoot Root;
        internal readonly ProductionExcludeMatcher Matcher = new(Array.Empty<string>());
        internal Input(ProjectServicePaths paths, string name, int count = 3)
        {
            root = paths.CreateCaseRoot("prepare-parallel-" + name); Directory.CreateDirectory(root);
            var stamp = new string('b', 64);
            Root = new(new("Assets", ManifestRootKind.Assets, stamp), new("Assets", root, ManifestRootKind.Assets, stamp, SyntheticFixture: true));
            for (var i = 0; i < count; i++) Add(((char)('A' + i)) + ".asset", i + 1);
        }
        internal string PathFor(string path) => Path.Combine(root, path);
        internal void Add(string name, int guid)
        {
            File.WriteAllText(PathFor(name), "%YAML 1.1\n--- !u!114 &1\nMonoBehaviour:\n  m_Name: Test\n");
            File.WriteAllText(PathFor(name + ".meta"), "fileFormatVersion: 2\nguid: " + guid.ToString("x32") + "\n");
        }
        internal SourceEpochInventoryCapture Capture() => new SourceEpochProductionInventory(new[] { Root }, Matcher,
            NullSourceEpochProductionObserver.Instance).CaptureAsync(SourceEpochKernel.FreezeBindingForIntegration(
                new(new[] { "Assets" }, Array.Empty<string>(), SourceEpochPathComparison.OrdinalIgnoreCase,
                    "coverage_policy", "coverage_profile", new string('a', 64))), CancellationToken.None).AsTask().GetAwaiter().GetResult();
        internal IEnumerable<ManifestRecord> Scan(SourceEpochInventoryCapture capture, int width,
            Action<ProductionManifestReadObservation>? observer = null, CancellationToken token = default,
            StartupPrefixDiagnostics? diagnostics = null, Action<string>? conflict = null, Action<string,string>? exclusion = null) =>
            ProductionManifestScanner.EnumerateFromInventory(capture.Entries, new[] { Root }, Matcher, token,
                observer, conflict, exclusion, diagnostics, width);
    }

    private static void Equivalence(ProjectServicePaths paths)
    {
        var input = new Input(paths, "equiv");
        File.AppendAllText(input.PathFor("A.asset.meta"),"NativeFormatImporter:\n  externalObjects:\n  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: Linked\n    second: {fileID: 2100000, guid: "+9.ToString("x32")+", type: 2}\n");
        var capture = input.Capture();
        var reads1 = new List<ProductionManifestReadObservation>(); var reads2 = new List<ProductionManifestReadObservation>();
        var serial = input.Scan(capture, 1, reads1.Add).ToArray();
        var parallel = input.Scan(capture, 2, reads2.Add).ToArray();
        Require(serial.Select(v => v.LogicalPath).SequenceEqual(new[] { "Assets/A.asset", "Assets/B.asset", "Assets/C.asset" }), "Wrong independent path expectation.");
        Require(serial.Select(v => v.Guid).SequenceEqual(new[] { 1.ToString("x32"), 2.ToString("x32"), 3.ToString("x32") }), "Wrong independent GUID expectation.");
        Require(JsonSerializer.Serialize(serial) == JsonSerializer.Serialize(parallel) && reads1.SequenceEqual(reads2), "Parallel record or callback ordering drift.");
        var scope = new ManifestScopeDescriptor(new string('a',64), new[] { input.Root.Scope });
        var options = IndexWorkerProcess.ManifestOptions;
        var one = ReconcileManifestStore.Publish(paths, paths.CreateCaseRoot("prepare-manifest-one"), scope, serial, options);
        var two = ReconcileManifestStore.Publish(paths, paths.CreateCaseRoot("prepare-manifest-two"), scope, parallel, options);
        Require(File.ReadAllBytes(one.DescriptorPath).SequenceEqual(File.ReadAllBytes(two.DescriptorPath)) &&
            File.ReadAllBytes(one.RecordsPath).SequenceEqual(File.ReadAllBytes(two.RecordsPath)) &&
            File.ReadAllBytes(one.IdentityPath).SequenceEqual(File.ReadAllBytes(two.IdentityPath)), "Canonical Manifest payload or descriptor changed.");
    }

    private static void Inversion(ProjectServicePaths paths)
    {
        var input = new Input(paths, "inversion"); var capture = input.Capture();
        using var second = new ManualResetEventSlim(); var running = 0; var peak = 0;
        var finishes = new ConcurrentQueue<string>(); var leases = new ConcurrentBag<FileStream>();
        PreparationWriterHarnessControl.PreparationStarted.Value = path =>
        {
            var n = Interlocked.Increment(ref running); int old;
            do { old = Volatile.Read(ref peak); } while (n > old && Interlocked.CompareExchange(ref peak, n, old) != old);
            if (path == "Assets/A.asset") Require(second.Wait(5000), "Second worker did not overlap.");
        };
        PreparationWriterHarnessControl.PreparationFinished.Value = path =>
        { finishes.Enqueue(path); Interlocked.Decrement(ref running); if (path == "Assets/B.asset") second.Set(); };
        PreparationWriterHarnessControl.MetaAcquisition.Value = (_, lease) => leases.Add(lease!.ContentStream);
        var result = input.Scan(capture, 2).ToArray();
        Require(finishes.First() == "Assets/B.asset" && result[0].LogicalPath == "Assets/A.asset" && peak == 2 && running == 0 &&
            leases.Count == 3 && leases.All(v => !v.CanRead), "Inversion, bound or lease join failed.");
    }

    private static void WidthOne(ProjectServicePaths paths)
    {
        var input = new Input(paths, "one"); var active = 0; var peak = 0;
        PreparationWriterHarnessControl.PreparationStarted.Value = _ => peak = Math.Max(peak, ++active);
        PreparationWriterHarnessControl.PreparationFinished.Value = _ => --active;
        Require(input.Scan(input.Capture(),1).Count() == 3 && peak == 1 && active == 0, "Width-one core did not serialize.");
    }

    private static void WidthPolicy()
    {
        var limits = ProductionExecutionProfileRegistry.Package.Resolve(
            ProductionExecutionProfileRegistry.BootstrapProfileId, ProductionExecutionProfileRegistry.BootstrapProfileVersion).Limits;
        Require(ProductionManifestScanner.PreparationWidth(limits) == 2 &&
            ProductionManifestScanner.PreparationWidth(limits with { ParserConcurrency = 1 }) == 1 &&
            ProductionManifestScanner.PreparationWidth(limits with { MaximumOpenAttempts = 3 }) == 1 &&
            ProductionManifestScanner.PreparationWidth(limits with { ParserConcurrency = 16, MaximumOpenAttempts = 64 }) == 2,
            "Preparation width exceeds profile policy.");
    }

    private static void Empty(ProjectServicePaths paths)
    {
        var empty = new Input(paths, "empty",0); Require(!empty.Scan(empty.Capture(),2).Any(), "Empty input changed.");
        var single = new Input(paths,"single",1); Require(single.Scan(single.Capture(),2).Count()==1,"Single input changed.");
        Expect<ArgumentOutOfRangeException>(() => single.Scan(single.Capture(),3).ToArray());
    }

    private static void Failures(ProjectServicePaths paths)
    {
        var input = new Input(paths,"fail"); var capture = input.Capture(); using var laterFailed = new ManualResetEventSlim();
        var starts = new ConcurrentQueue<string>();
        PreparationWriterHarnessControl.PreparationStarted.Value = path =>
        {
            starts.Enqueue(path);
            if(path=="Assets/A.asset") { Require(laterFailed.Wait(5000),"Later error not observed."); throw new IOException("earlier-primary"); }
            throw new IOException("later-secondary");
        };
        PreparationWriterHarnessControl.PreparationFinished.Value = path => { if(path=="Assets/B.asset") laterFailed.Set(); };
        try { _=input.Scan(capture,2).ToArray(); throw new InvalidOperationException("Expected failure."); }
        catch(IOException error) { Require(error.Message=="earlier-primary" && error.StackTrace!.Contains(nameof(Failures)) && starts.Count==2,"Failure precedence/stack/admission changed."); }
    }

    private static void Cancelled(ProjectServicePaths paths)
    {
        var input=new Input(paths,"cancel"); var capture=input.Capture(); using var cts=new CancellationTokenSource(); var finished=0;
        PreparationWriterHarnessControl.MetaAcquisition.Value=(_,_)=>cts.Cancel();
        PreparationWriterHarnessControl.PreparationFinished.Value=_=>Interlocked.Increment(ref finished);
        Expect<OperationCanceledException>(()=>input.Scan(capture,2,token:cts.Token).ToArray());
        Require(finished is 1 or 2,"Cancellation did not join admitted work.");
    }

    private static void FailureAndCancellation(ProjectServicePaths paths)
    {
        var input = new Input(paths,"failure-cancel"); var capture = input.Capture();
        using var cts = new CancellationTokenSource(); using var failed = new ManualResetEventSlim();
        var starts = 0; var finishes = 0;
        PreparationWriterHarnessControl.PreparationStarted.Value = path =>
        {
            Interlocked.Increment(ref starts);
            if (path == "Assets/A.asset")
            {
                Require(failed.Wait(5000), "Business failure was not recorded before cancellation.");
                cts.Cancel(); cts.Token.ThrowIfCancellationRequested();
            }
            throw new IOException("known-business-primary");
        };
        PreparationWriterHarnessControl.PreparationFinished.Value = path =>
        { Interlocked.Increment(ref finishes); if (path == "Assets/B.asset") failed.Set(); };
        try { _ = input.Scan(capture,2,token:cts.Token).ToArray(); throw new InvalidOperationException("Expected business failure."); }
        catch (IOException error) { Require(error.Message == "known-business-primary" && starts == 2 && finishes == 2,
            "Cancellation replaced a known business failure or workers were not joined."); }
    }

    private static void EarlyDispose(ProjectServicePaths paths,bool callback)
    {
        var input=new Input(paths,"dispose-"+callback);var capture=input.Capture();var running=0;
        PreparationWriterHarnessControl.PreparationStarted.Value=_=>Interlocked.Increment(ref running);
        PreparationWriterHarnessControl.PreparationFinished.Value=_=>Interlocked.Decrement(ref running);
        if(callback) Expect<IOException>(()=>input.Scan(capture,2,_=>throw new IOException("consumer-primary")).ToArray());
        else { using var iterator=input.Scan(capture,2).GetEnumerator(); Require(iterator.MoveNext(),"No first result."); iterator.Dispose(); }
        Require(running==0,"Consumer exit leaked a worker.");
    }

    private static void Mutation(ProjectServicePaths paths,bool post)
    {
        var input=new Input(paths,"mutation-"+post,1);var capture=input.Capture();
        if(post) PreparationWriterHarnessControl.MetaAcquisition.Value=(_,_)=>File.AppendAllText(input.PathFor("A.asset"),"changed");
        else File.AppendAllText(input.PathFor("A.asset"),"changed");
        try{_=input.Scan(capture,2).ToArray();throw new InvalidOperationException("Mutation admitted.");}
        catch(ProjectServiceContractException error){Require(error.Code=="source_epoch_identity_drift","Wrong mutation failure.");}
    }

    private static void ReadStart(ProjectServicePaths paths)
    {
        var input = new Input(paths,"read-start",1); var capture = input.Capture();
        var source = input.PathFor("A.asset"); var retained = input.PathFor("Retained.asset"); var observations = 0;
        PreparationWriterHarnessControl.PresenceQuery.Value = (operation,path) =>
        {
            if (operation == "attributes" && path == source && ++observations == 2)
            { File.Move(source,retained); File.CreateSymbolicLink(source,retained); }
        };
        try { _ = input.Scan(capture,2).ToArray(); throw new InvalidOperationException("Read-start reparse admitted."); }
        catch (ProjectServiceContractException error)
        { Require(error.Code == "source_reparse_boundary" && observations == 2,"Read-start reused Inventory observations."); }
        finally
        {
            PreparationWriterHarnessControl.PresenceQuery.Value = null;
            // Only unlink the exact path created by this fixture. Its retained
            // target remains evidence; never traverse or recursively clean it.
            if (File.Exists(retained) && File.GetAttributes(source).HasFlag(FileAttributes.ReparsePoint)) File.Delete(source);
        }
    }

    private static void LargeMeta(ProjectServicePaths paths)
    {
        var input = new Input(paths,"large-meta",2); const int maximum = ProductionIndexJob.MaximumMetaBytesForScanner;
        foreach (var pair in new[] { ("A.asset",1), ("B.asset",2) })
        {
            var prefix = "fileFormatVersion: 2\nguid: " + pair.Item2.ToString("x32") + "\n";
            // Short independent comment lines avoid introducing a line-size case.
            var padding = string.Concat(Enumerable.Repeat("#" + new string('x',1022) + "\n", (maximum-prefix.Length)/1024));
            var remainder = maximum-prefix.Length-padding.Length;
            File.WriteAllText(input.PathFor(pair.Item1+".meta"),prefix+padding+new string(' ',remainder));
        }
        var capture = input.Capture(); var one = input.Scan(capture,1).ToArray(); var two = input.Scan(capture,2).ToArray();
        Require(one.Length == 2 && JsonSerializer.Serialize(one) == JsonSerializer.Serialize(two),"Large bounded Meta projection changed.");
        File.AppendAllText(input.PathFor("B.asset.meta")," "); capture = input.Capture();
        Expect<ProjectServiceContractException>(() => input.Scan(capture,2).ToArray());
    }

    private static void Exclusions(ProjectServicePaths paths)
    {
        var input=new Input(paths,"exclude");File.Delete(input.PathFor("A.asset.meta"));
        File.WriteAllText(input.PathFor("B.asset.meta"),"fileFormatVersion: 2\n<<<<<<< ours\nguid: "+2.ToString("x32")+"\n=======\nguid: "+9.ToString("x32")+"\n>>>>>>> theirs\n");
        File.WriteAllText(input.PathFor("C.asset.meta"),"fileFormatVersion: 2\nguid: "+3.ToString("x32")+"\nNativeFormatImporter:\n  externalObjects:\n"+
            string.Concat(Enumerable.Range(0,1025).Select(i=>"  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: N"+i+"\n    second: {fileID: 1, guid: "+9.ToString("x32")+", type: 2}\n")));
        var capture=input.Capture();var a=new List<string>();var b=new List<string>();
        Require(!input.Scan(capture,1,conflict:p=>a.Add(p),exclusion:(r,p)=>a.Add(r+":"+p)).Any(),"Serial exclusions changed.");
        Require(!input.Scan(capture,2,conflict:p=>b.Add(p),exclusion:(r,p)=>b.Add(r+":"+p)).Any() && a.SequenceEqual(b) && a.Count==2,"Parallel policy exclusions changed.");
        File.WriteAllText(input.PathFor("C.asset.meta"),"guid: invalid\n");capture=input.Capture();
        Expect<ProjectServiceContractException>(()=>input.Scan(capture,2).ToArray());
    }

    private static void Diagnostics(ProjectServicePaths paths)
    {
        var old=Environment.GetEnvironmentVariable("RESDB_STARTUP_PREFIX_DIAGNOSTICS");
        try
        {
            Environment.SetEnvironmentVariable("RESDB_STARTUP_PREFIX_DIAGNOSTICS","1");
            using var diagnostics=StartupPrefixDiagnostics.TryCreate("prepare-job","prepare-launch",new string('a',64),paths.CreateCaseRoot("unused-diagnostic-output"))!;
            var input=new Input(paths,"diagnostics");var capture=input.Capture();
            using(var iterator=input.Scan(capture,2,diagnostics:diagnostics).GetEnumerator()) Require(iterator.MoveNext(),"Missing diagnostic record.");
            var receipt=diagnostics.Snapshot(SourceEpochOutcome.Cancelled,"test-partial",0,0);
            var cost=StartupPrefixCollectionCost.Create(receipt);
            Require(receipt.PreparationConcurrency is {Finished: >0,Accepted:1,PeakOwned:2} work && !work.Invalid() &&
                work.Finished==work.Started && work.Unaccepted==work.Started-work.Accepted && cost.UnattributedResidualTicks==null &&
                cost.Coverage=="partial_parallel_inventory_collection" && cost.Semantics.Contains("no_wall_minus_worker_residual"),"Parallel partial/work semantics invalid.");
            using var faulted=StartupPrefixDiagnostics.TryCreate("prepare-job","prepare-launch",new string('a',64),paths.CreateCaseRoot("unused-fault-output"))!;
            StartupPrefixDiagnostics.ObservationFaultForTest=_=>throw new IOException("diagnostic-only");
            Require(input.Scan(capture,2,diagnostics:faulted).Count()==3,"Diagnostic fault changed business result.");
            Require(faulted.Snapshot(SourceEpochOutcome.Converged,"",0,0).DroppedObservations>0,"Diagnostic fault not marked.");
        }
        finally{Environment.SetEnvironmentVariable("RESDB_STARTUP_PREFIX_DIAGNOSTICS",old);StartupPrefixDiagnostics.ObservationFaultForTest=null;}
    }

    private static void Production(ProjectServicePaths paths)
    {
        // Existing integration proves full v2 preparation, Writer/publication and
        // default-off/on behavior. Its parallel receipt assertion is explicit.
        Require(StartupPrefixDiagnosticsContractTests.RunPreparationIntegration(paths)==0,"Real v2 integration failed.");
    }

    private static void SorterOverlap(ProjectServicePaths paths)
    {
        var old = Environment.GetEnvironmentVariable("RESDB_STARTUP_PREFIX_DIAGNOSTICS");
        using var workerEntered = new ManualResetEventSlim(); using var sorterEntered = new ManualResetEventSlim();
        using var workerFinished = new ManualResetEventSlim();
        try
        {
            Environment.SetEnvironmentVariable("RESDB_STARTUP_PREFIX_DIAGNOSTICS","1");
            using var diagnostics = StartupPrefixDiagnostics.TryCreate("overlap-job","overlap-launch",new string('a',64),paths.CreateCaseRoot("overlap-output"))!;
            var input = new Input(paths,"overlap",2); var capture = input.Capture();
            PreparationWriterHarnessControl.PreparationStarted.Value = path =>
            { if (path == "Assets/B.asset") { workerEntered.Set(); Require(sorterEntered.Wait(5000),"Sorter did not overlap worker."); } };
            PreparationWriterHarnessControl.PreparationFinished.Value = path => { if (path == "Assets/B.asset") workerFinished.Set(); };
            long clock = 0;
            var measurement = new ManifestPreparationMeasurement(true, () => clock += 10);
            using (measurement.Begin())
            {
                using (var iterator = measurement.Observe(input.Scan(capture,2,diagnostics:diagnostics)).GetEnumerator())
                {
                    Require(iterator.MoveNext() && workerEntered.Wait(5000),"No worker pending during sorter consumption.");
                    clock += 1000; sorterEntered.Set(); Require(workerFinished.Wait(5000),"Worker did not finish during sorter consumption.");
                    Require(iterator.MoveNext() && !iterator.MoveNext(),"Overlap lost ordered records.");
                }
                measurement.BeginReadback(); clock += 100; measurement.Complete();
            }
            var spans = measurement.Capture(); spans.Validate(Stopwatch.Frequency,true);
            var work = diagnostics.Snapshot(SourceEpochOutcome.Converged,"",0,0);
            Require(spans.Spans[2].StopwatchTicks > spans.Spans[1].StopwatchTicks &&
                work.PreparationConcurrency is { Accepted:2, Finished:2, Unaccepted:0 } &&
                StartupPrefixCollectionCost.Create(work).UnattributedResidualTicks == null,
                "Worker/sorter overlap was misattributed as worker wall residual.");
        }
        finally { sorterEntered.Set(); Environment.SetEnvironmentVariable("RESDB_STARTUP_PREFIX_DIAGNOSTICS",old); }
    }
    private static void Expect<T>(Action body) where T:Exception
    { try{body();}catch(T){return;}throw new InvalidOperationException("Expected "+typeof(T).Name); }
    private static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
}
#endif
