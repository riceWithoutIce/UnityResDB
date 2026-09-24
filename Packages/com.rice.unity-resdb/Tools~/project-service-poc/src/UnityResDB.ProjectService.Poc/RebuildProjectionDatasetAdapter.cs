using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.ProjectService;

internal sealed record RebuildProjectionDatasetEvidence(
    string CaptureReceiptSha256,
    string ManifestSha256,
    string RecordsSha256,
    string ScopeSha256,
    string ProviderMapping,
    RebuildProjectionCoverage Coverage,
    IReadOnlyList<RebuildProjectionProviderAggregate> ProviderAggregates,
    IReadOnlyList<RebuildProjectionInputBucket> Buckets,
    RebuildProjectionRouteEvidenceBinding? RouteEvidence);

internal static class RebuildProjectionPrefixAdmission
{
    public const string NotApplicable = "not_applicable";
    public const string Admitted = "admitted";
    public const string NotAdmitted = "not_admitted";
}

internal sealed record RebuildProjectionRecordRouteEvidence(
    string RecordBindingSha256,
    string RouteOwner,
    string YamlPrefixAdmission);

internal sealed record RebuildProjectionRouteEvidence(
    string Schema,
    string DatasetRecordsSha256,
    string SettingsConfigurationSha256,
    string EffectiveProfileConfigurationSha256,
    string EffectiveV4Mode,
    IReadOnlyList<RebuildProjectionRecordRouteEvidence> Records)
{
    public const string ExpectedSchema = "resdb-rebuild-projection-route-evidence-v1";

    public void Validate(
        string expectedRecordsSha256,
        IndexWorkerAttemptSettingsHandoff settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(Records);
        settings.Validate();
        if (Schema != ExpectedSchema ||
            !IndexWorkerProtocol.IsLowerHex(DatasetRecordsSha256, 64) ||
            !IndexWorkerProtocol.IsLowerHex(SettingsConfigurationSha256, 64) ||
            !IndexWorkerProtocol.IsLowerHex(EffectiveProfileConfigurationSha256, 64) ||
            !string.Equals(DatasetRecordsSha256, expectedRecordsSha256,
                StringComparison.Ordinal) ||
            !string.Equals(SettingsConfigurationSha256,
                settings.SettingsConfigurationHash, StringComparison.Ordinal) ||
            !string.Equals(EffectiveProfileConfigurationSha256,
                settings.EffectiveProfileConfigurationHash, StringComparison.Ordinal) ||
            !string.Equals(EffectiveV4Mode, settings.Mode, StringComparison.Ordinal) ||
            Records.Count is < 1 or > 1_000_000)
        {
            throw Invalid("Projection route evidence is missing, stale, or inconsistent.");
        }

        foreach (var record in Records)
        {
            ArgumentNullException.ThrowIfNull(record);
            if (!IndexWorkerProtocol.IsLowerHex(record.RecordBindingSha256, 64) ||
                record.RouteOwner is not (
                    IndexWorkerProductionRouteOwners.IdentityOnly or
                    IndexWorkerProductionRouteOwners.OrdinaryYaml or
                    IndexWorkerProductionRouteOwners.LargeYamlV4) ||
                record.YamlPrefixAdmission is not (
                    RebuildProjectionPrefixAdmission.NotApplicable or
                    RebuildProjectionPrefixAdmission.Admitted or
                    RebuildProjectionPrefixAdmission.NotAdmitted))
            {
                throw Invalid("Projection route evidence contains an invalid record decision.");
            }
        }
    }

    public string ComputeSha256() =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
                this,
                ProjectServiceJson.CanonicalOptions)))
            .ToLowerInvariant();

    internal static string ComputeRecordBindingSha256(RepresentativeDatasetRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
                record,
                ProjectServiceJson.CanonicalOptions)))
            .ToLowerInvariant();
    }

    internal static ProjectServiceContractException Invalid(string message) => new(
        "rebuild_projection_route_evidence_invalid",
        message);
}

internal sealed record RebuildProjectionRouteEvidenceBinding(
    string Schema,
    string EvidenceSha256,
    string DatasetRecordsSha256,
    string SettingsConfigurationSha256,
    string EffectiveProfileConfigurationSha256,
    string EffectiveV4Mode,
    long IndexedRecordCount,
    long AdmittedV4RecordCount);

