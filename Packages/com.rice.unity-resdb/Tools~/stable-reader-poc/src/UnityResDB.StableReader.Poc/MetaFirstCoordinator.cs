using System.Diagnostics;

namespace Rice.UnityResDB.StableReader;

internal static class StableResourceClassPolicy
{
    public const int BinaryEvidencePrefixBytes = StableFileReader.MaximumPrefixCaptureBytes;

    private static readonly HashSet<string> StructuredExtensions = new(
        new[] { ".prefab", ".unity", ".mat", ".asset", ".anim", ".controller" },
        StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> CodeTargetExtensions = new(
        new[] { ".cs", ".shader", ".lua" },
        StringComparer.OrdinalIgnoreCase);

    public static string Classify(string path)
    {
        var extension = Path.GetExtension(path);
        if (CodeTargetExtensions.Contains(extension))
        {
            return "code_target";
        }

        return StructuredExtensions.Contains(extension) ? "yaml_candidate" : "opaque";
    }

    public static string Classify(string path, ReadOnlySpan<byte> prefix)
    {
        if (prefix.Length > BinaryEvidencePrefixBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(prefix));
        }

        var extensionClass = Classify(path);
        if (!string.Equals(extensionClass, "yaml_candidate", StringComparison.Ordinal))
        {
            return extensionClass;
        }

        foreach (var value in prefix)
        {
            if ((value < 0x20 && value is not (0x09 or 0x0a or 0x0d)) || value == 0x7f)
            {
                return "opaque";
            }
        }

        return extensionClass;
    }
}

internal sealed record MetaExternalObjectEdge(
    string SourceGuid,
    string TargetGuid,
    string RelationType,
    long? TargetFileId,
    int? SerializedType,
    string? FirstType,
    string? FirstAssembly,
    string? FirstName,
    long SourceLine,
    long SourceColumn);

internal sealed record AssetIdentityNode(
    string Guid,
    string SourcePath,
    string ResourceClass,
    string OutgoingCoverage,
    string MetaSha256,
    string SourceSha256,
    string SourceEvidenceKind,
    string SourceEvidenceDigest,
    long SourceLength,
    IReadOnlyList<MetaExternalObjectEdge> ExternalObjectEdges);

internal sealed record ReadPassMeasurement(
    string Stage,
    int Attempt,
    int Pass,
    string Outcome,
    string IdentityMode,
    long BytesRead,
    string? Sha256,
    long ReadHashMicroseconds,
    long PeakWorkingSetBytes,
    bool PeakWorkingSetAvailable = true);

internal sealed record ReadTelemetrySnapshot(
    int MetaReadCalls,
    int SourceReadCalls,
    int PairValidationCalls,
    int ReadPasses,
    int CompleteHashPasses,
    long BytesRead,
    int QuietWaitMilliseconds,
    long PeakWorkingSetBytes,
    IReadOnlyList<string> IdentityModes,
    IReadOnlyList<string> IdentityReasons,
    IReadOnlyList<ReadPassMeasurement> Passes)
{
    public bool PeakWorkingSetAvailable => Passes.Any(value => value.PeakWorkingSetAvailable);
}

internal sealed record AssetReadOutcome(
    string Scenario,
    bool Success,
    string Outcome,
    string? LastFailureCode,
    string? Message,
    int Attempts,
    bool CandidateFactsReady,
    AssetIdentityNode? Node,
    FileSeal? MetaSeal,
    FileSeal? SourceSeal,
    ReadTelemetrySnapshot Telemetry);

internal sealed record AssetReadScenario(
    string Name,
    string SourcePath,
    bool ForceWeakIdentity = false,
    Func<int, IReadProgressProbe?>? MetaProbeFactory = null,
    Func<int, IReadProgressProbe?>? SourceProbeFactory = null,
    Action<int>? BeforePairSeal = null,
    int? MaxRetries = null,
    bool ObserveWorkingSet = true);

internal sealed record GenerationEvaluation(
    string Status,
    string? FatalCode,
    bool FactsPublished,
    IReadOnlyList<string> DuplicateGuids,
    IReadOnlyList<string> HotAssets);

