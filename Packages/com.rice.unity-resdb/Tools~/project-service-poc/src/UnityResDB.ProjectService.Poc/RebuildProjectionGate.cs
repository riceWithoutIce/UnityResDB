using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.ProjectService;

internal static class RebuildProjectionDecision
{
    public const string EligibleForUserAuthorization = "eligible_for_user_authorization";
    public const string FocusedOptimizationRequired = "focused_optimization_required";
    public const string ArchitectureAdjustmentRequired = "architecture_adjustment_required";
    public const string Inconclusive = "INCONCLUSIVE";
    public const string Blocked = "BLOCKED";
}

internal sealed record RebuildProjectionRouteMix(
    int IdentityOnly,
    int OrdinaryYaml,
    int LargeYamlV4)
{
    public int Total => checked(IdentityOnly + OrdinaryYaml + LargeYamlV4);

    public void Validate(bool allowEmpty = false)
    {
        if (IdentityOnly < 0 || OrdinaryYaml < 0 || LargeYamlV4 < 0 ||
            Total > 1024 || (!allowEmpty && Total == 0))
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_route_mix_invalid",
                "A rebuild projection route mix is outside its bounded envelope.");
        }
    }
}

internal sealed record RebuildProjectionInputBucket(
    string RouteClass,
    string SizeBucket,
    long RecordCount);

internal sealed record RebuildProjectionCoverage(
    long TotalRecordCount,
    long IndexedRecordCount,
    long ExcludedRecordCount,
    long MissingMetaCount,
    long OrphanMetaCount,
    long InvalidMetaCount,
    long IndexedSourceBytes,
    long IndexedMetaBytes,
    long LargestSourceBytes)
{
    public void Validate()
    {
        if (TotalRecordCount < 1 ||
            IndexedRecordCount < 1 ||
            ExcludedRecordCount < 0 ||
            MissingMetaCount < 0 ||
            OrphanMetaCount < 0 ||
            InvalidMetaCount < 0 ||
            IndexedSourceBytes < 0 ||
            IndexedMetaBytes < 0 ||
            LargestSourceBytes < 0 ||
            LargestSourceBytes > IndexedSourceBytes ||
            TotalRecordCount != checked(IndexedRecordCount + ExcludedRecordCount) ||
            ExcludedRecordCount != checked(
                MissingMetaCount + OrphanMetaCount + InvalidMetaCount) ||
            TotalRecordCount > ExternalControlProtocol.MaximumSafeInteger)
        {
            throw RebuildProjectionInput.Invalid(
                "Projection input coverage is incomplete or inconsistent.");
        }
    }
}

internal sealed record RebuildProjectionProviderAggregate(
    string ProviderKind,
    string ResourceClass,
    long FileCount,
    long SourceBytes,
    long MetaBytes,
    long LargestSourceBytes);

