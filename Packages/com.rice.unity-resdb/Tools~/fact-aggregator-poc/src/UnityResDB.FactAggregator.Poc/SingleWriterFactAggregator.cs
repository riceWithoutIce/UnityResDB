using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Threading.Channels;

namespace Rice.UnityResDB.FactAggregator;

internal sealed record AggregatorResourceMeasurement(
    long ElapsedMicroseconds,
    long CpuMicroseconds,
    long ManagedAllocatedBytes,
    long WorkingSetBeforeBytes,
    long ProcessPeakWorkingSetBytes,
    long WorkingSetAfterBytes,
    long PrivateBytesBefore,
    long ObservedPeakPrivateBytes,
    long PrivateBytesAfter,
    int Gen0Collections,
    int Gen1Collections,
    int Gen2Collections);

internal sealed record AggregatorOperationCountBuckets(
    long One,
    long TwoToFour,
    long FiveToEight,
    long NineToSixteen,
    long SeventeenToThirtyTwo,
    long ThirtyThreeToSixtyFour);

internal sealed record AggregatorWorkByteBuckets(
    long Zero,
    long OneToFourKiB,
    long OverFourKiBToSixtyFourKiB,
    long OverSixtyFourKiBToOneMiB,
    long OverOneMiBToFourMiB);

internal sealed record AggregatorBatchMetrics(
    long ConfiguredFillWindowMicroseconds,
    long CollectionWaitCount,
    long CollectionWaitInclusiveMicroseconds,
    long CommittedBatchCount,
    long OperationCountSum,
    int OperationCountMinimum,
    int OperationCountMaximum,
    long DeclaredWorkBytesSum,
    long DeclaredWorkBytesMinimum,
    long DeclaredWorkBytesMaximum,
    AggregatorOperationCountBuckets OperationCountBuckets,
    AggregatorWorkByteBuckets DeclaredWorkByteBuckets);

internal sealed record AggregatorProducerBatchMetrics(
    bool Enabled,
    int LogicalMessageLimit,
    long PublishedBatchCount,
    long PublishedLogicalMessageCount,
    int PeakBufferedLogicalMessageCount,
    long PeakBufferedDeclaredWorkBytes,
    int QueueHighWaterLogicalMessages,
    long QueueHighWaterDeclaredWorkBytes,
    int InFlightHighWaterLogicalMessages,
    long InFlightHighWaterDeclaredWorkBytes);

internal enum AggregatorWriterOperationKind
{
    Identity,
    Catalog,
    AttemptStart,
    FactBatch,
    AttemptComplete,
    AttemptFailed,
    MetaCoverage,
    Validation
}

internal sealed record AggregatorWriterOperationCost(
    long Count,
    long Microseconds);

internal sealed record AggregatorWriterOperationBreakdown(
    AggregatorWriterOperationCost Identity,
    AggregatorWriterOperationCost Catalog,
    AggregatorWriterOperationCost AttemptStart,
    AggregatorWriterOperationCost FactBatch,
    AggregatorWriterOperationCost AttemptComplete,
    AggregatorWriterOperationCost AttemptFailed,
    AggregatorWriterOperationCost MetaCoverage,
    AggregatorWriterOperationCost Validation);

internal sealed record AggregatorValidationBreakdown(
    long PreflightMicroseconds,
    long TargetResolutionMicroseconds,
    long CandidateFinalizationMicroseconds,
    long IntegrityCheckMicroseconds,
    long MetadataFinalizeMicroseconds,
    long? InspectMicroseconds,
    InspectionCostSnapshot? Detail = null,
    long CloseAndDisposeGapMicroseconds = 0,
    AggregatorResultMode ResultMode = AggregatorResultMode.Detailed,
    long? SummaryMicroseconds = null);

internal sealed record AggregatorRuntimeMetrics(
    long PublishedMessageCount,
    long ProcessedMessageCount,
    long IdentityCount,
    long StartedAttemptCount,
    long FactCount,
    int WriterLoopCount,
    int WriterConnectionCount,
    int QueueHighWater,
    long BackpressureWaitCount,
    long BackpressureWaitMicroseconds,
    long WriterOperationCount,
    long WriterOperationMicroseconds,
    long TransactionCount,
    long CommitCount,
    long TransactionMicroseconds,
    long CommitMicroseconds,
    long DrainWaitCount,
    long DrainWaitMicroseconds,
    long ValidationCount,
    long ValidationMicroseconds,
    AggregatorBatchMetrics? BatchMetrics = null,
    AggregatorProducerBatchMetrics? ProducerBatchMetrics = null,
    AggregatorResourceMeasurement? Resources = null,
    AggregatorWriterOperationBreakdown? WriterBreakdown = null,
    AggregatorValidationBreakdown? ValidationBreakdown = null);

internal sealed record AggregatorRunMetrics(
    int ChannelCapacity,
    int QueueHighWater,
    long BackpressureWaitCount,
    long BackpressureWaitMicroseconds,
    long PublishedMessageCount,
    long ProcessedMessageCount,
    long IdentityCount,
    long TargetCatalogBatchCount,
    long TargetCatalogEntryCount,
    long SerializedTargetCatalogBytes,
    int CandidateCatalogCompletionCount,
    long StartedAttemptCount,
    long CompletedAttemptCount,
    long FailedAttemptCount,
    long CancelledAttemptCount,
    long FactBatchCount,
    long FactCount,
    long SerializedFactBytes,
    int MaximumOpenAttempts,
    int WriterLoopCount,
    int WriterConnectionCount,
    int BaselineReaderConnectionCount,
    int MaximumConcurrentWriterOperations,
    long WriterOperationCount,
    long WriterOperationMicroseconds,
    long TransactionCount,
    long CommitCount,
    long TransactionMicroseconds,
    long CommitMicroseconds,
    long DrainWaitCount,
    long DrainWaitMicroseconds,
    long ValidationCount,
    long ValidationMicroseconds,
    AggregatorBatchMetrics BatchMetrics,
    AggregatorProducerBatchMetrics ProducerBatchMetrics,
    AggregatorResourceMeasurement Resources,
    AggregatorWriterOperationBreakdown? WriterBreakdown = null,
    AggregatorValidationBreakdown? ValidationBreakdown = null);

internal sealed record AggregatorRunResult
{
    private StagingDatabaseSnapshot? detail;
    private CandidateSummary summary;
    private DegradationView? degradation;
    public AggregatorRunResult(string DatabasePath, StagingDatabaseSnapshot Database, AggregatorRunMetrics Metrics)
        : this(DatabasePath, new CandidateInspection(CandidateSummary.FromSnapshot(Database), Database, null), Metrics) { }

    public AggregatorRunResult(string databasePath, CandidateInspection inspection, AggregatorRunMetrics metrics)
    {
        DatabasePath = databasePath; detail = inspection.Detail;
        summary = inspection.Summary; degradation = inspection.Degradation; Metrics = metrics;
    }
    public string DatabasePath { get; init; }
    public CandidateSummary Summary => summary;
    public DegradationView Degradation => degradation ?? Database.CreateDegradationView();
    public bool HasDetailedSnapshot => detail != null;
    public StagingDatabaseSnapshot Database
    {
        get => detail ?? throw new InvalidOperationException("Detailed candidate snapshot was not requested.");
        init { detail = value; summary = CandidateSummary.FromSnapshot(value); degradation = null; }
    }
    public AggregatorRunMetrics Metrics { get; init; }
}