internal static class RebuildProjectionDatasetAdapter
{
    public const string RoutePolicyIdentity = "production-route-admission-v2";
    public const string BucketPolicyIdentity = "source-bytes-64mib-256mib-v1";
    public const string InputFileName = "projection-input.json";

    private const long Mebibyte = 1024L * 1024L;
    private const long MediumBoundaryBytes = 64L * Mebibyte;
    private const long LargeBoundaryBytes = 256L * Mebibyte;

    public static RebuildProjectionInput CreateAndWrite(
        ProjectServicePaths projectPaths,
        string datasetDirectory,
        string expectedManifestSha256,
        string sourceSnapshotSha256,
        IndexWorkerAttemptSettingsHandoff settings,
        string outputPath,
        CancellationToken cancellationToken = default)
    {
        return CreateAndWriteCore(
            projectPaths,
            datasetDirectory,
            expectedManifestSha256,
            sourceSnapshotSha256,
            settings,
            null,
            outputPath,
            requireRepresentativeMinimum: true,
            cancellationToken);
    }

    public static RebuildProjectionInput CreateAndWrite(
        ProjectServicePaths projectPaths,
        string datasetDirectory,
        string expectedManifestSha256,
        string sourceSnapshotSha256,
        IndexWorkerAttemptSettingsHandoff settings,
        RebuildProjectionRouteEvidence routeEvidence,
        string outputPath,
        CancellationToken cancellationToken = default)
    {
        return CreateAndWriteCore(
            projectPaths,
            datasetDirectory,
            expectedManifestSha256,
            sourceSnapshotSha256,
            settings,
            routeEvidence,
            outputPath,
            requireRepresentativeMinimum: true,
            cancellationToken);
    }

    internal static RebuildProjectionInput CreateAndWriteBoundedFixture(
        ProjectServicePaths projectPaths,
        string datasetDirectory,
        string expectedManifestSha256,
        string sourceSnapshotSha256,
        IndexWorkerAttemptSettingsHandoff settings,
        RebuildProjectionRouteEvidence? routeEvidence,
        string outputPath,
        CancellationToken cancellationToken = default)
    {
        return CreateAndWriteCore(
            projectPaths,
            datasetDirectory,
            expectedManifestSha256,
            sourceSnapshotSha256,
            settings,
            routeEvidence,
            outputPath,
            requireRepresentativeMinimum: false,
            cancellationToken);
    }

