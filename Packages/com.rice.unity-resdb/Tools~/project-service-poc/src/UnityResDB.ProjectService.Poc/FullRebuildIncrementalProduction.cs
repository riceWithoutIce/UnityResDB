using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Aggregator = Rice.UnityResDB.FactAggregator;
using StableReader = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal sealed record ImportQueueIncrementalIntentV1(
    string Schema,
    string ProjectId,
    string InstanceId,
    string ConfigHash,
    long Sequence,
    string ObservationSha256,
    string ParentGeneration,
    string SuccessorGeneration,
    string JobId);

internal sealed class ProductionImportQueueIncrementalSinkV2 :
    IImportQueueIncrementalSinkV2
{
    internal const string IntentSchema = "resdb-import-incremental-intent-v1";
    internal const string CleanupFailureDataKey =
        "resdb_incremental_candidate_cleanup_failure";
    internal const string FailureJobIdDataKey =
        "resdb_incremental_job_id";
    private const int MaximumEvidenceBytes = 256 * 1024;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly ProjectServicePaths paths;
    private readonly ExternalProjectConfiguration configuration;
    private readonly Aggregator.ImmutableGenerationPublisher publisher;
    private readonly ISourceEpochWorkerCandidateStorage candidateStorage;
    private readonly string root;
    private readonly string intentsRoot;
    private readonly string outcomesRoot;
    private readonly string lockPath;
    private readonly Task writerStartGate;
    private readonly Action? candidateCompletionPublished;

    public ProductionImportQueueIncrementalSinkV2(
        ProjectServicePaths paths,
        ExternalProjectConfiguration configuration,
        Aggregator.ImmutableGenerationPublisher publisher,
        ISourceEpochWorkerCandidateStorage? candidateStorage = null,
        Task? writerStartGate = null,
        Action? candidateCompletionPublished = null)
    {
        this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
        this.configuration = configuration ??
            throw new ArgumentNullException(nameof(configuration));
        this.publisher = publisher ?? throw new ArgumentNullException(nameof(publisher));
        this.candidateStorage = candidateStorage ?? new SourceEpochWorkerCandidateStorage();
        this.writerStartGate = writerStartGate ?? Task.CompletedTask;
        this.candidateCompletionPublished = candidateCompletionPublished;
        configuration.Validate(paths.ProjectRoot);
        root = Path.Combine(paths.RunRoot, "incremental-v2");
        intentsRoot = Path.Combine(root, "intents");
        outcomesRoot = Path.Combine(root, "outcomes");
        lockPath = Path.Combine(root, "incremental.lock");
        foreach (var owned in new[] { root, intentsRoot, outcomesRoot, lockPath })
            paths.AssertOwned(owned);
    }

    public async ValueTask<ImportQueueOutcomeEvidenceV2> AcceptAsync(
        ImportObservationV2 observation,
        string observationSha256,
        string baselineGeneration,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(observation);
        ExternalControlProtocol.RequireSha256(
            observationSha256, "import_queue.observation_sha256");
        Aggregator.GenerationControlDocument.RequireGeneration(baselineGeneration);
        ValidateObservationIdentity(observation);
        cancellationToken.ThrowIfCancellationRequested();
        PrepareRoots();

        using var sinkLock = AcquireLock();
        RequireCurrentBinding();
        var intent = ReadOrCreateIntent(
            observation, observationSha256, baselineGeneration);
        var workerPaths = new SourceEpochWorkerPaths(paths, intent.JobId);
        var outcomePath = OutcomePath(observation.Sequence);
        var active = publisher.ReadActive() ?? throw Invalid(
            "incremental_active_missing",
            "The v2 active generation disappeared before incremental acceptance.");
        if (active.CoverageSchema != Aggregator.AggregatorDatabase.MetaCoverageSchema)
            throw Invalid(
                "incremental_policy_drift",
                "The active generation no longer uses v2 meta coverage.");

        if (active.Generation == intent.SuccessorGeneration)
        {
            var recovered = RecoverPublishedOutcome(
                intent, observation, observationSha256, outcomePath);
            CleanupOwned(workerPaths);
            return recovered;
        }
        if (active.Generation != intent.ParentGeneration ||
            baselineGeneration != intent.ParentGeneration)
        {
            throw Invalid(
                "incremental_active_drift",
                "The active generation changed outside the authorized successor chain.");
        }
        if (File.Exists(outcomePath))
        {
            throw Invalid(
                "incremental_outcome_without_publication",
                "A durable incremental outcome exists without its active successor.");
        }

        try
        {
            if (Directory.Exists(workerPaths.CandidateRoot))
                CleanupOwned(workerPaths);
            candidateStorage.Prepare(paths, workerPaths);
            var candidate = await BuildCandidateAsync(
                intent,
                observation,
                active,
                workerPaths,
                cancellationToken).ConfigureAwait(false);
            var beforePublish = publisher.ReadActive();
            if (beforePublish?.Generation != intent.ParentGeneration ||
                beforePublish.LogicalContentSha256 != active.LogicalContentSha256)
            {
                throw Invalid(
                    "incremental_active_drift",
                    "The active generation changed before successor publication.");
            }

            var published = publisher.Publish(
                candidate,
                intent.SuccessorGeneration,
                cancellationToken);
            if (published.Generation != intent.SuccessorGeneration ||
                published.CoverageSchema != Aggregator.AggregatorDatabase.MetaCoverageSchema ||
                publisher.ReadActive()?.Generation != intent.SuccessorGeneration)
            {
                throw Invalid(
                    "incremental_publication_mismatch",
                    "The atomic successor publication did not become the active v2 generation.");
            }

            var evidence = WriteOrReadOutcome(
                intent, observation, observationSha256, outcomePath);
            CleanupOwned(workerPaths);
            return evidence;
        }
        catch (Exception exception)
        {
            exception.Data[FullRebuildImportQueueV2.FailureObservationSequenceDataKey] =
                observation.Sequence;
            exception.Data[FailureJobIdDataKey] = intent.JobId;
            try
            {
                CleanupOwned(workerPaths);
            }
            catch (Exception cleanupFailure)
            {
                exception.Data[CleanupFailureDataKey] = cleanupFailure;
            }
            throw;
        }
    }

    private async Task<Aggregator.AggregatorRunResult> BuildCandidateAsync(
        ImportQueueIncrementalIntentV1 intent,
        ImportObservationV2 observation,
        Aggregator.PublishedGeneration baseline,
        SourceEpochWorkerPaths workerPaths,
        CancellationToken cancellationToken)
    {
        var sourceRoots = ProductionSourceRootResolver.Resolve(
            paths.ProjectRoot, configuration);
        var excludes = new ProductionExcludeMatcher(configuration.Excludes);
        var affectedPaths = observation.Imported
            .Concat(observation.Deleted)
            .Concat(observation.Moved.SelectMany(move =>
                new[] { move.FromPath, move.ToPath }))
            .Select(ManifestInvariant.NormalizeResourcePath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();
        if (affectedPaths.Length == 0)
            throw Invalid(
                "incremental_observation_empty",
                "The queued observation contains no affected owning path.");

        var exclusionChanges = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var records = new Dictionary<string, ManifestRecord?>(
            StringComparer.OrdinalIgnoreCase);
        foreach (var logicalPath in affectedPaths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            exclusionChanges[logicalPath] = null;
            records[logicalPath] = ProductionManifestScanner.ObservePath(
                sourceRoots,
                excludes,
                logicalPath,
                cancellationToken,
                excludeMissingAndConflictedMeta: true,
                conflictedMetaObserver: path => exclusionChanges[path] = Aggregator.AggregatorDatabase.ConflictedMetaReason,
                policyExclusionObserver: (reason, path) => exclusionChanges[path] = reason);
        }

        var scope = new ManifestScopeDescriptor(
            configuration.ConfigurationHash,
            sourceRoots.Select(value => value.Scope).ToArray());
        var manifest = ReconcileManifestStore.Publish(
            paths,
            workerPaths.ManifestRoot,
            scope,
            records.Values.Where(value => value != null).Select(value => value!),
            IndexWorkerProcess.ManifestOptions);
        var plan = new ManifestReconcilePlan(
            ManifestReconcileMode.Targeted,
            new[] { ManifestReconcileReason.WatcherPaths },
            affectedPaths,
            Array.Empty<string>(),
            Array.Empty<string>());
        var attemptSettings = new IndexWorkerAttemptSettingsStore(paths)
            .LoadOrDefault(configuration.ProjectId);
        var executionProfile = ProductionIndexJob.ObserveExecutionProfile(paths);
        var request = new IndexWorkerRequest(
            IndexWorkerRequest.ExpectedSchema,
            intent.JobId,
            intent.SuccessorGeneration,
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
            sourceRoots.Select(value => value.Binding).ToArray(),
            attemptSettings,
            executionProfile,
            RequireCompleteCandidate: true)
        {
            WorkerLaunchId = Guid.NewGuid().ToString("D")
        };
        // This is an in-process route view, not a new Worker launch.
        request.Validate(paths, routeOnly: true);

        var limits = new Aggregator.AggregatorLimits(
            executionProfile.Limits.AggregatorChannelCapacity,
            executionProfile.Limits.MaximumOpenAttempts,
            new Aggregator.FactBatchLimits(
                executionProfile.Limits.MaximumFactCountPerBatch,
                executionProfile.Limits.MaximumFactBytesPerBatch),
            new Aggregator.TargetCatalogBatchLimits(
                executionProfile.Limits.MaximumTargetCatalogEntriesPerBatch,
                executionProfile.Limits.MaximumTargetCatalogBytesPerBatch));
        var resolver = new IndexWorkerSourceResolver(
            paths, manifest, request.SourceRoots);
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
        using var guard = new IndexWorkerResourceGuard(
            executionProfile.Limits,
            workerPaths.CandidateDatabasePath,
            cancellationToken);
        using var v4SessionGate = new SemaphoreSlim(1, 1);
        var v4Executor = new IndexWorkerDocumentRangeV4Executor(v4SessionGate);
        var v4Receipts = new IndexWorkerV4ReceiptStore(
            paths,
            new IndexWorkerPaths(paths, intent.JobId),
            IndexWorkerV4PinnedSettings.FromHandoff(attemptSettings),
            Path.Combine(workerPaths.CandidateRoot, "v4-attempts"));
        v4Receipts.PrepareForRun();

        await using var aggregator = new Aggregator.SingleWriterFactAggregator(
            workerPaths.CandidateDatabasePath,
            limits,
            new Aggregator.BaselineGenerationInput(
                baseline.DatabasePath,
                baseline.LogicalContentSha256,
                preserveUnchangedContributions: true),
            cancellationToken,
            writerStartGate: writerStartGate,
            coverageSchema: Aggregator.AggregatorDatabase.MetaCoverageSchema);
        metrics.AttachAggregator(aggregator);
        foreach (var logicalPath in affectedPaths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await aggregator.PublishAsync(new Aggregator.MetaPolicyExclusionChanged(
                logicalPath, exclusionChanges[logicalPath]), cancellationToken).ConfigureAwait(false);
            var record = records[logicalPath];
            if (record?.State != ManifestRecordState.Indexed)
            {
                await aggregator.PublishAsync(
                    new Aggregator.AssetContributionRemoved(logicalPath),
                    cancellationToken).ConfigureAwait(false);
            }
            else
            {
                _ = await IndexWorkerProcess.ExecuteProductionRouteAsync(
                    paths,
                    request,
                    resolver,
                    aggregator,
                    limits,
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
                    replaceExisting: true,
                    cancellationToken: cancellationToken,
                    deferLargeYaml: true).ConfigureAwait(false);
            }
        }

        await aggregator.PublishAsync(
            new Aggregator.CandidateCatalogCompletionRequested(
                TargetCatalogBatchCount: 0,
                TargetCatalogEntryCount: 0,
                SerializedTargetCatalogBytes: 0,
                MetaCoverage: new Aggregator.MetaCoverageEvidence(0, Array.Empty<string>(), false)
                {
                    UseStoredExclusionState = true
                }),
            cancellationToken).ConfigureAwait(false);
        candidateCompletionPublished?.Invoke();
        var candidate = await aggregator.CompleteAsync().ConfigureAwait(false);
        if (candidate.Database.CandidateStatus != "valid_complete" ||
            candidate.Database.CoverageSchema !=
                Aggregator.AggregatorDatabase.MetaCoverageSchema)
        {
            throw Invalid(
                "incremental_candidate_incomplete",
                "The affected-path successor did not produce a valid_complete v2 candidate.");
        }
        return candidate;
    }

    private ImportQueueIncrementalIntentV1 ReadOrCreateIntent(
        ImportObservationV2 observation,
        string observationSha256,
        string baselineGeneration)
    {
        var path = IntentPath(observation.Sequence);
        ImportQueueIncrementalIntentV1 intent;
        if (File.Exists(path))
        {
            intent = ReadCanonical<ImportQueueIncrementalIntentV1>(path);
        }
        else
        {
            intent = new ImportQueueIncrementalIntentV1(
                IntentSchema,
                configuration.ProjectId,
                configuration.InstanceId,
                configuration.ConfigurationHash,
                observation.Sequence,
                observationSha256,
                baselineGeneration,
                Guid.NewGuid().ToString("D"),
                "job-" + observationSha256[..24]);
            WriteNew(path, Serialize(intent));
        }

        if (intent.Schema != IntentSchema ||
            intent.ProjectId != configuration.ProjectId ||
            intent.InstanceId != configuration.InstanceId ||
            intent.ConfigHash != configuration.ConfigurationHash ||
            intent.Sequence != observation.Sequence ||
            intent.ObservationSha256 != observationSha256 ||
            (baselineGeneration != intent.ParentGeneration &&
                baselineGeneration != intent.SuccessorGeneration) ||
            intent.ParentGeneration == intent.SuccessorGeneration ||
            !IndexWorkerProtocol.IsJobId(intent.JobId))
        {
            throw Invalid(
                "incremental_intent_mismatch",
                "The durable incremental intent does not bind this observation and generation.");
        }
        Aggregator.GenerationControlDocument.RequireGeneration(intent.ParentGeneration);
        Aggregator.GenerationControlDocument.RequireGeneration(intent.SuccessorGeneration);
        return intent;
    }

    private ImportQueueOutcomeEvidenceV2 RecoverPublishedOutcome(
        ImportQueueIncrementalIntentV1 intent,
        ImportObservationV2 observation,
        string observationSha256,
        string outcomePath)
    {
        if (File.Exists(outcomePath))
            return ValidateOutcome(intent, observation, observationSha256, outcomePath);
        return WriteOrReadOutcome(intent, observation, observationSha256, outcomePath);
    }

    private ImportQueueOutcomeEvidenceV2 WriteOrReadOutcome(
        ImportQueueIncrementalIntentV1 intent,
        ImportObservationV2 observation,
        string observationSha256,
        string outcomePath)
    {
        if (!File.Exists(outcomePath))
        {
            WriteNew(outcomePath, Serialize(new ImportQueueDurableSuccessorOutcomeV3(
                FullRebuildImportQueueV2.SuccessorOutcomeSchema,
                observation.Sequence,
                observationSha256,
                intent.ParentGeneration,
                intent.SuccessorGeneration,
                "accepted")));
        }
        return ValidateOutcome(intent, observation, observationSha256, outcomePath);
    }

    private ImportQueueOutcomeEvidenceV2 ValidateOutcome(
        ImportQueueIncrementalIntentV1 intent,
        ImportObservationV2 observation,
        string observationSha256,
        string outcomePath)
    {
        var outcome = ReadCanonical<ImportQueueDurableSuccessorOutcomeV3>(outcomePath);
        if (outcome.Schema != FullRebuildImportQueueV2.SuccessorOutcomeSchema ||
            outcome.Sequence != observation.Sequence ||
            outcome.ObservationSha256 != observationSha256 ||
            outcome.ParentGeneration != intent.ParentGeneration ||
            outcome.SuccessorGeneration != intent.SuccessorGeneration ||
            outcome.Outcome != "accepted" ||
            publisher.ReadActive()?.Generation != intent.SuccessorGeneration)
        {
            throw Invalid(
                "incremental_outcome_mismatch",
                "The durable incremental outcome does not match its publication intent.");
        }
        var bytes = ReadBounded(outcomePath);
        return new ImportQueueOutcomeEvidenceV2(outcomePath, Hash(bytes));
    }

    private void ValidateObservationIdentity(ImportObservationV2 observation)
    {
        if (observation.Schema != FullRebuildImportQueueV2.ObservationSchema ||
            observation.ProjectId != configuration.ProjectId ||
            observation.InstanceId != configuration.InstanceId ||
            observation.ConfigHash != configuration.ConfigurationHash ||
            observation.Sequence is < 1 or > 100_000)
        {
            throw Invalid(
                "incremental_observation_identity_mismatch",
                "The incremental sink received an observation for another project or queue.");
        }
    }

    private void CleanupOwned(SourceEpochWorkerPaths workerPaths)
    {
        if (!Directory.Exists(workerPaths.CandidateRoot))
            return;
        try
        {
            candidateStorage.VerifyOwnership(paths, workerPaths);
            candidateStorage.DeleteOwned(paths, workerPaths);
        }
        catch (Exception cleanupFailure)
        {
            throw new ProjectServiceContractException(
                "incremental_candidate_cleanup_failed",
                "The owned incremental candidate could not be removed.",
                cleanupFailure);
        }
    }

    private void PrepareRoots()
    {
        foreach (var directory in new[] { root, intentsRoot, outcomesRoot })
        {
            paths.AssertOwned(directory);
            Directory.CreateDirectory(directory);
            paths.AssertOwned(directory);
        }
    }

    private void RequireCurrentBinding()
    {
        var active = new ExternalControlStore(paths).ReadFormalConfiguration();
        if (active.ProjectId != configuration.ProjectId ||
            active.InstanceId != configuration.InstanceId ||
            active.ConfigurationHash != configuration.ConfigurationHash)
        {
            throw Invalid(
                "incremental_binding_changed",
                "The active project binding changed before incremental application.");
        }
    }

    private FileStream AcquireLock()
    {
        paths.AssertOwned(lockPath);
        try
        {
            return new FileStream(
                lockPath,
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None);
        }
        catch (IOException exception)
        {
            throw Invalid(
                "incremental_sink_busy",
                "Another incremental sink owns the production acceptance boundary.",
                exception);
        }
    }

    private string IntentPath(long sequence) => Owned(Path.Combine(
        intentsRoot, sequence.ToString("D20") + ".json"));

    private string OutcomePath(long sequence) => Owned(Path.Combine(
        outcomesRoot, sequence.ToString("D20") + ".json"));

    private string Owned(string path)
    {
        paths.AssertOwned(path);
        return path;
    }

    private T ReadCanonical<T>(string path)
    {
        var bytes = ReadBounded(path);
        StrictJson.RejectDuplicateProperties(bytes.AsSpan(0, bytes.Length - 1));
        T value;
        try
        {
            value = JsonSerializer.Deserialize<T>(
                bytes.AsSpan(0, bytes.Length - 1), Options)!;
        }
        catch (JsonException exception)
        {
            throw Invalid(
                "incremental_evidence_malformed",
                "Incremental production evidence is malformed.",
                exception);
        }
        if (value == null || !bytes.AsSpan().SequenceEqual(Serialize(value)))
            throw Invalid(
                "incremental_evidence_noncanonical",
                "Incremental production evidence is not canonical.");
        return value;
    }

    private byte[] ReadBounded(string path)
    {
        paths.AssertOwned(path);
        var info = new FileInfo(path);
        if (!info.Exists || info.Length is < 2 or > MaximumEvidenceBytes)
            throw Invalid(
                "incremental_evidence_size",
                "Incremental production evidence is missing or oversized.");
        var bytes = File.ReadAllBytes(path);
        if (bytes[^1] != (byte)'\n')
            throw Invalid(
                "incremental_evidence_noncanonical",
                "Incremental production evidence lacks its canonical terminator.");
        return bytes;
    }

    private void WriteNew(string path, byte[] bytes)
    {
        paths.AssertOwned(path);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        paths.AssertOwned(temporary);
        try
        {
            using (var stream = new FileStream(
                temporary,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                16 * 1024,
                FileOptions.WriteThrough))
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

    private static byte[] Serialize<T>(T value)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(value, Options);
        var result = new byte[json.Length + 1];
        json.CopyTo(result, 0);
        result[^1] = (byte)'\n';
        return result;
    }

    private static string Hash(byte[] bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static ProjectServiceContractException Invalid(
        string code,
        string message,
        Exception? inner = null) => new(code, message, inner);
}
