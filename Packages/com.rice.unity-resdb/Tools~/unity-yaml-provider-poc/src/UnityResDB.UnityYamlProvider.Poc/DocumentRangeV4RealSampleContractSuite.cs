using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4RealSampleContractOptions(
    PocOptions Common,
    string ProfilePath)
{
    public static DocumentRangeV4RealSampleContractOptions Parse(string[] args)
    {
        var values = RealSampleArguments.Parse(
            args,
            "--project-root",
            "--run-id",
            "--profile-path");
        var profilePath = Path.GetFullPath(
            RealSampleArguments.Required(values, "--profile-path"));
        if (!File.Exists(profilePath))
        {
            throw new FileNotFoundException("The locked v4 profile is missing.", profilePath);
        }
        return new DocumentRangeV4RealSampleContractOptions(
            PocOptions.Parse(new[]
            {
                "--project-root",
                RealSampleArguments.Required(values, "--project-root"),
                "--run-id",
                RealSampleArguments.Required(values, "--run-id")
            }),
            profilePath);
    }
}

internal sealed class DocumentRangeV4RealSampleContractRunner
{
    private const string SuiteRevision =
        "unity-yaml-document-range-v4-real-sample-entry-contract-slice-2";
    private const string ContractIdentity = "unity-yaml-document-range-parallelism/v4";
    private readonly List<DocumentRangeV4RealSampleContractObservation> attempts = new();
    private DocumentRangeV4ActiveProfile activeProfile = null!;
    private string profilePath = string.Empty;
    private string corpusRoot = string.Empty;
    private string outputProjectRoot = string.Empty;
    private DateTime baseRunUtc;
    private int runOffset;

