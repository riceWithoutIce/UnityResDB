namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record UnityYamlProviderRunResult(
    bool Success,
    string? FailureCode,
    string? FailureMessage,
    UnityYamlParseSummary? SyntaxSummary,
    int OccurrenceCount,
    int FactCount,
    int DiagnosticCount,
    int MaximumRetainedContainerDepth,
    int MaximumRetainedReferenceScalars,
    UnityYamlProviderDiagnosticsSnapshot? Diagnostics = null)
{
    public int BatchCount { get; init; }
    public long SerializedFactBytes { get; init; }
    public int PathMaterializationCount { get; init; }
    public int SkippedValueEventCount { get; init; }
}

internal sealed class UnityYamlReferenceProvider
{
    private readonly YamlDotNetUnitySyntaxParser syntaxParser;
    private readonly UnityYamlProviderDiagnostics? diagnostics;

    public UnityYamlReferenceProvider()
        : this(new YamlDotNetUnitySyntaxParser(), null)
    {
    }

    internal UnityYamlReferenceProvider(UnityYamlProviderDiagnostics diagnostics)
        : this(new YamlDotNetUnitySyntaxParser(), diagnostics)
    {
    }

    internal UnityYamlReferenceProvider(YamlDotNetUnitySyntaxParser syntaxParser)
        : this(syntaxParser, null)
    {
    }

    private UnityYamlReferenceProvider(
        YamlDotNetUnitySyntaxParser syntaxParser,
        UnityYamlProviderDiagnostics? diagnostics)
    {
        this.syntaxParser = syntaxParser ?? throw new ArgumentNullException(
            nameof(syntaxParser));
        this.diagnostics = diagnostics;
    }

    public UnityYamlProviderRunResult Execute(
        TextReader source,
        string attemptId,
        string sourcePath,
        string sourceGuid,
        FactBatchLimits batchLimits,
        Action<ProviderFileMessage> messageSink,
        Action<ReferenceDiagnostic>? diagnosticSink,
        CancellationToken cancellationToken)
    {
        return Execute(
            source,
            attemptId,
            sourcePath,
            sourceGuid,
            batchLimits,
            messageSink,
            diagnosticSink,
            cancellationToken,
            coordinateMap: null);
    }

    public UnityYamlProviderRunResult Execute(
        TextReader source,
        string attemptId,
        string sourcePath,
        string sourceGuid,
        FactBatchLimits batchLimits,
        Action<ProviderFileMessage> messageSink,
        Action<ReferenceDiagnostic>? diagnosticSink,
        CancellationToken cancellationToken,
        UnityYamlCoordinateMap? coordinateMap,
        bool retainDocumentSummaries = false,
        UnityYamlResourceProfile resourceProfile = UnityYamlResourceProfile.Default)
    {
        ArgumentNullException.ThrowIfNull(source);
        var route = UnityYamlExtensionRegistry.Select(sourcePath);
        if (route.SourceProvider != SourceProviderKind.UnityYaml)
        {
            throw new ArgumentException(
                $"Source path does not route to the Unity YAML Provider: {sourcePath}",
                nameof(sourcePath));
        }

        var normalizedSourceGuid = UnityGuid.NormalizeNonZero(sourceGuid, nameof(sourceGuid));
        var attempt = new ProviderFileAttempt(
            attemptId,
            sourcePath,
            normalizedSourceGuid,
            "unity_yaml_v1",
            batchLimits,
            messageSink);
        var consumer = new UnityYamlReferenceEventConsumer(
            normalizedSourceGuid,
            sourcePath,
            new ReferenceFactNormalizer(),
            attempt.WriteFact,
            diagnosticSink ?? (_ => { }),
            diagnostics);
        UnityYamlParseOutcome syntaxOutcome;
        try
        {
            syntaxOutcome = syntaxParser.ParseReferences(
                source,
                coordinateMap == null
                    ? consumer.Accept
                    : value => consumer.Accept(coordinateMap.Transform(value)),
                cancellationToken,
                retainDocumentSummaries: retainDocumentSummaries,
                providerDiagnostics: diagnostics,
                resourceProfile: resourceProfile);
        }
        catch (ProviderContractException exception)
        {
            attempt.Fail(exception.Code, exception.Message);
            return Failed(exception.Code, exception.Message, consumer, attempt, diagnostics);
        }

        if (!syntaxOutcome.Success)
        {
            var failureCode = syntaxOutcome.FailureCode ?? "unknown_parse_failure";
            var failureMessage = syntaxOutcome.FailureMessage ?? "Unity YAML parse failed.";
            attempt.Fail(
                failureCode,
                failureMessage,
                cancelled: string.Equals(failureCode, "cancelled", StringComparison.Ordinal));
            return Failed(failureCode, failureMessage, consumer, attempt, diagnostics);
        }

        attempt.Complete();
        return new UnityYamlProviderRunResult(
            true,
            null,
            null,
            syntaxOutcome.Summary,
            consumer.OccurrenceCount,
            consumer.FactCount,
            consumer.DiagnosticCount,
            consumer.MaximumRetainedContainerDepth,
            consumer.MaximumRetainedReferenceScalars,
            diagnostics?.Snapshot())
        {
            BatchCount = attempt.EmittedBatchCount,
            SerializedFactBytes = checked((int)attempt.EmittedSerializedFactBytes),
            PathMaterializationCount = consumer.PathMaterializationCount,
            SkippedValueEventCount = consumer.SkippedValueEventCount
        };
    }

    private static UnityYamlProviderRunResult Failed(
        string failureCode,
        string failureMessage,
        UnityYamlReferenceEventConsumer consumer,
        ProviderFileAttempt attempt,
        UnityYamlProviderDiagnostics? diagnostics)
    {
        return new UnityYamlProviderRunResult(
            false,
            failureCode,
            failureMessage,
            null,
            consumer.OccurrenceCount,
            consumer.FactCount,
            consumer.DiagnosticCount,
            consumer.MaximumRetainedContainerDepth,
            consumer.MaximumRetainedReferenceScalars,
            diagnostics?.Snapshot())
        {
            BatchCount = attempt.EmittedBatchCount,
            SerializedFactBytes = attempt.EmittedSerializedFactBytes,
            PathMaterializationCount = consumer.PathMaterializationCount,
            SkippedValueEventCount = consumer.SkippedValueEventCount
        };
    }
}
