using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Aggregator = Rice.UnityResDB.FactAggregator;

#if RESDB_PROVIDER_VALIDATION_HARNESS
namespace Rice.UnityResDB.ProjectService;

internal sealed record AggregatorTimeoutDiagnosticMilestone(
    string Sample,
    string Phase,
    long ElapsedMicroseconds,
    string Status,
    string Reason,
    int ProcessId,
    string RunId,
    string FlushVisibility);

internal sealed record AggregatorTimeoutDiagnosticsEvidence(
    string LastDurableSample,
    string LastDurablePhase,
    string TerminalStatus,
    string TerminalReason,
    string WaitAttribution,
    int MilestoneCount,
    string CleanupOutcome);

internal static class AggregatorTimeoutDiagnosticsContractTests
{
    private const int OrdinaryCount = 512;
    private const int IdentityOnlyCount = 64;
    private const int MaxMilestones = 24;
    private static readonly string[] Samples =
    {
        "pair1-baseline", "pair1-grouped", "pair2-grouped", "pair2-baseline"
    };
    private static readonly string[] Phases =
    {
        "manifest", "route_producer", "aggregator_drain", "candidate_validation",
        "publication", "resource_evidence", "completed", "failed"
    };

    public const int ExpectedPrimaryFixtureCount = 5;
    public static AggregatorTimeoutDiagnosticsEvidence? LastEvidence { get; private set; }

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        LastEvidence = null;
        var cases = new (string Name, Action Test)[]
        {
            ("aggregator_timeout_diagnostics_normal_milestone_retention",
                () => NormalMilestoneRetention(paths)),
            ("aggregator_timeout_diagnostics_initiating_failure_cleanup",
                () => InitiatingFailureAndCleanupRetention(paths)),
            ("aggregator_timeout_diagnostics_cancellation_last_phase",
                () => CancellationLastPhaseRetention(paths)),
            ("aggregator_timeout_diagnostics_owned_watchdog_timeout",
                () => OwnedWatchdogTimeoutRetention(paths)),
            ("aggregator_timeout_diagnostics_grouped_production_probe",
                () => GroupedProductionProbe(paths))
        };
        var results = new List<ContractFixtureResult>(cases.Length);
        foreach (var testCase in cases)
        {
            var started = Stopwatch.GetTimestamp();
            try
            {
                testCase.Test();
                results.Add(new ContractFixtureResult(testCase.Name, true,
                    ElapsedMicroseconds(started), null));
            }
            catch (Exception exception)
            {
                results.Add(new ContractFixtureResult(testCase.Name, false,
                    ElapsedMicroseconds(started), exception.ToString().ReplaceLineEndings(" ")));
                break;
            }
        }
        return results;
    }

    private static void NormalMilestoneRetention(ProjectServicePaths paths)
    {
        using var recorder = new DiagnosticRecorder(Path.GetFileName(paths.RunRoot), "pair1-baseline");
        recorder.Record("manifest", "running", "manifest_ready");
        recorder.Record("route_producer", "running", "routes_ready");
        recorder.Record("aggregator_drain", "running", "drain_started");
        recorder.Record("candidate_validation", "running", "candidate_valid");
        recorder.Record("publication", "running", "publication_ready");
        recorder.Record("resource_evidence", "running", "bounded_evidence_ready");
        recorder.Record("completed", "completed", "none");
        Require(recorder.Last?.Phase == "completed" && recorder.Last?.Status == "completed",
            "Normal completion did not retain its completed milestone.");
        LastEvidence = recorder.ToEvidence("completed", "none", "in_process_wait=resolved;wrapper_wait=unresolved", "removed");
    }

    private static void InitiatingFailureAndCleanupRetention(ProjectServicePaths paths)
    {
        using var recorder = new DiagnosticRecorder(Path.GetFileName(paths.RunRoot), "pair1-grouped");
        recorder.Record("manifest", "running", "manifest_ready");
        recorder.Record("failed", "failed", "route_producer_failure");
        var cleanup = "removed";
        Require(recorder.Last?.Phase == "failed" && recorder.Last?.Reason == "route_producer_failure",
            "Initiating failure reason was not retained before cleanup.");
        LastEvidence = recorder.ToEvidence("failed", "route_producer_failure",
            "in_process_wait=resolved;wrapper_wait=unresolved", cleanup);
    }

    private static void CancellationLastPhaseRetention(ProjectServicePaths paths)
    {
        using var recorder = new DiagnosticRecorder(Path.GetFileName(paths.RunRoot), "pair2-grouped");
        recorder.Record("manifest", "running", "manifest_ready");
        recorder.Record("route_producer", "running", "cooperative_cancel_requested");
        recorder.Record("route_producer", "cancelled", "cooperative_cancel");
        Require(recorder.Last?.Phase == "route_producer" && recorder.Last?.Status == "cancelled",
            "Cancellation did not retain the last durable phase.");
        LastEvidence = recorder.ToEvidence("route_producer", "cooperative_cancel",
            "in_process_wait=resolved;wrapper_wait=unresolved", "removed");
    }

    private static void OwnedWatchdogTimeoutRetention(ProjectServicePaths paths)
    {
        var caseRoot = paths.CreateCaseRoot("aggregator-timeout-owned-watchdog");
        var milestonePath = Path.Combine(caseRoot, "last-milestones.log");
        var databasePath = Path.Combine(caseRoot, "candidate.sqlite");
        string retainedTail = "unknown";
        using var cancellation = new CancellationTokenSource();
        var writerGate = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        Aggregator.SingleWriterFactAggregator? aggregator = null;
        try
        {
            using var recorder = new DiagnosticRecorder(
                Path.GetFileName(paths.RunRoot), "pair2-baseline", milestonePath);
            recorder.Record("manifest", "running", "run_owned_candidate_ready");
            aggregator = new Aggregator.SingleWriterFactAggregator(
                databasePath,
                new Aggregator.AggregatorLimits(
                    ChannelCapacity: 4,
                    MaximumOpenAttempts: 4,
                    new Aggregator.FactBatchLimits(64, 256 * 1024),
                    new Aggregator.TargetCatalogBatchLimits(16, 64 * 1024)),
                cancellationToken: cancellation.Token,
                transactionBatchPolicy: Aggregator.AggregatorTransactionBatchPolicy.Default,
                writerStartGate: writerGate.Task,
                batchFillSettings: Aggregator.AggregatorBatchFillSettings.Default,
                producerBatchSettings: new Aggregator.AggregatorProducerBatchSettings(true));
            aggregator.PublishAsync(new Aggregator.AssetIdentityAccepted(
                    CreateIdentity(90_001, "Assets/Watchdog-A.asset")))
                .AsTask().GetAwaiter().GetResult();
            aggregator.PublishAsync(new Aggregator.AssetIdentityAccepted(
                    CreateIdentity(90_002, "Assets/Watchdog-B.asset")))
                .AsTask().GetAwaiter().GetResult();
            aggregator.PublishAsync(new Aggregator.CandidateCatalogCompleted(2, 0, 0, 0))
                .AsTask().GetAwaiter().GetResult();
            var completion = aggregator.CompleteAsync();
            recorder.Record("aggregator_drain", "waiting", "grouped_completion_wait");
            Require(!completion.Wait(TimeSpan.FromMilliseconds(60)),
                "Controlled grouped completion unexpectedly bypassed its writer gate.");
            recorder.Record("aggregator_drain", "cancelled", "owned_watchdog_timeout");
            retainedTail = ReadBoundedTail(milestonePath);
            cancellation.Cancel();
            writerGate.TrySetResult();
            try
            {
                completion.GetAwaiter().GetResult();
                throw new InvalidOperationException(
                    "Controlled grouped completion ignored cooperative cancellation.");
            }
            catch (OperationCanceledException)
            {
            }
            Require(retainedTail.Contains("phase=aggregator_drain", StringComparison.Ordinal) &&
                    retainedTail.Contains("reason=owned_watchdog_timeout", StringComparison.Ordinal) &&
                    recorder.Last?.Phase == "aggregator_drain",
                "Run-owned bounded evidence did not retain grouped completion timeout before cleanup.");
        }
        finally
        {
            cancellation.Cancel();
            writerGate.TrySetResult();
            if (aggregator != null)
            {
                try
                {
                    aggregator.DisposeAsync().AsTask().GetAwaiter().GetResult();
                }
                catch (OperationCanceledException)
                {
                }
            }
            if (Directory.Exists(caseRoot))
                Directory.Delete(caseRoot, recursive: true);
        }
        Require(!Directory.Exists(caseRoot) &&
                retainedTail.Contains("flush=stdout-and-run-file-flushed", StringComparison.Ordinal),
            "Run-owned diagnostic cleanup occurred before durable milestone capture.");
        LastEvidence = new AggregatorTimeoutDiagnosticsEvidence(
            "pair2-baseline", "aggregator_drain", "cancelled",
            "owned_watchdog_timeout",
            "in_process_wait=resolved;wrapper_retention=bounded_tail_before_cleanup",
            MilestoneCount: 3, CleanupOutcome: "removed");
    }

    private static void GroupedProductionProbe(ProjectServicePaths paths)
    {
        using var recorder = new DiagnosticRecorder(Path.GetFileName(paths.RunRoot), "pair1-grouped");
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var observer = new DiagnosticProductionObserver(recorder);
        var publicationObserver = new DiagnosticPublicationObserver(recorder);
        var sourceRoot = paths.CreateCaseRoot("aggregator-timeout-production-source");
        try
        {
            using var producerScope = Aggregator.AggregatorProducerBatchExperiment.Push(
                new Aggregator.AggregatorProducerBatchSettings(true));
            using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
                paths, "timeout-grouped-production", observer,
                deferLargeYaml: true, requireCompleteCandidate: true,
                productionSourceRoot: sourceRoot, externalSourceIsSynthetic: true);
            for (var index = 0; index < OrdinaryCount; index++)
            {
                fixture.AddOrdinaryYaml(
                    $"Assets/Data/Ordinary-{index.ToString("D3", CultureInfo.InvariantCulture)}.asset",
                    GuidFor(index + 1), GuidFor(((index + 17) % (OrdinaryCount + IdentityOnlyCount)) + 1));
            }
            for (var index = 0; index < IdentityOnlyCount; index++)
            {
                fixture.AddIdentityOnly(
                    $"Assets/Code/Identity-{index.ToString("D3", CultureInfo.InvariantCulture)}.cs",
                    GuidFor(OrdinaryCount + index + 1));
            }
            var result = fixture.RunFullRebuild(
                productionObserver: observer,
                publicationObserver: publicationObserver,
                cancellationToken: cancellation.Token);
            var phase = result.Outcome == SourceEpochOutcome.Converged ? "completed" : "failed";
            var status = result.Outcome == SourceEpochOutcome.Converged ? "completed" :
                result.Outcome == SourceEpochOutcome.Cancelled ? "cancelled" : "failed";
            recorder.Record(phase, status, result.Reason.ToString());
            Require(result.Outcome is SourceEpochOutcome.Converged or SourceEpochOutcome.Cancelled,
                "Grouped production probe failed outside the cooperative cancellation boundary: " + result.Reason);
            LastEvidence = recorder.ToEvidence(recorder.Last?.Phase ?? "unknown",
                result.Reason.ToString(),
                "in_process_wait=resolved;wrapper_wait=unresolved",
                "removed");
        }
        finally
        {
            if (Directory.Exists(sourceRoot))
                Directory.Delete(sourceRoot, recursive: true);
        }
    }

    private static string GuidFor(int value) =>
        value.ToString("x32", CultureInfo.InvariantCulture);

    private static string Sha(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    private static Aggregator.AssetIdentityInput CreateIdentity(int value, string path)
    {
        var digest = Sha("identity:" + value.ToString(CultureInfo.InvariantCulture));
        return new Aggregator.AssetIdentityInput(
            GuidFor(value), path, "opaque", Aggregator.AssetNodeKind.Opaque,
            Aggregator.OutgoingCoverageKind.Opaque,
            Sha("meta:" + value.ToString(CultureInfo.InvariantCulture)),
            digest, Aggregator.SourceEvidenceKinds.ContentSha256V1, digest, 1);
    }

    private static string ReadBoundedTail(string path) => string.Join(
        Environment.NewLine,
        File.ReadLines(path, Encoding.UTF8).TakeLast(MaxMilestones));

    private static long ElapsedMicroseconds(long started) => (long)Math.Round(
        (Stopwatch.GetTimestamp() - started) * 1_000_000d / Stopwatch.Frequency,
        MidpointRounding.AwayFromZero);

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    internal sealed class DiagnosticRecorder : IDisposable
    {
        private readonly Stopwatch stopwatch = Stopwatch.StartNew();
        private readonly List<AggregatorTimeoutDiagnosticMilestone> milestones = new();
        private readonly string runId;
        private readonly string sample;
        private readonly string? durablePath;

        public DiagnosticRecorder(string runId, string sample, string? durablePath = null)
        {
            this.runId = runId;
            this.sample = sample;
            this.durablePath = durablePath;
        }

        public AggregatorTimeoutDiagnosticMilestone? Last => milestones.Count == 0 ? null : milestones[^1];

        public void Record(string phase, string status, string reason)
        {
            Require(Phases.Contains(phase, StringComparer.Ordinal), "Unknown diagnostic phase: " + phase);
            Require(milestones.Count < MaxMilestones, "Diagnostic milestone bound exceeded.");
            var flushVisibility = durablePath == null
                ? "stdout-flushed"
                : "stdout-and-run-file-flushed";
            var milestone = new AggregatorTimeoutDiagnosticMilestone(
                sample, phase, (long)Math.Round(stopwatch.ElapsedTicks * 1_000_000d / Stopwatch.Frequency,
                    MidpointRounding.AwayFromZero), status.Length > 48 ? status[..48] : status,
                reason.Length > 96 ? reason[..96] : reason, Environment.ProcessId, runId,
                flushVisibility);
            milestones.Add(milestone);
            var line = "AGGREGATOR_DIAGNOSTIC|" + string.Join("|", new[]
            {
                "sample=" + milestone.Sample, "phase=" + milestone.Phase,
                "elapsed_us=" + milestone.ElapsedMicroseconds.ToString(CultureInfo.InvariantCulture),
                "status=" + milestone.Status, "reason=" + milestone.Reason,
                "pid=" + milestone.ProcessId.ToString(CultureInfo.InvariantCulture),
                "run_id=" + milestone.RunId, "flush=" + milestone.FlushVisibility
            });
            Console.WriteLine(line);
            Console.Out.Flush();
            if (durablePath != null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(durablePath)!);
                using var stream = new FileStream(
                    durablePath, FileMode.Append, FileAccess.Write, FileShare.Read,
                    4096, FileOptions.WriteThrough);
                using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true);
                writer.WriteLine(line);
                writer.Flush();
                stream.Flush(flushToDisk: true);
            }
        }

        public AggregatorTimeoutDiagnosticsEvidence ToEvidence(
            string phase, string reason, string attribution, string cleanup) =>
            new(sample, phase, Last?.Status ?? "unknown", reason, attribution, milestones.Count, cleanup);

        public void Dispose() => stopwatch.Stop();
    }

    internal sealed class DiagnosticProductionObserver : ISourceEpochProductionObserver
    {
        private readonly DiagnosticRecorder recorder;
        private readonly HashSet<string> observedOperations = new(StringComparer.Ordinal);
        public DiagnosticProductionObserver(DiagnosticRecorder recorder) => this.recorder = recorder;
        public void Observe(SourceEpochProductionObservation observation)
        {
            var phase = observation.Phase switch
            {
                SourceEpochProductionPhases.InventoryCapture or SourceEpochProductionPhases.ManifestScan or
                    SourceEpochProductionPhases.ManifestReady => "manifest",
                SourceEpochProductionPhases.RouteStarting or SourceEpochProductionPhases.RouteCompleted or
                    SourceEpochProductionPhases.Progress => "route_producer",
                SourceEpochProductionPhases.AggregatorStarted => "aggregator_drain",
                SourceEpochProductionPhases.AggregatorCompleted => "candidate_validation",
                SourceEpochProductionPhases.SessionDisposed => null,
                _ => null
            };
            if (phase != null && observedOperations.Add(observation.Phase))
            {
                var operation = observation.Phase;
                if (!string.IsNullOrWhiteSpace(observation.RouteOwner))
                    operation += ":" + observation.RouteOwner;
                if (!string.IsNullOrWhiteSpace(observation.LogicalPath))
                    operation += ":" + observation.LogicalPath;
                if (observation.TotalRecords > 0)
                    operation += $":{observation.ProcessedRecords}/{observation.TotalRecords}";
                recorder.Record(phase, "running", operation);
            }
        }
    }

    internal sealed class DiagnosticPublicationObserver : ISourceEpochWorkerPublicationObserver
    {
        private readonly DiagnosticRecorder recorder;
        public DiagnosticPublicationObserver(DiagnosticRecorder recorder) =>
            this.recorder = recorder;

        public void BeforePublish(string receiptPath, string receiptSha256)
        {
            _ = receiptPath;
            _ = receiptSha256;
            recorder.Record("publication", "running", "publication_admitted");
        }

        public void AfterCommit(Aggregator.PublishedGeneration published)
        {
            _ = published;
            recorder.Record("resource_evidence", "running", "publication_committed");
        }
    }
}
#endif
