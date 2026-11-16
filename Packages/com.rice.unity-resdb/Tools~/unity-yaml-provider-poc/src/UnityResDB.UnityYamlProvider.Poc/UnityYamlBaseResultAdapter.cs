namespace Rice.UnityResDB.UnityYamlProvider;

internal enum UnityYamlBaseStatus
{
    Complete,
    Incomplete,
    Invalid,
    Unsupported
}

internal sealed record DeferredSemanticDescriptor(
    UnityYamlResourceStrategyIdentity Identity,
    IReadOnlyList<string> DeferredFields)
{
    public void Validate()
    {
        Identity.Validate();
        if (DeferredFields.Count != DeferredFields.Distinct(StringComparer.Ordinal).Count() ||
            DeferredFields.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidOperationException("deferred_fields_invalid");
        }
    }
}

internal sealed record UnityYamlBaseParseResult(
    UnityYamlBaseStatus Status,
    string Reason,
    UnityYamlResourceStrategyIdentity Identity,
    IReadOnlyList<NormalizedReferenceFact> Facts,
    DeferredSemanticDescriptor? DeferredSemantics,
    bool CanCommit,
    bool EnrichmentJobCreated)
{
    public bool IsComplete => Status == UnityYamlBaseStatus.Complete && CanCommit;
}

internal static class UnityYamlBaseResultAdapter
{
    public static UnityYamlBaseParseResult Adapt(
        UnityYamlResourceStrategyLookup lookup,
        UnityYamlResourceStrategyIdentity identity,
        UnityYamlResourceStrategyIdentity expectedIdentity,
        UnityYamlProviderRunResult providerResult,
        IReadOnlyList<ProviderFileMessage> messages,
        FactBatchLimits limits)
    {
        ArgumentNullException.ThrowIfNull(lookup);
        ArgumentNullException.ThrowIfNull(providerResult);
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentNullException.ThrowIfNull(limits);

        var facts = messages.OfType<FactBatchProduced>()
            .SelectMany(value => value.Batch.Facts)
            .ToArray();
        ProviderAttemptTerminal? terminal = null;
        var lifecycleError = (string?)null;
        try
        {
            var lifecycle = new ProviderAttemptLifecycleValidator(limits);
            foreach (var message in messages) terminal = lifecycle.Accept(message) ?? terminal;
        }
        catch (ProviderContractException error)
        {
            lifecycleError = error.Code;
        }

        if (lifecycleError != null || terminal == null)
            return Result(UnityYamlBaseStatus.Invalid, lifecycleError ?? "provider_terminal_missing", identity, facts);

        if (!providerResult.Success || !terminal.CanCommit)
        {
            var cancelled = terminal.Cancelled || providerResult.FailureCode == "cancelled";
            return Result(cancelled ? UnityYamlBaseStatus.Incomplete : UnityYamlBaseStatus.Invalid,
                providerResult.FailureCode ?? terminal.FailureCode ?? "provider_failed", identity, facts);
        }

        if (!lookup.IsRegistered)
            return Result(UnityYamlBaseStatus.Unsupported, lookup.Reason, identity, facts);

        try
        {
            if (!identity.TryValidateAgainst(expectedIdentity, out var drift))
                return Result(UnityYamlBaseStatus.Incomplete, drift, identity, facts);
        }
        catch (InvalidOperationException error)
        {
            return Result(UnityYamlBaseStatus.Incomplete, error.Message, identity, facts);
        }

        var deferred = new DeferredSemanticDescriptor(identity,
            new[] { "resource-specific detailed semantics" });
        deferred.Validate();
        return new(UnityYamlBaseStatus.Complete, "complete", identity, facts, deferred,
            CanCommit: true, EnrichmentJobCreated: false);
    }

    private static UnityYamlBaseParseResult Result(
        UnityYamlBaseStatus status,
        string reason,
        UnityYamlResourceStrategyIdentity identity,
        IReadOnlyList<NormalizedReferenceFact> facts) =>
        new(status, reason, identity, facts, DeferredSemantics: null,
            CanCommit: false, EnrichmentJobCreated: false);
}