internal sealed class SingleWriterFactAggregator : IAsyncDisposable
{
    private readonly FormalBaseSnapshotStore? formalBaseStore;
    private readonly AggregatorResultMode resultMode;
    private readonly AggregatorLimits limits;
    private readonly BoundedAggregatorQueue queue;
    private readonly AggregatorDatabase database;
    private readonly CancellationToken cancellationToken;
    private readonly AggregatorTransactionBatchPolicy transactionBatchPolicy;
    private readonly AggregatorBatchFillSettings batchFillSettings;
    private readonly AggregatorProducerBatchSettings producerBatchSettings;
    private readonly AggregatorConsumerCollectionPolicy consumerCollectionPolicy;
#if RESDB_PROVIDER_VALIDATION_HARNESS
    private readonly ResourceBaseSnapshotStore? resourceBaseStore;
    private readonly ResourceBaseRunIdentity resourceBaseRunIdentity;
#endif
    private readonly SemaphoreSlim producerGate = new(1, 1);
    private readonly List<AggregatorMessage> producerBuffer = new();
    private readonly Task writerStartGate;
    private readonly Action<int>? batchMessageProcessed;
    private readonly Action<int>? transactionBatchCommitted;
    private readonly Action? batchFillWaitStarted;
    private readonly Action<bool>? candidateValidationObserver;
    private readonly Dictionary<string, AttemptState> attempts = new(StringComparer.Ordinal);
    private readonly HashSet<string> provisionalIdentities = new(StringComparer.Ordinal);
    private readonly Process process = Process.GetCurrentProcess();
    private readonly ResourceSnapshot resourceBefore;
    private readonly Stopwatch stopwatch = Stopwatch.StartNew();
    private readonly Task<AggregatorRunResult> worker;
    private long publishedMessageCount;
    private long processedMessageCount;
    private long identityCount;
    private long targetCatalogBatchCount;
    private long targetCatalogEntryCount;
    private long serializedTargetCatalogBytes;
    private long startedAttemptCount;
    private long completedAttemptCount;
    private long failedAttemptCount;
    private long cancelledAttemptCount;
    private long factBatchCount;
    private long factCount;
    private long serializedFactBytes;
    private int maximumOpenAttempts;
    private int nextTargetCatalogBatchSequence;
    private int candidateCatalogCompletionCount;
    private int activeWriterOperations;
    private int maximumConcurrentWriterOperations;
    private long writerOperationCount;
    private long writerOperationStopwatchTicks;
    private readonly long[] writerOperationKindCounts =
        new long[Enum.GetValues<AggregatorWriterOperationKind>().Length];
    private readonly long[] writerOperationKindStopwatchTicks =
        new long[Enum.GetValues<AggregatorWriterOperationKind>().Length];
    private long drainWaitCount;
    private long drainWaitStopwatchTicks;
    private long validationCount;
    private long validationStopwatchTicks;
    private long batchCollectionWaitCount;
    private long batchCollectionWaitStopwatchTicks;
    private long committedBatchCount;
    private long committedBatchOperationCountSum;
    private int committedBatchOperationCountMinimum = int.MaxValue;
    private int committedBatchOperationCountMaximum;
    private long committedBatchWorkBytesSum;
    private long committedBatchWorkBytesMinimum = long.MaxValue;
    private long committedBatchWorkBytesMaximum;
    private long operationBucketOne;
    private long operationBucketTwoToFour;
    private long operationBucketFiveToEight;
    private long operationBucketNineToSixteen;
    private long operationBucketSeventeenToThirtyTwo;
    private long operationBucketThirtyThreeToSixtyFour;
    private long workByteBucketZero;
    private long workByteBucketOneToFourKiB;
    private long workByteBucketOverFourKiBToSixtyFourKiB;
    private long workByteBucketOverSixtyFourKiBToOneMiB;
    private long workByteBucketOverOneMiBToFourMiB;
    private int producerBufferOperationCount;
    private long producerBufferWorkBytes;
    private int producerBufferPeakCount;
    private long producerBufferPeakWorkBytes;
    private long producerPublishedBatchCount;
    private long producerPublishedMessageCount;
    private int inFlightHighWaterCount;
    private long inFlightHighWaterWorkBytes;
    private AggregatorResourceMeasurement? completedResourceMeasurement;
    private int drainWaitRecorded;
    private bool completionRequested;
    private bool candidateCatalogCompleted;
    private bool disposed;

    public SingleWriterFactAggregator(
        string databasePath,
        AggregatorLimits limits,
        BaselineGenerationInput? baseline = null,
        CancellationToken cancellationToken = default,
        AggregatorTransactionBatchPolicy? transactionBatchPolicy = null,
        Task? writerStartGate = null,
        Action<int>? batchMessageProcessed = null,
        Action<int>? transactionBatchCommitted = null,
        string coverageSchema = AggregatorDatabase.CoverageSchema,
        AggregatorBatchFillSettings? batchFillSettings = null,
        Action? batchFillWaitStarted = null,
        AggregatorProducerBatchSettings? producerBatchSettings = null,
        AggregatorStoragePolicy storagePolicy = AggregatorStoragePolicy.DurableDefault,
        AggregatorConsumerCollectionPolicy consumerCollectionPolicy = AggregatorConsumerCollectionPolicy.ImmediateDrain,
        AggregatorResultMode resultMode = AggregatorResultMode.Detailed,
        Action<bool>? candidateValidationObserver = null,
        FormalBaseWriteContext? formalBaseContext = null
#if RESDB_PROVIDER_VALIDATION_HARNESS
        , Action? backpressureWaitStarted = null
        , bool inplaceResultStorage = false
        , ResourceBaseRunIdentity? resourceBaseRunIdentity = null
#endif
        )
    {
        formalBaseContext = formalBaseContext?.Freeze();
        if (formalBaseContext != null && (baseline != null || coverageSchema != AggregatorDatabase.CoverageSchema))
            throw new InvalidDataException("formal_base_context_conflict");
        if (!Enum.IsDefined(resultMode)) throw new ArgumentOutOfRangeException(nameof(resultMode));
        this.resultMode = resultMode;
#if RESDB_PROVIDER_VALIDATION_HARNESS
        this.resourceBaseRunIdentity = (resourceBaseRunIdentity ?? ResourceBaseRunIdentity.Generated).Validate();
#endif
        this.limits = (limits ?? throw new ArgumentNullException(nameof(limits))).Validate();
        this.cancellationToken = cancellationToken;
        this.transactionBatchPolicy = (transactionBatchPolicy ??
            AggregatorTransactionBatchPolicy.Default).Validate(this.limits);
        this.batchFillSettings = (batchFillSettings ??
            AggregatorBatchFillExperiment.Current).Validate();
        this.producerBatchSettings = producerBatchSettings ??
            AggregatorProducerBatchExperiment.Current;
        this.consumerCollectionPolicy = consumerCollectionPolicy;
        if (!Enum.IsDefined(consumerCollectionPolicy) ||
            consumerCollectionPolicy == AggregatorConsumerCollectionPolicy.FreshFullRebuild &&
            (baseline != null || this.producerBatchSettings.Enabled ||
             this.batchFillSettings.MaximumWaitMilliseconds != 0))
            throw new AggregatorContractException("consumer_collection_policy_conflict",
                "Fresh consumer collection requires an owned fresh candidate without producer batching or a fill timer.");
        if (this.producerBatchSettings.Enabled &&
            this.batchFillSettings.MaximumWaitMilliseconds != 0)
        {
            throw new AggregatorContractException(
                "producer_batch_fill_window_conflict",
                "Producer batching executes complete batches without a writer fill window.");
        }
        this.writerStartGate = writerStartGate ?? Task.CompletedTask;
        this.batchMessageProcessed = batchMessageProcessed;
        this.transactionBatchCommitted = transactionBatchCommitted;
        this.batchFillWaitStarted = batchFillWaitStarted;
        this.candidateValidationObserver = candidateValidationObserver;
        resourceBefore = ResourceSnapshot.Capture(process);
        queue = new BoundedAggregatorQueue(this.limits.ChannelCapacity
#if RESDB_PROVIDER_VALIDATION_HARNESS
            , backpressureWaitStarted
#endif
            );
        database = new AggregatorDatabase(databasePath, baseline, coverageSchema, storagePolicy
#if RESDB_PROVIDER_VALIDATION_HARNESS
            , inplaceResultStorage
#endif
            );
#if RESDB_PROVIDER_VALIDATION_HARNESS
        if (coverageSchema == ResourceBaseSchema.CoverageSchema)
        {
            resourceBaseStore = database.AttachResourceBaseStore(
                this.resourceBaseRunIdentity.ProjectId,
                this.resourceBaseRunIdentity.InstanceId,
                this.resourceBaseRunIdentity.ConfigHash,
                this.resourceBaseRunIdentity.BuildEpoch);
        }
#endif
        if (formalBaseContext != null) formalBaseStore = database.AttachFormalBaseStore(formalBaseContext, cancellationToken);
        identityCount = database.InitialIdentityCount;
#if RESDB_PROVIDER_VALIDATION_HARNESS
        CandidateWriteCostHarnessControl.AggregatorCreated.Value?.Invoke(consumerCollectionPolicy, baseline != null);
#endif
        worker = Task.Run(RunWorkerAsync);
    }

    internal long CurrentBackpressureWaitCount => queue.BackpressureWaitCount;