internal sealed record RebuildProjectionInput(
    string Schema,
    string SourceKind,
    bool QualifiesRealProjection,
    string CaptureReceiptSha256,
    string DatasetManifestSha256,
    string DatasetRecordsSha256,
    string DatasetScopeSha256,
    string ProjectionSourceSnapshotSha256,
    string SettingsConfigurationSha256,
    string EffectiveProfileConfigurationSha256,
    string ProviderMapping,
    string RoutePolicy,
    string BucketPolicy,
    long ParallelActivationThresholdBytes,
    RebuildProjectionCoverage Coverage,
    IReadOnlyList<RebuildProjectionProviderAggregate> ProviderAggregates,
    IReadOnlyList<RebuildProjectionInputBucket> Buckets,
    RebuildProjectionRouteEvidenceBinding? RouteEvidence)
{
    public const string ExpectedSchema = "resdb-rebuild-projection-input-v2";

    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Coverage);
        ArgumentNullException.ThrowIfNull(ProviderAggregates);
        ArgumentNullException.ThrowIfNull(Buckets);
        Coverage.Validate();
        if (Schema == null || SourceKind == null || CaptureReceiptSha256 == null ||
            DatasetManifestSha256 == null || DatasetRecordsSha256 == null ||
            DatasetScopeSha256 == null || ProjectionSourceSnapshotSha256 == null ||
            SettingsConfigurationSha256 == null ||
            EffectiveProfileConfigurationSha256 == null || ProviderMapping == null ||
            RoutePolicy == null || BucketPolicy == null || Schema != ExpectedSchema ||
            SourceKind is not ("sanitized_aggregate" or "synthetic_calibration") ||
            QualifiesRealProjection != (SourceKind == "sanitized_aggregate") ||
            Buckets.Count is < 1 or > 64)
        {
            throw Invalid("Projection input identity is invalid.");
        }

        string? previousBucketKey = null;
        long bucketTotal = 0;
        long v4BucketTotal = 0;
        foreach (var bucket in Buckets)
        {
            ArgumentNullException.ThrowIfNull(bucket);
            if (bucket.RouteClass is not (
                    IndexWorkerProductionRouteOwners.IdentityOnly or
                    IndexWorkerProductionRouteOwners.OrdinaryYaml or
                    IndexWorkerProductionRouteOwners.LargeYamlV4) ||
                bucket.SizeBucket is not ("small" or "medium" or "large") ||
                bucket.RecordCount is < 1 or > ExternalControlProtocol.MaximumSafeInteger ||
                previousBucketKey != null && string.CompareOrdinal(
                    previousBucketKey,
                    BucketSortKey(bucket.RouteClass, bucket.SizeBucket)) >= 0)
            {
                throw Invalid("Projection input buckets are invalid or duplicated.");
            }

            previousBucketKey = BucketSortKey(bucket.RouteClass, bucket.SizeBucket);
            bucketTotal = checked(bucketTotal + bucket.RecordCount);
            if (bucket.RouteClass == IndexWorkerProductionRouteOwners.LargeYamlV4)
            {
                v4BucketTotal = checked(v4BucketTotal + bucket.RecordCount);
            }
        }

        if (bucketTotal != Coverage.IndexedRecordCount)
        {
            throw Invalid("Projection input buckets do not cover every indexed record exactly once.");
        }

        if (SourceKind == "synthetic_calibration")
        {
            if (CaptureReceiptSha256.Length != 0 || DatasetManifestSha256.Length != 0 ||
                DatasetRecordsSha256.Length != 0 || DatasetScopeSha256.Length != 0 ||
                ProjectionSourceSnapshotSha256.Length != 0 ||
                SettingsConfigurationSha256.Length != 0 ||
                EffectiveProfileConfigurationSha256.Length != 0 ||
                ProviderMapping != "synthetic" ||
                RoutePolicy != RebuildProjectionDatasetAdapter.RoutePolicyIdentity ||
                 BucketPolicy != RebuildProjectionDatasetAdapter.BucketPolicyIdentity ||
                 ParallelActivationThresholdBytes !=
                     IndexWorkerAttemptSettingsHandoff.PreviewActivationThresholdBytes ||
                 ProviderAggregates.Count != 0 || Coverage.ExcludedRecordCount != 0 ||
                 RouteEvidence != null)
            {
                throw Invalid("Synthetic projection input contains real Dataset evidence.");
            }

            return;
        }

        if (!IndexWorkerProtocol.IsLowerHex(CaptureReceiptSha256, 64) ||
            !IndexWorkerProtocol.IsLowerHex(DatasetManifestSha256, 64) ||
            !IndexWorkerProtocol.IsLowerHex(DatasetRecordsSha256, 64) ||
            !IndexWorkerProtocol.IsLowerHex(DatasetScopeSha256, 64) ||
            !IndexWorkerProtocol.IsLowerHex(ProjectionSourceSnapshotSha256, 64) ||
            !IndexWorkerProtocol.IsLowerHex(SettingsConfigurationSha256, 64) ||
            !IndexWorkerProtocol.IsLowerHex(EffectiveProfileConfigurationSha256, 64) ||
            ProviderMapping != RepresentativeDatasetPreparer.ProviderMapping ||
            RoutePolicy != RebuildProjectionDatasetAdapter.RoutePolicyIdentity ||
            BucketPolicy != RebuildProjectionDatasetAdapter.BucketPolicyIdentity ||
             ParallelActivationThresholdBytes is <
                 IndexWorkerAttemptSettingsHandoff.MinimumActivationThresholdBytes or >
                 IndexWorkerAttemptSettingsHandoff.MaximumActivationThresholdBytes ||
             ProviderAggregates.Count is < 1 or > 256 || RouteEvidence == null ||
             RouteEvidence.Schema != RebuildProjectionRouteEvidence.ExpectedSchema ||
             !IndexWorkerProtocol.IsLowerHex(RouteEvidence.EvidenceSha256, 64) ||
             RouteEvidence.DatasetRecordsSha256 != DatasetRecordsSha256 ||
             RouteEvidence.SettingsConfigurationSha256 != SettingsConfigurationSha256 ||
             RouteEvidence.EffectiveProfileConfigurationSha256 !=
                 EffectiveProfileConfigurationSha256 ||
             RouteEvidence.EffectiveV4Mode != IndexWorkerAttemptSettingsHandoff.AutomaticMode ||
             RouteEvidence.IndexedRecordCount != Coverage.IndexedRecordCount ||
             RouteEvidence.AdmittedV4RecordCount < 0 ||
             RouteEvidence.AdmittedV4RecordCount != v4BucketTotal)
        {
            throw Invalid("Sanitized projection input evidence binding is invalid.");
        }

        string? previousProviderKey = null;
        long providerFiles = 0;
        long providerSourceBytes = 0;
        long providerMetaBytes = 0;
        long providerLargestSourceBytes = 0;
        foreach (var provider in ProviderAggregates)
        {
            ArgumentNullException.ThrowIfNull(provider);
            var key = provider.ProviderKind + "\n" + provider.ResourceClass;
            if (!IsSymbol(provider.ProviderKind) || !IsSymbol(provider.ResourceClass) ||
                provider.FileCount < 1 || provider.SourceBytes < 0 ||
                provider.MetaBytes < 0 || provider.LargestSourceBytes < 0 ||
                provider.LargestSourceBytes > provider.SourceBytes ||
                previousProviderKey != null &&
                    string.CompareOrdinal(previousProviderKey, key) >= 0)
            {
                throw Invalid("Projection input Provider aggregates are invalid.");
            }

            previousProviderKey = key;
            providerFiles = checked(providerFiles + provider.FileCount);
            providerSourceBytes = checked(providerSourceBytes + provider.SourceBytes);
            providerMetaBytes = checked(providerMetaBytes + provider.MetaBytes);
            providerLargestSourceBytes = Math.Max(
                providerLargestSourceBytes,
                provider.LargestSourceBytes);
        }

        if (providerFiles != Coverage.IndexedRecordCount ||
            providerSourceBytes != Coverage.IndexedSourceBytes ||
            providerMetaBytes != Coverage.IndexedMetaBytes ||
            providerLargestSourceBytes != Coverage.LargestSourceBytes)
        {
            throw Invalid("Projection input Provider aggregates do not reconcile with coverage.");
        }
    }

    internal static string BucketSortKey(string routeClass, string sizeBucket) =>
        RouteRank(routeClass) + ":" + SizeRank(sizeBucket);

    internal static ProjectServiceContractException Invalid(string message) => new(
        "rebuild_projection_input_invalid",
        message);

    private static int RouteRank(string routeClass) => routeClass switch
    {
        IndexWorkerProductionRouteOwners.IdentityOnly => 0,
        IndexWorkerProductionRouteOwners.OrdinaryYaml => 1,
        IndexWorkerProductionRouteOwners.LargeYamlV4 => 2,
        _ => 9
    };

    private static int SizeRank(string sizeBucket) => sizeBucket switch
    {
        "small" => 0,
        "medium" => 1,
        "large" => 2,
        _ => 9
    };

    private static bool IsSymbol(string? value) =>
        value != null && value.Length is >= 1 and <= 128 &&
        value[0] is >= 'a' and <= 'z' &&
        value.All(character => character is >= 'a' and <= 'z' or
            >= '0' and <= '9' or '_');
}

