using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Aggregator = Rice.UnityResDB.FactAggregator;
using StableReader = Rice.UnityResDB.StableReader;
#if RESDB_PROVIDER_VALIDATION_HARNESS
using YamlProvider = Rice.UnityResDB.UnityYamlProvider;
#endif

namespace Rice.UnityResDB.ProjectService;

internal static class RebuildProjectionGateContractTests
{
    private static readonly (string Name, Action<ProjectServicePaths, string> Run)[] Fixtures =
    {
        ("generated_matrix_uses_production_routes_and_persists_source_free_report",
            GeneratedMatrixUsesProductionRoutesAndPersistsSourceFreeReport),
        ("projection_formula_and_decision_bands_are_deterministic",
            ProjectionFormulaAndDecisionBandsAreDeterministic),
        ("missing_input_invalid_evidence_and_safety_failure_fail_closed",
            MissingInputInvalidEvidenceAndSafetyFailureFailClosed)
    };

    public static IReadOnlyList<ContractFixtureResult> RunFocused(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        ArgumentNullException.ThrowIfNull(paths);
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

    private static void GeneratedMatrixUsesProductionRoutesAndPersistsSourceFreeReport(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        var report = RebuildProjectionGateRunner.RunAsync(
                paths,
                sourceSnapshotSha256,
                new ProductionProjectionCellExecutor(paths))
            .GetAwaiter().GetResult();
        var identityCells = report.Cells.Where(value => value.Workload == "identity_only")
            .OrderBy(value => value.RequestedConcurrency)
            .ToArray();
        var ordinaryCells = report.Cells.Where(value => value.Workload == "ordinary_yaml")
            .OrderBy(value => value.RequestedConcurrency)
            .ToArray();
        var large = report.Cells.Single(value => value.Workload == "large_yaml_v4");
        var mixed = report.Cells.Single(value => value.Workload == "mixed");
        Require(
            identityCells.Select(value => value.RequestedConcurrency)
                .SequenceEqual(new[] { 1, 2, 4, 8 }) &&
            identityCells.All(value =>
                value.EffectiveRouteConcurrency == Math.Min(2, value.RequestedConcurrency) &&
                value.RouteMix.IdentityOnly == value.RecordCount &&
                value.ProviderAttemptCount == 0),
            "Identity-only matrix concurrency was not explicitly measured through the production Governor.");
        Require(
            ordinaryCells.Select(value => value.RequestedConcurrency)
                .SequenceEqual(new[] { 1, 2, 4 }) &&
            ordinaryCells.All(value =>
                value.EffectiveRouteConcurrency == 1 &&
                value.EffectiveParserConcurrency == 1 &&
                value.RouteMix.OrdinaryYaml == value.RecordCount &&
                value.ProviderAttemptCount == value.RecordCount && value.FactCount > 0),
            "Ordinary YAML matrix cells did not preserve the single-stream production capacity boundary.");
        Require(
            large is
            {
                RequestedConcurrency: 4,
                EffectiveRouteConcurrency: 1,
                EffectiveParserConcurrency: 4,
                V4FinalRangeCount: 4,
                V4ParserCount: 4,
                V4RegressionEntry: RebuildProjectionGateRunner.FourParserRegressionEntryIdentity,
                V4RouteOwner: IndexWorkerProductionRouteOwners.LargeYamlV4,
                ProviderAttemptCount: 1
            } && large.FactCount > 0,
            "The generated large-YAML cell did not execute the four-Parser production v4 route.");
        Require(
            RebuildProjectionGateRunner.FourParserRegressionEntryIdentity ==
#if RESDB_PROVIDER_VALIDATION_HARNESS
                YamlProvider.DocumentRangeV4LaneStepMeasurementMatrix.ContractIdentity,
#else
                "unity-yaml-document-range-v4-four-to-five-lane-measurement/v1",
#endif
            "The projection large-YAML cell is not bound to the existing generated v4 regression entry.");
        Require(
            mixed.RouteMix == new RebuildProjectionRouteMix(2, 2, 1) &&
            mixed.RequestedConcurrency == report.SelectedMixedConcurrency &&
            mixed.EffectiveRouteConcurrency <= mixed.RequestedConcurrency &&
            mixed.EffectiveParserConcurrency == 4 && mixed.V4ParserCount == 4 &&
            mixed.FactCount > 0,
            "The selected mixed profile did not execute the exact generated production route mix.");
        Require(
            report.Cells.All(value =>
                value.CapacityBalanced && value.CapacityInternallyConsistent &&
                value.CapacityRequestedCount == value.RecordCount &&
                value.CapacityGrantedCount == value.RecordCount &&
                value.CapacityReleasedCount == value.RecordCount &&
                value.NoPublication && value.CleanupOutcome == "removed" &&
                value.RouteOutcome == "success" && value.FailureCode == null) &&
            report.Projection.Decision == RebuildProjectionDecision.Inconclusive &&
            report.Projection.Reason == "sanitized_projection_unavailable" &&
            !report.InputProjection.QualifiesRealProjection && !report.PublicationObserved,
            "Synthetic calibration incorrectly qualified a real rebuild or lost safety evidence.");

        var reportPath = Path.Combine(paths.ReportRoot, "rebuild-projection-gate.json");
        var bytes = File.ReadAllBytes(reportPath);
        var text = Encoding.UTF8.GetString(bytes);
        Require(
            bytes.Length <= RebuildProjectionReportCodec.MaximumReportBytes &&
            bytes[^1] == (byte)'\n' &&
            !text.Contains(paths.ProjectRoot, StringComparison.OrdinalIgnoreCase) &&
            !text.Contains(paths.RunRoot, StringComparison.OrdinalIgnoreCase) &&
            !text.Contains(Environment.UserName, StringComparison.OrdinalIgnoreCase) &&
            !text.Contains(":\\", StringComparison.Ordinal) &&
            !text.Contains("Assets/", StringComparison.Ordinal) &&
            !text.Contains(".meta", StringComparison.OrdinalIgnoreCase) &&
            !text.Contains("logical_path", StringComparison.Ordinal),
            "The bounded projection report retained a path, source identity, or machine identity.");
        var persisted = RebuildProjectionReportCodec.Read(reportPath);
        Require(
            RebuildProjectionReportCodec.SerializeCanonical(report).AsSpan().SequenceEqual(
                RebuildProjectionReportCodec.SerializeCanonical(persisted)),
            "The projection report did not re-read with identical canonical bytes.");
    }

    private static void ProjectionFormulaAndDecisionBandsAreDeterministic(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        _ = paths;
        _ = sourceSnapshotSha256;
        var definitions = RebuildProjectionGateRunner.CreatePureDefinitions();
        var cells = definitions.Select(definition => CreateMeasuredCell(
                definition,
                definition.Workload switch
                {
                    "identity_only" => 100_000L,
                    "ordinary_yaml" => 200_000L,
                    "large_yaml_v4" => 300_000L,
                    _ => throw new InvalidOperationException("Unexpected pure workload.")
                }))
            .ToArray();
        var input = new RebuildProjectionInput(
            RebuildProjectionInput.ExpectedSchema,
            "sanitized_aggregate",
            QualifiesRealProjection: true,
            CaptureReceiptSha256: new string('1', 64),
            DatasetManifestSha256: new string('2', 64),
            DatasetRecordsSha256: new string('3', 64),
            DatasetScopeSha256: new string('4', 64),
            ProjectionSourceSnapshotSha256: new string('5', 64),
            SettingsConfigurationSha256: new string('6', 64),
            EffectiveProfileConfigurationSha256: new string('7', 64),
            RepresentativeDatasetPreparer.ProviderMapping,
            RebuildProjectionDatasetAdapter.RoutePolicyIdentity,
            RebuildProjectionDatasetAdapter.BucketPolicyIdentity,
            IndexWorkerAttemptSettingsHandoff.PreviewActivationThresholdBytes,
            new RebuildProjectionCoverage(
                TotalRecordCount: 31,
                IndexedRecordCount: 31,
                ExcludedRecordCount: 0,
                MissingMetaCount: 0,
                OrphanMetaCount: 0,
                InvalidMetaCount: 0,
                IndexedSourceBytes: 31,
                IndexedMetaBytes: 31,
                LargestSourceBytes: 1),
            new[]
            {
                new RebuildProjectionProviderAggregate(
                    "opaque_identity_v1", "code_target", 10, 10, 10, 1),
                new RebuildProjectionProviderAggregate(
                    "unity_yaml_v1", "yaml_candidate", 21, 21, 21, 1)
            },
            new[]
            {
                new RebuildProjectionInputBucket(
                    IndexWorkerProductionRouteOwners.IdentityOnly,
                    "small",
                    10),
                new RebuildProjectionInputBucket(
                    IndexWorkerProductionRouteOwners.OrdinaryYaml,
                    "small",
                    20),
                new RebuildProjectionInputBucket(
                    IndexWorkerProductionRouteOwners.LargeYamlV4,
                    "large",
                    1)
            },
            new RebuildProjectionRouteEvidenceBinding(
                RebuildProjectionRouteEvidence.ExpectedSchema,
                new string('8', 64),
                new string('3', 64),
                new string('6', 64),
                new string('7', 64),
                IndexWorkerAttemptSettingsHandoff.AutomaticMode,
                IndexedRecordCount: 31,
                AdmittedV4RecordCount: 1));
        var first = RebuildProjectionProjector.Evaluate(input, cells, hardSafetyValid: true);
        var second = RebuildProjectionProjector.Evaluate(input, cells, hardSafetyValid: true);
        Require(
            first == second &&
            first.ProjectedPointMicroseconds == 6_300_000 &&
            first.ProjectedUpperMicroseconds == 7_875_000 &&
            first.UncertaintyMicroseconds == 1_575_000 &&
            first.Decision == RebuildProjectionDecision.EligibleForUserAuthorization &&
            RebuildProjectionProjector.ClassifyBand(500_000_000, 600_000_000) ==
                RebuildProjectionDecision.EligibleForUserAuthorization &&
            RebuildProjectionProjector.ClassifyBand(600_000_001, 700_000_000) ==
                RebuildProjectionDecision.FocusedOptimizationRequired &&
            RebuildProjectionProjector.ClassifyBand(750_000_001, 800_000_000) ==
                RebuildProjectionDecision.ArchitectureAdjustmentRequired &&
            RebuildProjectionProjector.ClassifyBand(590_000_000, 610_000_000) ==
                RebuildProjectionDecision.Inconclusive,
            "Projection arithmetic or the 600s/750s decision bands are not deterministic.");
    }

    private static void MissingInputInvalidEvidenceAndSafetyFailureFailClosed(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        _ = paths;
        _ = sourceSnapshotSha256;
        var cells = RebuildProjectionGateRunner.CreatePureDefinitions()
            .Select(value => CreateMeasuredCell(value, 100_000))
            .ToArray();
        var missing = RebuildProjectionProjector.Evaluate(
            input: null,
            cells,
            hardSafetyValid: true);
        var invalidCells = cells.ToArray();
        invalidCells[0] = invalidCells[0] with { CapacityBalanced = false };
        var invalid = RebuildProjectionProjector.Evaluate(
            RebuildProjectionGateRunner.CreateSyntheticCalibrationInput(),
            invalidCells,
            hardSafetyValid: true);
        var hardFailure = RebuildProjectionProjector.Evaluate(
            RebuildProjectionGateRunner.CreateSyntheticCalibrationInput(),
            cells,
            hardSafetyValid: false);
        Require(
            missing.Decision == RebuildProjectionDecision.Inconclusive &&
            missing.Reason == "projection_input_missing" &&
            invalid.Decision == RebuildProjectionDecision.Blocked &&
            invalid.Reason == "hard_safety_evidence_invalid" &&
            hardFailure.Decision == RebuildProjectionDecision.Blocked &&
            hardFailure.Reason == "hard_safety_evidence_invalid",
            "Missing input or invalid safety evidence did not fail closed.");
    }

    private static RebuildProjectionCellResult CreateMeasuredCell(
        RebuildProjectionCellDefinition definition,
        long perRecordMicroseconds)
    {
        var containsYaml = definition.RouteMix.OrdinaryYaml != 0 ||
            definition.RouteMix.LargeYamlV4 != 0;
        var containsV4 = definition.RouteMix.LargeYamlV4 != 0;
        return new RebuildProjectionCellResult(
            definition.CellId,
            definition.Workload,
            definition.CalibrationSizeBucket,
            definition.RequestedConcurrency,
            EffectiveRouteConcurrency: 1,
            EffectiveParserConcurrency: containsV4 ? 4 : containsYaml ? 1 : 0,
            definition.RouteMix.Total,
            definition.RouteMix,
            CalibrationSourceBytes: definition.CalibrationSizeBucket == "large"
                ? 256L * 1024 * 1024
                : definition.RouteMix.Total,
            CalibrationLargestSourceBytes: definition.CalibrationSizeBucket == "large"
                ? 256L * 1024 * 1024
                : 1,
            ProviderAttemptCount: definition.RouteMix.OrdinaryYaml +
                definition.RouteMix.LargeYamlV4,
            FactCount: containsYaml ? definition.RouteMix.Total : 0,
            InclusiveWallMicroseconds: checked(perRecordMicroseconds *
                definition.RouteMix.Total),
            ExclusiveRouteMicroseconds: checked(perRecordMicroseconds *
                definition.RouteMix.Total),
            CapacityRequestedCount: definition.RouteMix.Total,
            CapacityGrantedCount: definition.RouteMix.Total,
            CapacityWaitedCount: 0,
            CapacityReleasedCount: definition.RouteMix.Total,
            CapacityWaitMicroseconds: 0,
            CapacityPeakMetadataIo: 1,
            CapacityPeakContentStream: containsYaml ? 1 : 0,
            CapacityPeakParser: containsYaml ? 1 : 0,
            CapacityPeakMemory: 1,
            CapacityBalanced: true,
            CapacityInternallyConsistent: true,
            AggregatorQueueHighWater: 1,
            AggregatorBackpressureWaitCount: 0,
            AggregatorWriterConnectionCount: 1,
            PeakWorkingSetBytes: 1,
            V4FinalRangeCount: containsV4 ? 4 : 0,
            V4ParserCount: containsV4 ? 4 : 0,
            V4RegressionEntry: containsV4
                ? RebuildProjectionGateRunner.FourParserRegressionEntryIdentity
                : null,
            V4RouteOwner: containsV4
                ? IndexWorkerProductionRouteOwners.LargeYamlV4
                : null,
            ConfigurationSha256: Sha("measured:" + definition.CellId),
            RouteOutcome: "success",
            NoPublication: true,
            CleanupOutcome: "removed",
            FailureCode: null);
    }

    private static long ToMicroseconds(Stopwatch stopwatch) =>
        Math.Max(1, stopwatch.ElapsedTicks * 1_000_000L / Stopwatch.Frequency);

    private static string Sha(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))
            .ToLowerInvariant();

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    internal sealed record ProjectionCalibrationCaseLease(
        string Root,
        string OwnershipToken);