internal sealed class MetaFirstCoordinator
{
    private const int MaximumMetaBytes = 4 * 1024 * 1024;

    private readonly StableFileReader reader;
    private readonly MetaYamlAdapter metaAdapter;
    private readonly int defaultQuietWindowMilliseconds;
    private readonly int defaultMaxRetries;

    public MetaFirstCoordinator(
        StableFileReader reader,
        MetaYamlAdapter metaAdapter,
        int defaultQuietWindowMilliseconds,
        int defaultMaxRetries)
    {
        this.reader = reader;
        this.metaAdapter = metaAdapter;
        this.defaultQuietWindowMilliseconds = defaultQuietWindowMilliseconds;
        this.defaultMaxRetries = defaultMaxRetries;
    }

    public async Task<AssetReadOutcome> ProcessAsync(
        AssetReadScenario scenario,
        CancellationToken cancellationToken)
    {
        var telemetry = new ReadTelemetryAccumulator();
        var maxRetries = scenario.MaxRetries ?? defaultMaxRetries;
        var quietWindow = defaultQuietWindowMilliseconds;
        string? lastFailure = null;
        string? lastMessage = null;

        for (var attempt = 0; attempt <= maxRetries; attempt++)
        {
            var metaPath = scenario.SourcePath + ".meta";
            var metaRead = await reader.ReadAsync(
                metaPath,
                new StableReadRequest(
                    CaptureContent: true,
                    ForceWeakIdentity: scenario.ForceWeakIdentity,
                    QuietWindowMilliseconds: quietWindow,
                    MaximumCapturedBytes: MaximumMetaBytes,
                    Probe: scenario.MetaProbeFactory?.Invoke(attempt),
                    ObserveWorkingSet: scenario.ObserveWorkingSet),
                cancellationToken).ConfigureAwait(false);
            telemetry.AddRead("meta", attempt, metaRead, isMeta: true, isSource: false);
            if (!metaRead.Success || metaRead.Seal == null || metaRead.Content == null)
            {
                if (string.Equals(metaRead.Outcome, "missing", StringComparison.Ordinal))
                {
                    return Failed(
                        scenario.Name,
                        "missing_meta",
                        "missing",
                        metaRead.Message,
                        attempt + 1,
                        telemetry);
                }

                if (!IsRetryable(metaRead.Outcome))
                {
                    return Failed(
                        scenario.Name,
                        metaRead.Outcome,
                        metaRead.Outcome,
                        metaRead.Message,
                        attempt + 1,
                        telemetry);
                }

                lastFailure = metaRead.Outcome;
                lastMessage = metaRead.Message;
                if (!await RetryAsync(attempt, maxRetries, quietWindow, telemetry, cancellationToken)
                    .ConfigureAwait(false))
                {
                    break;
                }

                continue;
            }

            var metaParse = metaAdapter.Parse(metaRead.Content);
            if (!metaParse.Success || metaParse.Identity == null)
            {
                return Failed(
                    scenario.Name,
                    "invalid_meta",
                    metaParse.Outcome,
                    metaParse.Message,
                    attempt + 1,
                    telemetry);
            }

            var sourceRead = await reader.ReadAsync(
                scenario.SourcePath,
                new StableReadRequest(
                    CaptureContent: false,
                    ForceWeakIdentity: scenario.ForceWeakIdentity,
                    QuietWindowMilliseconds: quietWindow,
                    MaximumCapturedBytes: 0,
                    Probe: scenario.SourceProbeFactory?.Invoke(attempt),
                    MaximumPrefixBytes: StableResourceClassPolicy.BinaryEvidencePrefixBytes,
                    ObserveWorkingSet: scenario.ObserveWorkingSet),
                cancellationToken).ConfigureAwait(false);
            telemetry.AddRead("source", attempt, sourceRead, isMeta: false, isSource: true);
            if (!sourceRead.Success || sourceRead.Seal == null)
            {
                if (string.Equals(sourceRead.Outcome, "missing", StringComparison.Ordinal))
                {
                    return Failed(
                        scenario.Name,
                        "missing_source",
                        "missing",
                        sourceRead.Message,
                        attempt + 1,
                        telemetry);
                }

                if (!IsRetryable(sourceRead.Outcome))
                {
                    return Failed(
                        scenario.Name,
                        sourceRead.Outcome,
                        sourceRead.Outcome,
                        sourceRead.Message,
                        attempt + 1,
                        telemetry);
                }

                lastFailure = sourceRead.Outcome;
                lastMessage = sourceRead.Message;
                if (!await RetryAsync(attempt, maxRetries, quietWindow, telemetry, cancellationToken)
                    .ConfigureAwait(false))
                {
                    break;
                }

                continue;
            }

            scenario.BeforePairSeal?.Invoke(attempt);
            var pairValidation = await ValidatePairAsync(
                metaRead.Seal,
                sourceRead.Seal,
                scenario.ForceWeakIdentity,
                scenario.ObserveWorkingSet,
                quietWindow,
                attempt,
                telemetry,
                cancellationToken).ConfigureAwait(false);
            if (!pairValidation.Success)
            {
                if (!IsRetryable(pairValidation.Outcome))
                {
                    return Failed(
                        scenario.Name,
                        pairValidation.Outcome,
                        pairValidation.Outcome,
                        pairValidation.Message,
                        attempt + 1,
                        telemetry);
                }

                lastFailure = pairValidation.Outcome;
                lastMessage = pairValidation.Message;
                if (!await RetryAsync(attempt, maxRetries, quietWindow, telemetry, cancellationToken)
                    .ConfigureAwait(false))
                {
                    break;
                }

                continue;
            }

            var identity = metaParse.Identity;
            var edges = identity.ExternalObjects.Select(value => new MetaExternalObjectEdge(
                identity.Guid,
                value.TargetGuid,
                "meta_external_object",
                value.TargetFileId,
                value.SerializedType,
                value.FirstType,
                value.FirstAssembly,
                value.FirstName,
                value.SourceLine,
                value.SourceColumn)).ToArray();
            var resourceClass = ClassifyResource(scenario.SourcePath, sourceRead.Prefix);
            var coverage = resourceClass switch
            {
                "opaque" => "meta_only",
                "code_target" => "identity_only",
                _ => "source_pending"
            };
            var node = new AssetIdentityNode(
                identity.Guid,
                scenario.SourcePath,
                resourceClass,
                coverage,
                metaRead.Seal.Sha256,
                sourceRead.Seal.Sha256,
                "content_sha256_v1",
                sourceRead.Seal.Sha256,
                sourceRead.Seal.Length,
                edges);
            return new AssetReadOutcome(
                scenario.Name,
                true,
                "success",
                null,
                null,
                attempt + 1,
                true,
                node,
                metaRead.Seal,
                sourceRead.Seal,
                telemetry.Snapshot());
        }

        return Failed(
            scenario.Name,
            "hot_file",
            lastFailure ?? "changed_during_read",
            lastMessage ?? "The file pair remained unstable after bounded retries.",
            maxRetries + 1,
            telemetry);
    }

