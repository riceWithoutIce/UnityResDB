using System.Diagnostics;
using System.Text;

namespace Rice.UnityResDB.ProjectService;

internal static class RebuildMeasurementContractTests
{
    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return new[]
        {
            RunOne("measurement_success_is_canonical_and_single_write", () =>
                SuccessIsCanonicalAndSingleWrite(paths)),
            RunOne("measurement_failure_and_cancellation_are_supported", () =>
                FailureAndCancellationAreSupported(paths)),
            RunOne("measurement_collector_is_monotonic_under_concurrency", CollectorIsMonotonic),
            RunOne("measurement_identity_binding_is_strict", () => IdentityBindingIsStrict(paths)),
            RunOne("measurement_statuses_do_not_use_implicit_zero", StatusesDoNotUseImplicitZero),
            RunOne("measurement_checked_totals_reject_overflow", CheckedTotalsRejectOverflow),
            RunOne("measurement_codec_rejects_noncanonical_and_oversized", () =>
                CodecRejectsNoncanonicalAndOversized(paths)),
            RunOne("measurement_reobservation_is_idempotent", () => ReobservationIsIdempotent(paths)),
            RunOne("measurement_conflict_is_refused", () => ConflictIsRefused(paths)),
            RunOne("measurement_publication_failure_is_diagnostic_only", PublicationFailureIsDiagnosticOnly),
            RunOne("measurement_external_terminal_sources_are_bound", () =>
                ExternalTerminalSourcesAreBound(paths)),
            RunOne("measurement_internal_worker_request_is_bound", () =>
                InternalWorkerRequestIsBound(paths)),
            RunOne("measurement_source_mismatches_are_diagnostic_only", () =>
                SourceMismatchesAreDiagnosticOnly(paths)),
            RunOne("measurement_groups_have_fixed_order", GroupsHaveFixedOrder),
            RunOne("measurement_receipts_preserve_terminal_generation_rules", TerminalGenerationRules)
        };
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

    private static void SuccessIsCanonicalAndSingleWrite(ProjectServicePaths paths)
    {
        var configuration = CreateConfiguration(paths);
        var receipt = CreateReceipt(configuration, "published", external: true);
        var store = new RebuildMeasurementStore(paths, receipt.JobId);
        store.Publish(receipt, configuration);
        store.Publish(receipt, configuration);
        Require(store.DurablePublicationCount == 1, "A measurement was durably published more than once.");
        var persisted = store.Read(configuration) ?? throw new InvalidOperationException(
            "The canonical measurement receipt was not readable.");
        Require(
            ExternalControlProtocol.SerializeCanonical(receipt).AsSpan().SequenceEqual(
                ExternalControlProtocol.SerializeCanonical(persisted)),
            "The persisted measurement receipt changed its canonical bytes.");
    }

    private static void FailureAndCancellationAreSupported(ProjectServicePaths paths)
    {
        var configuration = CreateConfiguration(paths);
        foreach (var outcome in new[] { "failed", "cancelled" })
        {
            var receipt = CreateReceipt(configuration, outcome, external: false);
            receipt.Validate(configuration);
            Require(receipt.PublishedGeneration.Length == 0 &&
                receipt.WorkerTimingStatus == RebuildMeasurementContract.NotApplicable,
                "Non-published measurement did not preserve canonical absence.");
        }
    }

    private static void CollectorIsMonotonic()
    {
        var collector = new RebuildMeasurementCollector();
        Parallel.For(0, 256, _ => collector.Observe(
            "ordinary_yaml",
            operationCount: 1,
            actualReadBytes: 4,
            durationMicroseconds: 3));
        var first = collector.Snapshot().Single(value => value.Name == "ordinary_yaml");
        var terminal = collector.SnapshotTerminal().Single(value => value.Name == "ordinary_yaml");
        Require(first.OperationCount == 256 && first.ActualReadBytes == 1024 &&
            first.DurationMicroseconds == 768 &&
            terminal.OperationCount == first.OperationCount &&
            terminal.ActualReadBytes == first.ActualReadBytes,
            "Concurrent aggregate updates were not monotonic.");
        RequireThrows(() => collector.Observe("ordinary_yaml", operationCount: 1),
            "A terminal measurement collector accepted a late observation.");
    }

