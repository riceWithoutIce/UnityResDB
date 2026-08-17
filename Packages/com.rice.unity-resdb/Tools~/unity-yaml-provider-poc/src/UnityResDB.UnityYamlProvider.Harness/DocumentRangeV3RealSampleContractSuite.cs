using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV3RealSampleContractRunner
{
    private const string SuiteRevision =
        "unity-yaml-isolated-document-range-v3-real-sample-entry-contract-slice-2";
    private const string ContractIdentity = "unity-yaml-document-range-parallelism/v3";
    private readonly List<DocumentRangeV3RealSampleContractObservation> attempts = new();
    private string corpusRoot = string.Empty;
    private string outputProjectRoot = string.Empty;
    private DateTime baseRunUtc;
    private int runOffset;

    public int Run(PocOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var started = DateTimeOffset.UtcNow;
        corpusRoot = options.CreateDocumentRangeV3RealSampleContractCorpusRunRoot();
        outputProjectRoot = options.ProjectRoot;
        baseRunUtc = DateTimeOffset.ParseExact(
                options.RunId,
                "yyyyMMdd'T'HHmmssfff'Z'",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal)
            .UtcDateTime;
        var fixtures = RunFixtures();
        var decision = fixtures.All(value => value.Passed)
            ? "ready_for_v3_completion_baseline_review"
            : "stop_v3_real_sample_entry_contract_failure";
        var report = new DocumentRangeV3RealSampleContractReport(
            "unity-yaml-document-range-v3-real-sample-entry-contract-v1",
            SuiteRevision,
            ContractIdentity,
            options.RunId,
            started,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ?? "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ?? "unknown",
            decision,
            fixtures,
            attempts.ToArray(),
            "This explicit suite validates the v3 real-sample and completion-measurement entries with scaled generated Unity YAML inputs, locked manifest/verification/addendum evidence, and isolated reports below the selected output project's Library/ResDB. It exercises frozen historical identity, the bounded 600-second measurement capability, deterministic maximum-eligible selection, fail-closed admission, contract-scoped one-attempt markers, four independent worker and Parser receipts, exact byte/document coverage, post-join reduction, zero-commit source drift, resource balance, absence of shared data-path resources, and spill cleanup. It does not execute a representative Scene, consume either formal one-attempt marker, read external project Assets or Packages, start Unity, call AssetDatabase, approve production, or modify any non-generated source asset.");
        var reportRoot = options.CreateDocumentRangeV3RealSampleContractReportRunRoot();
        DocumentRangeV3RealSampleContractReportWriter.Write(reportRoot, report);

        Console.WriteLine(
            $"Document-range v3 real-sample entry fixtures: " +
            $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine("Maximum Scene executed: false");
        Console.WriteLine(
            $"Report JSON: {Path.Combine(reportRoot, "document-range-v3-real-sample-contract.json")}");
        Console.WriteLine(
            $"Report Markdown: {Path.Combine(reportRoot, "document-range-v3-real-sample-contract.md")}");
        return fixtures.All(value => value.Passed) ? 0 : 1;
    }

    private IReadOnlyList<ContractFixtureResult> RunFixtures()
    {
        return new (string Name, Func<Task> Test)[]
        {
            ("locked_profile_requires_explicit_acknowledgement", LockedProfileAsync),
            ("completion_profile_is_separate_and_bounded", CompletionProfileAsync),
            ("largest_eligible_scene_runs_without_mutation", LargestEligibleSceneAsync),
            ("generated_completion_path_preserves_four_lanes", GeneratedCompletionAsync),
            ("below_threshold_manifest_is_rejected", BelowThresholdManifestAsync),
            ("verification_drift_fails_before_attempt", VerificationDriftAsync),
            ("source_drift_reports_zero_commit_and_balanced_resources", SourceDriftAsync),
            ("one_attempt_marker_is_atomic_and_contract_scoped", AttemptMarkerAsync),
            ("completion_marker_is_atomic_and_legacy_scoped", CompletionMarkerAsync)
        }.Select(value => RunOne(value.Name, value.Test)).ToArray();
    }

    private static Task LockedProfileAsync()
    {
        var profile = DocumentRangeV3RealSampleProfile.Locked();
        Require(profile.MaximumSceneExecuted && profile.EnforceSingleAttempt,
            "The locked profile no longer owns exactly one maximum-Scene attempt.");
        Require(profile.Limits == DocumentRangeV3Limits.Locked(),
            "The real-sample entry changed the locked v3 limits.");
        RequireThrows<ArgumentException>(
            () => DocumentRangeV3RealSampleOptions.Parse(Array.Empty<string>()),
            "A missing maximum-Scene acknowledgement was accepted.");
        RequireThrows<ArgumentException>(
            () => DocumentRangeV3RealSampleOptions.Parse(new[]
            {
                "--acknowledgement",
                "invalid"
            }),
            "An invalid maximum-Scene acknowledgement was accepted.");
        return Task.CompletedTask;
    }

    private static Task CompletionProfileAsync()
    {
        var locked = DocumentRangeV3RealSampleProfile.Locked();
        var completion = DocumentRangeV3RealSampleProfile.CompletionBaseline();
        Require(locked.Limits.FileDeadline == TimeSpan.FromSeconds(
                DocumentRangeV3Limits.LockedDeadlineSeconds) &&
            !locked.CompletionMeasurement,
            "The historical v3 profile no longer retains its frozen deadline.");
        Require(completion.MaximumSceneExecuted && completion.EnforceSingleAttempt &&
            completion.CompletionMeasurement,
            "The completion baseline does not own one explicit measurement attempt.");
        Require(completion.Limits == (locked.Limits with
            {
                FileDeadline = TimeSpan.FromSeconds(
                    DocumentRangeV3Limits.CompletionMeasurementDeadlineSeconds)
            }),
            "The completion baseline changed a v3 limit other than its deadline.");
        Require(completion.ConfigurationIdentity != locked.ConfigurationIdentity &&
            completion.ReportSegment != locked.ReportSegment &&
            completion.AttemptMarkerSchema != locked.AttemptMarkerSchema &&
            completion.AttemptMarkerFileName != locked.AttemptMarkerFileName,
            "The completion baseline can collide with historical v3 evidence.");
        RequireThrows<ArgumentException>(
            () => DocumentRangeV3RealSampleOptions.ParseCompletionBaseline(new[]
            {
                "--acknowledgement",
                "invalid"
            }),
            "An invalid completion-baseline acknowledgement was accepted.");
        RequireThrows<ArgumentOutOfRangeException>(
            () => (locked.Limits with
            {
                FileDeadline = TimeSpan.FromSeconds(
                    DocumentRangeV3Limits.LockedDeadlineSeconds + 1)
            }).Validate(),
            "The historical v3 profile accepted a deadline above 120 seconds.");
        RequireThrows<ArgumentOutOfRangeException>(
            () => (completion.Limits with
            {
                FileDeadline = TimeSpan.FromSeconds(
                    DocumentRangeV3Limits.CompletionMeasurementDeadlineSeconds + 1)
            }).ValidateCompletionMeasurement(),
            "The completion measurement accepted an unbounded deadline.");
        var remainingLimits = (completion.Limits with
        {
            FileDeadline = TimeSpan.FromSeconds(
                DocumentRangeV3Limits.CompletionMeasurementDeadlineSeconds - 1)
        }).ValidateCompletionMeasurement();
        Require(remainingLimits.ToPlannerLimits(completionMeasurement: true).FileDeadline ==
            TimeSpan.FromSeconds(DocumentRangeV3Limits.LockedDeadlineSeconds),
            "The completion measurement leaked its extended deadline into the v2 planner DTO.");
        return Task.CompletedTask;
    }

    private async Task LargestEligibleSceneAsync()
    {
        const string fixture = "largest_eligible";
        var evidence = CreateEvidence(fixture, includeEligibleScenes: true);
        var sourceBefore = HashFile(evidence.SelectedPath);
        var metaBefore = HashFile(evidence.SelectedPath + ".meta");
        var profile = DocumentRangeV3RealSampleProfile.Synthetic();
        var lockedMarker = Path.Combine(
            outputProjectRoot,
            "Library",
            "ResDB",
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v3",
            "real-sample",
            "locked-attempt.json");
        var lockedMarkerBefore = File.Exists(lockedMarker)
            ? HashFile(lockedMarker)
            : null;
        var report = await new DocumentRangeV3RealSampleRunner().RunAsync(
            evidence.Options,
            profile);
        Observe(fixture, report, evidence, sourceBefore, metaBefore, profile);

        Require(report.Status == "success" && report.GateFailures.Count == 0,
            "The scaled v3 real-sample entry did not pass every gate.");
        Require(report.LogicalPath == evidence.SelectedLogicalPath &&
            report.EligibleSceneCount == 2,
            "The entry did not select the largest eligible Scene deterministically.");
        Require(!report.MaximumSceneExecuted &&
            report.Decision == "synthetic_entry_validated",
            "The scaled entry was misreported as a locked maximum-Scene attempt.");
        var parseResult = report.ParseResult ?? throw new InvalidOperationException(
            "The scaled entry produced no parse result.");
        Require(parseResult is
        {
            Success: true,
            WorkerCount: 4,
            Resources.Balanced: true,
            Resources.Outstanding: 0
        }, "The scaled entry did not complete with four workers and balanced resources.");
        Require(parseResult.Timing.FirstWorkerStartMilliseconds <
            parseResult.Timing.IntegrityEofMilliseconds,
            "The real-sample entry did not overlap Parser work with integrity scanning.");
        Require(parseResult.WorkerReceipts.Count == 4 &&
            parseResult.WorkerReceipts.Select(value => value.ManagedThreadId).Distinct().Count() == 4 &&
            parseResult.Timing.MaximumConcurrentWorkers == 4 &&
            parseResult.Timing.MaximumConcurrentParsers == 4 &&
            parseResult.Timing.PeerWaitMilliseconds == 0 &&
            parseResult.Timing.SharedQueueWaitMilliseconds == 0,
            "The scaled entry did not preserve four isolated worker and Parser lanes.");
        Require(parseResult.RangeReceipts.Sum(value => value.BytesConsumed) ==
            parseResult.SourceLength &&
            parseResult.RangeReceipts.Sum(value => value.LocalDocumentCount) ==
                parseResult.DocumentCount,
            "The scaled entry did not preserve complete byte and document coverage.");
        Require(HashFile(evidence.SelectedPath) == sourceBefore &&
            HashFile(evidence.SelectedPath + ".meta") == metaBefore,
            "The real-sample entry modified its generated source or meta.");
        var syntheticMarker = Path.Combine(
            outputProjectRoot,
            "Library",
            "ResDB",
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v3",
            profile.ReportSegment,
            "locked-attempt.json");
        Require(!File.Exists(syntheticMarker),
            "The scaled entry unexpectedly claimed its synthetic attempt marker.");
        Require((lockedMarkerBefore == null && !File.Exists(lockedMarker)) ||
            (lockedMarkerBefore != null && File.Exists(lockedMarker) &&
                HashFile(lockedMarker) == lockedMarkerBefore),
            "The scaled contract changed the formal maximum-Scene attempt marker.");
    }

    private async Task GeneratedCompletionAsync()
    {
        const string fixture = "generated_completion";
        var evidence = CreateEvidence(fixture, includeEligibleScenes: true);
        var sourceBefore = HashFile(evidence.SelectedPath);
        var metaBefore = HashFile(evidence.SelectedPath + ".meta");
        var profile = DocumentRangeV3RealSampleProfile.CompletionSynthetic();
        var formalMarker = Path.Combine(
            outputProjectRoot,
            "Library",
            "ResDB",
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v3",
            DocumentRangeV3RealSampleProfile.CompletionBaseline().ReportSegment,
            DocumentRangeV3RealSampleProfile.CompletionBaseline().AttemptMarkerFileName);
        var formalMarkerBefore = File.Exists(formalMarker)
            ? HashFile(formalMarker)
            : null;
        var report = await new DocumentRangeV3RealSampleRunner().RunAsync(
            evidence.Options,
            profile);
        Observe(fixture, report, evidence, sourceBefore, metaBefore, profile);

        Require(report.Status == "success" && report.GateFailures.Count == 0 &&
            report.Decision == "synthetic_completion_baseline_validated" &&
            report.ProcessCpuMilliseconds > 0,
            "The generated completion-measurement path did not pass every gate.");
        Require(!report.MaximumSceneExecuted &&
            report.LockedLimits.FileDeadline == TimeSpan.FromSeconds(
                DocumentRangeV3Limits.CompletionMeasurementDeadlineSeconds),
            "The generated completion path used the wrong execution or deadline identity.");
        var result = report.ParseResult ?? throw new InvalidOperationException(
            "The generated completion path produced no parse result.");
        Require(result is
        {
            Success: true,
            WorkerCount: 4,
            Resources.Balanced: true,
            Resources.Outstanding: 0
        } && result.Timing.MaximumConcurrentWorkers == 4 &&
            result.Timing.MaximumConcurrentParsers == 4 &&
            result.Timing.PeerWaitMilliseconds == 0 &&
            result.Timing.SharedQueueWaitMilliseconds == 0,
            "The generated completion path did not preserve four isolated lanes.");
        Require(HashFile(evidence.SelectedPath) == sourceBefore &&
            HashFile(evidence.SelectedPath + ".meta") == metaBefore,
            "The generated completion path modified its generated source or meta.");
        Require(!File.Exists(Path.Combine(
                outputProjectRoot,
                "Library",
                "ResDB",
                "reports",
                "unity-yaml-provider-v1",
                "document-range-v3",
                profile.ReportSegment,
                profile.AttemptMarkerFileName)),
            "The generated completion path consumed a formal attempt marker.");
        Require((formalMarkerBefore == null && !File.Exists(formalMarker)) ||
            (formalMarkerBefore != null && File.Exists(formalMarker) &&
                HashFile(formalMarker) == formalMarkerBefore),
            "The generated completion path changed the representative measurement marker.");
    }

    private async Task BelowThresholdManifestAsync()
    {
        var evidence = CreateEvidence("below_threshold", includeEligibleScenes: false);
        var exception = await RequireThrowsAsync<InvalidOperationException>(() =>
            new DocumentRangeV3RealSampleRunner().RunAsync(
                evidence.Options,
                DocumentRangeV3RealSampleProfile.Synthetic()));
        Require(exception.Message.Contains("no Scene eligible", StringComparison.Ordinal),
            "A below-threshold manifest failed for the wrong admission reason.");
    }

    private async Task VerificationDriftAsync()
    {
        var evidence = CreateEvidence("verification_drift", includeEligibleScenes: true);
        var verification = new ParserSelectionVerification(
            "parser-selection-real-sample-verification-v1",
            evidence.Options.RunId,
            new string('0', 64),
            evidence.EntryCount,
            evidence.EntryCount,
            MismatchCount: 0,
            Passed: true);
        WriteJson(evidence.Options.VerificationPath, verification, overwrite: true);
        var exception = await RequireThrowsAsync<InvalidOperationException>(() =>
            new DocumentRangeV3RealSampleRunner().RunAsync(
                evidence.Options,
                DocumentRangeV3RealSampleProfile.Synthetic()));
        Require(exception.Message.Contains("independent verification", StringComparison.Ordinal),
            "Verification drift failed after rather than before attempt admission.");
    }

    private async Task SourceDriftAsync()
    {
        const string fixture = "source_drift";
        var evidence = CreateEvidence(fixture, includeEligibleScenes: true);
        var bytes = File.ReadAllBytes(evidence.SelectedPath);
        var marker = Array.IndexOf(bytes, (byte)'x');
        Require(marker > 0, "The source-drift fixture has no mutable generated payload byte.");
        bytes[marker] = (byte)'y';
        File.WriteAllBytes(evidence.SelectedPath, bytes);
        var sourceBefore = HashFile(evidence.SelectedPath);
        var metaBefore = HashFile(evidence.SelectedPath + ".meta");
        var profile = DocumentRangeV3RealSampleProfile.Synthetic();
        var report = await new DocumentRangeV3RealSampleRunner().RunAsync(
            evidence.Options,
            profile);
        Observe(fixture, report, evidence, sourceBefore, metaBefore, profile);

        Require(report.Status == "failed" && report.ParseResult is
        {
            Success: false,
            CommittedFactCount: 0,
            Resources.Balanced: true,
            Resources.Outstanding: 0
        }, "Source drift did not fail the complete entry with zero commit.");
        Require(report.Decision == "reject_synthetic_entry_contract" &&
            report.GateFailures.Contains("session_success", StringComparer.Ordinal),
            "Source drift did not reach the locked failure decision and gates.");
        Require(HashFile(evidence.SelectedPath) == sourceBefore &&
            HashFile(evidence.SelectedPath + ".meta") == metaBefore,
            "The failed entry further modified its generated source or meta.");
    }

    private Task AttemptMarkerAsync()
    {
        var runId = NextRunId();
        var profile = DocumentRangeV3RealSampleProfile.Synthetic(
            "real-sample-contract-guard-" + runId);
        var layout = DocumentRangeV3RealSampleLayout.Create(
            outputProjectRoot,
            runId,
            profile);
        var marker = new DocumentRangeV3RealSampleAttemptMarker(
            "unity-yaml-document-range-v3-locked-attempt-v1",
            runId,
            DateTimeOffset.UtcNow,
            profile.ConfigurationIdentity,
            new string('1', 64),
            new string('2', 64),
            new string('3', 64),
            "Assets/GeneratedScene.unity");
        layout.ClaimLockedAttempt(marker);
        Require(File.Exists(layout.AttemptMarkerPath),
            "The one-attempt guard did not create its owned marker.");
        RequireThrows<InvalidOperationException>(
            () => layout.ClaimLockedAttempt(marker),
            "The one-attempt guard allowed a second claim.");
        return Task.CompletedTask;
    }

    private Task CompletionMarkerAsync()
    {
        var runId = NextRunId();
        var lockedProfile = DocumentRangeV3RealSampleProfile.Locked();
        var completionProfile = DocumentRangeV3RealSampleProfile.CompletionBaseline();
        var lockedLayout = DocumentRangeV3RealSampleLayout.Create(
            outputProjectRoot,
            runId,
            lockedProfile);
        var completionLayout = DocumentRangeV3RealSampleLayout.Create(
            outputProjectRoot,
            runId,
            completionProfile);
        Require(!string.Equals(
                lockedLayout.AttemptMarkerPath,
                completionLayout.AttemptMarkerPath,
                StringComparison.OrdinalIgnoreCase),
            "The completion marker overlaps the historical v3 marker.");

        var guardProfile = DocumentRangeV3RealSampleProfile.CompletionSynthetic(
            "completion-baseline-contract-guard-" + runId);
        var guardLayout = DocumentRangeV3RealSampleLayout.Create(
            outputProjectRoot,
            runId,
            guardProfile);
        var marker = new DocumentRangeV3RealSampleAttemptMarker(
            guardProfile.AttemptMarkerSchema,
            runId,
            DateTimeOffset.UtcNow,
            guardProfile.ConfigurationIdentity,
            new string('4', 64),
            new string('5', 64),
            new string('6', 64),
            "Assets/GeneratedScene.unity");
        guardLayout.ClaimLockedAttempt(marker);
        Require(File.Exists(guardLayout.AttemptMarkerPath),
            "The completion guard did not create its owned marker.");
        RequireThrows<InvalidOperationException>(
            () => guardLayout.ClaimLockedAttempt(marker),
            "The completion guard allowed a second claim.");
        return Task.CompletedTask;
    }

    private SyntheticEvidence CreateEvidence(string fixture, bool includeEligibleScenes)
    {
        var root = Path.Combine(corpusRoot, "fixtures", fixture);
        var sourceProjectRoot = Path.Combine(root, "generic-source-project");
        Directory.CreateDirectory(Path.Combine(sourceProjectRoot, "Assets"));
        Directory.CreateDirectory(Path.Combine(sourceProjectRoot, "Packages"));
        Directory.CreateDirectory(Path.Combine(sourceProjectRoot, "ProjectSettings"));
        var entries = new List<ParserSelectionManifestEntry>();
        if (includeEligibleScenes)
        {
            entries.Add(CreateSceneEntry(
                sourceProjectRoot,
                "Assets/Ordinary.unity",
                documentCount: 2,
                paddingCharacters: 500,
                "11111111111111111111111111111111"));
            entries.Add(CreateSceneEntry(
                sourceProjectRoot,
                "Assets/Medium.unity",
                documentCount: 24,
                paddingCharacters: 1800,
                "22222222222222222222222222222222"));
            entries.Add(CreateSceneEntry(
                sourceProjectRoot,
                "Assets/Large.unity",
                documentCount: 64,
                paddingCharacters: 1800,
                "33333333333333333333333333333333"));
        }
        else
        {
            entries.Add(CreateSceneEntry(
                sourceProjectRoot,
                "Assets/SmallA.unity",
                documentCount: 2,
                paddingCharacters: 400,
                "44444444444444444444444444444444"));
            entries.Add(CreateSceneEntry(
                sourceProjectRoot,
                "Assets/SmallB.unity",
                documentCount: 4,
                paddingCharacters: 500,
                "55555555555555555555555555555555"));
        }

        var runId = NextRunId();
        var evidenceRoot = Path.Combine(root, "evidence", runId);
        Directory.CreateDirectory(evidenceRoot);
        var manifestPath = Path.Combine(evidenceRoot, "manifest.json");
        var verificationPath = Path.Combine(evidenceRoot, "verification.json");
        var addendumPath = Path.Combine(evidenceRoot, "comparison-addendum.json");
        var projectName = Path.GetFileName(sourceProjectRoot);
        var manifest = new ParserSelectionManifest(
            "parser-selection-real-sample-manifest-v1",
            runId,
            projectName,
            entries.Count,
            entries,
            "locked_complete");
        var manifestSha256 = WriteJson(manifestPath, manifest);
        var verification = new ParserSelectionVerification(
            "parser-selection-real-sample-verification-v1",
            runId,
            manifestSha256,
            entries.Count,
            entries.Count,
            MismatchCount: 0,
            Passed: true);
        WriteJson(verificationPath, verification);
        var targetEntry = entries[0];
        var sampleEntry = entries[1];
        var addendum = new ComparisonAddendum(
            "unity-yaml-provider-comparison-addendum-v1",
            runId,
            DateTimeOffset.UtcNow,
            projectName,
            new string('a', 64),
            "generic-historical-report-v1",
            new string('b', 64),
            HistoricalUniqueSourceCount: 1,
            ToPair(targetEntry),
            new[]
            {
                new LockedComparisonSample(
                    ToPair(sampleEntry),
                    ReferenceRelation.SerializedReference,
                    ExpectedTargetFileId: null,
                    HistoricalLine: 1,
                    HistoricalColumn: 1)
            },
            "captured_stable_pair_pending_independent_adjudication",
            "Generated comparison evidence for the isolated v3 entry contract.");
        WriteJson(addendumPath, addendum);

        var selected = entries
            .Where(value => value.Source.Bytes >=
                DocumentRangeV3RealSampleProfile.Synthetic().Limits.ActivationThresholdBytes)
            .OrderByDescending(value => value.Source.Bytes)
            .ThenBy(value => value.LogicalPath, StringComparer.Ordinal)
            .FirstOrDefault() ?? entries.OrderByDescending(value => value.Source.Bytes).First();
        return new SyntheticEvidence(
            new DocumentRangeV3RealSampleOptions(
                sourceProjectRoot,
                outputProjectRoot,
                runId,
                manifestPath,
                verificationPath,
                addendumPath),
            selected.LogicalPath,
            RealSampleAdjudicationRunner.ResolveSourcePath(
                sourceProjectRoot,
                selected.LogicalPath),
            entries.Count);
    }

    private static ParserSelectionManifestEntry CreateSceneEntry(
        string projectRoot,
        string logicalPath,
        int documentCount,
        int paddingCharacters,
        string metaGuid)
    {
        var physicalPath = Path.Combine(
            projectRoot,
            logicalPath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(physicalPath)!);
        File.WriteAllText(
            physicalPath,
            BuildScene(documentCount, paddingCharacters),
            new UTF8Encoding(false, true));
        File.WriteAllText(
            physicalPath + ".meta",
            "fileFormatVersion: 2\nguid: " + metaGuid + "\n",
            new UTF8Encoding(false, true));
        return new ParserSelectionManifestEntry(
            logicalPath,
            ".unity",
            "unity_yaml_scene",
            metaGuid,
            LockFile(physicalPath),
            LockFile(physicalPath + ".meta"));
    }

    private static string BuildScene(int documentCount, int paddingCharacters)
    {
        var builder = new StringBuilder("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
        for (var index = 0; index < documentCount; index++)
        {
            builder.Append("--- !u!114 &").Append(1000 + index).Append('\n');
            builder.Append("MonoBehaviour:\n");
            builder.Append("  m_Target: {fileID: ").Append(2000 + index)
                .Append(", guid: ").Append((index + 100).ToString("x32"))
                .Append(", type: 3}\n");
            builder.Append("  m_Padding: ").Append(new string('x', paddingCharacters)).Append('\n');
        }
        return builder.ToString();
    }

    private void Observe(
        string fixture,
        DocumentRangeV3RealSampleReport report,
        SyntheticEvidence evidence,
        string sourceBefore,
        string metaBefore,
        DocumentRangeV3RealSampleProfile profile)
    {
        var result = report.ParseResult;
        var reportRunRoot = Path.Combine(
            outputProjectRoot,
            "Library",
            "ResDB",
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v3",
            profile.ReportSegment,
            "runs",
            evidence.Options.RunId);
        var spillCount = Directory.Exists(reportRunRoot)
            ? Directory.EnumerateFiles(reportRunRoot, "*.bin", SearchOption.AllDirectories).Count()
            : 0;
        attempts.Add(new DocumentRangeV3RealSampleContractObservation(
            fixture,
            report.Status,
            report.Decision,
            report.LogicalPath,
            report.MaximumSceneExecuted,
            result?.DocumentCount ?? 0,
            result?.RangeCount ?? 0,
            result?.ProvisionalFactCount ?? 0,
            result?.CommittedFactCount ?? 0,
            result?.WorkerReceipts.Count ?? 0,
            result?.Timing.DedicatedWorkerThreadCount ?? 0,
            result?.Timing.MaximumConcurrentWorkers ?? 0,
            result?.Timing.MaximumConcurrentParsers ?? 0,
            result?.Timing.PeerWaitMilliseconds ?? 0,
            result?.Timing.SharedQueueWaitMilliseconds ?? 0,
            result?.Resources.Balanced ?? false,
            result?.Resources.Outstanding ?? 0,
            HashFile(evidence.SelectedPath) == sourceBefore,
            HashFile(evidence.SelectedPath + ".meta") == metaBefore,
            spillCount,
            report.GateFailures));
        Require(spillCount == 0, "A v3 real-sample entry retained a spill file.");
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

    private string NextRunId()
    {
        var offset = Interlocked.Increment(ref runOffset);
        return baseRunUtc.AddMilliseconds(offset).ToString(
            "yyyyMMdd'T'HHmmssfff'Z'",
            CultureInfo.InvariantCulture);
    }

    private static LockedAssetPair ToPair(ParserSelectionManifestEntry entry)
    {
        return new LockedAssetPair(
            entry.LogicalPath,
            entry.MetaGuid!,
            entry.Source,
            entry.Meta);
    }

    private static LockedFileDigest LockFile(string path)
    {
        var info = new FileInfo(path);
        return new LockedFileDigest(
            info.Length,
            HashFile(path),
            new DateTimeOffset(info.LastWriteTimeUtc));
    }

    private static string WriteJson<T>(string path, T value, bool overwrite = false)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(
            value,
            RealSampleAdjudicationReportWriter.JsonOptions);
        if (overwrite)
        {
            File.WriteAllBytes(path, bytes);
        }
        else
        {
            RealSampleAdjudicationReportWriter.WriteNewFile(path, bytes);
        }
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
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

    private static TException RequireThrows<TException>(Action action, string message)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException exception)
        {
            return exception;
        }
        throw new InvalidOperationException(message);
    }

    private static async Task<TException> RequireThrowsAsync<TException>(Func<Task> action)
        where TException : Exception
    {
        try
        {
            await action().ConfigureAwait(false);
        }
        catch (TException exception)
        {
            return exception;
        }
        throw new InvalidOperationException(
            $"Expected {typeof(TException).Name}, but the operation completed.");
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

    private sealed record SyntheticEvidence(
        DocumentRangeV3RealSampleOptions Options,
        string SelectedLogicalPath,
        string SelectedPath,
        int EntryCount);
}
