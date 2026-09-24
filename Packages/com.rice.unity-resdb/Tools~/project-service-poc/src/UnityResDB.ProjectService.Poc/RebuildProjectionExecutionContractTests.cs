using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Rice.UnityResDB.ProjectService;

internal static class RebuildProjectionExecutionContractTests
{
    private static readonly (string Name, Action<ProjectServicePaths, string> Run)[] Fixtures =
    {
        ("generated_dataset_executes_production_routes_and_writes_source_free_disposition",
            GeneratedDatasetExecutesProductionRoutesAndWritesSourceFreeDisposition),
        ("missing_stale_inconsistent_and_non_admitted_route_evidence_blocks",
            MissingStaleInconsistentAndNonAdmittedRouteEvidenceBlocks),
        ("missing_size_calibration_is_inconclusive",
            MissingSizeCalibrationIsInconclusive),
        ("existing_calibration_cases_are_preserved_and_fail_closed",
            ExistingCalibrationCasesArePreservedAndFailClosed),
        ("final_cancellation_and_cleanup_failures_publish_no_eligible_report",
            FinalCancellationAndCleanupFailurePublishNoEligibleReport),
        ("command_shape_and_output_ownership_fail_closed",
            CommandShapeAndOutputOwnershipFailClosed)
    };

    public static IReadOnlyList<ContractFixtureResult> RunFocused(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ExternalControlProtocol.RequireSha256(
            sourceSnapshotSha256,
            "rebuild_projection.source_snapshot_sha256");
        return Fixtures.Select(value => RunOne(
            paths,
            sourceSnapshotSha256,
            value.Name,
            value.Run)).ToArray();
    }