    public int Run(DocumentRangeV4RealSampleContractOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var started = DateTimeOffset.UtcNow;
        profilePath = options.ProfilePath;
        activeProfile = DocumentRangeV4SceneProfileLock.Load(profilePath);
        corpusRoot = options.Common.CreateDocumentRangeV4RealSampleContractCorpusRunRoot();
        outputProjectRoot = options.Common.ProjectRoot;
        baseRunUtc = DateTimeOffset.ParseExact(
                options.Common.RunId,
                "yyyyMMdd'T'HHmmssfff'Z'",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal)
            .UtcDateTime;
        var fixtures = RunFixtures();
        var decision = fixtures.All(value => value.Passed)
            ? "ready_for_locked_document_range_v4_profile_v2_maximum_scene"
            : "stop_document_range_v4_profile_v2_real_sample_entry_contract_failure";
        var report = new DocumentRangeV4RealSampleContractReport(
            "unity-yaml-document-range-v4-real-sample-entry-contract-v1",
            SuiteRevision,
            ContractIdentity,
            activeProfile.Profile.ProfileId,
            activeProfile.Profile.ProfileVersion,
            activeProfile.ConfigurationHash,
            options.Common.RunId,
            started,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ?? "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ?? "unknown",
            decision,
            fixtures,
            attempts.ToArray(),
            "This generated-only suite validates the exact reviewed Scene profile and the document-range v4 real-sample entry below the selected output project's Library/ResDB. It exercises strict profile identity, explicit acknowledgement, deterministic maximum-eligible selection, independent evidence validation, bounded prefix admission and local planning, one-range/one-worker/one-Parser execution, complete locked SHA-256 verification before commit, zero-commit digest drift, atomic attempt-marker ownership, source/meta immutability, terminal resource balance, and spill cleanup. It does not execute or claim the formal maximum-Scene attempt, read an external project, start Unity, call AssetDatabase, activate production routing, or modify any non-generated source asset.");
        var reportRoot = options.Common.CreateDocumentRangeV4RealSampleContractReportRunRoot();
        DocumentRangeV4RealSampleContractReportWriter.Write(reportRoot, report);

        Console.WriteLine(
            $"Document-range v4 real-sample entry fixtures: " +
            $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
        Console.WriteLine($"Decision: {decision}");
        Console.WriteLine("Maximum Scene executed: false");
        Console.WriteLine(
            $"Report JSON: {Path.Combine(reportRoot, "document-range-v4-real-sample-contract.json")}");
        Console.WriteLine(
            $"Report Markdown: {Path.Combine(reportRoot, "document-range-v4-real-sample-contract.md")}");
        return fixtures.All(value => value.Passed) ? 0 : 1;
    }

    private IReadOnlyList<ContractFixtureResult> RunFixtures()
    {
        return new (string Name, Func<Task> Test)[]
        {
            ("locked_profile_and_acknowledgement_are_exact", LockedProfileAsync),
            ("largest_eligible_scene_runs_without_mutation", LargestEligibleSceneAsync),
            ("below_threshold_manifest_is_rejected", BelowThresholdManifestAsync),
            ("verification_drift_fails_before_attempt", VerificationDriftAsync),
            ("locked_source_digest_drift_commits_zero", SourceDigestDriftAsync),
            ("one_attempt_marker_is_atomic_and_profile_bound", AttemptMarkerAsync)
        }.Select(value => RunOne(value.Name, value.Test)).ToArray();
    }

    private Task LockedProfileAsync()
    {
        DocumentRangeV4SceneProfileLock.Validate(activeProfile);
        Require(
            activeProfile.ConfigurationHash == DocumentRangeV4SceneProfileLock.ConfigurationHash &&
            activeProfile.Profile.TargetRangeBytes == 128L * 1024 * 1024 &&
            activeProfile.Profile.DeadlineMilliseconds == 80_000 &&
            activeProfile.Profile.MaximumProcessWorkingSetBytes == 10_334_765_056L &&
            activeProfile.Profile.PerLaneMemoryReservationBytes == 247_463_936L &&
            activeProfile.Profile.ProviderProfiles.Single()
                .ParallelActivationThresholdBytes == 256L * 1024 * 1024,
            "The reviewed Scene profile values changed.");
        RequireThrows<ArgumentException>(
            () => DocumentRangeV4RealSampleOptions.Parse(Array.Empty<string>()),
            "A missing maximum-Scene acknowledgement was accepted.");
        RequireThrows<ArgumentException>(
            () => DocumentRangeV4RealSampleOptions.Parse(new[]
            {
                "--acknowledgement",
                "invalid"
            }),
            "An invalid maximum-Scene acknowledgement was accepted.");

        var tamperedPath = Path.Combine(corpusRoot, "tampered-profile.json");
        var tampered = activeProfile.CanonicalJson.Replace(
            "\"target_range_bytes\":134217728",
            "\"target_range_bytes\":134217729",
            StringComparison.Ordinal);
        RealSampleAdjudicationReportWriter.WriteNewFile(
            tamperedPath,
            System.Text.Encoding.UTF8.GetBytes(tampered));
        RequireThrows<DocumentRangeV4ProfileException>(
            () => DocumentRangeV4SceneProfileLock.Load(tamperedPath),
            "A semantic change retained the locked profile identity.");
        var historicalProfilePath = Path.Combine(
            Path.GetDirectoryName(profilePath) ?? throw new InvalidOperationException(
                "The locked profile has no parent directory."),
            "unity-yaml-document-range-v4-scene-review-v1.json");
        Require(File.Exists(historicalProfilePath),
            "The historical v1 Scene profile is missing.");
        RequireThrows<DocumentRangeV4ProfileException>(
            () => DocumentRangeV4SceneProfileLock.Load(historicalProfilePath),
            "The historical v1 Scene profile was accepted by the current lock.");
        return Task.CompletedTask;
    }

    private async Task LargestEligibleSceneAsync()
    {
        const string fixture = "largest_eligible";
        var evidence = CreateEvidence(fixture, includeEligible: true, includeLargest: true);
        var sourceBefore = HashFile(evidence.SelectedPath);
        var metaBefore = HashFile(evidence.SelectedPath + ".meta");
        var policy = DocumentRangeV4RealSamplePolicy.Synthetic();
        var lockedMarker = FormalAttemptMarkerPath();
        var lockedMarkerBefore = File.Exists(lockedMarker) ? HashFile(lockedMarker) : null;
        var historicalMarker = HistoricalAttemptMarkerPath();
        var historicalMarkerBefore = File.Exists(historicalMarker)
            ? HashFile(historicalMarker)
            : null;
        var report = await new DocumentRangeV4RealSampleRunner().RunAsync(
            evidence.Options,
            activeProfile,
            policy);
        Observe(fixture, report, evidence, sourceBefore, metaBefore, policy);

        Require(report.Status == "success" && report.GateFailures.Count == 0,
            "The generated v4 real-sample entry did not pass every gate.");
        Require(report.LogicalPath == evidence.SelectedLogicalPath &&
            report.EligibleSceneCount == 2,
            "The v4 entry did not select the largest eligible Scene deterministically.");
        Require(!report.MaximumSceneExecuted &&
            report.Decision ==
                "ready_for_locked_document_range_v4_profile_v2_maximum_scene",
            "The generated entry was misreported as the formal maximum-Scene attempt.");
        var planning = report.Planning ?? throw new InvalidOperationException(
            "The generated entry produced no planning receipt.");
        var session = report.Session ?? throw new InvalidOperationException(
            "The generated entry produced no session receipt.");
        Require(planning.FinalRangeCount is >= 4 and <= 6 &&
            session.Success && session.Admission.StartedParserCount == planning.FinalRangeCount &&
            session.Admission.UniqueWorkerThreadCount == planning.FinalRangeCount &&
            session.Admission.MaximumConcurrentParserLanes == planning.FinalRangeCount,
            "The generated entry did not preserve one independent Parser lane per range.");
        Require(session.ReadAccounting.ParserRangeLogicalBytes == evidence.SelectedEntry.Source.Bytes &&
            session.Integrity.LogicalBytesRead == evidence.SelectedEntry.Source.Bytes &&
            string.Equals(
                session.Integrity.Sha256,
                evidence.SelectedEntry.Source.Sha256,
                StringComparison.Ordinal),
            "The generated entry did not preserve complete locked source coverage.");
        Require(HashFile(evidence.SelectedPath) == sourceBefore &&
            HashFile(evidence.SelectedPath + ".meta") == metaBefore,
            "The v4 real-sample entry modified its generated source or meta.");
        Require((lockedMarkerBefore == null && !File.Exists(lockedMarker)) ||
            (lockedMarkerBefore != null && File.Exists(lockedMarker) &&
                HashFile(lockedMarker) == lockedMarkerBefore),
            "The generated contract changed the formal maximum-Scene attempt marker.");
        Require((historicalMarkerBefore == null && !File.Exists(historicalMarker)) ||
            (historicalMarkerBefore != null && File.Exists(historicalMarker) &&
                HashFile(historicalMarker) == historicalMarkerBefore),
            "The generated contract changed the historical v1 attempt marker.");
    }

    private async Task BelowThresholdManifestAsync()
    {
        var evidence = CreateEvidence(
            "below_threshold",
            includeEligible: false,
            includeLargest: false);
        var exception = await RequireThrowsAsync<InvalidOperationException>(() =>
            new DocumentRangeV4RealSampleRunner().RunAsync(
                evidence.Options,
                activeProfile,
                DocumentRangeV4RealSamplePolicy.Synthetic()));
        Require(exception.Message.Contains("no Scene eligible", StringComparison.Ordinal),
            "A below-threshold manifest failed for the wrong admission reason.");
    }

    private async Task VerificationDriftAsync()
    {
        var evidence = CreateEvidence(
            "verification_drift",
            includeEligible: true,
            includeLargest: false);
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
            new DocumentRangeV4RealSampleRunner().RunAsync(
                evidence.Options,
                activeProfile,
                DocumentRangeV4RealSamplePolicy.Synthetic()));
        Require(exception.Message.Contains("independent verification", StringComparison.Ordinal),
            "Verification drift failed after rather than before attempt admission.");
    }

