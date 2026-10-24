using System.Diagnostics;
using Provider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.FactAggregator;

internal sealed class ProviderAttemptAggregatorBridge
{
    private readonly SingleWriterFactAggregator aggregator;
    private readonly FactBatchLimits aggregatorFactLimits;
    private readonly CancellationToken publicationCancellationToken;
    private readonly ProviderBridgeWaitMeasurement? waitMeasurement;
    private string? attemptId;
    private string? sourcePath;
    private bool started;
    private bool terminal;
    private int nextBatchSequence;
    private int batchCount;
    private int factCount;
    private long providerSerializedFactBytes;
    private long aggregatorSerializedFactBytes;

    public ProviderAttemptAggregatorBridge(
        SingleWriterFactAggregator aggregator,
        FactBatchLimits aggregatorFactLimits,
        CancellationToken publicationCancellationToken = default,
        ProviderBridgeWaitMeasurement? waitMeasurement = null)
    {
        this.aggregator = aggregator ?? throw new ArgumentNullException(nameof(aggregator));
        this.aggregatorFactLimits = (aggregatorFactLimits ??
            throw new ArgumentNullException(nameof(aggregatorFactLimits))).Validate();
        this.publicationCancellationToken = publicationCancellationToken;
        this.waitMeasurement = waitMeasurement;
    }

    public int BatchCount => batchCount;

    public int FactCount => factCount;

    public long ProviderSerializedFactBytes => providerSerializedFactBytes;

    public long AggregatorSerializedFactBytes => aggregatorSerializedFactBytes;

    public bool IsTerminal => terminal;

    public void Accept(
        Provider.ProviderFileMessage message,
        ProviderAttemptEvidence? terminalEvidence = null)
    {
        ArgumentNullException.ThrowIfNull(message);
        publicationCancellationToken.ThrowIfCancellationRequested();
        if (terminal)
        {
            throw new AggregatorContractException(
                "provider_bridge_message_after_terminal",
                "The Provider bridge received a message after its terminal state.");
        }

        switch (message)
        {
            case Provider.FileStarted value:
                RequireNoTerminalEvidence(terminalEvidence);
                AcceptStarted(value);
                return;
            case Provider.FactBatchProduced value:
                RequireNoTerminalEvidence(terminalEvidence);
                AcceptBatch(value);
                return;
            case Provider.FileCompleted value:
                AcceptCompleted(value, terminalEvidence);
                return;
            case Provider.FileFailed value:
                AcceptFailed(value, terminalEvidence);
                return;
            default:
                throw new AggregatorContractException(
                    "provider_bridge_unknown_message",
                    "The Provider bridge received an unsupported message type.");
        }
    }

    private void AcceptStarted(Provider.FileStarted message)
    {
        if (started)
        {
            throw new AggregatorContractException(
                "provider_bridge_duplicate_start",
                "A Provider bridge accepts exactly one FileStarted message.");
        }

        Publish(new ProviderFileStarted(
            message.AttemptId,
            message.SourcePath,
            message.SourceGuid,
            message.Provider,
            message.RegistryVersion));
        attemptId = message.AttemptId;
        sourcePath = message.SourcePath;
        started = true;
    }

    private void AcceptBatch(Provider.FactBatchProduced message)
    {
        RequireActiveIdentity(message);
        if (message.Batch.Sequence != nextBatchSequence)
        {
            throw new AggregatorContractException(
                "provider_bridge_batch_sequence",
                "Provider FactBatch sequences must be contiguous and zero-based.");
        }

        message.Batch.ValidateCanonicalSize();
        var facts = message.Batch.Facts.Select(ConvertFact).ToArray();
        // ConvertFact has already materialized a private array for this bridge;
        // transfer that ownership instead of copying the same array again.
        var batch = FactBatchInput.CreateOwned(message.Batch.Sequence, facts)
            .Validate(aggregatorFactLimits);
        Publish(new FactBatchProduced(message.AttemptId, message.SourcePath, batch));
        nextBatchSequence++;
        batchCount++;
        factCount = checked(factCount + facts.Length);
        providerSerializedFactBytes = checked(
            providerSerializedFactBytes + message.Batch.SerializedByteCount);
        aggregatorSerializedFactBytes = checked(
            aggregatorSerializedFactBytes + batch.SerializedByteCount);
    }

    private void AcceptCompleted(
        Provider.FileCompleted message,
        ProviderAttemptEvidence? evidence)
    {
        RequireActiveIdentity(message);
        if (message.BatchCount != batchCount ||
            message.FactCount != factCount ||
            message.SerializedFactBytes != providerSerializedFactBytes)
        {
            throw new AggregatorContractException(
                "provider_bridge_completed_counts",
                "Provider FileCompleted counts differ from the bridged FactBatch stream.");
        }

        Publish(new ProviderFileCompleted(
            message.AttemptId,
            message.SourcePath,
            batchCount,
            factCount,
            aggregatorSerializedFactBytes,
            (evidence ?? ProviderAttemptEvidence.Empty).Validate()));
        terminal = true;
    }

