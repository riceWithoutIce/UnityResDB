namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record FactBatchLimits(int MaximumFactCount, int MaximumSerializedBytes)
{
    public FactBatchLimits Validate()
    {
        if (MaximumFactCount < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumFactCount),
                "A FactBatch must allow at least one fact.");
        }

        if (MaximumSerializedBytes < 2)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumSerializedBytes),
                "A serialized FactBatch must allow its JSON array envelope.");
        }

        return this;
    }
}

internal sealed class FactBatch
{
    // Only the nested builder can establish reusable evidence. Every canonical
    // field is immutable; the copied array never escapes its read-only wrapper.
    private readonly int? establishedByteCount;

    public FactBatch(int sequence, IReadOnlyList<NormalizedReferenceFact> facts,
        int serializedByteCount)
    {
        Sequence = sequence;
        Facts = Array.AsReadOnly(facts.ToArray());
        SerializedByteCount = serializedByteCount;
    }

    private FactBatch(int sequence, List<NormalizedReferenceFact> facts, int bytes)
        : this(sequence, (IReadOnlyList<NormalizedReferenceFact>)facts, bytes)
    {
        establishedByteCount = bytes;
    }

    public int Sequence { get; }
    public IReadOnlyList<NormalizedReferenceFact> Facts { get; }
    public int SerializedByteCount { get; }

    public void ValidateCanonicalSize()
    {
        if (establishedByteCount == null) _ = SerializeCanonical();
    }

    public byte[] SerializeCanonical()
    {
        var bytes = ProviderFactJson.SerializeBatch(Facts);
        if (bytes.Length != SerializedByteCount)
        {
            throw new ProviderContractException(
                "batch_byte_count_mismatch",
                $"Declared {SerializedByteCount} bytes but serialized {bytes.Length} bytes.");
        }

        return bytes;
    }
    internal class Builder
    {
    private readonly FactBatchLimits limits;
    private readonly Action<FactBatch> emit;
    private readonly List<NormalizedReferenceFact> facts = new();
    private int serializedBytes = 2;
    private int nextSequence;

    public Builder(FactBatchLimits limits, Action<FactBatch> emit)
    {
        this.limits = (limits ?? throw new ArgumentNullException(nameof(limits))).Validate();
        this.emit = emit ?? throw new ArgumentNullException(nameof(emit));
    }

    public int BufferedFactCount => facts.Count;

    public int BufferedSerializedBytes => serializedBytes;

    public void Add(NormalizedReferenceFact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);
        var factBytes = ProviderFactJson.SerializeFact(fact).Length;
        var singleFactBatchBytes = checked(factBytes + 2);
        if (singleFactBatchBytes > limits.MaximumSerializedBytes)
        {
            throw new ProviderContractException(
                "oversized_fact",
                $"One fact requires {singleFactBatchBytes} serialized bytes; " +
                $"the FactBatch limit is {limits.MaximumSerializedBytes} bytes.");
        }

        var separatorBytes = facts.Count == 0 ? 0 : 1;
        var wouldExceedCount = facts.Count == limits.MaximumFactCount;
        var wouldExceedBytes = checked(serializedBytes + separatorBytes + factBytes) >
            limits.MaximumSerializedBytes;
        if (facts.Count != 0 && (wouldExceedCount || wouldExceedBytes))
        {
            Flush();
            separatorBytes = 0;
        }

        facts.Add(fact);
        serializedBytes = checked(serializedBytes + separatorBytes + factBytes);
    }

    public void Flush()
    {
        if (facts.Count == 0)
        {
            return;
        }

        var batch = new FactBatch(nextSequence++, facts, serializedBytes);
        emit(batch);
        facts.Clear();
        serializedBytes = 2;
    }

    public void Discard()
    {
        facts.Clear();
        serializedBytes = 2;
    }
    }
}

internal sealed class FactBatchBuilder : FactBatch.Builder
{
    public FactBatchBuilder(FactBatchLimits limits, Action<FactBatch> emit)
        : base(limits, emit) { }
}