    private async Task SourceDigestDriftAsync()
    {
        const string fixture = "source_digest_drift";
        var evidence = CreateEvidence(fixture, includeEligible: true, includeLargest: false);
        var bytes = File.ReadAllBytes(evidence.SelectedPath);
        var marker = Array.IndexOf(bytes, (byte)'x');
        Require(marker > 0, "The source-drift fixture has no generated payload byte.");
        bytes[marker] = (byte)'y';
        File.WriteAllBytes(evidence.SelectedPath, bytes);
        File.SetLastWriteTimeUtc(
            evidence.SelectedPath,
            evidence.SelectedEntry.Source.LastWriteUtc.UtcDateTime);
        var sourceBefore = HashFile(evidence.SelectedPath);
        var metaBefore = HashFile(evidence.SelectedPath + ".meta");
        Require(sourceBefore != evidence.SelectedEntry.Source.Sha256,
            "The source-drift fixture did not change its locked digest.");
        var policy = DocumentRangeV4RealSamplePolicy.Synthetic();
        var report = await new DocumentRangeV4RealSampleRunner().RunAsync(
            evidence.Options,
            activeProfile,
            policy);
        Observe(fixture, report, evidence, sourceBefore, metaBefore, policy);

        Require(report.Status == "failed" && report.Session is
        {
            Success: false,
            ErrorCode: DocumentRangeV4IntegrityReductionCodes.LockedSourceDigestMismatch,
            CommittedFactCount: 0,
            CommittedDiagnosticCount: 0,
            Admission.TerminalOwnership.Balanced: true,
            Admission.TerminalOwnership.TotalOutstanding: 0
        }, "Locked source digest drift did not fail closed with zero commit.");
        Require(report.Decision ==
                "reject_document_range_v4_profile_v2_generated_entry_contract" &&
            report.GateFailures.Contains("session_success", StringComparer.Ordinal),
            "Locked source digest drift did not reach the reviewed failure decision.");
        Require(HashFile(evidence.SelectedPath) == sourceBefore &&
            HashFile(evidence.SelectedPath + ".meta") == metaBefore,
            "The failed v4 entry further modified its generated source or meta.");
    }