    internal string EffectiveJournalMode => database.EffectiveJournalMode;
    internal int EffectiveSynchronous => database.EffectiveSynchronous;
    internal AggregatorConsumerCollectionPolicy ConsumerCollectionPolicy => consumerCollectionPolicy;
    internal bool HasOpenWriterTransaction => database.HasOpenWriterTransaction;

    internal long CurrentIdentityCount => Interlocked.Read(ref identityCount);

    internal AggregatorRuntimeMetrics CaptureMetrics()
    {
        return new AggregatorRuntimeMetrics(
            Interlocked.Read(ref publishedMessageCount),
            Interlocked.Read(ref processedMessageCount),
            Interlocked.Read(ref identityCount),
            Interlocked.Read(ref startedAttemptCount),
            Interlocked.Read(ref factCount),
            WriterLoopCount: 1,
            WriterConnectionCount: 1,
            queue.HighWater,
            queue.BackpressureWaitCount,
            queue.BackpressureWaitMicroseconds,
            Interlocked.Read(ref writerOperationCount),
            ToMicroseconds(Interlocked.Read(ref writerOperationStopwatchTicks)),
            database.TransactionCount,
            database.CommitCount,
            database.TransactionMicroseconds,
            database.CommitMicroseconds,
            Interlocked.Read(ref drainWaitCount),
            ToMicroseconds(Interlocked.Read(ref drainWaitStopwatchTicks)),
            Interlocked.Read(ref validationCount),
            ToMicroseconds(Interlocked.Read(ref validationStopwatchTicks)),
            CaptureBatchMetrics(),
            CaptureProducerBatchMetrics(),
            completedResourceMeasurement,
            CaptureWriterOperationBreakdown(),
            database.ValidationBreakdown);
    }

