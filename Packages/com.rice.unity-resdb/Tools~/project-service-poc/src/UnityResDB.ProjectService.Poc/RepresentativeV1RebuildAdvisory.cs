using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.ProjectService;

internal static class RepresentativeV1RiskBand
{
    public const string Low = "low";
    public const string Elevated = "elevated";
    public const string High = "high";
    public const string Unknown = "unknown";
}

internal sealed record RepresentativeV1RouteBucket(
    string RouteOwner,
    string SizeBucket,
    long RecordCount,
    long SourceBytes,
    long MetaBytes);

internal sealed record RepresentativeV1AdvisoryBinding(
    string CaptureReceiptSha256,
    string DatasetManifestSha256,
    string DatasetRecordsSha256,
    string DatasetScopeSha256,
    string DatasetSnapshotSha256,
    string ToolSourceSnapshotSha256,
    string SettingsConfigurationSha256,
    string EffectiveProfileConfigurationSha256,
    string CoveragePolicyIdentity,
    string ProviderMapping,
    string CalibrationReportSha256,
    string CalibrationConfigurationSha256);

internal sealed record RepresentativeV1AdvisoryEstimate(
    long ProjectedLowerBoundMicroseconds,
    long? ProjectedUpperBoundMicroseconds,
    string RiskBand,
    string Decision,
    IReadOnlyList<string> Uncertainty)
{
    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Uncertainty);
        if (ProjectedLowerBoundMicroseconds < 0 ||
            ProjectedUpperBoundMicroseconds is long upper &&
                upper < ProjectedLowerBoundMicroseconds ||
            RiskBand is not (
                RepresentativeV1RiskBand.Low or
                RepresentativeV1RiskBand.Elevated or
                RepresentativeV1RiskBand.High or
                RepresentativeV1RiskBand.Unknown) ||
            Decision != "advisory_only" ||
            Uncertainty.Count is < 1 or > 16 ||
            !Uncertainty.SequenceEqual(
                Uncertainty.OrderBy(value => value, StringComparer.Ordinal),
                StringComparer.Ordinal) ||
            Uncertainty.Distinct(StringComparer.Ordinal).Count() != Uncertainty.Count ||
            Uncertainty.Any(value => !IsToken(value)) ||
            (RiskBand == RepresentativeV1RiskBand.Unknown) !=
                (ProjectedUpperBoundMicroseconds == null))
        {
            throw Invalid("The v1 advisory estimate is internally inconsistent.");
        }
    }

    private static bool IsToken(string value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= 128 &&
        value.All(character => char.IsAsciiLetterOrDigit(character) || character == '_');

    private static ProjectServiceContractException Invalid(string message) => new(
        "representative_v1_advisory_invalid",
        message);
}