    public static GenerationEvaluation EvaluateGeneration(
        IReadOnlyList<AssetReadOutcome> outcomes)
    {
        var duplicateGuids = outcomes
            .Where(value => value.Success && value.Node != null)
            .GroupBy(value => value.Node!.Guid, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Select(value => value.Node!.SourcePath)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Skip(1)
                .Any())
            .Select(group => group.Key.ToLowerInvariant())
            .Order(StringComparer.Ordinal)
            .ToArray();
        if (duplicateGuids.Length != 0)
        {
            return new GenerationEvaluation(
                "invalid",
                "duplicate_guid",
                false,
                duplicateGuids,
                Array.Empty<string>());
        }

        var hotAssets = outcomes
            .Where(value => string.Equals(value.Outcome, "hot_file", StringComparison.Ordinal))
            .Select(value => value.Scenario)
            .Order(StringComparer.Ordinal)
            .ToArray();
        if (hotAssets.Length >= 2)
        {
            return new GenerationEvaluation(
                "invalid",
                "unstable_workspace",
                false,
                Array.Empty<string>(),
                hotAssets);
        }

        var allSucceeded = outcomes.All(value => value.Success);
        var hasStableFacts = outcomes.Any(value => value.Success && value.CandidateFactsReady);
        return new GenerationEvaluation(
            allSucceeded ? "valid_complete" : "valid_degraded",
            null,
            hasStableFacts,
            Array.Empty<string>(),
            hotAssets);
    }

