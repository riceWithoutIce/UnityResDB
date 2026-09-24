using System.Buffers;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using YamlProvider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal sealed record RepresentativeEntryComposeOptions(
    string ProjectRoot,
    string DatasetDirectory,
    string RequestPath,
    string EntryPath)
{
    public static RepresentativeEntryComposeOptions Parse(string[] args)
    {
        string? projectRoot = null;
        string? datasetDirectory = null;
        string? requestPath = null;
        string? entryPath = null;
        for (var index = 0; index < args.Length; index++)
        {
            var option = args[index];
            var value = ReadValue(args, ref index, option);
            switch (option)
            {
                case "--project-root" when projectRoot == null:
                    projectRoot = value;
                    break;
                case "--dataset" when datasetDirectory == null:
                    datasetDirectory = value;
                    break;
                case "--request" when requestPath == null:
                    requestPath = value;
                    break;
                case "--entry" when entryPath == null:
                    entryPath = value;
                    break;
                default:
                    throw new ArgumentException(
                        $"Unknown or duplicate representative-compose-entry argument: {option}");
            }
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(datasetDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryPath);
        return new RepresentativeEntryComposeOptions(
            Path.GetFullPath(projectRoot),
            Path.GetFullPath(datasetDirectory),
            Path.GetFullPath(requestPath),
            Path.GetFullPath(entryPath));
    }

    private static string ReadValue(string[] args, ref int index, string option)
    {
        if (++index >= args.Length || string.IsNullOrWhiteSpace(args[index]))
        {
            throw new ArgumentException($"Missing value for {option}.");
        }

        return args[index];
    }
}

internal sealed record RepresentativeEntryCompositionRequest(
    string ContractId,
    int SchemaVersion,
    string EntryId,
    string CapturedUtc,
    int FreshnessWindowSeconds,
    string ExpectedProjectConfigurationSha256,
    string ExpectedManifestSha256,
    RepresentativeEntryCompositionIdentity Identity,
    long EstimatedCandidateDatabaseBytes,
    RepresentativeEntryCompositionExecutionProfile ExecutionProfile,
    RepresentativeEntryCompositionResources Resources,
    RepresentativeEntrySafety Safety,
    RepresentativeEntryAuthorization Authorization);

internal sealed record RepresentativeEntryCompositionIdentity(
    string LockedProjectIdentitySha256,
    string ObservedProjectIdentitySha256,
    string LockedCheckoutIdentitySha256,
    string ObservedCheckoutIdentitySha256,
    string LockedProductCommit,
    string ObservedProductCommit,
    string PackageVersion,
    string RuntimeVersion,
    string LockedRuntimeManifestSha256,
    string ObservedRuntimeManifestSha256,
    string LockedSettingsConfigurationSha256,
    long LockedSettingsProfileEpoch,
    string LockedEffectiveProfileSha256);

internal sealed record RepresentativeEntryCompositionExecutionProfile(
    string ProfileId,
    int ProfileVersion,
    string LockedConfigurationSha256,
    int OrdinaryParserConcurrency,
    int MaximumOpenAttempts,
    long MaximumInputBytes,
    long MaximumSourceBytes,
    long MaximumWorkingSetBytes,
    long MinimumAvailableMemoryBytes,
    long MaximumCandidateDatabaseBytes,
    long MaximumSessionSpillBytes,
    long MinimumLaunchDiskBytes,
    long MinimumRuntimeDiskBytes,
    int MaximumWorkerCpuMillicores,
    int CpuSampleWindowMilliseconds,
    int FullBuildTargetMilliseconds,
    int MaximumElapsedMilliseconds,
    int OrdinaryYamlFileTimeoutMilliseconds,
    int DocumentRangeDeadlineMilliseconds,
    int CancellationGraceMilliseconds);

internal sealed record RepresentativeEntryCompositionResources(
    long ObservedAvailableMemoryBytes,
    long ObservedAvailableDiskBytes);

internal sealed record RepresentativeEntryDatasetProjection(
    RepresentativeEntryDataset Dataset,
    RepresentativeEntryRouting Routing);

internal sealed class RepresentativeEntryCompositionPaths
{
    private readonly RepresentativeProjectEntryPaths entryPaths;

    public RepresentativeEntryCompositionPaths(RepresentativeEntryComposeOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        entryPaths = new RepresentativeProjectEntryPaths(options.ProjectRoot);
        ProjectRoot = entryPaths.ProjectRoot;
        DatasetDirectory = entryPaths.AssertTemporaryPath(options.DatasetDirectory)
            .TrimEnd('\\', '/');
        RequestPath = entryPaths.AssertJsonPath(options.RequestPath);
        EntryPath = entryPaths.AssertJsonPath(options.EntryPath);

        if (!string.Equals(
                Path.GetFileName(DatasetDirectory),
                "dataset",
                StringComparison.Ordinal) ||
            !string.Equals(
                Path.GetFileName(EntryPath),
                "entry.json",
                StringComparison.Ordinal))
        {
            throw InvalidPath(
                "Composition requires a canonical dataset directory and entry.json output.");
        }

        CaptureDirectory = Path.GetDirectoryName(DatasetDirectory) ??
            throw InvalidPath("The dataset has no capture parent.");
        var requestParent = Path.GetDirectoryName(RequestPath)?.TrimEnd('\\', '/');
        var entryParent = Path.GetDirectoryName(EntryPath)?.TrimEnd('\\', '/');
        if (!string.Equals(requestParent, CaptureDirectory, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(entryParent, CaptureDirectory, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(
                Path.GetDirectoryName(CaptureDirectory)?.TrimEnd('\\', '/'),
                entryPaths.ReportRoot.TrimEnd('\\', '/'),
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(RequestPath, EntryPath, StringComparison.OrdinalIgnoreCase))
        {
            throw InvalidPath(
                "The dataset, request, and entry must share one direct capture parent.");
        }

        ManifestPath = entryPaths.AssertTemporaryPath(Path.Combine(
            DatasetDirectory,
            RepresentativeDatasetPreparer.ManifestFileName));
        RecordsPath = entryPaths.AssertTemporaryPath(Path.Combine(
            DatasetDirectory,
            RepresentativeDatasetPreparer.RecordsFileName));
    }

    public string ProjectRoot { get; }

    public string CaptureDirectory { get; }

    public string DatasetDirectory { get; }

    public string RequestPath { get; }

    public string EntryPath { get; }

    public string ManifestPath { get; }

    public string RecordsPath { get; }

    public void ValidateInputsAndOutput()
    {
        if (!Directory.Exists(DatasetDirectory) || !File.Exists(RequestPath) ||
            File.Exists(EntryPath) || Directory.Exists(EntryPath))
        {
            throw new ProjectServiceContractException(
                File.Exists(EntryPath) || Directory.Exists(EntryPath)
                    ? "representative_entry_composition_output_exists"
                    : "representative_entry_composition_input_missing",
                "Composition inputs are missing or the output already exists.");
        }

        var entries = Directory.EnumerateFileSystemEntries(DatasetDirectory)
            .Select(Path.GetFileName)
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();
        var expected = new[]
        {
            RepresentativeDatasetPreparer.ManifestFileName,
            RepresentativeDatasetPreparer.RecordsFileName
        }.OrderBy(value => value, StringComparer.Ordinal).ToArray();
        if (!entries.SequenceEqual(expected, StringComparer.Ordinal))
        {
            throw new ProjectServiceContractException(
                "representative_entry_composition_dataset_shape_invalid",
                "The locked dataset must contain exactly its manifest and JSONL records.");
        }

        entryPaths.AssertTemporaryPath(DatasetDirectory);
        entryPaths.AssertJsonPath(RequestPath);
        entryPaths.AssertJsonPath(EntryPath);
    }

    public string CreateTemporaryEntryPath()
    {
        return entryPaths.AssertTemporaryPath(Path.Combine(
            CaptureDirectory,
            ".entry.json." + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture) +
            ".representative-staging"));
    }

    private static ProjectServiceContractException InvalidPath(string message)
    {
        return new ProjectServiceContractException(
            "representative_entry_composition_path_invalid",
            message);
    }
}

internal sealed record RebuildProjectionDatasetStreamObservation(
    RebuildProjectionDatasetEvidence ProjectionEvidence,
    long RecordsBytes);

internal static class RepresentativeProjectEntryComposer
{
    public const string RequestContractId =
        "resdb-representative-project-entry-composition-request/v1";
    public const int MaximumRequestBytes = 1024 * 1024;
    private const int MaximumManifestBytes = 1024 * 1024;

    private static readonly JsonSerializerOptions StrictJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        MaxDepth = 32,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) }
    };

    public static RepresentativeProjectEntryEvidence Compose(
        RepresentativeEntryComposeOptions options)
    {
        var paths = new RepresentativeEntryCompositionPaths(options);
        paths.ValidateInputsAndOutput();
        var request = ReadRequest(paths.RequestPath);
        var observed = ReadObservedControl(
            paths.ProjectRoot,
            request.ExpectedProjectConfigurationSha256,
            request.Identity.PackageVersion);
        var projection = ReadDataset(
            paths,
            request.ExpectedManifestSha256,
            request.EstimatedCandidateDatabaseBytes,
            observed.Settings);
        var evidence = CreateEvidence(
            request,
            observed.Settings,
            observed.ExecutionProfile,
            projection);
        WriteEntry(paths, evidence);
        return evidence;
    }

    internal static RepresentativeEntryCompositionRequest ReadRequest(string path)
    {
        try
        {
            var bytes = ReadBoundedFile(path, MaximumRequestBytes);
            StrictJson.RejectDuplicateProperties(bytes);
            var request = JsonSerializer.Deserialize<RepresentativeEntryCompositionRequest>(
                bytes,
                StrictJsonOptions) ?? throw new JsonException("Composition request was null.");
            ValidateRequest(request);
            return request;
        }
        catch (ProjectServiceContractException exception) when (
            exception.Code == "representative_entry_composition_request_invalid")
        {
            throw;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException or
            InvalidDataException or DecoderFallbackException or OverflowException or
            ArgumentException)
        {
            throw new ProjectServiceContractException(
                "representative_entry_composition_request_invalid",
                "The representative entry composition request is invalid.",
                exception);
        }
    }

    private static RepresentativeEntryObservedControl ReadObservedControl(
        string projectRoot,
        string expectedConfigurationSha256,
        string expectedPackageVersion)
    {
        try
        {
            var projectPaths = ProjectServicePaths.Production(projectRoot);
            var configuration = new ExternalControlStore(projectPaths).ReadConfiguration();
            if (!string.Equals(
                    configuration.ConfigurationHash,
                    expectedConfigurationSha256,
                    StringComparison.Ordinal))
            {
                throw new ProjectServiceContractException(
                    "representative_entry_composition_configuration_mismatch",
                    "The Project Control configuration differs from the reviewed request.");
            }

            if (!string.Equals(
                    configuration.PackageVersion,
                    expectedPackageVersion,
                    StringComparison.Ordinal))
            {
                throw new ProjectServiceContractException(
                    "representative_entry_composition_package_mismatch",
                    "The observed Package version differs from the reviewed request.");
            }

            var settings = new IndexWorkerAttemptSettingsStore(projectPaths)
                .LoadOrDefault(configuration.ProjectId);
            if (!string.Equals(
                    settings.Mode,
                    IndexWorkerAttemptSettingsHandoff.AutomaticMode,
                    StringComparison.Ordinal))
            {
                throw new ProjectServiceContractException(
                    "representative_entry_composition_settings_not_automatic",
                    "Representative entry v1 requires the observed automatic settings mode.");
            }

            var executionProfile = ProductionIndexJob.ObserveExecutionProfile(projectPaths);
            return new RepresentativeEntryObservedControl(settings, executionProfile);
        }
        catch (ProjectServiceContractException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException or
            InvalidDataException or DecoderFallbackException or IndexWorkerContractException or
            ArgumentException or OverflowException)
        {
            throw new ProjectServiceContractException(
                "representative_entry_composition_settings_invalid",
                "The project-local control configuration or parallel settings are invalid.",
                exception);
        }
    }

    private static RepresentativeEntryDatasetProjection ReadDataset(
        RepresentativeEntryCompositionPaths paths,
        string expectedManifestSha256,
        long estimatedCandidateDatabaseBytes,
        IndexWorkerAttemptSettingsHandoff settings)
    {
        var datasetPaths = new RepresentativeDatasetPaths(
            paths.ProjectRoot,
            paths.DatasetDirectory);
        return ReadDatasetCore(
            datasetPaths,
            expectedManifestSha256,
            estimatedCandidateDatabaseBytes,
            settings,
            routeEvidence: null,
            routeFactory: null,
            recordObserver: null,
            requireRepresentativeMinimum: true,
            cancellationToken: CancellationToken.None).EntryProjection;
    }

    internal static RebuildProjectionDatasetEvidence ReadProjectionDatasetEvidence(
        RepresentativeDatasetPaths paths,
        string expectedManifestSha256,
        IndexWorkerAttemptSettingsHandoff settings,
        RebuildProjectionRouteEvidence routeEvidence,
        bool requireRepresentativeMinimum,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(settings);
        return ReadDatasetCore(
            paths,
            expectedManifestSha256,
            estimatedCandidateDatabaseBytes: 0,
            settings,
            routeEvidence,
            routeFactory: null,
            recordObserver: null,
            requireRepresentativeMinimum: requireRepresentativeMinimum,
            cancellationToken: cancellationToken).ProjectionEvidence;
    }

    internal static RebuildProjectionDatasetEvidence
        ReadProjectionDatasetEvidenceWithRouteFactory(
            RepresentativeDatasetPaths paths,
            string expectedManifestSha256,
            IndexWorkerAttemptSettingsHandoff settings,
            Func<RepresentativeDatasetRecord, RebuildProjectionRecordRouteEvidence>
                routeFactory,
            bool requireRepresentativeMinimum,
            CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(routeFactory);
        return ReadDatasetCore(
            paths,
            expectedManifestSha256,
            estimatedCandidateDatabaseBytes: 0,
            settings,
            routeEvidence: null,
            routeFactory,
            recordObserver: null,
            requireRepresentativeMinimum: requireRepresentativeMinimum,
            cancellationToken: cancellationToken).ProjectionEvidence;
    }

    internal static RebuildProjectionDatasetStreamObservation
        ReadProjectionDatasetEvidenceWithRecordObserver(
            RepresentativeDatasetPaths paths,
            string expectedManifestSha256,
            IndexWorkerAttemptSettingsHandoff settings,
            Action<RepresentativeDatasetRecord> recordObserver,
            bool requireRepresentativeMinimum,
            CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(recordObserver);
        var result = ReadDatasetCore(
            paths,
            expectedManifestSha256,
            estimatedCandidateDatabaseBytes: 0,
            settings,
            routeEvidence: null,
            routeFactory: null,
            recordObserver: recordObserver,
            requireRepresentativeMinimum: requireRepresentativeMinimum,
            cancellationToken: cancellationToken);
        return new RebuildProjectionDatasetStreamObservation(
            result.ProjectionEvidence,
            result.RecordsBytes);
    }

    private static DatasetReadResult ReadDatasetCore(
        RepresentativeDatasetPaths paths,
        string expectedManifestSha256,
        long estimatedCandidateDatabaseBytes,
        IndexWorkerAttemptSettingsHandoff settings,
        RebuildProjectionRouteEvidence? routeEvidence,
        Func<RepresentativeDatasetRecord, RebuildProjectionRecordRouteEvidence>?
            routeFactory,
        Action<RepresentativeDatasetRecord>? recordObserver,
        bool requireRepresentativeMinimum,
        CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var entries = Directory.EnumerateFileSystemEntries(paths.OutputDirectory)
                .Select(Path.GetFileName)
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
            var expectedEntries = new[]
            {
                RepresentativeDatasetPreparer.ManifestFileName,
                RepresentativeDatasetPreparer.RecordsFileName
            }.OrderBy(value => value, StringComparer.Ordinal).ToArray();
            if (!entries.SequenceEqual(expectedEntries, StringComparer.Ordinal))
            {
                throw DatasetInvalid(
                    "The locked dataset must contain exactly its manifest and JSONL records.");
            }

            var manifestPath = Path.Combine(
                paths.OutputDirectory,
                RepresentativeDatasetPreparer.ManifestFileName);
            var recordsPath = Path.Combine(
                paths.OutputDirectory,
                RepresentativeDatasetPreparer.RecordsFileName);
            var manifestBytes = ReadBoundedFile(manifestPath, MaximumManifestBytes);
            var manifestSha256 = LowerHex(SHA256.HashData(manifestBytes));
            if (!string.Equals(
                    manifestSha256,
                    expectedManifestSha256,
                    StringComparison.Ordinal))
            {
                throw new ProjectServiceContractException(
                    "representative_entry_composition_manifest_lock_mismatch",
                    "The dataset manifest differs from the reviewed request.");
            }

            StrictJson.RejectDuplicateProperties(manifestBytes);
            var manifest = JsonSerializer.Deserialize<RepresentativeDatasetManifest>(
                manifestBytes,
                StrictJsonOptions) ?? throw new JsonException("Dataset manifest was null.");
            ValidateManifest(manifest, manifestBytes);
            var receiptStore = new RepresentativeCaptureEvidenceStore(paths);
            var receiptBytesBefore = ReadBoundedFile(
                receiptStore.ResultPath,
                ExternalControlProtocol.MaximumControlBytes);
            var receipt = receiptStore.ReadResult();
            var receiptBytesAfter = ReadBoundedFile(
                receiptStore.ResultPath,
                ExternalControlProtocol.MaximumControlBytes);
            if (receipt.Outcome is not (
                    RepresentativeCaptureContract.TechnicalPass or
                    RepresentativeCaptureContract.PerformanceTargetMissed) ||
                !receipt.Dataset.Published ||
                receipt.Dataset.ManifestSchema != manifest.Schema ||
                receipt.Dataset.DatasetId != manifest.DatasetId ||
                receipt.Dataset.ManifestSha256 != manifestSha256 ||
                receipt.ScopeSha256 != manifest.Scope.ScopeSha256 ||
                !receiptBytesBefore.AsSpan().SequenceEqual(receiptBytesAfter))
            {
                throw new ProjectServiceContractException(
                    "representative_entry_capture_receipt_mismatch",
                    "The terminal capture receipt does not authorize this Dataset Manifest.");
            }

            var generatedRouteRecords = routeFactory == null
                ? null
                : new List<RebuildProjectionRecordRouteEvidence>();
            var effectiveRouteEvidence = routeEvidence;
            if (routeFactory != null)
            {
                effectiveRouteEvidence = new RebuildProjectionRouteEvidence(
                    RebuildProjectionRouteEvidence.ExpectedSchema,
                    manifest.Integrity.RecordsSha256,
                    settings.SettingsConfigurationHash,
                    settings.EffectiveProfileConfigurationHash,
                    settings.Mode,
                    generatedRouteRecords!);
            }

            if (effectiveRouteEvidence != null && routeFactory == null)
            {
                effectiveRouteEvidence.Validate(manifest.Integrity.RecordsSha256, settings);
            }
            var builder = new DatasetProjectionBuilder(
                manifest,
                settings,
                effectiveRouteEvidence);
            using (var reader = new CanonicalDatasetRecordReader(recordsPath))
            {
                while (reader.TryRead(out var record))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    builder.Add(record!, routeFactory, generatedRouteRecords);
                    recordObserver?.Invoke(record!);
                }

                if (reader.TotalBytes != manifest.Integrity.RecordsBytes ||
                    !string.Equals(
                        reader.Sha256,
                        manifest.Integrity.RecordsSha256,
                        StringComparison.Ordinal))
                {
                    throw new ProjectServiceContractException(
                        "representative_entry_composition_records_lock_mismatch",
                        "The dataset JSONL differs from its locked manifest.");
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            effectiveRouteEvidence?.Validate(manifest.Integrity.RecordsSha256, settings);
            var projection = builder.Build(
                manifestSha256,
                estimatedCandidateDatabaseBytes,
                settings,
                requireRepresentativeMinimum);
            var evidence = new RebuildProjectionDatasetEvidence(
                LowerHex(SHA256.HashData(receiptBytesAfter)),
                manifestSha256,
                manifest.Integrity.RecordsSha256,
                manifest.Scope.ScopeSha256,
                manifest.Scope.ProviderMapping,
                projection.Coverage,
                projection.ProviderAggregates,
                projection.Buckets,
                projection.RouteEvidence);
            return new DatasetReadResult(
                projection.EntryProjection,
                evidence,
                manifest.Integrity.RecordsBytes);
        }
        catch (ProjectServiceContractException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException or
            InvalidDataException or DecoderFallbackException or OverflowException or
            ArgumentException)
        {
            throw new ProjectServiceContractException(
                "representative_entry_composition_dataset_invalid",
                "The representative dataset cannot support a trustworthy projection.",
                exception);
        }
    }

    private static RepresentativeProjectEntryEvidence CreateEvidence(
        RepresentativeEntryCompositionRequest request,
        IndexWorkerAttemptSettingsHandoff settings,
        ProductionExecutionProfileSnapshot executionProfile,
        RepresentativeEntryDatasetProjection projection)
    {
        var captured = ParseUtc(request.CapturedUtc);
        var expires = captured.AddSeconds(request.FreshnessWindowSeconds);
        var identity = request.Identity;
        var observedDeadline = checked((int)settings.DeadlineMilliseconds);
        var executionRequest = request.ExecutionProfile;
        var limits = executionProfile.Limits;
        var execution = new RepresentativeEntryExecutionProfile(
            executionProfile.ProfileId,
            executionProfile.ProfileVersion,
            executionRequest.LockedConfigurationSha256,
            ObservedConfigurationSha256: new string('0', 64),
            limits.ParserConcurrency,
            limits.MaximumOpenAttempts,
            limits.MaximumInputBytes,
            limits.MaximumSourceBytes,
            limits.MaximumWorkingSetBytes,
            limits.MinimumAvailableMemoryBytes,
            limits.MaximumCandidateDatabaseBytes,
            settings.EffectiveProfile.MaximumSessionSpillBytes,
            limits.MinimumLaunchDiskBytes,
            limits.MinimumAvailableDiskBytes,
            limits.MaximumWorkerCpuMilliCores,
            limits.CpuSampleWindowMilliseconds,
            limits.FullBuildTargetMilliseconds,
            limits.MaximumElapsedMilliseconds,
            limits.YamlFileTimeoutMilliseconds,
            observedDeadline,
            limits.CancellationGraceMilliseconds);
        execution = execution with
        {
            ObservedConfigurationSha256 =
                RepresentativeProjectEntryHarness.ComputeExecutionProfileHash(execution)
        };

        var memoryRequired = checked(
            execution.MaximumWorkingSetBytes + execution.MinimumAvailableMemoryBytes);
        var diskRequired = Math.Max(
            checked(projection.Dataset.EstimatedCandidateDatabaseBytes +
                execution.MaximumSessionSpillBytes),
            Math.Max(execution.MinimumLaunchDiskBytes, execution.MinimumRuntimeDiskBytes));
        var resources = new RepresentativeEntryResources(
            CreateHeadroom(request.Resources.ObservedAvailableMemoryBytes, memoryRequired),
            CreateHeadroom(request.Resources.ObservedAvailableDiskBytes, diskRequired));
        var evidence = new RepresentativeProjectEntryEvidence(
            RepresentativeProjectEntryHarness.ContractId,
            SchemaVersion: 1,
            request.EntryId,
            FormatUtc(captured),
            FormatUtc(expires),
            new RepresentativeEntryIdentity(
                identity.LockedProjectIdentitySha256,
                identity.ObservedProjectIdentitySha256,
                identity.LockedCheckoutIdentitySha256,
                identity.ObservedCheckoutIdentitySha256,
                identity.LockedProductCommit,
                identity.ObservedProductCommit,
                identity.PackageVersion,
                identity.RuntimeVersion,
                identity.LockedRuntimeManifestSha256,
                identity.ObservedRuntimeManifestSha256,
                IndexWorkerRequest.ExpectedSchema,
                settings.SettingsSchema,
                identity.LockedSettingsConfigurationSha256,
                settings.SettingsConfigurationHash,
                identity.LockedSettingsProfileEpoch,
                settings.SettingsProfileEpoch,
                identity.LockedEffectiveProfileSha256,
                settings.EffectiveProfileConfigurationHash,
                observedDeadline),
            projection.Dataset,
            projection.Routing,
            execution,
            resources,
            request.Safety,
            request.Authorization);
        var dataset = evidence.Dataset with { AggregateLockSha256 = new string('0', 64) };
        evidence = evidence with { Dataset = dataset };
        evidence = evidence with
        {
            Dataset = dataset with
            {
                AggregateLockSha256 =
                    RepresentativeProjectEntryHarness.ComputeDatasetAggregateLock(evidence)
            }
        };
        _ = RepresentativeProjectEntryHarness.SerializeEvidence(evidence);
        return evidence;
    }

    private static void WriteEntry(
        RepresentativeEntryCompositionPaths paths,
        RepresentativeProjectEntryEvidence evidence)
    {
        var text = RepresentativeProjectEntryHarness.SerializeEvidence(evidence);
        var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(text);
        if (bytes.Length > RepresentativeProjectEntryHarness.MaximumEvidenceBytes)
        {
            throw new ProjectServiceContractException(
                "representative_entry_composition_output_too_large",
                "The generated representative entry exceeds its bounded evidence size.");
        }

        var temporaryPath = paths.CreateTemporaryEntryPath();
        try
        {
            using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 64 * 1024,
                FileOptions.WriteThrough))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }

            try
            {
                File.Move(temporaryPath, paths.EntryPath, overwrite: false);
            }
            catch (IOException exception) when (
                File.Exists(paths.EntryPath) || Directory.Exists(paths.EntryPath))
            {
                throw new ProjectServiceContractException(
                    "representative_entry_composition_output_exists",
                    "The representative entry output appeared before publication.",
                    exception);
            }
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static void ValidateRequest(RepresentativeEntryCompositionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Identity);
        ArgumentNullException.ThrowIfNull(request.ExecutionProfile);
        ArgumentNullException.ThrowIfNull(request.Resources);
        ArgumentNullException.ThrowIfNull(request.Safety);
        ArgumentNullException.ThrowIfNull(request.Authorization);
        var identity = request.Identity;
        var profile = request.ExecutionProfile;
        if (request.ContractId != RequestContractId || request.SchemaVersion != 1 ||
            !IsUuidV4(request.EntryId) || !TryParseUtc(request.CapturedUtc, out _) ||
            request.FreshnessWindowSeconds is < 1 or > 900 ||
            !IsLowerHex(request.ExpectedProjectConfigurationSha256, 64) ||
            !IsLowerHex(request.ExpectedManifestSha256, 64) ||
            request.EstimatedCandidateDatabaseBytes <= 0 ||
            !IsLowerHex(identity.LockedProjectIdentitySha256, 64) ||
            !IsLowerHex(identity.ObservedProjectIdentitySha256, 64) ||
            !IsLowerHex(identity.LockedCheckoutIdentitySha256, 64) ||
            !IsLowerHex(identity.ObservedCheckoutIdentitySha256, 64) ||
            !IsCommit(identity.LockedProductCommit) ||
            !IsCommit(identity.ObservedProductCommit) ||
            !IsVersion(identity.PackageVersion) || !IsVersion(identity.RuntimeVersion) ||
            !IsLowerHex(identity.LockedRuntimeManifestSha256, 64) ||
            !IsLowerHex(identity.ObservedRuntimeManifestSha256, 64) ||
            !IsLowerHex(identity.LockedSettingsConfigurationSha256, 64) ||
            identity.LockedSettingsProfileEpoch < 0 ||
            !IsLowerHex(identity.LockedEffectiveProfileSha256, 64) ||
            !IsProfileId(profile.ProfileId) || profile.ProfileVersion <= 0 ||
            !IsLowerHex(profile.LockedConfigurationSha256, 64) ||
            profile.OrdinaryParserConcurrency is < 1 or > 16 ||
            profile.MaximumOpenAttempts is < 1 or > 64 ||
            profile.MaximumInputBytes <= 0 || profile.MaximumSourceBytes <= 0 ||
            profile.MaximumWorkingSetBytes <= 0 ||
            profile.MinimumAvailableMemoryBytes < 0 ||
            profile.MaximumCandidateDatabaseBytes <= 0 ||
            profile.MaximumSessionSpillBytes <= 0 ||
            profile.MinimumLaunchDiskBytes < 0 || profile.MinimumRuntimeDiskBytes < 0 ||
            profile.MaximumWorkerCpuMillicores is < 0 or > 64000 ||
            profile.CpuSampleWindowMilliseconds is < 1000 or > 300000 ||
            profile.FullBuildTargetMilliseconds is < 100 or > 2 * 60 * 60 * 1000 ||
            profile.MaximumElapsedMilliseconds is < 100 or > 2 * 60 * 60 * 1000 ||
            profile.OrdinaryYamlFileTimeoutMilliseconds is < 0 or > 2 * 60 * 60 * 1000 ||
            profile.DocumentRangeDeadlineMilliseconds is < 1000 or > 599999 ||
            profile.CancellationGraceMilliseconds is < 100 or > 60000 ||
            request.Resources.ObservedAvailableMemoryBytes < 0 ||
            request.Resources.ObservedAvailableDiskBytes < 0)
        {
            throw InvalidRequest();
        }

        try
        {
            _ = ParseUtc(request.CapturedUtc).AddSeconds(request.FreshnessWindowSeconds);
            var lockedProfile = CreateLockedExecutionProfile(profile);
            if (!string.Equals(
                    RepresentativeProjectEntryHarness.ComputeExecutionProfileHash(
                        lockedProfile),
                    profile.LockedConfigurationSha256,
                    StringComparison.Ordinal) ||
                profile.MaximumOpenAttempts < profile.OrdinaryParserConcurrency ||
                profile.MaximumSourceBytes > profile.MaximumInputBytes ||
                profile.FullBuildTargetMilliseconds > profile.MaximumElapsedMilliseconds ||
                profile.OrdinaryYamlFileTimeoutMilliseconds >
                    profile.MaximumElapsedMilliseconds ||
                profile.DocumentRangeDeadlineMilliseconds >
                    profile.MaximumElapsedMilliseconds ||
                profile.CancellationGraceMilliseconds >
                    profile.MaximumElapsedMilliseconds)
            {
                throw InvalidRequest();
            }

            ValidateSafetyShape(request.Safety);
            ValidateAuthorizationShape(request.Authorization);
        }
        catch (Exception exception) when (
            exception is ArgumentException or InvalidDataException or
            ArgumentOutOfRangeException or OverflowException)
        {
            throw InvalidRequest(exception);
        }
    }

    private static void ValidateManifest(
        RepresentativeDatasetManifest manifest,
        ReadOnlySpan<byte> originalBytes)
    {
        ArgumentNullException.ThrowIfNull(manifest.Scope);
        ArgumentNullException.ThrowIfNull(manifest.Integrity);
        ArgumentNullException.ThrowIfNull(manifest.Aggregate);
        ArgumentNullException.ThrowIfNull(manifest.Telemetry);
        ArgumentNullException.ThrowIfNull(manifest.Scope.LogicalRoots);
        ArgumentNullException.ThrowIfNull(manifest.Scope.Excludes);
        ArgumentNullException.ThrowIfNull(manifest.Aggregate.ProviderBuckets);
        var canonical = JsonSerializer.SerializeToUtf8Bytes(
            manifest,
            ProjectServiceJson.CanonicalOptions);
        if (originalBytes.Length != canonical.Length + 1 ||
            originalBytes[^1] != (byte)'\n' ||
            !originalBytes[..^1].SequenceEqual(canonical) ||
            manifest.Schema != RepresentativeDatasetPreparer.Schema ||
            manifest.SchemaVersion != 1 || !IsUuidV4(manifest.DatasetId) ||
            !TryParseUtc(manifest.CapturedUtc, out _) ||
            manifest.Scope.ResourceClassPolicy !=
                RepresentativeDatasetPreparer.ResourceClassPolicy ||
            manifest.Scope.ProviderMapping != RepresentativeDatasetPreparer.ProviderMapping ||
            !IsLowerHex(manifest.Scope.ScopeSha256, 64) ||
            manifest.Integrity.RecordsFile != RepresentativeDatasetPreparer.RecordsFileName ||
            manifest.Integrity.RecordsBytes < 0 ||
            !IsLowerHex(manifest.Integrity.RecordsSha256, 64) ||
            !IsLowerHex(manifest.Integrity.PreInventorySha256, 64) ||
            !IsLowerHex(manifest.Integrity.PostInventorySha256, 64) ||
            manifest.Integrity.PreInventorySha256 !=
                manifest.Integrity.PostInventorySha256 ||
            !manifest.Integrity.StrongIdentityRequired ||
            !manifest.Integrity.AllRecordsRevalidated ||
            manifest.Aggregate.RecordCount < 0 || manifest.Aggregate.ResourceCount < 0 ||
            manifest.Aggregate.MissingMetaCount < 0 ||
            manifest.Aggregate.OrphanMetaCount < 0 ||
            manifest.Aggregate.InvalidMetaCount < 0 ||
            manifest.Aggregate.SourceBytes < 0 || manifest.Aggregate.MetaBytes < 0 ||
            manifest.Aggregate.LargestSourceBytes < 0 ||
            manifest.Telemetry.SourceContentBytesRead < 0 ||
            manifest.Telemetry.MetaContentBytesRead < 0 ||
            manifest.Telemetry.StableHashPassCount < 0 ||
            manifest.Telemetry.FinalIdentityCheckCount < 0 ||
            manifest.Telemetry.MaximumOpenStreams != 1 ||
            manifest.Telemetry.ElapsedMilliseconds < 0)
        {
            throw DatasetInvalid("The dataset manifest shape is invalid.");
        }

        RequireSortedUnique(
            manifest.Scope.LogicalRoots,
            value => string.Equals(LogicalPath.NormalizeRoot(value), value,
                StringComparison.Ordinal));
        RequireSortedUnique(
            manifest.Scope.Excludes,
            value => !string.IsNullOrWhiteSpace(value) && value.Length <= 512 &&
                !value.Contains('\\') && !value.Contains(':') && !value.Contains('\0'));
        if (manifest.Scope.LogicalRoots.Count is < 1 or > 256 ||
            manifest.Scope.Excludes.Count > 1024)
        {
            throw DatasetInvalid("The dataset scope is outside its bounded shape.");
        }

        var scopeProjection = new RepresentativeDatasetScopeProjection(
            manifest.Scope.LogicalRoots,
            manifest.Scope.Excludes,
            RepresentativeDatasetPreparer.ResourceClassPolicy,
            RepresentativeDatasetPreparer.ProviderMapping);
        var scopeBytes = JsonSerializer.SerializeToUtf8Bytes(
            scopeProjection,
            ProjectServiceJson.CanonicalOptions);
        if (!string.Equals(
                LowerHex(SHA256.HashData(scopeBytes)),
                manifest.Scope.ScopeSha256,
                StringComparison.Ordinal) ||
            manifest.Aggregate.RecordCount != checked(
                manifest.Aggregate.ResourceCount + manifest.Aggregate.MissingMetaCount +
                manifest.Aggregate.OrphanMetaCount + manifest.Aggregate.InvalidMetaCount) ||
            manifest.Aggregate.ProviderBuckets.Count is < 1 or > 256)
        {
            throw DatasetInvalid("The dataset scope or aggregate lock is invalid.");
        }

        string? previousKey = null;
        long fileCount = 0;
        long sourceBytes = 0;
        long metaBytes = 0;
        long largestSource = 0;
        foreach (var bucket in manifest.Aggregate.ProviderBuckets)
        {
            ArgumentNullException.ThrowIfNull(bucket);
            var key = bucket.ProviderKind + "\n" + bucket.ResourceClass;
            if (!IsSymbol(bucket.ProviderKind) || !IsSymbol(bucket.ResourceClass) ||
                bucket.FileCount <= 0 || bucket.SourceBytes < 0 || bucket.MetaBytes < 0 ||
                bucket.LargestSourceBytes < 0 ||
                bucket.LargestSourceBytes > bucket.SourceBytes ||
                previousKey != null && string.CompareOrdinal(previousKey, key) >= 0)
            {
                throw DatasetInvalid("The dataset Provider buckets are invalid.");
            }

            previousKey = key;
            fileCount = checked(fileCount + bucket.FileCount);
            sourceBytes = checked(sourceBytes + bucket.SourceBytes);
            metaBytes = checked(metaBytes + bucket.MetaBytes);
            largestSource = Math.Max(largestSource, bucket.LargestSourceBytes);
        }

        if (fileCount != manifest.Aggregate.ResourceCount ||
            sourceBytes != manifest.Aggregate.SourceBytes ||
            metaBytes != manifest.Aggregate.MetaBytes ||
            largestSource != manifest.Aggregate.LargestSourceBytes)
        {
            throw DatasetInvalid("The dataset Provider buckets do not match the aggregate.");
        }
    }

    private static void ValidateSafetyShape(RepresentativeEntrySafety value)
    {
        if (value.SourceAccess != "read_only" ||
            value.ActiveGenerationState is not ("missing" or "valid_complete") ||
            value.QueryFreshness is not ("unavailable" or "fresh") ||
            value.QueryCanTriggerBuild || value.QueryWaitsForBuild ||
            value.EditorState != "ready_idle" || value.ServiceState is not ("stopped" or "idle") ||
            value.ActiveWorkerCount < 0 || value.ActiveParserCount < 0 ||
            value.OwnedSourceHandleCount < 0 || value.OwnedStagingEntryCount < 0)
        {
            throw InvalidRequest();
        }
    }

    private static void ValidateAuthorizationShape(RepresentativeEntryAuthorization value)
    {
        if (value.Status is not ("pending" or "approved" or "revoked" or "expired") ||
            value.Stage != "stage_4_canary" || !value.SingleRun ||
            value.AuthorizationId == null ||
            value.AuthorizationId.Length != 0 && !IsUuidV4(value.AuthorizationId) ||
            value.AuthorizedUtc == null ||
            value.AuthorizedUtc.Length != 0 && !TryParseUtc(value.AuthorizedUtc, out _) ||
            value.ExpiresUtc == null ||
            value.ExpiresUtc.Length != 0 && !TryParseUtc(value.ExpiresUtc, out _))
        {
            throw InvalidRequest();
        }
    }

    private static RepresentativeEntryHeadroom CreateHeadroom(long observed, long required)
    {
        return new RepresentativeEntryHeadroom(
            observed,
            required,
            observed >= required ? checked(observed - required) : 0);
    }

    private static RepresentativeEntryExecutionProfile CreateLockedExecutionProfile(
        RepresentativeEntryCompositionExecutionProfile profile)
    {
        return new RepresentativeEntryExecutionProfile(
            profile.ProfileId,
            profile.ProfileVersion,
            profile.LockedConfigurationSha256,
            ObservedConfigurationSha256: new string('0', 64),
            profile.OrdinaryParserConcurrency,
            profile.MaximumOpenAttempts,
            profile.MaximumInputBytes,
            profile.MaximumSourceBytes,
            profile.MaximumWorkingSetBytes,
            profile.MinimumAvailableMemoryBytes,
            profile.MaximumCandidateDatabaseBytes,
            profile.MaximumSessionSpillBytes,
            profile.MinimumLaunchDiskBytes,
            profile.MinimumRuntimeDiskBytes,
            profile.MaximumWorkerCpuMillicores,
            profile.CpuSampleWindowMilliseconds,
            profile.FullBuildTargetMilliseconds,
            profile.MaximumElapsedMilliseconds,
            profile.OrdinaryYamlFileTimeoutMilliseconds,
            profile.DocumentRangeDeadlineMilliseconds,
            profile.CancellationGraceMilliseconds);
    }

    private static byte[] ReadBoundedFile(string path, int maximumBytes)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 64 * 1024,
            FileOptions.SequentialScan);
        if (stream.Length is < 2 || stream.Length > maximumBytes)
        {
            throw new InvalidDataException("A bounded JSON input has an invalid size.");
        }

        var bytes = new byte[checked((int)stream.Length)];
        stream.ReadExactly(bytes);
        return bytes;
    }

    private static void RequireSortedUnique(
        IReadOnlyList<string> values,
        Func<string, bool> validate)
    {
        string? previous = null;
        foreach (var value in values)
        {
            if (!validate(value) ||
                previous != null && string.CompareOrdinal(previous, value) >= 0)
            {
                throw DatasetInvalid("A dataset scope array is invalid or unsorted.");
            }

            previous = value;
        }
    }

    private static DateTimeOffset ParseUtc(string value)
    {
        return TryParseUtc(value, out var result)
            ? result
            : throw new InvalidDataException("UTC timestamp is invalid.");
    }

    private static bool TryParseUtc(string? value, out DateTimeOffset result)
    {
        return DateTimeOffset.TryParseExact(
            value,
            "yyyy-MM-dd'T'HH:mm:ss'Z'",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out result);
    }

    private static string FormatUtc(DateTimeOffset value) =>
        value.ToUniversalTime().ToString(
            "yyyy-MM-dd'T'HH:mm:ss'Z'",
            CultureInfo.InvariantCulture);

    private static bool IsLowerHex(string? value, int length)
    {
        return value != null && value.Length == length && value.All(character =>
            character is >= '0' and <= '9' or >= 'a' and <= 'f');
    }

    private static bool IsCommit(string? value) =>
        value != null && value.Length is 40 or 64 && IsLowerHex(value, value.Length);

    private static bool IsUuidV4(string? value)
    {
        return value != null && value.Length == 36 && value == value.ToLowerInvariant() &&
            Guid.TryParseExact(value, "D", out var parsed) &&
            parsed.ToString("D", CultureInfo.InvariantCulture) == value &&
            value[14] == '4' && value[19] is '8' or '9' or 'a' or 'b';
    }

    private static bool IsSymbol(string? value)
    {
        return value != null && value.Length is >= 1 and <= 128 &&
            value[0] is >= 'a' and <= 'z' &&
            value.All(character => character is >= 'a' and <= 'z' or
                >= '0' and <= '9' or '_');
    }

    private static bool IsVersion(string? value)
    {
        return value != null && value.Length is >= 1 and <= 128 &&
            IsAsciiAlphaNumeric(value[0]) &&
            value.All(character => IsAsciiAlphaNumeric(character) ||
                character is '.' or '_' or '+' or '-');
    }

    private static bool IsProfileId(string? value)
    {
        return value != null && value.Length is >= 1 and <= 128 &&
            value[0] is >= 'a' and <= 'z' or >= '0' and <= '9' &&
            !value.Contains("..", StringComparison.Ordinal) &&
            !value.Contains("//", StringComparison.Ordinal) &&
            value.All(character => character is >= 'a' and <= 'z' or
                >= '0' and <= '9' or '.' or '_' or '/' or '-');
    }

    private static bool IsAsciiAlphaNumeric(char value) =>
        value is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9';

    private static string LowerHex(ReadOnlySpan<byte> value) =>
        Convert.ToHexString(value).ToLowerInvariant();

    private static ProjectServiceContractException InvalidRequest(Exception? inner = null)
    {
        return new ProjectServiceContractException(
            "representative_entry_composition_request_invalid",
            "The representative entry composition request is outside its bounded shape.",
            inner);
    }

    private static ProjectServiceContractException DatasetInvalid(string message)
    {
        return new ProjectServiceContractException(
            "representative_entry_composition_dataset_invalid",
            message);
    }

    private sealed record DatasetReadResult(
        RepresentativeEntryDatasetProjection EntryProjection,
        RebuildProjectionDatasetEvidence ProjectionEvidence,
        long RecordsBytes);

    private sealed record DatasetProjectionBuildResult(
        RepresentativeEntryDatasetProjection EntryProjection,
        RebuildProjectionCoverage Coverage,
        IReadOnlyList<RebuildProjectionProviderAggregate> ProviderAggregates,
        IReadOnlyList<RebuildProjectionInputBucket> Buckets,
        RebuildProjectionRouteEvidenceBinding? RouteEvidence);

    private sealed class DatasetProjectionBuilder
    {
        private readonly RepresentativeDatasetManifest manifest;
        private readonly IndexWorkerAttemptSettingsHandoff settings;
        private readonly RebuildProjectionRouteEvidence? routeEvidence;
        private readonly ProductionExcludeMatcher excludes;
        private readonly Dictionary<string, MutableProviderBucket> providerBuckets =
            new(StringComparer.Ordinal);
        private readonly Dictionary<int, MutableLaneBucket> laneBuckets = new();
        private readonly Dictionary<string, long> projectionBuckets =
            new(StringComparer.Ordinal);
        private string? previousLogicalPath;
        private long recordCount;
        private long resourceCount;
        private long missingMetaCount;
        private long orphanMetaCount;
        private long invalidMetaCount;
        private long sourceBytes;
        private long metaBytes;
        private long largestSourceBytes;
        private long providerCapableFileCount;
        private long automaticCandidateCount;
        private long capacityExceededFileCount;
        private int maximumLaneCount;
        private int routeEvidenceIndex;
        private long admittedV4RecordCount;

        public DatasetProjectionBuilder(
            RepresentativeDatasetManifest manifest,
            IndexWorkerAttemptSettingsHandoff settings,
            RebuildProjectionRouteEvidence? routeEvidence = null)
        {
            this.manifest = manifest;
            this.settings = settings;
            this.routeEvidence = routeEvidence;
            excludes = new ProductionExcludeMatcher(manifest.Scope.Excludes);
        }

        public void Add(
            RepresentativeDatasetRecord record,
            Func<RepresentativeDatasetRecord, RebuildProjectionRecordRouteEvidence>?
                routeFactory = null,
            List<RebuildProjectionRecordRouteEvidence>? generatedRouteRecords = null)
        {
            ArgumentNullException.ThrowIfNull(record);
            ValidateRecord(record, manifest.Scope.LogicalRoots);
            if (excludes.IsExcluded(record.LogicalPath))
            {
                throw DatasetInvalid(
                    "A dataset record is inside an excluded logical path.");
            }
            if (previousLogicalPath != null &&
                ManifestInvariant.CompareLogicalPath(previousLogicalPath, record.LogicalPath) >= 0)
            {
                throw DatasetInvalid(
                    "Dataset records are duplicated or outside canonical logical-path order.");
            }

            previousLogicalPath = record.LogicalPath;
            recordCount = checked(recordCount + 1);
            switch (record.State)
            {
                case ManifestRecordState.Indexed:
                    if (routeFactory != null)
                    {
                        generatedRouteRecords?.Add(routeFactory(record));
                    }
                    AddIndexed(record);
                    break;
                case ManifestRecordState.MissingMeta:
                    missingMetaCount = checked(missingMetaCount + 1);
                    break;
                case ManifestRecordState.OrphanMeta:
                    orphanMetaCount = checked(orphanMetaCount + 1);
                    break;
                case ManifestRecordState.InvalidMeta:
                    invalidMetaCount = checked(invalidMetaCount + 1);
                    break;
                default:
                    throw DatasetInvalid("Dataset record state is unsupported.");
            }
        }

        public DatasetProjectionBuildResult Build(
            string manifestSha256,
            long estimatedCandidateDatabaseBytes,
            IndexWorkerAttemptSettingsHandoff observedSettings,
            bool requireRepresentativeMinimum)
        {
            var aggregate = manifest.Aggregate;
            if (recordCount != aggregate.RecordCount ||
                resourceCount != aggregate.ResourceCount ||
                missingMetaCount != aggregate.MissingMetaCount ||
                orphanMetaCount != aggregate.OrphanMetaCount ||
                invalidMetaCount != aggregate.InvalidMetaCount ||
                sourceBytes != aggregate.SourceBytes || metaBytes != aggregate.MetaBytes ||
                largestSourceBytes != aggregate.LargestSourceBytes)
            {
                throw DatasetInvalid("Dataset records do not match manifest aggregate totals.");
            }
            if (routeEvidence != null && routeEvidenceIndex != routeEvidence.Records.Count)
            {
                throw RebuildProjectionRouteEvidence.Invalid(
                    "Projection route evidence does not cover every indexed Dataset record.");
            }

            var observedBuckets = providerBuckets.Values
                .OrderBy(value => value.ProviderKind, StringComparer.Ordinal)
                .ThenBy(value => value.ResourceClass, StringComparer.Ordinal)
                .Select(value => value.Freeze())
                .ToArray();
            if (!observedBuckets.SequenceEqual(manifest.Aggregate.ProviderBuckets))
            {
                throw DatasetInvalid("Dataset records do not match manifest Provider buckets.");
            }

            if (requireRepresentativeMinimum &&
                resourceCount < RepresentativeProjectEntryHarness.MinimumResourceCount)
            {
                throw new ProjectServiceContractException(
                    "representative_entry_composition_dataset_below_minimum",
                    "The locked dataset does not meet the representative resource minimum.");
            }

            var entryBuckets = observedBuckets.Select(value =>
                new RepresentativeEntryProviderBucket(
                    value.ProviderKind,
                    value.ResourceClass,
                    value.FileCount,
                    value.SourceBytes,
                    value.MetaBytes,
                    value.LargestSourceBytes)).ToArray();
            var projectionProviders = observedBuckets.Select(value =>
                new RebuildProjectionProviderAggregate(
                    value.ProviderKind,
                    value.ResourceClass,
                    value.FileCount,
                    value.SourceBytes,
                    value.MetaBytes,
                    value.LargestSourceBytes)).ToArray();
            var buckets = projectionBuckets
                .Select(value =>
                {
                    var separator = value.Key.IndexOf('\0');
                    return new RebuildProjectionInputBucket(
                        value.Key[..separator],
                        value.Key[(separator + 1)..],
                        value.Value);
                })
                .OrderBy(
                    value => RebuildProjectionInput.BucketSortKey(
                        value.RouteClass,
                        value.SizeBucket),
                    StringComparer.Ordinal)
                .ToArray();
            var lanes = laneBuckets.Values
                .OrderBy(value => value.EstimatedLaneCount)
                .Select(value => value.Freeze())
                .ToArray();
            var routing = new RepresentativeEntryRouting(
                IndexWorkerAttemptSettingsHandoff.AutomaticMode,
                observedSettings.ParallelActivationThresholdBytes,
                observedSettings.TargetRangeBytes,
                RepresentativeProjectEntryHarness.HardLaneLimit,
                WorkerCountUserConfigurable: false,
                ParserCountUserConfigurable: false,
                FallbackAllowed: false,
                providerCapableFileCount,
                automaticCandidateCount,
                OrdinaryRouteFileCount: checked(resourceCount - automaticCandidateCount),
                maximumLaneCount,
                capacityExceededFileCount,
                lanes);
            var dataset = new RepresentativeEntryDataset(
                manifest.DatasetId,
                manifestSha256,
                AggregateLockSha256: new string('0', 64),
                resourceCount,
                sourceBytes,
                metaBytes,
                largestSourceBytes,
                estimatedCandidateDatabaseBytes,
                entryBuckets);
            var coverage = new RebuildProjectionCoverage(
                recordCount,
                resourceCount,
                checked(missingMetaCount + orphanMetaCount + invalidMetaCount),
                missingMetaCount,
                orphanMetaCount,
                invalidMetaCount,
                sourceBytes,
                metaBytes,
                largestSourceBytes);
            return new DatasetProjectionBuildResult(
                new RepresentativeEntryDatasetProjection(dataset, routing),
                coverage,
                projectionProviders,
                buckets,
                routeEvidence == null
                    ? null
                    : new RebuildProjectionRouteEvidenceBinding(
                        routeEvidence.Schema,
                        routeEvidence.ComputeSha256(),
                        routeEvidence.DatasetRecordsSha256,
                        routeEvidence.SettingsConfigurationSha256,
                        routeEvidence.EffectiveProfileConfigurationSha256,
                        routeEvidence.EffectiveV4Mode,
                        resourceCount,
                        admittedV4RecordCount));
        }

        private void AddIndexed(RepresentativeDatasetRecord record)
        {
            var source = record.Source ?? throw DatasetInvalid(
                "An indexed dataset record has no source lock.");
            var meta = record.Meta ?? throw DatasetInvalid(
                "An indexed dataset record has no meta lock.");
            resourceCount = checked(resourceCount + 1);
            sourceBytes = checked(sourceBytes + source.Bytes);
            metaBytes = checked(metaBytes + meta.Bytes);
            largestSourceBytes = Math.Max(largestSourceBytes, source.Bytes);
            var key = record.ProviderKind + "\n" + record.ResourceClass;
            if (!providerBuckets.TryGetValue(key, out var provider))
            {
                provider = new MutableProviderBucket(record.ProviderKind, record.ResourceClass);
                providerBuckets.Add(key, provider);
            }

            provider.Add(source.Bytes, meta.Bytes);
            var providerRoute = YamlProvider.UnityYamlExtensionRegistry.Select(record.LogicalPath);
            var capability = YamlProvider.DocumentRangeV4ProviderCapabilityRegistry.Resolve(
                providerRoute);
            var providerCapable = capability.MayAdmit &&
                record.ProviderKind == "unity_yaml_v1" &&
                record.ResourceClass == "yaml_candidate";
            var routeOwner = ResolveProductionRoute(
                record,
                source.Bytes,
                providerCapable);
            var sizeBucket = RebuildProjectionDatasetAdapter.ClassifySize(source.Bytes);
            var projectionKey = routeOwner + "\0" + sizeBucket;
            projectionBuckets.TryGetValue(projectionKey, out var projectionCount);
            projectionBuckets[projectionKey] = checked(projectionCount + 1);
            if (!providerCapable)
            {
                return;
            }

            providerCapableFileCount = checked(providerCapableFileCount + 1);
            if (source.Bytes < settings.ParallelActivationThresholdBytes)
            {
                return;
            }

            automaticCandidateCount = checked(automaticCandidateCount + 1);
            var estimatedLaneCount64 = checked(1 + (source.Bytes - 1) /
                settings.TargetRangeBytes);
            if (estimatedLaneCount64 > int.MaxValue)
            {
                throw new ProjectServiceContractException(
                    "representative_entry_composition_lane_count_unrepresentable",
                    "An estimated lane count exceeds the entry schema representation.");
            }

            var estimatedLaneCount = checked((int)estimatedLaneCount64);
            maximumLaneCount = Math.Max(maximumLaneCount, estimatedLaneCount);
            if (estimatedLaneCount > RepresentativeProjectEntryHarness.HardLaneLimit)
            {
                capacityExceededFileCount = checked(capacityExceededFileCount + 1);
            }

            if (!laneBuckets.TryGetValue(estimatedLaneCount, out var lane))
            {
                lane = new MutableLaneBucket(estimatedLaneCount);
                laneBuckets.Add(estimatedLaneCount, lane);
            }

            lane.Add(source.Bytes);
        }

        private string ResolveProductionRoute(
            RepresentativeDatasetRecord record,
            long sourceBytes,
            bool providerCapable)
        {
            if (routeEvidence == null)
            {
                return record.ProviderKind == "opaque_identity_v1"
                    ? IndexWorkerProductionRouteOwners.IdentityOnly
                    : providerCapable &&
                        sourceBytes >= settings.ParallelActivationThresholdBytes
                        ? IndexWorkerProductionRouteOwners.LargeYamlV4
                        : IndexWorkerProductionRouteOwners.OrdinaryYaml;
            }
            if (!string.Equals(routeEvidence.EffectiveV4Mode,
                    IndexWorkerAttemptSettingsHandoff.AutomaticMode,
                    StringComparison.Ordinal) ||
                routeEvidenceIndex >= routeEvidence.Records.Count)
            {
                throw RebuildProjectionRouteEvidence.Invalid(
                    "Projection route evidence is incomplete or does not use automatic mode.");
            }

            var decision = routeEvidence.Records[routeEvidenceIndex++];
            if (!string.Equals(
                    decision.RecordBindingSha256,
                    RebuildProjectionRouteEvidence.ComputeRecordBindingSha256(record),
                    StringComparison.Ordinal))
            {
                throw RebuildProjectionRouteEvidence.Invalid(
                    "Projection route evidence is stale or bound to another Dataset record.");
            }

            if (record.ProviderKind == "opaque_identity_v1")
            {
                if (decision.RouteOwner != IndexWorkerProductionRouteOwners.IdentityOnly ||
                    decision.YamlPrefixAdmission != RebuildProjectionPrefixAdmission.NotApplicable)
                {
                    throw RebuildProjectionRouteEvidence.Invalid(
                        "Identity-only production route evidence is inconsistent.");
                }
                return decision.RouteOwner;
            }

            var v4Candidate = providerCapable &&
                sourceBytes >= settings.ParallelActivationThresholdBytes;
            if (!v4Candidate)
            {
                if (decision.RouteOwner != IndexWorkerProductionRouteOwners.OrdinaryYaml ||
                    decision.YamlPrefixAdmission != RebuildProjectionPrefixAdmission.NotApplicable)
                {
                    throw RebuildProjectionRouteEvidence.Invalid(
                        "Ordinary YAML production route evidence is inconsistent.");
                }
                return decision.RouteOwner;
            }

            if (decision.RouteOwner != IndexWorkerProductionRouteOwners.LargeYamlV4 ||
                decision.YamlPrefixAdmission != RebuildProjectionPrefixAdmission.Admitted)
            {
                throw RebuildProjectionRouteEvidence.Invalid(
                    "A v4 candidate lacks admitted source-bound YAML prefix evidence.");
            }
            admittedV4RecordCount = checked(admittedV4RecordCount + 1);
            return decision.RouteOwner;
        }

        private static void ValidateRecord(
            RepresentativeDatasetRecord record,
            IReadOnlyList<string> logicalRoots)
        {
            var logicalPath = ManifestInvariant.NormalizeResourcePath(record.LogicalPath);
            var scopeRoot = LogicalPath.NormalizeRoot(record.ScopeRoot);
            var expectedProvider = record.ResourceClass == "yaml_candidate"
                ? "unity_yaml_v1"
                : "opaque_identity_v1";
            if (!string.Equals(logicalPath, record.LogicalPath, StringComparison.Ordinal) ||
                !string.Equals(scopeRoot, record.ScopeRoot, StringComparison.Ordinal) ||
                !ManifestInvariant.IsUnder(logicalPath, scopeRoot) ||
                !logicalRoots.Any(value => ManifestInvariant.PathsEqual(value, scopeRoot)) ||
                !IsSymbol(record.ProviderKind) || !IsSymbol(record.ResourceClass) ||
                !string.Equals(record.ProviderKind, expectedProvider, StringComparison.Ordinal))
            {
                throw DatasetInvalid("A dataset record path or Provider classification is invalid.");
            }

            ValidateContentLock(record.Source);
            ValidateContentLock(record.Meta);
            switch (record.State)
            {
                case ManifestRecordState.Indexed when
                    IsLowerHex(record.Guid, 32) && record.Source != null && record.Meta != null &&
                    record.FailureCode == null:
                    break;
                case ManifestRecordState.MissingMeta when
                    record.Guid == null && record.Source != null && record.Meta == null &&
                    record.FailureCode == null:
                    break;
                case ManifestRecordState.OrphanMeta when
                    record.Source == null && record.Meta != null &&
                    (record.Guid == null || IsLowerHex(record.Guid, 32)) &&
                    record.FailureCode == null:
                    break;
                case ManifestRecordState.InvalidMeta when
                    record.Guid == null && record.Meta != null &&
                    IsSymbol(record.FailureCode):
                    break;
                default:
                    throw DatasetInvalid("A dataset record state or content lock is invalid.");
            }
        }

        private static void ValidateContentLock(RepresentativeDatasetContentLock? value)
        {
            if (value != null && (value.Bytes < 0 || !IsLowerHex(value.Sha256, 64)))
            {
                throw DatasetInvalid("A dataset content lock is invalid.");
            }
        }
    }

    private sealed class MutableProviderBucket
    {
        private long fileCount;
        private long sourceBytes;
        private long metaBytes;
        private long largestSourceBytes;

        public MutableProviderBucket(string providerKind, string resourceClass)
        {
            ProviderKind = providerKind;
            ResourceClass = resourceClass;
        }

        public string ProviderKind { get; }

        public string ResourceClass { get; }

        public void Add(long source, long meta)
        {
            fileCount = checked(fileCount + 1);
            sourceBytes = checked(sourceBytes + source);
            metaBytes = checked(metaBytes + meta);
            largestSourceBytes = Math.Max(largestSourceBytes, source);
        }

        public RepresentativeDatasetProviderBucket Freeze() => new(
            ProviderKind,
            ResourceClass,
            fileCount,
            sourceBytes,
            metaBytes,
            largestSourceBytes);
    }

    private sealed class MutableLaneBucket
    {
        private long fileCount;
        private long sourceBytes;
        private long largestSourceBytes;

        public MutableLaneBucket(int estimatedLaneCount)
        {
            EstimatedLaneCount = estimatedLaneCount;
        }

        public int EstimatedLaneCount { get; }

        public void Add(long source)
        {
            fileCount = checked(fileCount + 1);
            sourceBytes = checked(sourceBytes + source);
            largestSourceBytes = Math.Max(largestSourceBytes, source);
        }

        public RepresentativeEntryLaneEstimateBucket Freeze() => new(
            EstimatedLaneCount,
            fileCount,
            sourceBytes,
            largestSourceBytes);
    }

    private sealed class CanonicalDatasetRecordReader : IDisposable
    {
        private const int ReadBufferBytes = 64 * 1024;

        private readonly FileStream stream;
        private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        private readonly byte[] readBuffer = new byte[ReadBufferBytes];
        private readonly byte[] recordBuffer =
            new byte[RepresentativeDatasetPreparer.MaximumRecordBytes];
        private int readOffset;
        private int readLength;
        private int recordLength;
        private bool completed;
        private bool disposed;

        public CanonicalDatasetRecordReader(string path)
        {
            stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                ReadBufferBytes,
                FileOptions.SequentialScan);
        }

        public long TotalBytes { get; private set; }

        public string Sha256 { get; private set; } = string.Empty;

        public bool TryRead(out RepresentativeDatasetRecord? record)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (completed)
            {
                record = null;
                return false;
            }

            recordLength = 0;
            while (true)
            {
                if (readOffset == readLength && !Fill())
                {
                    if (recordLength != 0)
                    {
                        throw DatasetInvalid("Dataset JSONL is missing its final LF.");
                    }

                    Sha256 = LowerHex(hash.GetHashAndReset());
                    completed = true;
                    record = null;
                    return false;
                }

                var unread = readBuffer.AsSpan(readOffset, readLength - readOffset);
                var newlineOffset = unread.IndexOf((byte)'\n');
                if (newlineOffset < 0)
                {
                    Append(unread);
                    readOffset = readLength;
                    continue;
                }

                Append(unread[..newlineOffset]);
                readOffset += newlineOffset + 1;
                var json = recordBuffer.AsSpan(0, recordLength);
                if (recordLength == 0 || json[^1] == (byte)'\r')
                {
                    throw DatasetInvalid("Dataset JSONL contains a noncanonical line.");
                }

                StrictJson.RejectDuplicateProperties(json);
                record = JsonSerializer.Deserialize<RepresentativeDatasetRecord>(
                    json,
                    StrictJsonOptions) ?? throw new JsonException("Dataset record was null.");
                var canonical = JsonSerializer.SerializeToUtf8Bytes(
                    record,
                    ProjectServiceJson.CanonicalOptions);
                if (!json.SequenceEqual(canonical))
                {
                    throw DatasetInvalid("Dataset JSONL record bytes are not canonical.");
                }

                return true;
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            hash.Dispose();
            stream.Dispose();
        }

        private bool Fill()
        {
            readOffset = 0;
            readLength = stream.Read(readBuffer, 0, readBuffer.Length);
            if (readLength == 0)
            {
                return false;
            }

            hash.AppendData(readBuffer.AsSpan(0, readLength));
            TotalBytes = checked(TotalBytes + readLength);
            return true;
        }

        private void Append(ReadOnlySpan<byte> value)
        {
            if (recordLength + value.Length > recordBuffer.Length)
            {
                throw DatasetInvalid("Dataset JSONL record exceeds its byte limit.");
            }

            value.CopyTo(recordBuffer.AsSpan(recordLength));
            recordLength += value.Length;
        }
    }
}