    private static RebuildProjectionInput CreateAndWriteCore(
        ProjectServicePaths projectPaths,
        string datasetDirectory,
        string expectedManifestSha256,
        string sourceSnapshotSha256,
        IndexWorkerAttemptSettingsHandoff settings,
        RebuildProjectionRouteEvidence? routeEvidence,
        string outputPath,
        bool requireRepresentativeMinimum,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(projectPaths);
        ArgumentException.ThrowIfNullOrWhiteSpace(datasetDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);
        ArgumentNullException.ThrowIfNull(settings);
        ExternalControlProtocol.RequireSha256(
            expectedManifestSha256,
            "rebuild_projection.expected_manifest_sha256");
        ExternalControlProtocol.RequireSha256(
            sourceSnapshotSha256,
            "rebuild_projection.source_snapshot_sha256");
        settings.Validate();
        cancellationToken.ThrowIfCancellationRequested();
        if (routeEvidence == null)
        {
            throw RebuildProjectionRouteEvidence.Invalid(
                "Sanitized projection input requires source-bound production route evidence.");
        }

        var datasetPaths = new RepresentativeDatasetPaths(
            projectPaths.ProjectRoot,
            datasetDirectory);
        var canonicalOutput = datasetPaths.AssertEvidencePath(
            outputPath,
            "rebuild projection input");
        if (!string.Equals(
                Path.GetFileName(canonicalOutput),
                InputFileName,
                StringComparison.Ordinal) ||
            File.Exists(canonicalOutput) || Directory.Exists(canonicalOutput))
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_input_output_invalid",
                "Projection input requires a new canonical owned output path.");
        }

        var evidence = RepresentativeProjectEntryComposer.ReadProjectionDatasetEvidence(
            datasetPaths,
            expectedManifestSha256,
            settings,
            routeEvidence,
            requireRepresentativeMinimum,
            cancellationToken);
        var input = new RebuildProjectionInput(
            RebuildProjectionInput.ExpectedSchema,
            "sanitized_aggregate",
            QualifiesRealProjection: true,
            evidence.CaptureReceiptSha256,
            evidence.ManifestSha256,
            evidence.RecordsSha256,
            evidence.ScopeSha256,
            sourceSnapshotSha256,
            settings.SettingsConfigurationHash,
            settings.EffectiveProfileConfigurationHash,
            evidence.ProviderMapping,
            RoutePolicyIdentity,
            BucketPolicyIdentity,
            settings.ParallelActivationThresholdBytes,
            evidence.Coverage,
            evidence.ProviderAggregates,
            evidence.Buckets,
            evidence.RouteEvidence ?? throw RebuildProjectionRouteEvidence.Invalid(
                "Sanitized projection input lost its production route evidence binding."));
        input.Validate();
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            RebuildProjectionInputCodec.WriteNew(canonicalOutput, input);
            cancellationToken.ThrowIfCancellationRequested();
            var persisted = RebuildProjectionInputCodec.Read(canonicalOutput);
            if (!RebuildProjectionInputCodec.SerializeCanonical(input).AsSpan().SequenceEqual(
                    RebuildProjectionInputCodec.SerializeCanonical(persisted)))
            {
                throw new ProjectServiceContractException(
                    "rebuild_projection_input_noncanonical",
                    "The persisted projection input did not round-trip canonically.");
            }

            return persisted;
        }
        catch
        {
            if (File.Exists(canonicalOutput))
            {
                File.Delete(canonicalOutput);
            }
            throw;
        }
    }

    internal static string ClassifySize(long sourceBytes)
    {
        if (sourceBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sourceBytes));
        }
        if (sourceBytes < MediumBoundaryBytes)
        {
            return "small";
        }
        return sourceBytes < LargeBoundaryBytes ? "medium" : "large";
    }
}

internal static class RebuildProjectionInputCodec
{
    public const int MaximumInputBytes = 128 * 1024;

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

    public static byte[] SerializeCanonical(RebuildProjectionInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        input.Validate();
        var json = JsonSerializer.SerializeToUtf8Bytes(input, Options);
        var bytes = new byte[checked(json.Length + 1)];
        if (bytes.Length > MaximumInputBytes)
        {
            throw Invalid("Projection input exceeds its bounded size.");
        }
        json.CopyTo(bytes, 0);
        bytes[^1] = (byte)'\n';
        return bytes;
    }

    public static void WriteNew(string path, RebuildProjectionInput input)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var bytes = SerializeCanonical(input);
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

    public static RebuildProjectionInput Read(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var info = new FileInfo(path);
        if (!info.Exists || info.Length is < 2 or > MaximumInputBytes)
        {
            throw Invalid("Projection input is missing, empty, or oversized.");
        }

        var bytes = File.ReadAllBytes(path);
        if (bytes.Length != info.Length || bytes[^1] != (byte)'\n' ||
            bytes.Length > 1 && bytes[^2] == (byte)'\r')
        {
            throw Invalid("Projection input is not one canonical LF-terminated document.");
        }

        try
        {
            StrictJson.RejectDuplicateProperties(bytes.AsSpan(0, bytes.Length - 1));
            var input = JsonSerializer.Deserialize<RebuildProjectionInput>(
                    bytes.AsSpan(0, bytes.Length - 1),
                    Options)
                ?? throw new JsonException("Projection input deserialized as null.");
            input.Validate();
            if (!bytes.AsSpan().SequenceEqual(SerializeCanonical(input)))
            {
                throw Invalid("Projection input is not canonical JSON.");
            }
            return input;
        }
        catch (ProjectServiceContractException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is JsonException or InvalidDataException or OverflowException)
        {
            throw Invalid("Projection input is not strict JSON.", exception);
        }
    }

    public static string ComputeSha256(RebuildProjectionInput input) =>
        Convert.ToHexString(SHA256.HashData(SerializeCanonical(input)))
            .ToLowerInvariant();

    private static ProjectServiceContractException Invalid(
        string message,
        Exception? inner = null) =>
        new("rebuild_projection_input_invalid", message, inner);
}
