using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.ProjectService;

internal static class RebuildProjectionInputContractTests
{
    private static readonly (string Name, Action<ProjectServicePaths, string> Run)[] Fixtures =
    {
        ("owned_dataset_produces_bound_source_free_input_and_explicit_report",
            OwnedDatasetProducesBoundSourceFreeInputAndExplicitReport),
        ("manifest_receipt_and_jsonl_digest_mismatches_fail_closed",
            ManifestReceiptAndJsonlDigestMismatchesFailClosed),
        ("record_order_uniqueness_state_and_classification_fail_closed",
            RecordOrderUniquenessStateAndClassificationFailClosed),
        ("provider_aggregation_and_complete_coverage_are_required",
            ProviderAggregationAndCompleteCoverageAreRequired),
        ("cancellation_output_ownership_and_cleanup_fail_closed",
            CancellationOutputOwnershipAndCleanupFailClosed),
        ("missing_bucket_calibration_and_synthetic_input_are_inconclusive",
            MissingBucketCalibrationAndSyntheticInputAreInconclusive)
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

    private static void OwnedDatasetProducesBoundSourceFreeInputAndExplicitReport(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        var settings = CreateSettings();
        var fixture = OwnedDatasetFixture.Create(paths, "valid");
        var captureRoot = fixture.CaptureRoot;
        try
        {
            fixture.Publish(ValidRecords(settings));
            var input = CreateInput(fixture, paths, sourceSnapshotSha256, settings);
            Require(input.Coverage == new RebuildProjectionCoverage(
                    TotalRecordCount: 6,
                    IndexedRecordCount: 3,
                    ExcludedRecordCount: 3,
                    MissingMetaCount: 1,
                    OrphanMetaCount: 1,
                    InvalidMetaCount: 1,
                    IndexedSourceBytes: checked(
                        settings.ParallelActivationThresholdBytes + 1_152),
                    IndexedMetaBytes: 192,
                    LargestSourceBytes: settings.ParallelActivationThresholdBytes) &&
                input.Buckets.SequenceEqual(new[]
                {
                    new RebuildProjectionInputBucket(
                        IndexWorkerProductionRouteOwners.IdentityOnly, "small", 1),
                    new RebuildProjectionInputBucket(
                        IndexWorkerProductionRouteOwners.OrdinaryYaml, "small", 1),
                    new RebuildProjectionInputBucket(
                        IndexWorkerProductionRouteOwners.LargeYamlV4, "large", 1)
                }) &&
                input.ProviderAggregates.Count == 2,
                "The valid Dataset did not reconcile exact coverage, Provider, route, and size buckets.");

            var inputBytes = File.ReadAllBytes(fixture.InputPath);
            var inputText = Encoding.UTF8.GetString(inputBytes);
            Require(inputBytes.Length <= RebuildProjectionInputCodec.MaximumInputBytes &&
                inputBytes[^1] == (byte)'\n' &&
                RebuildProjectionInputCodec.ComputeSha256(input) ==
                    RebuildProjectionReportCodec.ComputeInputSha256(input) &&
                IsSourceFree(inputText, paths, fixture),
                "The canonical projection input retained source or machine identity.");

            var executor = new DeterministicProjectionCellExecutor();
            var report = RebuildProjectionGateRunner.RunAsync(
                    paths,
                    sourceSnapshotSha256,
                    input,
                    executor)
                .GetAwaiter().GetResult();
            Require(executor.ExecutionCount == 9 &&
                RebuildProjectionInputCodec.ComputeSha256(report.InputProjection) ==
                    RebuildProjectionInputCodec.ComputeSha256(input) &&
                RebuildProjectionInputCodec.SerializeCanonical(report.InputProjection)
                    .AsSpan().SequenceEqual(
                        RebuildProjectionInputCodec.SerializeCanonical(input)) &&
                report.SourceSnapshotSha256 == sourceSnapshotSha256 &&
                report.InputProjectionSha256 ==
                    RebuildProjectionInputCodec.ComputeSha256(input) &&
                report.Projection.Decision ==
                    RebuildProjectionDecision.EligibleForUserAuthorization &&
                report.Projection.Reason == "sanitized_projection_evaluated" &&
                !report.PublicationObserved && report.CleanupOutcome == "removed",
                "The explicit validated input did not remain bound through the projection report.");
        }
        finally
        {
            fixture.Dispose();
        }

        Require(!Directory.Exists(captureRoot),
            "The owned valid Dataset fixture was not cleaned up.");
    }

    private static void ManifestReceiptAndJsonlDigestMismatchesFailClosed(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        var settings = CreateSettings();
        using (var fixture = OwnedDatasetFixture.Create(paths, "manifest-mismatch"))
        {
            fixture.Publish(ValidRecords(settings));
            ExpectContractFailure(() => CreateInput(
                fixture,
                paths,
                sourceSnapshotSha256,
                settings,
                expectedManifestSha256: new string('f', 64)));
            Require(!File.Exists(fixture.InputPath),
                "A Manifest lock mismatch published a projection input.");
        }

        using (var fixture = OwnedDatasetFixture.Create(paths, "receipt-mismatch"))
        {
            fixture.Publish(
                ValidRecords(settings),
                receiptManifestSha256: new string('f', 64));
            ExpectContractFailure(() => CreateInput(
                fixture, paths, sourceSnapshotSha256, settings));
            Require(!File.Exists(fixture.InputPath),
                "A capture receipt mismatch published a projection input.");
        }

        using (var fixture = OwnedDatasetFixture.Create(paths, "records-mismatch"))
        {
            fixture.Publish(ValidRecords(settings));
            fixture.MutateRecordsLockPreservingShape();
            ExpectContractFailure(() => CreateInput(
                fixture, paths, sourceSnapshotSha256, settings));
            Require(!File.Exists(fixture.InputPath),
                "A JSONL digest mismatch published a projection input.");
        }
    }

    private static void RecordOrderUniquenessStateAndClassificationFailClosed(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        var settings = CreateSettings();
        var valid = ValidRecords(settings).ToArray();
        AssertDatasetRejected(
            paths,
            sourceSnapshotSha256,
            settings,
            "record-order",
            new[] { valid[1], valid[0], valid[2], valid[3], valid[4], valid[5] });
        AssertDatasetRejected(
            paths,
            sourceSnapshotSha256,
            settings,
            "record-duplicate",
            new[] { valid[0], valid[0], valid[1], valid[2], valid[3], valid[4], valid[5] });

        var invalidState = valid.ToArray();
        invalidState[1] = invalidState[1] with { Meta = null };
        AssertDatasetRejected(
            paths,
            sourceSnapshotSha256,
            settings,
            "record-state",
            invalidState);

        var unsupported = valid.ToArray();
        unsupported[1] = unsupported[1] with { ProviderKind = "opaque_identity_v1" };
        AssertDatasetRejected(
            paths,
            sourceSnapshotSha256,
            settings,
            "record-classification",
            unsupported);

        using (var fixture = OwnedDatasetFixture.Create(paths, "route-evidence"))
        {
            var records = ValidRecords(settings);
            fixture.Publish(records);
            ExpectContractFailure(() => RebuildProjectionDatasetAdapter.CreateAndWriteBoundedFixture(
                paths,
                fixture.DatasetDirectory,
                fixture.ManifestSha256,
                sourceSnapshotSha256,
                settings,
                routeEvidence: null,
                outputPath: fixture.InputPath));

            var stale = CreateRouteEvidence(fixture, records, settings);
            stale = stale with
            {
                Records = stale.Records.Select((value, index) => index == 0
                    ? value with { RecordBindingSha256 = new string('f', 64) }
                    : value).ToArray()
            };
            ExpectContractFailure(() => CreateInput(
                fixture, paths, sourceSnapshotSha256, settings, routeEvidence: stale));

            foreach (var mode in new[]
                     {
                         IndexWorkerAttemptSettingsHandoff.OffMode,
                         IndexWorkerAttemptSettingsHandoff.ManualOnlyMode
                     })
            {
                var modeSettings = CreateSettings(mode: mode);
                var modeEvidence = CreateRouteEvidence(
                    fixture, records, modeSettings, admitV4: false);
                ExpectContractFailure(() => CreateInput(
                    fixture,
                    paths,
                    sourceSnapshotSha256,
                    modeSettings,
                    routeEvidence: modeEvidence));
            }

            var nonAdmitted = CreateRouteEvidence(
                fixture, records, settings, admitV4: false);
            ExpectContractFailure(() => CreateInput(
                fixture, paths, sourceSnapshotSha256, settings,
                routeEvidence: nonAdmitted));
            Require(!File.Exists(fixture.InputPath),
                "Missing, stale, off, manual-only, or non-admitted route evidence published an eligible input.");
        }
    }

    private static void ProviderAggregationAndCompleteCoverageAreRequired(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        var settings = CreateSettings();
        var records = ValidRecords(settings);
        using (var fixture = OwnedDatasetFixture.Create(paths, "provider-aggregate"))
        {
            var providers = OwnedDatasetFixture.AggregateProviders(records)
                .Select((value, index) => index == 0
                    ? value with { ProviderKind = "alternate_identity_v1" }
                    : value)
                .OrderBy(value => value.ProviderKind, StringComparer.Ordinal)
                .ThenBy(value => value.ResourceClass, StringComparer.Ordinal)
                .ToArray();
            fixture.Publish(records, providerBuckets: providers);
            ExpectContractFailure(() => CreateInput(
                fixture, paths, sourceSnapshotSha256, settings));
            Require(!File.Exists(fixture.InputPath),
                "A Provider aggregate mismatch published a projection input.");
        }

        using (var fixture = OwnedDatasetFixture.Create(paths, "coverage-incomplete"))
        {
            fixture.Publish(records, missingMetaCountOverride: 2);
            ExpectContractFailure(() => CreateInput(
                fixture, paths, sourceSnapshotSha256, settings));
            Require(!File.Exists(fixture.InputPath),
                "Incomplete record coverage published a projection input.");
        }
    }

    private static void CancellationOutputOwnershipAndCleanupFailClosed(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        var settings = CreateSettings();
        var fixture = OwnedDatasetFixture.Create(paths, "cancel-ownership-cleanup");
        var captureRoot = fixture.CaptureRoot;
        try
        {
            fixture.Publish(ValidRecords(settings));
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();
            ExpectCancellation(() => RebuildProjectionDatasetAdapter.CreateAndWrite(
                paths,
                fixture.DatasetDirectory,
                fixture.ManifestSha256,
                sourceSnapshotSha256,
                settings,
                fixture.InputPath,
                cancellation.Token));
            Require(!File.Exists(fixture.InputPath),
                "Cancellation published a projection input.");

            var outsideOutput = Path.Combine(
                paths.ReportRoot,
                RebuildProjectionDatasetAdapter.InputFileName);
            ExpectContractFailure(() => RebuildProjectionDatasetAdapter.CreateAndWrite(
                paths,
                fixture.DatasetDirectory,
                fixture.ManifestSha256,
                sourceSnapshotSha256,
                settings,
                CreateRouteEvidence(fixture, ValidRecords(settings), settings),
                outsideOutput));
            Require(!File.Exists(outsideOutput),
                "An output ownership failure escaped the capture root.");

            var boundedOnly = ExpectContractFailure(() =>
                RebuildProjectionDatasetAdapter.CreateAndWrite(
                    paths,
                    fixture.DatasetDirectory,
                    fixture.ManifestSha256,
                    sourceSnapshotSha256,
                    settings,
                    CreateRouteEvidence(fixture, ValidRecords(settings), settings),
                    fixture.InputPath));
            Require(
                boundedOnly.Code == "representative_entry_composition_dataset_below_minimum" &&
                !File.Exists(fixture.InputPath),
                "A bounded fixture crossed the production Representative Dataset minimum.");

            var reportPath = Path.Combine(paths.ReportRoot, "rebuild-projection-gate.json");
            var reportBefore = File.Exists(reportPath) ? File.ReadAllBytes(reportPath) : null;
            using var terminalCancellation = new CancellationTokenSource();
            var terminalExecutor = new TerminalCancellingProjectionCellExecutor(
                terminalCancellation);
            var input = CreateInput(fixture, paths, sourceSnapshotSha256, settings);
            ExpectCancellation(() => RebuildProjectionGateRunner.RunAsync(
                    paths,
                    sourceSnapshotSha256,
                    input,
                    terminalExecutor,
                    terminalCancellation.Token)
                .GetAwaiter().GetResult());
            Require(terminalExecutor.ExecutionCount == 9 &&
                (reportBefore == null
                    ? !File.Exists(reportPath)
                    : File.ReadAllBytes(reportPath).AsSpan().SequenceEqual(reportBefore)),
                "Terminal cancellation published or replaced a projection report.");
        }
        finally
        {
            fixture.Dispose();
        }

        Require(!Directory.Exists(captureRoot),
            "The cancelled or rejected owned fixture was not cleaned up.");
    }

    private static void MissingBucketCalibrationAndSyntheticInputAreInconclusive(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        var settings = CreateSettings();
        using var fixture = OwnedDatasetFixture.Create(paths, "calibration-coverage");
        fixture.Publish(ValidRecords(settings));
        var input = CreateInput(fixture, paths, sourceSnapshotSha256, settings);
        var buckets = input.Buckets.ToArray();
        var ordinaryIndex = Array.FindIndex(
            buckets,
            value => value.RouteClass == IndexWorkerProductionRouteOwners.OrdinaryYaml);
        Require(ordinaryIndex >= 0,
            "The generated Dataset did not produce an ordinary YAML bucket.");
        buckets[ordinaryIndex] = buckets[ordinaryIndex] with { SizeBucket = "medium" };
        var missingCalibrationInput = input with { Buckets = buckets };
        missingCalibrationInput.Validate();
        var cells = RebuildProjectionGateRunner.CreatePureDefinitions()
            .Select(DeterministicProjectionCellExecutor.CreateResult)
            .ToArray();
        var missing = RebuildProjectionProjector.Evaluate(
            missingCalibrationInput,
            cells,
            hardSafetyValid: true);
        var synthetic = RebuildProjectionProjector.Evaluate(
            RebuildProjectionGateRunner.CreateSyntheticCalibrationInput(),
            cells,
            hardSafetyValid: true);
        var executor = new DeterministicProjectionCellExecutor();
        var mismatch = ExpectContractFailure(() => RebuildProjectionGateRunner.RunAsync(
                paths,
                new string('f', 64),
                input,
                executor)
            .GetAwaiter().GetResult());
        Require(missing.Decision == RebuildProjectionDecision.Inconclusive &&
            missing.Reason == "matrix_bucket_missing" &&
            synthetic.Decision == RebuildProjectionDecision.Inconclusive &&
            synthetic.Reason == "sanitized_projection_unavailable" &&
            mismatch.Code == "rebuild_projection_input_source_mismatch" &&
            executor.ExecutionCount == 0,
            "Missing size calibration, synthetic input, or source drift did not fail closed.");
    }

    private static RebuildProjectionInput CreateInput(
        OwnedDatasetFixture fixture,
        ProjectServicePaths paths,
        string sourceSnapshotSha256,
        IndexWorkerAttemptSettingsHandoff settings,
        string? expectedManifestSha256 = null,
        RebuildProjectionRouteEvidence? routeEvidence = null) =>
        RebuildProjectionDatasetAdapter.CreateAndWriteBoundedFixture(
            paths,
            fixture.DatasetDirectory,
            expectedManifestSha256 ?? fixture.ManifestSha256,
            sourceSnapshotSha256,
            settings,
            routeEvidence ?? CreateRouteEvidence(
                fixture, ValidRecords(settings), settings),
            fixture.InputPath);

    private static void AssertDatasetRejected(
        ProjectServicePaths paths,
        string sourceSnapshotSha256,
        IndexWorkerAttemptSettingsHandoff settings,
        string name,
        IReadOnlyList<RepresentativeDatasetRecord> records)
    {
        using var fixture = OwnedDatasetFixture.Create(paths, name);
        fixture.Publish(records);
        ExpectContractFailure(() => CreateInput(
            fixture, paths, sourceSnapshotSha256, settings));
        Require(!File.Exists(fixture.InputPath),
            "An invalid Dataset record stream published a projection input.");
    }

    internal static IReadOnlyList<RepresentativeDatasetRecord> ValidRecords(
        IndexWorkerAttemptSettingsHandoff settings) =>
        new[]
        {
            Indexed("Assets/001-script.cs", 1, 128, 64,
                "opaque_identity_v1", "code_target"),
            Indexed("Assets/002-small.asset", 2, 1_024, 64,
                "unity_yaml_v1", "yaml_candidate"),
            Indexed("Assets/003-large.unity", 3,
                settings.ParallelActivationThresholdBytes, 64,
                "unity_yaml_v1", "yaml_candidate"),
            new RepresentativeDatasetRecord(
                "Assets/004-missing.asset", "Assets", ManifestRecordState.MissingMeta,
                "unity_yaml_v1", "yaml_candidate", Guid: null,
                Source: new RepresentativeDatasetContentLock(16, new string('a', 64)),
                Meta: null, FailureCode: null),
            new RepresentativeDatasetRecord(
                "Assets/005-orphan.asset", "Assets", ManifestRecordState.OrphanMeta,
                "unity_yaml_v1", "yaml_candidate", Guid: null, Source: null,
                Meta: new RepresentativeDatasetContentLock(16, new string('b', 64)),
                FailureCode: null),
            new RepresentativeDatasetRecord(
                "Assets/006-invalid.asset", "Assets", ManifestRecordState.InvalidMeta,
                "unity_yaml_v1", "yaml_candidate", Guid: null, Source: null,
                Meta: new RepresentativeDatasetContentLock(16, new string('b', 64)),
                FailureCode: "invalid_meta")
        };

    private static RepresentativeDatasetRecord Indexed(
        string logicalPath,
        int identity,
        long sourceBytes,
        long metaBytes,
        string providerKind,
        string resourceClass) =>
        new(
            logicalPath,
            "Assets",
            ManifestRecordState.Indexed,
            providerKind,
            resourceClass,
            identity.ToString("x32", CultureInfo.InvariantCulture),
            new RepresentativeDatasetContentLock(sourceBytes, new string('a', 64)),
            new RepresentativeDatasetContentLock(metaBytes, new string('b', 64)),
            FailureCode: null);

    internal static RebuildProjectionRouteEvidence CreateRouteEvidence(
        OwnedDatasetFixture fixture,
        IReadOnlyList<RepresentativeDatasetRecord> records,
        IndexWorkerAttemptSettingsHandoff settings,
        bool admitV4 = true)
    {
        var decisions = records
            .Where(value => value.State == ManifestRecordState.Indexed)
            .Select(value =>
            {
                var candidate = value.ProviderKind == "unity_yaml_v1" &&
                    value.ResourceClass == "yaml_candidate" &&
                    value.LogicalPath.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) &&
                    value.Source!.Bytes >= settings.ParallelActivationThresholdBytes;
                return new RebuildProjectionRecordRouteEvidence(
                    RebuildProjectionRouteEvidence.ComputeRecordBindingSha256(value),
                    value.ProviderKind == "opaque_identity_v1"
                        ? IndexWorkerProductionRouteOwners.IdentityOnly
                        : candidate && admitV4 &&
                            settings.Mode == IndexWorkerAttemptSettingsHandoff.AutomaticMode
                            ? IndexWorkerProductionRouteOwners.LargeYamlV4
                            : IndexWorkerProductionRouteOwners.OrdinaryYaml,
                    candidate
                        ? admitV4 && settings.Mode ==
                            IndexWorkerAttemptSettingsHandoff.AutomaticMode
                            ? RebuildProjectionPrefixAdmission.Admitted
                            : RebuildProjectionPrefixAdmission.NotAdmitted
                        : RebuildProjectionPrefixAdmission.NotApplicable);
            })
            .ToArray();
        return new RebuildProjectionRouteEvidence(
            RebuildProjectionRouteEvidence.ExpectedSchema,
            fixture.RecordsSha256,
            settings.SettingsConfigurationHash,
            settings.EffectiveProfileConfigurationHash,
            settings.Mode,
            decisions);
    }