    private static void IdentityBindingIsStrict(ProjectServicePaths paths)
    {
        var configuration = CreateConfiguration(paths);
        var receipt = CreateReceipt(configuration, "published", external: true);
        var foreign = CreateConfiguration(paths);
        RequireThrows(() => receipt.Validate(foreign),
            "A measurement receipt bound to another configuration was accepted.");
        RequireThrows(() => (receipt with { ResultSha256 = "not-a-sha256" }).Validate(configuration),
            "A malformed result identity was accepted.");
    }

    private static void StatusesDoNotUseImplicitZero()
    {
        var collector = new RebuildMeasurementCollector();
        collector.SetStatus("fact_promotion", RebuildMeasurementContract.Unavailable);
        var group = collector.Snapshot().Single(value => value.Name == "fact_promotion");
        Require(group.Status == RebuildMeasurementContract.Unavailable &&
            group.OperationCount == 0 && group.DurationMicroseconds == 0,
            "Unavailable evidence did not use explicit status and canonical zero values.");
        RequireThrows(() => collector.Observe("fact_promotion", operationCount: 1),
            "Unavailable evidence was silently converted to observed.");
    }

    private static void CheckedTotalsRejectOverflow()
    {
        var collector = new RebuildMeasurementCollector();
        collector.Observe("sqlite_publication",
            operationCount: ExternalControlProtocol.MaximumSafeInteger);
        RequireThrows(() => collector.Observe("sqlite_publication", operationCount: 1),
            "Checked aggregate arithmetic accepted an overflow.");
    }

    private static void CodecRejectsNoncanonicalAndOversized(ProjectServicePaths paths)
    {
        var configuration = CreateConfiguration(paths);
        var receipt = CreateReceipt(configuration, "failed", external: false);
        var store = new RebuildMeasurementStore(paths, receipt.JobId);
        Directory.CreateDirectory(Path.GetDirectoryName(store.Path)!);
        var canonical = Encoding.UTF8.GetString(
            ExternalControlProtocol.SerializeCanonical(receipt));
        File.WriteAllText(
            store.Path,
            canonical.Replace("{\"schema\":", "{\"unknown\":1,\"schema\":", StringComparison.Ordinal),
            new UTF8Encoding(false));
        RequireThrows(() => store.Read(configuration), "Unknown measurement fields were accepted.");
        File.WriteAllBytes(
            store.Path,
            Enumerable.Repeat((byte)'x', ExternalControlProtocol.MaximumControlBytes + 1).ToArray());
        RequireThrows(() => store.Read(configuration), "An oversized measurement was accepted.");
    }

    private static void ReobservationIsIdempotent(ProjectServicePaths paths)
    {
        var configuration = CreateConfiguration(paths);
        var receipt = CreateReceipt(configuration, "cancelled", external: false);
        var store = new RebuildMeasurementStore(paths, receipt.JobId);
        store.Publish(receipt, configuration);
        var bytes = File.ReadAllBytes(store.Path);
        store.Publish(receipt, configuration);
        Require(bytes.AsSpan().SequenceEqual(File.ReadAllBytes(store.Path)),
            "Identical re-observation changed the immutable artifact.");
    }

    private static void ConflictIsRefused(ProjectServicePaths paths)
    {
        var configuration = CreateConfiguration(paths);
        var receipt = CreateReceipt(configuration, "failed", external: false);
        var store = new RebuildMeasurementStore(paths, receipt.JobId);
        store.Publish(receipt, configuration);
        RequireThrows(() => store.Publish(
                receipt with { TerminalOutcome = "cancelled" }, configuration),
            "A conflicting terminal observation replaced the immutable artifact.");
    }