internal sealed record RebuildProjectionCellDefinition(
    string CellId,
    string Workload,
    string CalibrationSizeBucket,
    int RequestedConcurrency,
    RebuildProjectionRouteMix RouteMix,
    int FirstWaveConcurrency,
    bool RequireFourParserV4)
{
    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(RouteMix);
        RouteMix.Validate();
        if (!IsToken(CellId) ||
            Workload is not ("identity_only" or "ordinary_yaml" or "large_yaml_v4" or "mixed") ||
            CalibrationSizeBucket is not ("small" or "medium" or "large" or "mixed") ||
            (Workload == "mixed") != (CalibrationSizeBucket == "mixed") ||
            RequestedConcurrency is < 1 or > 8 ||
            FirstWaveConcurrency < 1 || FirstWaveConcurrency > RequestedConcurrency ||
            FirstWaveConcurrency > RouteMix.Total ||
            RequireFourParserV4 != (Workload == "large_yaml_v4") ||
            Workload == "identity_only" &&
                (RouteMix.IdentityOnly != RouteMix.Total || RouteMix.Total < RequestedConcurrency) ||
            Workload == "ordinary_yaml" &&
                (RouteMix.OrdinaryYaml != RouteMix.Total || RouteMix.Total < RequestedConcurrency) ||
            Workload == "large_yaml_v4" &&
                (RouteMix.LargeYamlV4 != 1 || RouteMix.Total != 1) ||
            Workload == "mixed" &&
                (RouteMix.IdentityOnly == 0 || RouteMix.OrdinaryYaml == 0 ||
                 RouteMix.LargeYamlV4 == 0))
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_cell_definition_invalid",
                "A rebuild projection matrix cell definition is invalid.");
        }
    }

    private static bool IsToken(string value)
    {
        return !string.IsNullOrWhiteSpace(value) && value.Length <= 64 &&
            value.All(character => char.IsAsciiLetterOrDigit(character) || character == '_');
    }
}

