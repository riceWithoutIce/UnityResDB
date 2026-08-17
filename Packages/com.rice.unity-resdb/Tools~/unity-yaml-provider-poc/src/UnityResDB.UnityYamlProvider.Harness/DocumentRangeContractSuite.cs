using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeContractRunner
{
    private const string SuiteRevision = "unity-yaml-document-range-parallelism-v1-slice-2";
    private const string SourceGuid = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const int SharedDeadlineSeconds = 120;
    private const int MaximumDominantDocumentPercent = 50;
    private const long MaximumWorkingSetBytes = 1024L * 1024 * 1024;

    private readonly List<DocumentRangeAttemptObservation> attempts = new();
    private string corpusRoot = string.Empty;
    private string outputProjectRoot = string.Empty;

    public int Run(PocOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var started = DateTimeOffset.UtcNow;
        outputProjectRoot = options.ProjectRoot;
        corpusRoot = options.CreateDocumentRangeCorpusRunRoot();
        var fixtures = RunFixtures();
        var decision = fixtures.All(value => value.Passed)
            ? "ready_for_locked_scene_poc"
            : "stop_document_range_contract_failure";
        var report = new DocumentRangeContractReport(
            "unity-yaml-document-range-parallelism-contract-report-v1",
            SuiteRevision,
            options.RunId,
            started,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ?? "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ?? "unknown",
            SharedDeadlineSeconds,
            new[] { 1, 2, 4 },
            MaximumDominantDocumentPercent,
            MaximumWorkingSetBytes,
            decision,
            fixtures,
            attempts.ToArray(),
            "This explicit, disabled-by-default POC uses generated Unity Scene fixtures below the selected project's Library/ResDB. It validates one locked read handle, one sequential hash and boundary-index pass, complete-document virtual ranges, independent instances of the same YamlDotNet Provider, bounded channels, bounded canonical-digest spills, global coordinate remapping, exact range receipts, all-or-zero Fact commitment, deterministic failure, cancellation, source-change rejection, and balanced session leases. It does not run Unity, read Assets or Packages, modify a source project, activate production parallelism, or approve integration.");
        var reportRoot = options.CreateDocumentRangeReportRunRoot();
        DocumentRangeContractReportWriter.Write(reportRoot, report);

        Console.WriteLine(
            $"Document-range contract fixtures: " +
            $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine($"Report JSON: {Path.Combine(reportRoot, "document-range-report.json")}");
        Console.WriteLine($"Report Markdown: {Path.Combine(reportRoot, "document-range-report.md")}");
        return fixtures.All(value => value.Passed) ? 0 : 1;
    }

    private IReadOnlyList<ContractFixtureResult> RunFixtures()
    {
        return new (string Name, Func<Task> Test)[]
        {
            ("lane_matrix_fact_evidence_equivalence", LaneMatrixFactEvidenceEquivalenceAsync),
            ("lf_without_bom_boundary_mapping", LfWithoutBomBoundaryMappingAsync),
            ("range_receipts_cover_source_exactly_once", RangeReceiptsCoverSourceExactlyOnceAsync),
            ("lanes_drain_concurrently_under_backpressure", LanesDrainConcurrentlyAsync),
            ("spill_limit_cancels_and_cleans", SpillLimitCancelsAndCleansAsync),
            ("dominant_document_is_rejected", DominantDocumentIsRejectedAsync),
            ("invalid_document_header_fails_before_lanes", InvalidDocumentHeaderFailsBeforeLanesAsync),
            ("range_failure_cancels_siblings_and_commits_zero", RangeFailureCancelsSiblingsAsync),
            ("caller_cancellation_drains_and_commits_zero", CallerCancellationDrainsAsync),
            ("source_change_after_index_commits_zero", SourceChangeAfterIndexAsync),
            ("repeated_sessions_balance_every_lease", RepeatedSessionsBalanceEveryLeaseAsync)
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

    private async Task LaneMatrixFactEvidenceEquivalenceAsync()
    {
        var source = CreateScene(
            "lane-matrix-bom-crlf.unity",
            BuildReferenceScene(8, "\r\n"),
            emitBom: true);
        var before = HashFile(source);
        var results = new List<DocumentRangeParseResult>();
        foreach (var laneCount in new[] { 1, 2, 4 })
        {
            results.Add(await RunSessionAsync("lane_matrix", source, laneCount));
        }

        Require(results.All(value => value.Success), "At least one lane-matrix attempt failed.");
        Require(results.All(value => value.CommittedFactCount == 8),
            "Lane matrix did not commit all eight generated references.");
        Require(results.Select(value => value.FactEvidenceSha256).Distinct().Count() == 1,
            "1/2/4 lanes produced different canonical Fact/Evidence digests.");
        Require(results.Select(value => value.DiagnosticSha256).Distinct().Count() == 1,
            "1/2/4 lanes produced different diagnostic digests.");
        Require(results.All(value => value.Resources.Balanced),
            "A successful lane-matrix attempt retained a resource lease.");
        Require(string.Equals(before, HashFile(source), StringComparison.Ordinal),
            "A successful lane-matrix attempt modified its generated source.");

        var fourLane = results.Single(value => value.LaneCount == 4);
        Require(fourLane.RangeCount == 4 && fourLane.DocumentCount == 8,
            "The four-lane attempt did not form four complete-document ranges.");
        Require(fourLane.RetainedFacts.Count == 8,
            "The coordinate fixture did not retain all bounded facts.");
        for (var index = 0; index < fourLane.RetainedFacts.Count; index++)
        {
            var document = fourLane.RetainedFacts[index].Evidence.SourceDocument ??
                throw new InvalidOperationException("A retained fact has no document identity.");
            Require(document.DocumentIndex == index,
                "Global document ordinal remapping is incorrect.");
            Require(document.ClassId == 114 && document.Anchor == 1000 + index,
                "Class ID or anchor remapping is incorrect.");
            Require(document.Stripped == (index == 3),
                "The stripped document marker was not retained exactly.");
            Require(fourLane.RetainedFacts[index].Evidence.SourceLine == 5 + (3 * index),
                "CRLF/BOM source-line remapping is incorrect.");
        }
    }

    private async Task LfWithoutBomBoundaryMappingAsync()
    {
        var source = CreateScene(
            "lf-no-bom.unity",
            BuildReferenceScene(4, "\n"),
            emitBom: false);
        var result = await RunSessionAsync("lf_no_bom", source, 2);
        Require(result.Success && result.DocumentCount == 4 && result.RangeCount == 2,
            "LF/no-BOM fixture did not complete through two ranges.");
        Require(result.RetainedFacts.Select(value => value.Evidence.SourceLine)
            .SequenceEqual(new long[] { 5, 8, 11, 14 }),
            "LF source-line coordinates differ from the complete source.");
    }

    private async Task RangeReceiptsCoverSourceExactlyOnceAsync()
    {
        var source = CreateScene(
            "uneven-ranges.unity",
            BuildUnevenScene(),
            emitBom: false);
        var result = await RunSessionAsync("range_receipts", source, 4);
        Require(result.Success && result.RangeReceipts.Count == 4,
            "Uneven range fixture did not produce four successful receipts.");
        var nextByte = 0L;
        var nextDocument = 0;
        foreach (var receipt in result.RangeReceipts)
        {
            Require(receipt.StartByteOffset == nextByte,
                "Range receipts contain a byte gap or overlap.");
            Require(receipt.FirstDocumentOrdinal == nextDocument,
                "Range receipts contain a document gap or overlap.");
            Require(receipt.BytesConsumed ==
                receipt.EndByteOffsetExclusive - receipt.StartByteOffset,
                "A successful range did not consume its exact byte interval.");
            nextByte = receipt.EndByteOffsetExclusive;
            nextDocument = receipt.LastDocumentOrdinal + 1;
        }
        Require(nextByte == new FileInfo(source).Length && nextDocument == result.DocumentCount,
            "Range receipts do not cover the complete locked source.");
    }

    private async Task DominantDocumentIsRejectedAsync()
    {
        var source = CreateScene("dominant.unity", BuildDominantScene(), emitBom: false);
        var result = await RunSessionAsync("dominant_document", source, 4);
        Require(!result.Success &&
            string.Equals(result.FailureCode, "range_parallelism_ineligible", StringComparison.Ordinal),
            "A dominant indivisible document was not rejected deterministically.");
        Require(result.CommittedFactCount == 0 && result.RetainedFacts.Count == 0 &&
            result.Resources.Balanced,
            "Dominant-document rejection committed Facts or retained leases.");
    }

    private async Task LanesDrainConcurrentlyAsync()
    {
        var source = CreateScene(
            "concurrent-backpressure.unity",
            BuildBackpressureScene(),
            emitBom: false);
        using var laterRangeAdvanced = new ManualResetEventSlim(false);
        var firstRangeBlocked = 0;
        var hooks = new DocumentRangePocHooks(
            OnRangeBytesRead: (range, bytesRead) =>
            {
                if (range.RangeIndex == 1 && bytesRead >= 64 * 1024)
                {
                    laterRangeAdvanced.Set();
                }
                if (range.RangeIndex == 0 && bytesRead > 0 &&
                    Interlocked.Exchange(ref firstRangeBlocked, 1) == 0 &&
                    !laterRangeAdvanced.Wait(TimeSpan.FromSeconds(10)))
                {
                    throw new DocumentRangePocException(
                        "concurrent_drain_required",
                        "A later range could not advance while the first range was paused.");
                }
            });
        var result = await RunSessionAsync(
            "concurrent_backpressure",
            source,
            4,
            hooks);
        Require(result.Success && laterRangeAdvanced.IsSet,
            "Bounded range channels were not drained concurrently.");
        Require(result.Resources.Balanced && result.Resources.Outstanding == 0,
            "Concurrent backpressure retained a session resource.");
    }

    private async Task SpillLimitCancelsAndCleansAsync()
    {
        const string fixture = "spill_limit";
        const int laneCount = 4;
        var source = CreateScene(
            "spill-limit.unity",
            BuildReferenceScene(8, "\n"),
            emitBom: false);
        var result = await RunSessionAsync(
            fixture,
            source,
            laneCount,
            maximumSpillBytes: CanonicalItemDigest.ItemDigestBytes);
        Require(!result.Success &&
            string.Equals(result.FailureCode, "spill_limit", StringComparison.Ordinal),
            "Shared spill-budget exhaustion was not reported deterministically.");
        Require(result.CommittedFactCount == 0 && result.RetainedFacts.Count == 0 &&
            result.Resources.Balanced && result.Resources.Outstanding == 0,
            "Spill-budget exhaustion committed Facts or retained a session resource.");
        Require(result.SpilledBytes == CanonicalItemDigest.ItemDigestBytes,
            "Spill-budget accounting did not stop at the shared hard limit.");
        Require(result.Resources.Resources.Any(value =>
                value.Name == "spill_file" && value.Acquired > 0 && value.Balanced) &&
            result.Resources.Resources.Any(value =>
                value.Name == "spill_handle" && value.Acquired > 0 && value.Balanced),
            "Spill-budget exhaustion omitted balanced file or handle receipts.");

        var spillRoot = Path.Combine(corpusRoot, "staging", fixture + "-" + laneCount);
        Require(!Directory.EnumerateFiles(
                spillRoot,
                "*.bin",
                SearchOption.AllDirectories).Any(),
            "Spill-budget exhaustion left a canonical digest file behind.");
    }

    private async Task InvalidDocumentHeaderFailsBeforeLanesAsync()
    {
        var source = CreateScene(
            "invalid-header.unity",
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 missing-anchor\nMonoBehaviour:\n  m_Name: Invalid\n",
            emitBom: false);
        var result = await RunSessionAsync("invalid_header", source, 4);
        Require(!result.Success &&
            string.Equals(result.FailureCode, "invalid_unity_document_header", StringComparison.Ordinal),
            "An invalid Unity document header escaped the sequential index gate.");
        Require(result.RangeCount == 0 && result.Resources.Balanced,
            "Header rejection created lane work or retained leases.");
    }

    private async Task RangeFailureCancelsSiblingsAsync()
    {
        var source = CreateScene(
            "injected-failure.unity",
            BuildReferenceScene(12, "\n"),
            emitBom: false);
        var hooks = new DocumentRangePocHooks(
            CreateRangeFailure: range => range.RangeIndex == 0
                ? new DocumentRangePocException(
                    "injected_range_failure",
                    "Injected deterministic range failure.",
                    range.FirstDocumentOrdinal,
                    range.StartByteOffset)
                : null);
        var result = await RunSessionAsync("range_failure", source, 4, hooks: hooks);
        Require(!result.Success &&
            string.Equals(result.FailureCode, "injected_range_failure", StringComparison.Ordinal),
            "The injected primary range failure was not selected deterministically.");
        Require(result.CommittedFactCount == 0 && result.RetainedFacts.Count == 0 &&
            result.Resources.Balanced,
            "A sibling failure exposed provisional Facts or retained session resources.");
        Require(result.StateHistory[^1] == ParallelParseSessionState.Disposed,
            "The failed session did not reach Disposed.");
    }

    private async Task CallerCancellationDrainsAsync()
    {
        var source = CreateScene(
            "cancelled.unity",
            BuildLargeScalarScene(8, 32 * 1024),
            emitBom: false);
        using var cancellation = new CancellationTokenSource();
        var cancelled = 0;
        var hooks = new DocumentRangePocHooks(
            OnRangeBytesRead: (range, bytesRead) =>
            {
                if (range.RangeIndex == 0 && bytesRead >= 4096 &&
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
            cancellation.Token);
        Require(!result.Success && result.Status == "cancelled" &&
            string.Equals(result.FailureCode, "cancelled", StringComparison.Ordinal),
            "Caller cancellation was not preserved as the primary terminal.");
        Require(result.CommittedFactCount == 0 && result.RetainedFacts.Count == 0 &&
            result.Resources.Balanced,
            "Cancelled lane work committed Facts or retained session resources.");
    }

    private async Task SourceChangeAfterIndexAsync()
    {
        var source = CreateScene(
            "source-change.unity",
            BuildReferenceScene(8, "\n"),
            emitBom: false);
        var changed = 0;
        var hooks = new DocumentRangePocHooks(
            AfterBoundaryIndexed: _ =>
            {
                var text = File.ReadAllText(source, Encoding.UTF8);
                var replacement = text.Replace(
                    "00000000000000000000000000000001",
                    "10000000000000000000000000000001",
                    StringComparison.Ordinal);
                Require(replacement.Length == text.Length && replacement != text,
                    "Source-change fixture could not create a same-length mutation.");
                File.WriteAllText(source, replacement, new UTF8Encoding(false, true));
                Interlocked.Exchange(ref changed, 1);
            });
        var result = await RunSessionAsync("source_change", source, 4, hooks: hooks);
        Require(changed == 1 && !result.Success &&
            string.Equals(result.FailureCode, "changed_during_read", StringComparison.Ordinal),
            "A same-length source change was not rejected after lane drain.");
        Require(result.CommittedFactCount == 0 && result.RetainedFacts.Count == 0 &&
            result.Resources.Balanced,
            "A changed source committed provisional Facts or retained resources.");
    }

    private async Task RepeatedSessionsBalanceEveryLeaseAsync()
    {
        var source = CreateScene(
            "repeated.unity",
            BuildReferenceScene(8, "\n"),
            emitBom: false);
        for (var iteration = 0; iteration < 3; iteration++)
        {
            var result = await RunSessionAsync("repeated_" + iteration, source, 4);
            Require(result.Success && result.Resources.Balanced &&
                result.Resources.Outstanding == 0,
                "A repeated session retained a task, handle, view, buffer, channel, or lease.");
            Require(result.Resources.Resources.Single(value => value.Name == "source_handle") is
                { Acquired: 1, Released: 1 },
                "A repeated session did not own exactly one source data handle.");
            Require(result.Resources.Resources.Single(value => value.Name == "task") is
                { Acquired: 4, Released: 4 },
                "A repeated four-lane session did not join exactly four child tasks.");
            var requiredResources = new[]
            {
                "boundary_index",
                "buffer",
                "cancellation_registration",
                "cancellation_source",
                "channel",
                "coordinator",
                "coordinator_task",
                "fact_batch",
                "parser_provider",
                "session_lease",
                "source_handle",
                "source_identity_lease",
                "spill_file",
                "spill_handle",
                "staging_lease",
                "task",
                "view"
            };
            Require(requiredResources.All(name => result.Resources.Resources.Any(
                    value => value.Name == name && value.Acquired > 0 && value.Balanced)),
                "A repeated session omitted a required balanced resource receipt.");
        }
    }

    private async Task<DocumentRangeParseResult> RunSessionAsync(
        string fixture,
        string source,
        int laneCount,
        DocumentRangePocHooks? hooks = null,
        CancellationToken cancellationToken = default,
        long? maximumSpillBytes = null)
    {
        var info = new FileInfo(source);
        var request = new DocumentRangeParseRequest(
            source,
            "Assets/GeneratedFixture.unity",
            outputProjectRoot,
            Path.Combine(corpusRoot, "staging", fixture + "-" + laneCount),
            SourceGuid,
            info.Length,
            HashFile(source),
            info.LastWriteTimeUtc.ToFileTimeUtc(),
            new DocumentRangeParallelismLimits(
                laneCount,
                TimeSpan.FromSeconds(SharedDeadlineSeconds),
                MaximumSourceBytes: 16L * 1024 * 1024,
                MaximumDocumentCount: 100_000,
                MaximumBoundaryIndexBytes: 8L * 1024 * 1024,
                MaximumSpillBytes: maximumSpillBytes ?? 64L * 1024 * 1024,
                ReadBufferBytes: 16 * 1024,
                MaximumRetainedFacts: 1024,
                MaximumWorkingSetBytes,
                MaximumDominantDocumentPercent,
                new FactBatchLimits(16, 256 * 1024)),
            hooks);
        var result = await new ParallelParseSession().ExecuteAsync(request, cancellationToken);
        attempts.Add(new DocumentRangeAttemptObservation(
            fixture,
            laneCount,
            result.Status,
            result.FailureCode,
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
            result.Resources));
        return result;
    }

    private string CreateScene(string name, string content, bool emitBom)
    {
        var path = Path.Combine(corpusRoot, name);
        File.WriteAllText(path, content, new UTF8Encoding(emitBom, true));
        return path;
    }

    private static string BuildReferenceScene(int documentCount, string newline)
    {
        var builder = new StringBuilder();
        builder.Append("%YAML 1.1").Append(newline);
        builder.Append("%TAG !u! tag:unity3d.com,2011:").Append(newline);
        for (var index = 0; index < documentCount; index++)
        {
            builder.Append("--- !u!114 &").Append(1000 + index);
            if (index == 3)
            {
                builder.Append(" stripped");
            }
            builder.Append(newline);
            builder.Append("MonoBehaviour:").Append(newline);
            builder.Append("  m_Target: {fileID: ").Append(2000 + index)
                .Append(", guid: ").Append((index + 1).ToString("x32"))
                .Append(", type: 3}").Append(newline);
        }
        return builder.ToString();
    }

    private static string BuildUnevenScene()
    {
        var builder = new StringBuilder();
        builder.Append("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
        for (var index = 0; index < 9; index++)
        {
            builder.Append("--- !u!114 &").Append(3000 + index).Append('\n');
            builder.Append("MonoBehaviour:\n  m_Name: ")
                .Append(new string((char)('a' + index), 17 + (index * 211))).Append('\n');
            builder.Append("  m_Target: {fileID: ").Append(4000 + index)
                .Append(", guid: ").Append((index + 100).ToString("x32"))
                .Append(", type: 3}\n");
        }
        return builder.ToString();
    }

    private static string BuildDominantScene()
    {
        return "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
            "--- !u!114 &1\nMonoBehaviour:\n  m_Text: |\n    " +
            new string('x', 64 * 1024) + "\n" +
            "--- !u!114 &2\nMonoBehaviour:\n  m_Name: Small\n";
    }

    private static string BuildBackpressureScene()
    {
        var builder = new StringBuilder();
        builder.Append("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
        for (var document = 0; document < 4; document++)
        {
            builder.Append("--- !u!114 &").Append(7000 + document).Append('\n');
            builder.Append("MonoBehaviour:\n");
            for (var index = 0; index < 2000; index++)
            {
                builder.Append("  m_Target").Append(index).Append(": {fileID: ")
                    .Append(8000 + index).Append(", guid: ")
                    .Append((document * 2000 + index + 1).ToString("x32"))
                    .Append(", type: 3}\n");
            }
        }
        return builder.ToString();
    }

    private static string BuildLargeScalarScene(int documentCount, int scalarCharacters)
    {
        var builder = new StringBuilder();
        builder.Append("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
        for (var index = 0; index < documentCount; index++)
        {
            builder.Append("--- !u!114 &").Append(5000 + index).Append('\n');
            builder.Append("MonoBehaviour:\n  m_Text: |\n    ")
                .Append(new string((char)('a' + index), scalarCharacters)).Append('\n');
        }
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
}
