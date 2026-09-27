using System.Diagnostics;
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
    long WriterOperationCount,
    long WriterOperationMicroseconds,
    long TransactionCount,
    long CommitCount);

internal sealed record AggregatorRunMetrics(
    int ChannelCapacity,
    int QueueHighWater,
    long BackpressureWaitCount,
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
    AggregatorResourceMeasurement Resources);

internal sealed record AggregatorRunResult(
    string DatabasePath,
    StagingDatabaseSnapshot Database,
    AggregatorRunMetrics Metrics);

internal sealed class SingleWriterFactAggregator : IAsyncDisposable
{
    private readonly AggregatorLimits limits;
    private readonly BoundedAggregatorQueue queue;
    private readonly AggregatorDatabase database;
    private readonly CancellationToken cancellationToken;
    private readonly AggregatorTransactionBatchPolicy transactionBatchPolicy;
    private readonly Task writerStartGate;
    private readonly Action<int>? batchMessageProcessed;
    private readonly Action<int>? transactionBatchCommitted;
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
        string coverageSchema = AggregatorDatabase.CoverageSchema)
    {
        this.limits = (limits ?? throw new ArgumentNullException(nameof(limits))).Validate();
        this.cancellationToken = cancellationToken;
        this.transactionBatchPolicy = (transactionBatchPolicy ??
            AggregatorTransactionBatchPolicy.Default).Validate(this.limits);
        this.writerStartGate = writerStartGate ?? Task.CompletedTask;
        this.batchMessageProcessed = batchMessageProcessed;
        this.transactionBatchCommitted = transactionBatchCommitted;
        resourceBefore = ResourceSnapshot.Capture(process);
        queue = new BoundedAggregatorQueue(this.limits.ChannelCapacity);
        database = new AggregatorDatabase(databasePath, baseline, coverageSchema);
        worker = Task.Run(RunWorkerAsync);
    }

    internal long CurrentBackpressureWaitCount => queue.BackpressureWaitCount;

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
            Interlocked.Read(ref writerOperationCount),
            ToMicroseconds(Interlocked.Read(ref writerOperationStopwatchTicks)),
            database.TransactionCount,
            database.CommitCount);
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

        await queue.WriteAsync(message, cancellationToken).ConfigureAwait(false);
        Interlocked.Increment(ref publishedMessageCount);
    }

    public async Task<AggregatorRunResult> CompleteAsync()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (!completionRequested)
        {
            completionRequested = true;
            queue.Complete();
        }

        return await worker.ConfigureAwait(false);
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
            process.Dispose();
        }
    }

    private async Task<AggregatorRunResult> RunWorkerAsync()
    {
        try
        {
            await writerStartGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            AggregatorMessage? pendingMessage = null;
            while (true)
            {
                var message = pendingMessage;
                pendingMessage = null;
                if (message == null)
                {
                    message = await queue.ReadAsync(cancellationToken).ConfigureAwait(false);
                    if (message == null)
                    {
                        break;
                    }
                }

                var batch = new List<AggregatorMessage>(
                    transactionBatchPolicy.MaximumOperationCount);
                var operationCount = TransactionOperationCount(message);
                var workBytes = TransactionWorkBytes(message);
                RequireWithinTransactionWorkLimit(workBytes);
                batch.Add(message);

                while (batch.Count < AggregatorTransactionBatchPolicy.HardMaximumOperationCount &&
                       operationCount < transactionBatchPolicy.MaximumOperationCount &&
                       queue.TryRead(out var available))
                {
                    var availableOperations = TransactionOperationCount(available);
                    var availableWorkBytes = TransactionWorkBytes(available);
                    RequireWithinTransactionWorkLimit(availableWorkBytes);
                    if (checked(operationCount + availableOperations) >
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
                }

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

            var snapshot = InWriterOperation(database.ValidateAndSnapshot);
            var runtimeMetrics = CaptureMetrics();
            stopwatch.Stop();
            var resources = MeasureResources();
            return new AggregatorRunResult(
                database.DatabasePath,
                snapshot,
                new AggregatorRunMetrics(
                    limits.ChannelCapacity,
                    queue.HighWater,
                    queue.BackpressureWaitCount,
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
                    resources));
        }
        catch (Exception exception)
        {
            queue.Complete(exception);
            throw;
        }
    }

    private void ProcessMessage(AggregatorMessage message)
    {
        switch (message)
        {
            case AssetIdentityAccepted accepted:
                RequireCandidateCatalogOpen();
                InWriterOperation(() => database.AcceptIdentity(
                    accepted.Identity ?? throw new AggregatorContractException(
                        "missing_identity",
                        "AssetIdentityAccepted requires an identity.")));
                Interlocked.Increment(ref identityCount);
                return;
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
                InWriterOperation(() => database.AcceptProvisionalIdentity(pending));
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
                InWriterOperation(() => database.FinalizeIdentity(identity));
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
            case TargetCatalogBatchAccepted catalog:
                AcceptTargetCatalogBatch(catalog);
                return;
            case CandidateCatalogCompleted completed:
                CompleteCandidateCatalog(completed);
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

        InWriterOperation(() => database.AcceptTargetCatalogBatch(batch));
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

        InWriterOperation(() => database.StartAttempt(message));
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

        InWriterOperation(() => database.WriteBatch(attempt.Started, message));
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
        InWriterOperation(() => database.CompleteAttempt(attempt.Started, message));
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

        InWriterOperation(() => database.FailAttempt(attempt.Started, message));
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

    private void InWriterOperation(Action action)
    {
        InWriterOperation(() =>
        {
            action();
            return true;
        });
    }

    private TResult InWriterOperation<TResult>(Func<TResult> action)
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
            Interlocked.Add(
                ref writerOperationStopwatchTicks,
                Stopwatch.GetTimestamp() - started);
        }
    }

    private void ReplaceIdentity(AssetIdentityInput identity)
    {
        ArgumentNullException.ThrowIfNull(identity);
        RequireNoOpenAttempt(identity.SourcePath, identity.Guid);
        var mutation = InWriterOperation(() => database.ReplaceIdentity(identity));
        ApplyRemovedIdentities(mutation.RemovedGuids);
        Interlocked.Increment(ref identityCount);
    }

    private void ReplaceProvisionalIdentity(ProvisionalAssetIdentityInput identity)
    {
        ArgumentNullException.ThrowIfNull(identity);
        RequireNoOpenAttempt(identity.SourcePath, identity.Guid);
        var mutation = InWriterOperation(() => database.ReplaceProvisionalIdentity(identity));
        ApplyRemovedIdentities(mutation.RemovedGuids);
        provisionalIdentities.Add(identity.Guid);
        Interlocked.Increment(ref identityCount);
    }

    private void RemoveContribution(string sourcePath)
    {
        AggregatorValue.RequireLogicalPath(sourcePath, nameof(sourcePath));
        RequireNoOpenAttempt(sourcePath, guid: null);
        var mutation = InWriterOperation(() => database.RemoveAssetContribution(sourcePath));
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

internal sealed class BoundedAggregatorQueue
{
    private readonly object sync = new();
    private readonly Channel<AggregatorMessage> channel;
    private int occupancy;
    private int highWater;
    private long backpressureWaitCount;

    public BoundedAggregatorQueue(int capacity)
    {
        channel = Channel.CreateBounded<AggregatorMessage>(new BoundedChannelOptions(capacity)
        {
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false,
            FullMode = BoundedChannelFullMode.Wait
        });
    }

    public int HighWater => Volatile.Read(ref highWater);

    public long BackpressureWaitCount => Interlocked.Read(ref backpressureWaitCount);

    public async ValueTask WriteAsync(
        AggregatorMessage message,
        CancellationToken cancellationToken)
    {
        var waited = false;
        while (true)
        {
            lock (sync)
            {
                if (channel.Writer.TryWrite(message))
                {
                    occupancy++;
                    highWater = Math.Max(highWater, occupancy);
                    return;
                }
            }

            if (!waited)
            {
                Interlocked.Increment(ref backpressureWaitCount);
                waited = true;
            }

            if (!await channel.Writer.WaitToWriteAsync(cancellationToken).ConfigureAwait(false))
            {
                throw new ChannelClosedException();
            }
        }
    }

    public async ValueTask<AggregatorMessage?> ReadAsync(
        CancellationToken cancellationToken = default)
    {
        while (await channel.Reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false))
        {
            lock (sync)
            {
                if (channel.Reader.TryRead(out var message))
                {
                    occupancy--;
                    return message;
                }
            }
        }

        return null;
    }

    public bool TryRead(out AggregatorMessage message)
    {
        lock (sync)
        {
            if (!channel.Reader.TryRead(out message!))
            {
                return false;
            }

            occupancy--;
            return true;
        }
    }

    public void Complete(Exception? exception = null)
    {
        channel.Writer.TryComplete(exception);
    }
}