internal sealed record RebuildProjectionCellResult(
    string CellId,
    string Workload,
    string CalibrationSizeBucket,
    int RequestedConcurrency,
    int EffectiveRouteConcurrency,
    int EffectiveParserConcurrency,
    int RecordCount,
    RebuildProjectionRouteMix RouteMix,
    long CalibrationSourceBytes,
    long CalibrationLargestSourceBytes,
    long ProviderAttemptCount,
    long FactCount,
    long InclusiveWallMicroseconds,
    long ExclusiveRouteMicroseconds,
    long CapacityRequestedCount,
    long CapacityGrantedCount,
    long CapacityWaitedCount,
    long CapacityReleasedCount,
    long CapacityWaitMicroseconds,
    int CapacityPeakMetadataIo,
    int CapacityPeakContentStream,
    int CapacityPeakParser,
    int CapacityPeakMemory,
    bool CapacityBalanced,
    bool CapacityInternallyConsistent,
    int AggregatorQueueHighWater,
    long AggregatorBackpressureWaitCount,
    int AggregatorWriterConnectionCount,
    long PeakWorkingSetBytes,
    int V4FinalRangeCount,
    int V4ParserCount,
    string? V4RegressionEntry,
    string? V4RouteOwner,
    string ConfigurationSha256,
    string RouteOutcome,
    bool NoPublication,
    string CleanupOutcome,
    string? FailureCode)
{
    public void Validate(RebuildProjectionCellDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        definition.Validate();
        ArgumentNullException.ThrowIfNull(RouteMix);
        RouteMix.Validate();
        var v4Expected = definition.RouteMix.LargeYamlV4;
        var expectedRegressionEntry = v4Expected == 0
            ? null
            : RebuildProjectionGateRunner.FourParserRegressionEntryIdentity;
        var expectedV4RouteOwner = v4Expected == 0
            ? null
            : IndexWorkerProductionRouteOwners.LargeYamlV4;
        if (CellId != definition.CellId || Workload != definition.Workload ||
            CalibrationSizeBucket != definition.CalibrationSizeBucket ||
            RequestedConcurrency != definition.RequestedConcurrency ||
            RouteMix != definition.RouteMix || RecordCount != definition.RouteMix.Total ||
            CalibrationSourceBytes < 1 || CalibrationLargestSourceBytes < 1 ||
            CalibrationLargestSourceBytes > CalibrationSourceBytes ||
            definition.CalibrationSizeBucket != "mixed" &&
                RebuildProjectionDatasetAdapter.ClassifySize(
                    CalibrationLargestSourceBytes) != definition.CalibrationSizeBucket ||
            EffectiveRouteConcurrency is < 1 ||
            EffectiveRouteConcurrency > RequestedConcurrency ||
            EffectiveParserConcurrency < 0 ||
            ProviderAttemptCount < 0 || FactCount < 0 ||
            InclusiveWallMicroseconds < 1 || ExclusiveRouteMicroseconds < 1 ||
            ExclusiveRouteMicroseconds > InclusiveWallMicroseconds ||
            CapacityRequestedCount != RecordCount ||
            CapacityGrantedCount != RecordCount || CapacityReleasedCount != RecordCount ||
            CapacityWaitedCount < 0 || CapacityWaitMicroseconds < 0 ||
            CapacityPeakMetadataIo < 1 || CapacityPeakContentStream < 0 ||
            CapacityPeakParser < 0 || CapacityPeakMemory < 1 ||
            !CapacityBalanced || !CapacityInternallyConsistent ||
            AggregatorQueueHighWater < 0 || AggregatorBackpressureWaitCount < 0 ||
            AggregatorWriterConnectionCount != 1 || PeakWorkingSetBytes < 0 ||
            (v4Expected == 0 && (V4FinalRangeCount != 0 || V4ParserCount != 0)) ||
            (v4Expected != 0 && (V4FinalRangeCount != 4 || V4ParserCount != 4)) ||
            V4RegressionEntry != expectedRegressionEntry ||
            V4RouteOwner != expectedV4RouteOwner ||
            !IndexWorkerProtocol.IsLowerHex(ConfigurationSha256, 64) ||
            RouteOutcome != "success" || !NoPublication || CleanupOutcome != "removed" ||
            FailureCode != null)
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_cell_evidence_invalid",
                "A rebuild projection cell did not prove its route, capacity, publication, or cleanup boundary.");
        }
    }
}

internal sealed record RebuildProjectionEstimate(
    long ProjectedPointMicroseconds,
    long ProjectedUpperMicroseconds,
    long UncertaintyMicroseconds,
    int UncertaintyBasisPoints,
    long FixedOverheadMicroseconds,
    string ComputedBand,
    string Decision,
    string Reason)
{
    public void Validate()
    {
        if (ProjectedPointMicroseconds < 0 ||
            ProjectedUpperMicroseconds < ProjectedPointMicroseconds ||
            UncertaintyMicroseconds != ProjectedUpperMicroseconds - ProjectedPointMicroseconds ||
            UncertaintyBasisPoints != RebuildProjectionProjector.UncertaintyBasisPoints ||
            FixedOverheadMicroseconds != RebuildProjectionProjector.FixedOverheadMicroseconds ||
            ComputedBand is not (
                RebuildProjectionDecision.EligibleForUserAuthorization or
                RebuildProjectionDecision.FocusedOptimizationRequired or
                RebuildProjectionDecision.ArchitectureAdjustmentRequired or
                RebuildProjectionDecision.Inconclusive) ||
            Decision is not (
                RebuildProjectionDecision.EligibleForUserAuthorization or
                RebuildProjectionDecision.FocusedOptimizationRequired or
                RebuildProjectionDecision.ArchitectureAdjustmentRequired or
                RebuildProjectionDecision.Inconclusive or
                RebuildProjectionDecision.Blocked) ||
            string.IsNullOrWhiteSpace(Reason) || Reason.Length > 128)
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_estimate_invalid",
                "The rebuild projection estimate is internally inconsistent.");
        }
    }
}

