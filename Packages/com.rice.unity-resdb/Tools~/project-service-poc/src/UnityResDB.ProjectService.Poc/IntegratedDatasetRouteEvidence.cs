using System.Security.Cryptography;
using System.Text.Json;

namespace Rice.UnityResDB.ProjectService;

internal sealed record IntegratedDatasetRouteBinding(
    string Schema,
    string DatasetId,
    string CaptureReceiptSha256,
    string DatasetManifestSha256,
    string DatasetRecordsSha256,
    string SettingsSha256,
    string RouteEvidenceSha256,
    string PairCommitSha256,
    string SettingsConfigurationSha256,
    string EffectiveProfileConfigurationSha256,
    string EffectiveV4Mode)
{
    public const string ExpectedSchema = "resdb-integrated-dataset-route-binding-v1";

    public void Validate()
    {
        if (Schema != ExpectedSchema || !Guid.TryParseExact(DatasetId, "D", out _) ||
            !IsHash(CaptureReceiptSha256) || !IsHash(DatasetManifestSha256) ||
            !IsHash(DatasetRecordsSha256) || !IsHash(SettingsSha256) ||
            !IsHash(RouteEvidenceSha256) || !IsHash(PairCommitSha256) ||
            !IsHash(SettingsConfigurationSha256) ||
            !IsHash(EffectiveProfileConfigurationSha256) ||
            EffectiveV4Mode != IndexWorkerAttemptSettingsHandoff.AutomaticMode)
        {
            throw Invalid("The integrated capture binding is invalid.");
        }
    }

    private static bool IsHash(string? value) =>
        value != null && IndexWorkerProtocol.IsLowerHex(value, 64);

    internal static ProjectServiceContractException Invalid(string message) => new(
        "integrated_dataset_route_binding_invalid", message);
}

internal static class IntegratedDatasetRouteEvidence
{
    public const string BindingFileName = "integrated-route-binding.json";
    private const int MaximumBindingBytes = 16 * 1024;
    private const int MaximumManifestBytes = 4 * 1024 * 1024;

    public static void AssertVacant(RepresentativeDatasetPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        foreach (var name in new[]
                 {
                     BindingFileName,
                     ProjectionEvidencePairCodec.CommitFileName,
                     RebuildProjectionExecutionArtifactCodec.RouteEvidenceFileName,
                     RebuildProjectionExecutionArtifactCodec.SettingsFileName
                 })
        {
            var path = paths.AssertEvidencePath(
                Path.Combine(paths.CaptureDirectory, name),
                "integrated Dataset route evidence");
            if (File.Exists(path) || Directory.Exists(path))
            {
                throw IntegratedDatasetRouteBinding.Invalid(
                    "The capture destination already contains route evidence.");
            }
        }
    }