    private void AcceptFailed(
        Provider.FileFailed message,
        ProviderAttemptEvidence? evidence)
    {
        RequireActiveIdentity(message);
        if (message.ProvisionalBatchCount != batchCount ||
            message.ProvisionalFactCount != factCount)
        {
            throw new AggregatorContractException(
                "provider_bridge_failed_counts",
                "Provider FileFailed counts differ from the bridged provisional stream.");
        }

        Publish(new ProviderFileFailed(
            message.AttemptId,
            message.SourcePath,
            message.FailureCode,
            message.FailureMessage,
            message.Cancelled,
            batchCount,
            factCount,
            (evidence ?? ProviderAttemptEvidence.Empty).Validate()));
        terminal = true;
    }

    private static void RequireNoTerminalEvidence(ProviderAttemptEvidence? evidence)
    {
        if (evidence != null)
        {
            throw new AggregatorContractException(
                "provider_bridge_evidence_before_terminal",
                "Provider attempt evidence may only accompany a terminal message.");
        }
    }

    private void RequireActiveIdentity(Provider.ProviderFileMessage message)
    {
        if (!started)
        {
            throw new AggregatorContractException(
                "provider_bridge_start_required",
                "FileStarted must be the first Provider bridge message.");
        }

        if (!string.Equals(message.AttemptId, attemptId, StringComparison.Ordinal) ||
            !string.Equals(message.SourcePath, sourcePath, StringComparison.Ordinal))
        {
            throw new AggregatorContractException(
                "provider_bridge_attempt_identity",
                "Provider messages changed attempt identity while crossing the bridge.");
        }
    }

    private void Publish(AggregatorMessage message)
    {
        var publication = aggregator.PublishAsync(message, publicationCancellationToken);
        if (waitMeasurement == null)
            publication.AsTask().GetAwaiter().GetResult();
        else
            waitMeasurement.GetResult(publication);
    }

    private static ReferenceFactInput ConvertFact(Provider.NormalizedReferenceFact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);
        if (fact.TargetState != Provider.ReferenceTargetState.Unresolved)
        {
            throw new AggregatorContractException(
                "provider_bridge_resolved_target",
                "Only unresolved Provider facts may cross into the Aggregator.");
        }

        var document = fact.Evidence.SourceDocument == null
            ? null
            : new SourceDocumentIdentity(
                fact.Evidence.SourceDocument.DocumentIndex,
                fact.Evidence.SourceDocument.ClassId,
                fact.Evidence.SourceDocument.Anchor,
                fact.Evidence.SourceDocument.Stripped);
        return new ReferenceFactInput(
            fact.SourceGuid,
            fact.TargetGuid,
            ConvertRelation(fact.Relation),
            new ReferenceEvidenceInput(
                fact.Evidence.SourcePath,
                fact.Evidence.Provider,
                document,
                fact.Evidence.FieldPath,
                fact.Evidence.SourceLine,
                fact.Evidence.SourceColumn,
                fact.Evidence.TargetFileId,
                fact.Evidence.SerializedType,
                MetaFirst: null));
    }

    private static ReferenceRelation ConvertRelation(Provider.ReferenceRelation relation)
    {
        return relation switch
        {
            Provider.ReferenceRelation.MaterialShader => ReferenceRelation.MaterialShader,
            Provider.ReferenceRelation.ComponentScript => ReferenceRelation.ComponentScript,
            Provider.ReferenceRelation.PrefabSource => ReferenceRelation.PrefabSource,
            Provider.ReferenceRelation.MetaExternalObject => ReferenceRelation.MetaExternalObject,
            Provider.ReferenceRelation.SerializedReference => ReferenceRelation.SerializedReference,
            _ => throw new AggregatorContractException(
                "provider_bridge_relation",
                "Provider emitted an unsupported reference relation.")
        };
    }
}

// Caller-side synchronous wait, including scheduler resumption. This is not the
// Aggregator's queue-only backpressure interval and must not be added to it.
internal sealed class ProviderBridgeWaitMeasurement
{
    private long count;
    private long stopwatchTicks;
    public long Count => Interlocked.Read(ref count);
    public long StopwatchTicks => Interlocked.Read(ref stopwatchTicks);

    public void GetResult(ValueTask publication)
    {
        var task = publication.AsTask();
        if (task.IsCompleted)
        {
            task.GetAwaiter().GetResult();
            return;
        }
        var started = Stopwatch.GetTimestamp();
        Interlocked.Increment(ref count);
        try { task.GetAwaiter().GetResult(); }
        finally
        {
            Interlocked.Add(ref stopwatchTicks, Math.Max(0, Stopwatch.GetTimestamp() - started));
        }
    }
}