internal sealed record RebuildProjectionReport(
    string Schema,
    string SourceSnapshotSha256,
    string InputProjectionSha256,
    string ConfigurationSha256,
    RebuildProjectionInput InputProjection,
    IReadOnlyList<string> Assumptions,
    RebuildProjectionRouteMix CalibrationRouteMix,
    int MatrixCellCount,
    int MatrixAttemptCount,
    int SelectedMixedConcurrency,
    IReadOnlyList<RebuildProjectionCellResult> Cells,
    RebuildProjectionEstimate Projection,
    bool PublicationObserved,
    string CleanupOutcome)
{
    public const string ExpectedSchema = "resdb-rebuild-projection-report-v1";

    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(InputProjection);
        ArgumentNullException.ThrowIfNull(Assumptions);
        ArgumentNullException.ThrowIfNull(CalibrationRouteMix);
        ArgumentNullException.ThrowIfNull(Cells);
        ArgumentNullException.ThrowIfNull(Projection);
        InputProjection.Validate();
        CalibrationRouteMix.Validate();
        Projection.Validate();
        var definitions = RebuildProjectionGateRunner.CreatePureDefinitions().ToList();
        definitions.Add(new RebuildProjectionCellDefinition(
            "mixed_selected",
            "mixed",
            "mixed",
            SelectedMixedConcurrency,
            new RebuildProjectionRouteMix(2, 2, 1),
            Math.Min(2, SelectedMixedConcurrency),
            RequireFourParserV4: false));
        foreach (var definition in definitions)
        {
            Cells.Single(value => value.CellId == definition.CellId).Validate(definition);
        }
        var observedMix = new RebuildProjectionRouteMix(
            Cells.Sum(value => value.RouteMix.IdentityOnly),
            Cells.Sum(value => value.RouteMix.OrdinaryYaml),
            Cells.Sum(value => value.RouteMix.LargeYamlV4));
        var expectedProjection = RebuildProjectionProjector.Evaluate(
            InputProjection,
            Cells,
            hardSafetyValid: true);
        if (Schema != ExpectedSchema ||
            !IndexWorkerProtocol.IsLowerHex(SourceSnapshotSha256, 64) ||
            !IndexWorkerProtocol.IsLowerHex(InputProjectionSha256, 64) ||
            !IndexWorkerProtocol.IsLowerHex(ConfigurationSha256, 64) ||
            !string.Equals(
                InputProjectionSha256,
                RebuildProjectionReportCodec.ComputeInputSha256(InputProjection),
                StringComparison.Ordinal) ||
            InputProjection.QualifiesRealProjection && !string.Equals(
                SourceSnapshotSha256,
                InputProjection.ProjectionSourceSnapshotSha256,
                StringComparison.Ordinal) ||
            !Assumptions.SequenceEqual(RebuildProjectionGateRunner.RequiredAssumptions) ||
            MatrixCellCount != 9 || Cells.Count != MatrixCellCount ||
            MatrixAttemptCount != Cells.Sum(value => value.RecordCount) ||
            SelectedMixedConcurrency is not (1 or 2 or 4) ||
            Cells.Single(value => value.Workload == "mixed").RequestedConcurrency !=
                SelectedMixedConcurrency ||
            Cells.Select(value => value.CellId).Distinct(StringComparer.Ordinal).Count() !=
                MatrixCellCount ||
            CalibrationRouteMix != observedMix ||
            ConfigurationSha256 !=
                RebuildProjectionGateRunner.ComputeConfigurationSha256(Cells) ||
            Projection != expectedProjection ||
            PublicationObserved || CleanupOutcome != "removed")
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_report_invalid",
                "The rebuild projection report identity or matrix accounting is invalid.");
        }
    }
}

internal interface IRebuildProjectionCellExecutor
{
    ValueTask<RebuildProjectionCellResult> ExecuteAsync(
        RebuildProjectionCellDefinition definition,
        CancellationToken cancellationToken);
}

internal static class RebuildProjectionGateRunner
{
    internal const string FourParserRegressionEntryIdentity =
        "unity-yaml-document-range-v4-four-to-five-lane-measurement/v1";
    internal static readonly string[] RequiredAssumptions =
    {
        "cells_are_serial_and_source_free",
        "synthetic_input_generation_is_outside_route_timing",
        "synthetic_calibration_cannot_qualify_a_real_rebuild",
        "ordinary_and_large_yaml_lanes_are_exclusive",
        "projection_requires_exact_route_and_size_bucket_calibration",
        "dataset_input_is_canonical_source_free_aggregate",
        "uncertainty_basis_points_2500",
        "fixed_overhead_microseconds_1000000"
    };

    public static async Task<RebuildProjectionReport> RunAsync(
        ProjectServicePaths paths,
        string sourceSnapshotSha256,
        IRebuildProjectionCellExecutor executor,
        CancellationToken cancellationToken = default)
    {
        return await RunAsync(
                paths,
                sourceSnapshotSha256,
                CreateSyntheticCalibrationInput(),
                executor,
                cancellationToken)
            .ConfigureAwait(false);
    }