internal sealed record RepresentativeV1AdvisoryReport(
    string Schema,
    string SourceKind,
    bool AdvisoryOnly,
    bool CurrentProjectContentLockClaimed,
    RepresentativeV1AdvisoryBinding Binding,
    RebuildProjectionCoverage Coverage,
    IReadOnlyList<RebuildProjectionProviderAggregate> ProviderAggregates,
    IReadOnlyList<RepresentativeV1RouteBucket> RouteBuckets,
    IReadOnlyList<string> Assumptions,
    RepresentativeV1AdvisoryEstimate Estimate,
    bool PublicationObserved,
    string CleanupOutcome)
{
    public const string ExpectedSchema = "resdb-representative-v1-rebuild-advisory-v1";

    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Binding);
        ArgumentNullException.ThrowIfNull(Coverage);
        ArgumentNullException.ThrowIfNull(ProviderAggregates);
        ArgumentNullException.ThrowIfNull(RouteBuckets);
        ArgumentNullException.ThrowIfNull(Assumptions);
        ArgumentNullException.ThrowIfNull(Estimate);
        Coverage.Validate();
        Estimate.Validate();
        if (Schema != ExpectedSchema || SourceKind != "immutable_dataset_advisory" ||
            !AdvisoryOnly || CurrentProjectContentLockClaimed || PublicationObserved ||
            CleanupOutcome != "removed" ||
            !Assumptions.SequenceEqual(RepresentativeV1RebuildAdvisory.RequiredAssumptions) ||
            !IsSha(Binding.CaptureReceiptSha256) ||
            !IsSha(Binding.DatasetManifestSha256) ||
            !IsSha(Binding.DatasetRecordsSha256) ||
            !IsSha(Binding.DatasetScopeSha256) ||
            !IsSha(Binding.DatasetSnapshotSha256) ||
            !string.Equals(
                Binding.DatasetSnapshotSha256,
                RepresentativeV1RebuildAdvisory.ComputeDatasetSnapshotSha256(
                    Binding.CaptureReceiptSha256,
                    Binding.DatasetManifestSha256,
                    Binding.DatasetRecordsSha256,
                    Binding.DatasetScopeSha256),
                StringComparison.Ordinal) ||
            !IsSha(Binding.ToolSourceSnapshotSha256) ||
            !IsSha(Binding.SettingsConfigurationSha256) ||
            !IsSha(Binding.EffectiveProfileConfigurationSha256) ||
            Binding.CoveragePolicyIdentity != SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity ||
            Binding.ProviderMapping != RepresentativeDatasetPreparer.ProviderMapping ||
            (Binding.CalibrationReportSha256.Length == 0) !=
                (Binding.CalibrationConfigurationSha256.Length == 0) ||
            Binding.CalibrationReportSha256.Length != 0 &&
                (!IsSha(Binding.CalibrationReportSha256) ||
                 !IsSha(Binding.CalibrationConfigurationSha256)) ||
            RouteBuckets.Count is < 1 or > 16)
        {
            throw Invalid("The v1 advisory identity or fixed semantics are invalid.");
        }

        string? previous = null;
        long routeCount = 0;
        foreach (var bucket in RouteBuckets)
        {
            ArgumentNullException.ThrowIfNull(bucket);
            var key = RouteRank(bucket.RouteOwner) + ":" + SizeRank(bucket.SizeBucket);
            if (bucket.RouteOwner is not (
                    IndexWorkerProductionRouteOwners.IdentityOnly or
                    IndexWorkerProductionRouteOwners.OrdinaryYaml or
                    IndexWorkerProductionRouteOwners.DeferredLargeYaml) ||
                bucket.SizeBucket is not ("small" or "medium" or "large") ||
                bucket.RecordCount < 1 || bucket.SourceBytes < 0 || bucket.MetaBytes < 0 ||
                previous != null && string.CompareOrdinal(previous, key) >= 0)
            {
                throw Invalid("The v1 advisory route buckets are invalid or duplicated.");
            }
            previous = key;
            routeCount = checked(routeCount + bucket.RecordCount);
        }
        if (routeCount != Coverage.IndexedRecordCount)
        {
            throw Invalid("The v1 advisory routes do not cover every indexed record.");
        }
    }

    private static bool IsSha(string value) => IndexWorkerProtocol.IsLowerHex(value, 64);

    private static int RouteRank(string route) => route switch
    {
        IndexWorkerProductionRouteOwners.IdentityOnly => 0,
        IndexWorkerProductionRouteOwners.OrdinaryYaml => 1,
        IndexWorkerProductionRouteOwners.DeferredLargeYaml => 2,
        _ => 9
    };

    private static int SizeRank(string size) => size switch
    {
        "small" => 0,
        "medium" => 1,
        "large" => 2,
        _ => 9
    };

    private static ProjectServiceContractException Invalid(string message) => new(
        "representative_v1_advisory_invalid",
        message);
}

internal static class RepresentativeV1RebuildAdvisory
{
    public const string ReportFileName = "representative-v1-rebuild-advisory.json";
    private const long ProductTargetMicroseconds = 600_000_000;
    private const long CancelBoundaryMicroseconds = 750_000_000;
    private const int AdvisoryContingencyBasisPoints = 5_000;
    private const long FixedOverheadMicroseconds = 1_000_000;

    internal static readonly string[] RequiredAssumptions =
    {
        "advisory_does_not_claim_current_content_equality",
        "calibration_is_source_free_and_may_be_stale",
        "deferred_large_yaml_publishes_identity_and_explicit_incompleteness",
        "full_rebuild_coverage_v1_is_authoritative",
        "worker_admission_and_publication_remain_authoritative"
    };