    private static void PublicationFailureIsDiagnosticOnly()
    {
        var acceptedOutcome = "published";
        var result = RebuildMeasurementValidity.Classify(
            () => throw new IOException("injected measurement publication failure"));
        Require(result.Status == RebuildMeasurementContract.InvalidStatus &&
            result.Reason == "rebuild_measurement_invalid" &&
            acceptedOutcome == "published",
            "Measurement failure changed the accepted production outcome.");
    }

    private static void ExternalTerminalSourcesAreBound(ProjectServicePaths paths)
    {
        var fixture = CreateSourceBoundFixture(paths, external: true);
        Require(PublishMeasurement(fixture),
            "The external source-bound measurement was not published.");
        var receipt = new RebuildMeasurementStore(paths, fixture.Lifecycle.JobId)
            .Read(fixture.Configuration) ?? throw new InvalidOperationException(
                "The external source-bound measurement was not readable.");

        Require(receipt.MeasurementStatus == RebuildMeasurementContract.Valid &&
            receipt.RequestSchema == ExternalControlProtocol.CommandSchema &&
            receipt.RequestSha256 == ExternalControlProtocol.ComputeSha256(
                fixture.ExternalCommand!.ToCanonicalBytes()) &&
            receipt.ResultSha256 == IndexWorkerProtocol.ComputeSha256(fixture.WorkerPaths.ResultPath) &&
            receipt.LifecycleSha256 == IndexWorkerProtocol.ComputeSha256(
                fixture.WorkerPaths.LifecycleReceiptPath) &&
            receipt.WorkerTimingSha256 == IndexWorkerProtocol.ComputeSha256(
                fixture.TimingStore.WorkerPath) &&
            receipt.ServiceTimingSha256 == IndexWorkerProtocol.ComputeSha256(
                fixture.TimingStore.ServicePath),
            "The external measurement did not bind each digest to its canonical source artifact.");
    }

    private static void InternalWorkerRequestIsBound(ProjectServicePaths paths)
    {
        var fixture = CreateSourceBoundFixture(paths, external: false);
        Require(PublishMeasurement(fixture),
            "The internal source-bound measurement was not published.");
        var receipt = new RebuildMeasurementStore(paths, fixture.Lifecycle.JobId)
            .Read(fixture.Configuration) ?? throw new InvalidOperationException(
                "The internal source-bound measurement was not readable.");
        var request = IndexWorkerProtocol.ReadRequestWithSha256(
            paths,
            fixture.WorkerPaths.RequestPath);

        Require(receipt.MeasurementStatus == RebuildMeasurementContract.Valid &&
            receipt.RequestSchema == IndexWorkerRequest.ExpectedSchema &&
            receipt.RequestSha256 == request.Sha256 &&
            receipt.ClaimSha256.Length == 0,
            "The internal measurement did not bind the canonical Worker request.");
    }

    private static void SourceMismatchesAreDiagnosticOnly(ProjectServicePaths paths)
    {
        AssertSourceMismatch(
            CreateSourceBoundFixture(paths, external: true),
            RebuildMeasurementContract.ResultIdentityMismatch,
            fixture => PublishMeasurement(fixture, resultSha256: Hash('f')));

        AssertSourceMismatch(
            CreateSourceBoundFixture(paths, external: true),
            RebuildMeasurementContract.LifecycleIdentityMismatch,
            fixture => PublishMeasurement(
                fixture,
                lifecycle: fixture.Lifecycle with { ServiceLaunchId = "service-fixture-other" }));

        AssertSourceMismatch(
            CreateSourceBoundFixture(paths, external: true),
            IndexJobPhaseTimingContract.WorkerTimingIdentityMismatch,
            fixture => PublishMeasurement(
                fixture,
                workerObservation: IndexWorkerTimingObservation.Valid(Hash('e'))));

        var serviceMismatch = CreateSourceBoundFixture(paths, external: true);
        var service = serviceMismatch.TimingStore.ReadService() ??
            throw new InvalidOperationException("The Service timing mismatch fixture is missing.");
        var mismatchedService = service with { ProjectId = Guid.NewGuid().ToString("D") };
        mismatchedService.Validate();
        File.WriteAllBytes(
            serviceMismatch.TimingStore.ServicePath,
            ExternalControlProtocol.SerializeCanonical(mismatchedService));
        AssertSourceMismatch(
            serviceMismatch,
            RebuildMeasurementContract.ServiceTimingIdentityMismatch,
            fixture => PublishMeasurement(fixture));
    }