    public static async Task<RebuildProjectionReport> RunAsync(
        ProjectServicePaths paths,
        string sourceSnapshotSha256,
        RebuildProjectionInput input,
        IRebuildProjectionCellExecutor executor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var report = await EvaluateAsync(
                sourceSnapshotSha256,
                input,
                executor,
                cancellationToken)
            .ConfigureAwait(false);
        paths.AssertOwned(paths.ReportRoot, allowReport: true);
        Directory.CreateDirectory(paths.ReportRoot);
        var reportPath = Path.Combine(paths.ReportRoot, "rebuild-projection-gate.json");
        paths.AssertOwned(reportPath, allowReport: true);
        RebuildProjectionReportCodec.WriteNew(reportPath, report);
        var persisted = RebuildProjectionReportCodec.Read(reportPath);
        if (!RebuildProjectionReportCodec.SerializeCanonical(report).AsSpan().SequenceEqual(
                RebuildProjectionReportCodec.SerializeCanonical(persisted)))
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_report_noncanonical",
                "The persisted rebuild projection report did not round-trip canonically.");
        }

        return persisted;
    }

    internal static async Task<RebuildProjectionReport> EvaluateAsync(
        string sourceSnapshotSha256,
        RebuildProjectionInput input,
        IRebuildProjectionCellExecutor executor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(executor);
        ExternalControlProtocol.RequireSha256(
            sourceSnapshotSha256,
            "rebuild_projection.source_snapshot_sha256");
        input.Validate();
        if (input.QualifiesRealProjection && !string.Equals(
                input.ProjectionSourceSnapshotSha256,
                sourceSnapshotSha256,
                StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_input_source_mismatch",
                "The sanitized projection input is bound to another source snapshot.");
        }
        var cells = new List<RebuildProjectionCellResult>(9);
        foreach (var definition in CreatePureDefinitions())
        {
            cancellationToken.ThrowIfCancellationRequested();
            definition.Validate();
            var result = await executor.ExecuteAsync(definition, cancellationToken)
                .ConfigureAwait(false);
            result.Validate(definition);
            cells.Add(result);
        }

        var selectedConcurrency = SelectMixedConcurrency(input, cells);
        var mixed = new RebuildProjectionCellDefinition(
            "mixed_selected",
            "mixed",
            "mixed",
            selectedConcurrency,
            new RebuildProjectionRouteMix(2, 2, 1),
            Math.Min(2, selectedConcurrency),
            RequireFourParserV4: false);
        mixed.Validate();
        var mixedResult = await executor.ExecuteAsync(mixed, cancellationToken)
            .ConfigureAwait(false);
        mixedResult.Validate(mixed);
        cells.Add(mixedResult);
        cancellationToken.ThrowIfCancellationRequested();

        var projection = RebuildProjectionProjector.Evaluate(
            input,
            cells,
            hardSafetyValid: true);
        var configurationSha256 = ComputeConfigurationSha256(cells);
        var calibrationMix = new RebuildProjectionRouteMix(
            cells.Sum(value => value.RouteMix.IdentityOnly),
            cells.Sum(value => value.RouteMix.OrdinaryYaml),
            cells.Sum(value => value.RouteMix.LargeYamlV4));
        var report = new RebuildProjectionReport(
            RebuildProjectionReport.ExpectedSchema,
            sourceSnapshotSha256,
            RebuildProjectionReportCodec.ComputeInputSha256(input),
            configurationSha256,
            input,
            RequiredAssumptions,
            calibrationMix,
            cells.Count,
            cells.Sum(value => value.RecordCount),
            selectedConcurrency,
            cells,
            projection,
            PublicationObserved: false,
            CleanupOutcome: "removed");
        report.Validate();
        return report;
    }

    internal static IReadOnlyList<RebuildProjectionCellDefinition> CreatePureDefinitions()
    {
        var definitions = new List<RebuildProjectionCellDefinition>(8);
        foreach (var concurrency in new[] { 1, 2, 4, 8 })
        {
            definitions.Add(new RebuildProjectionCellDefinition(
                "identity_only_c" + concurrency,
                "identity_only",
                "small",
                concurrency,
                new RebuildProjectionRouteMix(Math.Max(4, concurrency), 0, 0),
                Math.Min(2, concurrency),
                RequireFourParserV4: false));
        }
        foreach (var concurrency in new[] { 1, 2, 4 })
        {
            definitions.Add(new RebuildProjectionCellDefinition(
                "ordinary_yaml_c" + concurrency,
                "ordinary_yaml",
                "small",
                concurrency,
                new RebuildProjectionRouteMix(0, 4, 0),
                FirstWaveConcurrency: 1,
                RequireFourParserV4: false));
        }
        definitions.Add(new RebuildProjectionCellDefinition(
            "large_yaml_v4_c4",
            "large_yaml_v4",
            "large",
            RequestedConcurrency: 4,
            RouteMix: new RebuildProjectionRouteMix(0, 0, 1),
            FirstWaveConcurrency: 1,
            RequireFourParserV4: true));
        return definitions;
    }

    internal static int SelectMixedConcurrency(
        RebuildProjectionInput input,
        IReadOnlyList<RebuildProjectionCellResult> cells)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(cells);
        input.Validate();
        var identityCount = input.Buckets
            .Where(value => value.RouteClass == IndexWorkerProductionRouteOwners.IdentityOnly)
            .Sum(value => value.RecordCount);
        var ordinaryCount = input.Buckets
            .Where(value => value.RouteClass == IndexWorkerProductionRouteOwners.OrdinaryYaml)
            .Sum(value => value.RecordCount);
        return new[] { 1, 2, 4 }
            .Select(concurrency =>
            {
                var identity = RequireCell(cells, "identity_only", concurrency);
                var ordinary = RequireCell(cells, "ordinary_yaml", concurrency);
                var score = checked(
                    identityCount * CeilingDivide(
                        identity.InclusiveWallMicroseconds,
                        identity.RecordCount) +
                    ordinaryCount * CeilingDivide(
                        ordinary.InclusiveWallMicroseconds,
                        ordinary.RecordCount));
                return (Concurrency: concurrency, Score: score);
            })
            .OrderBy(value => value.Score)
            .ThenBy(value => value.Concurrency)
            .First().Concurrency;
    }

    internal static RebuildProjectionInput CreateSyntheticCalibrationInput() => new(
        RebuildProjectionInput.ExpectedSchema,
        "synthetic_calibration",
        QualifiesRealProjection: false,
        CaptureReceiptSha256: string.Empty,
        DatasetManifestSha256: string.Empty,
        DatasetRecordsSha256: string.Empty,
        DatasetScopeSha256: string.Empty,
        ProjectionSourceSnapshotSha256: string.Empty,
        SettingsConfigurationSha256: string.Empty,
        EffectiveProfileConfigurationSha256: string.Empty,
        ProviderMapping: "synthetic",
        RebuildProjectionDatasetAdapter.RoutePolicyIdentity,
        RebuildProjectionDatasetAdapter.BucketPolicyIdentity,
        IndexWorkerAttemptSettingsHandoff.PreviewActivationThresholdBytes,
        new RebuildProjectionCoverage(
            TotalRecordCount: 1000,
            IndexedRecordCount: 1000,
            ExcludedRecordCount: 0,
            MissingMetaCount: 0,
            OrphanMetaCount: 0,
            InvalidMetaCount: 0,
            IndexedSourceBytes: 0,
            IndexedMetaBytes: 0,
            LargestSourceBytes: 0),
        Array.Empty<RebuildProjectionProviderAggregate>(),
            new[]
        {
            new RebuildProjectionInputBucket(
                IndexWorkerProductionRouteOwners.IdentityOnly,
                "small",
                800),
            new RebuildProjectionInputBucket(
                IndexWorkerProductionRouteOwners.OrdinaryYaml,
                "small",
                180),
                new RebuildProjectionInputBucket(
                    IndexWorkerProductionRouteOwners.LargeYamlV4,
                    "large",
                    20)
        },
        RouteEvidence: null);

    internal static string ComputeConfigurationSha256(
        IReadOnlyList<RebuildProjectionCellResult> cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        return HashText(string.Join(
            "\n",
            cells.Select(value => value.CellId + ":" + value.ConfigurationSha256)));
    }

    private static RebuildProjectionCellResult RequireCell(
        IReadOnlyList<RebuildProjectionCellResult> cells,
        string workload,
        int concurrency)
    {
        return cells.Single(value => value.Workload == workload &&
            value.RequestedConcurrency == concurrency);
    }

    private static long CeilingDivide(long value, long divisor) =>
        checked((value + divisor - 1) / divisor);

    private static string HashText(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))
            .ToLowerInvariant();
}

