namespace Rice.UnityResDB.UnityYamlProvider;

internal abstract record ProviderFileMessage(
    string AttemptId,
    string SourcePath);

internal sealed record FileStarted(
    string AttemptId,
    string SourcePath,
    string SourceGuid,
    string Provider,
    string RegistryVersion)
    : ProviderFileMessage(AttemptId, SourcePath);

internal sealed record FactBatchProduced(
    string AttemptId,
    string SourcePath,
    FactBatch Batch)
    : ProviderFileMessage(AttemptId, SourcePath);

internal sealed record FileCompleted(
    string AttemptId,
    string SourcePath,
    int BatchCount,
    int FactCount,
    long SerializedFactBytes)
    : ProviderFileMessage(AttemptId, SourcePath);

internal sealed record FileFailed(
    string AttemptId,
    string SourcePath,
    string FailureCode,
    string FailureMessage,
    bool Cancelled,
    int ProvisionalBatchCount,
    int ProvisionalFactCount)
    : ProviderFileMessage(AttemptId, SourcePath);

internal sealed record ProviderAttemptTerminal(
    bool CanCommit,
    bool Cancelled,
    string? FailureCode,
    int BatchCount,
    int FactCount,
    long SerializedFactBytes);

internal sealed class ProviderFileAttempt
{
    private readonly string attemptId;
    private readonly string sourcePath;
    private readonly string sourceGuid;
    private readonly Action<ProviderFileMessage> emit;
    private readonly FactBatchBuilder batchBuilder;
    private bool terminal;
    private int emittedBatchCount;
    private int emittedFactCount;
    private long emittedSerializedBytes;

    public ProviderFileAttempt(
        string attemptId,
        string sourcePath,
        string sourceGuid,
        string provider,
        FactBatchLimits limits,
        Action<ProviderFileMessage> emit)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(attemptId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceGuid);
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        if (Path.IsPathFullyQualified(sourcePath))
        {
            throw new ArgumentException(
                "Provider attempts accept project-relative logical paths.",
                nameof(sourcePath));
        }

        this.attemptId = attemptId;
        this.sourcePath = sourcePath;
        this.sourceGuid = UnityGuid.NormalizeNonZero(sourceGuid, nameof(sourceGuid));
        this.emit = emit ?? throw new ArgumentNullException(nameof(emit));
        batchBuilder = new FactBatchBuilder(limits, EmitBatch);

        emit(new FileStarted(
            attemptId,
            sourcePath,
            this.sourceGuid,
            provider,
            UnityYamlExtensionRegistry.RegistryVersion));
    }

    public int BufferedFactCount => batchBuilder.BufferedFactCount;

    public int EmittedBatchCount => emittedBatchCount;

    public int EmittedFactCount => emittedFactCount;

    public long EmittedSerializedFactBytes => emittedSerializedBytes;

    public void WriteFact(NormalizedReferenceFact fact)
    {
        EnsureActive();
        ArgumentNullException.ThrowIfNull(fact);
        if (!string.Equals(fact.SourceGuid, sourceGuid, StringComparison.Ordinal))
        {
            throw new ProviderContractException(
                "source_guid_mismatch",
                "A Provider attempt cannot emit a fact for another source GUID.");
        }

        if (!string.Equals(fact.Evidence.SourcePath, sourcePath, StringComparison.Ordinal))
        {
            throw new ProviderContractException(
                "source_path_mismatch",
                "A Provider attempt cannot emit evidence for another source path.");
        }

        batchBuilder.Add(fact);
    }

    public void Complete()
    {
        EnsureActive();
        batchBuilder.Flush();
        terminal = true;
        emit(new FileCompleted(
            attemptId,
            sourcePath,
            emittedBatchCount,
            emittedFactCount,
            emittedSerializedBytes));
    }

    public void Fail(string failureCode, string failureMessage, bool cancelled = false)
    {
        EnsureActive();
        ArgumentException.ThrowIfNullOrWhiteSpace(failureCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(failureMessage);
        batchBuilder.Discard();
        terminal = true;
        emit(new FileFailed(
            attemptId,
            sourcePath,
            failureCode,
            failureMessage,
            cancelled,
            emittedBatchCount,
            emittedFactCount));
    }

    private void EmitBatch(FactBatch batch)
    {
        emittedBatchCount++;
        emittedFactCount = checked(emittedFactCount + batch.Facts.Count);
        emittedSerializedBytes = checked(emittedSerializedBytes + batch.SerializedByteCount);
        emit(new FactBatchProduced(attemptId, sourcePath, batch));
    }

    private void EnsureActive()
    {
        if (terminal)
        {
            throw new ProviderContractException(
                "attempt_already_terminal",
                "A Provider attempt cannot emit after its terminal message.");
        }
    }
}

