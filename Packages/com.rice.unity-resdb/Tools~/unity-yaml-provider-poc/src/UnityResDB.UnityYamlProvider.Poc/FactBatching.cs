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

internal sealed record FactBatch(
    int Sequence,
    IReadOnlyList<NormalizedReferenceFact> Facts,
    int SerializedByteCount)
{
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
}

internal sealed class FactBatchBuilder
{
    private readonly FactBatchLimits limits;
    private readonly Action<FactBatch> emit;
    private readonly List<NormalizedReferenceFact> facts = new();
    private int serializedBytes = 2;
    private int nextSequence;

    public FactBatchBuilder(FactBatchLimits limits, Action<FactBatch> emit)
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

        var batch = new FactBatch(nextSequence++, facts.ToArray(), serializedBytes);
        batch.SerializeCanonical();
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