    private static ContractFixtureResult RunOne(
        ProjectServicePaths paths,
        string sourceSnapshotSha256,
        string name,
        Action<ProjectServicePaths, string> run)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            run(paths, sourceSnapshotSha256);
            stopwatch.Stop();
            return new ContractFixtureResult(name, true, ToMicroseconds(stopwatch), null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void GeneratedDatasetExecutesProductionRoutesAndWritesSourceFreeDisposition(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        using var fixture = ExecutionFixture.Create(
            paths.ProjectRoot,
            sourceSnapshotSha256,
            "valid-mixed",
            projectOrdinal: 1);
        var disposition = RebuildProjectionExecutionCoordinator.ExecuteBoundedFixtureAsync(
                fixture.ExecutionPaths,
                fixture.Request)
            .GetAwaiter().GetResult();
        var report = disposition.Report ?? throw new InvalidOperationException(
            "A valid generated execution omitted its projection report.");
        Require(
            disposition.Decision == RebuildProjectionDecision.EligibleForUserAuthorization &&
            disposition.Reason == "sanitized_projection_evaluated" &&
            disposition.InitiatingReason == disposition.Reason &&
            disposition.CleanupReason == null &&
            disposition.EligibleForUserAuthorization &&
            disposition.OutputOwnership ==
                RebuildProjectionExecutionDisposition.OwnedOutput &&
            disposition.CleanupOutcome == "removed" &&
            report.InputProjection.Coverage.IndexedRecordCount == 3 &&
            report.InputProjection.Buckets.SequenceEqual(new[]
            {
                new RebuildProjectionInputBucket(
                    IndexWorkerProductionRouteOwners.IdentityOnly, "small", 1),
                new RebuildProjectionInputBucket(
                    IndexWorkerProductionRouteOwners.OrdinaryYaml, "small", 1),
                new RebuildProjectionInputBucket(
                    IndexWorkerProductionRouteOwners.LargeYamlV4, "large", 1)
            }) &&
            report.InputProjection.RouteEvidence?.AdmittedV4RecordCount == 1 &&
            report.MatrixCellCount == 9 && report.Cells.Count == 9 &&
            report.Cells.All(value =>
                value.InclusiveWallMicroseconds > 0 &&
                value.ExclusiveRouteMicroseconds > 0 &&
                value.NoPublication && value.CleanupOutcome == "removed") &&
            report.Cells.Single(value => value.Workload == "large_yaml_v4") is
            {
                V4ParserCount: 4,
                V4FinalRangeCount: 4,
                V4RouteOwner: IndexWorkerProductionRouteOwners.LargeYamlV4
            },
            "The generated execution lost route, size, calibration, timing, or disposition evidence.");
        Require(!File.Exists(fixture.TransientInputPath),
            "A successful execution retained its transient projection input.");
        var calibrationCaseRoots = RebuildProjectionGateRunner.CreatePureDefinitions()
            .Select(value =>
                RebuildProjectionGateContractTests.ProductionProjectionCellExecutor
                    .GetCaseRoot(fixture.ExecutionPaths, value.CellId))
            .Append(
                RebuildProjectionGateContractTests.ProductionProjectionCellExecutor
                    .GetCaseRoot(fixture.ExecutionPaths, "mixed_selected"));
        Require(calibrationCaseRoots.All(value => !Directory.Exists(value)),
            "A successful execution retained a fresh calibration case directory.");

        var bytes = File.ReadAllBytes(fixture.OutputPath);
        var text = Encoding.UTF8.GetString(bytes);
        Require(
            bytes.Length <= RebuildProjectionExecutionDispositionCodec.MaximumDispositionBytes &&
            bytes[^1] == (byte)'\n' &&
            !text.Contains(paths.ProjectRoot, StringComparison.OrdinalIgnoreCase) &&
            !text.Contains(fixture.Dataset.CaptureRoot, StringComparison.OrdinalIgnoreCase) &&
            !text.Contains(Environment.UserName, StringComparison.OrdinalIgnoreCase) &&
            !text.Contains(":\\", StringComparison.Ordinal) &&
            !text.Contains("Assets/", StringComparison.Ordinal) &&
            !text.Contains(".meta", StringComparison.OrdinalIgnoreCase) &&
            !text.Contains("logical_path", StringComparison.Ordinal) &&
            !text.Contains("source_sha256", StringComparison.Ordinal) &&
            !text.Contains("meta_sha256", StringComparison.Ordinal) &&
            !text.Contains(new string('a', 64), StringComparison.Ordinal) &&
            !text.Contains(new string('b', 64), StringComparison.Ordinal) &&
            !Enumerable.Range(1, 6).Any(identity => text.Contains(
                identity.ToString("x32", CultureInfo.InvariantCulture),
                StringComparison.Ordinal)),
            "The execution disposition retained private path, record, GUID, or machine identity.");
        var persisted = RebuildProjectionExecutionDispositionCodec.Read(fixture.OutputPath);
        Require(
            RebuildProjectionExecutionDispositionCodec.SerializeCanonical(disposition)
                .AsSpan().SequenceEqual(
                    RebuildProjectionExecutionDispositionCodec.SerializeCanonical(persisted)),
            "The execution disposition did not round-trip canonically.");
    }

    private static void MissingStaleInconsistentAndNonAdmittedRouteEvidenceBlocks(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        using (var missing = ExecutionFixture.Create(
            paths.ProjectRoot,
            sourceSnapshotSha256,
            "missing-route",
            projectOrdinal: 2,
            writeRouteEvidence: false))
        {
            AssertBlocked(missing, "rebuild_projection_route_evidence_invalid");
        }

        using (var stale = ExecutionFixture.Create(
            paths.ProjectRoot,
            sourceSnapshotSha256,
            "stale-route",
            projectOrdinal: 3,
            mutateEvidence: evidence => evidence with
            {
                DatasetRecordsSha256 = new string('f', 64)
            }))
        {
            AssertBlocked(stale, "rebuild_projection_route_evidence_invalid");
        }

        using (var inconsistent = ExecutionFixture.Create(
            paths.ProjectRoot,
            sourceSnapshotSha256,
            "inconsistent-route",
            projectOrdinal: 4,
            mutateEvidence: evidence => evidence with
            {
                Records = evidence.Records.Select((value, index) => index == 0
                    ? value with
                    {
                        RouteOwner = IndexWorkerProductionRouteOwners.OrdinaryYaml
                    }
                    : value).ToArray()
            }))
        {
            AssertBlocked(inconsistent, "rebuild_projection_route_evidence_invalid");
        }

        using (var off = ExecutionFixture.Create(
            paths.ProjectRoot,
            sourceSnapshotSha256,
            "off-route",
            projectOrdinal: 5,
            mode: IndexWorkerAttemptSettingsHandoff.OffMode))
        {
            AssertBlocked(off, "rebuild_projection_route_evidence_invalid");
        }

        using (var manualOnly = ExecutionFixture.Create(
            paths.ProjectRoot,
            sourceSnapshotSha256,
            "manual-route",
            projectOrdinal: 6,
            mode: IndexWorkerAttemptSettingsHandoff.ManualOnlyMode))
        {
            AssertBlocked(manualOnly, "rebuild_projection_route_evidence_invalid");
        }

        using (var nonAdmitted = ExecutionFixture.Create(
            paths.ProjectRoot,
            sourceSnapshotSha256,
            "non-admitted-route",
            projectOrdinal: 7,
            admitV4: false))
        {
            AssertBlocked(nonAdmitted, "rebuild_projection_route_evidence_invalid");
        }
    }

    private static void MissingSizeCalibrationIsInconclusive(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        using var fixture = ExecutionFixture.Create(
            paths.ProjectRoot,
            sourceSnapshotSha256,
            "missing-calibration",
            projectOrdinal: 8,
            mutateRecords: records => records.Select((value, index) => index == 1
                ? value with
                {
                    Source = new RepresentativeDatasetContentLock(
                        64L * 1024 * 1024,
                        new string('a', 64))
                }
                : value).ToArray());
        var disposition = RebuildProjectionExecutionCoordinator.ExecuteBoundedFixtureAsync(
                fixture.ExecutionPaths,
                fixture.Request)
            .GetAwaiter().GetResult();
        var report = disposition.Report ?? throw new InvalidOperationException(
            "An uncalibrated execution omitted its diagnostic report.");
        Require(
            disposition.Decision == RebuildProjectionDecision.Inconclusive &&
            disposition.Reason == "matrix_bucket_missing" &&
            disposition.InitiatingReason == disposition.Reason &&
            disposition.CleanupReason == null &&
            !disposition.EligibleForUserAuthorization &&
            report.Projection.Decision == RebuildProjectionDecision.Inconclusive &&
            report.InputProjection.Buckets.Any(value =>
                value.RouteClass == IndexWorkerProductionRouteOwners.OrdinaryYaml &&
                value.SizeBucket == "medium" && value.RecordCount == 1) &&
            report.Cells.Count == 9 &&
            disposition.CleanupOutcome == "removed" &&
            !File.Exists(fixture.TransientInputPath),
            "An uncalibrated route/size bucket did not remain explicitly inconclusive.");
    }

    private static void ExistingCalibrationCasesArePreservedAndFailClosed(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        using (var populated = ExecutionFixture.Create(
            paths.ProjectRoot,
            sourceSnapshotSha256,
            "existing-populated-case",
            projectOrdinal: 12))
        {
            var caseRoot = FirstCalibrationCaseRoot(populated.ExecutionPaths);
            Directory.CreateDirectory(caseRoot);
            var sentinelPath = Path.Combine(caseRoot, "interrupted.sentinel");
            var sentinel = Encoding.ASCII.GetBytes("historical-calibration-sentinel\n");
            File.WriteAllBytes(sentinelPath, sentinel);
            Require(!File.Exists(populated.OutputPath),
                "The populated interrupted case unexpectedly had a final disposition.");

            var disposition = RebuildProjectionExecutionCoordinator
                .ExecuteBoundedFixtureAsync(populated.ExecutionPaths, populated.Request)
                .GetAwaiter().GetResult();

            RequireExistingCaseBlocked(disposition, populated);
            Require(
                Directory.Exists(caseRoot) && File.Exists(sentinelPath) &&
                File.ReadAllBytes(sentinelPath).AsSpan().SequenceEqual(sentinel) &&
                Directory.EnumerateFileSystemEntries(caseRoot).SequenceEqual(
                    new[] { sentinelPath },
                    StringComparer.OrdinalIgnoreCase),
                "An existing populated calibration case was adopted, overwritten, or deleted.");
        }

        using (var empty = ExecutionFixture.Create(
            paths.ProjectRoot,
            sourceSnapshotSha256,
            "existing-empty-case",
            projectOrdinal: 13))
        {
            var caseRoot = FirstCalibrationCaseRoot(empty.ExecutionPaths);
            Directory.CreateDirectory(caseRoot);
            Require(!File.Exists(empty.OutputPath),
                "The empty interrupted case unexpectedly had a final disposition.");

            var disposition = RebuildProjectionExecutionCoordinator
                .ExecuteBoundedFixtureAsync(empty.ExecutionPaths, empty.Request)
                .GetAwaiter().GetResult();

            RequireExistingCaseBlocked(disposition, empty);
            Require(
                Directory.Exists(caseRoot) &&
                !Directory.EnumerateFileSystemEntries(caseRoot).Any(),
                "An existing empty calibration case was adopted, populated, or deleted.");
        }
    }

    private static void FinalCancellationAndCleanupFailurePublishNoEligibleReport(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        using (var cancelled = ExecutionFixture.Create(
            paths.ProjectRoot,
            sourceSnapshotSha256,
            "terminal-cancel",
            projectOrdinal: 9))
        using (var cancellation = new CancellationTokenSource())
        {
            var executor = new TerminalCancellingProductionExecutor(
                new RebuildProjectionGateContractTests.ProductionProjectionCellExecutor(
                    cancelled.ExecutionPaths),
                cancellation);
            var disposition = RebuildProjectionExecutionCoordinator.ExecuteBoundedFixtureAsync(
                    cancelled.ExecutionPaths,
                    cancelled.Request,
                    executor,
                    cancellationToken: cancellation.Token)
                .GetAwaiter().GetResult();
            Require(
                executor.ExecutionCount == 9 &&
                disposition.Decision == RebuildProjectionDecision.Blocked &&
                disposition.Reason == "rebuild_projection_execution_cancelled" &&
                disposition.InitiatingReason == disposition.Reason &&
                disposition.CleanupReason == null &&
                disposition.Report == null &&
                !disposition.EligibleForUserAuthorization &&
                disposition.CleanupOutcome == "removed" &&
                IndexWorkerProtocol.IsLowerHex(disposition.InputProjectionSha256, 64) &&
                !File.Exists(cancelled.TransientInputPath),
                "Final-boundary cancellation published an eligible report or lost its reason.");
        }

        using (var cleanup = ExecutionFixture.Create(
            paths.ProjectRoot,
            sourceSnapshotSha256,
            "cleanup-failure",
            projectOrdinal: 10))
        {
            var disposition = RebuildProjectionExecutionCoordinator.ExecuteBoundedFixtureAsync(
                    cleanup.ExecutionPaths,
                    cleanup.Request,
                    fileSystem: new FailingCleanupFileSystem())
                .GetAwaiter().GetResult();
            Require(
                disposition.Decision == RebuildProjectionDecision.Blocked &&
                disposition.Reason == "rebuild_projection_input_cleanup_failed" &&
                disposition.InitiatingReason == disposition.Reason &&
                disposition.CleanupReason ==
                    "rebuild_projection_input_cleanup_failed" &&
                disposition.Report == null &&
                !disposition.EligibleForUserAuthorization &&
                disposition.CleanupOutcome == "failed" &&
                File.Exists(cleanup.TransientInputPath),
                "A transient-input cleanup failure did not block eligible publication.");
        }

        using (var executionAndCleanup = ExecutionFixture.Create(
            paths.ProjectRoot,
            sourceSnapshotSha256,
            "execution-and-cleanup-failure",
            projectOrdinal: 14))
        {
            var executor = CombinedFailureExecutor(
                executionAndCleanup.ExecutionPaths,
                (_, _, _) => Task.FromException<RebuildProjectionCellResult>(
                    new ProjectServiceContractException(
                        "injected_projection_execution_failed",
                        "Injected execution detail must not be persisted.")));
            var disposition = RebuildProjectionExecutionCoordinator
                .ExecuteBoundedFixtureAsync(
                    executionAndCleanup.ExecutionPaths,
                    executionAndCleanup.Request,
                    executor)
                .GetAwaiter().GetResult();
            RequireCombinedFailure(
                disposition,
                executionAndCleanup,
                "injected_projection_execution_failed");
        }

        using (var cancellationAndCleanup = ExecutionFixture.Create(
            paths.ProjectRoot,
            sourceSnapshotSha256,
            "cancellation-and-cleanup-failure",
            projectOrdinal: 15))
        using (var cancellation = new CancellationTokenSource())
        {
            var executor = CombinedFailureExecutor(
                cancellationAndCleanup.ExecutionPaths,
                (_, _, _) =>
                {
                    cancellation.Cancel();
                    return Task.FromException<RebuildProjectionCellResult>(
                        new OperationCanceledException(cancellation.Token));
                });
            var disposition = RebuildProjectionExecutionCoordinator
                .ExecuteBoundedFixtureAsync(
                    cancellationAndCleanup.ExecutionPaths,
                    cancellationAndCleanup.Request,
                    executor,
                    cancellationToken: cancellation.Token)
                .GetAwaiter().GetResult();
            RequireCombinedFailure(
                disposition,
                cancellationAndCleanup,
                "rebuild_projection_execution_cancelled");
        }
    }

    private static void CommandShapeAndOutputOwnershipFailClosed(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        using var fixture = ExecutionFixture.Create(
            paths.ProjectRoot,
            sourceSnapshotSha256,
            "command-ownership",
            projectOrdinal: 11);
        var parsed = RebuildProjectionExecutionOptions.Parse(new[]
        {
            "--project-root", fixture.Request.ProjectRoot,
            "--run-id", fixture.Request.RunId,
            "--dataset", fixture.Request.DatasetDirectory,
            "--expected-manifest-sha256", fixture.Request.ExpectedManifestSha256,
            "--route-evidence", fixture.Request.RouteEvidencePath,
            "--settings", fixture.Request.SettingsPath,
            "--source-snapshot-sha256", fixture.Request.SourceSnapshotSha256,
            "--output-root", fixture.Request.OutputRoot
        });
        Require(parsed.ToRequest() == fixture.Request,
            "The internal execution command did not preserve its documented argument shape.");
        ExpectArgumentFailure(() => RebuildProjectionExecutionOptions.Parse(new[]
        {
            "--project-root", fixture.Request.ProjectRoot
        }));

        var outside = fixture.Request with
        {
            OutputRoot = Path.Combine(paths.ProjectRoot, "Library", "unowned-task034-output")
        };
        var failure = ExpectContractFailure(() =>
            RebuildProjectionExecutionCoordinator.ExecuteBoundedFixtureAsync(
                    fixture.ExecutionPaths,
                    outside)
                .GetAwaiter().GetResult());
        Require(
            failure.Code == "rebuild_projection_execution_request_invalid" &&
            !File.Exists(Path.Combine(
                outside.OutputRoot,
                RebuildProjectionExecutionCoordinator.OutputFileName)) &&
            !File.Exists(fixture.OutputPath),
            "An unowned output root produced a projection disposition.");
    }

    private static void AssertBlocked(ExecutionFixture fixture, string reason)
    {
        var disposition = RebuildProjectionExecutionCoordinator.ExecuteBoundedFixtureAsync(
                fixture.ExecutionPaths,
                fixture.Request)
            .GetAwaiter().GetResult();
        Require(
            disposition.Decision == RebuildProjectionDecision.Blocked &&
            disposition.Reason == reason && disposition.Report == null &&
            disposition.InitiatingReason == reason && disposition.CleanupReason == null &&
            !disposition.EligibleForUserAuthorization &&
            disposition.OutputOwnership ==
                RebuildProjectionExecutionDisposition.OwnedOutput &&
            File.Exists(fixture.OutputPath) &&
            !File.Exists(fixture.TransientInputPath),
            "Invalid route evidence did not fail closed before eligible publication.");
    }

    private static string FirstCalibrationCaseRoot(ProjectServicePaths paths) =>
        RebuildProjectionGateContractTests.ProductionProjectionCellExecutor.GetCaseRoot(
            paths,
            RebuildProjectionGateRunner.CreatePureDefinitions()[0].CellId);

    private static void RequireExistingCaseBlocked(
        RebuildProjectionExecutionDisposition disposition,
        ExecutionFixture fixture)
    {
        const string reason = "rebuild_projection_calibration_case_exists";
        Require(
            disposition.Decision == RebuildProjectionDecision.Blocked &&
            disposition.Reason == reason && disposition.InitiatingReason == reason &&
            disposition.CleanupReason == null && disposition.Report == null &&
            !disposition.EligibleForUserAuthorization &&
            disposition.CleanupOutcome == "removed" &&
            File.Exists(fixture.OutputPath) &&
            !File.Exists(fixture.TransientInputPath),
            "An existing calibration case did not fail closed without an eligible report.");
    }

    private static RebuildProjectionGateContractTests.ProductionProjectionCellExecutor
        CombinedFailureExecutor(
            ProjectServicePaths paths,
            Func<string, RebuildProjectionCellDefinition, CancellationToken,
                Task<RebuildProjectionCellResult>> executeOwnedAsync) => new(
                    paths,
                    new FailingCalibrationCaseStorage(),
                    executeOwnedAsync);

    private static void RequireCombinedFailure(
        RebuildProjectionExecutionDisposition disposition,
        ExecutionFixture fixture,
        string initiatingReason)
    {
        const string cleanupReason = "injected_projection_calibration_cleanup_failed";
        var text = Encoding.UTF8.GetString(File.ReadAllBytes(fixture.OutputPath));
        Require(
            disposition.Decision == RebuildProjectionDecision.Blocked &&
            disposition.Reason == initiatingReason &&
            disposition.InitiatingReason == initiatingReason &&
            disposition.CleanupReason == cleanupReason &&
            disposition.CleanupOutcome == "failed" && disposition.Report == null &&
            !disposition.EligibleForUserAuthorization &&
            File.Exists(fixture.OutputPath) && !File.Exists(fixture.TransientInputPath) &&
            !text.Contains(fixture.Request.ProjectRoot, StringComparison.OrdinalIgnoreCase) &&
            !text.Contains("Injected execution detail", StringComparison.Ordinal) &&
            !text.Contains("Generated calibration cleanup failure", StringComparison.Ordinal),
            "A combined initiating and cleanup failure lost its bounded fail-closed reasons.");
    }

    private static ProjectServiceContractException ExpectContractFailure(Action action)
    {
        try
        {
            action();
        }
        catch (ProjectServiceContractException exception)
        {
            return exception;
        }
        throw new InvalidOperationException("Expected a fail-closed contract error.");
    }

    private static void ExpectArgumentFailure(Action action)
    {
        try
        {
            action();
        }
        catch (ArgumentException)
        {
            return;
        }
        throw new InvalidOperationException("Expected invalid command arguments to fail.");
    }

    private static long ToMicroseconds(Stopwatch stopwatch) =>
        Math.Max(1, stopwatch.ElapsedTicks * 1_000_000L / Stopwatch.Frequency);

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class TerminalCancellingProductionExecutor :
        IRebuildProjectionCellExecutor
    {
        private readonly IRebuildProjectionCellExecutor inner;
        private readonly CancellationTokenSource cancellation;

        public TerminalCancellingProductionExecutor(
            IRebuildProjectionCellExecutor inner,
            CancellationTokenSource cancellation)
        {
            this.inner = inner;
            this.cancellation = cancellation;
        }

        public int ExecutionCount { get; private set; }

        public async ValueTask<RebuildProjectionCellResult> ExecuteAsync(
            RebuildProjectionCellDefinition definition,
            CancellationToken cancellationToken)
        {
            var result = await inner.ExecuteAsync(definition, cancellationToken)
                .ConfigureAwait(false);
            ExecutionCount++;
            if (ExecutionCount == 9)
            {
                cancellation.Cancel();
            }
            return result;
        }
    }

    private sealed class FailingCleanupFileSystem :
        IRebuildProjectionExecutionFileSystem
    {
        public void DeleteFile(string path) => throw new IOException(
            "Generated cleanup failure.");

        public bool FileExists(string path) => File.Exists(path);
    }

    private sealed class FailingCalibrationCaseStorage :
        RebuildProjectionGateContractTests.IProjectionCalibrationCaseStorage
    {
        private readonly RebuildProjectionGateContractTests.ProjectionCalibrationCaseStorage
            inner = new();

        public RebuildProjectionGateContractTests.ProjectionCalibrationCaseLease PrepareNew(
            ProjectServicePaths paths,
            string root) => inner.PrepareNew(paths, root);

        public void DeleteOwned(
            ProjectServicePaths paths,
            RebuildProjectionGateContractTests.ProjectionCalibrationCaseLease lease)
        {
            _ = paths;
            _ = lease;
            throw new ProjectServiceContractException(
                "injected_projection_calibration_cleanup_failed",
                "Generated calibration cleanup failure must not be persisted.");
        }
    }

    private sealed class ExecutionFixture : IDisposable
    {
        private bool disposed;

        private ExecutionFixture(
            ProjectServicePaths executionPaths,
            RebuildProjectionInputContractTests.OwnedDatasetFixture dataset,
            RebuildProjectionExecutionRequest request)
        {
            ExecutionPaths = executionPaths;
            Dataset = dataset;
            Request = request;
        }

        public ProjectServicePaths ExecutionPaths { get; }

        public RebuildProjectionInputContractTests.OwnedDatasetFixture Dataset { get; }

        public RebuildProjectionExecutionRequest Request { get; }

        public string OutputPath => Path.Combine(
            ExecutionPaths.ReportRoot,
            RebuildProjectionExecutionCoordinator.OutputFileName);

        public string TransientInputPath => Path.Combine(
            Dataset.CaptureRoot,
            RebuildProjectionDatasetAdapter.InputFileName);

        public static ExecutionFixture Create(
            string projectRoot,
            string sourceSnapshotSha256,
            string name,
            int projectOrdinal,
            string mode = IndexWorkerAttemptSettingsHandoff.AutomaticMode,
            bool admitV4 = true,
            bool writeRouteEvidence = true,
            Func<IReadOnlyList<RepresentativeDatasetRecord>,
                IReadOnlyList<RepresentativeDatasetRecord>>? mutateRecords = null,
            Func<RebuildProjectionRouteEvidence,
                RebuildProjectionRouteEvidence>? mutateEvidence = null)
        {
            var runId = "task034-" + name;
            var executionPaths = new ProjectServicePaths(projectRoot, runId);
            var dataset = RebuildProjectionInputContractTests.OwnedDatasetFixture.Create(
                executionPaths,
                "execution-" + name);
            try
            {
                var settings = RebuildProjectionInputContractTests.CreateSettings(
                    ProjectIdFor(projectOrdinal),
                    mode);
                IReadOnlyList<RepresentativeDatasetRecord> records =
                    RebuildProjectionInputContractTests.ValidRecords(settings);
                if (mutateRecords != null)
                {
                    records = mutateRecords(records);
                }
                dataset.Publish(records);
                var settingsPath = Path.Combine(
                    dataset.CaptureRoot,
                    RebuildProjectionExecutionArtifactCodec.SettingsFileName);
                var routePath = Path.Combine(
                    dataset.CaptureRoot,
                    RebuildProjectionExecutionArtifactCodec.RouteEvidenceFileName);
                var evidence = RebuildProjectionInputContractTests.CreateRouteEvidence(
                    dataset,
                    records,
                    settings,
                    admitV4);
                if (mutateEvidence != null)
                {
                    evidence = mutateEvidence(evidence);
                }
                if (writeRouteEvidence)
                {
                    ProjectionEvidencePairCodec.Publish(
                        new RepresentativeDatasetPaths(
                            executionPaths.ProjectRoot,
                            dataset.DatasetDirectory),
                        settings,
                        evidence);
                }
                else
                {
                    RebuildProjectionExecutionArtifactCodec.WriteSettings(
                        settingsPath,
                        settings);
                }
                var request = new RebuildProjectionExecutionRequest(
                    projectRoot,
                    runId,
                    dataset.DatasetDirectory,
                    dataset.ManifestSha256,
                    routePath,
                    settingsPath,
                    sourceSnapshotSha256,
                    executionPaths.ReportRoot);
                return new ExecutionFixture(executionPaths, dataset, request);
            }
            catch
            {
                dataset.Dispose();
                DeleteOwned(executionPaths);
                throw;
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            Dataset.Dispose();
            DeleteOwned(ExecutionPaths);
        }

        private static string ProjectIdFor(int ordinal) =>
            "00000000-0000-4000-8000-" +
            ordinal.ToString("D12", CultureInfo.InvariantCulture);

        private static void DeleteOwned(ProjectServicePaths paths)
        {
            foreach (var root in new[] { paths.RunRoot, paths.ReportRoot })
            {
                paths.AssertOwned(root, allowReport: true);
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, recursive: true);
                }
            }
        }
    }
}