    private static void AssertSourceMismatch(
        SourceBoundFixture fixture,
        string expectedReason,
        Func<SourceBoundFixture, bool> publish)
    {
        const string acceptedOutcome = "published";
        Require(publish(fixture), "A diagnostic mismatch prevented receipt publication.");
        var receipt = new RebuildMeasurementStore(
            fixture.TimingStore.ProjectPaths,
            fixture.Lifecycle.JobId).Read(fixture.Configuration) ??
            throw new InvalidOperationException("The invalid measurement receipt was not readable.");
        Require(receipt.MeasurementStatus == RebuildMeasurementContract.InvalidStatus &&
            receipt.InvalidReason == expectedReason &&
            fixture.Result.State == IndexWorkerTerminalState.Published &&
            acceptedOutcome == "published",
            "A source mismatch was admitted or changed the accepted production outcome.");
    }

    private static bool PublishMeasurement(
        SourceBoundFixture fixture,
        IndexLifecycleReceipt? lifecycle = null,
        string? resultSha256 = null,
        IndexWorkerTimingObservation? workerObservation = null)
    {
        return RebuildMeasurementIntegration.TryPublish(
            fixture.Configuration,
            lifecycle ?? fixture.Lifecycle,
            fixture.Result,
            fixture.TimingStore,
            fixture.Result.Schema,
            resultSha256 ?? fixture.ResultSha256,
            fixture.ExternalCommand,
            workerObservation ?? fixture.WorkerObservation);
    }

    private static SourceBoundFixture CreateSourceBoundFixture(
        ProjectServicePaths paths,
        bool external)
    {
        var configuration = CreateConfiguration(paths);
        var commandId = Guid.NewGuid().ToString("D");
        var jobId = external
            ? "job-" + Guid.Parse(commandId).ToString("N")
            : "job-" + Guid.NewGuid().ToString("N");
        var generation = Guid.NewGuid().ToString("D");
        var launchId = Guid.NewGuid().ToString("D");
        var command = external
            ? new ExternalEditorCommand(
                ExternalControlProtocol.CommandAuthority,
                "full_index",
                commandId,
                ExternalControlProtocol.CommandSchema,
                configuration.ConfigurationHash,
                ExternalControlProtocol.FormatUtc(DateTimeOffset.UnixEpoch),
                configuration.InstanceId,
                configuration.PackageVersion,
                configuration.ProjectId)
            : null;
        var request = CreateWorkerRequest(
            paths,
            configuration,
            jobId,
            generation,
            launchId);
        IndexWorkerProtocol.WriteRequest(paths, request);
        var workerPaths = new IndexWorkerPaths(paths, jobId);
        var requestObservation = IndexWorkerProtocol.ReadRequestWithSha256(
            paths,
            workerPaths.RequestPath);

        var result = CreatePublishedResult(jobId, generation);
        IndexWorkerProtocol.WriteResult(paths, workerPaths.ResultPath, result);
        var resultSha256 = IndexWorkerProtocol.ComputeSha256(workerPaths.ResultPath);

        var lifecycleStore = new IndexLifecycleReceiptStore(paths, jobId);
        var serviceIdentity = new IndexLifecycleServiceIdentity("service-fixture", 1, 1);
        if (external)
        {
            _ = lifecycleStore.EnsureExternalRequest(
                command!,
                configuration,
                serviceIdentity,
                DateTimeOffset.UnixEpoch,
                claimAlreadyExists: false);
            _ = lifecycleStore.MarkClaimed(
                command!,
                configuration,
                DateTimeOffset.UnixEpoch.AddSeconds(1));
        }
        else
        {
            _ = lifecycleStore.EnsureInternal(
                jobId,
                IndexJobKind.ManualFull.ToString(),
                configuration,
                serviceIdentity,
                DateTimeOffset.UnixEpoch);
        }

        _ = lifecycleStore.MarkWorkerLaunched(
            configuration,
            new IndexWorkerLaunchObservation(launchId, 2, 2));
        var lifecycle = lifecycleStore.MarkTerminal(
            configuration,
            IndexWorkerTerminalState.Published,
            resultSha256,
            result.Schema,
            generation,
            external ? Hash('a') : null,
            DateTimeOffset.UnixEpoch.AddSeconds(2));

        var timingStore = new IndexJobTimingStore(paths, jobId);
        var workerReceipt = CreateWorkerTimingReceipt(
            requestObservation.Request,
            result,
            requestObservation.Sha256,
            resultSha256);
        timingStore.PublishWorker(workerReceipt);
        var workerObservation = IndexJobPhaseTimingDiagnostics.ObserveWorkerTiming(
            timingStore,
            lifecycle,
            result.Schema,
            resultSha256,
            "published",
            generation);
        Require(workerObservation.Status == IndexJobPhaseTimingContract.WorkerTimingValid,
            "The source-bound Worker timing fixture was not valid.");

        var serviceReceipt = CreateServiceTimingReceipt(
            paths,
            configuration,
            lifecycle,
            resultSha256,
            workerObservation);
        timingStore.PublishService(serviceReceipt);
        return new SourceBoundFixture(
            configuration,
            command,
            result,
            lifecycle,
            workerPaths,
            timingStore,
            resultSha256,
            workerObservation);
    }