    public async ValueTask PublishAsync(
        AggregatorMessage message,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        ArgumentNullException.ThrowIfNull(message);
        if (completionRequested)
        {
            throw new InvalidOperationException("Aggregator input is already complete.");
        }

        if (producerBatchSettings.Enabled)
        {
            await PublishProducerMessageAsync(message, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            var workBytes = TransactionWorkBytes(message);
            RequireWithinTransactionWorkLimit(workBytes);
            await queue.WriteAsync(
                message,
                TransactionOperationCount(message),
                workBytes,
                cancellationToken).ConfigureAwait(false);
        }
        Interlocked.Increment(ref publishedMessageCount);
    }

    public async Task<AggregatorRunResult> CompleteAsync()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (!completionRequested)
        {
            completionRequested = true;
            if (producerBatchSettings.Enabled)
            {
                try
                {
                    await producerGate.WaitAsync(cancellationToken).ConfigureAwait(false);
                    try
                    {
                        await FlushProducerBufferAsync(cancellationToken).ConfigureAwait(false);
                    }
                    finally
                    {
                        producerGate.Release();
                    }
                }
                finally
                {
                    queue.Complete();
                }
            }
            else
            {
                queue.Complete();
            }
        }

        var started = Interlocked.CompareExchange(
            ref drainWaitRecorded, 1, 0) == 0
            ? Stopwatch.GetTimestamp()
            : 0;
        if (started != 0)
        {
            Interlocked.Increment(ref drainWaitCount);
        }

        try
        {
            return await worker.ConfigureAwait(false);
        }
        finally
        {
            if (started != 0)
            {
                Interlocked.Add(
                    ref drainWaitStopwatchTicks,
                    Stopwatch.GetTimestamp() - started);
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        if (!completionRequested)
        {
            completionRequested = true;
            queue.Complete();
        }

        try
        {
            await worker.ConfigureAwait(false);
        }
        catch
        {
        }

        try
        {
            database.Dispose();
        }
        finally
        {
#if RESDB_PROVIDER_VALIDATION_HARNESS
            resourceBaseStore?.Dispose();
#endif
            process.Dispose();
        }
    }

    private async Task<AggregatorRunResult> RunWorkerAsync()
    {
        try
        {
            await writerStartGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            if (producerBatchSettings.Enabled)
            {
                await ConsumeProducerBatchesAsync().ConfigureAwait(false);
            }
            else
            {
            AggregatorMessage? pendingMessage = null;
            while (true)
            {
                var message = pendingMessage;
                pendingMessage = null;
                if (message == null)
                {
                    var queued = await queue.ReadAsync(cancellationToken).ConfigureAwait(false);
                    if (queued == null)
                    {
                        break;
                    }
                    message = RequireSingleton(queued);
                }

                var batch = new List<AggregatorMessage>(
                    transactionBatchPolicy.MaximumOperationCount);
                var operationCount = TransactionOperationCount(message);
                var workBytes = TransactionWorkBytes(message);
                RequireWithinTransactionWorkLimit(workBytes);
                batch.Add(message);
                var fillDeadline = BatchFillDeadline();

                while (!(consumerCollectionPolicy == AggregatorConsumerCollectionPolicy.FreshFullRebuild && IsProducerBarrier(message)) &&
                       batch.Count < (consumerCollectionPolicy == AggregatorConsumerCollectionPolicy.FreshFullRebuild
                           ? transactionBatchPolicy.MaximumOperationCount : AggregatorTransactionBatchPolicy.HardMaximumOperationCount) &&
                       operationCount < transactionBatchPolicy.MaximumOperationCount &&
                       workBytes < transactionBatchPolicy.MaximumWorkBytes)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    AggregatorMessage available;
                    if (!queue.TryRead(out var queuedAvailable))
                    {
                        if (consumerCollectionPolicy != AggregatorConsumerCollectionPolicy.FreshFullRebuild &&
                            batchFillSettings.MaximumWaitMilliseconds == 0)
                        {
                            break;
                        }

                        var waitStarted = Stopwatch.GetTimestamp();
                        Interlocked.Increment(ref batchCollectionWaitCount);
                        batchFillWaitStarted?.Invoke();
                        try
                        {
                            var awaited = consumerCollectionPolicy == AggregatorConsumerCollectionPolicy.FreshFullRebuild
                                ? await queue.ReadAsync(cancellationToken).ConfigureAwait(false)
                                : await queue.ReadUntilAsync(
                                    fillDeadline, cancellationToken)
                                .ConfigureAwait(false);
                            if (awaited == null)
                            {
                                break;
                            }
                            available = RequireSingleton(awaited);
                        }
                        finally
                        {
                            Interlocked.Add(
                                ref batchCollectionWaitStopwatchTicks,
                                Stopwatch.GetTimestamp() - waitStarted);
                        }
                    }
                    else
                    {
                        available = RequireSingleton(queuedAvailable);
                    }

                    var availableOperations = TransactionOperationCount(available);
                    var availableWorkBytes = TransactionWorkBytes(available);
                    RequireWithinTransactionWorkLimit(availableWorkBytes);
                    if (consumerCollectionPolicy == AggregatorConsumerCollectionPolicy.FreshFullRebuild && IsProducerBarrier(available) ||
                        checked(operationCount + availableOperations) >
                            transactionBatchPolicy.MaximumOperationCount ||
                        checked(workBytes + availableWorkBytes) >
                            transactionBatchPolicy.MaximumWorkBytes)
                    {
                        pendingMessage = available;
                        break;
                    }

                    batch.Add(available);
                    operationCount += availableOperations;
                    workBytes += availableWorkBytes;
                    inFlightHighWaterCount = Math.Max(inFlightHighWaterCount, batch.Count);
                    inFlightHighWaterWorkBytes = Math.Max(inFlightHighWaterWorkBytes, workBytes);
                }

                inFlightHighWaterCount = Math.Max(inFlightHighWaterCount, batch.Count + (pendingMessage == null ? 0 : 1));
                inFlightHighWaterWorkBytes = Math.Max(inFlightHighWaterWorkBytes,
                    workBytes + (pendingMessage == null ? 0 : TransactionWorkBytes(pendingMessage)));

                if (limits.ArtificialMessageDelayMilliseconds != 0)
                {
                    foreach (var _ in batch)
                    {
                        await Task.Delay(
                                limits.ArtificialMessageDelayMilliseconds,
                                cancellationToken)
                            .ConfigureAwait(false);
                    }
                }

                AggregatorDatabase.WriterBatch? transaction = null;
                try
                {
                    if (operationCount != 0)
                    {
                        transaction = TimedWriterBoundary(database.BeginWriterBatch);
                    }

                    for (var index = 0; index < batch.Count; index++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        ProcessMessage(batch[index]);
                        Interlocked.Increment(ref processedMessageCount);
                        batchMessageProcessed?.Invoke(index + 1);
                    }

                    cancellationToken.ThrowIfCancellationRequested();
                    if (transaction != null)
                    {
                        TimedWriterBoundary(transaction.Commit);
                        transaction = null;
                        RecordCommittedBatch(operationCount, workBytes);
                        transactionBatchCommitted?.Invoke(batch.Count);
                    }
                }
                catch
                {
                    if (transaction != null)
                    {
                        TimedWriterBoundary(transaction.Dispose);
                        transaction = null;
                    }

                    throw;
                }
                finally
                {
                    transaction?.Dispose();
                }
            }
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (attempts.Count != 0)
            {
                throw new AggregatorContractException(
                    "open_attempts_at_end",
                    "Aggregator input completed with open file attempts.");
            }

            if (!candidateCatalogCompleted)
            {
                throw new AggregatorContractException(
                    "candidate_catalog_not_completed",
                    "A candidate cannot validate before its full identity/catalog view is sealed.");
            }

            CandidateInspection snapshot;
            var validationStarted = Stopwatch.GetTimestamp();
            Interlocked.Increment(ref validationCount);
            try
            {
                candidateValidationObserver?.Invoke(false);
                cancellationToken.ThrowIfCancellationRequested();
#if RESDB_PROVIDER_VALIDATION_HARNESS
                // ValidateCandidate closes the writer connection as part of
                // its existing immutable candidate handoff. Seal the Base
                // payload while the shared writer connection is still open;
                // publication remains a separate later step.
                resourceBaseStore?.Complete(
                    resourceBaseRunIdentity.ProjectId,
                    resourceBaseRunIdentity.InstanceId,
                    resourceBaseRunIdentity.ConfigHash);
#endif
                if (formalBaseStore != null)
                {
                    using var seal = database.BeginWriterBatch();
                    formalBaseStore.Complete();
                    cancellationToken.ThrowIfCancellationRequested();
                    seal.Commit();
                }
                snapshot = InWriterOperation(
                    AggregatorWriterOperationKind.Validation,
                    () => database.ValidateCandidate(resultMode));
                candidateValidationObserver?.Invoke(true);
            }
            finally
            {
                Interlocked.Add(
                    ref validationStopwatchTicks,
                    Stopwatch.GetTimestamp() - validationStarted);
            }
            stopwatch.Stop();
            var resources = MeasureResources();
            completedResourceMeasurement = resources;
            var runtimeMetrics = CaptureMetrics();
            return new AggregatorRunResult(
                database.DatabasePath,
                snapshot,
                new AggregatorRunMetrics(
                    limits.ChannelCapacity,
                    queue.HighWater,
                    queue.BackpressureWaitCount,
                    queue.BackpressureWaitMicroseconds,
                    runtimeMetrics.PublishedMessageCount,
                    runtimeMetrics.ProcessedMessageCount,
                    runtimeMetrics.IdentityCount,
                    targetCatalogBatchCount,
                    targetCatalogEntryCount,
                    serializedTargetCatalogBytes,
                    candidateCatalogCompletionCount,
                    runtimeMetrics.StartedAttemptCount,
                    completedAttemptCount,
                    failedAttemptCount,
                    cancelledAttemptCount,
                    factBatchCount,
                    runtimeMetrics.FactCount,
                    serializedFactBytes,
                    maximumOpenAttempts,
                    runtimeMetrics.WriterLoopCount,
                    runtimeMetrics.WriterConnectionCount,
                    database.BaselineReaderConnectionCount,
                    maximumConcurrentWriterOperations,
                    runtimeMetrics.WriterOperationCount,
                    runtimeMetrics.WriterOperationMicroseconds,
                    runtimeMetrics.TransactionCount,
                    runtimeMetrics.CommitCount,
                    runtimeMetrics.TransactionMicroseconds,
                    runtimeMetrics.CommitMicroseconds,
                    runtimeMetrics.DrainWaitCount,
                    runtimeMetrics.DrainWaitMicroseconds,
                    runtimeMetrics.ValidationCount,
                    runtimeMetrics.ValidationMicroseconds,
                    runtimeMetrics.BatchMetrics ?? throw new InvalidOperationException(
                        "Aggregator batch metrics were unavailable."),
                    runtimeMetrics.ProducerBatchMetrics ?? throw new InvalidOperationException(
                        "Aggregator producer-batch metrics were unavailable."),
                    resources,
                    runtimeMetrics.WriterBreakdown,
                    runtimeMetrics.ValidationBreakdown));
        }
        catch (Exception exception)
        {
            queue.Complete(exception);
            throw;
        }
    }

    private async ValueTask PublishProducerMessageAsync(
        AggregatorMessage message,
        CancellationToken publicationCancellationToken)
    {
        var operationCount = TransactionOperationCount(message);
        var workBytes = TransactionWorkBytes(message);
        RequireWithinTransactionWorkLimit(workBytes);
        await producerGate.WaitAsync(publicationCancellationToken).ConfigureAwait(false);
        try
        {
            if (IsProducerBarrier(message))
            {
                await FlushProducerBufferAsync(publicationCancellationToken)
                    .ConfigureAwait(false);
                await PublishProducerBatchAsync(
                    new[] { message }, operationCount, workBytes,
                    publicationCancellationToken).ConfigureAwait(false);
                return;
            }

            var logicalLimit = ProducerLogicalMessageLimit;
            if (producerBuffer.Count != 0 &&
                (producerBuffer.Count + 1 > logicalLimit ||
                 checked(producerBufferOperationCount + operationCount) >
                    transactionBatchPolicy.MaximumOperationCount ||
                 checked(producerBufferWorkBytes + workBytes) >
                    transactionBatchPolicy.MaximumWorkBytes))
            {
                await FlushProducerBufferAsync(publicationCancellationToken)
                    .ConfigureAwait(false);
            }

            producerBuffer.Add(message);
            producerBufferOperationCount = checked(
                producerBufferOperationCount + operationCount);
            producerBufferWorkBytes = checked(producerBufferWorkBytes + workBytes);
            producerBufferPeakCount = Math.Max(producerBufferPeakCount, producerBuffer.Count);
            producerBufferPeakWorkBytes = Math.Max(
                producerBufferPeakWorkBytes,
                producerBufferWorkBytes);
            if (producerBuffer.Count == logicalLimit ||
                producerBufferOperationCount == transactionBatchPolicy.MaximumOperationCount ||
                producerBufferWorkBytes == transactionBatchPolicy.MaximumWorkBytes)
            {
                await FlushProducerBufferAsync(publicationCancellationToken)
                    .ConfigureAwait(false);
            }
        }
        finally
        {
            producerGate.Release();
        }
    }

    private async ValueTask FlushProducerBufferAsync(
        CancellationToken publicationCancellationToken)
    {
        if (producerBuffer.Count == 0)
        {
            return;
        }

        var messages = producerBuffer.ToArray();
        await PublishProducerBatchAsync(
            messages,
            producerBufferOperationCount,
            producerBufferWorkBytes,
            publicationCancellationToken).ConfigureAwait(false);
        producerBuffer.Clear();
        producerBufferOperationCount = 0;
        producerBufferWorkBytes = 0;
    }

    private async ValueTask PublishProducerBatchAsync(
        IReadOnlyList<AggregatorMessage> messages,
        int operationCount,
        long workBytes,
        CancellationToken publicationCancellationToken)
    {
        await queue.WriteBatchAsync(
            new AggregatorQueuedBatch(messages, operationCount, workBytes),
            publicationCancellationToken).ConfigureAwait(false);
        Interlocked.Increment(ref producerPublishedBatchCount);
        Interlocked.Add(ref producerPublishedMessageCount, messages.Count);
    }

    private async Task ConsumeProducerBatchesAsync()
    {
        while (true)
        {
            var batch = await queue.ReadAsync(cancellationToken).ConfigureAwait(false);
            if (batch == null)
            {
                return;
            }

            if (batch.Messages.Count > ProducerLogicalMessageLimit ||
                batch.OperationCount > transactionBatchPolicy.MaximumOperationCount ||
                batch.DeclaredWorkBytes > transactionBatchPolicy.MaximumWorkBytes)
            {
                throw new AggregatorContractException(
                    "producer_batch_bound_violation",
                    "A completed producer batch exceeded its configured transaction bound.");
            }
            inFlightHighWaterCount = Math.Max(
                inFlightHighWaterCount,
                batch.Messages.Count);
            inFlightHighWaterWorkBytes = Math.Max(
                inFlightHighWaterWorkBytes,
                batch.DeclaredWorkBytes);

            if (limits.ArtificialMessageDelayMilliseconds != 0)
            {
                foreach (var _ in batch.Messages)
                {
                    await Task.Delay(
                        limits.ArtificialMessageDelayMilliseconds,
                        cancellationToken).ConfigureAwait(false);
                }
            }

            AggregatorDatabase.WriterBatch? transaction = null;
            try
            {
                if (batch.OperationCount != 0)
                {
                    transaction = TimedWriterBoundary(database.BeginWriterBatch);
                }

                for (var index = 0; index < batch.Messages.Count; index++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    ProcessMessage(batch.Messages[index]);
                    Interlocked.Increment(ref processedMessageCount);
                    batchMessageProcessed?.Invoke(index + 1);
                }

                cancellationToken.ThrowIfCancellationRequested();
                if (transaction != null)
                {
                    TimedWriterBoundary(transaction.Commit);
                    transaction = null;
                    RecordCommittedBatch(batch.OperationCount, batch.DeclaredWorkBytes);
                    transactionBatchCommitted?.Invoke(batch.Messages.Count);
                }
            }
            catch
            {
                if (transaction != null)
                {
                    TimedWriterBoundary(transaction.Dispose);
                    transaction = null;
                }
                throw;
            }
            finally
            {
                transaction?.Dispose();
            }
        }
    }

    private int ProducerLogicalMessageLimit => Math.Min(
        transactionBatchPolicy.MaximumOperationCount,
        limits.ChannelCapacity);

    private static bool IsProducerBarrier(AggregatorMessage message) =>
        message is CandidateCatalogCompleted or CandidateCatalogCompletionRequested;

    private static AggregatorMessage RequireSingleton(AggregatorQueuedBatch batch)
    {
        if (batch.Messages.Count != 1)
        {
            throw new AggregatorContractException(
                "unexpected_producer_batch",
                "The immediate-drain writer received a grouped producer batch.");
        }
        return batch.Messages[0];
    }

    private void ProcessMessage(AggregatorMessage message)
    {
        switch (message)
        {
            case AssetIdentityAccepted accepted:
                RequireCandidateCatalogOpen();
                InWriterOperation(AggregatorWriterOperationKind.Identity, () => database.AcceptIdentity(
                    accepted.Identity ?? throw new AggregatorContractException(
                        "missing_identity",
                        "AssetIdentityAccepted requires an identity.")));
                Interlocked.Increment(ref identityCount);
                return;
            case FormalBaseResultMessage formalResult:
                RequireFormalBase().AddCompletion(formalResult); return;
            case FormalBaseFactMessage formalFact:
                RequireFormalBase().AddFact(formalFact.Value); return;
            case FormalBaseDiagnosticMessage formalDiagnostic:
                RequireFormalBase().AddDiagnostic(formalDiagnostic.Value); return;
            case FormalBaseDeferredMessage formalDeferred:
                RequireFormalBase().AddDeferred(formalDeferred.Value); return;
#if RESDB_PROVIDER_VALIDATION_HARNESS
            case ResourceBaseExpectedMessage expected:
                resourceBaseStore?.AddExpected(expected.Value);
                return;
            case ResourceBaseResultMessage result:
                resourceBaseStore?.AddResult(result.Value);
                return;
            case ResourceBaseFactMessage fact:
                resourceBaseStore?.AddFact(fact.Value);
                return;
            case ResourceBaseDiagnosticMessage diagnostic:
                resourceBaseStore?.AddDiagnostic(diagnostic.Value);
                return;
            case ResourceBaseDeferredMessage deferred:
                resourceBaseStore?.AddDeferredField(deferred.Value);
                return;
#endif
            case ProvisionalAssetIdentityAccepted provisional:
                RequireCandidateCatalogOpen();
                var pending = provisional.Identity ?? throw new AggregatorContractException(
                    "missing_identity",
                    "ProvisionalAssetIdentityAccepted requires an identity.");
                if (provisionalIdentities.Contains(pending.Guid))
                {
                    throw new AggregatorContractException(
                        "duplicate_provisional_identity",
                        "A provisional Asset Identity may only be accepted once.");
                }
                InWriterOperation(
                    AggregatorWriterOperationKind.Identity,
                    () => database.AcceptProvisionalIdentity(pending));
                provisionalIdentities.Add(pending.Guid);
                Interlocked.Increment(ref identityCount);
                return;
            case AssetIdentityFinalized finalized:
                RequireCandidateCatalogOpen();
                var identity = finalized.Identity ?? throw new AggregatorContractException(
                    "missing_identity",
                    "AssetIdentityFinalized requires an identity.");
                if (!provisionalIdentities.Contains(identity.Guid))
                {
                    throw new AggregatorContractException(
                        "provisional_identity_missing",
                        "Only an accepted provisional Asset Identity may be finalized.");
                }
                InWriterOperation(
                    AggregatorWriterOperationKind.Identity,
                    () => database.FinalizeIdentity(identity));
                provisionalIdentities.Remove(identity.Guid);
                return;
            case AssetIdentityReplaced replacement:
                RequireCandidateCatalogOpen();
                ReplaceIdentity(replacement.Identity);
                return;
            case ProvisionalAssetIdentityReplaced provisionalReplacement:
                RequireCandidateCatalogOpen();
                ReplaceProvisionalIdentity(provisionalReplacement.Identity);
                return;
            case AssetContributionRemoved removed:
                RequireCandidateCatalogOpen();
                RemoveContribution(removed.SourcePath);
                return;
            case MetaPolicyExclusionChanged exclusion:
                RequireCandidateCatalogOpen();
                InWriterOperation(
                    AggregatorWriterOperationKind.MetaCoverage,
                    () => database.ChangeMetaPolicyExclusion(exclusion.SourcePath, exclusion.Reason));
                return;
            case TargetCatalogBatchAccepted catalog:
                AcceptTargetCatalogBatch(catalog);
                return;
            case CandidateCatalogCompleted completed:
                CompleteCandidateCatalog(completed);
                return;
            case CandidateCatalogCompletionRequested requested:
                CompleteCandidateCatalog(new CandidateCatalogCompleted(
                    identityCount,
                    requested.TargetCatalogBatchCount,
                    requested.TargetCatalogEntryCount,
                    requested.SerializedTargetCatalogBytes)
                {
                    MetaCoverage = requested.MetaCoverage
                });
                return;
            case ProviderFileStarted started:
                StartAttempt(started);
                return;
            case FactBatchProduced batch:
                WriteBatch(batch);
                return;
            case ProviderFileCompleted completed:
                CompleteAttempt(completed);
                return;
            case ProviderFileFailed failed:
                FailAttempt(failed);
                return;
            default:
                throw new AggregatorContractException(
                    "unknown_message",
                    $"Unsupported Aggregator message: {message.GetType().Name}");
        }
    }

    private FormalBaseSnapshotStore RequireFormalBase() => formalBaseStore ?? throw new InvalidDataException("formal_base_context_required");

    private void AcceptTargetCatalogBatch(TargetCatalogBatchAccepted message)
    {
        RequireCandidateCatalogOpen();
        var batch = (message.Batch ?? throw new AggregatorContractException(
            "missing_target_catalog_batch",
            "TargetCatalogBatchAccepted requires a batch."))
            .Validate(limits.TargetCatalogBatchLimits);
        if (batch.Sequence != nextTargetCatalogBatchSequence)
        {
            throw new AggregatorContractException(
                "target_catalog_sequence_mismatch",
                "Target catalog batch sequences must be contiguous and zero-based.");
        }

        InWriterOperation(
            AggregatorWriterOperationKind.Catalog,
            () => database.AcceptTargetCatalogBatch(batch));
        nextTargetCatalogBatchSequence++;
        targetCatalogBatchCount++;
        targetCatalogEntryCount = checked(targetCatalogEntryCount + batch.Entries.Count);
        serializedTargetCatalogBytes = checked(
            serializedTargetCatalogBytes + batch.SerializedByteCount);
    }

    private void CompleteCandidateCatalog(CandidateCatalogCompleted message)
    {
        RequireCandidateCatalogOpen();
        if (provisionalIdentities.Count != 0)
        {
            throw new AggregatorContractException(
                "provisional_identity_incomplete",
                "Every provisional Asset Identity must be finalized before catalog completion.");
        }

        if (message.IdentityCount < 0 || message.TargetCatalogBatchCount < 0 ||
            message.TargetCatalogEntryCount < 0 || message.SerializedTargetCatalogBytes < 0)
        {
            throw new AggregatorContractException(
                "invalid_candidate_catalog_terminal",
                "Candidate catalog terminal counts cannot be negative.");
        }

        if (message.IdentityCount != identityCount ||
            message.TargetCatalogBatchCount != targetCatalogBatchCount ||
            message.TargetCatalogEntryCount != targetCatalogEntryCount ||
            message.SerializedTargetCatalogBytes != serializedTargetCatalogBytes)
        {
            throw new AggregatorContractException(
                "candidate_catalog_count_mismatch",
                "Candidate catalog terminal counts do not match accepted identities and batches.");
        }

        if (message.MetaCoverage != null)
        {
            InWriterOperation(
                AggregatorWriterOperationKind.MetaCoverage,
                () => database.SetMetaCoverageEvidence(message.MetaCoverage));
        }

        candidateCatalogCompleted = true;
        candidateCatalogCompletionCount++;
    }

    private void RequireCandidateCatalogOpen()
    {
        if (candidateCatalogCompleted)
        {
            throw new AggregatorContractException(
                "candidate_catalog_already_completed",
                "No identity or catalog message may follow the candidate catalog terminal.");
        }
    }

    private void StartAttempt(ProviderFileStarted message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message.AttemptId);
        AggregatorValue.RequireLogicalPath(message.SourcePath, nameof(message.SourcePath));
        AggregatorValue.RequireGuid(message.SourceGuid, nameof(message.SourceGuid));
        ArgumentException.ThrowIfNullOrWhiteSpace(message.Provider);
        ArgumentException.ThrowIfNullOrWhiteSpace(message.RegistryVersion);
        if (attempts.Count == limits.MaximumOpenAttempts)
        {
            throw new AggregatorContractException(
                "open_attempt_limit",
                "Aggregator open-attempt limit was reached.");
        }

        if (attempts.ContainsKey(message.AttemptId))
        {
            throw new AggregatorContractException(
                "duplicate_attempt",
                "Aggregator attempt IDs must be unique within a staging run.");
        }

        InWriterOperation(
            AggregatorWriterOperationKind.AttemptStart,
            () => database.StartAttempt(message));
        attempts.Add(message.AttemptId, new AttemptState(message));
        Interlocked.Increment(ref startedAttemptCount);
        maximumOpenAttempts = Math.Max(maximumOpenAttempts, attempts.Count);
    }

    private void WriteBatch(FactBatchProduced message)
    {
        var attempt = RequireAttempt(message.AttemptId, message.SourcePath);
        var batch = (message.Batch ?? throw new AggregatorContractException(
            "missing_fact_batch",
            "FactBatchProduced requires a batch.")).Validate(limits.FactBatchLimits);
        if (batch.Sequence != attempt.NextBatchSequence)
        {
            throw new AggregatorContractException(
                "batch_sequence_mismatch",
                "FactBatch sequences must be contiguous and zero-based per attempt.");
        }

        foreach (var fact in batch.Facts)
        {
            if (!string.Equals(fact.SourceGuid, attempt.Started.SourceGuid, StringComparison.Ordinal) ||
                !string.Equals(
                    fact.Evidence.SourcePath,
                    attempt.Started.SourcePath,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    fact.Evidence.Provider,
                    attempt.Started.Provider,
                    StringComparison.Ordinal))
            {
                throw new AggregatorContractException(
                    "fact_attempt_identity_mismatch",
                    "A FactBatch cannot contain facts for another source or Provider.");
            }
        }

        InWriterOperation(
            AggregatorWriterOperationKind.FactBatch,
            () => database.WriteBatch(attempt.Started, message));
        attempt.NextBatchSequence++;
        attempt.BatchCount++;
        attempt.FactCount = checked(attempt.FactCount + batch.Facts.Count);
        attempt.SerializedFactBytes = checked(
            attempt.SerializedFactBytes + batch.SerializedByteCount);
        factBatchCount++;
        Interlocked.Add(ref factCount, batch.Facts.Count);
        serializedFactBytes = checked(serializedFactBytes + batch.SerializedByteCount);
    }

    private void CompleteAttempt(ProviderFileCompleted message)
    {
        var attempt = RequireAttempt(message.AttemptId, message.SourcePath);
        RequireTerminalCounts(
            attempt,
            message.BatchCount,
            message.FactCount,
            message.SerializedFactBytes);
        InWriterOperation(
            AggregatorWriterOperationKind.AttemptComplete,
            () => database.CompleteAttempt(attempt.Started, message));
        attempts.Remove(message.AttemptId);
        completedAttemptCount++;
    }

    private void FailAttempt(ProviderFileFailed message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message.FailureCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(message.FailureMessage);
        var attempt = RequireAttempt(message.AttemptId, message.SourcePath);
        if (attempt.BatchCount != message.ProvisionalBatchCount ||
            attempt.FactCount != message.ProvisionalFactCount)
        {
            throw new AggregatorContractException(
                "failed_terminal_count_mismatch",
                "FileFailed did not account for every provisional batch and fact.");
        }

        InWriterOperation(
            AggregatorWriterOperationKind.AttemptFailed,
            () => database.FailAttempt(attempt.Started, message));
        attempts.Remove(message.AttemptId);
        if (message.Cancelled)
        {
            cancelledAttemptCount++;
        }
        else
        {
            failedAttemptCount++;
        }
    }

    private AttemptState RequireAttempt(string attemptId, string sourcePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(attemptId);
        if (!attempts.TryGetValue(attemptId, out var attempt))
        {
            throw new AggregatorContractException(
                "unknown_attempt",
                "Aggregator message references an unknown or terminal attempt.");
        }

        if (!string.Equals(attempt.Started.SourcePath, sourcePath, StringComparison.Ordinal))
        {
            throw new AggregatorContractException(
                "attempt_path_mismatch",
                "Aggregator message source path differs from FileStarted.");
        }

        return attempt;
    }

    private static void RequireTerminalCounts(
        AttemptState attempt,
        int batchCount,
        int factCount,
        long serializedFactBytes)
    {
        if (attempt.BatchCount != batchCount || attempt.FactCount != factCount ||
            attempt.SerializedFactBytes != serializedFactBytes)
        {
            throw new AggregatorContractException(
                "completed_terminal_count_mismatch",
                "FileCompleted did not account for every provisional batch and fact.");
        }
    }

    private void InWriterOperation(
        AggregatorWriterOperationKind kind,
        Action action)
    {
        InWriterOperation(kind, () =>
        {
            action();
            return true;
        });
    }

    private TResult InWriterOperation<TResult>(
        AggregatorWriterOperationKind kind,
        Func<TResult> action)
    {
        var started = Stopwatch.GetTimestamp();
        activeWriterOperations++;
        maximumConcurrentWriterOperations = Math.Max(
            maximumConcurrentWriterOperations,
            activeWriterOperations);
        try
        {
            var result = action();
            Interlocked.Increment(ref writerOperationCount);
            return result;
        }
        finally
        {
            activeWriterOperations--;
            var elapsed = Stopwatch.GetTimestamp() - started;
            Interlocked.Increment(ref writerOperationKindCounts[(int)kind]);
            Interlocked.Add(ref writerOperationKindStopwatchTicks[(int)kind], elapsed);
            Interlocked.Add(ref writerOperationStopwatchTicks, elapsed);
        }
    }

    private AggregatorWriterOperationBreakdown CaptureWriterOperationBreakdown()
    {
        return new AggregatorWriterOperationBreakdown(
            CaptureWriterOperationCost(AggregatorWriterOperationKind.Identity),
            CaptureWriterOperationCost(AggregatorWriterOperationKind.Catalog),
            CaptureWriterOperationCost(AggregatorWriterOperationKind.AttemptStart),
            CaptureWriterOperationCost(AggregatorWriterOperationKind.FactBatch),
            CaptureWriterOperationCost(AggregatorWriterOperationKind.AttemptComplete),
            CaptureWriterOperationCost(AggregatorWriterOperationKind.AttemptFailed),
            CaptureWriterOperationCost(AggregatorWriterOperationKind.MetaCoverage),
            CaptureWriterOperationCost(AggregatorWriterOperationKind.Validation));
    }

    private AggregatorWriterOperationCost CaptureWriterOperationCost(
        AggregatorWriterOperationKind kind)
    {
        var index = (int)kind;
        return new AggregatorWriterOperationCost(
            Interlocked.Read(ref writerOperationKindCounts[index]),
            ToMicroseconds(Interlocked.Read(ref writerOperationKindStopwatchTicks[index])));
    }

    private void ReplaceIdentity(AssetIdentityInput identity)
    {
        ArgumentNullException.ThrowIfNull(identity);
        RequireNoOpenAttempt(identity.SourcePath, identity.Guid);
        var mutation = InWriterOperation(
            AggregatorWriterOperationKind.Identity,
            () => database.ReplaceIdentity(identity));
        ApplyRemovedIdentities(mutation.RemovedGuids);
        Interlocked.Increment(ref identityCount);
    }

    private void ReplaceProvisionalIdentity(ProvisionalAssetIdentityInput identity)
    {
        ArgumentNullException.ThrowIfNull(identity);
        RequireNoOpenAttempt(identity.SourcePath, identity.Guid);
        var mutation = InWriterOperation(
            AggregatorWriterOperationKind.Identity,
            () => database.ReplaceProvisionalIdentity(identity));
        ApplyRemovedIdentities(mutation.RemovedGuids);
        provisionalIdentities.Add(identity.Guid);
        Interlocked.Increment(ref identityCount);
    }

    private void RemoveContribution(string sourcePath)
    {
        AggregatorValue.RequireLogicalPath(sourcePath, nameof(sourcePath));
        RequireNoOpenAttempt(sourcePath, guid: null);
        var mutation = InWriterOperation(
            AggregatorWriterOperationKind.Identity,
            () => database.RemoveAssetContribution(sourcePath));
        ApplyRemovedIdentities(mutation.RemovedGuids);
    }

    private void ApplyRemovedIdentities(IReadOnlyList<string> removedGuids)
    {
        foreach (var removedGuid in removedGuids)
        {
            provisionalIdentities.Remove(removedGuid);
        }

        if (removedGuids.Count != 0)
        {
            Interlocked.Add(ref identityCount, -removedGuids.Count);
        }
    }

    private void RequireNoOpenAttempt(string sourcePath, string? guid)
    {
        if (attempts.Values.Any(attempt =>
                string.Equals(attempt.Started.SourcePath, sourcePath, StringComparison.Ordinal) ||
                guid != null && string.Equals(
                    attempt.Started.SourceGuid,
                    guid,
                    StringComparison.Ordinal)))
        {
            throw new AggregatorContractException(
                "path_replacement_attempt_open",
                "A provisional path contribution cannot change while its Provider attempt is open.");
        }
    }

    private void RequireWithinTransactionWorkLimit(long workBytes)
    {
        if (workBytes < 0 || workBytes > transactionBatchPolicy.MaximumWorkBytes)
        {
            throw new AggregatorContractException(
                "transaction_batch_work_limit",
                "One Aggregator message has invalid or excessive declared transaction work.");
        }
    }

    private long BatchFillDeadline()
    {
        var windowTicks = checked((long)Math.Ceiling(
            batchFillSettings.MaximumWaitMilliseconds *
            (double)Stopwatch.Frequency / 1_000d));
        return checked(Stopwatch.GetTimestamp() + windowTicks);
    }

    private void RecordCommittedBatch(int operationCount, long workBytes)
    {
        committedBatchOperationCountMinimum = Math.Min(
            committedBatchOperationCountMinimum,
            operationCount);
        committedBatchOperationCountMaximum = Math.Max(
            committedBatchOperationCountMaximum,
            operationCount);
        committedBatchWorkBytesMinimum = Math.Min(
            committedBatchWorkBytesMinimum,
            workBytes);
        committedBatchWorkBytesMaximum = Math.Max(
            committedBatchWorkBytesMaximum,
            workBytes);
        Interlocked.Add(ref committedBatchOperationCountSum, operationCount);
        Interlocked.Add(ref committedBatchWorkBytesSum, workBytes);

        if (operationCount == 1)
            Interlocked.Increment(ref operationBucketOne);
        else if (operationCount <= 4)
            Interlocked.Increment(ref operationBucketTwoToFour);
        else if (operationCount <= 8)
            Interlocked.Increment(ref operationBucketFiveToEight);
        else if (operationCount <= 16)
            Interlocked.Increment(ref operationBucketNineToSixteen);
        else if (operationCount <= 32)
            Interlocked.Increment(ref operationBucketSeventeenToThirtyTwo);
        else
            Interlocked.Increment(ref operationBucketThirtyThreeToSixtyFour);

        if (workBytes == 0)
            Interlocked.Increment(ref workByteBucketZero);
        else if (workBytes <= 4L * 1024)
            Interlocked.Increment(ref workByteBucketOneToFourKiB);
        else if (workBytes <= 64L * 1024)
            Interlocked.Increment(ref workByteBucketOverFourKiBToSixtyFourKiB);
        else if (workBytes <= 1024L * 1024)
            Interlocked.Increment(ref workByteBucketOverSixtyFourKiBToOneMiB);
        else
            Interlocked.Increment(ref workByteBucketOverOneMiBToFourMiB);
        Interlocked.Increment(ref committedBatchCount);
    }

    private AggregatorBatchMetrics CaptureBatchMetrics()
    {
        var count = Interlocked.Read(ref committedBatchCount);
        return new AggregatorBatchMetrics(
            ConfiguredFillWindowMicroseconds:
                batchFillSettings.MaximumWaitMilliseconds * 1_000L,
            Interlocked.Read(ref batchCollectionWaitCount),
            ToMicroseconds(Interlocked.Read(ref batchCollectionWaitStopwatchTicks)),
            count,
            Interlocked.Read(ref committedBatchOperationCountSum),
            count == 0 ? 0 : Volatile.Read(ref committedBatchOperationCountMinimum),
            count == 0 ? 0 : Volatile.Read(ref committedBatchOperationCountMaximum),
            Interlocked.Read(ref committedBatchWorkBytesSum),
            count == 0 ? 0 : Interlocked.Read(ref committedBatchWorkBytesMinimum),
            count == 0 ? 0 : Interlocked.Read(ref committedBatchWorkBytesMaximum),
            new AggregatorOperationCountBuckets(
                Interlocked.Read(ref operationBucketOne),
                Interlocked.Read(ref operationBucketTwoToFour),
                Interlocked.Read(ref operationBucketFiveToEight),
                Interlocked.Read(ref operationBucketNineToSixteen),
                Interlocked.Read(ref operationBucketSeventeenToThirtyTwo),
                Interlocked.Read(ref operationBucketThirtyThreeToSixtyFour)),
            new AggregatorWorkByteBuckets(
                Interlocked.Read(ref workByteBucketZero),
                Interlocked.Read(ref workByteBucketOneToFourKiB),
                Interlocked.Read(ref workByteBucketOverFourKiBToSixtyFourKiB),
                Interlocked.Read(ref workByteBucketOverSixtyFourKiBToOneMiB),
                Interlocked.Read(ref workByteBucketOverOneMiBToFourMiB)));
    }

    private AggregatorProducerBatchMetrics CaptureProducerBatchMetrics()
    {
        return new AggregatorProducerBatchMetrics(
            producerBatchSettings.Enabled,
            ProducerLogicalMessageLimit,
            Interlocked.Read(ref producerPublishedBatchCount),
            Interlocked.Read(ref producerPublishedMessageCount),
            Volatile.Read(ref producerBufferPeakCount),
            Interlocked.Read(ref producerBufferPeakWorkBytes),
            queue.HighWater,
            queue.DeclaredWorkBytesHighWater,
            Volatile.Read(ref inFlightHighWaterCount),
            Interlocked.Read(ref inFlightHighWaterWorkBytes));
    }

    private static int TransactionOperationCount(AggregatorMessage message)
    {
        return message is CandidateCatalogCompleted ? 0 : 1;
    }

    private static long TransactionWorkBytes(AggregatorMessage message)
    {
        return message switch
        {
            TargetCatalogBatchAccepted catalog => catalog.Batch?.SerializedByteCount ?? 0,
            FactBatchProduced batch => batch.Batch?.SerializedByteCount ?? 0,
            _ => 0
        };
    }

    private void TimedWriterBoundary(Action action)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            action();
        }
        finally
        {
            Interlocked.Add(
                ref writerOperationStopwatchTicks,
                Stopwatch.GetTimestamp() - started);
        }
    }

    private TResult TimedWriterBoundary<TResult>(Func<TResult> action)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            return action();
        }
        finally
        {
            Interlocked.Add(
                ref writerOperationStopwatchTicks,
                Stopwatch.GetTimestamp() - started);
        }
    }

    private AggregatorResourceMeasurement MeasureResources()
    {
        var after = ResourceSnapshot.Capture(process);
        return new AggregatorResourceMeasurement(
            ToMicroseconds(stopwatch.ElapsedTicks),
            Math.Max(0, checked((after.CpuTime - resourceBefore.CpuTime).Ticks / 10)),
            Math.Max(0, after.ManagedAllocatedBytes - resourceBefore.ManagedAllocatedBytes),
            resourceBefore.WorkingSetBytes,
            Math.Max(
                resourceBefore.ProcessPeakWorkingSetBytes,
                after.ProcessPeakWorkingSetBytes),
            after.WorkingSetBytes,
            resourceBefore.PrivateBytes,
            Math.Max(resourceBefore.PrivateBytes, after.PrivateBytes),
            after.PrivateBytes,
            after.Gen0Collections - resourceBefore.Gen0Collections,
            after.Gen1Collections - resourceBefore.Gen1Collections,
            after.Gen2Collections - resourceBefore.Gen2Collections);
    }

    private static long ToMicroseconds(long stopwatchTicks)
    {
        return checked(stopwatchTicks * 1_000_000L / Stopwatch.Frequency);
    }

    private sealed class AttemptState
    {
        public AttemptState(ProviderFileStarted started)
        {
            Started = started;
        }

        public ProviderFileStarted Started { get; }

        public int NextBatchSequence { get; set; }

        public int BatchCount { get; set; }

        public int FactCount { get; set; }

        public long SerializedFactBytes { get; set; }
    }

    private sealed record ResourceSnapshot(
        TimeSpan CpuTime,
        long ManagedAllocatedBytes,
        long WorkingSetBytes,
        long ProcessPeakWorkingSetBytes,
        long PrivateBytes,
        int Gen0Collections,
        int Gen1Collections,
        int Gen2Collections)
    {
        public static ResourceSnapshot Capture(Process process)
        {
            process.Refresh();
            return new ResourceSnapshot(
                process.TotalProcessorTime,
                GC.GetTotalAllocatedBytes(precise: true),
                process.WorkingSet64,
                process.PeakWorkingSet64,
                process.PrivateMemorySize64,
                GC.CollectionCount(0),
                GC.CollectionCount(1),
                GC.CollectionCount(2));
        }
    }
}