    internal static IndexWorkerAttemptSettingsHandoff CreateSettings(
        string? projectId = null,
        string mode = IndexWorkerAttemptSettingsHandoff.AutomaticMode)
    {
        var id = projectId ?? Guid.NewGuid().ToString("D");
        var document = IndexWorkerParallelSettingsDocument.CreateDefault(id);
        var automatic = IndexWorkerPreviewProfileComposer.Compose(document);
        return mode == IndexWorkerAttemptSettingsHandoff.AutomaticMode
            ? automatic
            : IndexWorkerAttemptSettingsHandoff.Create(
                id,
                IndexWorkerAttemptSettingsHandoff.ProjectOverrideSource,
                mode,
                automatic.ParallelActivationThresholdBytes,
                automatic.TargetRangeBytes,
                automatic.DeadlineMilliseconds,
                automatic.SettingsProfileEpoch,
                automatic.EffectiveProfile);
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

    private static void ExpectCancellation(Action action)
    {
        try
        {
            action();
        }
        catch (OperationCanceledException)
        {
            return;
        }
        throw new InvalidOperationException("Expected cancellation to stop Dataset projection.");
    }

    private static bool IsSourceFree(
        string value,
        ProjectServicePaths paths,
        OwnedDatasetFixture fixture) =>
        !value.Contains(paths.ProjectRoot, StringComparison.OrdinalIgnoreCase) &&
        !value.Contains(fixture.CaptureRoot, StringComparison.OrdinalIgnoreCase) &&
        !value.Contains(Environment.UserName, StringComparison.OrdinalIgnoreCase) &&
        !value.Contains(":\\", StringComparison.Ordinal) &&
        !value.Contains("Assets/", StringComparison.Ordinal) &&
        !value.Contains("logical_path", StringComparison.Ordinal) &&
        !value.Contains("source_sha256", StringComparison.Ordinal) &&
        !value.Contains("meta_sha256", StringComparison.Ordinal) &&
        !value.Contains(new string('a', 64), StringComparison.Ordinal) &&
        !value.Contains(new string('b', 64), StringComparison.Ordinal) &&
        !Enumerable.Range(1, 6).Any(identity => value.Contains(
            identity.ToString("x32", CultureInfo.InvariantCulture),
            StringComparison.Ordinal));

    private static long ToMicroseconds(Stopwatch stopwatch) =>
        Math.Max(1, stopwatch.ElapsedTicks * 1_000_000 / Stopwatch.Frequency);

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class DeterministicProjectionCellExecutor : IRebuildProjectionCellExecutor
    {
        public int ExecutionCount { get; private set; }

        public ValueTask<RebuildProjectionCellResult> ExecuteAsync(
            RebuildProjectionCellDefinition definition,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ExecutionCount++;
            return ValueTask.FromResult(CreateResult(definition));
        }

        public static RebuildProjectionCellResult CreateResult(
            RebuildProjectionCellDefinition definition)
        {
            var yaml = definition.RouteMix.OrdinaryYaml != 0 ||
                definition.RouteMix.LargeYamlV4 != 0;
            var v4 = definition.RouteMix.LargeYamlV4 != 0;
            var inclusive = checked(definition.RouteMix.Total * 100_000L);
            return new RebuildProjectionCellResult(
                definition.CellId,
                definition.Workload,
                definition.CalibrationSizeBucket,
                definition.RequestedConcurrency,
                definition.FirstWaveConcurrency,
                v4 ? 4 : yaml ? 1 : 0,
                definition.RouteMix.Total,
                definition.RouteMix,
                CalibrationSourceBytes: definition.CalibrationSizeBucket == "large"
                    ? 256L * 1024 * 1024
                    : definition.RouteMix.Total,
                CalibrationLargestSourceBytes: definition.CalibrationSizeBucket == "large"
                    ? 256L * 1024 * 1024
                    : 1,
                ProviderAttemptCount: checked(definition.RouteMix.OrdinaryYaml +
                    definition.RouteMix.LargeYamlV4),
                FactCount: yaml ? definition.RouteMix.Total : 0,
                InclusiveWallMicroseconds: inclusive,
                ExclusiveRouteMicroseconds: inclusive,
                CapacityRequestedCount: definition.RouteMix.Total,
                CapacityGrantedCount: definition.RouteMix.Total,
                CapacityWaitedCount: 0,
                CapacityReleasedCount: definition.RouteMix.Total,
                CapacityWaitMicroseconds: 0,
                CapacityPeakMetadataIo: 1,
                CapacityPeakContentStream: yaml ? 1 : 0,
                CapacityPeakParser: v4 ? 4 : yaml ? 1 : 0,
                CapacityPeakMemory: 1,
                CapacityBalanced: true,
                CapacityInternallyConsistent: true,
                AggregatorQueueHighWater: yaml ? 1 : 0,
                AggregatorBackpressureWaitCount: 0,
                AggregatorWriterConnectionCount: 1,
                PeakWorkingSetBytes: 0,
                V4FinalRangeCount: v4 ? 4 : 0,
                V4ParserCount: v4 ? 4 : 0,
                V4RegressionEntry: v4
                    ? RebuildProjectionGateRunner.FourParserRegressionEntryIdentity
                    : null,
                V4RouteOwner: v4 ? IndexWorkerProductionRouteOwners.LargeYamlV4 : null,
                ConfigurationSha256: Sha("projection-cell:" + definition.CellId),
                RouteOutcome: "success",
                NoPublication: true,
                CleanupOutcome: "removed",
                FailureCode: null);
        }
    }

    private sealed class TerminalCancellingProjectionCellExecutor :
        IRebuildProjectionCellExecutor
    {
        private readonly CancellationTokenSource cancellation;

        public TerminalCancellingProjectionCellExecutor(CancellationTokenSource cancellation)
        {
            this.cancellation = cancellation;
        }

        public int ExecutionCount { get; private set; }

        public ValueTask<RebuildProjectionCellResult> ExecuteAsync(
            RebuildProjectionCellDefinition definition,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ExecutionCount++;
            var result = DeterministicProjectionCellExecutor.CreateResult(definition);
            if (ExecutionCount == 9)
            {
                cancellation.Cancel();
            }
            return ValueTask.FromResult(result);
        }
    }

    internal sealed class OwnedDatasetFixture : IDisposable
    {
        private readonly RepresentativeProjectEntryPaths entryPaths;
        private bool disposed;

        private OwnedDatasetFixture(
            RepresentativeProjectEntryPaths entryPaths,
            string captureRoot,
            string datasetDirectory,
            string inputPath)
        {
            this.entryPaths = entryPaths;
            CaptureRoot = captureRoot;
            DatasetDirectory = datasetDirectory;
            InputPath = inputPath;
        }

        public string CaptureRoot { get; }

        public string DatasetDirectory { get; }

        public string InputPath { get; }

        public string ManifestSha256 { get; private set; } = string.Empty;

        public string RecordsSha256 { get; private set; } = string.Empty;

        public static OwnedDatasetFixture Create(ProjectServicePaths paths, string name)
        {
            var entryPaths = new RepresentativeProjectEntryPaths(paths.ProjectRoot);
            var captureRoot = Path.Combine(
                entryPaths.ReportRoot,
                "projection-input-" + name);
            entryPaths.AssertTemporaryPath(captureRoot);
            var datasetDirectory = Path.Combine(captureRoot, "dataset");
            var inputPath = Path.Combine(
                captureRoot,
                RebuildProjectionDatasetAdapter.InputFileName);
            Directory.CreateDirectory(datasetDirectory);
            return new OwnedDatasetFixture(
                entryPaths,
                captureRoot,
                datasetDirectory,
                inputPath);
        }

        public void Publish(
            IReadOnlyList<RepresentativeDatasetRecord> records,
            string? receiptManifestSha256 = null,
            IReadOnlyList<RepresentativeDatasetProviderBucket>? providerBuckets = null,
            long? missingMetaCountOverride = null,
            IReadOnlyList<string>? excludes = null,
            IReadOnlyList<string>? logicalRoots = null)
        {
            ArgumentNullException.ThrowIfNull(records);
            var scopeExcludes = excludes ?? Array.Empty<string>();
            var scopeRoots = logicalRoots ?? new[] { "Assets" };
            var recordsPath = Path.Combine(
                DatasetDirectory,
                RepresentativeDatasetPreparer.RecordsFileName);
            using (var stream = new FileStream(
                recordsPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                foreach (var record in records)
                {
                    var bytes = JsonSerializer.SerializeToUtf8Bytes(
                        record,
                        ProjectServiceJson.CanonicalOptions);
                    stream.Write(bytes);
                    stream.WriteByte((byte)'\n');
                }
            }

            var indexed = records.Where(value => value.State == ManifestRecordState.Indexed)
                .ToArray();
            var missingMetaCount = missingMetaCountOverride ??
                records.LongCount(value => value.State == ManifestRecordState.MissingMeta);
            var orphanMetaCount = records.LongCount(
                value => value.State == ManifestRecordState.OrphanMeta);
            var invalidMetaCount = records.LongCount(
                value => value.State == ManifestRecordState.InvalidMeta);
            var sourceBytes = indexed.Sum(value => value.Source?.Bytes ?? 0);
            var metaBytes = indexed.Sum(value => value.Meta?.Bytes ?? 0);
            var largestSourceBytes = indexed.Length == 0
                ? 0
                : indexed.Max(value => value.Source?.Bytes ?? 0);
            var providers = providerBuckets ?? AggregateProviders(records);
            var scopeProjection = new RepresentativeDatasetScopeProjection(
                scopeRoots,
                scopeExcludes,
                RepresentativeDatasetPreparer.ResourceClassPolicy,
                RepresentativeDatasetPreparer.ProviderMapping);
            var scopeBytes = JsonSerializer.SerializeToUtf8Bytes(
                scopeProjection,
                ProjectServiceJson.CanonicalOptions);
            var scopeSha256 = LowerHex(SHA256.HashData(scopeBytes));
            var inventorySha256 = Sha("owned-generated-inventory");
            var recordCount = checked(
                indexed.LongLength + missingMetaCount + orphanMetaCount + invalidMetaCount);
            var manifest = new RepresentativeDatasetManifest(
                RepresentativeDatasetPreparer.Schema,
                SchemaVersion: 1,
                DatasetId: Guid.NewGuid().ToString("D", CultureInfo.InvariantCulture)
                    .ToLowerInvariant(),
                CapturedUtc: "2026-09-16T00:00:00Z",
                new RepresentativeDatasetScope(
                    scopeRoots,
                    scopeExcludes,
                    RepresentativeDatasetPreparer.ResourceClassPolicy,
                    RepresentativeDatasetPreparer.ProviderMapping,
                    scopeSha256),
                new RepresentativeDatasetIntegrity(
                    RepresentativeDatasetPreparer.RecordsFileName,
                    new FileInfo(recordsPath).Length,
                    RecordsSha256 = ComputeFileSha256(recordsPath),
                    inventorySha256,
                    inventorySha256,
                    StrongIdentityRequired: true,
                    AllRecordsRevalidated: true),
                new RepresentativeDatasetAggregate(
                    recordCount,
                    indexed.LongLength,
                    missingMetaCount,
                    orphanMetaCount,
                    sourceBytes,
                    metaBytes,
                    largestSourceBytes,
                    providers,
                    invalidMetaCount),
                new RepresentativeDatasetTelemetry(
                    sourceBytes,
                    metaBytes,
                    StableHashPassCount: checked(indexed.LongLength * 2),
                    FinalIdentityCheckCount: checked(indexed.LongLength * 2),
                    MaximumOpenStreams: 1,
                    ElapsedMilliseconds: 1));
            var manifestPath = Path.Combine(
                DatasetDirectory,
                RepresentativeDatasetPreparer.ManifestFileName);
            WriteCanonicalNew(manifestPath, manifest);
            ManifestSha256 = ComputeFileSha256(manifestPath);
            PublishReceipt(
                manifest,
                receiptManifestSha256 ?? ManifestSha256);
        }

        public static IReadOnlyList<RepresentativeDatasetProviderBucket> AggregateProviders(
            IReadOnlyList<RepresentativeDatasetRecord> records) =>
            records
                .Where(value => value.State == ManifestRecordState.Indexed)
                .GroupBy(
                    value => value.ProviderKind + "\n" + value.ResourceClass,
                    StringComparer.Ordinal)
                .Select(group => new RepresentativeDatasetProviderBucket(
                    group.First().ProviderKind,
                    group.First().ResourceClass,
                    group.LongCount(),
                    group.Sum(value => value.Source?.Bytes ?? 0),
                    group.Sum(value => value.Meta?.Bytes ?? 0),
                    group.Max(value => value.Source?.Bytes ?? 0)))
                .OrderBy(value => value.ProviderKind, StringComparer.Ordinal)
                .ThenBy(value => value.ResourceClass, StringComparer.Ordinal)
                .ToArray();

        public void MutateRecordsLockPreservingShape()
        {
            var path = Path.Combine(
                DatasetDirectory,
                RepresentativeDatasetPreparer.RecordsFileName);
            var text = File.ReadAllText(path, new UTF8Encoding(false, true));
            var mutated = text.Replace(
                new string('a', 64),
                new string('c', 64),
                StringComparison.Ordinal);
            Require(mutated != text, "The generated JSONL mutation did not change bytes.");
            File.WriteAllText(path, mutated, new UTF8Encoding(false, true));
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            entryPaths.AssertTemporaryPath(CaptureRoot);
            if (Directory.Exists(CaptureRoot))
            {
                Directory.Delete(CaptureRoot, recursive: true);
            }
        }

        private void PublishReceipt(
            RepresentativeDatasetManifest manifest,
            string manifestSha256)
        {
            const long frequency = 10;
            var phases = RepresentativeCaptureContract.PhaseNames.Select((name, index) =>
            {
                var duration = index == RepresentativeCaptureContract.PhaseNames.Length - 1
                    ? 0L
                    : 1L;
                return new RepresentativeCapturePhase(
                    name,
                    RepresentativeCaptureContract.PhaseRoles[index],
                    Entered: true,
                    Completed: true,
                    duration,
                    RepresentativeCaptureContract.TicksForSeconds(
                        frequency,
                        RepresentativeCaptureContract.PhaseTargetSeconds[index]),
                    TargetMissed: false);
            }).ToArray();
            var wall = phases.Sum(value => value.DurationTicks);
            var receipt = new RepresentativeCaptureResult(
                RepresentativeCaptureContract.ResultSchema,
                FinalHeartbeatSequence: 1,
                manifest.Scope.ScopeSha256,
                RepresentativeCaptureContract.TechnicalPass,
                TerminalReason: "completed",
                TerminalDetail: "none",
                frequency,
                wall,
                RepresentativeCaptureContract.TicksForSeconds(
                    frequency,
                    RepresentativeCaptureContract.CaptureTargetSeconds),
                CaptureTargetMissed: false,
                phases,
                new RepresentativeCaptureCounters(
                    manifest.Aggregate.RecordCount,
                    manifest.Telemetry.SourceContentBytesRead,
                    manifest.Telemetry.MetaContentBytesRead,
                    manifest.Telemetry.StableHashPassCount,
                    manifest.Telemetry.FinalIdentityCheckCount,
                    manifest.Telemetry.MaximumOpenStreams),
                RepresentativeCaptureContract.NoCancellation,
                CancellationRequestTick: 0,
                new RepresentativeCaptureDatasetBinding(
                    Published: true,
                    manifest.Schema,
                    manifest.DatasetId,
                    manifestSha256));
            var datasetPaths = new RepresentativeDatasetPaths(
                entryPaths.ProjectRoot,
                DatasetDirectory);
            new RepresentativeCaptureEvidenceStore(datasetPaths).PublishResult(receipt);
        }

        private static void WriteCanonicalNew<T>(string path, T value)
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(
                value,
                ProjectServiceJson.CanonicalOptions);
            using var stream = new FileStream(
                path,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None);
            stream.Write(bytes);
            stream.WriteByte((byte)'\n');
        }
    }

    private static string ComputeFileSha256(string path)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            64 * 1024,
            FileOptions.SequentialScan);
        return LowerHex(SHA256.HashData(stream));
    }

    private static string Sha(string value) =>
        LowerHex(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static string LowerHex(ReadOnlySpan<byte> value) =>
        Convert.ToHexString(value).ToLowerInvariant();
}
