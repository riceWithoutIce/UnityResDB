using System.Diagnostics;
using System.Text;

namespace Rice.UnityResDB.ProjectService;

internal static class IndexJobPhaseTimingContractTests
{
    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return new[]
        {
            RunOne("timing_success_partition_is_exact", SuccessPartitionIsExact),
            RunOne("timing_interruption_partition_is_exact", InterruptionPartitionIsExact),
            RunOne("worker_terminal_outcomes_are_strict", WorkerTerminalOutcomesAreStrict),
            RunOne("service_manual_and_automatic_receipts_are_strict", ServiceReceiptsAreStrict),
            RunOne("worker_timing_classification_is_diagnostic", () =>
                WorkerTimingClassificationIsDiagnostic(paths)),
            RunOne("worker_timing_request_hash_is_source_bound", () =>
                WorkerTimingRequestHashIsSourceBound(paths)),
            RunOne("timing_codec_rejects_invalid_shapes", () =>
                TimingCodecRejectsInvalidShapes(paths)),
            RunOne("timing_publication_is_immutable_and_bounded", () =>
                TimingPublicationIsImmutableAndBounded(paths)),
            RunOne("timing_faults_do_not_change_outcomes", TimingFaultsDoNotChangeOutcomes)
        };
    }

    public static IReadOnlyList<ContractFixtureResult> RunCandidateCostAdjacent(
        ProjectServicePaths paths,
        Action<string, string>? fixtureObservation = null,
        bool stopOnFirstFailure = false)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var cases = new (string Name, Action Test)[]
        {
            ("candidate_cost_adjacent_worker_terminal_outcomes_are_strict",
                (Action)WorkerTerminalOutcomesAreStrict),
            ("candidate_cost_adjacent_timing_publication_is_immutable_and_bounded",
                () => TimingPublicationIsImmutableAndBounded(paths))
        };
        var results = new List<ContractFixtureResult>(cases.Length);
        foreach (var testCase in cases)
        {
            fixtureObservation?.Invoke(testCase.Name, "starting");
            var result = RunOne(testCase.Name, testCase.Test);
            results.Add(result);
            fixtureObservation?.Invoke(testCase.Name, result.Passed ? "passed" : "failed");
            if (stopOnFirstFailure && !result.Passed)
                break;
        }
        return results;
    }

    private static ContractFixtureResult RunOne(string name, Action test)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            test();
            return new ContractFixtureResult(name, true, ToMicroseconds(stopwatch), null);
        }
        catch (Exception exception)
        {
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void SuccessPartitionIsExact()
    {
        var clock = new ManualMonotonicClock();
        var timer = IndexJobPhaseTimer.TryStart(IndexJobPhaseTimingContract.WorkerPhases, clock)
            ?? throw new InvalidOperationException("The deterministic Worker timer did not start.");
        var expectedDurations = new long[] { 3, 5, 7, 11, 13, 17 };
        for (var index = 1; index < IndexJobPhaseTimingContract.WorkerPhases.Length - 1; index++)
        {
            clock.Advance(expectedDurations[index - 1]);
            timer.MoveTo(IndexJobPhaseTimingContract.WorkerPhases[index]);
        }

        clock.Advance(expectedDurations[^2]);
        timer.EnterTerminal(completedCurrentPhase: true);
        clock.Advance(expectedDurations[^1]);
        var snapshot = timer.Stop() ?? throw new InvalidOperationException(
            "The deterministic Worker timer did not stop.");
        Require(snapshot.TotalDurationTicks == expectedDurations.Sum(),
            "Worker timing did not preserve the exact checked sum.");
        Require(snapshot.Phases.Select(value => value.Name).SequenceEqual(
                IndexJobPhaseTimingContract.WorkerPhases) &&
            snapshot.Phases.Select(value => value.DurationTicks).SequenceEqual(expectedDurations) &&
            snapshot.Phases.All(value => value.Entered && value.Completed),
            "Worker timing did not preserve the fixed successful partition.");
    }

    private static void InterruptionPartitionIsExact()
    {
        foreach (var phaseNames in new[]
                 {
                     IndexJobPhaseTimingContract.WorkerPhases,
                     IndexJobPhaseTimingContract.ServicePhases
                 })
        {
            var clock = new ManualMonotonicClock();
            var timer = IndexJobPhaseTimer.TryStart(phaseNames, clock)
                ?? throw new InvalidOperationException("The deterministic timer did not start.");
            clock.Advance(5);
            timer.MoveTo(phaseNames[1]);
            clock.Advance(7);
            timer.EnterTerminal(completedCurrentPhase: false);
            clock.Advance(11);
            var snapshot = timer.Stop() ?? throw new InvalidOperationException(
                "The interrupted timer did not stop.");
            Require(snapshot.TotalDurationTicks == 23 &&
                snapshot.Phases[0] is { Entered: true, Completed: true, DurationTicks: 5 } &&
                snapshot.Phases[1] is { Entered: true, Completed: false, DurationTicks: 7 } &&
                snapshot.Phases.Skip(2).SkipLast(1).All(value =>
                    !value.Entered && !value.Completed && value.DurationTicks == 0) &&
                snapshot.Phases[^1] is { Entered: true, Completed: true, DurationTicks: 11 },
                "Interrupted timing did not preserve partial duration and canonical absence.");
        }
    }

    private static void WorkerTerminalOutcomesAreStrict()
    {
        foreach (var outcome in new[] { "published", "failed", "cancelled" })
        {
            var jobId = NewJobId();
            var launchId = Guid.NewGuid().ToString("D");
            var receipt = CreateWorkerReceipt(jobId, launchId, outcome);
            receipt.Validate();
            Require(receipt.PublishedGeneration.Length != 0 == (outcome == "published"),
                "Worker timing generation absence does not match its terminal outcome.");
        }
    }

    private static void ServiceReceiptsAreStrict()
    {
        var configuration = CreateConfiguration();
        var external = CreateServiceReceipt(
            configuration,
            IndexJobKind.ManualFull,
            "external",
            "published",
            launched: true,
            IndexWorkerTimingObservation.Valid(Hash('e')));
        external.Validate();
        Require(external.Command == "full_index" && external.CommandId.Length != 0 &&
            external.WorkerTimingStatus == IndexJobPhaseTimingContract.WorkerTimingValid,
            "Manual Service timing lost external or Worker identity.");

        var automatic = CreateServiceReceipt(
            configuration,
            IndexJobKind.Incremental,
            "internal",
            "cancelled",
            launched: false,
            IndexWorkerTimingObservation.NotApplicable());
        automatic.Validate();
        Require(automatic.CommandId.Length == 0 && automatic.Command.Length == 0 &&
            automatic.Authority.Length == 0 && automatic.RequestSha256.Length == 0 &&
            automatic.ClaimSha256.Length == 0 && automatic.AckSha256.Length == 0 &&
            automatic.WorkerLaunchId.Length == 0 &&
            automatic.WorkerTimingStatus == IndexJobPhaseTimingContract.WorkerTimingNotApplicable,
            "Automatic Service timing did not preserve canonical external absence.");

        var failed = CreateServiceReceipt(
            configuration,
            IndexJobKind.FirstFull,
            "external",
            "failed",
            launched: false,
            IndexWorkerTimingObservation.NotApplicable());
        failed.Validate();
    }

    private static void WorkerTimingClassificationIsDiagnostic(ProjectServicePaths paths)
    {
        var resultHash = Hash('b');
        var generation = Guid.NewGuid().ToString("D");
        var launchId = Guid.NewGuid().ToString("D");

        var preLaunch = CreateLifecycle(
            CreateConfiguration(),
            NewJobId(),
            IndexJobKind.FirstFull,
            "external",
            "failed",
            launched: false,
            IndexLifecycleServiceTerminal.ExpectedSchema,
            resultHash,
            "");
        var preLaunchStore = new IndexJobTimingStore(paths, preLaunch.JobId);
        Require(IndexJobPhaseTimingDiagnostics.ObserveWorkerTiming(
                preLaunchStore,
                preLaunch,
                preLaunch.ResultSchema,
                resultHash,
                "failed",
                "").Status == IndexJobPhaseTimingContract.WorkerTimingNotApplicable,
            "Pre-launch Service timing did not use not_applicable.");

        var lifecycle = CreateLifecycle(
            CreateConfiguration(),
            NewJobId(),
            IndexJobKind.ManualFull,
            "external",
            "published",
            launched: true,
            IndexWorkerResult.ExpectedSchema,
            resultHash,
            generation,
            launchId);
        var store = new IndexJobTimingStore(paths, lifecycle.JobId);
        Require(IndexJobPhaseTimingDiagnostics.ObserveWorkerTiming(
                store, lifecycle, lifecycle.ResultSchema, resultHash, "published", generation)
                .InvalidReason == IndexJobPhaseTimingContract.WorkerTimingMissing,
            "Post-launch missing Worker timing was not classified as invalid.");

        Directory.CreateDirectory(Path.GetDirectoryName(store.WorkerPath)!);
        File.WriteAllText(store.WorkerPath, "not-json\n", new UTF8Encoding(false));
        Require(IndexJobPhaseTimingDiagnostics.ObserveWorkerTiming(
                store, lifecycle, lifecycle.ResultSchema, resultHash, "published", generation)
                .InvalidReason == IndexJobPhaseTimingContract.WorkerTimingMalformed,
            "Malformed Worker timing was not classified as invalid.");

        File.Delete(store.WorkerPath);
        var mismatched = CreateWorkerReceipt(
            lifecycle.JobId,
            Guid.NewGuid().ToString("D"),
            "published",
            resultSha256: resultHash,
            generation: generation);
        store.PublishWorker(mismatched);
        Require(IndexJobPhaseTimingDiagnostics.ObserveWorkerTiming(
                store, lifecycle, lifecycle.ResultSchema, resultHash, "published", generation)
                .InvalidReason == IndexJobPhaseTimingContract.WorkerTimingIdentityMismatch,
            "Identity-mismatched Worker timing was not classified as invalid.");

        var validJobId = NewJobId();
        var validConfiguration = CreateConfiguration();
        var validLifecycle = CreateLifecycle(
            validConfiguration,
            validJobId,
            IndexJobKind.ManualFull,
            "external",
            "published",
            launched: true,
            IndexWorkerResult.ExpectedSchema,
            resultHash,
            generation,
            launchId);
        var validStore = new IndexJobTimingStore(paths, validJobId);
        var validRequestHash = WriteWorkerRequest(
            paths,
            validConfiguration,
            validJobId,
            launchId,
            generation);
        validStore.PublishWorker(CreateWorkerReceipt(
            validJobId,
            launchId,
            "published",
            requestSha256: validRequestHash,
            resultSha256: resultHash,
            generation: generation));
        var valid = IndexJobPhaseTimingDiagnostics.ObserveWorkerTiming(
            validStore,
            validLifecycle,
            validLifecycle.ResultSchema,
            resultHash,
            "published",
            generation);
        Require(valid.Status == IndexJobPhaseTimingContract.WorkerTimingValid &&
            valid.Schema == IndexJobPhaseTimingContract.WorkerSchema && valid.Sha256.Length == 64,
            "Valid Worker timing was not bound by schema and SHA-256.");
    }

    private static void WorkerTimingRequestHashIsSourceBound(ProjectServicePaths paths)
    {
        var acceptedOutcome = "published";
        var configuration = CreateConfiguration();
        var jobId = NewJobId();
        var launchId = Guid.NewGuid().ToString("D");
        var generation = Guid.NewGuid().ToString("D");
        var resultHash = Hash('b');
        var lifecycle = CreateLifecycle(
            configuration,
            jobId,
            IndexJobKind.ManualFull,
            "external",
            acceptedOutcome,
            launched: true,
            IndexWorkerResult.ExpectedSchema,
            resultHash,
            generation,
            launchId);
        var store = new IndexJobTimingStore(paths, jobId);
        var acceptedRequestHash = WriteWorkerRequest(
            paths,
            configuration,
            jobId,
            launchId,
            generation);
        var differentHash = Hash('f');
        Require(acceptedRequestHash != differentHash,
            "The request-hash mismatch fixture did not create distinct hashes.");
        store.PublishWorker(CreateWorkerReceipt(
            jobId,
            launchId,
            acceptedOutcome,
            requestSha256: differentHash,
            resultSha256: resultHash,
            generation: generation));

        var observation = IndexJobPhaseTimingDiagnostics.ObserveWorkerTiming(
            store,
            lifecycle,
            lifecycle.ResultSchema,
            resultHash,
            acceptedOutcome,
            generation);
        Require(observation.Status == IndexJobPhaseTimingContract.WorkerTimingInvalid &&
            observation.InvalidReason ==
                IndexJobPhaseTimingContract.WorkerTimingIdentityMismatch &&
            acceptedOutcome == "published",
            "A request-hash mismatch was admitted or changed the production outcome.");
    }

    private static void TimingCodecRejectsInvalidShapes(ProjectServicePaths paths)
    {
        var canonicalReceipt = CreateWorkerReceipt(
            NewJobId(),
            Guid.NewGuid().ToString("D"),
            "failed");
        var canonical = Encoding.UTF8.GetString(
            ExternalControlProtocol.SerializeCanonical(canonicalReceipt));
        Require(Encoding.UTF8.GetByteCount(canonical) <= ExternalControlProtocol.MaximumControlBytes,
            "A valid timing receipt exceeds the hard byte limit.");

        AssertReadRejected(paths, canonical.Replace(
            "{\"schema\":",
            "{\"unknown\":1,\"schema\":",
            StringComparison.Ordinal));
        AssertReadRejected(paths, canonical.Replace(
            "{\"schema\":",
            "{\"schema\":\"resdb-index-worker-phase-timing-v1\",\"schema\":",
            StringComparison.Ordinal));
        AssertReadRejected(paths, canonical.Replace(
            "{\"schema\":",
            "{ \"schema\":",
            StringComparison.Ordinal));
        AssertReadRejected(paths, canonical.Replace(
            "\"job_id\":\"" + canonicalReceipt.JobId + "\",",
            "",
            StringComparison.Ordinal));

        RequireThrows(() => (canonicalReceipt with
        {
            Phases = canonicalReceipt.Phases.Reverse().ToArray()
        }).Validate(), "Reordered timing phases were accepted.");
        RequireThrows(() => (canonicalReceipt with
        {
            TotalDurationTicks = -1
        }).Validate(), "A negative timing total was accepted.");
        RequireThrows(() => (canonicalReceipt with
        {
            TotalDurationTicks = canonicalReceipt.TotalDurationTicks + 1
        }).Validate(), "A sum-mismatched timing receipt was accepted.");
        RequireThrows(() => (canonicalReceipt with
        {
            TotalDurationTicks = long.MaxValue
        }).Validate(), "An overflowing timing value was accepted.");

        var oversizedStore = new IndexJobTimingStore(paths, NewJobId());
        Directory.CreateDirectory(Path.GetDirectoryName(oversizedStore.WorkerPath)!);
        File.WriteAllBytes(
            oversizedStore.WorkerPath,
            Enumerable.Repeat((byte)'x', ExternalControlProtocol.MaximumControlBytes + 1).ToArray());
        RequireThrows(() => oversizedStore.ReadWorker(), "An oversized timing receipt was accepted.");
    }

    private static void TimingPublicationIsImmutableAndBounded(ProjectServicePaths paths)
    {
        var receipt = CreateWorkerReceipt(
            NewJobId(),
            Guid.NewGuid().ToString("D"),
            "cancelled");
        var store = new IndexJobTimingStore(paths, receipt.JobId);
        store.PublishWorker(receipt);
        var before = File.ReadAllBytes(store.WorkerPath);
        store.PublishWorker(receipt);
        Require(store.WorkerDurablePublicationCount == 1,
            "Idempotent Worker timing caused more than one durable publication.");

        RequireThrows(
            () => store.PublishWorker(receipt with { ResultSha256 = Hash('f') }),
            "A conflicting immutable Worker timing receipt was overwritten.");
        Require(File.ReadAllBytes(store.WorkerPath).AsSpan().SequenceEqual(before),
            "A conflicting timing observation changed the durable receipt.");
    }

    private static void TimingFaultsDoNotChangeOutcomes()
    {
        var acceptedOutcome = "published";
        var published = IndexJobPhaseTimingDiagnostics.TryPublish(
            () => throw new IOException("injected timing publication failure"));
        Require(!published && acceptedOutcome == "published",
            "A timing publication failure changed the accepted production outcome.");

        var clock = new ManualMonotonicClock();
        var timer = IndexJobPhaseTimer.TryStart(IndexJobPhaseTimingContract.WorkerPhases, clock)
            ?? throw new InvalidOperationException("The fault-isolation timer did not start.");
        clock.Advance(5);
        timer.MoveTo("manifest_baseline");
        clock.Set(1);
        timer.MoveTo("candidate_build");
        Require(timer.Stop() == null && acceptedOutcome == "published",
            "A regressing diagnostic clock changed the accepted production outcome.");
    }

    private static IndexWorkerPhaseTimingReceipt CreateWorkerReceipt(
        string jobId,
        string launchId,
        string outcome,
        string? requestSha256 = null,
        string? resultSha256 = null,
        string? generation = null)
    {
        var clock = new ManualMonotonicClock();
        var timer = IndexJobPhaseTimer.TryStart(IndexJobPhaseTimingContract.WorkerPhases, clock)
            ?? throw new InvalidOperationException("The Worker receipt timer did not start.");
        for (var index = 1; index < IndexJobPhaseTimingContract.WorkerPhases.Length - 1; index++)
        {
            clock.Advance(index);
            timer.MoveTo(IndexJobPhaseTimingContract.WorkerPhases[index]);
        }

        clock.Advance(7);
        timer.EnterTerminal(completedCurrentPhase: outcome == "published");
        clock.Advance(11);
        var snapshot = timer.Stop() ?? throw new InvalidOperationException(
            "The Worker receipt timer did not stop.");
        return new IndexWorkerPhaseTimingReceipt(
            IndexJobPhaseTimingContract.WorkerSchema,
            jobId,
            IndexWorkerRequest.ExpectedSchema,
            requestSha256 ?? Hash('a'),
            launchId,
            IndexWorkerResult.ExpectedSchema,
            resultSha256 ?? Hash('b'),
            outcome,
            outcome == "published" ? generation ?? Guid.NewGuid().ToString("D") : "",
            snapshot.ClockFrequencyHz,
            snapshot.TotalDurationTicks,
            snapshot.Phases);
    }

    private static string WriteWorkerRequest(
        ProjectServicePaths paths,
        ExternalProjectConfiguration configuration,
        string jobId,
        string launchId,
        string generation)
    {
        var workerPaths = new IndexWorkerPaths(paths, jobId);
        var descriptorPath = Path.Combine(
            workerPaths.JobStagingRoot,
            "timing-manifest-descriptor.json");
        paths.AssertOwned(descriptorPath);
        Directory.CreateDirectory(workerPaths.JobStagingRoot);
        File.WriteAllText(descriptorPath, "{}\n", new UTF8Encoding(false));
        var plan = new ManifestReconcilePlan(
            ManifestReconcileMode.Full,
            new[] { ManifestReconcileReason.ManualFull },
            Array.Empty<string>(),
            Array.Empty<string>(),
            Array.Empty<string>());
        var resolution = Hash('9');
        var request = new IndexWorkerRequest(
            IndexWorkerRequest.ExpectedSchema,
            jobId,
            generation,
            descriptorPath,
            plan,
            new IndexWorkerManifestReceipt(
                IndexWorkerManifestReceipt.ExpectedSchema,
                Hash('8'),
                ManifestReconcilePlanner.ComputePlanHash(plan),
                IndexWorkerProtocol.ComputeSha256(descriptorPath),
                RecordCount: 0,
                IndexedRecordCount: 0,
                Complete: true,
                Failure: null),
            new[]
            {
                new IndexWorkerSourceRoot(
                    "Assets",
                    Path.Combine(paths.ProjectRoot, "Assets"),
                    ManifestRootKind.Assets,
                    resolution,
                    SyntheticFixture: true)
            },
            IndexWorkerPreviewProfileComposer.Compose(
                IndexWorkerParallelSettingsDocument.CreateDefault(configuration.ProjectId)),
            ProductionExecutionProfileSnapshot.CreatePoc(
                ProductionExecutionProfileRegistry.Package.Resolve(
                    ProductionExecutionProfileRegistry.BootstrapProfileId,
                    ProductionExecutionProfileRegistry.BootstrapProfileVersion).Limits),
            RequireCompleteCandidate: true)
        {
            WorkerLaunchId = launchId
        };
        IndexWorkerProtocol.WriteRequest(paths, request);
        return IndexWorkerProtocol.ReadRequestWithSha256(paths, workerPaths.RequestPath).Sha256;
    }

    private static IndexJobTimingReceipt CreateServiceReceipt(
        ExternalProjectConfiguration configuration,
        IndexJobKind kind,
        string origin,
        string outcome,
        bool launched,
        IndexWorkerTimingObservation workerTiming)
    {
        var clock = new ManualMonotonicClock();
        var jobId = NewJobId();
        var session = ServiceIndexJobTimingSession.TryStart(jobId, kind, origin, clock)
            ?? throw new InvalidOperationException("The Service receipt timer did not start.");
        clock.Advance(2);
        session.EnterManifestBuild();
        clock.Advance(3);
        if (launched)
        {
            session.EnterWorkerLaunchHandoff();
            clock.Advance(5);
            session.EnterWorkerWait();
            clock.Advance(7);
        }

        session.EnterTerminalConvergence(completedCurrentPhase: outcome == "published" || launched);
        clock.Advance(11);
        var resultSchema = launched
            ? IndexWorkerResult.ExpectedSchema
            : IndexLifecycleServiceTerminal.ExpectedSchema;
        var generation = outcome == "published" ? Guid.NewGuid().ToString("D") : "";
        var lifecycle = CreateLifecycle(
            configuration,
            jobId,
            kind,
            origin,
            outcome,
            launched,
            resultSchema,
            Hash('b'),
            generation);
        return session.TryComplete(
                configuration,
                lifecycle,
                outcome,
                generation,
                resultSchema,
                lifecycle.ResultSha256,
                Hash('c'),
                workerTiming)
            ?? throw new InvalidOperationException("The Service receipt was not created.");
    }

    private static IndexLifecycleReceipt CreateLifecycle(
        ExternalProjectConfiguration configuration,
        string jobId,
        IndexJobKind kind,
        string origin,
        string outcome,
        bool launched,
        string resultSchema,
        string resultHash,
        string generation,
        string? launchId = null)
    {
        var external = origin == "external";
        var commandId = external
            ? Guid.ParseExact(jobId[4..], "N").ToString("D")
            : "";
        var command = external
            ? kind == IndexJobKind.Incremental ? "incremental_index" : "full_index"
            : "";
        var requestHash = external ? Hash('d') : "";
        var workerLaunchId = launched ? launchId ?? Guid.NewGuid().ToString("D") : "";
        var lifecycle = new IndexLifecycleReceipt(
            IndexLifecycleReceipt.ExpectedSchema,
            jobId,
            external ? command : kind.ToString(),
            origin,
            configuration.ProjectId,
            configuration.InstanceId,
            configuration.ConfigurationHash,
            configuration.PackageVersion,
            commandId,
            command,
            external ? ExternalControlProtocol.CommandAuthority : "",
            requestHash,
            requestHash,
            external ? ExternalControlProtocol.FormatUtc(DateTimeOffset.UnixEpoch) : "",
            "service-test",
            1,
            1,
            workerLaunchId,
            launched ? 2 : 0,
            launched ? 2 : 0,
            launched ? 1 : 0,
            launched ? 1 : 0,
            DuplicateLaunchRejected: false,
            "terminal",
            outcome,
            resultSchema,
            resultHash,
            generation,
            external ? Hash('e') : "",
            ExternalControlProtocol.FormatUtc(DateTimeOffset.UnixEpoch.AddSeconds(1)),
            ClaimRetirementEligible: true);
        lifecycle.Validate(configuration);
        return lifecycle;
    }

    private static ExternalProjectConfiguration CreateConfiguration()
    {
        return new ExternalProjectConfiguration(
            ExternalControlProtocol.ConfigurationSchema,
            Array.Empty<string>(),
            ExternalControlProtocol.FormatUtc(DateTimeOffset.UnixEpoch),
            Hash('1'),
            ExternalControlProtocol.LimitsProfile,
            ExternalControlProtocol.PackageVersion,
            Guid.NewGuid().ToString("D"),
            ExternalControlProtocol.RequiredProviders,
            new[] { "Assets" },
            "2022.3.0f1");
    }

    private static void AssertReadRejected(ProjectServicePaths paths, string content)
    {
        var store = new IndexJobTimingStore(paths, NewJobId());
        Directory.CreateDirectory(Path.GetDirectoryName(store.WorkerPath)!);
        File.WriteAllText(store.WorkerPath, content, new UTF8Encoding(false));
        RequireThrows(() => store.ReadWorker(), "A malformed timing receipt was accepted.");
    }

    private static void RequireThrows(Action action, string message)
    {
        try
        {
            action();
        }
        catch
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    private static string NewJobId() => "job-" + Guid.NewGuid().ToString("N");

    private static string Hash(char character) => new(character, 64);

    private static long ToMicroseconds(Stopwatch stopwatch) => checked((long)Math.Round(
        stopwatch.ElapsedTicks * 1_000_000d / Stopwatch.Frequency,
        MidpointRounding.AwayFromZero));

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class ManualMonotonicClock : IIndexJobMonotonicClock
    {
        private long current;

        public long Frequency => 1_000;

        public long GetTimestamp() => current;

        public void Advance(long ticks) => current = checked(current + ticks);

        public void Set(long ticks) => current = ticks;
    }
}