    private async Task<PairValidationOutcome> ValidatePairAsync(
        FileSeal metaSeal,
        FileSeal sourceSeal,
        bool forceWeakIdentity,
        bool observeWorkingSet,
        int quietWindow,
        int attempt,
        ReadTelemetryAccumulator telemetry,
        CancellationToken cancellationToken)
    {
        FileSeal finalMetaSeal = metaSeal;
        if (forceWeakIdentity)
        {
            var secondMeta = await reader.ReadAsync(
                metaSeal.Path,
                new StableReadRequest(false, true, quietWindow, 0, null),
                cancellationToken).ConfigureAwait(false);
            telemetry.AddRead(
                "pair_meta_second",
                attempt,
                secondMeta,
                isMeta: false,
                isSource: false,
                isPairValidation: true);
            if (!MatchesSeal(secondMeta, metaSeal))
            {
                return PairValidationOutcome.Changed(
                    secondMeta.Message ?? "The second weak meta pair snapshot did not match.");
            }

            finalMetaSeal = secondMeta.Seal!;
            var secondSource = await reader.ReadAsync(
                sourceSeal.Path,
                new StableReadRequest(false, true, quietWindow, 0, null),
                cancellationToken).ConfigureAwait(false);
            telemetry.AddRead(
                "pair_source_second",
                attempt,
                secondSource,
                isMeta: false,
                isSource: false,
                isPairValidation: true);
            if (!MatchesSeal(secondSource, sourceSeal))
            {
                return PairValidationOutcome.Changed(
                    secondSource.Message ?? "The second weak source pair snapshot did not match.");
            }
        }
        else
        {
        var metaValidation = await reader.ValidateSealAsync(metaSeal, cancellationToken, observeWorkingSet)
                .ConfigureAwait(false);
            telemetry.AddValidation("pair_meta", attempt, metaValidation);
            if (!metaValidation.Success)
            {
                return new PairValidationOutcome(
                    false,
                    metaValidation.Outcome,
                    metaValidation.Message);
            }

        var sourceValidation = await reader.ValidateSealAsync(sourceSeal, cancellationToken, observeWorkingSet)
                .ConfigureAwait(false);
            telemetry.AddValidation("pair_source", attempt, sourceValidation);
            if (!sourceValidation.Success)
            {
                return new PairValidationOutcome(
                    false,
                    sourceValidation.Outcome,
                    sourceValidation.Message);
            }
        }

        var metaSandwich = await reader.ValidateSealAsync(finalMetaSeal, cancellationToken, observeWorkingSet)
            .ConfigureAwait(false);
        telemetry.AddValidation("pair_meta_final", attempt, metaSandwich);
        return metaSandwich.Success
            ? PairValidationOutcome.Passed()
            : new PairValidationOutcome(
                false,
                metaSandwich.Outcome,
                metaSandwich.Message);
    }

    private static bool MatchesSeal(StableReadResult result, FileSeal expected)
    {
        return result.Success && result.Seal != null &&
            result.Seal.Length == expected.Length &&
            string.Equals(result.Seal.Sha256, expected.Sha256, StringComparison.Ordinal);
    }

    private static async Task<bool> RetryAsync(
        int attempt,
        int maxRetries,
        int quietWindow,
        ReadTelemetryAccumulator telemetry,
        CancellationToken cancellationToken)
    {
        if (attempt >= maxRetries)
        {
            return false;
        }

        var stopwatch = Stopwatch.StartNew();
        await Task.Delay(quietWindow, cancellationToken).ConfigureAwait(false);
        stopwatch.Stop();
        telemetry.AddRetryWait(
            checked((int)Math.Min(int.MaxValue, stopwatch.ElapsedMilliseconds)));
        return true;
    }

    private static bool IsRetryable(string outcome)
    {
        return string.Equals(outcome, "changed_during_read", StringComparison.Ordinal) ||
            string.Equals(outcome, "incomplete_read", StringComparison.Ordinal);
    }