    private Task AttemptMarkerAsync()
    {
        var runId = NextRunId();
        var policy = DocumentRangeV4RealSamplePolicy.Synthetic(
            "representative-scene-entry-contract-guard-" + runId);
        var layout = DocumentRangeV4RealSampleLayout.Create(
            outputProjectRoot,
            runId,
            policy,
            activeProfile);
        var marker = new DocumentRangeV4RealSampleAttemptMarker(
            "unity-yaml-document-range-v4-locked-attempt-v2",
            runId,
            DateTimeOffset.UtcNow,
            activeProfile.Profile.ProfileId,
            activeProfile.Profile.ProfileVersion,
            activeProfile.ConfigurationHash,
            activeProfile.ProfileEpoch,
            new string('1', 64),
            new string('2', 64),
            new string('3', 64),
            "Assets/GeneratedScene.unity",
            activeProfile.Profile.ProviderProfiles.Single()
                .ParallelActivationThresholdBytes);
        layout.ClaimLockedAttempt(marker);
        Require(File.Exists(layout.AttemptMarkerPath),
            "The v4 one-attempt guard did not create its owned marker.");
        var parsed = JsonSerializer.Deserialize<DocumentRangeV4RealSampleAttemptMarker>(
            File.ReadAllBytes(layout.AttemptMarkerPath),
            RealSampleAdjudicationReportWriter.JsonOptions);
        Require(parsed != null &&
            parsed.Schema == "unity-yaml-document-range-v4-locked-attempt-v2" &&
            parsed.ConfigurationHash == activeProfile.ConfigurationHash &&
            parsed.ProfileId == activeProfile.Profile.ProfileId,
            "The v4 attempt marker is not bound to the locked profile.");
        RequireThrows<InvalidOperationException>(
            () => layout.ClaimLockedAttempt(marker),
            "The v4 one-attempt guard allowed a second claim.");
        return Task.CompletedTask;
    }