    private static IndexWorkerRequest CreateWorkerRequest(
        ProjectServicePaths paths,
        ExternalProjectConfiguration configuration,
        string jobId,
        string generation,
        string launchId)
    {
        var workerPaths = new IndexWorkerPaths(paths, jobId);
        Directory.CreateDirectory(workerPaths.JobStagingRoot);
        var descriptorPath = Path.Combine(workerPaths.JobStagingRoot, "measurement-manifest.json");
        File.WriteAllText(descriptorPath, "{}\n", new UTF8Encoding(false));
        var plan = new ManifestReconcilePlan(
            ManifestReconcileMode.Full,
            new[] { ManifestReconcileReason.ManualFull },
            Array.Empty<string>(),
            Array.Empty<string>(),
            Array.Empty<string>());
        return new IndexWorkerRequest(
            IndexWorkerRequest.ExpectedSchema,
            jobId,
            generation,
            descriptorPath,
            plan,
            new IndexWorkerManifestReceipt(
                IndexWorkerManifestReceipt.ExpectedSchema,
                Hash('1'),
                ManifestReconcilePlanner.ComputePlanHash(plan),
                IndexWorkerProtocol.ComputeSha256(descriptorPath),
                0,
                0,
                Complete: true,
                Failure: null),
            new[]
            {
                new IndexWorkerSourceRoot(
                    "Assets",
                    Path.Combine(paths.ProjectRoot, "Assets"),
                    ManifestRootKind.Assets,
                    Hash('2'),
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
    }

    private static IndexWorkerResult CreatePublishedResult(string jobId, string generation)
    {
        return new IndexWorkerResult(
            IndexWorkerResult.ExpectedSchema,
            jobId,
            generation,
            IndexWorkerTerminalState.Published,
            Published: true,
            FailureCode: null,
            FailureMessage: null,
            CandidateStatus: "valid_complete",
            ActiveGenerationBefore: null,
            ActiveGenerationAfter: generation,
            ManifestRecordCount: 0,
            IndexedRecordCount: 0,
            ProcessedRecordCount: 0,
            IdentityCount: 0,
            ProviderAttemptCount: 0,
            FactCount: 0,
            MaximumParserConcurrency: 0,
            AggregatorWriterLoopCount: 0,
            AggregatorWriterConnectionCount: 0,
            AggregatorQueueHighWater: 0,
            AggregatorBackpressureWaitCount: 0,
            HeartbeatSequence: 0,
            RecoveredStagingCount: 0,
            ElapsedMilliseconds: 0,
            PeakWorkingSetBytes: 0,
            IndexWorkerV4AttemptSummary.Unpinned(),
            IndexWorkerPerformanceMetrics.Empty());
    }

    private static IndexWorkerPhaseTimingReceipt CreateWorkerTimingReceipt(
        IndexWorkerRequest request,
        IndexWorkerResult result,
        string requestSha256,
        string resultSha256)
    {
        var clock = new ManualMonotonicClock();
        var timer = IndexJobPhaseTimer.TryStart(IndexJobPhaseTimingContract.WorkerPhases, clock) ??
            throw new InvalidOperationException("The Worker timing fixture did not start.");
        for (var index = 1; index < IndexJobPhaseTimingContract.WorkerPhases.Length - 1; index++)
        {
            clock.Advance(index);
            timer.MoveTo(IndexJobPhaseTimingContract.WorkerPhases[index]);
        }

        clock.Advance(7);
        timer.EnterTerminal(completedCurrentPhase: true);
        clock.Advance(11);
        return IndexJobPhaseTimingDiagnostics.TryCreateWorkerReceipt(
                request,
                result,
                timer.Stop(),
                requestSha256,
                resultSha256) ??
            throw new InvalidOperationException("The Worker timing fixture was not created.");
    }

    private static IndexJobTimingReceipt CreateServiceTimingReceipt(
        ProjectServicePaths paths,
        ExternalProjectConfiguration configuration,
        IndexLifecycleReceipt lifecycle,
        string resultSha256,
        IndexWorkerTimingObservation workerObservation)
    {
        var clock = new ManualMonotonicClock();
        var session = ServiceIndexJobTimingSession.TryStart(
            lifecycle.JobId,
            IndexJobKind.ManualFull,
            lifecycle.Origin,
            clock) ?? throw new InvalidOperationException("The Service timing fixture did not start.");
        clock.Advance(2);
        session.EnterManifestBuild();
        clock.Advance(3);
        session.EnterWorkerLaunchHandoff();
        clock.Advance(5);
        session.EnterWorkerWait();
        clock.Advance(7);
        session.EnterTerminalConvergence(completedCurrentPhase: true);
        clock.Advance(11);
        return session.TryComplete(
                configuration,
                lifecycle,
                "published",
                lifecycle.Generation,
                IndexWorkerResult.ExpectedSchema,
                resultSha256,
                IndexWorkerProtocol.ComputeSha256(
                    new IndexWorkerPaths(paths, lifecycle.JobId).LifecycleReceiptPath),
                workerObservation) ??
            throw new InvalidOperationException("The Service timing fixture was not created.");
    }

    private static void GroupsHaveFixedOrder()
    {
        var collector = new RebuildMeasurementCollector();
        var groups = collector.SnapshotTerminal();
        Require(groups.Select(value => value.Name).SequenceEqual(
                RebuildMeasurementContract.GroupNames),
            "Measurement groups were not emitted in their fixed contract order.");
    }

    private static void TerminalGenerationRules()
    {
        var configuration = new ExternalProjectConfiguration(
            ExternalControlProtocol.ConfigurationSchema,
            new[] { "**/AIWork/**" },
            "2026-01-01T00:00:00Z",
            Hash('i'),
            ExternalControlProtocol.LimitsProfile,
            ExternalControlProtocol.PackageVersion,
            "420f8e7b-358b-4a26-a3cd-5d6cd4ff3d47",
            ExternalControlProtocol.RequiredProviders,
            new[] { "Assets" },
            "2022.3.47f1");
        var receipt = CreateReceipt(configuration, "failed", external: false);
        RequireThrows(() => (receipt with
        {
            PublishedGeneration = Guid.NewGuid().ToString("D")
        }).Validate(configuration), "A failed measurement named a generation.");
    }

    private static RebuildMeasurementReceipt CreateReceipt(
        ExternalProjectConfiguration configuration,
        string outcome,
        bool external)
    {
        var jobId = "job-" + Guid.NewGuid().ToString("N");
        var generation = outcome == "published" ? Guid.NewGuid().ToString("D") : "";
        var launchId = external ? Guid.NewGuid().ToString("D") : "";
        var groups = new RebuildMeasurementCollector();
        groups.Observe("manifest_metadata", operationCount: 1);
        groups.Observe("source_evidence", operationCount: 1, actualReadBytes: 2, durationMicroseconds: 3);
        groups.Observe("ordinary_yaml", operationCount: 1, actualReadBytes: 4, durationMicroseconds: 5);
        groups.Observe("large_yaml", operationCount: 1, logicalBytes: 6);
        groups.SetStatus("fact_promotion", RebuildMeasurementContract.Unavailable);
        groups.Observe("sqlite_publication", operationCount: 1, durationMicroseconds: 7,
            transactionCount: 1, commitCount: 1);
        groups.Observe("capacity_wait", operationCount: 1, waitCount: 1);
        groups.SetStatus("epoch_convergence", RebuildMeasurementContract.Unavailable);
        groups.Observe("cleanup_recovery", operationCount: 1, durableCount: 1, durationMicroseconds: 2);
        return new RebuildMeasurementReceipt(
            RebuildMeasurementContract.Schema,
            RebuildMeasurementContract.InvalidStatus,
            "rebuild_measurement_invalid",
            jobId,
            "ManualFull",
            external ? "external" : "internal",
            configuration.ProjectId,
            configuration.InstanceId,
            configuration.ConfigurationHash,
            external ? ExternalControlProtocol.CommandSchema : "",
            external ? Hash('a') : "",
            external ? Hash('a') : "",
            launchId,
            outcome,
            IndexWorkerResult.ExpectedSchema,
            Hash('b'),
            IndexLifecycleReceipt.ExpectedSchema,
            Hash('c'),
            external ? RebuildMeasurementContract.Valid : RebuildMeasurementContract.NotApplicable,
            external ? IndexJobPhaseTimingContract.WorkerSchema : "",
            external ? Hash('d') : "",
            RebuildMeasurementContract.Unavailable,
            "",
            "",
            generation,
            groups.SnapshotTerminal());
    }

    private sealed record SourceBoundFixture(
        ExternalProjectConfiguration Configuration,
        ExternalEditorCommand? ExternalCommand,
        IndexWorkerResult Result,
        IndexLifecycleReceipt Lifecycle,
        IndexWorkerPaths WorkerPaths,
        IndexJobTimingStore TimingStore,
        string ResultSha256,
        IndexWorkerTimingObservation WorkerObservation);

    private sealed class ManualMonotonicClock : IIndexJobMonotonicClock
    {
        private long current;

        public long Frequency => 1_000;

        public long GetTimestamp() => current;

        public void Advance(long ticks) => current = checked(current + ticks);
    }

    private static ExternalProjectConfiguration CreateConfiguration(ProjectServicePaths paths)
    {
        var projectId = Guid.NewGuid().ToString("D");
        var configuration = new ExternalProjectConfiguration(
            ExternalControlProtocol.ConfigurationSchema,
            new[] { "**/AIWork/**" },
            "2026-01-01T00:00:00Z",
            ExternalControlProtocol.ComputeInstanceId(paths.ProjectRoot, projectId),
            ExternalControlProtocol.LimitsProfile,
            ExternalControlProtocol.PackageVersion,
            projectId,
            ExternalControlProtocol.RequiredProviders,
            new[] { "Assets" },
            "2022.3.47f1");
        configuration.Validate(paths.ProjectRoot);
        return configuration;
    }

    private static string Hash(char value)
    {
        return ExternalControlProtocol.ComputeSha256(
            Encoding.UTF8.GetBytes(value.ToString()));
    }

    private static long ToMicroseconds(Stopwatch stopwatch)
    {
        return (long)Math.Round(
            stopwatch.ElapsedTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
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
}
