using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV3ContractRunner
{
    private const string SuiteRevision =
        "unity-yaml-isolated-document-range-parallelism-v3-slice-1";
    private const string ContractIdentity = "unity-yaml-document-range-parallelism/v3";
    private const string ConfigurationIdentity =
        "unity-yaml-document-range-parallelism-v3-isolated-size128m-workers4-deadline120s";
    private const string SourceGuid = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const long TestActivationBytes = 32L * 1024;
    private const long TestTargetBytes = 16L * 1024;
    private const long TestSearchRadiusBytes = 4L * 1024;
    private const long TestSmallTailBytes = 8L * 1024;
    private const long TestMaximumMergedBytes = 24L * 1024;
    private const int TestLocalBatchTargetBytes = 4 * 1024;
    private const int TestMaximumLocalBatchItems = 16;
    private const long MaximumWorkingSetBytes = 1024L * 1024 * 1024;

    private readonly List<DocumentRangeV3AttemptObservation> attempts = new();
    private string corpusRoot = string.Empty;
    private string outputProjectRoot = string.Empty;

    public int Run(PocOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var started = DateTimeOffset.UtcNow;
        outputProjectRoot = options.ProjectRoot;
        corpusRoot = options.CreateDocumentRangeV3CorpusRunRoot();
        var fixtures = RunFixtures();
        var decision = fixtures.All(value => value.Passed)
            ? "ready_for_isolated_document_range_benchmark"
            : "stop_document_range_v3_contract_failure";
        var report = new DocumentRangeV3ContractReport(
            "unity-yaml-isolated-document-range-contract-report-v3",
            SuiteRevision,
            ContractIdentity,
            ConfigurationIdentity,
            options.RunId,
            started,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ?? "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ?? "unknown",
            DocumentRangeV3Limits.Locked(),
            new[] { 1, 4 },
            decision,
            fixtures,
            attempts.ToArray(),
            "This explicit, disabled-by-default suite validates generated Scene inputs only. " +
            "It preassigns size-targeted complete-document ranges to one or four immutable " +
            "contiguous worklists. Each dedicated worker owns its source handle, Parser, " +
            "Provider, byte-targeted local batches, digest spill, and resource ledger. The " +
            "complete integrity lane is independent, and deterministic reduction starts only " +
            "after every worker and integrity task terminates. Generated sources, metadata, " +
            "spills, logs, and reports remain below the selected project's Library/ResDB. " +
            "The suite does not run Unity or AssetDatabase, read project Assets or Packages, " +
            "modify source assets, publish a generation, execute a maximum-Scene attempt, " +
            "approve production integration, or enable automatic fallback.");
        var reportRoot = options.CreateDocumentRangeV3ReportRunRoot();
        DocumentRangeV3ContractReportWriter.Write(reportRoot, report);

        Console.WriteLine(
            $"Document-range v3 contract fixtures: " +
            $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine(
            $"Report JSON: {Path.Combine(reportRoot, "document-range-v3-report.json")}");
        Console.WriteLine(
            $"Report Markdown: {Path.Combine(reportRoot, "document-range-v3-report.md")}");
        return fixtures.All(value => value.Passed) ? 0 : 1;
    }

    private IReadOnlyList<ContractFixtureResult> RunFixtures()
    {
        return new (string Name, Func<Task> Test)[]
        {
            ("locked_configuration_matches_isolated_contract", LockedConfigurationAsync),
            ("one_and_four_workers_preserve_plan_evidence_and_coordinates", WorkerMatrixAsync),
            ("four_dedicated_workers_overlap_without_shared_wait", DedicatedWorkerOverlapAsync),
            ("diagnostic_density_uses_worker_local_byte_batches", DiagnosticDensityAsync),
            ("integrity_eof_is_independent_of_delayed_worker", IntegrityIndependenceAsync),
            ("worker_spill_exhaustion_drains_and_removes_files", WorkerSpillFailureAsync),
            ("worker_failure_cancels_siblings_and_commits_zero", WorkerFailureAsync),
            ("caller_cancellation_joins_all_independent_workers", CallerCancellationAsync),
            ("meta_drift_fails_after_reduction_and_commits_zero", MetaDriftAsync),
            ("repeated_sessions_balance_resources_and_remove_spills", RepeatedSessionsAsync)
        }.Select(value => RunOne(value.Name, value.Test)).ToArray();
    }

    private ContractFixtureResult RunOne(string name, Func<Task> test)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            test().GetAwaiter().GetResult();
            stopwatch.Stop();
            return new ContractFixtureResult(name, true, ToMicroseconds(stopwatch.ElapsedTicks), null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch.ElapsedTicks),
                exception.ToString());
        }
    }

    private static Task LockedConfigurationAsync()
    {
        var limits = DocumentRangeV3Limits.Locked().Validate();
        Require(limits.WorkerCount == 4, "The v3 locked worker count changed.");
        Require(limits.FileDeadline == TimeSpan.FromSeconds(120),
            "The v3 locked deadline changed.");
        Require(limits.ActivationThresholdBytes == 256L * 1024 * 1024 &&
            limits.TargetRangeBytes == 128L * 1024 * 1024,
            "The v3 locked activation or target size changed.");
        Require(limits.BoundarySearchRadiusBytes == 16L * 1024 * 1024 &&
            limits.SmallTailBytes == 64L * 1024 * 1024 &&
            limits.MaximumMergedRangeBytes == 192L * 1024 * 1024,
            "The v3 locked boundary or tail policy changed.");
        Require(limits.MaximumLogicalRanges == 32 &&
            limits.MaximumSourceBytes == 2047L * 1024 * 1024 &&
            limits.MaximumDocumentCount == 4_000_000,
            "The v3 locked source coverage limits changed.");
        Require(limits.MaximumSpillBytes == 1024L * 1024 * 1024 &&
            limits.MaximumWorkingSetBytes == 1024L * 1024 * 1024,
            "The v3 locked process envelope changed.");
        Require(limits.LocalBatchTargetBytes == 256 * 1024 &&
            limits.MaximumLocalBatchItems == 4096,
            "The v3 locked worker-local batch policy changed.");
        Require(DocumentRangeV3Limits.Locked(1).Validate().WorkerCount == 1,
            "The isolated single-worker semantic baseline is no longer admitted.");
        return Task.CompletedTask;
    }

    private async Task WorkerMatrixAsync()
    {
        const int documents = 64;
        const int diagnosticsPerDocument = 2;
        var source = CreateScene(
            "worker-matrix.unity",
            BuildScene(documents, paddingCharacters: 1800, diagnosticsPerDocument));
        var sourceBefore = HashFile(source);
        var metaBefore = HashFile(source + ".meta");
        var results = new List<DocumentRangeV3ParseResult>();
        foreach (var workerCount in new[] { 1, 4 })
        {
            results.Add(await RunSessionAsync("worker_matrix", source, workerCount));
        }

        Require(results.All(value => value.Success),
            "At least one isolated worker-matrix attempt failed.");
        Require(results.All(value => value.RangeCount > 4 &&
            value.DocumentCount == documents &&
            value.CommittedFactCount == documents &&
            value.DiagnosticCount == documents * diagnosticsPerDocument),
            "The worker matrix lost generated coverage.");
        var plans = results.Select(value => string.Join(
            ";",
            value.RangeReceipts.Select(range =>
                $"{range.StartByteOffset}-{range.EndByteOffsetExclusive}"))).ToArray();
        Require(plans.Distinct(StringComparer.Ordinal).Count() == 1,
            "Worker count changed the fixed-byte range plan.");
        Require(results.Select(value => value.FactEvidenceSha256).Distinct().Count() == 1 &&
            results.Select(value => value.DiagnosticSha256).Distinct().Count() == 1,
            "One and four workers produced different deterministic evidence.");
        Require(results.All(value => value.Resources.Balanced &&
            value.Resources.Outstanding == 0),
            "A worker-matrix attempt retained a resource lease.");
        Require(string.Equals(sourceBefore, HashFile(source), StringComparison.Ordinal) &&
            string.Equals(metaBefore, HashFile(source + ".meta"), StringComparison.Ordinal),
            "An isolated v3 attempt modified its generated source or meta.");

        var parallel = results.Single(value => value.WorkerCount == 4);
        AssertExactCoverage(parallel);
        AssertContiguousWorklists(parallel);
        Require(parallel.RetainedFacts.Count == documents,
            "The coordinate oracle did not retain every generated Fact.");
        for (var index = 0; index < documents; index++)
        {
            var fact = parallel.RetainedFacts[index];
            Require(fact.Evidence.SourceDocument?.DocumentIndex == index,
                "A worker-local document ordinal was not rebased globally.");
            Require(fact.Evidence.SourceLine ==
                5 + ((4L + diagnosticsPerDocument) * index),
                "A worker-local line coordinate was not rebased globally.");
        }
        AssertNoSpills("worker_matrix", 1);
        AssertNoSpills("worker_matrix", 4);
    }

    private async Task DedicatedWorkerOverlapAsync()
    {
        var source = CreateScene(
            "dedicated-overlap.unity",
            BuildScene(96, paddingCharacters: 1800, diagnosticsPerDocument: 1));
        var delayedRanges = new int[64];
        var hooks = new DocumentRangeV3Hooks(
            OnRangeBytesRead: (range, bytesRead) =>
            {
                if (bytesRead > 0 &&
                    Interlocked.Exchange(ref delayedRanges[range.RangeIndex], 1) == 0)
                {
                    Thread.Sleep(150);
                }
            });
        var result = await RunSessionAsync("dedicated_overlap", source, 4, hooks);

        Require(result.Success, "The dedicated-worker overlap attempt failed.");
        Require(result.WorkerReceipts.Count == 4 &&
            result.WorkerReceipts.All(value => value.AssignedRangeIndices.Count > 0),
            "Four non-empty worklists were not started.");
        Require(result.Timing.MaximumConcurrentWorkers == 4 &&
            result.Timing.MaximumConcurrentParsers == 4 &&
            result.Timing.DedicatedWorkerThreadCount == 4 &&
            result.Timing.FourWorkerOverlapMilliseconds > 0 &&
            result.Timing.FourParserOverlapMilliseconds > 0,
            "Four dedicated workers and Parser instances did not overlap execution.");
        Require(result.Timing.PeerWaitMilliseconds == 0 &&
            result.Timing.SharedQueueWaitMilliseconds == 0 &&
            result.WorkerReceipts.All(value =>
                value.PeerWaitMilliseconds == 0 &&
                value.SharedQueueWaitMilliseconds == 0),
            "An isolated worker reported a peer or shared-queue wait.");
        AssertContiguousWorklists(result);
        AssertNoSharedDataPathResources(result);
        AssertNoSpills("dedicated_overlap", 4);
    }

    private async Task DiagnosticDensityAsync()
    {
        const int documents = 96;
        const int diagnosticsPerDocument = 64;
        var source = CreateScene(
            "diagnostic-density.unity",
            BuildScene(documents, paddingCharacters: 128, diagnosticsPerDocument));
        var result = await RunSessionAsync("diagnostic_density", source, 4);

        Require(result.Success && result.CommittedFactCount == documents &&
            result.DiagnosticCount == documents * diagnosticsPerDocument,
            "The high diagnostic-density source lost Facts or diagnostics.");
        Require(result.RangeReceipts.All(value =>
            value.DiagnosticCount > 0 &&
            value.DiagnosticBatchCount > 0 &&
            value.MaximumDiagnosticBatchBytes <= TestLocalBatchTargetBytes),
            "A range escaped the worker-local byte-targeted diagnostic batch bound.");
        Require(result.RangeReceipts.Sum(value => value.DiagnosticBatchCount) <
            result.DiagnosticCount &&
            result.RangeReceipts.Max(value => value.MaximumDiagnosticBatchBytes) >=
                TestLocalBatchTargetBytes / 2,
            "Diagnostics were not grouped into material local byte batches.");
        Require(result.SpilledBytes ==
            checked((long)(result.ProvisionalFactCount + result.DiagnosticCount) *
                CanonicalItemDigest.ItemDigestBytes),
            "Worker-local digest spill accounting is incomplete.");
        AssertNoSharedDataPathResources(result);
        AssertNoSpills("diagnostic_density", 4);
    }

    private async Task IntegrityIndependenceAsync()
    {
        var source = CreateScene(
            "integrity-independent.unity",
            BuildScene(96, paddingCharacters: 1800, diagnosticsPerDocument: 1));
        var delayed = 0;
        var hooks = new DocumentRangeV3Hooks(
            BeforeRangeParse: (worker, _) =>
            {
                if (worker == 0 && Interlocked.Exchange(ref delayed, 1) == 0)
                {
                    Thread.Sleep(300);
                }
            });
        var result = await RunSessionAsync("integrity_independent", source, 4, hooks);
        var delayedWorker = result.WorkerReceipts.Single(value => value.WorkerIndex == 0);

        Require(result.Success, "The integrity-independence attempt failed.");
        Require(result.Timing.IntegrityBytesRead == new FileInfo(source).Length &&
            result.Timing.IntegrityEofMilliseconds > 0 &&
            result.Timing.IntegrityEofMilliseconds < delayedWorker.CompletedMilliseconds,
            "The integrity lane did not reach EOF independently of a delayed worker.");
        Require(result.Timing.JoinCompletedMilliseconds >=
            delayedWorker.CompletedMilliseconds,
            "The coordinator reduced before the delayed worker joined.");
        AssertNoSpills("integrity_independent", 4);
    }

    private async Task WorkerFailureAsync()
    {
        var source = CreateScene(
            "worker-failure.unity",
            BuildScene(96, paddingCharacters: 1800, diagnosticsPerDocument: 2));
        var injected = 0;
        var hooks = new DocumentRangeV3Hooks(
            CreateRangeFailure: (worker, range) =>
                worker == 2 && Interlocked.Exchange(ref injected, 1) == 0
                    ? new DocumentRangeV3Exception(
                        "injected_v3_worker_failure",
                        "Injected isolated worker failure.",
                        range.RangeIndex)
                    : null);
        var result = await RunSessionAsync("worker_failure", source, 4, hooks);

        Require(!result.Success && string.Equals(
            result.FailureCode,
            "injected_v3_worker_failure",
            StringComparison.Ordinal),
            "Sibling cancellation replaced the injected worker failure.");
        AssertFailedTransaction(result);
        AssertNoSpills("worker_failure", 4);
    }

    private async Task WorkerSpillFailureAsync()
    {
        var source = CreateScene(
            "worker-spill-failure.unity",
            BuildScene(96, paddingCharacters: 128, diagnosticsPerDocument: 64));
        var result = await RunSessionAsync(
            "worker_spill_failure",
            source,
            4,
            maximumSpillBytes:
                CanonicalItemDigest.ItemDigestBytes * DocumentRangeV3Limits.MaximumWorkers);

        Require(!result.Success && string.Equals(
            result.FailureCode,
            "worker_spill_limit",
            StringComparison.Ordinal),
            "Worker-local spill exhaustion lost its terminal identity.");
        AssertFailedTransaction(result);
        AssertNoSpills("worker_spill_failure", 4);
    }

    private async Task CallerCancellationAsync()
    {
        var source = CreateScene(
            "caller-cancelled.unity",
            BuildScene(96, paddingCharacters: 1800, diagnosticsPerDocument: 2));
        using var cancellation = new CancellationTokenSource();
        var cancelled = 0;
        var hooks = new DocumentRangeV3Hooks(
            OnRangeBytesRead: (_, bytesRead) =>
            {
                if (bytesRead > 0 && Interlocked.Exchange(ref cancelled, 1) == 0)
                {
                    cancellation.Cancel();
                }
            });
        var result = await RunSessionAsync(
            "caller_cancellation",
            source,
            4,
            hooks,
            cancellationToken: cancellation.Token);

        Require(!result.Success && result.Status == "cancelled" &&
            string.Equals(result.FailureCode, "cancelled", StringComparison.Ordinal),
            "Caller cancellation lost its terminal identity.");
        AssertFailedTransaction(result);
        AssertNoSpills("caller_cancellation", 4);
    }

    private async Task MetaDriftAsync()
    {
        var source = CreateScene(
            "meta-drift.unity",
            BuildScene(64, paddingCharacters: 1800, diagnosticsPerDocument: 2));
        var metaPath = source + ".meta";
        var originalMeta = File.ReadAllBytes(metaPath);
        var hooks = new DocumentRangeV3Hooks(
            BeforeCommitAsync: (_, _) =>
            {
                var value = File.ReadAllText(metaPath, Encoding.UTF8);
                var replacement = value.Replace(
                    SourceGuid,
                    "baaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                    StringComparison.Ordinal);
                Require(replacement.Length == value.Length && replacement != value,
                    "The meta-drift fixture could not create a same-length mutation.");
                File.WriteAllText(metaPath, replacement, new UTF8Encoding(false, true));
                return Task.CompletedTask;
            });
        DocumentRangeV3ParseResult result;
        try
        {
            result = await RunSessionAsync("meta_drift", source, 4, hooks);
        }
        finally
        {
            File.WriteAllBytes(metaPath, originalMeta);
        }

        Require(!result.Success && result.RangeReceipts.Count == result.RangeCount &&
            result.RangeCount > 4,
            "Meta drift did not fail after complete local range receipts.");
        AssertFailedTransaction(result);
        AssertNoSpills("meta_drift", 4);
    }

    private async Task RepeatedSessionsAsync()
    {
        var source = CreateScene(
            "repeated.unity",
            BuildScene(64, paddingCharacters: 1800, diagnosticsPerDocument: 4));
        for (var iteration = 0; iteration < 3; iteration++)
        {
            var fixture = "repeated_" + iteration;
            var result = await RunSessionAsync(fixture, source, 4);
            Require(result.Success && result.Resources.Balanced &&
                result.Resources.Outstanding == 0,
                "A repeated v3 session retained a resource lease.");
            Require(Resource(result, "coordinator_source_handle") is
                { Acquired: 1, Released: 1 } &&
                Resource(result, "coordinator_meta_handle") is
                { Acquired: 1, Released: 1 },
                "A repeated session did not release its coordinator handles.");
            Require(Resource(result, "worker_source_handle") is var handles &&
                handles.Acquired == 4 && handles.Balanced &&
                Resource(result, "worker_thread") is var threads &&
                threads.Acquired == 4 && threads.Balanced &&
                Resource(result, "worker_task") is var tasks &&
                tasks.Acquired == 4 && tasks.Balanced,
                "A repeated session did not release four independent workers.");
            Require(Resource(result, "range_view") is var views &&
                views.Acquired == result.RangeCount && views.Balanced &&
                Resource(result, "worker_spill_file") is var spills &&
                spills.Acquired > 0 && spills.Balanced,
                "A repeated session did not release its range or spill ownership.");
            AssertNoSharedDataPathResources(result);
            AssertNoSpills(fixture, 4);
        }
    }

    private async Task<DocumentRangeV3ParseResult> RunSessionAsync(
        string fixture,
        string source,
        int workerCount,
        DocumentRangeV3Hooks? hooks = null,
        long? maximumSpillBytes = null,
        CancellationToken cancellationToken = default)
    {
        var sourceInfo = new FileInfo(source);
        var metaPath = source + ".meta";
        var metaInfo = new FileInfo(metaPath);
        var limits = TestLimits(workerCount) with
        {
            MaximumSpillBytes = maximumSpillBytes ?? 64L * 1024 * 1024
        };
        var request = new DocumentRangeV3ParseRequest(
            source,
            metaPath,
            "Assets/GeneratedFixture.unity",
            outputProjectRoot,
            Path.Combine(corpusRoot, "staging", fixture + "-" + workerCount),
            SourceGuid,
            sourceInfo.Length,
            HashFile(source),
            sourceInfo.LastWriteTimeUtc.ToFileTimeUtc(),
            metaInfo.Length,
            HashFile(metaPath),
            metaInfo.LastWriteTimeUtc.ToFileTimeUtc(),
            limits,
            hooks);
        var result = await new ParallelParseSessionV3().ExecuteAsync(request, cancellationToken);
        attempts.Add(new DocumentRangeV3AttemptObservation(
            fixture,
            workerCount,
            result.Status,
            result.FailureCode,
            result.FailureMessage,
            result.DocumentCount,
            result.RangeCount,
            result.ProvisionalFactCount,
            result.CommittedFactCount,
            result.DiagnosticCount,
            result.SpilledBytes,
            result.FactEvidenceSha256,
            result.DiagnosticSha256,
            result.ElapsedMilliseconds,
            result.PeakWorkingSetBytes,
            result.Resources.Balanced,
            result.Resources.Outstanding,
            result.StateHistory,
            result.WorkerReceipts,
            result.RangeReceipts,
            result.Timing,
            result.Resources));
        return result;
    }

    private static DocumentRangeV3Limits TestLimits(int workerCount)
    {
        return new DocumentRangeV3Limits(
            workerCount,
            TimeSpan.FromSeconds(30),
            TestActivationBytes,
            TestTargetBytes,
            TestSearchRadiusBytes,
            TestSmallTailBytes,
            TestMaximumMergedBytes,
            MaximumLogicalRanges: 64,
            MaximumSourceBytes: 8L * 1024 * 1024,
            MaximumDocumentCount: 100_000,
            MaximumSpillBytes: 64L * 1024 * 1024,
            ReadBufferBytes: 4096,
            MaximumRetainedFactsPerRange: 4096,
            MaximumRetainedDiagnosticsPerRange: 4096,
            MaximumWorkingSetBytes,
            TestLocalBatchTargetBytes,
            TestMaximumLocalBatchItems,
            new FactBatchLimits(16, 256 * 1024));
    }

    private string CreateScene(string name, string content)
    {
        var path = Path.Combine(corpusRoot, name);
        File.WriteAllText(path, content, new UTF8Encoding(false, true));
        File.WriteAllText(
            path + ".meta",
            "fileFormatVersion: 2\nguid: " + SourceGuid + "\n",
            new UTF8Encoding(false, true));
        return path;
    }

    private static string BuildScene(
        int documentCount,
        int paddingCharacters,
        int diagnosticsPerDocument)
    {
        var builder = new StringBuilder(Preamble);
        for (var document = 0; document < documentCount; document++)
        {
            builder.Append("--- !u!114 &").Append(1000 + document).Append('\n');
            builder.Append("MonoBehaviour:\n");
            builder.Append("  m_Target: {fileID: ").Append(2000 + document)
                .Append(", guid: ").Append((document + 1).ToString("x32"))
                .Append(", type: 3}\n");
            for (var diagnostic = 0; diagnostic < diagnosticsPerDocument; diagnostic++)
            {
                builder.Append("  m_Local").Append(diagnostic).Append(": {fileID: ")
                    .Append(3000 + diagnostic).Append("}\n");
            }
            builder.Append("  m_Padding: ").Append('x', paddingCharacters).Append('\n');
        }
        return builder.ToString();
    }

    private static void AssertExactCoverage(DocumentRangeV3ParseResult result)
    {
        var nextByte = 0L;
        var nextDocument = 0;
        foreach (var range in result.RangeReceipts.OrderBy(value => value.RangeIndex))
        {
            Require(range.StartByteOffset == nextByte &&
                range.GlobalDocumentStartOrdinal == nextDocument,
                "Reduced range receipts contain a byte or document gap.");
            Require(range.BytesConsumed ==
                range.EndByteOffsetExclusive - range.StartByteOffset &&
                range.GlobalDocumentEndOrdinalExclusive ==
                    range.GlobalDocumentStartOrdinal + range.LocalDocumentCount,
                "A reduced range receipt does not cover its exact local interval.");
            nextByte = range.EndByteOffsetExclusive;
            nextDocument = range.GlobalDocumentEndOrdinalExclusive;
        }
        Require(nextByte == result.SourceLength && nextDocument == result.DocumentCount,
            "Reduced receipts do not cover the complete source exactly once.");
    }

    private static void AssertContiguousWorklists(DocumentRangeV3ParseResult result)
    {
        var workers = result.WorkerReceipts.OrderBy(value => value.WorkerIndex).ToArray();
        Require(workers.Length == result.WorkerCount,
            "The worker receipt count differs from the locked worker count.");
        var assigned = workers.SelectMany(value => value.AssignedRangeIndices).ToArray();
        Require(assigned.SequenceEqual(Enumerable.Range(0, result.RangeCount)),
            "Preassigned worklists do not cover canonical ranges exactly once.");
        Require(workers.All(value => value.AssignedRangeIndices
            .Zip(value.AssignedRangeIndices.Skip(1), (left, right) => right == left + 1)
            .All(item => item)),
            "A worker worklist is not contiguous.");
        Require(workers.Sum(value => value.AssignedBytes) == result.SourceLength,
            "Preassigned worklists do not cover the complete byte length.");
    }

    private static void AssertFailedTransaction(DocumentRangeV3ParseResult result)
    {
        Require(result.CommittedFactCount == 0 &&
            result.RetainedFacts.Count == 0 &&
            result.RetainedDiagnostics.Count == 0 &&
            result.FactEvidenceSha256 == null &&
            result.DiagnosticSha256 == null,
            "A failed v3 session exposed provisional evidence.");
        Require(result.Resources.Balanced && result.Resources.Outstanding == 0 &&
            result.StateHistory[^1] == DocumentRangeV3SessionState.Disposed,
            "A failed v3 session retained work or did not reach its terminal drain.");
    }

    private static void AssertNoSharedDataPathResources(DocumentRangeV3ParseResult result)
    {
        var forbidden = new HashSet<string>(StringComparer.Ordinal)
        {
            "aggregate_queue",
            "aggregator_task",
            "range_queue",
            "shared_queue",
            "shared_parser",
            "shared_source_handle"
        };
        Require(result.Resources.Resources.All(value => !forbidden.Contains(value.Name)),
            "The v3 data path acquired a shared queue, Parser, or source lease.");
    }

    private void AssertNoSpills(string fixture, int workerCount)
    {
        var root = Path.Combine(corpusRoot, "staging", fixture + "-" + workerCount);
        Require(!Directory.EnumerateFiles(root, "*.bin", SearchOption.AllDirectories).Any(),
            "A v3 attempt left a worker-local spill file behind.");
    }

    private static SessionResourceCount Resource(
        DocumentRangeV3ParseResult result,
        string name)
    {
        return result.Resources.Resources.Single(value => value.Name == name);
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

    private static long ToMicroseconds(long elapsedTicks)
    {
        return checked(elapsedTicks * 1_000_000L / Stopwatch.Frequency);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private const string Preamble = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n";
}
