using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class RealSampleAdjudicationRunner
{
    private const int MaximumManifestEntries = 64;
    private const int MaximumComparisonSamples = 9;
    private const int MaximumEvidencePerFile = 128;
    private const int MaximumBatchFacts = 256;
    private const int MaximumBatchBytes = 1024 * 1024;
    private const int MaximumMetaBytes = 4 * 1024 * 1024;
    private const int QuietWindowMilliseconds = 25;
    private const int MaximumStableReadRetries = 1;
    private const string StablePairProcessingLane = "stable_pair_revalidation";
    private const string LargeSourceProcessingLane = "large_locked_text_single_pass";

    private static readonly HashSet<string> MandatoryExtensions = new(
        new[] { ".prefab", ".unity", ".mat", ".asset", ".anim", ".controller" },
        StringComparer.OrdinalIgnoreCase);
    private static readonly Regex Sha256Pattern = new(
        "^[0-9a-f]{64}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public int CreateComparisonAddendum(ComparisonAddendumCreateOptions options)
    {
        return CreateComparisonAddendumAsync(options).GetAwaiter().GetResult();
    }

    public int Adjudicate(RealSampleAdjudicationOptions options)
    {
        return AdjudicateAsync(options).GetAwaiter().GetResult();
    }

    private static async Task<int> CreateComparisonAddendumAsync(
        ComparisonAddendumCreateOptions options)
    {
        var layout = RealSampleAdjudicationLayout.Create(options.OutputProjectRoot, options.RunId);
        var (request, requestSha256) =
            RealSampleAdjudicationReportWriter.ReadComparisonRequest(options.ComparisonRequestPath);
        ValidateComparisonRequest(request);

        using var stageCancellation = new CancellationTokenSource(
            TimeSpan.FromSeconds(options.StageTimeoutSeconds));
        using var metrics = new ProcessMetricSampler(
            options.MaximumWorkingSetBytes,
            stageCancellation);
        var coordinator = CreateCoordinator();

        var target = await CaptureLockedPairAsync(
            request.Target.LogicalPath,
            options,
            coordinator,
            stageCancellation.Token).ConfigureAwait(false);
        if (!string.Equals(
                target.MetaGuid,
                UnityGuid.NormalizeNonZero(request.Target.HistoricalGuid, "historical target guid"),
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The comparison target .meta GUID differs from the historical report.");
        }

        var samples = new List<LockedComparisonSample>(request.Samples.Count);
        foreach (var sample in request.Samples.OrderBy(value => value.LogicalPath, StringComparer.Ordinal))
        {
            ThrowIfGuardStopped(stageCancellation, metrics);
            var pair = await CaptureLockedPairAsync(
                sample.LogicalPath,
                options,
                coordinator,
                stageCancellation.Token).ConfigureAwait(false);
            samples.Add(new LockedComparisonSample(
                pair,
                sample.ExpectedRelation,
                sample.ExpectedTargetFileId,
                sample.HistoricalLine,
                sample.HistoricalColumn));
        }

        ThrowIfGuardStopped(stageCancellation, metrics);
        var addendum = new ComparisonAddendum(
            "unity-yaml-provider-comparison-addendum-v1",
            options.RunId,
            DateTimeOffset.UtcNow,
            Path.GetFileName(options.SourceProjectRoot),
            requestSha256,
            request.HistoricalReportVersion,
            request.HistoricalReportSha256,
            request.HistoricalUniqueSourceCount,
            target,
            samples,
            "captured_stable_pair_pending_independent_adjudication",
            "The source Unity project was read only. The addendum contains only logical paths, GUID identity, size/hash/timestamp locks, and historical comparison expectations. It contains no source asset content and does not approve a whole-project scan or build.");
        var path = RealSampleAdjudicationReportWriter.WriteAddendum(layout, addendum);
        Console.WriteLine($"Comparison addendum pairs: {samples.Count + 1}");
        Console.WriteLine($"Peak Working Set: {metrics.PeakWorkingSetBytes}");
        Console.WriteLine($"Comparison addendum: {path}");
        return 0;
    }

    private static async Task<int> AdjudicateAsync(RealSampleAdjudicationOptions options)
    {
        var startedUtc = DateTimeOffset.UtcNow;
        var stopwatch = Stopwatch.StartNew();
        var layout = RealSampleAdjudicationLayout.Create(options.OutputProjectRoot, options.RunId);
        var (manifest, manifestSha256) =
            RealSampleAdjudicationReportWriter.ReadManifest(options.ManifestPath);
        var (verification, verificationSha256) =
            RealSampleAdjudicationReportWriter.ReadVerification(options.VerificationPath);
        var (addendum, addendumSha256) =
            RealSampleAdjudicationReportWriter.ReadAddendum(options.ComparisonAddendumPath);
        ValidateManifest(manifest);
        ValidateVerification(manifest, manifestSha256, verification);
        ValidateAddendum(addendum);
        ValidateProjectIdentity(options.SourceProjectRoot, manifest, addendum);

        using var stageCancellation = new CancellationTokenSource(
            TimeSpan.FromSeconds(options.StageTimeoutSeconds));
        using var metrics = new ProcessMetricSampler(
            options.MaximumWorkingSetBytes,
            stageCancellation);
        var coordinator = CreateCoordinator();
        var stableReader = new StableFileReader();
        var candidates = BuildCandidates(manifest, addendum);
        var fileResults = new List<AdjudicationFileResult>(candidates.Count);
        var comparisonObservations = new Dictionary<string, ComparisonFactObservation>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var candidate in candidates.OrderBy(value => value.LogicalPath, StringComparer.Ordinal))
        {
            if (stageCancellation.IsCancellationRequested)
            {
                break;
            }

            var processed = await ProcessFileAsync(
                candidate,
                options,
                coordinator,
                stableReader,
                stageCancellation.Token,
                metrics).ConfigureAwait(false);
            fileResults.Add(processed.Result);
            if (candidate.IsComparison)
            {
                comparisonObservations[candidate.LogicalPath] = processed.Comparison;
            }

            if (metrics.WorkingSetExceeded)
            {
                break;
            }
            if (!RealSampleAdjudicationPolicy.CanContinueAfter(processed.Result))
            {
                break;
            }
        }

        var comparisons = AdjudicateComparisons(
            addendum,
            fileResults,
            comparisonObservations);
        stopwatch.Stop();
        metrics.SampleNow();
        var failures = fileResults
            .Where(value => value.Status != "success")
            .GroupBy(value => value.FailureCode ?? "unknown", StringComparer.Ordinal)
            .Select(value => new AdjudicationNamedCount(value.Key, value.Count()))
            .OrderBy(value => value.Name, StringComparer.Ordinal)
            .ToArray();
        var relations = fileResults
            .SelectMany(value => value.Relations)
            .GroupBy(value => value.Name, StringComparer.Ordinal)
            .Select(value => new AdjudicationNamedCount(value.Key, value.Sum(item => item.Count)))
            .OrderBy(value => value.Name, StringComparer.Ordinal)
            .ToArray();
        var decision = RealSampleAdjudicationPolicy.Decide(
            metrics.WorkingSetExceeded,
            stageCancellation.IsCancellationRequested,
            fileResults,
            candidates.Count,
            comparisons);
        var report = new RealSampleAdjudicationReport(
            "unity-yaml-provider-real-sample-adjudication-v1",
            options.RunId,
            startedUtc,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ?? "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ?? "unknown",
            manifest.SourceProjectName,
            manifestSha256,
            verificationSha256,
            addendumSha256,
            manifest.Entries.Count,
            manifest.Entries.Count(value => MandatoryExtensions.Contains(value.Extension)),
            addendum.Samples.Count,
            candidates.Count,
            fileResults.Count,
            fileResults.Count(value => value.Status == "success"),
            fileResults.Count(value => value.Status != "success"),
            fileResults.Sum(value => value.CommittedFactCount),
            fileResults.Sum(value => value.DiagnosticCount),
            stopwatch.ElapsedMilliseconds,
            metrics.PeakWorkingSetBytes,
            metrics.PeakPrivateBytes,
            options.MaximumWorkingSetBytes,
            options.MaximumSourceBytes,
            options.LargeSourceBytes,
            options.PerFileTimeoutSeconds,
            options.StageTimeoutSeconds,
            relations,
            failures,
            fileResults,
            comparisons,
            decision,
            "This bounded run parsed only mandatory Unity YAML entries from the independently verified Stage 1 manifest plus the separately locked historical comparison samples. Ordinary files used stable source/meta pair capture and post-parse revalidation. Sources at or above the explicit large-source threshold used the same YamlDotNet Provider while one strong-identity handle supplied raw bytes to both SHA-256 and Parser consumption; the complete locked length/hash and handle/path identity were checked at EOF, and meta remained independently sealed before and after parsing. Facts remained provisional until the selected lane completed every integrity check. A unity_yaml_scene file_timeout remained an explicit zero-commit file failure but did not stop unrelated sample adjudication; no other failure type was eligible for this degraded continuation. Source asset contents were not copied to this repository or embedded in reports. This run did not call Unity or AssetDatabase, start an old ResDB producer, write SQLite, publish a generation, or perform a whole-project build.");
        RealSampleAdjudicationReportWriter.WriteReport(layout, report);

        Console.WriteLine($"Provider real-sample files: {report.SuccessfulFileCount}/{report.CandidateFileCount}");
        Console.WriteLine($"Committed facts: {report.CommittedFactCount}");
        Console.WriteLine($"Historical comparisons: {comparisons.Count(value => value.Status == "match")}/{comparisons.Count}");
        Console.WriteLine($"Peak Working Set: {report.PeakWorkingSetBytes}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine($"Report JSON: {Path.Combine(layout.ReportRunRoot, "real-sample-adjudication.json")}");
        return RealSampleAdjudicationPolicy.IsSuccessfulDecision(decision) ? 0 : 1;
    }

    private static MetaFirstCoordinator CreateCoordinator()
    {
        return new MetaFirstCoordinator(
            new StableFileReader(),
            new MetaYamlAdapter(),
            QuietWindowMilliseconds,
            MaximumStableReadRetries);
    }

    private static async Task<LockedAssetPair> CaptureLockedPairAsync(
        string logicalPath,
        ComparisonAddendumCreateOptions options,
        MetaFirstCoordinator coordinator,
        CancellationToken stageToken)
    {
        var physicalPath = ResolveSourcePath(options.SourceProjectRoot, logicalPath);
        using var fileCancellation = CancellationTokenSource.CreateLinkedTokenSource(stageToken);
        fileCancellation.CancelAfter(TimeSpan.FromSeconds(options.PerFileTimeoutSeconds));
        var outcome = await coordinator.ProcessAsync(
            new AssetReadScenario(logicalPath, physicalPath),
            fileCancellation.Token).ConfigureAwait(false);
        if (!outcome.Success || outcome.Node == null ||
            outcome.SourceSeal == null || outcome.MetaSeal == null)
        {
            var code = fileCancellation.IsCancellationRequested && !stageToken.IsCancellationRequested
                ? "file_timeout"
                : outcome.Outcome;
            throw new InvalidOperationException(
                $"Comparison pair capture failed ({code}) for a requested logical path.");
        }

        return LockPair(logicalPath, outcome);
    }

    private static async Task<ProcessedFile> ProcessFileAsync(
        AdjudicationCandidate candidate,
        RealSampleAdjudicationOptions options,
        MetaFirstCoordinator coordinator,
        StableFileReader stableReader,
        CancellationToken stageToken,
        ProcessMetricSampler metrics)
    {
        var stopwatch = Stopwatch.StartNew();
        var processingLane = candidate.Expected.Source.Bytes >= options.LargeSourceBytes
            ? LargeSourceProcessingLane
            : StablePairProcessingLane;
        if (candidate.Expected.Source.Bytes > options.MaximumSourceBytes)
        {
            return FailedProcessedFile(
                candidate,
                "input_size_limit",
                $"Locked source exceeds {options.MaximumSourceBytes} bytes.",
                stopwatch.ElapsedMilliseconds,
                metrics.PeakWorkingSetBytes,
                processingLane: processingLane);
        }

        string physicalPath;
        try
        {
            physicalPath = ResolveSourcePath(options.SourceProjectRoot, candidate.LogicalPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return FailedProcessedFile(
                candidate,
                "invalid_source_path",
                SanitizeMessage(exception.Message, options),
                stopwatch.ElapsedMilliseconds,
                metrics.PeakWorkingSetBytes,
                processingLane: processingLane);
        }

        if (processingLane == LargeSourceProcessingLane)
        {
            return await ProcessLargeSourceAsync(
                candidate,
                options,
                stableReader,
                physicalPath,
                stageToken,
                metrics).ConfigureAwait(false);
        }

        using var fileCancellation = CancellationTokenSource.CreateLinkedTokenSource(stageToken);
        fileCancellation.CancelAfter(TimeSpan.FromSeconds(options.PerFileTimeoutSeconds));
        var outcome = await coordinator.ProcessAsync(
            new AssetReadScenario(candidate.LogicalPath, physicalPath),
            fileCancellation.Token).ConfigureAwait(false);
        metrics.SampleNow();
        if (!outcome.Success || outcome.Node == null ||
            outcome.SourceSeal == null || outcome.MetaSeal == null)
        {
            var code = CancellationCode(fileCancellation, stageToken, metrics, outcome.Outcome);
            return FailedProcessedFile(
                candidate,
                code,
                SanitizeMessage(outcome.Message, options),
                stopwatch.ElapsedMilliseconds,
                Math.Max(metrics.PeakWorkingSetBytes, outcome.Telemetry.PeakWorkingSetBytes),
                outcome.Attempts,
                outcome.Telemetry.BytesRead);
        }

        var sourceLockMatched = DigestMatches(candidate.Expected.Source, outcome.SourceSeal);
        var metaLockMatched = DigestMatches(candidate.Expected.Meta, outcome.MetaSeal);
        var metaGuidMatched = string.Equals(
            candidate.Expected.MetaGuid,
            outcome.Node.Guid,
            StringComparison.Ordinal);
        if (!sourceLockMatched || !metaLockMatched || !metaGuidMatched)
        {
            var code = !sourceLockMatched
                ? "source_lock_drift"
                : !metaLockMatched
                    ? "meta_lock_drift"
                    : "meta_guid_drift";
            return FailedProcessedFile(
                candidate,
                code,
                "The stable source/meta pair differs from its locked evidence.",
                stopwatch.ElapsedMilliseconds,
                Math.Max(metrics.PeakWorkingSetBytes, outcome.Telemetry.PeakWorkingSetBytes),
                outcome.Attempts,
                outcome.Telemetry.BytesRead,
                sourceLockMatched,
                metaLockMatched,
                metaGuidMatched);
        }

        var limits = new FactBatchLimits(MaximumBatchFacts, MaximumBatchBytes);
        var validator = new ProviderAttemptLifecycleValidator(limits);
        var observation = new FactObservation(candidate);
        ProviderAttemptTerminal? terminal = null;
        void AcceptMessage(ProviderFileMessage message)
        {
            terminal = validator.Accept(message) ?? terminal;
            if (message is FactBatchProduced batch)
            {
                observation.Accept(batch.Batch);
            }
        }

        UnityYamlProviderRunResult providerResult;
        bool identityStable;
        try
        {
            using var session = StableSourceTextSession.Open(outcome.SourceSeal);
            providerResult = new UnityYamlReferenceProvider().Execute(
                session.Reader,
                $"real-sample-{FileResultsSafeId(candidate.LogicalPath)}",
                candidate.LogicalPath,
                outcome.Node.Guid,
                limits,
                AcceptMessage,
                _ => observation.AcceptDiagnostic(),
                fileCancellation.Token);
            identityStable = session.IdentityStillMatches();
        }
        catch (DecoderFallbackException exception)
        {
            return FailedProcessedFile(
                candidate,
                "invalid_utf8",
                SanitizeMessage(exception.Message, options),
                stopwatch.ElapsedMilliseconds,
                metrics.PeakWorkingSetBytes,
                outcome.Attempts,
                outcome.Telemetry.BytesRead,
                true,
                true,
                true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return FailedProcessedFile(
                candidate,
                "io_error",
                SanitizeMessage(exception.Message, options),
                stopwatch.ElapsedMilliseconds,
                metrics.PeakWorkingSetBytes,
                outcome.Attempts,
                outcome.Telemetry.BytesRead,
                true,
                true,
                true);
        }

        var sourceValidation = await stableReader.ValidateSealAsync(
            outcome.SourceSeal,
            fileCancellation.Token).ConfigureAwait(false);
        var metaValidation = await stableReader.ValidateSealAsync(
            outcome.MetaSeal,
            fileCancellation.Token).ConfigureAwait(false);
        metrics.SampleNow();
        var postParseStable = identityStable && sourceValidation.Success && metaValidation.Success;
        var readHashBytes = checked(
            outcome.Telemetry.BytesRead + sourceValidation.BytesRead + metaValidation.BytesRead);
        var peakWorkingSet = new[]
        {
            metrics.PeakWorkingSetBytes,
            outcome.Telemetry.PeakWorkingSetBytes,
            sourceValidation.PeakWorkingSetBytes,
            metaValidation.PeakWorkingSetBytes
        }.Max();
        stopwatch.Stop();

        if (fileCancellation.IsCancellationRequested)
        {
            return BuildFileResult(
                candidate,
                "failed",
                CancellationCode(
                    fileCancellation,
                    stageToken,
                    metrics,
                    "cancelled"),
                "The file attempt was cancelled before post-parse seal validation completed.",
                sourceLockMatched,
                metaLockMatched,
                metaGuidMatched,
                outcome.Attempts,
                stopwatch.ElapsedMilliseconds,
                readHashBytes,
                peakWorkingSet,
                providerResult,
                observation,
                committed: false);
        }

        if (!providerResult.Success || terminal is not { CanCommit: true })
        {
            var code = CancellationCode(
                fileCancellation,
                stageToken,
                metrics,
                providerResult.FailureCode ?? terminal?.FailureCode ?? "provider_failure");
            return BuildFileResult(
                candidate,
                "failed",
                code,
                SanitizeMessage(providerResult.FailureMessage, options),
                sourceLockMatched,
                metaLockMatched,
                metaGuidMatched,
                outcome.Attempts,
                stopwatch.ElapsedMilliseconds,
                readHashBytes,
                peakWorkingSet,
                providerResult,
                observation,
                committed: false);
        }

        if (!postParseStable)
        {
            return BuildFileResult(
                candidate,
                "failed",
                "changed_during_parse",
                "The source/meta pair did not retain its locked identity and complete hashes through parsing.",
                sourceLockMatched,
                metaLockMatched,
                metaGuidMatched,
                outcome.Attempts,
                stopwatch.ElapsedMilliseconds,
                readHashBytes,
                peakWorkingSet,
                providerResult,
                observation,
                committed: false);
        }

        return BuildFileResult(
            candidate,
            "success",
            null,
            null,
            sourceLockMatched,
            metaLockMatched,
            metaGuidMatched,
            outcome.Attempts,
            stopwatch.ElapsedMilliseconds,
            readHashBytes,
            peakWorkingSet,
            providerResult,
            observation,
            committed: true);
    }

    private static async Task<ProcessedFile> ProcessLargeSourceAsync(
        AdjudicationCandidate candidate,
        RealSampleAdjudicationOptions options,
        StableFileReader stableReader,
        string physicalPath,
        CancellationToken stageToken,
        ProcessMetricSampler metrics)
    {
        var stopwatch = Stopwatch.StartNew();
        using var fileCancellation = CancellationTokenSource.CreateLinkedTokenSource(stageToken);
        fileCancellation.CancelAfter(TimeSpan.FromSeconds(options.PerFileTimeoutSeconds));

        var metaRead = await stableReader.ReadAsync(
            physicalPath + ".meta",
            new StableReadRequest(
                CaptureContent: true,
                ForceWeakIdentity: false,
                QuietWindowMilliseconds: QuietWindowMilliseconds,
                MaximumCapturedBytes: MaximumMetaBytes,
                Probe: null),
            fileCancellation.Token).ConfigureAwait(false);
        metrics.SampleNow();
        if (!metaRead.Success || metaRead.Seal == null || metaRead.Content == null)
        {
            return FailedProcessedFile(
                candidate,
                CancellationCode(fileCancellation, stageToken, metrics, metaRead.Outcome),
                SanitizeMessage(metaRead.Message, options),
                stopwatch.ElapsedMilliseconds,
                Math.Max(metrics.PeakWorkingSetBytes, metaRead.PeakWorkingSetBytes),
                attempts: 1,
                readHashBytes: metaRead.BytesRead,
                processingLane: LargeSourceProcessingLane);
        }

        var metaParse = new MetaYamlAdapter().Parse(metaRead.Content);
        if (!metaParse.Success || metaParse.Identity == null)
        {
            return FailedProcessedFile(
                candidate,
                "invalid_meta",
                SanitizeMessage(metaParse.Message, options),
                stopwatch.ElapsedMilliseconds,
                Math.Max(metrics.PeakWorkingSetBytes, metaRead.PeakWorkingSetBytes),
                attempts: 1,
                readHashBytes: metaRead.BytesRead,
                processingLane: LargeSourceProcessingLane);
        }

        var metaLockMatched = DigestMatches(candidate.Expected.Meta, metaRead.Seal);
        var metaGuidMatched = string.Equals(
            candidate.Expected.MetaGuid,
            metaParse.Identity.Guid,
            StringComparison.Ordinal);
        if (!metaLockMatched || !metaGuidMatched)
        {
            return FailedProcessedFile(
                candidate,
                metaLockMatched ? "meta_guid_drift" : "meta_lock_drift",
                "The stable meta identity differs from its locked evidence.",
                stopwatch.ElapsedMilliseconds,
                Math.Max(metrics.PeakWorkingSetBytes, metaRead.PeakWorkingSetBytes),
                attempts: 1,
                readHashBytes: metaRead.BytesRead,
                metaLockMatched: metaLockMatched,
                metaGuidMatched: metaGuidMatched,
                processingLane: LargeSourceProcessingLane);
        }

        var limits = new FactBatchLimits(MaximumBatchFacts, MaximumBatchBytes);
        var validator = new ProviderAttemptLifecycleValidator(limits);
        var observation = new FactObservation(candidate);
        ProviderAttemptTerminal? terminal = null;
        void AcceptMessage(ProviderFileMessage message)
        {
            terminal = validator.Accept(message) ?? terminal;
            if (message is FactBatchProduced batch)
            {
                observation.Accept(batch.Batch);
            }
        }

        UnityYamlProviderRunResult providerResult;
        LockedSourceTextCompletion sourceCompletion;
        try
        {
            using var session = LockedSourceTextSession.Open(
                new LockedSourceTextRequest(
                    physicalPath,
                    candidate.Expected.Source.Bytes,
                    candidate.Expected.Source.Sha256,
                    ForceWeakIdentity: false,
                    Probe: null),
                fileCancellation.Token);
            providerResult = new UnityYamlReferenceProvider().Execute(
                session.Reader,
                $"real-sample-{FileResultsSafeId(candidate.LogicalPath)}",
                candidate.LogicalPath,
                metaParse.Identity.Guid,
                limits,
                AcceptMessage,
                _ => observation.AcceptDiagnostic(),
                fileCancellation.Token);
            sourceCompletion = session.Complete();
        }
        catch (StableReaderException exception)
        {
            var code = exception.Code is "locked_length_mismatch" or "changed_during_read"
                ? "source_lock_drift"
                : exception.Code;
            return FailedProcessedFile(
                candidate,
                CancellationCode(fileCancellation, stageToken, metrics, code),
                SanitizeMessage(exception.Message, options),
                stopwatch.ElapsedMilliseconds,
                Math.Max(metrics.PeakWorkingSetBytes, metaRead.PeakWorkingSetBytes),
                attempts: 1,
                readHashBytes: metaRead.BytesRead,
                metaLockMatched: true,
                metaGuidMatched: true,
                processingLane: LargeSourceProcessingLane);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or Win32Exception)
        {
            return FailedProcessedFile(
                candidate,
                "io_error",
                SanitizeMessage(exception.Message, options),
                stopwatch.ElapsedMilliseconds,
                Math.Max(metrics.PeakWorkingSetBytes, metaRead.PeakWorkingSetBytes),
                attempts: 1,
                readHashBytes: metaRead.BytesRead,
                metaLockMatched: true,
                metaGuidMatched: true,
                processingLane: LargeSourceProcessingLane);
        }

        var metaValidation = await stableReader.ValidateSealAsync(
            metaRead.Seal,
            fileCancellation.Token).ConfigureAwait(false);
        metrics.SampleNow();
        var sourceLockMatched = sourceCompletion.Success &&
            sourceCompletion.Seal != null &&
            DigestMatches(candidate.Expected.Source, sourceCompletion.Seal);
        var readHashBytes = checked(
            metaRead.BytesRead + sourceCompletion.BytesRead + metaValidation.BytesRead);
        var peakWorkingSet = new[]
        {
            metrics.PeakWorkingSetBytes,
            metaRead.PeakWorkingSetBytes,
            sourceCompletion.PeakWorkingSetBytes,
            metaValidation.PeakWorkingSetBytes
        }.Max();
        stopwatch.Stop();

        if (fileCancellation.IsCancellationRequested)
        {
            return BuildFileResult(
                candidate,
                "failed",
                CancellationCode(fileCancellation, stageToken, metrics, "cancelled"),
                "The large-source attempt was cancelled before locked input validation completed.",
                sourceLockMatched,
                true,
                true,
                1,
                stopwatch.ElapsedMilliseconds,
                readHashBytes,
                peakWorkingSet,
                providerResult,
                observation,
                committed: false,
                processingLane: LargeSourceProcessingLane);
        }

        if (!providerResult.Success || terminal is not { CanCommit: true })
        {
            var code = CancellationCode(
                fileCancellation,
                stageToken,
                metrics,
                providerResult.FailureCode ?? terminal?.FailureCode ?? "provider_failure");
            return BuildFileResult(
                candidate,
                "failed",
                code,
                SanitizeMessage(providerResult.FailureMessage, options),
                sourceLockMatched,
                true,
                true,
                1,
                stopwatch.ElapsedMilliseconds,
                readHashBytes,
                peakWorkingSet,
                providerResult,
                observation,
                committed: false,
                processingLane: LargeSourceProcessingLane);
        }

        if (!sourceLockMatched || !metaValidation.Success)
        {
            var code = sourceCompletion.Outcome switch
            {
                "locked_hash_mismatch" or "locked_length_mismatch" or "incomplete_read" =>
                    "source_lock_drift",
                "strong_identity_required" => "strong_identity_required",
                "invalid_utf8" => "invalid_utf8",
                _ when !sourceCompletion.Success => "changed_during_parse",
                _ when !sourceLockMatched => "source_lock_drift",
                _ => "changed_during_parse"
            };
            return BuildFileResult(
                candidate,
                "failed",
                code,
                SanitizeMessage(
                    sourceCompletion.Message ?? metaValidation.Message ??
                        "The locked source/meta identity changed during parsing.",
                    options),
                sourceLockMatched,
                true,
                true,
                1,
                stopwatch.ElapsedMilliseconds,
                readHashBytes,
                peakWorkingSet,
                providerResult,
                observation,
                committed: false,
                processingLane: LargeSourceProcessingLane);
        }

        return BuildFileResult(
            candidate,
            "success",
            null,
            null,
            true,
            true,
            true,
            1,
            stopwatch.ElapsedMilliseconds,
            readHashBytes,
            peakWorkingSet,
            providerResult,
            observation,
            committed: true,
            processingLane: LargeSourceProcessingLane);
    }

    private static ProcessedFile BuildFileResult(
        AdjudicationCandidate candidate,
        string status,
        string? failureCode,
        string? failureMessage,
        bool sourceLockMatched,
        bool metaLockMatched,
        bool metaGuidMatched,
        int attempts,
        long elapsedMilliseconds,
        long readHashBytes,
        long peakWorkingSetBytes,
        UnityYamlProviderRunResult providerResult,
        FactObservation observation,
        bool committed,
        string processingLane = StablePairProcessingLane)
    {
        var evidence = observation.Evidence.ToArray();
        var result = new AdjudicationFileResult(
            candidate.LogicalPath,
            candidate.SelectionSource,
            candidate.ResourceClass,
            processingLane,
            status,
            failureCode,
            failureMessage,
            sourceLockMatched,
            metaLockMatched,
            metaGuidMatched,
            attempts,
            elapsedMilliseconds,
            LockedInputBytes(candidate),
            readHashBytes,
            ReadHashAmplification(candidate, readHashBytes),
            peakWorkingSetBytes,
            providerResult.OccurrenceCount,
            observation.FactCount,
            committed ? observation.FactCount : 0,
            observation.DiagnosticCount,
            observation.BatchCount,
            observation.Relations,
            observation.FactCount,
            Math.Max(0, observation.FactCount - evidence.Length),
            evidence);
        return new ProcessedFile(
            result,
            committed ? observation.Comparison : ComparisonFactObservation.Empty);
    }

    private static ProcessedFile FailedProcessedFile(
        AdjudicationCandidate candidate,
        string failureCode,
        string? failureMessage,
        long elapsedMilliseconds,
        long peakWorkingSetBytes,
        int attempts = 0,
        long readHashBytes = 0,
        bool sourceLockMatched = false,
        bool metaLockMatched = false,
        bool metaGuidMatched = false,
        string processingLane = StablePairProcessingLane)
    {
        return new ProcessedFile(
            new AdjudicationFileResult(
                candidate.LogicalPath,
                candidate.SelectionSource,
                candidate.ResourceClass,
                processingLane,
                "failed",
                failureCode,
                failureMessage,
                sourceLockMatched,
                metaLockMatched,
                metaGuidMatched,
                attempts,
                elapsedMilliseconds,
                LockedInputBytes(candidate),
                readHashBytes,
                ReadHashAmplification(candidate, readHashBytes),
                peakWorkingSetBytes,
                0,
                0,
                0,
                0,
                0,
                Array.Empty<AdjudicationNamedCount>(),
                0,
                0,
                Array.Empty<AdjudicationEvidence>()),
            ComparisonFactObservation.Empty);
    }

    private static long LockedInputBytes(AdjudicationCandidate candidate)
    {
        return checked(candidate.Expected.Source.Bytes + candidate.Expected.Meta.Bytes);
    }

    private static double ReadHashAmplification(
        AdjudicationCandidate candidate,
        long readHashBytes)
    {
        var lockedInputBytes = LockedInputBytes(candidate);
        return lockedInputBytes == 0
            ? 0
            : Math.Round(readHashBytes / (double)lockedInputBytes, 6);
    }

    private static IReadOnlyList<ComparisonAdjudication> AdjudicateComparisons(
        ComparisonAddendum addendum,
        IReadOnlyList<AdjudicationFileResult> files,
        IReadOnlyDictionary<string, ComparisonFactObservation> observationsByPath)
    {
        var fileByPath = files.ToDictionary(value => value.LogicalPath, StringComparer.OrdinalIgnoreCase);
        var outcomes = new List<ComparisonAdjudication>(addendum.Samples.Count);
        foreach (var sample in addendum.Samples.OrderBy(
                     value => value.Pair.LogicalPath,
                     StringComparer.Ordinal))
        {
            if (!fileByPath.TryGetValue(sample.Pair.LogicalPath, out var file) ||
                file.Status != "success" ||
                !observationsByPath.TryGetValue(sample.Pair.LogicalPath, out var observation))
            {
                outcomes.Add(new ComparisonAdjudication(
                    sample.Pair.LogicalPath,
                    "not_adjudicated",
                    sample.ExpectedRelation,
                    sample.ExpectedTargetFileId,
                    sample.HistoricalLine,
                    sample.HistoricalColumn,
                    0,
                    Array.Empty<AdjudicationEvidence>(),
                    file?.FailureCode ?? "file_not_processed"));
                continue;
            }

            if (observation.Count == 0)
            {
                outcomes.Add(new ComparisonAdjudication(
                    sample.Pair.LogicalPath,
                    "difference",
                    sample.ExpectedRelation,
                    sample.ExpectedTargetFileId,
                    sample.HistoricalLine,
                    sample.HistoricalColumn,
                    0,
                    Array.Empty<AdjudicationEvidence>(),
                    "historical_reference_not_found"));
                continue;
            }

            var positionMatched = sample.HistoricalLine == null || sample.HistoricalColumn == null ||
                observation.Evidence.Any(value =>
                    value.SourceLine == sample.HistoricalLine &&
                    value.SourceColumn == sample.HistoricalColumn);
            outcomes.Add(new ComparisonAdjudication(
                sample.Pair.LogicalPath,
                "match",
                sample.ExpectedRelation,
                sample.ExpectedTargetFileId,
                sample.HistoricalLine,
                sample.HistoricalColumn,
                observation.Count,
                observation.Evidence,
                observation.Count > 1
                    ? "multiple_current_occurrences"
                    : positionMatched
                        ? null
                        : "historical_position_drift"));
        }

        return outcomes;
    }

    private static IReadOnlyList<AdjudicationCandidate> BuildCandidates(
        ParserSelectionManifest manifest,
        ComparisonAddendum addendum)
    {
        var candidates = new Dictionary<string, AdjudicationCandidate>(
            StringComparer.OrdinalIgnoreCase);
        foreach (var entry in manifest.Entries.Where(value => MandatoryExtensions.Contains(value.Extension)))
        {
            var expected = new LockedAssetPair(
                entry.LogicalPath,
                entry.MetaGuid ?? throw new InvalidOperationException(
                    "Mandatory manifest entries require a .meta GUID."),
                entry.Source,
                entry.Meta);
            candidates.Add(
                entry.LogicalPath,
                new AdjudicationCandidate(
                    entry.LogicalPath,
                    entry.ResourceClass,
                    "stage1_manifest",
                    expected,
                    IsComparison: false,
                    ComparisonTargetGuid: null,
                    ComparisonRelation: null,
                    ComparisonTargetFileId: null));
        }

        foreach (var sample in addendum.Samples)
        {
            if (candidates.TryGetValue(sample.Pair.LogicalPath, out var existing))
            {
                if (!LockedPairMatches(existing.Expected, sample.Pair))
                {
                    throw new InvalidOperationException(
                        "Stage 1 and comparison locks disagree for the same logical path.");
                }
                candidates[sample.Pair.LogicalPath] = existing with
                {
                    SelectionSource = "stage1_manifest+historical_comparison",
                    IsComparison = true,
                    ComparisonTargetGuid = addendum.Target.MetaGuid,
                    ComparisonRelation = sample.ExpectedRelation,
                    ComparisonTargetFileId = sample.ExpectedTargetFileId
                };
            }
            else
            {
                candidates.Add(
                    sample.Pair.LogicalPath,
                    new AdjudicationCandidate(
                        sample.Pair.LogicalPath,
                        ResourceClass(sample.Pair.LogicalPath),
                        "historical_comparison_addendum",
                        sample.Pair,
                        IsComparison: true,
                        ComparisonTargetGuid: addendum.Target.MetaGuid,
                        ComparisonRelation: sample.ExpectedRelation,
                        ComparisonTargetFileId: sample.ExpectedTargetFileId));
            }
        }

        return candidates.Values.ToArray();
    }

    internal static void ValidateManifest(ParserSelectionManifest manifest)
    {
        if (manifest.Schema != "parser-selection-real-sample-manifest-v1" ||
            manifest.Entries.Count < 1 || manifest.Entries.Count > MaximumManifestEntries ||
            manifest.MaximumSamples > MaximumManifestEntries)
        {
            throw new InvalidOperationException("Unsupported or out-of-bounds Stage 1 manifest.");
        }

        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in manifest.Entries)
        {
            ValidateLogicalPath(entry.LogicalPath);
            if (!paths.Add(entry.LogicalPath) ||
                !string.Equals(
                    Path.GetExtension(entry.LogicalPath),
                    entry.Extension,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Manifest paths must be unique and match extensions.");
            }
            ValidateDigest(entry.Source);
            ValidateDigest(entry.Meta);
        }
    }

    private static void ValidateComparisonRequest(ComparisonRequest request)
    {
        if (request.Schema != "unity-yaml-provider-comparison-request-v1" ||
            request.HistoricalUniqueSourceCount < 1 ||
            request.Samples.Count < 1 || request.Samples.Count > MaximumComparisonSamples ||
            !Sha256Pattern.IsMatch(request.HistoricalReportSha256))
        {
            throw new InvalidOperationException("Unsupported or out-of-bounds comparison request.");
        }

        ValidateLogicalPath(request.Target.LogicalPath);
        UnityGuid.NormalizeNonZero(request.Target.HistoricalGuid, "historical target guid");
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            request.Target.LogicalPath
        };
        foreach (var sample in request.Samples)
        {
            ValidateLogicalPath(sample.LogicalPath);
            if (!MandatoryExtensions.Contains(Path.GetExtension(sample.LogicalPath)) ||
                !paths.Add(sample.LogicalPath) ||
                sample.HistoricalLine is < 1 || sample.HistoricalColumn is < 1)
            {
                throw new InvalidOperationException("Comparison sample paths or expectations are invalid.");
            }
        }
    }

    internal static void ValidateVerification(
        ParserSelectionManifest manifest,
        string manifestSha256,
        ParserSelectionVerification verification)
    {
        if (verification.Schema != "parser-selection-real-sample-verification-v1" ||
            verification.RunId != manifest.RunId ||
            !string.Equals(
                verification.DatasetManifestSha256,
                manifestSha256,
                StringComparison.Ordinal) ||
            verification.EntryCount != manifest.Entries.Count ||
            verification.VerifiedEntryCount != manifest.Entries.Count ||
            verification.MismatchCount != 0 ||
            !verification.Passed)
        {
            throw new InvalidOperationException(
                "Stage 1 manifest does not have a matching complete independent verification.");
        }
    }

    internal static void ValidateAddendum(ComparisonAddendum addendum)
    {
        if (addendum.Schema != "unity-yaml-provider-comparison-addendum-v1" ||
            addendum.StabilityState != "captured_stable_pair_pending_independent_adjudication" ||
            addendum.Samples.Count < 1 || addendum.Samples.Count > MaximumComparisonSamples ||
            !Sha256Pattern.IsMatch(addendum.ComparisonRequestSha256) ||
            !Sha256Pattern.IsMatch(addendum.HistoricalReportSha256))
        {
            throw new InvalidOperationException("Unsupported or invalid comparison addendum.");
        }

        ValidateLockedPair(addendum.Target);
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            addendum.Target.LogicalPath
        };
        foreach (var sample in addendum.Samples)
        {
            ValidateLockedPair(sample.Pair);
            if (!paths.Add(sample.Pair.LogicalPath))
            {
                throw new InvalidOperationException("Comparison addendum paths must be unique.");
            }
        }
    }

    internal static void ValidateProjectIdentity(
        string sourceProjectRoot,
        ParserSelectionManifest manifest,
        ComparisonAddendum addendum)
    {
        var projectName = Path.GetFileName(sourceProjectRoot);
        if (!string.Equals(projectName, manifest.SourceProjectName, StringComparison.Ordinal) ||
            !string.Equals(projectName, addendum.SourceProjectName, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The selected source project does not match the locked manifest/addendum identity.");
        }
    }

    private static LockedAssetPair LockPair(string logicalPath, AssetReadOutcome outcome)
    {
        return new LockedAssetPair(
            logicalPath,
            outcome.Node!.Guid,
            ToDigest(outcome.SourceSeal!),
            ToDigest(outcome.MetaSeal!));
    }

    private static LockedFileDigest ToDigest(FileSeal seal)
    {
        return new LockedFileDigest(
            seal.Length,
            seal.Sha256,
            new DateTimeOffset(DateTime.FromFileTimeUtc(
                seal.Signature.LastWriteTimeUtcTicks)));
    }

    internal static bool DigestMatches(LockedFileDigest expected, FileSeal actual)
    {
        return expected.Bytes == actual.Length &&
            string.Equals(expected.Sha256, actual.Sha256, StringComparison.Ordinal) &&
            expected.LastWriteUtc.UtcDateTime.ToFileTimeUtc() ==
                actual.Signature.LastWriteTimeUtcTicks;
    }

    private static bool LockedPairMatches(LockedAssetPair first, LockedAssetPair second)
    {
        return string.Equals(first.MetaGuid, second.MetaGuid, StringComparison.Ordinal) &&
            first.Source == second.Source && first.Meta == second.Meta;
    }

    private static void ValidateLockedPair(LockedAssetPair pair)
    {
        ValidateLogicalPath(pair.LogicalPath);
        UnityGuid.NormalizeNonZero(pair.MetaGuid, "locked meta guid");
        ValidateDigest(pair.Source);
        ValidateDigest(pair.Meta);
    }

    private static void ValidateDigest(LockedFileDigest digest)
    {
        if (digest.Bytes < 0 || !Sha256Pattern.IsMatch(digest.Sha256))
        {
            throw new InvalidOperationException("Locked file digest is invalid.");
        }
    }

    internal static string ResolveSourcePath(string projectRoot, string logicalPath)
    {
        ValidateLogicalPath(logicalPath);
        var path = Path.GetFullPath(Path.Combine(
            projectRoot,
            logicalPath.Replace('/', Path.DirectorySeparatorChar)));
        var rootPrefix = projectRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!path.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Logical path escaped the selected source project.");
        }

        RealSampleArguments.AssertNoReparsePoint(projectRoot, path);
        RealSampleArguments.AssertNoReparsePoint(projectRoot, path + ".meta");
        if (!File.Exists(path) || !File.Exists(path + ".meta"))
        {
            throw new FileNotFoundException("The locked source/meta pair is missing.");
        }

        return path;
    }

    private static void ValidateLogicalPath(string logicalPath)
    {
        if (string.IsNullOrWhiteSpace(logicalPath) ||
            !logicalPath.StartsWith("Assets/", StringComparison.Ordinal) ||
            logicalPath.Contains('\\') || logicalPath.Contains(':') ||
            logicalPath.Contains("//", StringComparison.Ordinal) ||
            logicalPath.Split('/').Any(value => value is "." or ".." or ""))
        {
            throw new InvalidOperationException("Expected a normalized Assets-relative logical path.");
        }
    }

    private static string ResourceClass(string logicalPath)
    {
        return Path.GetExtension(logicalPath).ToLowerInvariant() switch
        {
            ".prefab" => "unity_yaml_prefab",
            ".unity" => "unity_yaml_scene",
            ".mat" => "unity_yaml_material",
            ".asset" => "unity_yaml_asset",
            ".anim" => "unity_yaml_animation",
            ".controller" => "unity_yaml_controller",
            _ => throw new InvalidOperationException("Comparison sample is not mandatory Unity YAML.")
        };
    }

    private static AdjudicationEvidence ToEvidence(NormalizedReferenceFact fact)
    {
        return new AdjudicationEvidence(
            fact.TargetGuid,
            fact.Relation,
            fact.Evidence.FieldPath,
            fact.Evidence.SourceLine,
            fact.Evidence.SourceColumn,
            fact.Evidence.TargetFileId,
            fact.Evidence.SerializedType,
            fact.Evidence.SourceDocument);
    }

    private static string ToSnakeCase(ReferenceRelation relation)
    {
        return relation switch
        {
            ReferenceRelation.MaterialShader => "material_shader",
            ReferenceRelation.ComponentScript => "component_script",
            ReferenceRelation.PrefabSource => "prefab_source",
            ReferenceRelation.MetaExternalObject => "meta_external_object",
            _ => "serialized_reference"
        };
    }

    private static string CancellationCode(
        CancellationTokenSource fileCancellation,
        CancellationToken stageToken,
        ProcessMetricSampler metrics,
        string fallback)
    {
        if (metrics.WorkingSetExceeded)
        {
            return "working_set_guard";
        }
        if (stageToken.IsCancellationRequested)
        {
            return "stage_timeout";
        }
        if (fileCancellation.IsCancellationRequested)
        {
            return "file_timeout";
        }
        return fallback;
    }

    private static string? SanitizeMessage(string? message, RealSampleAdjudicationOptions options)
    {
        if (message == null)
        {
            return null;
        }
        var sanitized = message
            .Replace(options.SourceProjectRoot, "<source-project>", StringComparison.OrdinalIgnoreCase)
            .Replace(options.OutputProjectRoot, "<output-project>", StringComparison.OrdinalIgnoreCase);
        return sanitized.Length <= 512 ? sanitized : sanitized[..512];
    }

    private static void ThrowIfGuardStopped(
        CancellationTokenSource stageCancellation,
        ProcessMetricSampler metrics)
    {
        if (metrics.WorkingSetExceeded)
        {
            throw new InvalidOperationException("Comparison capture exceeded the Working Set guard.");
        }
        if (stageCancellation.IsCancellationRequested)
        {
            throw new TimeoutException("Comparison capture exceeded the stage timeout.");
        }
    }

    private static string FileResultsSafeId(string logicalPath)
    {
        var hash = System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(logicalPath));
        return Convert.ToHexString(hash.AsSpan(0, 8)).ToLowerInvariant();
    }

    private sealed record AdjudicationCandidate(
        string LogicalPath,
        string ResourceClass,
        string SelectionSource,
        LockedAssetPair Expected,
        bool IsComparison,
        string? ComparisonTargetGuid,
        ReferenceRelation? ComparisonRelation,
        long? ComparisonTargetFileId);

    private sealed record ProcessedFile(
        AdjudicationFileResult Result,
        ComparisonFactObservation Comparison);

    private sealed class FactObservation
    {
        private readonly AdjudicationCandidate candidate;
        private readonly Dictionary<string, int> relationCounts = new(StringComparer.Ordinal);
        private readonly List<AdjudicationEvidence> evidence = new(MaximumEvidencePerFile);
        private readonly List<AdjudicationEvidence> comparisonEvidence =
            new(MaximumEvidencePerFile);
        private int comparisonCount;

        public FactObservation(AdjudicationCandidate candidate)
        {
            this.candidate = candidate;
        }

        public int BatchCount { get; private set; }

        public int FactCount { get; private set; }

        public int DiagnosticCount { get; private set; }

        public IReadOnlyList<AdjudicationEvidence> Evidence => evidence;

        public IReadOnlyList<AdjudicationNamedCount> Relations => relationCounts
            .Select(value => new AdjudicationNamedCount(value.Key, value.Value))
            .OrderBy(value => value.Name, StringComparer.Ordinal)
            .ToArray();

        public ComparisonFactObservation Comparison => new(
            comparisonCount,
            comparisonEvidence.ToArray());

        public void Accept(FactBatch batch)
        {
            BatchCount++;
            foreach (var fact in batch.Facts)
            {
                FactCount++;
                var relation = ToSnakeCase(fact.Relation);
                relationCounts[relation] = relationCounts.GetValueOrDefault(relation) + 1;
                if (evidence.Count < MaximumEvidencePerFile)
                {
                    evidence.Add(ToEvidence(fact));
                }

                if (candidate.IsComparison &&
                    string.Equals(
                        fact.TargetGuid,
                        candidate.ComparisonTargetGuid,
                        StringComparison.Ordinal) &&
                    fact.Relation == candidate.ComparisonRelation &&
                    (candidate.ComparisonTargetFileId == null ||
                     fact.Evidence.TargetFileId == candidate.ComparisonTargetFileId))
                {
                    comparisonCount++;
                    if (comparisonEvidence.Count < MaximumEvidencePerFile)
                    {
                        comparisonEvidence.Add(ToEvidence(fact));
                    }
                }
            }
        }

        public void AcceptDiagnostic()
        {
            DiagnosticCount++;
        }
    }

    private sealed record ComparisonFactObservation(
        int Count,
        IReadOnlyList<AdjudicationEvidence> Evidence)
    {
        public static ComparisonFactObservation Empty { get; } =
            new(0, Array.Empty<AdjudicationEvidence>());
    }
}

internal sealed class StableSourceTextSession : IDisposable
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    private readonly FileSeal expected;
    private readonly FileStream stream;
    private readonly FileSignature? handleBefore;
    private readonly FileSignature pathBefore;

    private StableSourceTextSession(
        FileSeal expected,
        FileStream stream,
        FileSignature? handleBefore,
        FileSignature pathBefore,
        StreamReader reader)
    {
        this.expected = expected;
        this.stream = stream;
        this.handleBefore = handleBefore;
        this.pathBefore = pathBefore;
        Reader = reader;
    }

    public TextReader Reader { get; }

    public static StableSourceTextSession Open(FileSeal expected)
    {
        var stream = new FileStream(
            expected.Path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            StableFileReader.BufferSize,
            FileOptions.SequentialScan);
        try
        {
            var strong = expected.Signature.Strength == FileIdentityStrength.Strong;
            var handleBefore = strong
                ? WindowsFileIdentity.CaptureHandle(stream.SafeFileHandle)
                : null;
            var pathBefore = strong
                ? WindowsFileIdentity.CapturePath(expected.Path)
                : WindowsFileIdentity.CaptureWeakPath(expected.Path);
            if (!pathBefore.EquivalentTo(expected.Signature) ||
                (handleBefore != null &&
                 (!handleBefore.EquivalentTo(expected.Signature) ||
                  !handleBefore.EquivalentTo(pathBefore))))
            {
                throw new IOException("Source identity changed before parsing.");
            }

            RejectNonUtf8Bom(stream);
            var reader = new StreamReader(
                stream,
                StrictUtf8,
                detectEncodingFromByteOrderMarks: true,
                bufferSize: StableFileReader.BufferSize,
                leaveOpen: true);
            return new StableSourceTextSession(expected, stream, handleBefore, pathBefore, reader);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    public bool IdentityStillMatches()
    {
        try
        {
            if (expected.Signature.Strength == FileIdentityStrength.Weak)
            {
                var weakPathAfter = WindowsFileIdentity.CaptureWeakPath(expected.Path);
                return pathBefore.EquivalentTo(weakPathAfter) &&
                    weakPathAfter.EquivalentTo(expected.Signature);
            }

            var handleAfter = WindowsFileIdentity.CaptureHandle(stream.SafeFileHandle);
            var pathAfter = WindowsFileIdentity.CapturePath(expected.Path);
            return handleBefore != null &&
                handleBefore.EquivalentTo(handleAfter) &&
                pathBefore.EquivalentTo(pathAfter) &&
                handleAfter.EquivalentTo(pathAfter) &&
                handleAfter.EquivalentTo(expected.Signature);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or
                System.ComponentModel.Win32Exception or WeakIdentityUnavailableException)
        {
            return false;
        }
    }

    public void Dispose()
    {
        Reader.Dispose();
        stream.Dispose();
    }

    private static void RejectNonUtf8Bom(FileStream stream)
    {
        Span<byte> prefix = stackalloc byte[4];
        var count = stream.Read(prefix);
        stream.Position = 0;
        var utf16 = count >= 2 &&
            ((prefix[0] == 0xff && prefix[1] == 0xfe) ||
             (prefix[0] == 0xfe && prefix[1] == 0xff));
        var utf32BigEndian = count >= 4 &&
            prefix[0] == 0x00 && prefix[1] == 0x00 &&
            prefix[2] == 0xfe && prefix[3] == 0xff;
        if (utf16 || utf32BigEndian)
        {
            throw new DecoderFallbackException("Unity YAML real samples must use UTF-8.");
        }
    }
}

internal sealed class ProcessMetricSampler : IDisposable
{
    private readonly object gate = new();
    private readonly Process process = Process.GetCurrentProcess();
    private readonly long maximumWorkingSetBytes;
    private readonly CancellationTokenSource cancellation;
    private readonly Timer timer;
    private bool disposed;

    public ProcessMetricSampler(
        long maximumWorkingSetBytes,
        CancellationTokenSource cancellation)
    {
        this.maximumWorkingSetBytes = maximumWorkingSetBytes;
        this.cancellation = cancellation;
        timer = new Timer(_ => SampleNow(), null, TimeSpan.Zero, TimeSpan.FromMilliseconds(25));
    }

    public long PeakWorkingSetBytes { get; private set; }

    public long PeakPrivateBytes { get; private set; }

    public bool WorkingSetExceeded { get; private set; }

    public void SampleNow()
    {
        lock (gate)
        {
            if (disposed)
            {
                return;
            }
            process.Refresh();
            PeakWorkingSetBytes = Math.Max(PeakWorkingSetBytes, process.WorkingSet64);
            PeakPrivateBytes = Math.Max(PeakPrivateBytes, process.PrivateMemorySize64);
            if (PeakWorkingSetBytes > maximumWorkingSetBytes && !WorkingSetExceeded)
            {
                WorkingSetExceeded = true;
                cancellation.Cancel();
            }
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed)
            {
                return;
            }
            process.Refresh();
            PeakWorkingSetBytes = Math.Max(PeakWorkingSetBytes, process.WorkingSet64);
            PeakPrivateBytes = Math.Max(PeakPrivateBytes, process.PrivateMemorySize64);
            disposed = true;
        }
        timer.Dispose();
        process.Dispose();
    }
}