internal sealed record AggregatorQueuedBatch(
    IReadOnlyList<AggregatorMessage> Messages,
    int OperationCount,
    long DeclaredWorkBytes);

internal sealed class BoundedAggregatorQueue
{
    private readonly object sync = new();
    private readonly int capacity;
    private readonly Channel<AggregatorQueuedBatch> channel;
    private readonly SemaphoreSlim logicalSlots;
    private readonly CancellationTokenSource completionCancellation = new();
#if RESDB_PROVIDER_VALIDATION_HARNESS
    private readonly Action? backpressureWaitStarted;
#endif
    private int occupancy;
    private int highWater;
    private long queuedWorkBytes;
    private long queuedWorkBytesHighWater;
    private long backpressureWaitCount;
    private long backpressureWaitStopwatchTicks;
    private Exception? completionException;

    public BoundedAggregatorQueue(int capacity
#if RESDB_PROVIDER_VALIDATION_HARNESS
        , Action? backpressureWaitStarted = null
#endif
        )
    {
        this.capacity = capacity;
#if RESDB_PROVIDER_VALIDATION_HARNESS
        this.backpressureWaitStarted = backpressureWaitStarted;
#endif
        logicalSlots = new SemaphoreSlim(capacity, capacity);
        channel = Channel.CreateUnbounded<AggregatorQueuedBatch>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
    }