    public static IntegratedDatasetRouteBinding Publish(
        RepresentativeDatasetPaths paths,
        IndexWorkerAttemptSettingsHandoff settings,
        RebuildProjectionRouteEvidence routeEvidence,
        string manifestSha256,
        RepresentativeCaptureResult pendingReceipt,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(routeEvidence);
        ArgumentNullException.ThrowIfNull(pendingReceipt);
        ExternalControlProtocol.RequireSha256(manifestSha256, "dataset_manifest_sha256");
        pendingReceipt.Validate();
        var bindingPath = BindingPath(paths);
        if (File.Exists(bindingPath) || Directory.Exists(bindingPath))
        {
            throw IntegratedDatasetRouteBinding.Invalid(
                "The integrated capture binding already exists.");
        }

        if (pendingReceipt.Outcome is not (
                RepresentativeCaptureContract.TechnicalPass or
                RepresentativeCaptureContract.PerformanceTargetMissed) ||
            !pendingReceipt.Dataset.Published ||
            !string.Equals(pendingReceipt.Dataset.ManifestSha256, manifestSha256,
                StringComparison.Ordinal) ||
            !string.Equals(routeEvidence.DatasetRecordsSha256,
                ReadRecordsDigest(paths), StringComparison.Ordinal))
        {
            throw IntegratedDatasetRouteBinding.Invalid(
                "The terminal capture receipt and locked Dataset do not match.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        var pairPublished = false;
        try
        {
            ProjectionEvidencePairCodec.Publish(
                paths, settings, routeEvidence, cancellationToken: cancellationToken);
            pairPublished = true;
            var pair = ProjectionEvidencePairCodec.ReadCommitted(paths, settings);
            var binding = new IntegratedDatasetRouteBinding(
                IntegratedDatasetRouteBinding.ExpectedSchema,
                pendingReceipt.Dataset.DatasetId,
                HashBytes(ExternalControlProtocol.SerializeCanonical(pendingReceipt)),
                manifestSha256,
                routeEvidence.DatasetRecordsSha256,
                pair.SettingsSha256,
                pair.RouteEvidenceSha256,
                HashFile(ProjectionEvidencePairCodec.CommitPath(paths), MaximumBindingBytes),
                settings.SettingsConfigurationHash,
                settings.EffectiveProfileConfigurationHash,
                settings.Mode);
            binding.Validate();
            cancellationToken.ThrowIfCancellationRequested();
            WriteNew(bindingPath, binding);
            cancellationToken.ThrowIfCancellationRequested();
            return binding;
        }
        catch (Exception original)
        {
            if (pairPublished)
            {
                try
                {
                    DeleteUnboundPair(paths);
                }
                catch (Exception cleanup)
                {
                    throw new ProjectServiceContractException(
                        "integrated_dataset_route_cleanup_failed",
                        "The incomplete integrated route evidence could not be removed.",
                        new AggregateException(original, cleanup));
                }
            }
            throw;
        }
    }

    public static void RemovePublished(RepresentativeDatasetPaths paths) =>
        DeleteUnboundPair(paths);

    public static (IntegratedDatasetRouteBinding Binding, ProjectionEvidencePair Pair)
        ReadCommitted(RepresentativeDatasetPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var path = BindingPath(paths);
        var bytes = ReadBounded(path, MaximumBindingBytes);
        IntegratedDatasetRouteBinding binding;
        try
        {
            StrictJson.RejectDuplicateProperties(bytes.AsSpan(0, bytes.Length - 1));
            binding = JsonSerializer.Deserialize<IntegratedDatasetRouteBinding>(
                    bytes.AsSpan(0, bytes.Length - 1),
                    ProjectServiceJson.CanonicalOptions)
                ?? throw new JsonException("The integrated binding was null.");
            binding.Validate();
            if (!bytes.AsSpan().SequenceEqual(Serialize(binding)))
            {
                throw IntegratedDatasetRouteBinding.Invalid(
                    "The integrated binding is not canonical JSON.");
            }
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException)
        {
            throw new ProjectServiceContractException(
                "integrated_dataset_route_binding_invalid",
                "The integrated binding is not strict JSON.", exception);
        }

        var pair = ProjectionEvidencePairCodec.ReadCommitted(paths);
        var receiptStore = new RepresentativeCaptureEvidenceStore(paths);
        var receipt = receiptStore.ReadResult();
        if (receipt.Outcome is not (
                RepresentativeCaptureContract.TechnicalPass or
                RepresentativeCaptureContract.PerformanceTargetMissed) ||
            !receipt.Dataset.Published ||
            binding.DatasetId != receipt.Dataset.DatasetId ||
            binding.CaptureReceiptSha256 != HashFile(
                receiptStore.ResultPath, ExternalControlProtocol.MaximumControlBytes) ||
            binding.DatasetManifestSha256 != receipt.Dataset.ManifestSha256 ||
            binding.DatasetManifestSha256 != HashFile(
                Path.Combine(paths.OutputDirectory,
                    RepresentativeDatasetPreparer.ManifestFileName),
                MaximumManifestBytes) ||
            binding.DatasetRecordsSha256 != ReadRecordsDigest(paths) ||
            binding.DatasetRecordsSha256 != pair.RouteEvidence.DatasetRecordsSha256 ||
            binding.SettingsSha256 != pair.SettingsSha256 ||
            binding.RouteEvidenceSha256 != pair.RouteEvidenceSha256 ||
            binding.PairCommitSha256 != HashFile(
                ProjectionEvidencePairCodec.CommitPath(paths), MaximumBindingBytes) ||
            binding.SettingsConfigurationSha256 !=
                pair.Settings.SettingsConfigurationHash ||
            binding.EffectiveProfileConfigurationSha256 !=
                pair.Settings.EffectiveProfileConfigurationHash ||
            binding.EffectiveV4Mode != pair.Settings.Mode)
        {
            throw IntegratedDatasetRouteBinding.Invalid(
                "The integrated binding does not match its capture and route evidence.");
        }

        var projection = RepresentativeProjectEntryComposer.ReadProjectionDatasetEvidence(
            paths,
            binding.DatasetManifestSha256,
            pair.Settings,
            pair.RouteEvidence,
            requireRepresentativeMinimum: false,
            cancellationToken: CancellationToken.None);
        if (projection.CaptureReceiptSha256 != binding.CaptureReceiptSha256 ||
            projection.RecordsSha256 != binding.DatasetRecordsSha256 ||
            projection.RouteEvidence?.EvidenceSha256 !=
                pair.RouteEvidence.ComputeSha256())
        {
            throw IntegratedDatasetRouteBinding.Invalid(
                "The integrated route decisions do not cover the locked Dataset.");
        }

        return (binding, pair);
    }

    private static string ReadRecordsDigest(RepresentativeDatasetPaths paths)
    {
        var manifestPath = Path.Combine(paths.OutputDirectory,
            RepresentativeDatasetPreparer.ManifestFileName);
        var bytes = ReadBounded(manifestPath, MaximumManifestBytes);
        RepresentativeDatasetManifest manifest;
        try
        {
            StrictJson.RejectDuplicateProperties(bytes.AsSpan(0, bytes.Length - 1));
            manifest = JsonSerializer.Deserialize<RepresentativeDatasetManifest>(
                    bytes.AsSpan(0, bytes.Length - 1),
                    ProjectServiceJson.CanonicalOptions)
                ?? throw new JsonException("The Dataset Manifest was null.");
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException)
        {
            throw new ProjectServiceContractException(
                "integrated_dataset_route_binding_invalid",
                "The Dataset Manifest is not strict JSON.", exception);
        }
        if (manifest.Integrity == null ||
            !IndexWorkerProtocol.IsLowerHex(manifest.Integrity.RecordsSha256, 64) ||
            !bytes.AsSpan().SequenceEqual(SerializeManifest(manifest)))
        {
            throw IntegratedDatasetRouteBinding.Invalid(
                "The Dataset Manifest cannot bind route evidence.");
        }
        return manifest.Integrity.RecordsSha256;
    }

    private static string BindingPath(RepresentativeDatasetPaths paths) =>
        paths.AssertEvidencePath(
            Path.Combine(paths.CaptureDirectory, BindingFileName),
            "integrated Dataset route binding");

    private static string HashFile(string path, int maximumBytes) =>
        Convert.ToHexString(SHA256.HashData(ReadBounded(path, maximumBytes)))
            .ToLowerInvariant();

    private static string HashBytes(ReadOnlySpan<byte> bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static byte[] ReadBounded(string path, int maximumBytes)
    {
        var info = new FileInfo(path);
        if (!info.Exists || (info.Attributes & FileAttributes.ReparsePoint) != 0 ||
            info.Length is < 2 || info.Length > maximumBytes)
        {
            throw IntegratedDatasetRouteBinding.Invalid(
                "An integrated capture artifact is missing, oversized, or redirected.");
        }
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length != info.Length || bytes[^1] != (byte)'\n' ||
            bytes.Length > 1 && bytes[^2] == (byte)'\r')
        {
            throw IntegratedDatasetRouteBinding.Invalid(
                "An integrated capture artifact is not canonical LF JSON.");
        }
        return bytes;
    }

    private static byte[] Serialize<T>(T value) =>
        ExternalControlProtocol.SerializeCanonical(value);

    private static byte[] SerializeManifest(RepresentativeDatasetManifest manifest)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(
            manifest, ProjectServiceJson.CanonicalOptions);
        var bytes = new byte[checked(json.Length + 1)];
        json.CopyTo(bytes, 0);
        bytes[^1] = (byte)'\n';
        return bytes;
    }

    private static void WriteNew(string path, IntegratedDatasetRouteBinding binding)
    {
        var bytes = Serialize(binding);
        if (bytes.Length > MaximumBindingBytes)
        {
            throw IntegratedDatasetRouteBinding.Invalid(
                "The integrated capture binding is oversized.");
        }
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew,
                       FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path, overwrite: false);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    private static void DeleteUnboundPair(RepresentativeDatasetPaths paths)
    {
        foreach (var name in new[]
                 {
                     BindingFileName,
                     ProjectionEvidencePairCodec.CommitFileName,
                     RebuildProjectionExecutionArtifactCodec.RouteEvidenceFileName,
                     RebuildProjectionExecutionArtifactCodec.SettingsFileName
                 })
        {
            var path = paths.AssertEvidencePath(
                Path.Combine(paths.CaptureDirectory, name),
                "unbound integrated route evidence");
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