    internal interface IProjectionCalibrationCaseStorage
    {
        ProjectionCalibrationCaseLease PrepareNew(
            ProjectServicePaths paths,
            string root);

        void DeleteOwned(
            ProjectServicePaths paths,
            ProjectionCalibrationCaseLease lease);
    }

    internal sealed class ProjectionCalibrationCaseStorage :
        IProjectionCalibrationCaseStorage
    {
        private const string OwnershipMarkerName = ".rebuild-projection-owner";
        private const int MaximumCleanupEntries = 20_000;

        public ProjectionCalibrationCaseLease PrepareNew(
            ProjectServicePaths paths,
            string root)
        {
            ArgumentNullException.ThrowIfNull(paths);
            paths.AssertOwned(root);
            if (File.Exists(root) || Directory.Exists(root))
            {
                throw new ProjectServiceContractException(
                    "rebuild_projection_calibration_case_exists",
                    "Projection calibration requires a new case directory.");
            }

            Directory.CreateDirectory(root);
            var ownershipToken = Guid.NewGuid().ToString("N");
            var markerPath = Path.Combine(root, OwnershipMarkerName);
            paths.AssertOwned(markerPath);
            try
            {
                using var marker = new FileStream(
                    markerPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.Read,
                    bufferSize: 128,
                    FileOptions.WriteThrough);
                marker.Write(Encoding.ASCII.GetBytes(ownershipToken));
                marker.Flush(flushToDisk: true);
            }
            catch (Exception exception)
            {
                throw new ProjectServiceContractException(
                    "rebuild_projection_calibration_ownership_failed",
                    "Projection calibration could not establish case ownership.",
                    exception);
            }
            return new ProjectionCalibrationCaseLease(root, ownershipToken);
        }

        public void DeleteOwned(
            ProjectServicePaths paths,
            ProjectionCalibrationCaseLease lease)
        {
            ArgumentNullException.ThrowIfNull(paths);
            ArgumentNullException.ThrowIfNull(lease);
            paths.AssertOwned(lease.Root);
            var markerPath = Path.Combine(lease.Root, OwnershipMarkerName);
            paths.AssertOwned(markerPath);
            if (!Directory.Exists(lease.Root) || !File.Exists(markerPath) ||
                !string.Equals(
                    File.ReadAllText(markerPath, Encoding.ASCII),
                    lease.OwnershipToken,
                    StringComparison.Ordinal))
            {
                throw new ProjectServiceContractException(
                    "rebuild_projection_calibration_not_owned",
                    "Projection calibration cleanup could not prove current ownership.");
            }

            var count = 0;
            foreach (var entry in Directory.EnumerateFileSystemEntries(
                lease.Root,
                "*",
                SearchOption.AllDirectories))
            {
                paths.AssertOwned(entry);
                if (++count > MaximumCleanupEntries ||
                    (File.GetAttributes(entry) & FileAttributes.ReparsePoint) != 0)
                {
                    throw new ProjectServiceContractException(
                        "rebuild_projection_cleanup_not_owned",
                        "Projection cleanup refused an unbounded or reparse-owned tree.");
                }
            }
            Directory.Delete(lease.Root, recursive: true);
        }
    }

