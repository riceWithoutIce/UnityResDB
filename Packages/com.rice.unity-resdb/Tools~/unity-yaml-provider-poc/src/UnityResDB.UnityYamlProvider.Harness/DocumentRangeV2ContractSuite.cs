using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV2ContractRunner
{
    private const string SuiteRevision =
        "unity-yaml-size-targeted-document-range-parallelism-v2-slice-1";
    private const string ContractIdentity = "unity-yaml-document-range-parallelism/v2";
    private const string ConfigurationIdentity =
        "unity-yaml-document-range-parallelism-v2-size128m-window16m-workers4-deadline120s";
    private const string SourceGuid = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const long TestActivationBytes = 8L * 1024;
    private const long TestTargetBytes = 4L * 1024;
    private const long TestSearchRadiusBytes = 1024;
    private const long TestSmallTailBytes = 2L * 1024;
    private const long TestMaximumMergedBytes = 6L * 1024;
    private const long MaximumWorkingSetBytes = 1024L * 1024 * 1024;

    private readonly List<DocumentRangeV2AttemptObservation> attempts = new();
    private string corpusRoot = string.Empty;
    private string outputProjectRoot = string.Empty;

    public int Run(PocOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var started = DateTimeOffset.UtcNow;
        outputProjectRoot = options.ProjectRoot;
        corpusRoot = options.CreateDocumentRangeV2CorpusRunRoot();
        var fixtures = RunFixtures();
        var decision = fixtures.All(value => value.Passed)
            ? "ready_for_v2_real_sample_entry"
            : "stop_document_range_v2_contract_failure";
        var report = new DocumentRangeV2ContractReport(
            "unity-yaml-size-targeted-document-range-contract-report-v2",
            SuiteRevision,
            ContractIdentity,
            ConfigurationIdentity,
            options.RunId,
            started,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ?? "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ?? "unknown",
            DocumentRangeV2Limits.Locked(),
            new[] { 1, 2, 4 },
            decision,
            fixtures,
            attempts.ToArray(),
            "This explicit, disabled-by-default suite validates the v2 algorithm with scaled synthetic byte profiles while separately asserting every locked maximum-Scene value. Generated Scene and meta fixtures, spills, logs, and reports remain below the selected project's Library/ResDB. The suite uses one source handle, bounded local probes, a concurrent complete integrity scan, a fixed worker pool, complete-document range views, one Aggregator, all-or-zero commitment, and balanced resource receipts. It does not run Unity or AssetDatabase, read project Assets or Packages, modify source assets, publish a generation, approve production integration, or execute the locked maximum-Scene adjudication.");
        var reportRoot = options.CreateDocumentRangeV2ReportRunRoot();
        DocumentRangeV2ContractReportWriter.Write(reportRoot, report);

        Console.WriteLine(
            $"Document-range v2 contract fixtures: " +
            $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine(
            $"Report JSON: {Path.Combine(reportRoot, "document-range-v2-report.json")}");
        Console.WriteLine(
            $"Report Markdown: {Path.Combine(reportRoot, "document-range-v2-report.md")}");
        return fixtures.All(value => value.Passed) ? 0 : 1;
    }

    private IReadOnlyList<ContractFixtureResult> RunFixtures()
    {
        return new (string Name, Func<Task> Test)[]
        {
            ("locked_configuration_matches_contract", LockedConfigurationMatchesContractAsync),
            ("header_grammar_is_exact_and_nonallocating", HeaderGrammarIsExactAsync),
            ("size_targeted_tie_and_small_tail_are_deterministic", SizeTargetedPlanAsync),
            ("worker_matrix_preserves_plan_facts_and_coordinates", WorkerMatrixParityAsync),
            ("missing_local_boundary_is_ineligible", MissingBoundaryIsIneligibleAsync),
            ("spill_failure_cancels_and_cleans", SpillFailureCancelsAndCleansAsync),
            ("range_failure_cancels_complete_source", RangeFailureCancelsSourceAsync),
            ("caller_cancellation_joins_every_task", CallerCancellationJoinsAsync),
            ("invalid_utf8_fails_complete_source", InvalidUtf8FailsAsync),
            ("meta_drift_preserves_receipts_and_commits_zero", MetaDriftFailsCommitAsync),
            ("repeated_sessions_balance_every_resource", RepeatedSessionsBalanceAsync)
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

    private static Task LockedConfigurationMatchesContractAsync()
    {
        var limits = DocumentRangeV2Limits.Locked().Validate();
        Require(limits.WorkerCount == 4, "The locked worker count changed.");
        Require(limits.FileDeadline == TimeSpan.FromSeconds(120),
            "The locked deadline changed.");
        Require(limits.ActivationThresholdBytes == 256L * 1024 * 1024,
            "The locked activation threshold changed.");
        Require(limits.TargetRangeBytes == 128L * 1024 * 1024,
            "The locked target range changed.");
        Require(limits.BoundarySearchRadiusBytes == 16L * 1024 * 1024,
            "The locked search radius changed.");
        Require(limits.SmallTailBytes == 64L * 1024 * 1024,
            "The locked small-tail threshold changed.");
        Require(limits.MaximumMergedRangeBytes == 192L * 1024 * 1024,
            "The locked merged-range limit changed.");
        Require(limits.MaximumLogicalRanges == 32 && limits.MaximumDocumentCount == 4_000_000,
            "The locked range or document count changed.");
        Require(limits.MaximumSourceBytes == 2047L * 1024 * 1024,
            "The locked source limit changed.");
        Require(limits.MaximumWorkingSetBytes == 1024L * 1024 * 1024 &&
            limits.MaximumSpillBytes == 1024L * 1024 * 1024,
            "The locked memory or spill limit changed.");
        return Task.CompletedTask;
    }

    private static Task HeaderGrammarIsExactAsync()
    {
        Require(UnityYamlV2HeaderGrammar.TryParse(
            "--- !u!114 &-42 stripped"u8,
            out var classId,
            out var anchor,
            out var stripped) && classId == 114 && anchor == -42 && stripped,
            "A valid stripped Unity header was rejected.");
        Require(UnityYamlV2HeaderGrammar.TryParse(
            "--- !u!1 &-9223372036854775808"u8,
            out _,
            out anchor,
            out _) && anchor == long.MinValue,
            "The signed long anchor boundary changed.");
        foreach (var invalid in new[]
        {
            " --- !u!114 &1",
            "--- !u!114 &1 extra",
            "--- !u!x &1",
            "--- !u!114 &+1",
            "---!u!114 &1",
            "--- !u!114 missing"
        })
        {
            Require(!UnityYamlV2HeaderGrammar.TryParse(
                Encoding.ASCII.GetBytes(invalid),
                out _,
                out _,
                out _),
                $"Invalid header was accepted: {invalid}");
        }
        return Task.CompletedTask;
    }

    private async Task SizeTargetedPlanAsync()
    {
        var preambleLength = Encoding.UTF8.GetByteCount(Preamble);
        var source = CreateScene(
            "size-targeted-tail.unity",
            BuildSceneAtOffsets(
                new[] { preambleLength, 3584, 4608, 7680, 11264 },
                totalLength: 13000));
        DocumentRangeV2Plan? captured = null;
        var hooks = ProgressiveHooks(afterPlanned: value => captured = value);
        var result = await RunSessionAsync("size_targeted_tail", source, 4, hooks);
        Require(result.Success,
            "The deterministic size-targeted plan did not complete.");
        var plan = captured ?? throw new InvalidOperationException(
            "The deterministic size-targeted plan was not captured.");
        Require(plan.Cuts[0].SelectedByteOffset == 3584,
            "An equal-distance boundary tie did not select the lower offset.");
        Require(plan.Cuts[^1].SelectedByteOffset == 11264 && !plan.Cuts[^1].Applied,
            "The small final tail was not merged deterministically.");
        Require(plan.Ranges.Select(value => value.Length)
            .SequenceEqual(new long[] { 3584, 4096, 5320 }),
            "The size-targeted plan differs from the locked scaled oracle.");
        Require(result.RangeReceipts.Count == 3 && result.DocumentCount == 5,
            "The merged-tail receipt lost source or document coverage.");
    }

    private async Task WorkerMatrixParityAsync()
    {
        var source = CreateScene(
            "worker-matrix.unity",
            BuildReferenceScene(20, paddingCharacters: 900));
        var beforeSource = HashFile(source);
        var beforeMeta = HashFile(source + ".meta");
        var results = new List<DocumentRangeV2ParseResult>();
        foreach (var workerCount in new[] { 1, 2, 4 })
        {
            results.Add(await RunSessionAsync(
                "worker_matrix",
                source,
                workerCount,
                ProgressiveHooks()));
        }

        Require(results.All(value => value.Success),
            "At least one v2 worker-matrix attempt failed.");
        Require(results.All(value => value.RangeCount > 4),
            "The worker matrix did not separate logical range count from worker count.");
        Require(results.Select(value => value.FactEvidenceSha256).Distinct().Count() == 1 &&
            results.Select(value => value.DiagnosticSha256).Distinct().Count() == 1,
            "The worker matrix changed canonical Facts or diagnostics.");
        var plans = results.Select(value => string.Join(
            ";",
            value.RangeReceipts.Select(receipt =>
                $"{receipt.StartByteOffset}-{receipt.EndByteOffsetExclusive}"))).ToArray();
        Require(plans.Distinct(StringComparer.Ordinal).Count() == 1,
            "Worker count changed the byte-size range plan.");
        Require(results.All(value =>
            value.Timing.FirstParserStartMilliseconds < value.Timing.IntegrityEofMilliseconds),
            "Parser work did not overlap the complete integrity scan.");
        Require(results.All(value => value.Timing.CoordinateBases.Count == value.RangeCount),
            "A range started without one published coordinate base.");
        Require(results.All(value => value.Resources.Balanced &&
            value.Resources.Outstanding == 0),
            "A worker-matrix attempt retained a resource lease.");
        Require(string.Equals(beforeSource, HashFile(source), StringComparison.Ordinal) &&
            string.Equals(beforeMeta, HashFile(source + ".meta"), StringComparison.Ordinal),
            "A successful v2 attempt modified its generated source or meta.");

        var fourWorkers = results.Single(value => value.WorkerCount == 4);
        Require(fourWorkers.RetainedFacts.Count == 20,
            "The coordinate oracle did not retain every generated reference.");
        for (var index = 0; index < fourWorkers.RetainedFacts.Count; index++)
        {
            var fact = fourWorkers.RetainedFacts[index];
            Require(fact.Evidence.SourceDocument?.DocumentIndex == index,
                "Global document ordinal remapping changed.");
            Require(fact.Evidence.SourceLine == 5 + (4L * index),
                "Global physical-line remapping changed.");
        }
    }

    private async Task MissingBoundaryIsIneligibleAsync()
    {
        var source = CreateScene(
            "missing-boundary.unity",
            BuildReferenceScene(1, paddingCharacters: 12 * 1024));
        var result = await RunSessionAsync("missing_boundary", source, 4);
        Require(!result.Success && string.Equals(
            result.FailureCode,
            "range_parallelism_ineligible",
            StringComparison.Ordinal),
            "A source without a local complete-document cut was not rejected.");
        Require(result.CommittedFactCount == 0 && result.RangeCount == 0 &&
            result.Resources.Balanced,
            "Planning ineligibility created range work or retained resources.");
    }

    private async Task SpillFailureCancelsAndCleansAsync()
    {
        const string fixture = "spill_failure";
        var source = CreateScene(
            "spill-failure.unity",
            BuildReferenceScene(20, paddingCharacters: 900));
        var result = await RunSessionAsync(
            fixture,
            source,
            4,
            ProgressiveHooks(),
            maximumSpillBytes: CanonicalItemDigest.ItemDigestBytes);
        Require(!result.Success && string.Equals(
            result.FailureCode,
            "spill_limit",
            StringComparison.Ordinal),
            "Shared spill exhaustion was not selected deterministically.");
        Require(result.CommittedFactCount == 0 && result.RetainedFacts.Count == 0 &&
            result.Resources.Balanced,
            "Spill failure committed Facts or retained resources.");
        var spillRoot = Path.Combine(corpusRoot, "staging", fixture + "-4");
        Require(!Directory.EnumerateFiles(spillRoot, "*.bin", SearchOption.AllDirectories).Any(),
            "Spill failure left an owned digest file behind.");
    }

    private async Task RangeFailureCancelsSourceAsync()
    {
        var source = CreateScene(
            "range-failure.unity",
            BuildReferenceScene(20, paddingCharacters: 900));
        var hooks = ProgressiveHooks(createRangeFailure: range => range.RangeIndex == 1
            ? new DocumentRangeV2Exception(
                "injected_v2_range_failure",
                "Injected deterministic v2 range failure.",
                byteOffset: range.StartByteOffset)
            : null);
        var result = await RunSessionAsync("range_failure", source, 4, hooks);
        Require(!result.Success && string.Equals(
            result.FailureCode,
            "injected_v2_range_failure",
            StringComparison.Ordinal),
            "The injected v2 range failure was not preserved.");
        Require(result.CommittedFactCount == 0 && result.Resources.Balanced &&
            result.StateHistory[^1] == DocumentRangeV2SessionState.Disposed,
            "Range failure exposed Facts or retained session work.");
    }

    private async Task CallerCancellationJoinsAsync()
    {
        var source = CreateScene(
            "caller-cancelled.unity",
            BuildReferenceScene(20, paddingCharacters: 900));
        using var cancellation = new CancellationTokenSource();
        var cancelled = 0;
        var hooks = ProgressiveHooks(onRangeBytesRead: (range, bytesRead) =>
        {
            if (range.RangeIndex == 0 && bytesRead > 0 &&
                Interlocked.Exchange(ref cancelled, 1) == 0)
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
        Require(result.CommittedFactCount == 0 && result.Resources.Balanced,
            "Caller cancellation committed Facts or retained a resource.");
    }

    private async Task InvalidUtf8FailsAsync()
    {
        var source = CreateScene(
            "invalid-utf8.unity",
            BuildReferenceScene(20, paddingCharacters: 900));
        var bytes = File.ReadAllBytes(source);
        var marker = Array.IndexOf(bytes, (byte)'x');
        Require(marker > 0, "The invalid UTF-8 fixture has no replaceable payload byte.");
        bytes[marker] = 0xff;
        File.WriteAllBytes(source, bytes);
        var result = await RunSessionAsync(
            "invalid_utf8",
            source,
            4,
            ProgressiveHooks());
        Require(!result.Success && string.Equals(
            result.FailureCode,
            "invalid_utf8",
            StringComparison.Ordinal),
            "Strict UTF-8 failure was not owned by the integrity phase.");
        Require(result.CommittedFactCount == 0 && result.Resources.Balanced,
            "Invalid UTF-8 committed Facts or retained resources.");
    }

    private async Task MetaDriftFailsCommitAsync()
    {
        var source = CreateScene(
            "meta-drift.unity",
            BuildReferenceScene(20, paddingCharacters: 900));
        var hooks = ProgressiveHooks(beforeCommitAsync: (_, _) =>
        {
            var path = source + ".meta";
            var value = File.ReadAllText(path, Encoding.UTF8);
            var replacement = value.Replace(
                SourceGuid,
                "baaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                StringComparison.Ordinal);
            Require(replacement.Length == value.Length && replacement != value,
                "The meta drift fixture could not create a same-length mutation.");
            File.WriteAllText(path, replacement, new UTF8Encoding(false, true));
            return Task.CompletedTask;
        });
        var result = await RunSessionAsync("meta_drift", source, 4, hooks);
        Require(!result.Success && result.CommittedFactCount == 0,
            "Meta drift did not fail the complete source before commit.");
        Require(result.RangeReceipts.Count == result.RangeCount && result.RangeCount > 1,
            "Meta drift discarded completed range receipts.");
        Require(result.Resources.Balanced,
            "Meta drift retained a handle, view, task, or spill resource.");
    }

    private async Task RepeatedSessionsBalanceAsync()
    {
        var source = CreateScene(
            "repeated.unity",
            BuildReferenceScene(20, paddingCharacters: 900));
        for (var iteration = 0; iteration < 3; iteration++)
        {
            var result = await RunSessionAsync(
                "repeated_" + iteration,
                source,
                4,
                ProgressiveHooks());
            Require(result.Success && result.Resources.Balanced &&
                result.Resources.Outstanding == 0,
                "A repeated v2 session retained a resource lease.");
            Require(result.Resources.Resources.Single(value => value.Name == "source_handle") is
                { Acquired: 1, Released: 1 },
                "A repeated v2 session did not own exactly one source handle.");
            Require(result.Resources.Resources.Single(value => value.Name == "worker_task") is
                { Acquired: 4, Released: 4 },
                "A repeated v2 session did not join exactly four fixed workers.");
            Require(result.Resources.Resources.Single(value => value.Name == "view") is var views &&
                views.Acquired == result.RangeCount && views.Balanced,
                "A repeated v2 session did not release one view per consumed range.");
            var required = new[]
            {
                "aggregate_queue",
                "aggregator_task",
                "cancellation_registration",
                "cancellation_source",
                "coordinator",
                "fact_batch",
                "integrity_buffer",
                "integrity_cursor",
                "integrity_task",
                "meta_handle",
                "meta_hash_buffer",
                "meta_hash_cursor",
                "meta_identity_lease",
                "parser_provider",
                "planner_probe_buffer",
                "range_buffer",
                "range_queue",
                "session_lease",
                "source_handle",
                "source_identity_lease",
                "spill_file",
                "spill_handle",
                "staging_lease",
                "view",
                "worker_task"
            };
            Require(required.All(name => result.Resources.Resources.Any(value =>
                value.Name == name && value.Acquired > 0 && value.Balanced)),
                "A repeated v2 session omitted a required balanced resource receipt.");
        }
    }

    private async Task<DocumentRangeV2ParseResult> RunSessionAsync(
        string fixture,
        string source,
        int workerCount,
        DocumentRangeV2Hooks? hooks = null,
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
        var request = new DocumentRangeV2ParseRequest(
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
        var result = await new ParallelParseSessionV2().ExecuteAsync(request, cancellationToken);
        attempts.Add(new DocumentRangeV2AttemptObservation(
            fixture,
            workerCount,
            result.Status,
            result.FailureCode,
            result.FailureMessage,
            result.FailureDocumentOrdinal,
            result.FailureByteOffset,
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
            result.Timing,
            result.Resources));
        return result;
    }

    private static DocumentRangeV2Limits TestLimits(int workerCount)
    {
        return new DocumentRangeV2Limits(
            workerCount,
            TimeSpan.FromSeconds(30),
            TestActivationBytes,
            TestTargetBytes,
            TestSearchRadiusBytes,
            TestSmallTailBytes,
            TestMaximumMergedBytes,
            MaximumLogicalRanges: 32,
            MaximumSourceBytes: 4L * 1024 * 1024,
            MaximumDocumentCount: 10_000,
            MaximumSpillBytes: 64L * 1024 * 1024,
            ReadBufferBytes: 4096,
            MaximumRetainedFactsPerRange: 64,
            MaximumWorkingSetBytes,
            new FactBatchLimits(8, 256 * 1024));
    }

    private static DocumentRangeV2Hooks ProgressiveHooks(
        Action<DocumentRangeV2Plan>? afterPlanned = null,
        Func<DocumentRangeV2PlannedRange, Exception?>? createRangeFailure = null,
        Action<DocumentRangeV2PlannedRange, long>? onRangeBytesRead = null,
        Func<SessionResourceLedger, CancellationToken, Task>? beforeCommitAsync = null)
    {
        var firstRangeStarted = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var integrityPaused = 0;
        return new DocumentRangeV2Hooks(
            AfterPlanned: afterPlanned,
            OnRangeStarted: range =>
            {
                if (range.RangeIndex == 0)
                {
                    firstRangeStarted.TrySetResult();
                }
            },
            OnRangeBytesRead: onRangeBytesRead,
            OnIntegrityBytesRead: _ =>
            {
                if (Interlocked.Exchange(ref integrityPaused, 1) == 0)
                {
                    Require(firstRangeStarted.Task.Wait(TimeSpan.FromSeconds(10)),
                        "Range zero did not start while the integrity scanner was active.");
                    Thread.Sleep(20);
                }
            },
            CreateRangeFailure: createRangeFailure,
            BeforeCommitAsync: beforeCommitAsync);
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

    private static string BuildReferenceScene(int documentCount, int paddingCharacters)
    {
        var builder = new StringBuilder(Preamble);
        for (var index = 0; index < documentCount; index++)
        {
            builder.Append("--- !u!114 &").Append(1000 + index).Append('\n');
            builder.Append("MonoBehaviour:\n");
            builder.Append("  m_Target: {fileID: ").Append(2000 + index)
                .Append(", guid: ").Append((index + 1).ToString("x32"))
                .Append(", type: 3}\n");
            builder.Append("  m_Padding: ").Append(new string('x', paddingCharacters)).Append('\n');
        }
        return builder.ToString();
    }

    private static string BuildSceneAtOffsets(IReadOnlyList<int> headerOffsets, int totalLength)
    {
        if (headerOffsets.Count == 0 || headerOffsets[0] != Preamble.Length)
        {
            throw new ArgumentException("The first header must follow the directive preamble.");
        }
        var builder = new StringBuilder(totalLength).Append(Preamble);
        for (var index = 0; index < headerOffsets.Count; index++)
        {
            Require(builder.Length == headerOffsets[index],
                "A sized fixture header did not start at its locked byte offset.");
            var end = index + 1 < headerOffsets.Count ? headerOffsets[index + 1] : totalLength;
            builder.Append("--- !u!114 &").Append(5000 + index).Append('\n');
            builder.Append("MonoBehaviour:\n");
            builder.Append("  m_Target: {fileID: ").Append(6000 + index)
                .Append(", guid: ").Append((index + 100).ToString("x32"))
                .Append(", type: 3}\n");
            builder.Append("  m_Text: |\n    ");
            var padding = end - builder.Length - 1;
            Require(padding >= 0, "A sized fixture document is smaller than its YAML envelope.");
            builder.Append('x', padding).Append('\n');
        }
        Require(builder.Length == totalLength,
            "The sized fixture does not match its locked total length.");
        return builder.ToString();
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