    public static RepresentativeV1AdvisoryReport CreateAndWrite(
        ProjectServicePaths projectPaths,
        string datasetDirectory,
        string expectedManifestSha256,
        string toolSourceSnapshotSha256,
        IndexWorkerAttemptSettingsHandoff settings,
        RebuildProjectionReport? calibration,
        string outputPath,
        bool requireRepresentativeMinimum = true,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(projectPaths);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        ExternalControlProtocol.RequireSha256(
            toolSourceSnapshotSha256,
            "representative_v1_advisory.tool_source_snapshot_sha256");
        settings.Validate();
        calibration?.Validate();
        var canonicalOutput = Path.GetFullPath(outputPath);
        projectPaths.AssertOwned(canonicalOutput, allowReport: true);
        if (File.Exists(canonicalOutput))
        {
            throw Invalid("The v1 advisory requires a new owned report path.");
        }

        var accumulator = new RouteAccumulator(settings);
        var datasetPaths = new RepresentativeDatasetPaths(
            projectPaths.ProjectRoot,
            datasetDirectory);
        var observation = RepresentativeProjectEntryComposer
            .ReadProjectionDatasetEvidenceWithRecordObserver(
                datasetPaths,
                expectedManifestSha256,
                settings,
                accumulator.Add,
                requireRepresentativeMinimum,
                cancellationToken);
        var evidence = observation.ProjectionEvidence;
        var buckets = accumulator.Freeze();
        var calibrationSha = calibration == null
            ? string.Empty
            : LowerHex(SHA256.HashData(
                RebuildProjectionReportCodec.SerializeCanonical(calibration)));
        var snapshotSha = ComputeDatasetSnapshotSha256(
            evidence.CaptureReceiptSha256,
            evidence.ManifestSha256,
            evidence.RecordsSha256,
            evidence.ScopeSha256);
        var binding = new RepresentativeV1AdvisoryBinding(
            evidence.CaptureReceiptSha256,
            evidence.ManifestSha256,
            evidence.RecordsSha256,
            evidence.ScopeSha256,
            snapshotSha,
            toolSourceSnapshotSha256,
            settings.SettingsConfigurationHash,
            settings.EffectiveProfileConfigurationHash,
            SourceEpochWorkerFastHandoff.ScopedCoveragePolicyIdentity,
            evidence.ProviderMapping,
            calibrationSha,
            calibration?.ConfigurationSha256 ?? string.Empty);
        var estimate = Evaluate(
            buckets,
            calibration,
            evidence,
            toolSourceSnapshotSha256,
            settings);
        var report = new RepresentativeV1AdvisoryReport(
            RepresentativeV1AdvisoryReport.ExpectedSchema,
            "immutable_dataset_advisory",
            AdvisoryOnly: true,
            CurrentProjectContentLockClaimed: false,
            binding,
            evidence.Coverage,
            evidence.ProviderAggregates,
            buckets,
            RequiredAssumptions,
            estimate,
            PublicationObserved: false,
            CleanupOutcome: "removed");
        report.Validate();
        cancellationToken.ThrowIfCancellationRequested();
        Directory.CreateDirectory(Path.GetDirectoryName(canonicalOutput)!);
        try
        {
            RepresentativeV1AdvisoryCodec.WriteNew(canonicalOutput, report);
            return RepresentativeV1AdvisoryCodec.Read(canonicalOutput);
        }
        catch
        {
            if (File.Exists(canonicalOutput)) File.Delete(canonicalOutput);
            throw;
        }
    }

