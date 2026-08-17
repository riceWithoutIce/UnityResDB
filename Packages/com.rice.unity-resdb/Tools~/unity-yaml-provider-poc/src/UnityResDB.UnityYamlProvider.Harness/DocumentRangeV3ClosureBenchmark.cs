using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV3ClosureBenchmarkRunner
{
    private const string SuiteRevision =
        "unity-yaml-document-range-v3-four-worker-closure-slice-1";
    private const string ContractIdentity = "unity-yaml-document-range-parallelism/v3";
    private const string ConfigurationIdentity =
        "unity-yaml-document-range-parallelism-v3-four-worker-closure-size2m-ranges15-runs3-deadline120s";
    private const string SourceGuid = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const int AttemptCount = 3;
    private const int ExpectedRangeCount = 15;
    private const int DocumentCount = 28_032;
    private const int DiagnosticsPerDocument = 6;
    private const int PaddingCharacters = 800;

    private static readonly int[] ExpectedWorklistRangeCounts = { 4, 4, 4, 3 };

    public int Run(PocOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var startedUtc = DateTimeOffset.UtcNow;
        var corpusRoot = options.CreateDocumentRangeV3ClosureCorpusRunRoot();
        var reportRoot = options.CreateDocumentRangeV3ClosureReportRunRoot();
        var sourcePath = CreateGeneratedScene(corpusRoot);
        var metaPath = sourcePath + ".meta";
        var sourceInfo = new FileInfo(sourcePath);
        var metaInfo = new FileInfo(metaPath);
        var sourceSha256 = HashFile(sourcePath);
        var metaSha256 = HashFile(metaPath);
        var limits = ClosureLimits().Validate();
        var attempts = new List<DocumentRangeV3ClosureAttempt>(AttemptCount);

        for (var attemptNumber = 1; attemptNumber <= AttemptCount; attemptNumber++)
        {
            attempts.Add(RunAttempt(
                options.ProjectRoot,
                corpusRoot,
                sourcePath,
                metaPath,
                sourceInfo,
                metaInfo,
                sourceSha256,
                metaSha256,
                limits,
                attemptNumber));
        }

        var crossRunGateFailures = BuildCrossRunGateFailures(attempts);
        var passed = attempts.All(value => value.GateFailures.Count == 0) &&
            crossRunGateFailures.Count == 0;
        var report = new DocumentRangeV3ClosureReport(
            "unity-yaml-document-range-v3-four-worker-closure-benchmark-v1",
            SuiteRevision,
            ContractIdentity,
            ConfigurationIdentity,
            options.RunId,
            startedUtc,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ?? "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ?? "unknown",
            MaximumSceneExecuted: false,
            AttemptCount,
            ExpectedRangeCount,
            ExpectedWorklistRangeCounts,
            sourceInfo.Length,
            sourceSha256,
            metaSha256,
            limits,
            passed
                ? "four_worker_closure_baseline_complete"
                : "stop_four_worker_closure_failure",
            crossRunGateFailures,
            attempts,
            "This explicit generated-only closure benchmark measures the frozen four-worker and four-Parser v3 route over exactly fifteen complete-document ranges and three identical attempts. It records planning, Parser, join, deterministic reduction, final drain, process CPU, Working Set, worker overlap, local digest spill, semantic digests, and complete resource receipts. Generated source, meta, staging, spills, logs, and reports remain below the selected project's Library/ResDB. The benchmark does not read project Assets or Packages, execute a representative or maximum Scene, claim or alter any formal attempt marker, start Unity, call AssetDatabase, change the locked formal result, add a fifth worker or Parser, approve production integration, or enable fallback.");
        DocumentRangeV3ClosureReportWriter.Write(reportRoot, report);

        Console.WriteLine(
            $"Document-range v3 four-worker closure attempts: " +
            $"{attempts.Count(value => value.GateFailures.Count == 0)}/{attempts.Count}");
        Console.WriteLine($"Decision: {report.Decision}");
        Console.WriteLine("Maximum Scene executed: false");
        Console.WriteLine("Fifth Parser executed: false");
        Console.WriteLine(
            $"Report JSON: {Path.Combine(reportRoot, "document-range-v3-four-worker-closure.json")}");
        Console.WriteLine(
            $"Report Markdown: {Path.Combine(reportRoot, "document-range-v3-four-worker-closure.md")}");
        return passed ? 0 : 1;
    }

    private static DocumentRangeV3ClosureAttempt RunAttempt(
        string outputProjectRoot,
        string corpusRoot,
        string sourcePath,
        string metaPath,
        FileInfo sourceInfo,
        FileInfo metaInfo,
        string sourceSha256,
        string metaSha256,
        DocumentRangeV3Limits limits,
        int attemptNumber)
    {
        var spillRoot = Path.Combine(
            corpusRoot,
            "staging",
            $"attempt-{attemptNumber:D2}");
        var request = new DocumentRangeV3ParseRequest(
            sourcePath,
            metaPath,
            "Assets/GeneratedClosure.unity",
            outputProjectRoot,
            spillRoot,
            SourceGuid,
            sourceInfo.Length,
            sourceSha256,
            sourceInfo.LastWriteTimeUtc.ToFileTimeUtc(),
            metaInfo.Length,
            metaSha256,
            metaInfo.LastWriteTimeUtc.ToFileTimeUtc(),
            limits);
        using var process = Process.GetCurrentProcess();
        var cpuBefore = process.TotalProcessorTime;
        var result = new ParallelParseSessionV3().ExecuteAsync(
            request,
            CancellationToken.None).GetAwaiter().GetResult();
        process.Refresh();
        var cpuMilliseconds = (process.TotalProcessorTime - cpuBefore).TotalMilliseconds;
        var spillCount = Directory.Exists(spillRoot)
            ? Directory.EnumerateFiles(spillRoot, "*.bin", SearchOption.AllDirectories).Count()
            : 0;
        var sourceUnchanged = string.Equals(
            HashFile(sourcePath),
            sourceSha256,
            StringComparison.Ordinal);
        var metaUnchanged = string.Equals(
            HashFile(metaPath),
            metaSha256,
            StringComparison.Ordinal);
        var phases = BuildPhaseTiming(result.Timing, cpuMilliseconds);
        var gateFailures = BuildAttemptGateFailures(
            result,
            phases,
            sourceInfo.Length,
            spillCount,
            sourceUnchanged,
            metaUnchanged);
        return new DocumentRangeV3ClosureAttempt(
            attemptNumber,
            phases,
            spillCount,
            sourceUnchanged,
            metaUnchanged,
            gateFailures,
            result);
    }

    private static DocumentRangeV3ClosurePhaseTiming BuildPhaseTiming(
        DocumentRangeV3TimingReceipt timing,
        double cpuMilliseconds)
    {
        return new DocumentRangeV3ClosurePhaseTiming(
            timing.PlanningCompletedMilliseconds,
            Math.Max(0, timing.LastWorkerCompletedMilliseconds -
                timing.FirstWorkerStartMilliseconds),
            Math.Max(0, timing.JoinCompletedMilliseconds -
                timing.LastWorkerCompletedMilliseconds),
            Math.Max(0, timing.ReductionCompletedMilliseconds -
                timing.JoinCompletedMilliseconds),
            Math.Max(0, timing.FinalDrainMilliseconds -
                timing.ReductionCompletedMilliseconds),
            timing.IntegrityEofMilliseconds,
            cpuMilliseconds);
    }

    private static IReadOnlyList<string> BuildAttemptGateFailures(
        DocumentRangeV3ParseResult result,
        DocumentRangeV3ClosurePhaseTiming phases,
        long sourceLength,
        int spillCount,
        bool sourceUnchanged,
        bool metaUnchanged)
    {
        var failures = new List<string>();
        AddFailure(failures, !result.Success, "session_success");
        AddFailure(failures, result.WorkerCount != 4, "worker_count");
        AddFailure(failures, result.RangeCount != ExpectedRangeCount, "range_count");
        AddFailure(
            failures,
            !result.WorkerReceipts.OrderBy(value => value.WorkerIndex)
                .Select(value => value.AssignedRangeIndices.Count)
                .SequenceEqual(ExpectedWorklistRangeCounts),
            "worklist_shape");
        AddFailure(
            failures,
            result.WorkerReceipts.Count != 4 ||
                result.WorkerReceipts.Select(value => value.ManagedThreadId).Distinct().Count() != 4 ||
                result.WorkerReceipts.Any(value =>
                    !string.Equals(value.Status, "success", StringComparison.Ordinal) ||
                    value.ParserBytesRead != value.AssignedBytes),
            "isolated_worker_receipts");
        AddFailure(
            failures,
            result.Timing.MaximumConcurrentWorkers != 4 ||
                result.Timing.MaximumConcurrentParsers != 4 ||
                result.Timing.DedicatedWorkerThreadCount != 4 ||
                result.Timing.FourWorkerOverlapMilliseconds <= 0 ||
                result.Timing.FourParserOverlapMilliseconds <= 0,
            "four_worker_parser_overlap");
        AddFailure(
            failures,
            result.Timing.PeerWaitMilliseconds != 0 ||
                result.Timing.SharedQueueWaitMilliseconds != 0 ||
                result.WorkerReceipts.Any(value =>
                    value.PeerWaitMilliseconds != 0 ||
                    value.SharedQueueWaitMilliseconds != 0),
            "no_peer_or_shared_queue_wait");
        AddFailure(failures, !RangesCoverSource(result), "range_coverage");
        AddFailure(
            failures,
            result.SourceLength != sourceLength ||
                result.Timing.IntegrityBytesRead != sourceLength ||
                result.Timing.ParserBytesRead != sourceLength ||
                result.Timing.CoordinateBases.Count != ExpectedRangeCount,
            "complete_source_reads");
        AddFailure(
            failures,
            result.DocumentCount != DocumentCount ||
                result.ProvisionalFactCount != DocumentCount ||
                result.CommittedFactCount != DocumentCount ||
                result.DiagnosticCount != DocumentCount * DiagnosticsPerDocument ||
                string.IsNullOrWhiteSpace(result.FactEvidenceSha256) ||
                string.IsNullOrWhiteSpace(result.DiagnosticSha256),
            "complete_semantic_evidence");
        AddFailure(
            failures,
            phases.PlanningMilliseconds < 0 || phases.ParserMilliseconds <= 0 ||
                phases.ReductionMilliseconds <= 0 || phases.DrainMilliseconds < 0 ||
                phases.ProcessCpuMilliseconds <= 0,
            "phase_timing");
        AddFailure(
            failures,
            !result.Resources.Balanced || result.Resources.Outstanding != 0 ||
                result.StateHistory.Count == 0 ||
                result.StateHistory[^1] != DocumentRangeV3SessionState.Disposed,
            "resource_balance");
        AddFailure(
            failures,
            HasForbiddenSharedDataPathResource(result),
            "no_shared_data_path_resources");
        AddFailure(failures, result.SpilledBytes <= 0, "digest_spill_exercised");
        AddFailure(failures, spillCount != 0, "spill_cleanup");
        AddFailure(failures, !sourceUnchanged, "source_unchanged");
        AddFailure(failures, !metaUnchanged, "meta_unchanged");
        return failures;
    }

    private static IReadOnlyList<string> BuildCrossRunGateFailures(
        IReadOnlyList<DocumentRangeV3ClosureAttempt> attempts)
    {
        var failures = new List<string>();
        AddFailure(failures, attempts.Count != AttemptCount, "attempt_count");
        if (attempts.Count == 0)
        {
            return failures;
        }

        var first = attempts[0].Result;
        var firstRanges = RangeIdentity(first);
        var firstWorklists = WorklistIdentity(first);
        AddFailure(
            failures,
            attempts.Any(value => value.GateFailures.Count != 0),
            "attempt_gate_failure");
        AddFailure(
            failures,
            attempts.Any(value =>
                value.Result.DocumentCount != first.DocumentCount ||
                value.Result.ProvisionalFactCount != first.ProvisionalFactCount ||
                value.Result.CommittedFactCount != first.CommittedFactCount ||
                value.Result.DiagnosticCount != first.DiagnosticCount),
            "semantic_count_repeatability");
        AddFailure(
            failures,
            attempts.Any(value =>
                !string.Equals(
                    value.Result.FactEvidenceSha256,
                    first.FactEvidenceSha256,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    value.Result.DiagnosticSha256,
                    first.DiagnosticSha256,
                    StringComparison.Ordinal)),
            "semantic_digest_repeatability");
        AddFailure(
            failures,
            attempts.Any(value => !string.Equals(
                RangeIdentity(value.Result),
                firstRanges,
                StringComparison.Ordinal)),
            "range_plan_repeatability");
        AddFailure(
            failures,
            attempts.Any(value => !string.Equals(
                WorklistIdentity(value.Result),
                firstWorklists,
                StringComparison.Ordinal)),
            "worklist_repeatability");
        return failures;
    }

    private static bool RangesCoverSource(DocumentRangeV3ParseResult result)
    {
        if (result.RangeReceipts.Count != result.RangeCount)
        {
            return false;
        }

        var nextByte = 0L;
        var nextDocument = 0;
        foreach (var range in result.RangeReceipts.OrderBy(value => value.RangeIndex))
        {
            if (!string.Equals(range.Status, "success", StringComparison.Ordinal) ||
                range.StartByteOffset != nextByte ||
                range.GlobalDocumentStartOrdinal != nextDocument ||
                range.BytesConsumed != range.EndByteOffsetExclusive - range.StartByteOffset ||
                range.GlobalDocumentEndOrdinalExclusive !=
                    range.GlobalDocumentStartOrdinal + range.LocalDocumentCount)
            {
                return false;
            }
            nextByte = range.EndByteOffsetExclusive;
            nextDocument = range.GlobalDocumentEndOrdinalExclusive;
        }
        return nextByte == result.SourceLength && nextDocument == result.DocumentCount;
    }

    private static bool HasForbiddenSharedDataPathResource(DocumentRangeV3ParseResult result)
    {
        var forbidden = new HashSet<string>(StringComparer.Ordinal)
        {
            "aggregate_queue",
            "aggregator_task",
            "range_queue",
            "shared_parser",
            "shared_queue",
            "shared_source_handle"
        };
        return result.Resources.Resources.Any(value => forbidden.Contains(value.Name));
    }

    private static string RangeIdentity(DocumentRangeV3ParseResult result)
    {
        return string.Join(
            ';',
            result.RangeReceipts.OrderBy(value => value.RangeIndex).Select(value =>
                $"{value.RangeIndex}:{value.StartByteOffset}:{value.EndByteOffsetExclusive}"));
    }

    private static string WorklistIdentity(DocumentRangeV3ParseResult result)
    {
        return string.Join(
            ';',
            result.WorkerReceipts.OrderBy(value => value.WorkerIndex).Select(value =>
                $"{value.WorkerIndex}:{string.Join(',', value.AssignedRangeIndices)}"));
    }

    private static DocumentRangeV3Limits ClosureLimits()
    {
        return new DocumentRangeV3Limits(
            WorkerCount: 4,
            FileDeadline: TimeSpan.FromSeconds(120),
            ActivationThresholdBytes: 1024L * 1024,
            TargetRangeBytes: 2L * 1024 * 1024,
            BoundarySearchRadiusBytes: 256L * 1024,
            SmallTailBytes: 1024L * 1024,
            MaximumMergedRangeBytes: 3L * 1024 * 1024,
            MaximumLogicalRanges: 32,
            MaximumSourceBytes: 64L * 1024 * 1024,
            MaximumDocumentCount: 100_000,
            MaximumSpillBytes: 256L * 1024 * 1024,
            ReadBufferBytes: 64 * 1024,
            MaximumRetainedFactsPerRange: 0,
            MaximumRetainedDiagnosticsPerRange: 0,
            MaximumWorkingSetBytes: 1024L * 1024 * 1024,
            LocalBatchTargetBytes: 64 * 1024,
            MaximumLocalBatchItems: 1024,
            FactBatchLimits: new FactBatchLimits(64, 1024 * 1024));
    }

    private static string CreateGeneratedScene(string corpusRoot)
    {
        var sourcePath = Path.Combine(corpusRoot, "four-worker-closure.unity");
        using (var stream = new FileStream(
            sourcePath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            64 * 1024,
            FileOptions.SequentialScan))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(false, true), 64 * 1024))
        {
            writer.NewLine = "\n";
            writer.Write("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
            var padding = new string('x', PaddingCharacters);
            for (var document = 0; document < DocumentCount; document++)
            {
                writer.Write("--- !u!114 &");
                writer.Write(1000 + document);
                writer.Write('\n');
                writer.Write("MonoBehaviour:\n");
                writer.Write("  m_Target: {fileID: ");
                writer.Write(2000 + document);
                writer.Write(", guid: ");
                writer.Write((document + 1).ToString("x32"));
                writer.Write(", type: 3}\n");
                for (var diagnostic = 0; diagnostic < DiagnosticsPerDocument; diagnostic++)
                {
                    writer.Write("  m_Local");
                    writer.Write(diagnostic);
                    writer.Write(": {fileID: ");
                    writer.Write(3000 + diagnostic);
                    writer.Write("}\n");
                }
                writer.Write("  m_Padding: ");
                writer.Write(padding);
                writer.Write('\n');
            }
        }
        RealSampleAdjudicationReportWriter.WriteNewFile(
            sourcePath + ".meta",
            new UTF8Encoding(false, true).GetBytes(
                "fileFormatVersion: 2\nguid: " + SourceGuid + "\n"));
        return sourcePath;
    }

    private static string HashFile(string path)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            64 * 1024,
            FileOptions.SequentialScan);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static void AddFailure(List<string> failures, bool condition, string name)
    {
        if (condition)
        {
            failures.Add(name);
        }
    }
}