internal static class RebuildProjectionProjector
{
    public const int UncertaintyBasisPoints = 2500;
    public const long FixedOverheadMicroseconds = 1_000_000;
    private const long ProductTargetMicroseconds = 600_000_000;
    private const long ArchitectureBoundaryMicroseconds = 750_000_000;

    public static RebuildProjectionEstimate Evaluate(
        RebuildProjectionInput? input,
        IReadOnlyList<RebuildProjectionCellResult> cells,
        bool hardSafetyValid)
    {
        ArgumentNullException.ThrowIfNull(cells);
        if (!hardSafetyValid || cells.Any(value =>
                value.RouteOutcome != "success" || !value.CapacityBalanced ||
                !value.CapacityInternallyConsistent || !value.NoPublication ||
                value.CleanupOutcome != "removed" || value.FailureCode != null))
        {
            return Create(0, 0, RebuildProjectionDecision.Inconclusive,
                RebuildProjectionDecision.Blocked, "hard_safety_evidence_invalid");
        }
        if (input == null)
        {
            return Create(0, 0, RebuildProjectionDecision.Inconclusive,
                RebuildProjectionDecision.Inconclusive, "projection_input_missing");
        }

        input.Validate();
        var routeCosts = cells
            .Where(value => value.Workload != "mixed")
            .GroupBy(
                value => RouteForWorkload(value.Workload) + "\0" +
                    value.CalibrationSizeBucket,
                StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Max(value => CeilingDivide(
                    value.InclusiveWallMicroseconds,
                    value.RecordCount)),
                StringComparer.Ordinal);
        long point = FixedOverheadMicroseconds;
        foreach (var bucket in input.Buckets)
        {
            var key = bucket.RouteClass + "\0" + bucket.SizeBucket;
            if (!routeCosts.TryGetValue(key, out var unitCost))
            {
                return Create(0, 0, RebuildProjectionDecision.Inconclusive,
                    RebuildProjectionDecision.Inconclusive, "matrix_bucket_missing");
            }
            point = SaturatingAdd(point, SaturatingMultiply(unitCost, bucket.RecordCount));
        }

        var upper = SaturatingMultiply(point, 10_000 + UncertaintyBasisPoints);
        upper = upper == long.MaxValue ? upper : CeilingDivide(upper, 10_000);
        var band = ClassifyBand(point, upper);
        var decision = input.QualifiesRealProjection
            ? band
            : RebuildProjectionDecision.Inconclusive;
        var reason = input.QualifiesRealProjection
            ? band == RebuildProjectionDecision.Inconclusive
                ? "projection_interval_crosses_band"
                : "sanitized_projection_evaluated"
            : "sanitized_projection_unavailable";
        return Create(point, upper, band, decision, reason);
    }

