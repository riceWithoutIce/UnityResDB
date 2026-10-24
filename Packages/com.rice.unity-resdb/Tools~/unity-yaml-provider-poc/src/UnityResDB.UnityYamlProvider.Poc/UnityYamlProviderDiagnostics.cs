namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record UnityYamlProviderDiagnosticsSnapshot(
    long ParserEventCount,
    long ScalarCount,
    long ProjectedEventCount,
    long SuppressedEventCount,
    long ReferenceCandidateFieldCount)
{
    public static UnityYamlProviderDiagnosticsSnapshot Empty { get; } = new(0, 0, 0, 0, 0);
    public long DocumentCount { get; init; }
    public IReadOnlyList<long> ClassIds { get; init; } = Array.Empty<long>();
    public bool ClassIdsTruncated { get; init; }
}

// Per-resource counters. The instance is created only for the explicit startup
// attribution profile; the default production path pays no event-counter cost.
internal sealed class UnityYamlProviderDiagnostics
{
    private long parserEventCount;
    private long scalarCount;
    private long projectedEventCount;
    private long suppressedEventCount;
    private long referenceCandidateFieldCount;
    private long documentCount;
    private readonly List<long> classIds = new(8);
    private bool classIdsTruncated;

    internal void RecordDocument(long classId)
    {
        documentCount++;
        if (classIds.Contains(classId)) return;
        if (classIds.Count == 8) { classIdsTruncated = true; return; }
        classIds.Add(classId);
    }

    internal void RecordParserEvent(bool scalar)
    {
        parserEventCount++;
        if (scalar) scalarCount++;
    }

    internal void RecordProjectedEvent() => projectedEventCount++;

    internal void RecordSuppressedEvent() => suppressedEventCount++;

    internal void RecordReferenceCandidateField() => referenceCandidateFieldCount++;

    internal UnityYamlProviderDiagnosticsSnapshot Snapshot() => new(
        parserEventCount,
        scalarCount,
        projectedEventCount,
        suppressedEventCount,
        referenceCandidateFieldCount)
    {
        DocumentCount = documentCount, ClassIds = classIds.ToArray(), ClassIdsTruncated = classIdsTruncated
    };
}