    private static RepresentativeV1AdvisoryEstimate Evaluate(
        IReadOnlyList<RepresentativeV1RouteBucket> buckets,
        RebuildProjectionReport? calibration,
        RebuildProjectionDatasetEvidence evidence,
        string toolSourceSnapshotSha256,
        IndexWorkerAttemptSettingsHandoff settings)
    {
        var uncertainty = new SortedSet<string>(StringComparer.Ordinal)
        {
            "current_project_content_equality_unproven",
            "dataset_distribution_may_be_stale"
        };
        if (calibration == null)
        {
            uncertainty.Add("calibration_missing");
            return new RepresentativeV1AdvisoryEstimate(
                0, null, RepresentativeV1RiskBand.Unknown, "advisory_only", uncertainty.ToArray());
        }

        AddCalibrationCompatibilityUncertainty(
            uncertainty,
            buckets,
            calibration,
            evidence,
            toolSourceSnapshotSha256,
            settings);
        if (uncertainty.Any(value => value.StartsWith(
                "calibration_", StringComparison.Ordinal)))
        {
            return new RepresentativeV1AdvisoryEstimate(
                0, null, RepresentativeV1RiskBand.Unknown, "advisory_only", uncertainty.ToArray());
        }

        var unitCosts = calibration.Cells
            .Where(value => value.Workload is "identity_only" or "ordinary_yaml")
            .GroupBy(value => value.Workload + "\0" + value.CalibrationSizeBucket,
                StringComparer.Ordinal)
            .ToDictionary(
                value => value.Key,
                value => value.Max(cell => CeilingDivide(
                    cell.InclusiveWallMicroseconds, cell.RecordCount)),
                StringComparer.Ordinal);
        long point = FixedOverheadMicroseconds;
        var complete = true;
        foreach (var bucket in buckets)
        {
            var workload = bucket.RouteOwner switch
            {
                IndexWorkerProductionRouteOwners.IdentityOnly => "identity_only",
                IndexWorkerProductionRouteOwners.OrdinaryYaml => "ordinary_yaml",
                IndexWorkerProductionRouteOwners.DeferredLargeYaml => "identity_only",
                _ => throw Invalid("The v1 advisory route has no calibration workload.")
            };
            var key = workload + "\0" + bucket.SizeBucket;
            if (!unitCosts.TryGetValue(key, out var unitCost))
            {
                complete = false;
                uncertainty.Add("route_size_calibration_missing");
                continue;
            }
            point = SaturatingAdd(point, SaturatingMultiply(unitCost, bucket.RecordCount));
            if (bucket.RouteOwner == IndexWorkerProductionRouteOwners.DeferredLargeYaml)
            {
                uncertainty.Add("deferred_large_yaml_uses_identity_cost_proxy");
            }
        }
        if (!complete)
        {
            return new RepresentativeV1AdvisoryEstimate(
                point, null, RepresentativeV1RiskBand.Unknown, "advisory_only", uncertainty.ToArray());
        }

        var upper = CeilingDivide(
            SaturatingMultiply(point, 10_000 + AdvisoryContingencyBasisPoints),
            10_000);
        var band = upper <= ProductTargetMicroseconds
            ? RepresentativeV1RiskBand.Low
            : upper <= CancelBoundaryMicroseconds
                ? RepresentativeV1RiskBand.Elevated
                : RepresentativeV1RiskBand.High;
        return new RepresentativeV1AdvisoryEstimate(
            point, upper, band, "advisory_only", uncertainty.ToArray());
    }

    private static void AddCalibrationCompatibilityUncertainty(
        ISet<string> uncertainty,
        IReadOnlyList<RepresentativeV1RouteBucket> buckets,
        RebuildProjectionReport calibration,
        RebuildProjectionDatasetEvidence evidence,
        string toolSourceSnapshotSha256,
        IndexWorkerAttemptSettingsHandoff settings)
    {
        var input = calibration.InputProjection;
        if (!string.Equals(
                calibration.SourceSnapshotSha256,
                toolSourceSnapshotSha256,
                StringComparison.Ordinal))
        {
            uncertainty.Add("calibration_source_snapshot_mismatch");
        }
        if (!input.QualifiesRealProjection ||
            !string.Equals(
                input.SettingsConfigurationSha256,
                settings.SettingsConfigurationHash,
                StringComparison.Ordinal) ||
            !string.Equals(
                input.EffectiveProfileConfigurationSha256,
                settings.EffectiveProfileConfigurationHash,
                StringComparison.Ordinal) ||
            input.ParallelActivationThresholdBytes !=
                settings.ParallelActivationThresholdBytes)
        {
            uncertainty.Add("calibration_configuration_mismatch");
        }
        if (!string.Equals(
                input.CaptureReceiptSha256,
                evidence.CaptureReceiptSha256,
                StringComparison.Ordinal) ||
            !string.Equals(
                input.DatasetManifestSha256,
                evidence.ManifestSha256,
                StringComparison.Ordinal) ||
            !string.Equals(
                input.DatasetRecordsSha256,
                evidence.RecordsSha256,
                StringComparison.Ordinal) ||
            !string.Equals(
                input.DatasetScopeSha256,
                evidence.ScopeSha256,
                StringComparison.Ordinal))
        {
            uncertainty.Add("calibration_dataset_mismatch");
        }
        if (!HasMatchingDistribution(buckets, input.Buckets))
        {
            uncertainty.Add("calibration_distribution_mismatch");
        }
    }

