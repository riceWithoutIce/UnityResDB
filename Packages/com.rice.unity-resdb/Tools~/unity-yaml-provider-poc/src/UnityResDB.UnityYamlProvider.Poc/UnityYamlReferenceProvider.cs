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
    int MaximumRetainedReferenceScalars);

internal sealed class UnityYamlReferenceProvider
{
    private readonly YamlDotNetUnitySyntaxParser syntaxParser;

    public UnityYamlReferenceProvider()
        : this(new YamlDotNetUnitySyntaxParser())
    {
    }

    internal UnityYamlReferenceProvider(YamlDotNetUnitySyntaxParser syntaxParser)
    {
        this.syntaxParser = syntaxParser ?? throw new ArgumentNullException(
            nameof(syntaxParser));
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
        UnityYamlCoordinateMap? coordinateMap)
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
            diagnosticSink ?? (_ => { }));
        UnityYamlParseOutcome syntaxOutcome;
        try
        {
            syntaxOutcome = syntaxParser.Parse(
                source,
                coordinateMap == null
                    ? consumer.Accept
                    : value => consumer.Accept(coordinateMap.Transform(value)),
                cancellationToken,
                captureDiagnosticFingerprint: false,
                retainDocumentSummaries: false);
        }
        catch (ProviderContractException exception)
        {
            attempt.Fail(exception.Code, exception.Message);
            return Failed(exception.Code, exception.Message, consumer);
        }

        if (!syntaxOutcome.Success)
        {
            var failureCode = syntaxOutcome.FailureCode ?? "unknown_parse_failure";
            var failureMessage = syntaxOutcome.FailureMessage ?? "Unity YAML parse failed.";
            attempt.Fail(
                failureCode,
                failureMessage,
                cancelled: string.Equals(failureCode, "cancelled", StringComparison.Ordinal));
            return Failed(failureCode, failureMessage, consumer);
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
            consumer.MaximumRetainedReferenceScalars);
    }

    private static UnityYamlProviderRunResult Failed(
        string failureCode,
        string failureMessage,
        UnityYamlReferenceEventConsumer consumer)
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
            consumer.MaximumRetainedReferenceScalars);
    }
}
