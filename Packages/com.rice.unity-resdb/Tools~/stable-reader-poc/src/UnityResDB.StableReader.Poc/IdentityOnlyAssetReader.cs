using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Rice.UnityResDB.StableReader;

internal static class StrongIdentityEvidence
{
    public static string ComputeDigest(FileSignature signature)
    {
        ArgumentNullException.ThrowIfNull(signature);
        if (signature.Strength != FileIdentityStrength.Strong ||
            signature.VolumeSerialNumber == null ||
            signature.FileId == null ||
            signature.FileId.Length != 32 ||
            signature.FileId.Any(value => !char.IsAsciiHexDigitLower(value)) ||
            signature.Length < 0)
        {
            throw new StableReaderException(
                "strong_identity_invalid",
                "Strong Source Evidence requires a complete canonical file identity.");
        }

        var preimage = string.Join(
            '\n',
            "resdb-strong-identity-v1",
            "volume_serial=" + signature.VolumeSerialNumber.Value.ToString(CultureInfo.InvariantCulture),
            "file_id=" + signature.FileId,
            "creation_time_utc_ticks=" + signature.CreationTimeUtcTicks.ToString(CultureInfo.InvariantCulture),
            "last_write_time_utc_ticks=" + signature.LastWriteTimeUtcTicks.ToString(CultureInfo.InvariantCulture),
            "change_time_utc_ticks=" + signature.ChangeTimeUtcTicks.ToString(CultureInfo.InvariantCulture),
            "source_length=" + signature.Length.ToString(CultureInfo.InvariantCulture),
            "delete_pending=" + (signature.DeletePending ? "1" : "0"),
            string.Empty);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(preimage)))
            .ToLowerInvariant();
    }
}

internal sealed record IdentityOnlyReadScenario(
    string Name,
    string SourcePath,
    string ExpectedResourceClass,
    bool ForceWeakSourceIdentity = false,
    IReadProgressProbe? MetaProbe = null,
    Action? BeforeFinalValidation = null,
    bool ObserveWorkingSet = true,
    MetaIdentity? AcceptedMetaIdentity = null,
    string? AcceptedMetaSha256 = null,
    string? AcceptedMetaStrongIdentitySha256 = null);

internal sealed record IdentityOnlyReadOutcome(
    bool Success,
    string Outcome,
    string? Message,
    AssetIdentityNode? Node,
    FileSignature? SourceSignature,
    FileSeal? MetaSeal,
    ReadTelemetrySnapshot Telemetry);

internal sealed class IdentityOnlyAssetReader
{
    private const int MaximumMetaBytes = 4 * 1024 * 1024;

    private readonly StableFileReader reader;
    private readonly MetaYamlAdapter metaAdapter;

    public IdentityOnlyAssetReader(StableFileReader reader, MetaYamlAdapter metaAdapter)
    {
        this.reader = reader ?? throw new ArgumentNullException(nameof(reader));
        this.metaAdapter = metaAdapter ?? throw new ArgumentNullException(nameof(metaAdapter));
    }