    internal static string ClassifyBand(long lowerMicroseconds, long upperMicroseconds)
    {
        if (lowerMicroseconds < 0 || upperMicroseconds < lowerMicroseconds)
        {
            throw new ArgumentOutOfRangeException(nameof(lowerMicroseconds));
        }
        if (upperMicroseconds <= ProductTargetMicroseconds)
        {
            return RebuildProjectionDecision.EligibleForUserAuthorization;
        }
        if (lowerMicroseconds > ProductTargetMicroseconds &&
            upperMicroseconds <= ArchitectureBoundaryMicroseconds)
        {
            return RebuildProjectionDecision.FocusedOptimizationRequired;
        }
        if (lowerMicroseconds > ArchitectureBoundaryMicroseconds)
        {
            return RebuildProjectionDecision.ArchitectureAdjustmentRequired;
        }
        return RebuildProjectionDecision.Inconclusive;
    }

    private static RebuildProjectionEstimate Create(
        long point,
        long upper,
        string computedBand,
        string decision,
        string reason)
    {
        var estimate = new RebuildProjectionEstimate(
            point,
            upper,
            checked(upper - point),
            UncertaintyBasisPoints,
            FixedOverheadMicroseconds,
            computedBand,
            decision,
            reason);
        estimate.Validate();
        return estimate;
    }

    private static string RouteForWorkload(string workload) => workload switch
    {
        "identity_only" => IndexWorkerProductionRouteOwners.IdentityOnly,
        "ordinary_yaml" => IndexWorkerProductionRouteOwners.OrdinaryYaml,
        "large_yaml_v4" => IndexWorkerProductionRouteOwners.LargeYamlV4,
        _ => throw new ProjectServiceContractException(
            "rebuild_projection_workload_invalid",
            "A projection workload has no production route owner.")
    };

    private static long CeilingDivide(long value, long divisor) =>
        checked((value + divisor - 1) / divisor);

    private static long SaturatingMultiply(long left, long right)
    {
        if (left == 0 || right == 0)
        {
            return 0;
        }
        return left > long.MaxValue / right ? long.MaxValue : left * right;
    }

    private static long SaturatingAdd(long left, long right) =>
        left > long.MaxValue - right ? long.MaxValue : left + right;
}

internal static class RebuildProjectionReportCodec
{
    public const int MaximumReportBytes = 128 * 1024;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        MaxDepth = 32
    };

    public static byte[] SerializeCanonical<T>(T value, bool includeLf = true)
    {
        ArgumentNullException.ThrowIfNull(value);
        var json = JsonSerializer.SerializeToUtf8Bytes(value, Options);
        var length = checked(json.Length + (includeLf ? 1 : 0));
        if (length is < 2 or > MaximumReportBytes)
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_report_size_invalid",
                "The rebuild projection report exceeds its bounded size.");
        }
        if (!includeLf)
        {
            return json;
        }

        var bytes = new byte[length];
        json.CopyTo(bytes, 0);
        bytes[^1] = (byte)'\n';
        return bytes;
    }

    public static string ComputeInputSha256(RebuildProjectionInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        input.Validate();
        return Convert.ToHexString(SHA256.HashData(
                RebuildProjectionInputCodec.SerializeCanonical(input)))
            .ToLowerInvariant();
    }

    public static void WriteNew(string path, RebuildProjectionReport report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(report);
        report.Validate();
        var bytes = SerializeCanonical(report);
        var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                16 * 1024,
                FileOptions.WriteThrough))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporaryPath, path);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    public static RebuildProjectionReport Read(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var info = new FileInfo(path);
        if (!info.Exists || info.Length is < 2 or > MaximumReportBytes)
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_report_size_invalid",
                "The rebuild projection report is missing or oversized.");
        }
        var bytes = File.ReadAllBytes(path);
        if (bytes[^1] != (byte)'\n')
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_report_noncanonical",
                "The rebuild projection report must end with one LF.");
        }
        try
        {
            StrictJson.RejectDuplicateProperties(bytes.AsSpan(0, bytes.Length - 1));
            var report = JsonSerializer.Deserialize<RebuildProjectionReport>(
                    bytes.AsSpan(0, bytes.Length - 1),
                    Options)
                ?? throw new JsonException("Projection report deserialized as null.");
            report.Validate();
            if (!bytes.AsSpan().SequenceEqual(SerializeCanonical(report)))
            {
                throw new ProjectServiceContractException(
                    "rebuild_projection_report_noncanonical",
                    "The rebuild projection report is not canonical JSON.");
            }
            return report;
        }
        catch (JsonException exception)
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_report_json_invalid",
                "The rebuild projection report is not strict JSON.",
                exception);
        }
    }
}