internal sealed class ProviderAttemptLifecycleValidator
{
    private readonly FactBatchLimits limits;
    private string? attemptId;
    private string? sourcePath;
    private bool started;
    private bool terminal;
    private int nextBatchSequence;
    private int batchCount;
    private int factCount;
    private long serializedFactBytes;

    public ProviderAttemptLifecycleValidator(FactBatchLimits limits)
    {
        this.limits = (limits ?? throw new ArgumentNullException(nameof(limits))).Validate();
    }

    public ProviderAttemptTerminal? Accept(ProviderFileMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (terminal)
        {
            throw new ProviderContractException(
                "message_after_terminal",
                "No Provider message is allowed after FileCompleted or FileFailed.");
        }

        if (message is FileStarted fileStarted)
        {
            if (started)
            {
                throw new ProviderContractException(
                    "duplicate_file_started",
                    "A Provider attempt has exactly one FileStarted message.");
            }

            started = true;
            attemptId = fileStarted.AttemptId;
            sourcePath = fileStarted.SourcePath;
            return null;
        }

        EnsureStartedAndIdentity(message);
        if (message is FactBatchProduced produced)
        {
            if (produced.Batch.Sequence != nextBatchSequence++)
            {
                throw new ProviderContractException(
                    "batch_sequence_mismatch",
                    "FactBatch sequences must be contiguous and zero-based per attempt.");
            }

            if (produced.Batch.Facts.Count < 1 ||
                produced.Batch.Facts.Count > limits.MaximumFactCount ||
                produced.Batch.SerializedByteCount > limits.MaximumSerializedBytes)
            {
                throw new ProviderContractException(
                    "batch_limit_violation",
                    "FactBatch exceeded its configured count or serialized-byte limit.");
            }

            produced.Batch.ValidateCanonicalSize();
            batchCount++;
            factCount = checked(factCount + produced.Batch.Facts.Count);
            serializedFactBytes = checked(
                serializedFactBytes + produced.Batch.SerializedByteCount);
            return null;
        }

        terminal = true;
        if (message is FileCompleted completed)
        {
            AssertTerminalCounts(
                completed.BatchCount,
                completed.FactCount,
                completed.SerializedFactBytes);
            return new ProviderAttemptTerminal(
                CanCommit: true,
                Cancelled: false,
                FailureCode: null,
                batchCount,
                factCount,
                serializedFactBytes);
        }

        if (message is FileFailed failed)
        {
            if (failed.ProvisionalBatchCount != batchCount ||
                failed.ProvisionalFactCount != factCount)
            {
                throw new ProviderContractException(
                    "failed_attempt_count_mismatch",
                    "FileFailed did not account for every provisional batch and fact.");
            }

            return new ProviderAttemptTerminal(
                CanCommit: false,
                failed.Cancelled,
                failed.FailureCode,
                batchCount,
                factCount,
                serializedFactBytes);
        }

        throw new ProviderContractException(
            "unknown_provider_message",
            $"Unsupported Provider message: {message.GetType().Name}");
    }

    private void EnsureStartedAndIdentity(ProviderFileMessage message)
    {
        if (!started)
        {
            throw new ProviderContractException(
                "file_started_required",
                "FileStarted must be the first Provider message.");
        }

        if (!string.Equals(message.AttemptId, attemptId, StringComparison.Ordinal) ||
            !string.Equals(message.SourcePath, sourcePath, StringComparison.Ordinal))
        {
            throw new ProviderContractException(
                "attempt_identity_mismatch",
                "All Provider messages must belong to the same file attempt.");
        }
    }

    private void AssertTerminalCounts(
        int terminalBatchCount,
        int terminalFactCount,
        long terminalSerializedBytes)
    {
        if (terminalBatchCount != batchCount ||
            terminalFactCount != factCount ||
            terminalSerializedBytes != serializedFactBytes)
        {
            throw new ProviderContractException(
                "completed_attempt_count_mismatch",
                "FileCompleted did not account for every provisional batch and fact.");
        }
    }
}