    internal sealed class ProductionProjectionCellExecutor : IRebuildProjectionCellExecutor
    {
        private const long Mebibyte = 1024L * 1024L;

        private readonly ProjectServicePaths paths;
        private readonly IProjectionCalibrationCaseStorage caseStorage;
        private readonly Func<string, RebuildProjectionCellDefinition, CancellationToken,
            Task<RebuildProjectionCellResult>> executeOwnedAsync;

        public ProductionProjectionCellExecutor(ProjectServicePaths paths)
            : this(paths, new ProjectionCalibrationCaseStorage(), executeOwnedAsync: null)
        {
        }

        internal ProductionProjectionCellExecutor(
            ProjectServicePaths paths,
            IProjectionCalibrationCaseStorage caseStorage,
            Func<string, RebuildProjectionCellDefinition, CancellationToken,
                Task<RebuildProjectionCellResult>>? executeOwnedAsync)
        {
            this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
            this.caseStorage = caseStorage ??
                throw new ArgumentNullException(nameof(caseStorage));
            this.executeOwnedAsync = executeOwnedAsync ?? ExecuteOwnedAsync;
        }

        internal static string GetCaseRoot(ProjectServicePaths paths, string cellId)
        {
            ArgumentNullException.ThrowIfNull(paths);
            ArgumentException.ThrowIfNullOrWhiteSpace(cellId);
            var root = Path.Combine(
                paths.RunRoot,
                "cases",
                "rebuild-projection-" + cellId);
            paths.AssertOwned(root);
            return root;
        }