    public int HighWater => Volatile.Read(ref highWater);

    public long BackpressureWaitCount => Interlocked.Read(ref backpressureWaitCount);

    public long BackpressureWaitMicroseconds => ToMicroseconds(
        Interlocked.Read(ref backpressureWaitStopwatchTicks));

    public long DeclaredWorkBytesHighWater => Interlocked.Read(
        ref queuedWorkBytesHighWater);

    public async ValueTask WriteAsync(
        AggregatorMessage message,
        int operationCount,
        long declaredWorkBytes,
        CancellationToken cancellationToken)
    {
        await WriteBatchAsync(
            new AggregatorQueuedBatch(new[] { message }, operationCount, declaredWorkBytes),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask WriteBatchAsync(
        AggregatorQueuedBatch batch,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(batch);
        if (batch.Messages.Count is < 1 || batch.Messages.Count > capacity)
        {
            throw new AggregatorContractException(
                "producer_batch_queue_capacity",
                "A producer batch must fit the configured logical-message queue capacity.");
        }

        var waited = logicalSlots.CurrentCount < batch.Messages.Count;
        var waitStarted = 0L;
        var acquired = 0;
        if (waited)
        {
            Interlocked.Increment(ref backpressureWaitCount);
#if RESDB_PROVIDER_VALIDATION_HARNESS
            backpressureWaitStarted?.Invoke();
#endif
            waitStarted = Stopwatch.GetTimestamp();
        }
        try
        {
            using var linkedCancellation = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken,
                completionCancellation.Token);
            while (acquired < batch.Messages.Count)
            {
                await logicalSlots.WaitAsync(linkedCancellation.Token).ConfigureAwait(false);
                acquired++;
            }

            lock (sync)
            {
                if (!channel.Writer.TryWrite(batch))
                {
                    ThrowCompleted();
                }

                occupancy += batch.Messages.Count;
                queuedWorkBytes = checked(queuedWorkBytes + batch.DeclaredWorkBytes);
                highWater = Math.Max(highWater, occupancy);
                queuedWorkBytesHighWater = Math.Max(
                    queuedWorkBytesHighWater,
                    queuedWorkBytes);
                acquired = 0;
            }
        }
        catch (OperationCanceledException) when (
            completionCancellation.IsCancellationRequested &&
            !cancellationToken.IsCancellationRequested)
        {
            ThrowCompleted();
        }
        finally
        {
            if (acquired != 0)
            {
                logicalSlots.Release(acquired);
            }
            if (waited)
            {
                Interlocked.Add(
                    ref backpressureWaitStopwatchTicks,
                    Stopwatch.GetTimestamp() - waitStarted);
            }
        }
    }

    public async ValueTask<AggregatorQueuedBatch?> ReadAsync(
        CancellationToken cancellationToken = default)
    {
        while (await channel.Reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false))
        {
            lock (sync)
            {
                if (channel.Reader.TryRead(out var batch))
                {
                    occupancy -= batch.Messages.Count;
                    queuedWorkBytes -= batch.DeclaredWorkBytes;
                    logicalSlots.Release(batch.Messages.Count);
                    return batch;
                }
            }
        }

        return null;
    }