    private static bool HasMatchingDistribution(
        IReadOnlyList<RepresentativeV1RouteBucket> advisoryBuckets,
        IReadOnlyList<RebuildProjectionInputBucket> calibrationBuckets)
    {
        var expected = advisoryBuckets.ToDictionary(
            value => value.RouteOwner + "\0" + value.SizeBucket,
            value => value.RecordCount,
            StringComparer.Ordinal);
        var observed = calibrationBuckets
            .GroupBy(
                value => MapCalibrationRoute(value.RouteClass) + "\0" + value.SizeBucket,
                StringComparer.Ordinal)
            .ToDictionary(
                value => value.Key,
                value => value.Sum(bucket => bucket.RecordCount),
                StringComparer.Ordinal);
        return expected.Count == observed.Count && expected.All(value =>
            observed.TryGetValue(value.Key, out var count) && count == value.Value);
    }

    private static string MapCalibrationRoute(string route) => route switch
    {
        IndexWorkerProductionRouteOwners.IdentityOnly =>
            IndexWorkerProductionRouteOwners.IdentityOnly,
        IndexWorkerProductionRouteOwners.OrdinaryYaml =>
            IndexWorkerProductionRouteOwners.OrdinaryYaml,
        IndexWorkerProductionRouteOwners.LargeYamlV4 =>
            IndexWorkerProductionRouteOwners.DeferredLargeYaml,
        _ => throw Invalid("The calibration contains an unsupported route.")
    };

    internal static string ComputeDatasetSnapshotSha256(
        string captureReceiptSha256,
        string manifestSha256,
        string recordsSha256,
        string scopeSha256) => HashBinding(
            captureReceiptSha256,
            manifestSha256,
            recordsSha256,
            scopeSha256);

