using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace Rice.UnityResDB.ProjectService;

internal static class RepresentativeV1RebuildAdvisoryContractTests
{
    private static readonly (string Name, Action<ProjectServicePaths, string> Run)[] Fixtures =
    {
        ("v1_routes_and_bindings_are_source_free_and_explicit", RoutesAndBindingsAreExplicit),
        ("v1_advisory_does_not_require_v4_prefix_admission", NoV4PrefixAdmissionRequired),
        ("supported_distribution_has_conservative_advisory_band", SupportedDistributionHasBand),
        ("missing_calibration_is_explicitly_unknown", MissingCalibrationIsUnknown),
        ("incompatible_calibration_is_explicitly_unknown", IncompatibleCalibrationIsUnknown),
        ("dataset_drift_and_noncanonical_reports_fail_closed", DriftAndCodecFailClosed)
    };

    public static IReadOnlyList<ContractFixtureResult> RunFocused(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ExternalControlProtocol.RequireSha256(
            sourceSnapshotSha256,
            "representative_v1_advisory.source_snapshot_sha256");
        return Fixtures.Select(value => RunOne(
            paths, sourceSnapshotSha256, value.Name, value.Run)).ToArray();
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
                name, false, ToMicroseconds(stopwatch),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void RoutesAndBindingsAreExplicit(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        var settings = RebuildProjectionInputContractTests.CreateSettings();
        using var fixture = RebuildProjectionInputContractTests.OwnedDatasetFixture.Create(
            paths, "v1-advisory-routes");
        var records = RebuildProjectionInputContractTests.ValidRecords(settings);
        fixture.Publish(records);
        var report = CreateReport(
            paths, fixture, settings,
            CreateCalibration(paths, fixture, settings, records, sourceSnapshotSha256),
            sourceSnapshotSha256, "routes");
        var routes = report.RouteBuckets.ToDictionary(
            value => value.RouteOwner,
            value => value.RecordCount,
            StringComparer.Ordinal);
        Require(routes[IndexWorkerProductionRouteOwners.IdentityOnly] == 1 &&
            routes[IndexWorkerProductionRouteOwners.OrdinaryYaml] == 1 &&
            routes[IndexWorkerProductionRouteOwners.DeferredLargeYaml] == 1 &&
            report.Coverage.TotalRecordCount == 6 &&
            report.Coverage.IndexedRecordCount == 3 &&
            report.Coverage.ExcludedRecordCount == 3 &&
            report.Binding.DatasetManifestSha256 == fixture.ManifestSha256 &&
            report.Binding.DatasetRecordsSha256 == fixture.RecordsSha256 &&
            report.Binding.CoveragePolicyIdentity ==
                SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity &&
            report.AdvisoryOnly && !report.CurrentProjectContentLockClaimed &&
            report.Estimate.Decision == "advisory_only",
            "The v1 advisory did not bind or classify the immutable Dataset exactly.");
        var output = Encoding.UTF8.GetString(RepresentativeV1AdvisoryCodec.SerializeCanonical(report));
        Require(IsSourceFree(output, paths, fixture),
            "The v1 advisory retained a resource path, identity, or machine path.");
    }

    private static void NoV4PrefixAdmissionRequired(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        var settings = RebuildProjectionInputContractTests.CreateSettings();
        using var fixture = RebuildProjectionInputContractTests.OwnedDatasetFixture.Create(
            paths, "v1-advisory-no-prefix");
        var records = RebuildProjectionInputContractTests.ValidRecords(settings);
        fixture.Publish(records);
        var report = CreateReport(
            paths, fixture, settings,
            CreateCalibration(paths, fixture, settings, records, sourceSnapshotSha256),
            sourceSnapshotSha256, "no-prefix");
        Require(report.RouteBuckets.Any(value =>
                value.RouteOwner == IndexWorkerProductionRouteOwners.DeferredLargeYaml) &&
            report.RouteBuckets.All(value =>
                value.RouteOwner != IndexWorkerProductionRouteOwners.LargeYamlV4) &&
            report.Estimate.RiskBand == RepresentativeV1RiskBand.Unknown &&
            report.Estimate.Uncertainty.Contains(
                "route_size_calibration_missing", StringComparer.Ordinal),
            "The v1 advisory required v4 ownership or concealed deferred-route uncertainty.");
    }

    private static void SupportedDistributionHasBand(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        var settings = RebuildProjectionInputContractTests.CreateSettings();
        var records = new[]
        {
            Indexed("Assets/001.cs", 1, 128, "opaque_identity_v1", "code_target"),
            Indexed("Assets/002.asset", 2, 1024, "unity_yaml_v1", "yaml_candidate")
        };
        using var fixture = RebuildProjectionInputContractTests.OwnedDatasetFixture.Create(
            paths, "v1-advisory-band");
        fixture.Publish(records);
        var report = CreateReport(
            paths, fixture, settings,
            CreateCalibration(paths, fixture, settings, records, sourceSnapshotSha256),
            sourceSnapshotSha256, "band");
        Require(report.Estimate.RiskBand == RepresentativeV1RiskBand.Low &&
            report.Estimate.ProjectedUpperBoundMicroseconds is > 0 and <= 600_000_000 &&
            report.Estimate.Uncertainty.Contains(
                "current_project_content_equality_unproven", StringComparer.Ordinal) &&
            report.Estimate.Decision == "advisory_only",
            "A fully calibrated distribution did not retain its conservative advisory semantics.");
    }

    private static void MissingCalibrationIsUnknown(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        var settings = RebuildProjectionInputContractTests.CreateSettings();
        using var fixture = RebuildProjectionInputContractTests.OwnedDatasetFixture.Create(
            paths, "v1-advisory-no-calibration");
        fixture.Publish(new[]
        {
            Indexed("Assets/001.cs", 1, 128, "opaque_identity_v1", "code_target")
        });
        var report = CreateReport(
            paths, fixture, settings, calibration: null,
            sourceSnapshotSha256, "no-calibration");
        Require(report.Estimate.RiskBand == RepresentativeV1RiskBand.Unknown &&
            report.Estimate.ProjectedUpperBoundMicroseconds == null &&
            report.Estimate.Uncertainty.Contains("calibration_missing", StringComparer.Ordinal) &&
            report.Binding.CalibrationReportSha256.Length == 0,
            "Missing calibration produced a fabricated time or risk claim.");
    }

    private static void IncompatibleCalibrationIsUnknown(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        var settings = RebuildProjectionInputContractTests.CreateSettings();
        var records = new[]
        {
            Indexed("Assets/001.cs", 1, 128, "opaque_identity_v1", "code_target"),
            Indexed("Assets/002.asset", 2, 1024, "unity_yaml_v1", "yaml_candidate")
        };
        using var fixture = RebuildProjectionInputContractTests.OwnedDatasetFixture.Create(
            paths, "v1-advisory-incompatible-calibration");
        fixture.Publish(records);
        var calibration = CreateCalibration(
            paths, fixture, settings, records, sourceSnapshotSha256);

        var differentSource = new string('d', 64);
        var sourceInput = calibration.InputProjection with
        {
            ProjectionSourceSnapshotSha256 = differentSource
        };
        var sourceMismatch = calibration with
        {
            SourceSnapshotSha256 = differentSource,
            InputProjection = sourceInput,
            InputProjectionSha256 = RebuildProjectionReportCodec.ComputeInputSha256(sourceInput)
        };
        AssertIncompatibleCalibration(
            CreateReport(paths, fixture, settings, sourceMismatch,
                sourceSnapshotSha256, "source-mismatch"),
            "calibration_source_snapshot_mismatch");

        var configurationInput = calibration.InputProjection with
        {
            SettingsConfigurationSha256 = new string('e', 64),
            EffectiveProfileConfigurationSha256 = new string('c', 64),
            RouteEvidence = calibration.InputProjection.RouteEvidence! with
            {
                SettingsConfigurationSha256 = new string('e', 64),
                EffectiveProfileConfigurationSha256 = new string('c', 64)
            }
        };
        var configurationMismatch = calibration with
        {
            InputProjection = configurationInput,
            InputProjectionSha256 = RebuildProjectionReportCodec.ComputeInputSha256(
                configurationInput)
        };
        AssertIncompatibleCalibration(
            CreateReport(paths, fixture, settings, configurationMismatch,
                sourceSnapshotSha256, "configuration-mismatch"),
            "calibration_configuration_mismatch");

        var datasetInput = calibration.InputProjection with
        {
            DatasetRecordsSha256 = new string('9', 64),
            RouteEvidence = calibration.InputProjection.RouteEvidence! with
            {
                DatasetRecordsSha256 = new string('9', 64)
            }
        };
        var datasetMismatch = calibration with
        {
            InputProjection = datasetInput,
            InputProjectionSha256 = RebuildProjectionReportCodec.ComputeInputSha256(
                datasetInput)
        };
        AssertIncompatibleCalibration(
            CreateReport(paths, fixture, settings, datasetMismatch,
                sourceSnapshotSha256, "dataset-mismatch"),
            "calibration_dataset_mismatch");

        var distributionInput = calibration.InputProjection with
        {
            Buckets = calibration.InputProjection.Buckets
                .Select(value => value.RouteClass == IndexWorkerProductionRouteOwners.IdentityOnly
                    ? value with { SizeBucket = "medium" }
                    : value)
                .OrderBy(value => RebuildProjectionInput.BucketSortKey(
                    value.RouteClass, value.SizeBucket), StringComparer.Ordinal)
                .ToArray()
        };
        var distributionMismatch = calibration with
        {
            InputProjection = distributionInput,
            InputProjectionSha256 = RebuildProjectionReportCodec.ComputeInputSha256(
                distributionInput),
            Projection = RebuildProjectionProjector.Evaluate(
                distributionInput,
                calibration.Cells,
                hardSafetyValid: true)
        };
        AssertIncompatibleCalibration(
            CreateReport(paths, fixture, settings, distributionMismatch,
                sourceSnapshotSha256, "distribution-mismatch"),
            "calibration_distribution_mismatch");
    }

    private static void DriftAndCodecFailClosed(
        ProjectServicePaths paths,
        string sourceSnapshotSha256)
    {
        var settings = RebuildProjectionInputContractTests.CreateSettings();
        using var fixture = RebuildProjectionInputContractTests.OwnedDatasetFixture.Create(
            paths, "v1-advisory-drift");
        var driftRecords = RebuildProjectionInputContractTests.ValidRecords(settings);
        fixture.Publish(driftRecords);
        var driftCalibration = CreateCalibration(
            paths, fixture, settings, driftRecords, sourceSnapshotSha256);
        fixture.MutateRecordsLockPreservingShape();
        var output = OutputPath(paths, "drift");
        var failure = ExpectContractFailure(() => RepresentativeV1RebuildAdvisory.CreateAndWrite(
            paths, fixture.DatasetDirectory, fixture.ManifestSha256, sourceSnapshotSha256,
            settings, driftCalibration, output,
            requireRepresentativeMinimum: false));
        Require(failure.Code == "representative_entry_composition_records_lock_mismatch" &&
            !File.Exists(output),
            "Dataset drift did not fail closed before advisory publication.");

        using var validFixture = RebuildProjectionInputContractTests.OwnedDatasetFixture.Create(
            paths, "v1-advisory-codec");
        var validRecords = new[]
        {
            Indexed("Assets/001.cs", 1, 128, "opaque_identity_v1", "code_target")
        };
        validFixture.Publish(validRecords);
        var report = CreateReport(
            paths, validFixture, settings,
            CreateCalibration(
                paths, validFixture, settings, validRecords, sourceSnapshotSha256),
            sourceSnapshotSha256, "codec");
        var bytes = RepresentativeV1AdvisoryCodec.SerializeCanonical(report);
        var malformed = OutputPath(paths, "codec-unknown");
        var text = Encoding.UTF8.GetString(bytes).TrimEnd('\n');
        File.WriteAllText(
            malformed,
            text[..^1] + ",\"unknown\":true}\n",
            new UTF8Encoding(false));
        ExpectContractFailure(() => RepresentativeV1AdvisoryCodec.Read(malformed));

        var snapshotMismatch = OutputPath(paths, "codec-snapshot-mismatch");
        var document = JsonNode.Parse(text)?.AsObject() ??
            throw new InvalidOperationException("The canonical advisory was not a JSON object.");
        var binding = document["binding"]?.AsObject() ??
            throw new InvalidOperationException("The canonical advisory binding was absent.");
        binding["dataset_snapshot_sha256"] = new string('f', 64);
        File.WriteAllText(
            snapshotMismatch,
            document.ToJsonString() + "\n",
            new UTF8Encoding(false));
        ExpectContractFailure(() => RepresentativeV1AdvisoryCodec.Read(snapshotMismatch));
    }

    private static RepresentativeV1AdvisoryReport CreateReport(
        ProjectServicePaths paths,
        RebuildProjectionInputContractTests.OwnedDatasetFixture fixture,
        IndexWorkerAttemptSettingsHandoff settings,
        RebuildProjectionReport? calibration,
        string sourceSnapshotSha256,
        string name) => RepresentativeV1RebuildAdvisory.CreateAndWrite(
            paths,
            fixture.DatasetDirectory,
            fixture.ManifestSha256,
            sourceSnapshotSha256,
            settings,
            calibration,
            OutputPath(paths, name),
            requireRepresentativeMinimum: false);

    private static string OutputPath(ProjectServicePaths paths, string name)
    {
        var path = Path.Combine(paths.ReportRoot, "v1-advisory-" + name + ".json");
        paths.AssertOwned(path, allowReport: true);
        return path;
    }

    private static RebuildProjectionReport CreateCalibration(
        ProjectServicePaths paths,
        RebuildProjectionInputContractTests.OwnedDatasetFixture fixture,
        IndexWorkerAttemptSettingsHandoff settings,
        IReadOnlyList<RepresentativeDatasetRecord> records,
        string sourceSnapshotSha256)
    {
        var input = RebuildProjectionDatasetAdapter.CreateAndWriteBoundedFixture(
            paths,
            fixture.DatasetDirectory,
            fixture.ManifestSha256,
            sourceSnapshotSha256,
            settings,
            RebuildProjectionInputContractTests.CreateRouteEvidence(
                fixture, records, settings),
            fixture.InputPath);
        return RebuildProjectionGateRunner.EvaluateAsync(
            sourceSnapshotSha256,
            input,
            new CalibrationExecutor()).GetAwaiter().GetResult();
    }

    private static void AssertIncompatibleCalibration(
        RepresentativeV1AdvisoryReport report,
        string expectedUncertainty)
    {
        Require(report.Estimate.RiskBand == RepresentativeV1RiskBand.Unknown &&
            report.Estimate.ProjectedUpperBoundMicroseconds == null &&
            report.Estimate.Decision == "advisory_only" &&
            report.Estimate.Uncertainty.Contains(expectedUncertainty, StringComparer.Ordinal),
            "An incompatible calibration produced a numeric risk claim.");
    }

    private static RepresentativeDatasetRecord Indexed(
        string path,
        int identity,
        long sourceBytes,
        string provider,
        string resourceClass) => new(
            path,
            "Assets",
            ManifestRecordState.Indexed,
            provider,
            resourceClass,
            identity.ToString("x32", CultureInfo.InvariantCulture),
            new RepresentativeDatasetContentLock(sourceBytes, new string('a', 64)),
            new RepresentativeDatasetContentLock(64, new string('b', 64)));

    private static bool IsSourceFree(
        string value,
        ProjectServicePaths paths,
        RebuildProjectionInputContractTests.OwnedDatasetFixture fixture) =>
        !value.Contains(paths.ProjectRoot, StringComparison.OrdinalIgnoreCase) &&
        !value.Contains(fixture.CaptureRoot, StringComparison.OrdinalIgnoreCase) &&
        !value.Contains(Environment.UserName, StringComparison.OrdinalIgnoreCase) &&
        !value.Contains(":\\", StringComparison.Ordinal) &&
        !value.Contains("Assets/", StringComparison.Ordinal) &&
        !value.Contains("logical_path", StringComparison.Ordinal) &&
        !value.Contains(new string('a', 64), StringComparison.Ordinal) &&
        !value.Contains(new string('b', 64), StringComparison.Ordinal);

    private static ProjectServiceContractException ExpectContractFailure(Action action)
    {
        try { action(); }
        catch (ProjectServiceContractException exception) { return exception; }
        throw new InvalidOperationException("Expected a fail-closed contract error.");
    }

    private static long ToMicroseconds(Stopwatch stopwatch) =>
        Math.Max(1, stopwatch.ElapsedTicks * 1_000_000 / Stopwatch.Frequency);

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class CalibrationExecutor : IRebuildProjectionCellExecutor
    {
        public ValueTask<RebuildProjectionCellResult> ExecuteAsync(
            RebuildProjectionCellDefinition definition,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var yaml = definition.RouteMix.OrdinaryYaml != 0 ||
                definition.RouteMix.LargeYamlV4 != 0;
            var v4 = definition.RouteMix.LargeYamlV4 != 0;
            var elapsed = checked(definition.RouteMix.Total * 100_000L);
            return ValueTask.FromResult(new RebuildProjectionCellResult(
                definition.CellId,
                definition.Workload,
                definition.CalibrationSizeBucket,
                definition.RequestedConcurrency,
                definition.FirstWaveConcurrency,
                v4 ? 4 : yaml ? 1 : 0,
                definition.RouteMix.Total,
                definition.RouteMix,
                definition.CalibrationSizeBucket == "large" ? 256L * 1024 * 1024 : definition.RouteMix.Total,
                definition.CalibrationSizeBucket == "large" ? 256L * 1024 * 1024 : 1,
                definition.RouteMix.OrdinaryYaml + definition.RouteMix.LargeYamlV4,
                yaml ? definition.RouteMix.Total : 0,
                elapsed,
                elapsed,
                definition.RouteMix.Total,
                definition.RouteMix.Total,
                0,
                definition.RouteMix.Total,
                0,
                1,
                yaml ? 1 : 0,
                v4 ? 4 : yaml ? 1 : 0,
                1,
                true,
                true,
                yaml ? 1 : 0,
                0,
                1,
                1,
                v4 ? 4 : 0,
                v4 ? 4 : 0,
                v4 ? RebuildProjectionGateRunner.FourParserRegressionEntryIdentity : null,
                v4 ? IndexWorkerProductionRouteOwners.LargeYamlV4 : null,
                Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
                    "v1-advisory-cell:" + definition.CellId))).ToLowerInvariant(),
                "success",
                true,
                "removed",
                null));
        }
    }
}