    public async ValueTask<AggregatorQueuedBatch?> ReadUntilAsync(
        long monotonicDeadline,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (TryRead(out var batch))
            {
                return batch;
            }

            var remainingTicks = monotonicDeadline - Stopwatch.GetTimestamp();
            if (remainingTicks <= 0)
            {
                return null;
            }

            using var deadlineCancellation =
                CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadlineCancellation.CancelAfter(TimeSpan.FromSeconds(
                remainingTicks / (double)Stopwatch.Frequency));
            try
            {
                if (!await channel.Reader.WaitToReadAsync(deadlineCancellation.Token)
                        .ConfigureAwait(false))
                {
                    return null;
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return null;
            }
        }
    }

    public bool TryRead(out AggregatorQueuedBatch batch)
    {
        lock (sync)
        {
            if (!channel.Reader.TryRead(out batch!))
            {
                return false;
            }

            occupancy -= batch.Messages.Count;
            queuedWorkBytes -= batch.DeclaredWorkBytes;
            logicalSlots.Release(batch.Messages.Count);
            return true;
        }
    }

    public void Complete(Exception? exception = null)
    {
        lock (sync)
        {
            completionException ??= exception;
        }
        completionCancellation.Cancel();
        channel.Writer.TryComplete(exception);
    }

    private void ThrowCompleted()
    {
        var exception = completionException;
        if (exception != null)
        {
            ExceptionDispatchInfo.Capture(exception).Throw();
        }
        throw new ChannelClosedException();
    }

    private static long ToMicroseconds(long stopwatchTicks) => Math.Max(0,
        checked(stopwatchTicks * 1_000_000L / Stopwatch.Frequency));
}