internal sealed record RepresentativeEntryObservedControl(
    IndexWorkerAttemptSettingsHandoff Settings,
    ProductionExecutionProfileSnapshot ExecutionProfile);

internal static class StrictJson
{
    public static void RejectDuplicateProperties(ReadOnlySpan<byte> json)
    {
        var reader = new Utf8JsonReader(json, new JsonReaderOptions
        {
            AllowTrailingCommas = false,
            CommentHandling = JsonCommentHandling.Disallow,
            MaxDepth = 32
        });
        var objectProperties = new Stack<HashSet<string>>();
        while (reader.Read())
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.StartObject:
                    objectProperties.Push(new HashSet<string>(StringComparer.Ordinal));
                    break;
                case JsonTokenType.PropertyName:
                    var name = reader.GetString() ?? throw new JsonException(
                        "JSON property name was null.");
                    if (objectProperties.Count == 0 || !objectProperties.Peek().Add(name))
                    {
                        throw new JsonException("JSON contains a duplicate property.");
                    }

                    break;
                case JsonTokenType.EndObject:
                    if (objectProperties.Count == 0)
                    {
                        throw new JsonException("JSON object stack underflowed.");
                    }

                    objectProperties.Pop();
                    break;
            }
        }

        if (objectProperties.Count != 0)
        {
            throw new JsonException("JSON object was incomplete.");
        }
    }
}