        public async ValueTask<RebuildProjectionCellResult> ExecuteAsync(
            RebuildProjectionCellDefinition definition,
            CancellationToken cancellationToken)
        {
            definition.Validate();
            var cellRoot = GetCaseRoot(paths, definition.CellId);
            var caseLease = caseStorage.PrepareNew(paths, cellRoot);
            RebuildProjectionCellResult? result = null;
            Exception? executionFailure = null;
            try
            {
                result = await executeOwnedAsync(cellRoot, definition, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                executionFailure = exception;
            }

            Exception? cleanupFailure = null;
            try
            {
                caseStorage.DeleteOwned(paths, caseLease);
            }
            catch (Exception exception)
            {
                cleanupFailure = exception;
            }
            if (executionFailure != null)
            {
                if (cleanupFailure != null)
                {
                    throw new RebuildProjectionCalibrationCleanupException(
                        executionFailure,
                        cleanupFailure);
                }
                ExceptionDispatchInfo.Capture(executionFailure).Throw();
            }
            if (cleanupFailure != null)
            {
                throw new ProjectServiceContractException(
                    "rebuild_projection_calibration_cleanup_failed",
                    "Projection calibration cleanup failed.",
                    cleanupFailure);
            }
            return (result ?? throw new InvalidOperationException(
                "Projection cell returned no measurement.")) with
            {
                CleanupOutcome = "removed"
            };
        }

        private async Task<RebuildProjectionCellResult> ExecuteOwnedAsync(
            string cellRoot,
            RebuildProjectionCellDefinition definition,
            CancellationToken cancellationToken)
        {
            var sourceRoot = Path.Combine(cellRoot, "generated-source");
            Directory.CreateDirectory(sourceRoot);
            using var generated = GenerateWorkload(sourceRoot, definition.RouteMix);
            var projectId = Guid.NewGuid().ToString("D");
            var resolutionToken = Sha("projection-root:" + definition.CellId);
            var binding = new IndexWorkerSourceRoot(
                "Assets",
                sourceRoot,
                ManifestRootKind.Assets,
                resolutionToken,
                SyntheticFixture: true);
            var root = new ProductionSourceRoot(
                new ManifestRootStamp("Assets", ManifestRootKind.Assets, resolutionToken),
                binding);
            var sourceRoots = new[] { root };
            var excludes = new ProductionExcludeMatcher(Array.Empty<string>());
            var inclusive = Stopwatch.StartNew();
            var records = ProductionManifestScanner.Enumerate(
                    sourceRoots,
                    excludes,
                    cancellationToken)
                .OrderBy(value => value.LogicalPath, StringComparer.Ordinal)
                .ToArray();
            Require(records.Length == definition.RouteMix.Total &&
                records.All(value => value.State == ManifestRecordState.Indexed),
                "Generated projection records did not form one complete Manifest cell.");
            var scope = new ManifestScopeDescriptor(
                Sha("projection-scope:" + definition.CellId),
                new[] { root.Scope });
            var manifest = ReconcileManifestStore.Publish(
                paths,
                Path.Combine(cellRoot, "manifest"),
                scope,
                records,
                IndexWorkerProcess.ManifestOptions);
            var plan = new ManifestReconcilePlan(
                ManifestReconcileMode.Full,
                new[] { ManifestReconcileReason.ManualFull },
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>());
            var limits = CreateLimits(definition.RequestedConcurrency);
            var attemptSettings = CreateAttemptSettings(projectId);
            var profile = ProductionExecutionProfileSnapshot.CreatePoc(limits);
            var request = new IndexWorkerRequest(
                IndexWorkerRequest.ExpectedSchema,
                "projection-" + Sha(definition.CellId)[..24],
                Guid.NewGuid().ToString("D"),
                manifest.DescriptorPath,
                plan,
                new IndexWorkerManifestReceipt(
                    IndexWorkerManifestReceipt.ExpectedSchema,
                    ManifestInvariant.ComputeScopeHash(manifest.Descriptor.Scope),
                    ManifestReconcilePlanner.ComputePlanHash(plan),
                    IndexWorkerProtocol.ComputeSha256(manifest.DescriptorPath),
                    manifest.Descriptor.RecordCount,
                    manifest.Descriptor.IndexedRecordCount,
                    Complete: true,
                    Failure: null),
                new[] { binding },
                attemptSettings,
                profile,
                RequireCompleteCandidate: true)
            {
                WorkerLaunchId = Guid.NewGuid().ToString("D")
            };
            request.Validate(paths);
            var resolver = new IndexWorkerSourceResolver(paths, manifest, request.SourceRoots);
            var aggregatorLimits = new Aggregator.AggregatorLimits(
                limits.AggregatorChannelCapacity,
                limits.MaximumOpenAttempts,
                new Aggregator.FactBatchLimits(
                    limits.MaximumFactCountPerBatch,
                    limits.MaximumFactBytesPerBatch),
                new Aggregator.TargetCatalogBatchLimits(
                    limits.MaximumTargetCatalogEntriesPerBatch,
                    limits.MaximumTargetCatalogBytesPerBatch));
            var stableFileReader = new StableReader.StableFileReader();
            var metaAdapter = new StableReader.MetaYamlAdapter();
            var stableCoordinator = new StableReader.MetaFirstCoordinator(
                stableFileReader,
                metaAdapter,
                defaultQuietWindowMilliseconds: 1,
                defaultMaxRetries: 1);
            var identityOnlyReader = new StableReader.IdentityOnlyAssetReader(
                stableFileReader,
                metaAdapter);
            var metrics = new IndexWorkerRuntimeMetrics();
            var candidateDatabasePath = Path.Combine(cellRoot, "candidate", "resdb.sqlite");
            Directory.CreateDirectory(Path.GetDirectoryName(candidateDatabasePath)!);
            using var guard = new IndexWorkerResourceGuard(
                limits,
                candidateDatabasePath,
                cancellationToken);
            using var v4SessionGate = new SemaphoreSlim(1, 1);
            var v4Executor = new IndexWorkerDocumentRangeV4Executor(v4SessionGate);
            var workerPaths = new IndexWorkerPaths(paths, request.JobId);
            var v4ReceiptRoot = workerPaths.V4AttemptReceiptRoot;
            var v4Receipts = new IndexWorkerV4ReceiptStore(
                paths,
                workerPaths,
                IndexWorkerV4PinnedSettings.FromHandoff(attemptSettings),
                v4ReceiptRoot);
            v4Receipts.PrepareForRun();
            using var governor = GlobalCapacityGovernor.ForWorker(limits);
            var publicationRoot = Path.Combine(cellRoot, "publication");
            var publisher = new Aggregator.ImmutableGenerationPublisher(
                cellRoot,
                publicationRoot);
            Require(publisher.ReadActive() == null,
                "A projection cell started with unexpected publication state.");
            var workingSet = new WorkingSetHighWater();
            var active = 0;
            var maximumActive = 0;
            var identityCount = 0;
            var ordinaryCount = 0;
            var largeCount = 0;
            var barrier = new FirstWaveBarrier(definition.FirstWaveConcurrency);
            Aggregator.AggregatorRunResult candidate;
            IndexWorkerRuntimeMetricsSnapshot metricSnapshot;
            var routeStopwatch = Stopwatch.StartNew();
            await using (var aggregator = new Aggregator.SingleWriterFactAggregator(
                candidateDatabasePath,
                aggregatorLimits,
                cancellationToken: guard.CancellationToken))
            {
                metrics.AttachAggregator(aggregator);
                await Parallel.ForEachAsync(
                    records,
                    new ParallelOptions
                    {
                        MaxDegreeOfParallelism = definition.RequestedConcurrency,
                        CancellationToken = cancellationToken
                    },
                    async (record, token) =>
                    {
                        guard.Checkpoint("projection_record_start");
                        var expectedOwner = PredictOwner(record, attemptSettings);
                        var acquisition = await governor.AcquireAsync(
                            GlobalCapacityRequest.ForRouteOwner(expectedOwner),
                            token,
                            TimeSpan.FromSeconds(20)).ConfigureAwait(false);
                        if (!acquisition.IsGranted)
                        {
                            throw new ProjectServiceContractException(
                                acquisition.Reason,
                                "A projection route could not obtain bounded production capacity.");
                        }
                        using var lease = acquisition.Lease ?? throw new InvalidOperationException(
                            "A granted projection capacity request had no lease.");
                        var concurrent = Interlocked.Increment(ref active);
                        UpdateMaximum(ref maximumActive, concurrent);
                        workingSet.Sample();
                        try
                        {
                            await barrier.ArriveAsync(token).ConfigureAwait(false);
                            var route = await IndexWorkerProcess.ExecuteProductionRouteAsync(
                                    paths,
                                    request,
                                    resolver,
                                    aggregator,
                                    aggregatorLimits,
                                    stableFileReader,
                                    metaAdapter,
                                    stableCoordinator,
                                    identityOnlyReader,
                                    guard,
                                    v4Executor,
                                    v4Receipts,
                                    IndexWorkerProcess.ComputeV4EngineBinaryHash(),
                                    metrics,
                                    record,
                                    replaceExisting: false,
                                    token).ConfigureAwait(false) ??
                                throw new InvalidOperationException(
                                    "A projection production route returned no outcome.");
                            Require(route.Owner == expectedOwner,
                                "Projection route ownership changed after capacity admission.");
                            switch (route.Owner)
                            {
                                case IndexWorkerProductionRouteOwners.IdentityOnly:
                                    Interlocked.Increment(ref identityCount);
                                    break;
                                case IndexWorkerProductionRouteOwners.OrdinaryYaml:
                                    Interlocked.Increment(ref ordinaryCount);
                                    break;
                                case IndexWorkerProductionRouteOwners.LargeYamlV4:
                                    Interlocked.Increment(ref largeCount);
                                    break;
                                default:
                                    throw new InvalidOperationException(
                                        "A projection route returned an unknown owner.");
                            }
                            metrics.RecordProcessed();
                            guard.Checkpoint("projection_record_complete");
                        }
                        finally
                        {
                            workingSet.Sample();
                            Interlocked.Decrement(ref active);
                        }
                    }).ConfigureAwait(false);
                routeStopwatch.Stop();
                await aggregator.PublishAsync(
                    new Aggregator.CandidateCatalogCompleted(
                        metrics.IdentityCount,
                        TargetCatalogBatchCount: 0,
                        TargetCatalogEntryCount: 0,
                        SerializedTargetCatalogBytes: 0),
                    cancellationToken).ConfigureAwait(false);
                candidate = await aggregator.CompleteAsync().ConfigureAwait(false);
                metricSnapshot = metrics.Capture();
            }
            inclusive.Stop();
            workingSet.Sample();
            var capacity = governor.CaptureTelemetry();
            var v4Summary = v4Receipts.Snapshot();
            var (finalRangeCount, parserCount) = ReadV4PlanningEvidence(
                v4ReceiptRoot,
                definition.RouteMix.LargeYamlV4);
            Require(candidate.Database.CandidateStatus == "valid_complete" &&
                candidate.Database.AssetCount == records.Length &&
                candidate.Metrics.WriterConnectionCount == 1 &&
                metricSnapshot.ProcessedRecordCount == records.Length &&
                v4Summary.RoutingDecisionCount ==
                    definition.RouteMix.OrdinaryYaml + definition.RouteMix.LargeYamlV4 &&
                v4Summary.DetailedReceiptCount == definition.RouteMix.LargeYamlV4 &&
                v4Summary.Complete,
                "Projection cell candidate or v4 attempt accounting is incomplete.");
            var noPublication = publisher.ReadActive() == null &&
                !Directory.Exists(publicationRoot);
            var observedMix = new RebuildProjectionRouteMix(
                identityCount,
                ordinaryCount,
                largeCount);
            var configurationSha256 = Sha(
                profile.ConfigurationSha256 + "\n" +
                attemptSettings.SettingsConfigurationHash + "\n" +
                attemptSettings.EffectiveProfileConfigurationHash);
            return new RebuildProjectionCellResult(
                definition.CellId,
                definition.Workload,
                definition.CalibrationSizeBucket,
                definition.RequestedConcurrency,
                maximumActive,
                Math.Max(metricSnapshot.MaximumParserConcurrency, parserCount),
                records.Length,
                observedMix,
                records.Sum(value => value.SourceFingerprint?.Length ?? 0),
                records.Max(value => value.SourceFingerprint?.Length ?? 0),
                metricSnapshot.ProviderAttemptCount,
                metricSnapshot.Aggregator.FactCount,
                ToMicroseconds(inclusive),
                ToMicroseconds(routeStopwatch),
                capacity.RequestedCount,
                capacity.GrantedCount,
                capacity.WaitedCount,
                capacity.ReleasedCount,
                capacity.TotalWaitMicroseconds,
                capacity.PeakMetadataIo,
                capacity.PeakContentStream,
                capacity.PeakParser,
                capacity.PeakMemory,
                capacity.Balanced,
                capacity.InternallyConsistent,
                metricSnapshot.Aggregator.QueueHighWater,
                metricSnapshot.Aggregator.BackpressureWaitCount,
                metricSnapshot.Aggregator.WriterConnectionCount,
                Math.Max(guard.PeakWorkingSetBytes, workingSet.MaximumBytes),
                finalRangeCount,
                parserCount,
                generated.FourParserRegressionEntry,
                generated.FourParserRouteOwner,
                configurationSha256,
                "success",
                noPublication,
                CleanupOutcome: "pending",
                FailureCode: null);
        }

        private static IndexWorkerLimits CreateLimits(int parserConcurrency) => new(
            ParserConcurrency: parserConcurrency,
            AggregatorChannelCapacity: 8,
            MaximumOpenAttempts: Math.Max(8, parserConcurrency),
            MaximumFactCountPerBatch: 64,
            MaximumFactBytesPerBatch: 256 * 1024,
            MaximumTargetCatalogEntriesPerBatch: 16,
            MaximumTargetCatalogBytesPerBatch: 64 * 1024,
            MaximumInputBytes: 1024L * Mebibyte,
            MaximumSourceBytes: 512L * Mebibyte,
            MaximumWorkingSetBytes: 32L * 1024 * Mebibyte,
            MinimumAvailableMemoryBytes: 0,
            MaximumWorkerCpuMilliCores: 0,
            CpuSampleWindowMilliseconds: 30_000,
            MinimumLaunchDiskBytes: 0,
            MinimumAvailableDiskBytes: 0,
            MaximumCandidateDatabaseBytes: 1024L * Mebibyte,
            FullBuildTargetMilliseconds: 120_000,
            MaximumElapsedMilliseconds: 180_000,
            YamlFileTimeoutMilliseconds: 0,
            HeartbeatIntervalMilliseconds: 100,
            CancellationGraceMilliseconds: 5_000,
            ArtificialFileDelayMilliseconds: 0);

        private static IndexWorkerAttemptSettingsHandoff CreateAttemptSettings(string projectId)
        {
            var threshold = IndexWorkerAttemptSettingsHandoff.PreviewActivationThresholdBytes;
            var target = IndexWorkerAttemptSettingsHandoff.MinimumTargetRangeBytes;
            const long deadline = 120_000;
            var hash = IndexWorkerAttemptSettingsHandoff.ComputeSettingsConfigurationHash(
                projectId,
                IndexWorkerAttemptSettingsHandoff.AutomaticMode,
                threshold,
                target,
                deadline);
            return IndexWorkerPreviewProfileComposer.Compose(
                new IndexWorkerParallelSettingsDocument(
                    hash,
                    deadline,
                    new IndexWorkerParallelSettingsApplyReceipt(
                        Accepted: true,
                        ActiveEpochAfter: 0,
                        ActiveEpochBefore: 0,
                        AppliedUtc: "1970-01-01T00:00:00Z",
                        CandidateConfigurationHash: hash,
                        Changed: false,
                        Decision: "unchanged",
                        ErrorCode: string.Empty,
                        ErrorMessage: string.Empty),
                    IndexWorkerAttemptSettingsHandoff.AutomaticMode,
                    threshold,
                    ProfileEpoch: 0,
                    ProjectId: projectId,
                    SettingsSchema: IndexWorkerAttemptSettingsHandoff.ExpectedSettingsSchema,
                    Source: IndexWorkerAttemptSettingsHandoff.ProjectOverrideSource,
                    TargetRangeBytes: target));
        }

        private static string PredictOwner(
            ManifestRecord record,
            IndexWorkerAttemptSettingsHandoff settings)
        {
            if (record.ResourceClass is "code_target" or "opaque")
            {
                return IndexWorkerProductionRouteOwners.IdentityOnly;
            }
            var extension = Path.GetExtension(record.LogicalPath);
            if (record.SourceFingerprint != null &&
                record.SourceFingerprint.Length >= settings.ParallelActivationThresholdBytes &&
                (string.Equals(extension, ".unity", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(extension, ".prefab", StringComparison.OrdinalIgnoreCase)))
            {
                return IndexWorkerProductionRouteOwners.LargeYamlV4;
            }
            return IndexWorkerProductionRouteOwners.OrdinaryYaml;
        }

        private static (int FinalRangeCount, int ParserCount) ReadV4PlanningEvidence(
            string receiptRoot,
            int expectedReceiptCount)
        {
            if (expectedReceiptCount == 0)
            {
                Require(!Directory.Exists(receiptRoot),
                    "A non-v4 projection cell emitted detailed v4 receipts.");
                return (0, 0);
            }
            var paths = Directory.EnumerateFiles(receiptRoot, "*.receipt.json")
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
            Require(paths.Length == expectedReceiptCount,
                "The projection cell emitted an unexpected v4 receipt count.");
            var ranges = 0;
            var parsers = 0;
            foreach (var path in paths)
            {
                var bytes = File.ReadAllBytes(path);
                StrictJson.RejectDuplicateProperties(bytes);
                var receipt = JsonSerializer.Deserialize<IndexWorkerV4AttemptReceipt>(
                        bytes,
                        ProjectServiceJson.CanonicalOptions)
                    ?? throw new InvalidOperationException(
                        "A v4 projection receipt deserialized as null.");
                var planning = receipt.Planning ?? throw new InvalidOperationException(
                    "The v4 projection receipt omitted its planning evidence.");
                Require(planning.Success &&
                    receipt.Aggregator.State == "completed" && receipt.FailureCode == null,
                    "The v4 projection receipt did not prove successful planning and aggregation.");
                ranges = Math.Max(ranges, planning.FinalRangeCount);
                parsers = Math.Max(parsers, planning.ParserCount);
            }
            return (ranges, parsers);
        }

        private static GeneratedProjectionWorkload GenerateWorkload(
            string sourceRoot,
            RebuildProjectionRouteMix mix)
        {
#if !RESDB_PROVIDER_VALIDATION_HARNESS
            if (mix.LargeYamlV4 != 0)
            {
                throw new ProjectServiceContractException(
                    "rebuild_projection_validation_harness_required",
                    "The generated four-Parser projection fixture requires the validation Harness build.");
            }
#endif
#if RESDB_PROVIDER_VALIDATION_HARNESS
            YamlProvider.DocumentRangeV4GeneratedSourceLease? fourParserLease = null;
#endif
            var ordinal = 0;
            var targetGuid = GuidFor(999_999);
            try
            {
                for (var index = 0; index < mix.IdentityOnly; index++)
                {
                    WriteAsset(
                        sourceRoot,
                        Logical(ordinal++, "identity", ".cs"),
                        GuidFor(10_000 + index),
                        Encoding.UTF8.GetBytes("// generated projection input\n"));
                    if (index == 0 && mix.OrdinaryYaml != 0)
                    {
                        WriteOrdinary(
                            sourceRoot,
                            Logical(ordinal++, "ordinary", ".asset"),
                            GuidFor(20_000),
                            targetGuid);
                    }
                }
                var ordinaryStart = mix.IdentityOnly != 0 && mix.OrdinaryYaml != 0 ? 1 : 0;
                for (var index = ordinaryStart; index < mix.OrdinaryYaml; index++)
                {
                    WriteOrdinary(
                        sourceRoot,
                        Logical(ordinal++, "ordinary", index % 2 == 0 ? ".asset" : ".prefab"),
                        GuidFor(20_000 + index),
                        targetGuid);
                }
#if RESDB_PROVIDER_VALIDATION_HARNESS
                if (mix.LargeYamlV4 != 0)
                {
                    fourParserLease = YamlProvider.DocumentRangeV4GeneratedSourceLease.Acquire(
                        sourceRoot,
                        CreateFourParserRegressionWorkload());
                }
                return new GeneratedProjectionWorkload(fourParserLease);
#else
                return new GeneratedProjectionWorkload();
#endif
            }
            catch
            {
#if RESDB_PROVIDER_VALIDATION_HARNESS
                if (fourParserLease != null)
                {
                    _ = fourParserLease.Release();
                }
#endif
                throw;
            }
        }

#if RESDB_PROVIDER_VALIDATION_HARNESS
        private static YamlProvider.DocumentRangeV4CalibrationWorkload
            CreateFourParserRegressionWorkload()
        {
            var definition = new YamlProvider.DocumentRangeV4LaneStepMeasurementCellDefinition(
                "rebuild_projection_four_parser",
                "compact_same_source",
                SourceBytes: 256L * Mebibyte,
                DocumentTargetBytes: new[] { 64 * 1024 },
                ExternalReferencesPerDocument: 1,
                DiagnosticsPerDocument: 1,
                WorkerSkewMilliseconds: 1);
            return YamlProvider.DocumentRangeV4LaneStepMeasurementMatrix.CreateWorkload(
                definition);
        }

        private sealed class GeneratedProjectionWorkload : IDisposable
        {
            private YamlProvider.DocumentRangeV4GeneratedSourceLease? fourParserLease;

            public GeneratedProjectionWorkload(
                YamlProvider.DocumentRangeV4GeneratedSourceLease? fourParserLease)
            {
                this.fourParserLease = fourParserLease;
            }

            public string? FourParserRegressionEntry => fourParserLease == null
                ? null
                : YamlProvider.DocumentRangeV4LaneStepMeasurementMatrix.ContractIdentity;

            public string? FourParserRouteOwner => fourParserLease == null
                ? null
                : IndexWorkerProductionRouteOwners.LargeYamlV4;

            public void Dispose()
            {
                var lease = fourParserLease;
                fourParserLease = null;
                if (lease == null)
                {
                    return;
                }
                var release = lease.Release();
                Require(
                    release.SourceUnchanged && release.MetaUnchanged &&
                    release.DirectoryReleased && release.ErrorCode == null,
                    "The generated four-Parser regression source did not release cleanly.");
            }
        }
#else
        private sealed class GeneratedProjectionWorkload : IDisposable
        {
            public string? FourParserRegressionEntry => null;

            public string? FourParserRouteOwner => null;

            public void Dispose()
            {
            }
        }
#endif

        private static string Logical(int ordinal, string kind, string extension) =>
            "Assets/" + ordinal.ToString("D3", System.Globalization.CultureInfo.InvariantCulture) +
            "-" + kind + extension;

        private static void WriteOrdinary(
            string root,
            string logicalPath,
            string guid,
            string targetGuid)
        {
            WriteAsset(
                root,
                logicalPath,
                guid,
                Encoding.UTF8.GetBytes(
                    "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
                    "--- !u!114 &1\nMonoBehaviour:\n" +
                    "  m_Target: {fileID: 2100000, guid: " + targetGuid +
                    ", type: 2}\n"));
        }

        private static void WriteAsset(
            string root,
            string logicalPath,
            string guid,
            byte[] content)
        {
            var sourcePath = PhysicalPath(root, logicalPath);
            Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
            File.WriteAllBytes(sourcePath, content);
            WriteMeta(sourcePath, guid);
        }

        private static void WriteMeta(string sourcePath, string guid)
        {
            File.WriteAllText(
                sourcePath + ".meta",
                "fileFormatVersion: 2\nguid: " + guid +
                "\nNativeFormatImporter:\n  externalObjects: {}\n",
                new UTF8Encoding(false, true));
        }

        private static string PhysicalPath(string root, string logicalPath)
        {
            const string prefix = "Assets/";
            Require(logicalPath.StartsWith(prefix, StringComparison.Ordinal),
                "Generated projection path escaped its logical root.");
            var path = Path.GetFullPath(Path.Combine(
                root,
                logicalPath[prefix.Length..].Replace('/', Path.DirectorySeparatorChar)));
            Require(path.StartsWith(
                    root + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase),
                "Generated projection path escaped its physical root.");
            return path;
        }

        private static string GuidFor(int value) => Sha(
            value.ToString(System.Globalization.CultureInfo.InvariantCulture))[..32];

        private static void UpdateMaximum(ref int location, int value)
        {
            var current = Volatile.Read(ref location);
            while (value > current)
            {
                var observed = Interlocked.CompareExchange(ref location, value, current);
                if (observed == current)
                {
                    return;
                }
                current = observed;
            }
        }

        private sealed class FirstWaveBarrier
        {
            private readonly int target;
            private readonly TaskCompletionSource release = new(
                TaskCreationOptions.RunContinuationsAsynchronously);
            private int arrivals;

            public FirstWaveBarrier(int target)
            {
                this.target = target;
            }

            public async Task ArriveAsync(CancellationToken cancellationToken)
            {
                if (Interlocked.Increment(ref arrivals) >= target)
                {
                    release.TrySetResult();
                }
                await release.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken)
                    .ConfigureAwait(false);
            }
        }

        private sealed class WorkingSetHighWater
        {
            private long maximumBytes;

            public long MaximumBytes => Interlocked.Read(ref maximumBytes);

            public void Sample()
            {
                var value = Environment.WorkingSet;
                var current = Interlocked.Read(ref maximumBytes);
                while (value > current)
                {
                    var observed = Interlocked.CompareExchange(
                        ref maximumBytes,
                        value,
                        current);
                    if (observed == current)
                    {
                        return;
                    }
                    current = observed;
                }
            }
        }
    }
}