    private static string HashBinding(params string[] values) =>
        LowerHex(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", values))));

    private static string LowerHex(byte[] value) => Convert.ToHexString(value).ToLowerInvariant();

    private static long CeilingDivide(long value, long divisor) =>
        value == long.MaxValue ? value : checked((value + divisor - 1) / divisor);

    private static long SaturatingMultiply(long left, long right) =>
        left == 0 || right == 0 ? 0 : left > long.MaxValue / right ? long.MaxValue : left * right;

    private static long SaturatingAdd(long left, long right) =>
        left > long.MaxValue - right ? long.MaxValue : left + right;

    private static ProjectServiceContractException Invalid(string message) => new(
        "representative_v1_advisory_invalid",
        message);

    private sealed class RouteAccumulator
    {
        private readonly IndexWorkerAttemptSettingsHandoff settings;
        private readonly Dictionary<string, MutableBucket> buckets = new(StringComparer.Ordinal);

        public RouteAccumulator(IndexWorkerAttemptSettingsHandoff settings) => this.settings = settings;

        public void Add(RepresentativeDatasetRecord record)
        {
            if (record.State != ManifestRecordState.Indexed) return;
            var source = record.Source ?? throw Invalid("An indexed advisory record has no source lock.");
            var meta = record.Meta ?? throw Invalid("An indexed advisory record has no meta lock.");
            var route = record.ProviderKind switch
            {
                "opaque_identity_v1" => IndexWorkerProductionRouteOwners.IdentityOnly,
                "unity_yaml_v1" when IsDeferred(record, source.Bytes) =>
                    IndexWorkerProductionRouteOwners.DeferredLargeYaml,
                "unity_yaml_v1" => IndexWorkerProductionRouteOwners.OrdinaryYaml,
                _ => throw Invalid("The advisory Dataset contains an unsupported Provider.")
            };
            var size = RebuildProjectionDatasetAdapter.ClassifySize(source.Bytes);
            var key = route + "\0" + size;
            if (!buckets.TryGetValue(key, out var bucket))
            {
                bucket = new MutableBucket(route, size);
                buckets.Add(key, bucket);
            }
            bucket.Add(source.Bytes, meta.Bytes);
        }

        public IReadOnlyList<RepresentativeV1RouteBucket> Freeze() => buckets.Values
            .Select(value => value.Freeze())
            .OrderBy(value => value.RouteOwner switch
            {
                IndexWorkerProductionRouteOwners.IdentityOnly => 0,
                IndexWorkerProductionRouteOwners.OrdinaryYaml => 1,
                _ => 2
            })
            .ThenBy(value => value.SizeBucket switch { "small" => 0, "medium" => 1, _ => 2 })
            .ToArray();

        private bool IsDeferred(RepresentativeDatasetRecord record, long sourceBytes)
        {
            var extension = Path.GetExtension(record.LogicalPath);
            return record.ResourceClass == "yaml_candidate" &&
                sourceBytes >= settings.ParallelActivationThresholdBytes &&
                (string.Equals(extension, ".unity", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(extension, ".prefab", StringComparison.OrdinalIgnoreCase));
        }
    }

    private sealed class MutableBucket
    {
        private long count;
        private long sourceBytes;
        private long metaBytes;
        private readonly string route;
        private readonly string size;

        public MutableBucket(string route, string size)
        {
            this.route = route;
            this.size = size;
        }

        public void Add(long source, long meta)
        {
            count = checked(count + 1);
            sourceBytes = checked(sourceBytes + source);
            metaBytes = checked(metaBytes + meta);
        }

        public RepresentativeV1RouteBucket Freeze() =>
            new(route, size, count, sourceBytes, metaBytes);
    }
}

internal static class RepresentativeV1AdvisoryCodec
{
    public const int MaximumBytes = 128 * 1024;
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

    public static byte[] SerializeCanonical(RepresentativeV1AdvisoryReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        report.Validate();
        var json = JsonSerializer.SerializeToUtf8Bytes(report, Options);
        if (json.Length + 1 > MaximumBytes) throw Invalid("The v1 advisory report is too large.");
        var bytes = new byte[json.Length + 1];
        json.CopyTo(bytes, 0);
        bytes[^1] = (byte)'\n';
        return bytes;
    }

    public static void WriteNew(string path, RepresentativeV1AdvisoryReport report)
    {
        var bytes = SerializeCanonical(report);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(
                temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                16 * 1024, FileOptions.WriteThrough))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    public static RepresentativeV1AdvisoryReport Read(string path)
    {
        var info = new FileInfo(path);
        if (!info.Exists || info.Length is < 2 or > MaximumBytes) throw Invalid("The v1 advisory report size is invalid.");
        var bytes = File.ReadAllBytes(path);
        if (bytes[^1] != (byte)'\n') throw Invalid("The v1 advisory report is not canonical.");
        StrictJson.RejectDuplicateProperties(bytes.AsSpan(0, bytes.Length - 1));
        try
        {
            var report = JsonSerializer.Deserialize<RepresentativeV1AdvisoryReport>(
                bytes.AsSpan(0, bytes.Length - 1), Options) ?? throw new JsonException("Report was null.");
            report.Validate();
            if (!bytes.AsSpan().SequenceEqual(SerializeCanonical(report))) throw Invalid("The v1 advisory report is not canonical.");
            return report;
        }
        catch (JsonException exception)
        {
            throw new ProjectServiceContractException(
                "representative_v1_advisory_invalid",
                "The v1 advisory report is malformed.",
                exception);
        }
    }

    private static ProjectServiceContractException Invalid(string message) => new(
        "representative_v1_advisory_invalid",
        message);
}
