namespace Rice.UnityResDB.UnityYamlProvider;

// Capability limits of the formal entry, independent of validation fixtures.
internal sealed class UnityYamlFormalCollectionBudget
{
    public const int MaximumDepth = 64, MaximumNodes = 65536,
        MaximumEvents = 131072, MaximumDetails = 4096;
    private int events, nodes, depth, details;
    internal void Accept(UnityYamlSyntaxEvent value)
    {
        if (++events > MaximumEvents) Limit("events");
        if (value.Kind is UnityYamlSyntaxEventKind.MappingStart or UnityYamlSyntaxEventKind.SequenceStart)
        {
            if (++depth > MaximumDepth) Limit("depth");
        }
        else if (value.Kind is UnityYamlSyntaxEventKind.MappingEnd or UnityYamlSyntaxEventKind.SequenceEnd) depth--;
        if (value.Kind is UnityYamlSyntaxEventKind.MappingStart or UnityYamlSyntaxEventKind.SequenceStart or UnityYamlSyntaxEventKind.Scalar)
            if (++nodes > MaximumNodes) Limit("nodes");
    }
    internal void Detail() { if (++details > MaximumDetails) Limit("details"); }
    private static void Limit(string kind) => throw new UnityYamlParseException(
        "formal_base_" + kind + "_limit", "Formal Base collection exceeded " + kind + " capability.");
}

internal static class UnityYamlFormalBaseProducer
{
    internal const long MaximumSourceBytes = 1024 * 1024;
    internal const long MaximumMetaBytes = 64 * 1024;
    internal const int MaximumResources = 128;
    internal const long MaximumTotalSourceBytes = 32 * 1024 * 1024;

    internal static UnityYamlSemanticCandidate.Run Execute(TextReader source, string path,
        UnityYamlResourceStrategyIdentity identity, string attemptId, FactBatchLimits limits,
        CancellationToken cancellation)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(attemptId);
        cancellation.ThrowIfCancellationRequested();
        return UnityYamlSemanticCandidate.ExecuteCore(source, path, identity, identity,
            attemptId, limits, new UnityYamlFormalCollectionBudget(), cancellation);
    }
}