    public async Task<IdentityOnlyReadOutcome> ProcessAsync(
        IdentityOnlyReadScenario scenario,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        var telemetry = new ReadTelemetryAccumulator();
        var extensionClass = StableResourceClassPolicy.Classify(scenario.SourcePath);
        if (!IsAllowedRoute(scenario.ExpectedResourceClass, extensionClass))
        {
            return Failed(
                "manifest_resource_class_drift",
                "The Manifest resource class does not match the extension-owned route.",
                telemetry);
        }

        if (scenario.ForceWeakSourceIdentity)
        {
            return Failed(
                "strong_identity_unavailable",
                "The identity-only route requires a complete strong source identity.",
                telemetry);
        }

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var sourceLease = reader.OpenStrongIdentityLease(
                scenario.SourcePath,
                cancellationToken);
            StableReadResult? metaRead = null;
            FileSeal metaSeal;
            MetaIdentity identity;
            if (scenario.AcceptedMetaIdentity != null)
            {
                using var projectedMetaLease = reader.OpenStrongIdentityLease(
                    scenario.SourcePath + ".meta",
                    cancellationToken);
                var projectedSignature = projectedMetaLease.Validate(cancellationToken);
                if (scenario.AcceptedMetaSha256 == null ||
                    projectedSignature.Length < 0 ||
                    scenario.AcceptedMetaStrongIdentitySha256 != StrongIdentityEvidence.ComputeDigest(projectedSignature))
                {
                    return Failed("meta_projection_invalid", "The accepted Manifest meta projection is incomplete.", telemetry);
                }
                metaSeal = new FileSeal(
                    scenario.SourcePath + ".meta",
                    projectedSignature,
                    scenario.AcceptedMetaSha256,
                    projectedSignature.Length);
                identity = scenario.AcceptedMetaIdentity;
            }
            else
            {
                metaRead = await reader.ReadStrongAsync(
                    scenario.SourcePath + ".meta",
                    new StableReadRequest(
                        CaptureContent: true,
                        ForceWeakIdentity: false,
                        QuietWindowMilliseconds: 0,
                        MaximumCapturedBytes: MaximumMetaBytes,
                        Probe: scenario.MetaProbe,
                        ObserveWorkingSet: scenario.ObserveWorkingSet),
                    cancellationToken).ConfigureAwait(false);
                telemetry.AddRead("meta", 0, metaRead, isMeta: true, isSource: false);
                if (!metaRead.Success || metaRead.Seal == null || metaRead.Content == null)
                {
                    return Failed(
                        metaRead.Outcome == "missing" ? "missing_meta" : metaRead.Outcome,
                        metaRead.Message,
                        telemetry);
                }

                var metaParse = metaAdapter.Parse(metaRead.Content);
                if (!metaParse.Success || metaParse.Identity == null)
                {
                    return Failed("invalid_meta", metaParse.Message, telemetry);
                }
                metaSeal = metaRead.Seal;
                identity = metaParse.Identity;
            }

            scenario.BeforeFinalValidation?.Invoke();
            cancellationToken.ThrowIfCancellationRequested();
            var finalSource = sourceLease.Validate(cancellationToken);
            using var finalMetaLease = reader.OpenStrongIdentityLease(
                scenario.SourcePath + ".meta",
                cancellationToken);
            var finalMeta = finalMetaLease.Validate(cancellationToken);
            if (!sourceLease.Signature.EquivalentTo(finalSource) ||
                !metaSeal.Signature.EquivalentTo(finalMeta))
            {
                return Failed(
                    "changed_during_identity_capture",
                    "The source or meta identity changed before final validation.",
                    telemetry);
            }

            var edges = identity.ExternalObjects.Select(value => new MetaExternalObjectEdge(
                identity.Guid,
                value.TargetGuid,
                "meta_external_object",
                value.TargetFileId,
                value.SerializedType,
                value.FirstType,
                value.FirstAssembly,
                value.FirstName,
                value.SourceLine,
                value.SourceColumn)).ToArray();
            var digest = StrongIdentityEvidence.ComputeDigest(sourceLease.Signature);
            var coverage = scenario.ExpectedResourceClass == "code_target"
                ? "identity_only"
                : edges.Length == 0 ? "opaque" : "meta_only";
            var node = new AssetIdentityNode(
                identity.Guid,
                scenario.SourcePath,
                scenario.ExpectedResourceClass,
                coverage,
                metaSeal.Sha256,
                digest,
                "strong_identity_v1",
                digest,
                sourceLease.Signature.Length,
                edges);
            return new IdentityOnlyReadOutcome(
                true,
                "success",
                null,
                node,
                sourceLease.Signature,
                metaSeal,
                telemetry.Snapshot());
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (WeakIdentityUnavailableException exception)
        {
            return Failed("strong_identity_unavailable", exception.Message, telemetry);
        }
        catch (StableReaderException exception)
        {
            return Failed(exception.Code, exception.Message, telemetry);
        }
        catch (FileNotFoundException exception)
        {
            return Failed("missing_source", exception.Message, telemetry);
        }
        catch (DirectoryNotFoundException exception)
        {
            return Failed("missing_source", exception.Message, telemetry);
        }
        catch (UnauthorizedAccessException exception)
        {
            return Failed("access_denied", exception.Message, telemetry);
        }
        catch (IOException exception)
        {
            return Failed("io_error", exception.Message, telemetry);
        }
    }

    private static bool IsAllowedRoute(string expected, string extensionClass)
    {
        return expected switch
        {
            "code_target" => extensionClass == "code_target",
            "opaque" or "yaml_candidate" => extensionClass != "code_target",
            _ => false
        };
    }

    private static IdentityOnlyReadOutcome Failed(
        string outcome,
        string? message,
        ReadTelemetryAccumulator telemetry)
    {
        return new IdentityOnlyReadOutcome(
            false,
            outcome,
            message,
            null,
            null,
            null,
            telemetry.Snapshot());
    }
}