    private SyntheticEvidence CreateEvidence(
        string fixture,
        bool includeEligible,
        bool includeLargest)
    {
        var root = Path.Combine(corpusRoot, "fixtures", fixture);
        var sourceProjectRoot = Path.Combine(root, "generic-source-project");
        Directory.CreateDirectory(Path.Combine(sourceProjectRoot, "Assets"));
        Directory.CreateDirectory(Path.Combine(sourceProjectRoot, "Packages"));
        Directory.CreateDirectory(Path.Combine(sourceProjectRoot, "ProjectSettings"));
        var threshold = activeProfile.Profile.ProviderProfiles.Single()
            .ParallelActivationThresholdBytes;
        var target = activeProfile.Profile.TargetRangeBytes;
        var entries = new List<ParserSelectionManifestEntry>
        {
            CreateSceneEntry(sourceProjectRoot, fixture + "-small", 1024L * 1024)
        };
        entries.Add(CreateSceneEntry(
            sourceProjectRoot,
            fixture + "-primary",
            includeEligible ? threshold : Math.Max(1024L * 1024, threshold / 8)));
        if (includeLargest)
        {
            entries.Add(CreateSceneEntry(
                sourceProjectRoot,
                fixture + "-largest",
                checked(threshold + target * 2)));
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
        WriteJson(
            verificationPath,
            new ParserSelectionVerification(
                "parser-selection-real-sample-verification-v1",
                runId,
                manifestSha256,
                entries.Count,
                entries.Count,
                MismatchCount: 0,
                Passed: true));
        WriteJson(
            addendumPath,
            new ComparisonAddendum(
                "unity-yaml-provider-comparison-addendum-v1",
                runId,
                DateTimeOffset.UtcNow,
                projectName,
                new string('a', 64),
                "generic-historical-report-v1",
                new string('b', 64),
                HistoricalUniqueSourceCount: 1,
                ToPair(entries[0]),
                new[]
                {
                    new LockedComparisonSample(
                        ToPair(entries[1]),
                        ReferenceRelation.SerializedReference,
                        ExpectedTargetFileId: null,
                        HistoricalLine: 1,
                        HistoricalColumn: 1)
                },
                "captured_stable_pair_pending_independent_adjudication",
                "Generated comparison evidence for the document-range v4 entry contract."));

        var selected = entries
            .Where(value => value.Source.Bytes >= threshold)
            .OrderByDescending(value => value.Source.Bytes)
            .ThenBy(value => value.LogicalPath, StringComparer.Ordinal)
            .FirstOrDefault() ?? entries.OrderByDescending(value => value.Source.Bytes).First();
        return new SyntheticEvidence(
            new DocumentRangeV4RealSampleOptions(
                sourceProjectRoot,
                outputProjectRoot,
                runId,
                manifestPath,
                verificationPath,
                addendumPath,
                profilePath),
            selected,
            RealSampleAdjudicationRunner.ResolveSourcePath(
                sourceProjectRoot,
                selected.LogicalPath),
            entries.Count);
    }

    private static ParserSelectionManifestEntry CreateSceneEntry(
        string projectRoot,
        string variant,
        long sourceBytes)
    {
        var generated = DocumentRangeV4CalibrationGeneratedData.Create(
            Path.Combine(projectRoot, "Assets"),
            new DocumentRangeV4CalibrationWorkload(
                "real-sample-entry-contract",
                variant,
                sourceBytes,
                new[] { 128 * 1024 },
                ExternalReferencesPerDocument: 1,
                DiagnosticsPerDocument: 0,
                WorkerSkewMilliseconds: 0,
                SizeGrid: false,
                Specialized: false,
                BaselineFirst: true));
        var logicalPath = Path.GetRelativePath(projectRoot, generated.SourcePath)
            .Replace(Path.DirectorySeparatorChar, '/');
        return new ParserSelectionManifestEntry(
            logicalPath,
            ".unity",
            "unity_yaml_scene",
            DocumentRangeV4CalibrationGeneratedData.SourceGuid,
            LockFile(generated.SourcePath),
            LockFile(generated.MetaPath));
    }

    private void Observe(
        string fixture,
        DocumentRangeV4RealSampleReport report,
        SyntheticEvidence evidence,
        string sourceBefore,
        string metaBefore,
        DocumentRangeV4RealSamplePolicy policy)
    {
        var reportRunRoot = Path.Combine(
            outputProjectRoot,
            "Library",
            "ResDB",
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            policy.ReportSegment,
            "runs",
            evidence.Options.RunId);
        var spillCount = Directory.Exists(reportRunRoot)
            ? Directory.EnumerateFiles(reportRunRoot, "*.bin", SearchOption.AllDirectories).Count()
            : 0;
        var session = report.Session;
        attempts.Add(new DocumentRangeV4RealSampleContractObservation(
            fixture,
            report.Status,
            report.Decision,
            report.LogicalPath,
            report.MaximumSceneExecuted,
            report.Planning?.FinalRangeCount ?? 0,
            session?.Admission.StartedParserCount ?? 0,
            session?.Admission.MaximumConcurrentParserLanes ?? 0,
            session?.CommittedFactCount ?? 0,
            session?.ErrorCode,
            session?.Admission.TerminalOwnership.Balanced ?? false,
            session?.Admission.TerminalOwnership.TotalOutstanding ?? 0,
            HashFile(evidence.SelectedPath) == sourceBefore,
            HashFile(evidence.SelectedPath + ".meta") == metaBefore,
            spillCount,
            report.GateFailures));
        Require(spillCount == 0, "A v4 real-sample entry retained a spill file.");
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

    private string FormalAttemptMarkerPath()
    {
        return Path.Combine(
            outputProjectRoot,
            "Library",
            "ResDB",
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "representative-scene",
            DocumentRangeV4RealSampleLayout.LockedAttemptFileName(activeProfile));
    }

    private string HistoricalAttemptMarkerPath()
    {
        return Path.Combine(
            outputProjectRoot,
            "Library",
            "ResDB",
            "reports",
            "unity-yaml-provider-v1",
            "document-range-v4",
            "representative-scene",
            "locked-attempt.json");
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
        return DocumentRangeV4CalibrationGeneratedData.HashFile(path);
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
        DocumentRangeV4RealSampleOptions Options,
        ParserSelectionManifestEntry SelectedEntry,
        string SelectedPath,
        int EntryCount)
    {
        public string SelectedLogicalPath => SelectedEntry.LogicalPath;
    }
}
