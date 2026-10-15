#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Collections;
using System.Diagnostics;
using System.Text;

namespace Rice.UnityResDB.ProjectService;

internal static class ManifestPreparationCostContractTests
{
    public const int ExpectedFixtureCount = 9;
    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        CandidateCostDiagnosticsContractTests.PrepareV2Configuration(paths);
        var cases = new (string Name, Action Test)[]
        {
            ("manifest_cost_local_lazy_ticks_partition_before_conversion", LocalPartition),
            ("manifest_cost_enumeration_failure_cancel_preserve_partial", InterruptedCollection),
            ("manifest_cost_readback_failure_preserves_elapsed", () => ReadbackFailure(paths)),
            ("manifest_cost_single_enumeration_enabled_disabled_bounded_identity", () => SingleEnumeration(paths)),
            ("manifest_cost_production_success_disabled_equivalence", () => ProductionEquivalence(paths)),
            ("manifest_cost_production_global_duplicate_rejected", () => Duplicate(paths)),
            ("manifest_cost_production_collection_failure_cleanup", () => InterruptedProduction(paths, false)),
            ("manifest_cost_production_collection_cancel_cleanup", () => InterruptedProduction(paths, true)),
            ("manifest_cost_strict_codec_unentered_and_diagnostic_failure", () => Codec(paths))
        };
        var results = new List<ContractFixtureResult>();
        foreach (var item in cases)
        {
            var started = Stopwatch.GetTimestamp();
            try { item.Test(); results.Add(new(item.Name, true, Elapsed(started), null)); }
            catch (Exception error)
            {
                results.Add(new(item.Name, false, Elapsed(started), error.ToString().ReplaceLineEndings(" ")));
                break;
            }
        }
        return results;
    }

    private static void LocalPartition()
    {
        long clock = 0;
        var measurement = new ManifestPreparationMeasurement(true, () => clock);
        IEnumerable<ManifestRecord> Source()
        {
            try { clock += 13; yield return Record(1); clock += 17; }
            finally { clock += 7; }
        }
        using (measurement.Begin())
        {
            clock += 3;
            foreach (var record in measurement.Observe(Source())) { _ = record; clock += 11; }
            clock += 5;
            measurement.BeginReadback();
            clock += 19;
            measurement.Complete();
        }
        var cost = measurement.Capture();
        cost.Validate(Stopwatch.Frequency, true);
        Require(cost.Spans.Select(value => value.StopwatchTicks).SequenceEqual(new long[] { 75, 37, 19, 19 }) &&
            cost.Spans.All(value => value.Entered && value.Completed) && cost.Spans[1].Count == 1,
            "Lazy iterator ticks were rounded early, double-counted, or charged to sort-only.");
        var disabled = new ManifestPreparationMeasurement(false, () => throw new Exception("disabled clock"));
        using (disabled.Begin())
        {
            _ = disabled.Observe(new[] { Record(2) }).Single();
            disabled.BeginReadback(); disabled.Complete();
        }
        disabled.Capture().Validate(Stopwatch.Frequency, false);
    }

    private static void InterruptedCollection()
    {
        foreach (var cancel in new[] { false, true })
        {
            long clock = 0;
            var measurement = new ManifestPreparationMeasurement(true, () => clock);
            Exception initiating = cancel ? new OperationCanceledException("original-cancel") : new IOException("original-read");
            IEnumerable<ManifestRecord> Source()
            {
                yield return Record(1);
                clock += 23;
                throw initiating;
            }
            try
            {
                using var scope = measurement.Begin();
                foreach (var record in measurement.Observe(Source())) { _ = record; clock += 5; }
                throw new Exception("Expected failure");
            }
            catch (Exception actual) { Require(ReferenceEquals(actual, initiating), "Observation replaced initiating failure."); }
            var cost = measurement.Capture();
            cost.Validate(Stopwatch.Frequency, true);
            Require(cost.Spans[0] is { Completed: false, StopwatchTicks: 28 } &&
                cost.Spans[1] is { Entered: true, Completed: false, Count: 1, StopwatchTicks: 23 } &&
                cost.Spans[2].StopwatchTicks == 5 && !cost.Spans[3].Entered,
                "Interrupted collection lost elapsed work or invented readback.");
        }
    }

    private static void ReadbackFailure(ProjectServicePaths paths)
    {
        long clock = 0;
        var measurement = new ManifestPreparationMeasurement(true, () => clock);
        var root = paths.CreateCaseRoot("manifest-cost-bad-readback");
        Directory.CreateDirectory(root);
        var path = Path.Combine(root, "manifest.json");
        File.WriteAllText(path, "{", new UTF8Encoding(false));
        try
        {
            using var scope = measurement.Begin();
            foreach (var record in measurement.Observe(Array.Empty<ManifestRecord>())) _ = record;
            clock += 7;
            measurement.BeginReadback();
            clock += 31;
            _ = ReconcileManifestStore.Open(paths, path, IndexWorkerProcess.ManifestOptions);
            throw new Exception("Invalid descriptor passed existing Open");
        }
        catch (ProjectServiceContractException error)
        { Require(error.Code == "manifest_descriptor_invalid", "Readback failure changed: " + error.Code); }
        var cost = measurement.Capture();
        cost.Validate(Stopwatch.Frequency, true);
        Require(cost.Spans[0] is { StopwatchTicks: 38, Completed: false } &&
            cost.Spans[2].Completed && cost.Spans[3] is { Entered: true, Completed: false, StopwatchTicks: 31 },
            "Readback failure lost its partial interval.");
    }

    private static void SingleEnumeration(ProjectServicePaths paths)
    {
        var records = Enumerable.Range(1, 65).Reverse().Select(Record).ToArray();
        var scope = Scope();
        var firstInput = new Once(records);
        var secondInput = new Once(records);
        var measurement = new ManifestPreparationMeasurement(true);
        var enabled = ReconcileManifestStore.Publish(paths, paths.CreateCaseRoot("manifest-cost-on"),
            scope, firstInput, IndexWorkerProcess.ManifestOptions, measurement);
        var disabled = ReconcileManifestStore.Publish(paths, paths.CreateCaseRoot("manifest-cost-off"),
            scope, secondInput, IndexWorkerProcess.ManifestOptions);
        Require(firstInput.Enumerations == 1 && secondInput.Enumerations == 1 &&
            File.ReadAllBytes(enabled.DescriptorPath).AsSpan().SequenceEqual(File.ReadAllBytes(disabled.DescriptorPath)) &&
            File.ReadAllBytes(enabled.RecordsPath).AsSpan().SequenceEqual(File.ReadAllBytes(disabled.RecordsPath)) &&
            enabled.Descriptor.BuildMetrics.MaximumChunkRecordsObserved <= IndexWorkerProcess.ManifestOptions.Sort.MaximumChunkRecords &&
            measurement.Capture().Spans[1].Count == 65,
            "Observation changed descriptor/records, enumerated twice or relaxed bounded sorting.");
        // ValidateRecord failure after a yield must keep that input partial.
        var failed = new ManifestPreparationMeasurement(true);
        try
        {
            ReconcileManifestStore.Publish(paths, paths.CreateCaseRoot("manifest-cost-invalid-record"),
                scope, new[] { Record(1) with { Guid = "invalid" } }, IndexWorkerProcess.ManifestOptions, failed);
            throw new Exception("Invalid record passed");
        }
        catch (ProjectServiceContractException error) { Require(error.Code == "manifest_guid_invalid", error.Code); }
        failed.Capture().Validate(Stopwatch.Frequency, true);
        Require(failed.Capture().Spans[1] is { Entered: true, Completed: false, Count: 1 } &&
            !failed.Capture().Spans[3].Entered, "Validation interruption fabricated completed collection.");
    }

    private static void ProductionEquivalence(ProjectServicePaths paths)
    {
        using var enabled = Create(paths, "manifest-cost-production-on");
        enabled.AddIdentityOnly("Assets/One.cs", GuidFor(1));
        enabled.AddOrdinaryYaml("Assets/Two.asset", GuidFor(2), GuidFor(900));
        using var disabled = new FastRouteIntegrationContractTests.ProductionFixture(paths,
            "manifest-cost-production-off", NullSourceEpochProductionObserver.Instance,
            deferLargeYaml: true, commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity,
            productionSourceRoot: enabled.SourceRoot, diagnosticsCollectionEnabled: false, externalSourceIsSynthetic: true);
        var before = Stopwatch.GetTimestamp();
        var allocated = GC.GetTotalAllocatedBytes();
        var first = enabled.RunFullRebuild();
        var firstPublished = enabled.Publisher.ReadActive();
        var enabledUs = Elapsed(before);
        var enabledBytes = GC.GetTotalAllocatedBytes() - allocated;
        before = Stopwatch.GetTimestamp(); allocated = GC.GetTotalAllocatedBytes();
        var second = disabled.RunFullRebuild();
        var disabledUs = Elapsed(before);
        var disabledBytes = GC.GetTotalAllocatedBytes() - allocated;
        var receipt = CandidateCostDiagnosticsContractTests.PublishAndRead(paths, enabled, first);
        var off = CandidateCostDiagnosticsContractTests.PublishAndRead(paths, disabled, second);
        Require(first.Outcome == SourceEpochOutcome.Converged && first.Published &&
            second.Outcome == first.Outcome && second.Published && second.Reason == first.Reason &&
            firstPublished?.LogicalContentSha256 == disabled.Publisher.ReadActive()?.LogicalContentSha256 &&
            first.WorkerMetrics?.ProcessedRecordCount == second.WorkerMetrics?.ProcessedRecordCount &&
            first.WorkerMetrics?.StableReaderMetaReadCount == second.WorkerMetrics?.StableReaderMetaReadCount &&
            first.WorkerMetrics?.StableReaderMetaReadCount == 0 &&
            enabled.LastCoordinator?.LastSession?.ManifestMetaBytesRead ==
                new FileInfo(Path.Combine(enabled.SourceRoot, "One.cs.meta")).Length +
                new FileInfo(Path.Combine(enabled.SourceRoot, "Two.asset.meta")).Length &&
            enabled.LastCoordinator?.LastSession?.ManifestMetaBytesRead ==
                disabled.LastCoordinator?.LastSession?.ManifestMetaBytesRead &&
            receipt.ManifestPreparation.Spans.All(value => value.Completed) &&
            receipt.ManifestPreparation.Spans[1].Count == 2 &&
            off.ManifestPreparation.Measurement == "unmeasured" && off.ManifestPreparation.Spans.All(value => !value.Entered),
            $"Production preparation/disabled outcome, route digest or single meta parse drift: {first.Outcome}/{first.Reason}; {second.Outcome}/{second.Reason}; meta={first.WorkerMetrics?.StableReaderMetaReadCount}.");
        receipt.ManifestPreparation.Validate(Stopwatch.Frequency, true);
        off.ManifestPreparation.Validate(Stopwatch.Frequency, false);
        Console.WriteLine($"Manifest preparation generated overhead: enabled_us={enabledUs};disabled_us={disabledUs};enabled_process_allocated_bytes={enabledBytes};disabled_process_allocated_bytes={disabledBytes};uncertainty=two_generated_runs_order_cache_scheduler_and_all_diagnostics_confounded;hard_gate=false");
    }

    private static void Duplicate(ProjectServicePaths paths)
    {
        using var fixture = Create(paths, "manifest-cost-duplicate");
        fixture.AddIdentityOnly("Assets/One.cs", GuidFor(10));
        fixture.AddIdentityOnly("Assets/Two.cs", GuidFor(10));
        var active = fixture.Publisher.ReadActive();
        var run = fixture.RunFullRebuild();
        var receipt = CandidateCostDiagnosticsContractTests.PublishAndRead(paths, fixture, run);
        Require(run.Outcome == SourceEpochOutcome.Failed && run.Reason == "manifest_duplicate_guid" &&
            !run.Published && fixture.Publisher.ReadActive()?.Generation == active?.Generation &&
            receipt.TerminalReason == run.Reason && receipt.ManifestPreparation.Spans[1].Completed &&
            !receipt.ManifestPreparation.Spans[0].Completed && !receipt.ManifestPreparation.Spans[3].Entered &&
            !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
            $"Global duplicate checks/result/cleanup changed: {run.Outcome}/{run.Reason}.");
    }

    private static void InterruptedProduction(ProjectServicePaths paths, bool cancel)
    {
        using var cancellation = new CancellationTokenSource();
        FastRouteIntegrationContractTests.ProductionFixture? fixture = null;
        var observer = new OnPhase(value =>
        {
            if (value.Phase != SourceEpochProductionPhases.ManifestScan) return;
            if (cancel) cancellation.Cancel();
            else File.Delete(Path.Combine(fixture!.SourceRoot, "One.cs.meta"));
        });
        using var owned = Create(paths, "manifest-cost-interrupted-" + cancel, observer);
        fixture = owned;
        fixture.AddIdentityOnly("Assets/One.cs", GuidFor(20));
        var active = fixture.Publisher.ReadActive();
        var run = fixture.RunFullRebuild(cancellationToken: cancellation.Token);
        var receipt = CandidateCostDiagnosticsContractTests.PublishAndRead(paths, fixture, run);
        Require(run.Outcome == (cancel ? SourceEpochOutcome.Cancelled : SourceEpochOutcome.Failed) &&
            run.Reason == (cancel ? SourceEpochReason.Cancelled : "source_epoch_identity_drift") &&
            !run.Published && fixture.Publisher.ReadActive()?.Generation == active?.Generation &&
            receipt.TerminalOutcome == run.Outcome && receipt.TerminalReason == run.Reason && receipt.Partial &&
            receipt.ManifestPreparation.Spans[0] is { Entered: true, Completed: false } &&
            receipt.ManifestPreparation.Spans[1] is { Entered: true, Completed: false } &&
            !receipt.ManifestPreparation.Spans[3].Entered && !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
            $"Interrupted production preparation changed reason/state/cleanup: {run.Outcome}/{run.Reason}.");
        var resultHash = IndexWorkerProtocol.ComputeSha256(fixture.WorkerPaths.ResultPath);
        var diagnosticDirectory = paths.CreateCaseRoot("manifest-cost-interrupted-diagnostic-" + cancel);
        Directory.CreateDirectory(diagnosticDirectory);
        Require(!CandidateCostDiagnosticsStore.TryPublish(paths, diagnosticDirectory, receipt, fixture.Handoff) &&
            resultHash == IndexWorkerProtocol.ComputeSha256(fixture.WorkerPaths.ResultPath) &&
            fixture.Publisher.ReadActive()?.Generation == active?.Generation &&
            receipt.TerminalReason == run.Reason && !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
            "Diagnostic failure replaced the initiating failure/cancellation or changed cleanup.");
    }

    private static void Codec(ProjectServicePaths paths)
    {
        new ManifestPreparationMeasurement(true).Capture().Validate(Stopwatch.Frequency, true);
        using var fixture = Create(paths, "manifest-cost-codec");
        fixture.AddIdentityOnly("Assets/One.cs", GuidFor(30));
        var run = fixture.RunFullRebuild();
        var receipt = CandidateCostDiagnosticsContractTests.PublishAndRead(paths, fixture, run);
        var hash = IndexWorkerProtocol.ComputeSha256(fixture.WorkerPaths.ResultPath);
        var generation = fixture.Publisher.ReadActive()?.Generation;
        Require(receipt.Schema == CandidateCostDiagnosticsReceipt.ExpectedSchema &&
            receipt.ReceiptBytes == File.ReadAllBytes(fixture.WorkerPaths.CostDiagnosticsPath).Length &&
            receipt.ReceiptBytes <= CandidateCostDiagnosticsReceipt.MaximumBytes, "Version/receipt byte bound drift.");
        foreach (var invalid in new[]
        {
            receipt with { ManifestPreparation = receipt.ManifestPreparation with { Schema = "old" } },
            receipt with { ManifestPreparation = receipt.ManifestPreparation with { TimingSemantics = new string('x', 65536) } },
            receipt with { ManifestPreparation = receipt.ManifestPreparation with { Spans = receipt.ManifestPreparation.Spans.Reverse().ToArray() } },
            receipt with { ManifestPreparation = receipt.ManifestPreparation with { Spans = receipt.ManifestPreparation.Spans.Select((value, index) => index is 0 or 1 or 3 ? value with { Completed = false } : value).ToArray() } },
            receipt with { ManifestPreparation = receipt.ManifestPreparation with { Spans = receipt.ManifestPreparation.Spans.Select((value, index) => index == 0 ? value with { StopwatchTicks = value.StopwatchTicks + 1 } : value).ToArray() } }
        }) Require(!CandidateCostDiagnosticsStore.TryPublish(paths, fixture.WorkerPaths.CostDiagnosticsPath,
            invalid, fixture.Handoff), "Malformed preparation diagnostic became publishable.");
        var directory = paths.CreateCaseRoot("manifest-cost-diagnostic-directory");
        Directory.CreateDirectory(directory);
        Require(!CandidateCostDiagnosticsStore.TryPublish(paths, directory, receipt, fixture.Handoff) &&
            hash == IndexWorkerProtocol.ComputeSha256(fixture.WorkerPaths.ResultPath) &&
            fixture.Publisher.ReadActive()?.Generation == generation && run.Published,
            "Diagnostic publication failure changed initiating result/publication.");
        var wire = Encoding.UTF8.GetString(ExternalControlProtocol.SerializeCanonical(receipt));
        var malformedPath = Path.Combine(directory, "malformed.json");
        foreach (var malformed in new[]
        {
            wire.Replace("\"manifest_preparation\":", "\"unknown_preparation\":"),
            wire.Replace("\"manifest_preparation\":", "\"manifest_preparation\":null,\"manifest_preparation\":"),
            wire.Replace("\"manifest_preparation\":{", "\"manifest_preparation\":{\"unknown\":0,"),
            wire + new string(' ', CandidateCostDiagnosticsReceipt.MaximumBytes)
        })
        {
            File.WriteAllText(malformedPath, malformed, new UTF8Encoding(false));
            var rejected = false;
            try { CandidateCostDiagnosticsStore.Read(paths, malformedPath, fixture.Handoff); }
            catch { rejected = true; }
            Require(rejected, "Strict preparation codec admitted missing/duplicate/unknown/oversize fields.");
        }
    }

    private static FastRouteIntegrationContractTests.ProductionFixture Create(ProjectServicePaths paths,
        string name, ISourceEpochProductionObserver? observer = null) => new(paths, name,
        observer ?? NullSourceEpochProductionObserver.Instance, deferLargeYaml: true,
        commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
        coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
    private static ManifestScopeDescriptor Scope() => new(new string('a', 64),
        new[] { new ManifestRootStamp("Assets", ManifestRootKind.Assets, new string('b', 64)) });
    private static ManifestRecord Record(int value) => new("Assets/" + value + ".cs", "Assets", GuidFor(value), "code_target",
        ManifestRecordState.Indexed, new(1, 1, null), new(1, 1, null), null);
    private static string GuidFor(int value) => value.ToString("x32");
    private static long Elapsed(long started) => CandidatePhaseAttribution.ToMicroseconds(Stopwatch.GetTimestamp() - started, Stopwatch.Frequency);
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private sealed class OnPhase(Action<SourceEpochProductionObservation> action) : ISourceEpochProductionObserver
    { public void Observe(SourceEpochProductionObservation value) => action(value); }
    private sealed class Once(IEnumerable<ManifestRecord> source) : IEnumerable<ManifestRecord>
    {
        public int Enumerations { get; private set; }
        public IEnumerator<ManifestRecord> GetEnumerator()
        { if (++Enumerations != 1) throw new Exception("Second source enumeration"); return source.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
#endif
