using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using StableReader = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal sealed record RepresentativeDatasetPrepareOptions(
    string ProjectRoot,
    string OutputDirectory,
    IReadOnlyList<string> LogicalRoots,
    IReadOnlyList<string> Excludes)
{
    public static RepresentativeDatasetPrepareOptions Parse(string[] args)
    {
        string? projectRoot = null;
        string? outputDirectory = null;
        var roots = new List<string>();
        var excludes = new List<string>();
        for (var index = 0; index < args.Length; index++)
        {
            var option = args[index];
            var value = ReadValue(args, ref index, option);
            switch (option)
            {
                case "--project-root" when projectRoot == null:
                    projectRoot = value;
                    break;
                case "--output" when outputDirectory == null:
                    outputDirectory = value;
                    break;
                case "--root":
                    roots.Add(value);
                    break;
                case "--exclude":
                    excludes.Add(value);
                    break;
                default:
                    throw new ArgumentException(
                        $"Unknown or duplicate representative manifest argument: {option}");
            }
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);
        if (roots.Count == 0)
        {
            throw new ArgumentException("At least one --root is required.");
        }

        return new RepresentativeDatasetPrepareOptions(
            Path.GetFullPath(projectRoot),
            Path.GetFullPath(outputDirectory),
            roots,
            excludes);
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

internal sealed record RepresentativeDatasetManifest(
    string Schema,
    int SchemaVersion,
    string DatasetId,
    string CapturedUtc,
    RepresentativeDatasetScope Scope,
    RepresentativeDatasetIntegrity Integrity,
    RepresentativeDatasetAggregate Aggregate,
    RepresentativeDatasetTelemetry Telemetry);

internal sealed record RepresentativeDatasetScope(
    IReadOnlyList<string> LogicalRoots,
    IReadOnlyList<string> Excludes,
    string ResourceClassPolicy,
    string ProviderMapping,
    string ScopeSha256);

internal sealed record RepresentativeDatasetIntegrity(
    string RecordsFile,
    long RecordsBytes,
    string RecordsSha256,
    string PreInventorySha256,
    string PostInventorySha256,
    bool StrongIdentityRequired,
    bool AllRecordsRevalidated);

internal sealed record RepresentativeDatasetProviderBucket(
    string ProviderKind,
    string ResourceClass,
    long FileCount,
    long SourceBytes,
    long MetaBytes,
    long LargestSourceBytes);

internal sealed record RepresentativeDatasetAggregate(
    long RecordCount,
    long ResourceCount,
    long MissingMetaCount,
    long OrphanMetaCount,
    long SourceBytes,
    long MetaBytes,
    long LargestSourceBytes,
    IReadOnlyList<RepresentativeDatasetProviderBucket> ProviderBuckets,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    long InvalidMetaCount = 0);

internal sealed record RepresentativeDatasetTelemetry(
    long SourceContentBytesRead,
    long MetaContentBytesRead,
    long StableHashPassCount,
    long FinalIdentityCheckCount,
    int MaximumOpenStreams,
    long ElapsedMilliseconds);

internal sealed record RepresentativeDatasetContentLock(
    long Bytes,
    string Sha256);

internal sealed record RepresentativeDatasetRecord(
    string LogicalPath,
    string ScopeRoot,
    ManifestRecordState State,
    string ProviderKind,
    string ResourceClass,
    string? Guid,
    RepresentativeDatasetContentLock? Source,
    RepresentativeDatasetContentLock? Meta,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? FailureCode = null);

internal sealed record RepresentativeDatasetPrepareResult(
    RepresentativeDatasetManifest Manifest,
    string ManifestSha256);

internal sealed record RepresentativeDatasetHashObservation(
    string LogicalPath,
    string ContentKind);

internal sealed record RepresentativeDatasetIdentityJournalRecord(
    string LogicalPath,
    string ScopeRoot,
    StableReader.FileSignature? Source,
    StableReader.FileSignature? Meta);

internal sealed record RepresentativeDatasetScopeProjection(
    IReadOnlyList<string> LogicalRoots,
    IReadOnlyList<string> Excludes,
    string ResourceClassPolicy,
    string ProviderMapping);

internal sealed class RepresentativeDatasetPreparer
{
    public const string Schema = "resdb-representative-dataset-manifest/v1";
    public const string ResourceClassPolicy = "stable-resource-class-v1";
    public const string ProviderMapping = "representative-provider-bucket-v1";
    public const string RecordsFileName = "records-by-path.jsonl";
    public const string ManifestFileName = "manifest.json";
    public const int MaximumRecordBytes = 256 * 1024;

    private static readonly ExternalSortOptions SortOptions = new(
        MaximumChunkRecords: 2048,
        MaximumMergeFanIn: 8,
        MaximumRecordBytes);

    private static readonly IComparer<string> LogicalPathComparer =
        Comparer<string>.Create(ManifestInvariant.CompareLogicalPath);

    private static readonly StableReader.StableReadRequest StableHashRequest = new(
        CaptureContent: false,
        ForceWeakIdentity: false,
        QuietWindowMilliseconds: 0,
        MaximumCapturedBytes: 0,
        Probe: null);

    private readonly StableReader.StableFileReader stableReader;
    private readonly Func<DateTimeOffset> clock;
    private readonly Func<Guid> datasetIdFactory;
    private readonly Action<RepresentativeDatasetHashObservation>? afterStableHash;
    private readonly RepresentativeCaptureDependencies captureDependencies;
    private readonly Func<string, IndexWorkerAttemptSettingsHandoff>? routeSettingsProvider;
    private readonly StableReader.MetaYamlAdapter metaAdapter = new();
    private readonly IndexWorkerDocumentRangeV4Executor v4Executor =
        new(new SemaphoreSlim(1, 1));

    public RepresentativeDatasetPreparer()
        : this(
            new StableReader.StableFileReader(),
            () => DateTimeOffset.UtcNow,
            Guid.NewGuid,
            afterStableHash: null,
            captureDependencies: null,
            routeSettingsProvider: LoadProductionRouteSettings)
    {
    }

    internal RepresentativeDatasetPreparer(
        StableReader.StableFileReader stableReader,
        Func<DateTimeOffset> clock,
        Func<Guid> datasetIdFactory,
        Action<RepresentativeDatasetHashObservation>? afterStableHash,
        RepresentativeCaptureDependencies? captureDependencies = null,
        Func<string, IndexWorkerAttemptSettingsHandoff>? routeSettingsProvider = null)
    {
        this.stableReader = stableReader ?? throw new ArgumentNullException(nameof(stableReader));
        this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
        this.datasetIdFactory = datasetIdFactory ??
            throw new ArgumentNullException(nameof(datasetIdFactory));
        this.afterStableHash = afterStableHash;
        this.captureDependencies = captureDependencies ??
            RepresentativeCaptureDependencies.Production;
        this.routeSettingsProvider = routeSettingsProvider;
    }

    private static IndexWorkerAttemptSettingsHandoff LoadProductionRouteSettings(
        string projectRoot)
    {
        var servicePaths = ProjectServicePaths.Production(projectRoot);
        var configuration = new ExternalControlStore(servicePaths).ReadConfiguration();
        return new IndexWorkerAttemptSettingsStore(servicePaths)
            .LoadOrDefault(configuration.ProjectId);
    }

    public Task<RepresentativeDatasetPrepareResult> PrepareAsync(
        RepresentativeDatasetPrepareOptions options,
        CancellationToken cancellationToken) =>
        PrepareAsync(
            options,
            cancellationToken,
            new RepresentativeCaptureCancellationState(captureDependencies.Clock));

    internal async Task<RepresentativeDatasetPrepareResult> PrepareAsync(
        RepresentativeDatasetPrepareOptions options,
        CancellationToken cancellationToken,
        RepresentativeCaptureCancellationState cancellation)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(cancellation);
        var paths = new RepresentativeDatasetPaths(
            options.ProjectRoot,
            options.OutputDirectory);
        var phaseTimer = new RepresentativeCapturePhaseTimer(captureDependencies.Clock);
        var normalizedRoots = NormalizeRoots(options.LogicalRoots);
        var normalizedExcludes = NormalizeExcludes(options.Excludes);
        var roots = ProductionSourceRootResolver.Resolve(paths.ProjectRoot, normalizedRoots);
        var manifestScope = ManifestInvariant.NormalizeScope(new ManifestScopeDescriptor(
            new string('0', 64),
            roots.Select(value => value.Scope).ToArray()));
        ValidateSourceRoots(paths.ProjectRoot, roots);
        var scope = CreateScope(normalizedRoots, normalizedExcludes);
        var datasetId = FormatDatasetId(datasetIdFactory());
        RepresentativeCaptureSession? capture = null;
        IndexWorkerAttemptSettingsHandoff? routeSettings = null;

        try
        {
            paths.ValidateStart();
            if (routeSettingsProvider != null)
            {
                IntegratedDatasetRouteEvidence.AssertVacant(paths);
            }
            capture = new RepresentativeCaptureSession(
                scope.ScopeSha256,
                captureDependencies.EvidenceSinkFactory(paths),
                captureDependencies,
                phaseTimer);
            capture.ThrowIfCancellationRequested(cancellationToken, cancellation);
            paths.Begin();
            routeSettings = routeSettingsProvider?.Invoke(paths.ProjectRoot);
            routeSettings?.Validate();
            if (routeSettings != null)
            {
                ProjectionRouteEvidenceSettingsBinding.RequireAutomatic(routeSettings);
            }
            var pinnedRouteSettings = routeSettings == null
                ? null
                : IndexWorkerV4PinnedSettings.FromHandoff(routeSettings);
            var routeRecords = routeSettings == null
                ? null
                : new List<RebuildProjectionRecordRouteEvidence>();
            var telemetry = new TelemetryBuilder(capture);
            var matcher = new ProductionExcludeMatcher(normalizedExcludes);
            var preInventoryPath = Path.Combine(paths.WorkDirectory, "pre-inventory.jsonl");
            BoundedExternalJsonlSorter.Sort(
                ObserveInventory(
                    ProductionManifestScanner.Enumerate(
                        roots,
                        matcher,
                        cancellationToken,
                        continueOnInvalidMeta: true,
                        readObserver: telemetry.AddInventoryRead),
                    value => telemetry.AddLegacyMetaInventoryBytes(
                        value.MetaFingerprint?.Length ?? 0)),
                preInventoryPath,
                Path.Combine(paths.WorkDirectory, "pre-sort"),
                SortOptions,
                ManifestInvariant.PathComparer,
                value => ManifestInvariant.ValidateRecord(value, manifestScope),
                ManifestInvariant.ValidateUniquePath);
            var preInventorySha256 = BoundedExternalJsonlSorter.ComputeSha256(
                preInventoryPath);
            MoveTo(capture, "stable_capture");

            var recordsPath = Path.Combine(paths.StagingDirectory, RecordsFileName);
            var identityJournalPath = Path.Combine(paths.WorkDirectory, "identity-journal.jsonl");
            var aggregate = new AggregateBuilder();
            using (var recordsWriter = new BoundedJsonlWriter<RepresentativeDatasetRecord>(
                recordsPath,
                MaximumRecordBytes))
            using (var journalWriter =
                new BoundedJsonlWriter<RepresentativeDatasetIdentityJournalRecord>(
                    identityJournalPath,
                    MaximumRecordBytes))
            {
                foreach (var inventoryRecord in BoundedExternalJsonlSorter.Read<ManifestRecord>(
                    preInventoryPath,
                    MaximumRecordBytes))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var captured = await CaptureRecordAsync(
                        inventoryRecord,
                        roots,
                        telemetry,
                        capture,
                        cancellation,
                        cancellationToken,
                        pinnedRouteSettings).ConfigureAwait(false);
                    recordsWriter.Write(captured.Record);
                    journalWriter.Write(captured.Identity);
                    if (captured.RouteDecision != null)
                    {
                        routeRecords!.Add(captured.RouteDecision);
                    }
                    aggregate.Add(captured.Record);
                    capture.AddProcessedRecord();
                }
            }
            MoveTo(capture, "post_inventory");

            var postInventoryPath = Path.Combine(paths.WorkDirectory, "post-inventory.jsonl");
            BoundedExternalJsonlSorter.Sort(
                ObserveInventory(
                    ProductionManifestScanner.Enumerate(
                        roots,
                        matcher,
                        cancellationToken,
                        continueOnInvalidMeta: true,
                        readObserver: telemetry.AddInventoryRead),
                    value => telemetry.AddLegacyMetaInventoryBytes(
                        value.MetaFingerprint?.Length ?? 0)),
                postInventoryPath,
                Path.Combine(paths.WorkDirectory, "post-sort"),
                SortOptions,
                ManifestInvariant.PathComparer,
                value => ManifestInvariant.ValidateRecord(value, manifestScope),
                ManifestInvariant.ValidateUniquePath);
            var postInventorySha256 = BoundedExternalJsonlSorter.ComputeSha256(
                postInventoryPath);
            if (!FilesEqual(preInventoryPath, postInventoryPath))
            {
                throw new ProjectServiceContractException(
                    "representative_dataset_inventory_drift",
                    "The source inventory changed during representative dataset capture.");
            }

            MoveTo(capture, "identity_revalidation");
            ValidateFinalIdentities(
                identityJournalPath,
                roots,
                telemetry,
                capture,
                cancellation,
                cancellationToken);
            capture.ThrowIfCancellationRequested(cancellationToken, cancellation);
            MoveTo(capture, "manifest_finalize");
            paths.RemoveWorkDirectory();

            var aggregateValue = aggregate.Build();
            var recordsInfo = new FileInfo(recordsPath);
            recordsInfo.Refresh();
            var manifest = new RepresentativeDatasetManifest(
                Schema,
                SchemaVersion: 1,
                datasetId,
                FormatUtc(clock()),
                scope,
                new RepresentativeDatasetIntegrity(
                    RecordsFileName,
                    recordsInfo.Length,
                    BoundedExternalJsonlSorter.ComputeSha256(recordsPath),
                    preInventorySha256,
                    postInventorySha256,
                    StrongIdentityRequired: true,
                    AllRecordsRevalidated: true),
                aggregateValue,
                telemetry.Build(capture.GetElapsedMilliseconds()));
            ValidateManifest(manifest);
            var manifestPath = Path.Combine(paths.StagingDirectory, ManifestFileName);
            WriteManifest(manifestPath, manifest);
            var manifestSha256 = BoundedExternalJsonlSorter.ComputeSha256(manifestPath);
            RebuildProjectionRouteEvidence? routeEvidence = null;
            if (routeSettings != null)
            {
                routeEvidence = new RebuildProjectionRouteEvidence(
                    RebuildProjectionRouteEvidence.ExpectedSchema,
                    manifest.Integrity.RecordsSha256,
                    routeSettings.SettingsConfigurationHash,
                    routeSettings.EffectiveProfileConfigurationHash,
                    routeSettings.Mode,
                    routeRecords!);
                routeEvidence.Validate(manifest.Integrity.RecordsSha256, routeSettings);
                var finalSettings = routeSettingsProvider!(paths.ProjectRoot);
                finalSettings.Validate();
                ProjectionRouteEvidenceSettingsBinding.RequireUnchanged(
                    routeSettings, finalSettings);
            }
            capture.ThrowIfCancellationRequested(cancellationToken, cancellation);
            captureDependencies.BeforePhaseTransition?.Invoke("atomic_publish");
            capture.ThrowIfCancellationRequested(cancellationToken, cancellation);
            capture.MoveTo("atomic_publish");
            capture.ThrowIfCancellationRequested(cancellationToken, cancellation);
            captureDependencies.BeforePublish?.Invoke();
            capture.ThrowIfCancellationRequested(cancellationToken, cancellation);
            if (routeEvidence != null)
            {
                IntegratedDatasetRouteEvidence.AssertVacant(paths);
            }
            paths.Publish();
            captureDependencies.AfterDatasetPublish?.Invoke();
            capture.MarkDatasetPublished(datasetId, manifestSha256);
            if (routeEvidence != null)
            {
                _ = capture.CompleteSuccess(result =>
                    IntegratedDatasetRouteEvidence.Publish(
                        paths,
                        routeSettings!,
                        routeEvidence,
                        manifestSha256,
                        result,
                        cancellationToken));
            }
            else
            {
                capture.ThrowIfCancellationRequested(cancellationToken, cancellation);
                _ = capture.CompleteSuccess();
            }
            return new RepresentativeDatasetPrepareResult(manifest, manifestSha256);
        }
        catch (Exception exception)
        {
            if (capture == null)
            {
                ExceptionDispatchInfo.Capture(exception).Throw();
            }

            var cancelled = exception is OperationCanceledException ||
                cancellationToken.IsCancellationRequested;
            try
            {
                if (!capture!.IsTerminal && cancelled)
                {
                    try
                    {
                        capture.ThrowIfCancellationRequested(cancellationToken, cancellation);
                    }
                    catch (OperationCanceledException)
                    {
                    }
                }

                if (!capture.IsTerminal)
                {
                    capture.BeginCleanup(completedCurrentPhase: paths.Published);
                }

                captureDependencies.BeforeCleanup?.Invoke();
                if (routeSettings != null)
                {
                    IntegratedDatasetRouteEvidence.RemovePublished(paths);
                    paths.RollbackPublished();
                }
                paths.Cleanup();
            }
            catch (Exception cleanupException)
            {
                TryCompleteBlocked(
                    capture!,
                    "representative_dataset_cleanup_failed",
                    "cleanup_failed",
                    cleanupCompleted: false);
                throw new ProjectServiceContractException(
                    "representative_dataset_cleanup_failed",
                    "Representative dataset staging cleanup failed.",
                    new AggregateException(exception, cleanupException));
            }

            if (!capture!.IsTerminal)
            {
                if (cancelled)
                {
                    _ = capture.CompleteCancelled();
                }
                else
                {
                    var reason = exception is ProjectServiceContractException contract
                        ? contract.Code
                        : "unexpected_failure";
                    _ = capture.CompleteBlocked(
                        reason,
                        paths.Published ? "failed_preserved" : "none");
                }
            }

            ExceptionDispatchInfo.Capture(exception).Throw();
            throw;
        }
        finally
        {
            capture?.Dispose();
        }

        void MoveTo(RepresentativeCaptureSession session, string phase)
        {
            captureDependencies.BeforePhaseTransition?.Invoke(phase);
            session.MoveTo(phase);
        }
    }

    private static void TryCompleteBlocked(
        RepresentativeCaptureSession capture,
        string reason,
        string detail,
        bool cleanupCompleted)
    {
        try
        {
            if (!capture.IsTerminal)
            {
                _ = capture.CompleteBlocked(reason, detail, cleanupCompleted);
            }
        }
        catch
        {
            // The cleanup failure remains authoritative.
        }
    }

    private async Task<CapturedRecord> CaptureRecordAsync(
        ManifestRecord record,
        IReadOnlyList<ProductionSourceRoot> roots,
        TelemetryBuilder telemetry,
        RepresentativeCaptureSession capture,
        RepresentativeCaptureCancellationState cancellation,
        CancellationToken cancellationToken,
        IndexWorkerV4PinnedSettings? pinnedRouteSettings)
    {
        StableReader.FileSeal? source = null;
        StableReader.FileSeal? meta = null;
        StableReader.StableReadResult? sourceRead = null;
        StableReader.StableReadResult? metaRead = null;
        if (pinnedRouteSettings != null && record.State == ManifestRecordState.Indexed &&
            (record.SourceFingerprint == null || record.MetaFingerprint == null ||
             record.Guid == null))
        {
            throw RebuildProjectionRouteEvidence.Invalid(
                "An indexed record is missing its source or meta identity.");
        }
        var routeClass = pinnedRouteSettings == null ||
            record.State != ManifestRecordState.Indexed
            ? (ProjectionRouteEvidenceRecordClass?)null
            : ProjectionRouteEvidenceCandidatePredicate.Classify(
                new RepresentativeDatasetRecord(
                    record.LogicalPath,
                    record.ScopeRoot,
                    record.State,
                    record.ResourceClass == "yaml_candidate"
                        ? "unity_yaml_v1" : "opaque_identity_v1",
                    record.ResourceClass,
                    record.Guid,
                    new RepresentativeDatasetContentLock(
                        record.SourceFingerprint!.Length, new string('0', 64)),
                    new RepresentativeDatasetContentLock(
                        record.MetaFingerprint!.Length, new string('0', 64))),
                pinnedRouteSettings);
        var prefixDependent = routeClass ==
            ProjectionRouteEvidenceRecordClass.PrefixDependentYaml;
        if (record.MetaFingerprint != null)
        {
            var metaPath = ResolvePhysicalPath(record, roots, ".meta");
            metaRead = await ReadStableAsync(
                record,
                metaPath,
                "meta",
                record.MetaFingerprint,
                telemetry,
                capture,
                cancellation,
                cancellationToken,
                captureContent: prefixDependent).ConfigureAwait(false);
            meta = metaRead.Seal;
        }

        if (record.SourceFingerprint != null)
        {
            var sourcePath = ResolvePhysicalPath(record, roots);
            sourceRead = await ReadStableAsync(
                record,
                sourcePath,
                "source",
                record.SourceFingerprint,
                telemetry,
                capture,
                cancellation,
                cancellationToken,
                maximumPrefixBytes: prefixDependent
                    ? ProjectionRouteEvidenceCandidatePredicate.MaximumPrefixBytes
                    : 0).ConfigureAwait(false);
            source = sourceRead.Seal;
        }

        if (record.SourceFingerprint != null && record.MetaFingerprint != null)
        {
            captureDependencies.BeforeContentStream?.Invoke("meta_revalidation");
            capture.ThrowIfCancellationRequested(cancellationToken, cancellation);
            var validation = await stableReader.ValidateSealAsync(
                meta ?? throw new InvalidOperationException("Indexed meta seal is missing."),
                cancellationToken).ConfigureAwait(false);
            if (!validation.Success)
            {
                ThrowStableFailure("meta_revalidation", validation.Outcome);
            }

            telemetry.AddMetaValidation(validation);
        }

        var providerKind = record.ResourceClass == "yaml_candidate"
            ? "unity_yaml_v1"
            : "opaque_identity_v1";
        var capturedRecord = new RepresentativeDatasetRecord(
            record.LogicalPath,
            record.ScopeRoot,
            record.State,
            providerKind,
            record.ResourceClass,
            record.Guid,
            ToContentLock(source),
            ToContentLock(meta),
            record.FailureCode);
        RebuildProjectionRecordRouteEvidence? routeDecision = null;
        if (routeClass != null)
        {
            var routeOwner = routeClass == ProjectionRouteEvidenceRecordClass.IdentityOnly
                ? IndexWorkerProductionRouteOwners.IdentityOnly
                : IndexWorkerProductionRouteOwners.OrdinaryYaml;
            var prefixAdmission = RebuildProjectionPrefixAdmission.NotApplicable;
            if (prefixDependent)
            {
                if (metaRead?.Content == null || sourceRead == null ||
                    source == null || meta == null || record.Guid == null)
                {
                    throw RebuildProjectionRouteEvidence.Invalid(
                        "A prefix-dependent capture is missing stable source or meta evidence.");
                }
                var parsed = metaAdapter.Parse(metaRead.Content);
                if (!parsed.Success || parsed.Identity == null ||
                    !string.Equals(parsed.Identity.Guid, record.Guid,
                        StringComparison.Ordinal))
                {
                    throw new ProjectServiceContractException(
                        "projection_route_evidence_guid_mismatch",
                        "The stable meta GUID differs from the Dataset record.");
                }
                var route = v4Executor.SelectRoute(
                    record.LogicalPath,
                    source.Signature,
                    meta.Signature,
                    pinnedRouteSettings!,
                    sourceRead.Prefix);
                if (!route.ParallelAttemptAdmitted)
                {
                    throw new ProjectServiceContractException(
                        "projection_route_evidence_v4_not_admitted",
                        "A prefix-dependent YAML candidate was not admitted by the production route.");
                }
                routeOwner = IndexWorkerProductionRouteOwners.LargeYamlV4;
                prefixAdmission = RebuildProjectionPrefixAdmission.Admitted;
            }
            routeDecision = new RebuildProjectionRecordRouteEvidence(
                RebuildProjectionRouteEvidence.ComputeRecordBindingSha256(capturedRecord),
                routeOwner,
                prefixAdmission);
        }
        return new CapturedRecord(
            capturedRecord,
            new RepresentativeDatasetIdentityJournalRecord(
                record.LogicalPath,
                record.ScopeRoot,
                source?.Signature,
                meta?.Signature),
            routeDecision);
    }

    private async Task<StableReader.StableReadResult> ReadStableAsync(
        ManifestRecord record,
        string path,
        string contentKind,
        ManifestFileFingerprint expected,
        TelemetryBuilder telemetry,
        RepresentativeCaptureSession capture,
        RepresentativeCaptureCancellationState cancellation,
        CancellationToken cancellationToken,
        bool captureContent = false,
        int maximumPrefixBytes = 0)
    {
        captureDependencies.BeforeContentStream?.Invoke(contentKind);
        capture.ThrowIfCancellationRequested(cancellationToken, cancellation);
        var result = await stableReader.ReadAsync(
            path,
            StableHashRequest with
            {
                CaptureContent = captureContent,
                MaximumCapturedBytes = captureContent ? 4 * 1024 * 1024 : 0,
                MaximumPrefixBytes = maximumPrefixBytes
            },
            cancellationToken).ConfigureAwait(false);
        var seal = result.Seal;
        if (!result.Success || seal == null)
        {
            ThrowStableFailure(contentKind, result.Outcome);
        }

        if (seal.Signature.Strength != StableReader.FileIdentityStrength.Strong)
        {
            throw new ProjectServiceContractException(
                "representative_dataset_strong_identity_required",
                "Representative dataset capture requires a strong file identity.");
        }

        if (seal.Length != expected.Length)
        {
            throw new ProjectServiceContractException(
                "representative_dataset_inventory_drift",
                "A captured file length differs from the pre-capture inventory.");
        }

        if (contentKind == "source")
        {
            telemetry.AddSourceHash(result);
        }
        else
        {
            telemetry.AddMetaHash(result);
        }

        afterStableHash?.Invoke(
            new RepresentativeDatasetHashObservation(record.LogicalPath, contentKind));
        cancellationToken.ThrowIfCancellationRequested();
        return result;
    }

    private static void ValidateFinalIdentities(
        string journalPath,
        IReadOnlyList<ProductionSourceRoot> roots,
        TelemetryBuilder telemetry,
        RepresentativeCaptureSession capture,
        RepresentativeCaptureCancellationState cancellation,
        CancellationToken cancellationToken)
    {
        foreach (var record in
            BoundedExternalJsonlSorter.Read<RepresentativeDatasetIdentityJournalRecord>(
                journalPath,
                MaximumRecordBytes))
        {
            capture.ThrowIfCancellationRequested(cancellationToken, cancellation);
            var logicalRecord = new ManifestRecord(
                record.LogicalPath,
                record.ScopeRoot,
                Guid: null,
                ResourceClass: "opaque",
                State: ManifestRecordState.MissingMeta,
                SourceFingerprint: null,
                MetaFingerprint: null);
            var sourcePath = ResolvePhysicalPath(logicalRecord, roots);
            if (record.Source != null)
            {
                ValidateCurrentIdentity(sourcePath, record.Source);
                telemetry.AddFinalIdentityCheck();
            }

            if (record.Meta != null)
            {
                ValidateCurrentIdentity(
                    ResolvePhysicalPath(logicalRecord, roots, ".meta"),
                    record.Meta);
                telemetry.AddFinalIdentityCheck();
            }
        }
    }

    private static void ValidateCurrentIdentity(
        string path,
        StableReader.FileSignature expected)
    {
        if (expected.Strength != StableReader.FileIdentityStrength.Strong)
        {
            throw new ProjectServiceContractException(
                "representative_dataset_strong_identity_required",
                "The final identity journal contains a weak file identity.");
        }

        try
        {
            var current = StableReader.WindowsFileIdentity.CapturePath(path);
            if (!expected.EquivalentTo(current))
            {
                throw new ProjectServiceContractException(
                    "representative_dataset_identity_drift",
                    "A captured path no longer resolves to its sealed file identity.");
            }
        }
        catch (ProjectServiceContractException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or
            StableReader.WeakIdentityUnavailableException)
        {
            throw new ProjectServiceContractException(
                "representative_dataset_identity_drift",
                "A captured path could not be revalidated by strong identity.",
                exception);
        }
    }

    private static RepresentativeDatasetContentLock? ToContentLock(
        StableReader.FileSeal? seal)
    {
        return seal == null
            ? null
            : new RepresentativeDatasetContentLock(seal.Length, seal.Sha256);
    }

    private static IEnumerable<ManifestRecord> ObserveInventory(
        IEnumerable<ManifestRecord> source,
        Action<ManifestRecord> observe)
    {
        foreach (var record in source)
        {
            observe(record);
            yield return record;
        }
    }

    private static IReadOnlyList<string> NormalizeRoots(IReadOnlyList<string> roots)
    {
        ArgumentNullException.ThrowIfNull(roots);
        if (roots.Count is < 1 or > 256)
        {
            throw new ProjectServiceContractException(
                "representative_dataset_root_count_invalid",
                "Representative dataset scope requires between 1 and 256 roots.");
        }

        var normalized = roots.Select(value =>
        {
            var root = LogicalPath.NormalizeRoot(value);
            if (value.Length > 512 || !string.Equals(root, value, StringComparison.Ordinal))
            {
                throw new ProjectServiceContractException(
                    "representative_dataset_root_noncanonical",
                    "Representative dataset roots must be canonical Unity logical paths.");
            }

            return root;
        }).OrderBy(value => value, LogicalPathComparer).ToArray();
        for (var index = 1; index < normalized.Length; index++)
        {
            if (ManifestInvariant.PathsEqual(normalized[index - 1], normalized[index]) ||
                ManifestInvariant.IsUnder(normalized[index], normalized[index - 1]))
            {
                throw new ProjectServiceContractException(
                    "representative_dataset_roots_overlap",
                    "Representative dataset roots must be duplicate-free and non-overlapping.");
            }
        }

        return normalized;
    }

    private static IReadOnlyList<string> NormalizeExcludes(IReadOnlyList<string> excludes)
    {
        ArgumentNullException.ThrowIfNull(excludes);
        if (excludes.Count > 1024)
        {
            throw new ProjectServiceContractException(
                "representative_dataset_exclude_count_invalid",
                "Representative dataset scope accepts at most 1024 excludes.");
        }

        var normalized = excludes.Select(value =>
        {
            var exclude = LogicalPath.NormalizeRelative(value);
            if (value.Length > 512 || value.Length == 0 || value[0] == '/' ||
                value.Contains('\\') || value.Contains(':') || value.Contains('\0') ||
                !string.Equals(exclude, value, StringComparison.Ordinal))
            {
                throw new ProjectServiceContractException(
                    "representative_dataset_exclude_noncanonical",
                    "Representative dataset excludes must be canonical project-relative rules.");
            }

            return exclude;
        }).OrderBy(value => value, StringComparer.Ordinal).ToArray();
        for (var index = 1; index < normalized.Length; index++)
        {
            if (string.Equals(normalized[index - 1], normalized[index], StringComparison.Ordinal))
            {
                throw new ProjectServiceContractException(
                    "representative_dataset_exclude_duplicate",
                    "Representative dataset excludes must be duplicate-free.");
            }
        }

        return normalized;
    }

    private static RepresentativeDatasetScope CreateScope(
        IReadOnlyList<string> roots,
        IReadOnlyList<string> excludes)
    {
        var projection = new RepresentativeDatasetScopeProjection(
            roots,
            excludes,
            ResourceClassPolicy,
            ProviderMapping);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(
            projection,
            ProjectServiceJson.CanonicalOptions);
        return new RepresentativeDatasetScope(
            roots,
            excludes,
            ResourceClassPolicy,
            ProviderMapping,
            Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant());
    }

    private static void ValidateSourceRoots(
        string projectRoot,
        IReadOnlyList<ProductionSourceRoot> roots)
    {
        var project = Path.GetFullPath(projectRoot).TrimEnd('\\', '/');
        foreach (var root in roots)
        {
            var physical = Path.GetFullPath(root.Binding.PhysicalRoot).TrimEnd('\\', '/');
            if (!IsWithin(physical, project))
            {
                throw new ProjectServiceContractException(
                    "representative_dataset_source_outside_project",
                    "Representative dataset sources must remain inside the selected project.");
            }

            var required = root.Scope.Kind switch
            {
                ManifestRootKind.Assets => Path.Combine(project, "Assets"),
                ManifestRootKind.EmbeddedPackage or ManifestRootKind.LocalPackage =>
                    Path.Combine(project, "Packages"),
                ManifestRootKind.RegistryPackage => Path.Combine(project, "Library", "PackageCache"),
                _ => throw new ArgumentOutOfRangeException(nameof(roots))
            };
            if (!IsWithinOrEqual(physical, required))
            {
                throw new ProjectServiceContractException(
                    "representative_dataset_source_kind_mismatch",
                    "A source root does not match its declared Unity root kind.");
            }

            RequireNoReparsePath(physical, project);
        }
    }

    private static string ResolvePhysicalPath(
        ManifestRecord record,
        IReadOnlyList<ProductionSourceRoot> roots,
        string suffix = "")
    {
        var root = roots.Single(value =>
            ManifestInvariant.PathsEqual(value.Scope.LogicalRoot, record.ScopeRoot));
        var relative = record.LogicalPath[(root.Scope.LogicalRoot.Length + 1)..]
            .Replace('/', Path.DirectorySeparatorChar);
        var physicalRoot = Path.GetFullPath(root.Binding.PhysicalRoot).TrimEnd('\\', '/');
        var path = Path.GetFullPath(Path.Combine(physicalRoot, relative) + suffix);
        if (!IsWithin(path, physicalRoot))
        {
            throw new ProjectServiceContractException(
                "representative_dataset_source_escape",
                "A logical resource path escaped its source root.");
        }

        RequireNoReparsePath(path, physicalRoot);
        return path;
    }

    private static void RequireNoReparsePath(string path, string? root)
    {
        if (root == null)
        {
            return;
        }

        var fullRoot = Path.GetFullPath(root).TrimEnd('\\', '/');
        var fullPath = Path.GetFullPath(path);
        if (!IsWithinOrEqual(fullPath, fullRoot))
        {
            throw new ProjectServiceContractException(
                "representative_dataset_source_escape",
                "A source path escaped its validated root.");
        }

        var current = fullRoot;
        RequireNotReparse(current);
        var relative = Path.GetRelativePath(fullRoot, fullPath);
        foreach (var segment in relative.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if (File.Exists(current) || Directory.Exists(current))
            {
                RequireNotReparse(current);
            }
        }
    }

    private static void RequireNotReparse(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
        {
            throw new ProjectServiceContractException(
                "source_reparse_boundary",
                "Representative dataset source scope contains a reparse point.");
        }
    }

    private static bool FilesEqual(string leftPath, string rightPath)
    {
        var leftInfo = new FileInfo(leftPath);
        var rightInfo = new FileInfo(rightPath);
        if (leftInfo.Length != rightInfo.Length)
        {
            return false;
        }

        var leftBuffer = ArrayPool<byte>.Shared.Rent(64 * 1024);
        var rightBuffer = ArrayPool<byte>.Shared.Rent(64 * 1024);
        try
        {
            using var left = new FileStream(
                leftPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                leftBuffer.Length,
                FileOptions.SequentialScan);
            using var right = new FileStream(
                rightPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                rightBuffer.Length,
                FileOptions.SequentialScan);
            while (true)
            {
                var leftCount = left.Read(leftBuffer, 0, leftBuffer.Length);
                var rightCount = right.Read(rightBuffer, 0, rightBuffer.Length);
                if (leftCount != rightCount)
                {
                    return false;
                }

                if (leftCount == 0)
                {
                    return true;
                }

                if (!leftBuffer.AsSpan(0, leftCount).SequenceEqual(
                    rightBuffer.AsSpan(0, rightCount)))
                {
                    return false;
                }
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(leftBuffer, clearArray: true);
            ArrayPool<byte>.Shared.Return(rightBuffer, clearArray: true);
        }
    }

    private static void WriteManifest(string path, RepresentativeDatasetManifest manifest)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(
            manifest,
            ProjectServiceJson.CanonicalOptions);
        using var stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            16 * 1024,
            FileOptions.SequentialScan);
        stream.Write(bytes);
        stream.WriteByte((byte)'\n');
        stream.Flush(flushToDisk: true);
    }

    private static void ValidateManifest(RepresentativeDatasetManifest manifest)
    {
        var aggregate = manifest.Aggregate;
        if (manifest.Schema != Schema || manifest.SchemaVersion != 1 ||
            manifest.Scope.ResourceClassPolicy != ResourceClassPolicy ||
            manifest.Scope.ProviderMapping != ProviderMapping ||
            manifest.Integrity.RecordsFile != RecordsFileName ||
            !manifest.Integrity.StrongIdentityRequired ||
            !manifest.Integrity.AllRecordsRevalidated ||
            manifest.Integrity.PreInventorySha256 != manifest.Integrity.PostInventorySha256 ||
            aggregate.RecordCount != checked(
                aggregate.ResourceCount + aggregate.MissingMetaCount +
                aggregate.OrphanMetaCount + aggregate.InvalidMetaCount))
        {
            throw new ProjectServiceContractException(
                "representative_dataset_manifest_invalid",
                "Representative dataset descriptor invariants were not satisfied.");
        }

        var fileCount = aggregate.ProviderBuckets.Sum(value => value.FileCount);
        var sourceBytes = aggregate.ProviderBuckets.Sum(value => value.SourceBytes);
        var metaBytes = aggregate.ProviderBuckets.Sum(value => value.MetaBytes);
        var largest = aggregate.ProviderBuckets.Count == 0
            ? 0
            : aggregate.ProviderBuckets.Max(value => value.LargestSourceBytes);
        if (fileCount != aggregate.ResourceCount || sourceBytes != aggregate.SourceBytes ||
            metaBytes != aggregate.MetaBytes || largest != aggregate.LargestSourceBytes)
        {
            throw new ProjectServiceContractException(
                "representative_dataset_aggregate_invalid",
                "Representative dataset Provider buckets do not match the aggregate.");
        }
    }

    [DoesNotReturn]
    private static void ThrowStableFailure(string contentKind, string outcome)
    {
        if (string.Equals(outcome, "cancelled", StringComparison.Ordinal))
        {
            throw new OperationCanceledException();
        }

        throw new ProjectServiceContractException(
            "representative_dataset_" + contentKind + "_" + outcome,
            "A stable representative dataset hash pass failed.");
    }

    private static string FormatDatasetId(Guid value)
    {
        var formatted = value.ToString("D", CultureInfo.InvariantCulture).ToLowerInvariant();
        if (formatted[14] != '4' || formatted[19] is not ('8' or '9' or 'a' or 'b'))
        {
            throw new ProjectServiceContractException(
                "representative_dataset_id_invalid",
                "Representative dataset identity must be UUID v4.");
        }

        return formatted;
    }

    private static string FormatUtc(DateTimeOffset value)
    {
        return value.ToUniversalTime().ToString(
            "yyyy-MM-dd'T'HH:mm:ss'Z'",
            CultureInfo.InvariantCulture);
    }

    private static bool IsWithin(string path, string root)
    {
        var fullPath = Path.GetFullPath(path).TrimEnd('\\', '/');
        var fullRoot = Path.GetFullPath(root).TrimEnd('\\', '/');
        return fullPath.StartsWith(
            fullRoot + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsWithinOrEqual(string path, string root)
    {
        var fullPath = Path.GetFullPath(path).TrimEnd('\\', '/');
        var fullRoot = Path.GetFullPath(root).TrimEnd('\\', '/');
        return string.Equals(fullPath, fullRoot, StringComparison.OrdinalIgnoreCase) ||
            IsWithin(fullPath, fullRoot);
    }

    private sealed record CapturedRecord(
        RepresentativeDatasetRecord Record,
        RepresentativeDatasetIdentityJournalRecord Identity,
        RebuildProjectionRecordRouteEvidence? RouteDecision);

    private sealed class AggregateBuilder
    {
        private readonly Dictionary<BucketKey, BucketValue> buckets = new();
        private long recordCount;
        private long resourceCount;
        private long missingMetaCount;
        private long orphanMetaCount;
        private long invalidMetaCount;
        private long sourceBytes;
        private long metaBytes;
        private long largestSourceBytes;

        public void Add(RepresentativeDatasetRecord record)
        {
            recordCount = checked(recordCount + 1);
            switch (record.State)
            {
                case ManifestRecordState.Indexed:
                    var source = record.Source ?? throw new InvalidOperationException(
                        "Indexed dataset record is missing a source lock.");
                    var meta = record.Meta ?? throw new InvalidOperationException(
                        "Indexed dataset record is missing a meta lock.");
                    resourceCount = checked(resourceCount + 1);
                    sourceBytes = checked(sourceBytes + source.Bytes);
                    metaBytes = checked(metaBytes + meta.Bytes);
                    largestSourceBytes = Math.Max(largestSourceBytes, source.Bytes);
                    var key = new BucketKey(record.ProviderKind, record.ResourceClass);
                    if (!buckets.TryGetValue(key, out var bucket))
                    {
                        bucket = new BucketValue();
                        buckets.Add(key, bucket);
                    }

                    bucket.Add(source.Bytes, meta.Bytes);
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
                    throw new ArgumentOutOfRangeException(nameof(record));
            }
        }

        public RepresentativeDatasetAggregate Build()
        {
            var values = buckets
                .OrderBy(value => value.Key.ProviderKind, StringComparer.Ordinal)
                .ThenBy(value => value.Key.ResourceClass, StringComparer.Ordinal)
                .Select(value => value.Value.Build(value.Key))
                .ToArray();
            return new RepresentativeDatasetAggregate(
                recordCount,
                resourceCount,
                missingMetaCount,
                orphanMetaCount,
                sourceBytes,
                metaBytes,
                largestSourceBytes,
                values,
                invalidMetaCount);
        }

        private sealed record BucketKey(string ProviderKind, string ResourceClass);

        private sealed class BucketValue
        {
            private long fileCount;
            private long sourceBytes;
            private long metaBytes;
            private long largestSourceBytes;

            public void Add(long source, long meta)
            {
                fileCount = checked(fileCount + 1);
                sourceBytes = checked(sourceBytes + source);
                metaBytes = checked(metaBytes + meta);
                largestSourceBytes = Math.Max(largestSourceBytes, source);
            }

            public RepresentativeDatasetProviderBucket Build(BucketKey key)
            {
                return new RepresentativeDatasetProviderBucket(
                    key.ProviderKind,
                    key.ResourceClass,
                    fileCount,
                    sourceBytes,
                    metaBytes,
                    largestSourceBytes);
            }
        }
    }

    private sealed class TelemetryBuilder
    {
        private readonly RepresentativeCaptureSession capture;
        private long sourceContentBytesRead;
        private long metaContentBytesRead;
        private long stableHashPassCount;
        private long finalIdentityCheckCount;

        public TelemetryBuilder(RepresentativeCaptureSession capture)
        {
            this.capture = capture ?? throw new ArgumentNullException(nameof(capture));
        }

        public void AddSourceHash(StableReader.StableReadResult result)
        {
            sourceContentBytesRead = checked(sourceContentBytesRead + result.BytesRead);
            stableHashPassCount = checked(stableHashPassCount + result.HashPasses);
            capture.AddSourceRead(result.BytesRead, result.HashPasses);
        }

        public void AddMetaHash(StableReader.StableReadResult result)
        {
            metaContentBytesRead = checked(metaContentBytesRead + result.BytesRead);
            stableHashPassCount = checked(stableHashPassCount + result.HashPasses);
            capture.AddMetaRead(result.BytesRead, result.HashPasses);
        }

        public void AddMetaValidation(StableReader.SealValidationResult result)
        {
            metaContentBytesRead = checked(metaContentBytesRead + result.BytesRead);
            stableHashPassCount = checked(stableHashPassCount + result.HashPasses);
            capture.AddMetaRead(result.BytesRead, result.HashPasses);
        }

        public void AddInventoryRead(ProductionManifestReadObservation observation)
        {
            if (observation.BytesRead < 0)
            {
                throw new InvalidDataException(
                    "Production manifest inventory reported a negative read count.");
            }

            switch (observation.ContentKind)
            {
                case "source":
                    capture.AddSourceInventoryBytes(observation.BytesRead);
                    break;
                case "meta":
                    capture.AddMetaInventoryBytes(observation.BytesRead);
                    break;
                default:
                    throw new InvalidDataException(
                        "Production manifest inventory reported an unknown content kind.");
            }
        }

        public void AddLegacyMetaInventoryBytes(long bytes)
        {
            metaContentBytesRead = checked(metaContentBytesRead + bytes);
        }

        public void AddFinalIdentityCheck()
        {
            finalIdentityCheckCount = checked(finalIdentityCheckCount + 1);
            capture.AddFinalIdentityCheck();
        }

        public RepresentativeDatasetTelemetry Build(long elapsedMilliseconds)
        {
            return new RepresentativeDatasetTelemetry(
                sourceContentBytesRead,
                metaContentBytesRead,
                stableHashPassCount,
                finalIdentityCheckCount,
                MaximumOpenStreams: 1,
                elapsedMilliseconds);
        }
    }
}

internal sealed class RepresentativeDatasetPaths
{
    private const string StagingPrefix = ".dataset.representative-staging-";
    private readonly RepresentativeProjectEntryPaths entryPaths;
    private readonly bool captureDirectoryExisted;
    private bool started;
    private bool published;

    public RepresentativeDatasetPaths(string projectRoot, string outputDirectory)
    {
        entryPaths = new RepresentativeProjectEntryPaths(projectRoot);
        ProjectRoot = entryPaths.ProjectRoot;
        OutputDirectory = entryPaths.AssertTemporaryPath(outputDirectory)
            .TrimEnd('\\', '/');
        if (!string.Equals(
                Path.GetFileName(OutputDirectory),
                "dataset",
                StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "representative_dataset_output_shape_invalid",
                "Representative dataset output must end in the canonical dataset directory.");
        }

        CaptureDirectory = Path.GetDirectoryName(OutputDirectory) ??
            throw new ProjectServiceContractException(
                "representative_dataset_output_shape_invalid",
                "Representative dataset output requires one capture directory.");
        var captureParent = Path.GetDirectoryName(CaptureDirectory)?.TrimEnd('\\', '/');
        if (!string.Equals(
                captureParent,
                entryPaths.ReportRoot.TrimEnd('\\', '/'),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ProjectServiceContractException(
                "representative_dataset_output_shape_invalid",
                "Representative dataset output must be <capture>/dataset below its report root.");
        }

        captureDirectoryExisted = Directory.Exists(CaptureDirectory);
        StagingDirectory = Path.Combine(
            CaptureDirectory,
            StagingPrefix + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture));
        WorkDirectory = Path.Combine(StagingDirectory, ".work");
    }

    public string ProjectRoot { get; }

    public string OutputDirectory { get; }

    public string CaptureDirectory { get; }

    public string StagingDirectory { get; }

    public string WorkDirectory { get; }

    public bool Published => published;

    public string AssertEvidencePath(string path, string description)
    {
        var fullPath = entryPaths.AssertTemporaryPath(path).TrimEnd('\\', '/');
        var captureRoot = Path.GetFullPath(CaptureDirectory).TrimEnd('\\', '/');
        if (!string.Equals(fullPath, captureRoot, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(
                Path.GetDirectoryName(fullPath)?.TrimEnd('\\', '/'),
                captureRoot,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ProjectServiceContractException(
                "representative_capture_evidence_path_invalid",
                description + " must be the capture directory or its direct child.");
        }

        return fullPath;
    }

    public void ValidateStart()
    {
        if (File.Exists(OutputDirectory) || Directory.Exists(OutputDirectory))
        {
            throw new ProjectServiceContractException(
                "representative_dataset_output_exists",
                "Representative dataset output already exists and cannot be replaced.");
        }

        if (File.Exists(CaptureDirectory))
        {
            throw new ProjectServiceContractException(
                "representative_dataset_capture_parent_invalid",
                "Representative dataset capture parent is not a directory.");
        }

        foreach (var evidenceName in new[] { "capture-status.json", "capture-result.json" })
        {
            var evidencePath = entryPaths.AssertTemporaryPath(
                Path.Combine(CaptureDirectory, evidenceName));
            if (File.Exists(evidencePath) || Directory.Exists(evidencePath))
            {
                throw new ProjectServiceContractException(
                    "representative_capture_evidence_exists",
                    "Representative capture evidence already exists and cannot be replaced.");
            }
        }
    }

    public void Begin()
    {
        if (File.Exists(OutputDirectory) || Directory.Exists(OutputDirectory))
        {
            throw new ProjectServiceContractException(
                "representative_dataset_output_exists",
                "Representative dataset output already exists and cannot be replaced.");
        }

        if (File.Exists(CaptureDirectory))
        {
            throw new ProjectServiceContractException(
                "representative_dataset_capture_parent_invalid",
                "Representative dataset capture parent is not a directory.");
        }

        Directory.CreateDirectory(CaptureDirectory);
        entryPaths.AssertTemporaryPath(CaptureDirectory);
        if (File.Exists(StagingDirectory) || Directory.Exists(StagingDirectory))
        {
            throw new ProjectServiceContractException(
                "representative_dataset_staging_exists",
                "Representative dataset staging already exists.");
        }

        Directory.CreateDirectory(StagingDirectory);
        entryPaths.AssertTemporaryPath(StagingDirectory);
        Directory.CreateDirectory(WorkDirectory);
        entryPaths.AssertTemporaryPath(WorkDirectory);
        started = true;
    }

    public void RemoveWorkDirectory()
    {
        if (Directory.Exists(WorkDirectory))
        {
            DeleteOwnedTree(WorkDirectory);
        }
    }

    public void Publish()
    {
        if (!started || published)
        {
            throw new InvalidOperationException("Representative dataset publication state is invalid.");
        }

        entryPaths.AssertTemporaryPath(StagingDirectory);
        entryPaths.AssertTemporaryPath(OutputDirectory);
        if (File.Exists(OutputDirectory) || Directory.Exists(OutputDirectory))
        {
            throw new ProjectServiceContractException(
                "representative_dataset_output_exists",
                "Representative dataset output appeared before publication.");
        }

        var entries = Directory.EnumerateFileSystemEntries(StagingDirectory)
            .Select(Path.GetFileName)
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();
        var expected = new[] { ManifestFileName, RecordsFileName }
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();
        if (!entries.SequenceEqual(expected, StringComparer.Ordinal))
        {
            throw new ProjectServiceContractException(
                "representative_dataset_publication_shape_invalid",
                "Representative dataset staging does not contain exactly two final files.");
        }

        Directory.Move(StagingDirectory, OutputDirectory);
        published = true;
    }

    public void Cleanup()
    {
        if (published)
        {
            return;
        }

        if (Directory.Exists(StagingDirectory))
        {
            DeleteOwnedTree(StagingDirectory);
        }

        if (!captureDirectoryExisted && Directory.Exists(CaptureDirectory) &&
            !Directory.EnumerateFileSystemEntries(CaptureDirectory).Any())
        {
            entryPaths.AssertTemporaryPath(CaptureDirectory);
            Directory.Delete(CaptureDirectory);
        }
    }

    public void RollbackPublished()
    {
        if (!published)
        {
            return;
        }

        entryPaths.AssertTemporaryPath(OutputDirectory);
        if (Directory.Exists(OutputDirectory))
        {
            DeleteOwnedTree(OutputDirectory);
        }
        published = false;
    }

    private void DeleteOwnedTree(string path)
    {
        entryPaths.AssertTemporaryPath(path);
        var pending = new Stack<string>();
        pending.Push(path);
        var directoryCount = 0;
        while (pending.Count != 0)
        {
            var directory = pending.Pop();
            entryPaths.AssertTemporaryPath(directory);
            if (++directoryCount > 4096)
            {
                throw new ProjectServiceContractException(
                    "representative_dataset_cleanup_tree_limit",
                    "Representative dataset staging exceeds the cleanup tree limit.");
            }

            foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
            {
                entryPaths.AssertTemporaryPath(entry);
                if ((File.GetAttributes(entry) & FileAttributes.ReparsePoint) != 0)
                {
                    throw new ProjectServiceContractException(
                        "representative_entry_reparse_boundary",
                        "Representative dataset staging contains a reparse point.");
                }

                if (Directory.Exists(entry))
                {
                    pending.Push(entry);
                }
            }
        }

        Directory.Delete(path, recursive: true);
    }

    private const string ManifestFileName = RepresentativeDatasetPreparer.ManifestFileName;
    private const string RecordsFileName = RepresentativeDatasetPreparer.RecordsFileName;
}