    private static AssetReadOutcome Failed(
        string scenario,
        string outcome,
        string? lastFailure,
        string? message,
        int attempts,
        ReadTelemetryAccumulator telemetry)
    {
        return new AssetReadOutcome(
            scenario,
            false,
            outcome,
            lastFailure,
            message,
            attempts,
            false,
            null,
            null,
            null,
            telemetry.Snapshot());
    }

    private static string ClassifyResource(string path, ReadOnlySpan<byte> prefix)
    {
        return StableResourceClassPolicy.Classify(path, prefix);
    }

    private sealed record PairValidationOutcome(bool Success, string Outcome, string? Message)
    {
        public static PairValidationOutcome Passed()
        {
            return new PairValidationOutcome(true, "success", null);
        }

        public static PairValidationOutcome Changed(string message)
        {
            return new PairValidationOutcome(false, "changed_during_read", message);
        }
    }
}

internal sealed class ReadTelemetryAccumulator
{
    private readonly List<ReadPassMeasurement> passes = new();
    private readonly HashSet<string> identityModes = new(StringComparer.Ordinal);
    private readonly HashSet<string> identityReasons = new(StringComparer.Ordinal);
    private int metaReadCalls;
    private int sourceReadCalls;
    private int pairValidationCalls;
    private int completeHashPasses;
    private long bytesRead;
    private int quietWaitMilliseconds;
    private long peakWorkingSetBytes;

    public void AddRead(
        string stage,
        int attempt,
        StableReadResult result,
        bool isMeta,
        bool isSource,
        bool isPairValidation = false)
    {
        if (isMeta)
        {
            metaReadCalls++;
        }

        if (isSource)
        {
            sourceReadCalls++;
        }

        if (isPairValidation)
        {
            pairValidationCalls++;
        }

        quietWaitMilliseconds = checked(quietWaitMilliseconds + result.QuietWaitMilliseconds);
        identityReasons.Add(result.IdentityReason);
        AddPasses(stage, attempt, result.Passes);
    }

    public void AddValidation(
        string stage,
        int attempt,
        SealValidationResult result)
    {
        pairValidationCalls++;
        identityReasons.Add(stage.Contains("meta", StringComparison.Ordinal)
            ? "pair_meta_complete_hash_revalidation"
            : "pair_source_complete_hash_revalidation");
        AddPasses(stage, attempt, result.Passes);
    }

    public void AddRetryWait(int milliseconds)
    {
        quietWaitMilliseconds = checked(quietWaitMilliseconds + milliseconds);
    }

    public ReadTelemetrySnapshot Snapshot()
    {
        return new ReadTelemetrySnapshot(
            metaReadCalls,
            sourceReadCalls,
            pairValidationCalls,
            passes.Count,
            completeHashPasses,
            bytesRead,
            quietWaitMilliseconds,
            peakWorkingSetBytes,
            identityModes.Order(StringComparer.Ordinal).ToArray(),
            identityReasons.Order(StringComparer.Ordinal).ToArray(),
            passes.ToArray());
    }

    private void AddPasses(
        string stage,
        int attempt,
        IReadOnlyList<ReadPassRecord> readPasses)
    {
        foreach (var pass in readPasses)
        {
            var signature = pass.HandleAfter ?? pass.HandleBefore ??
                pass.CurrentPathAfter ?? pass.CurrentPathBefore;
            var identityMode = signature?.Strength.ToString().ToLowerInvariant() ?? "unknown";
            identityModes.Add(identityMode);
            bytesRead = checked(bytesRead + pass.BytesRead);
            if (pass.Sha256 != null)
            {
                completeHashPasses++;
            }

            peakWorkingSetBytes = Math.Max(peakWorkingSetBytes, pass.PeakWorkingSetBytes);
            passes.Add(new ReadPassMeasurement(
                stage,
                attempt + 1,
                pass.Pass,
                pass.Outcome,
                identityMode,
                pass.BytesRead,
                pass.Sha256,
                pass.ElapsedMicroseconds,
                pass.PeakWorkingSetBytes,
                pass.PeakWorkingSetAvailable));
        }
    }
}
