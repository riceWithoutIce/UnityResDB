using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;

namespace Rice.UnityResDB.ProjectService;

internal static class RepresentativeProjectEntryContractTests
{
    private const long MiB = 1024L * 1024L;
    private const long GiB = 1024L * MiB;

    private static readonly (string Name, Action<TestContext> Run)[] Fixtures =
    {
        ("representative_entry_ready_result_is_sanitized", ReadyResultIsSanitized),
        ("representative_entry_rejects_unknown_and_duplicate_json", RejectUnknownAndDuplicateJson),
        ("representative_entry_rejects_identity_drift", RejectIdentityDrift),
        ("representative_entry_rejects_aggregate_tampering", RejectAggregateTampering),
        ("representative_entry_rejects_estimated_lane_33", RejectEstimatedLaneThirtyThree),
        ("representative_entry_reports_worker_capacity_pressure", ReportWorkerCapacityPressure),
        ("representative_entry_reports_memory_and_disk_pressure", ReportMemoryAndDiskPressure),
        ("representative_entry_rejects_stale_capture", RejectStaleCapture),
        ("representative_entry_requires_explicit_authorization", RequireExplicitAuthorization),
        ("representative_entry_requires_rollback_and_zero_ownership", RequireRollbackAndZeroOwnership),
        ("representative_entry_cli_propagates_ready_and_blocked", CliPropagatesReadyAndBlocked),
        ("representative_entry_confines_evidence_and_result_paths", ConfineEvidenceAndResultPaths)
    };

    public static IReadOnlyList<ContractFixtureResult> Run(ProjectServicePaths paths)
    {
        var context = new TestContext(paths);
        return Fixtures
            .Select(value => RunOne(context, value.Name, value.Run))
            .ToArray();
    }

    private static ContractFixtureResult RunOne(
        TestContext context,
        string name,
        Action<TestContext> run)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            run(context);
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                Passed: true,
                ToMicroseconds(stopwatch.ElapsedTicks),
                Difference: null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                Passed: false,
                ToMicroseconds(stopwatch.ElapsedTicks),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void ReadyResultIsSanitized(TestContext context)
    {
        var evidence = context.CreateReadyEvidence();
        var caseRoot = context.CreateCaseRoot("ready");
        var evidencePath = Path.Combine(caseRoot, "entry.json");
        var reportPath = Path.Combine(caseRoot, "result.json");
        context.WriteEvidence(evidencePath, evidence);

        var result = RepresentativeProjectEntryHarness.Run(
            context.ProjectRoot,
            evidencePath,
            reportPath,
            context.Now);
        Require(result.Ready && result.Decision ==
            RepresentativeProjectEntryHarness.ReadyDecision,
            "Valid representative entry did not pass.");
        Require(result.ReasonCodes.Count == 0 &&
            result.Checks.All(value => value.Status == "pass"),
            "Ready representative entry retained a failed check.");

        var report = File.ReadAllText(reportPath, Encoding.UTF8);
        Require(!report.Contains(context.ProjectRoot, StringComparison.OrdinalIgnoreCase),
            "Representative result leaked the project path.");
        Require(!report.Contains(evidence.Identity.LockedProjectIdentitySha256,
                StringComparison.Ordinal),
            "Representative result leaked the project identity hash.");
        Require(!report.Contains(evidence.Dataset.DatasetId, StringComparison.Ordinal),
            "Representative result leaked the dataset identity.");
        Require(!report.Contains(evidence.Authorization.AuthorizationId,
                StringComparison.Ordinal),
            "Representative result leaked the authorization identity.");
        Require(report.EndsWith("\n", StringComparison.Ordinal),
            "Representative result did not end in one LF.");
    }

    private static void RejectUnknownAndDuplicateJson(TestContext context)
    {
        var evidence = context.CreateReadyEvidence();
        var serialized = RepresentativeProjectEntryHarness.SerializeEvidence(evidence);
        var root = JsonNode.Parse(serialized)?.AsObject() ?? throw new InvalidDataException(
            "Representative entry fixture JSON was invalid.");
        root["unexpected"] = true;
        var unknown = RepresentativeProjectEntryHarness.Evaluate(
            Encoding.UTF8.GetBytes(root.ToJsonString()),
            context.Now);
        RequireBlocked(unknown, "entry_evidence_invalid");

        const string duplicate =
            "{\"contract_id\":\"resdb-representative-project-entry/v1\"," +
            "\"contract_id\":\"resdb-representative-project-entry/v1\"}";
        var duplicateResult = RepresentativeProjectEntryHarness.Evaluate(
            Encoding.UTF8.GetBytes(duplicate),
            context.Now);
        RequireBlocked(duplicateResult, "entry_evidence_invalid");

        var nullRoot = JsonNode.Parse(serialized)?.AsObject() ??
            throw new InvalidDataException("Representative entry fixture JSON was invalid.");
        nullRoot["identity"] = null;
        var nullResult = RepresentativeProjectEntryHarness.Evaluate(
            Encoding.UTF8.GetBytes(nullRoot.ToJsonString()),
            context.Now);
        RequireBlocked(nullResult, "entry_evidence_invalid");
    }

    private static void RejectIdentityDrift(TestContext context)
    {
        var evidence = context.CreateReadyEvidence();
        evidence = evidence with
        {
            Identity = evidence.Identity with
            {
                ObservedRuntimeManifestSha256 = new string('9', 64)
            }
        };
        RequireBlocked(context.Evaluate(evidence), "identity_drift");
    }

    private static void RejectAggregateTampering(TestContext context)
    {
        var evidence = context.CreateReadyEvidence();
        var first = evidence.Dataset.ProviderBuckets[0];
        var buckets = evidence.Dataset.ProviderBuckets.ToArray();
        buckets[0] = first with { MetaBytes = first.MetaBytes + 1 };
        evidence = evidence with
        {
            Dataset = evidence.Dataset with
            {
                MetaBytes = evidence.Dataset.MetaBytes + 1,
                ProviderBuckets = buckets
            }
        };
        RequireBlocked(context.Evaluate(evidence), "dataset_lock_mismatch");
    }

    private static void RejectEstimatedLaneThirtyThree(TestContext context)
    {
        var evidence = context.CreateReadyEvidence();
        var largeSourceBytes = 33L * 64L * MiB;
        evidence = context.WithLargeSource(
            evidence,
            largeSourceBytes,
            targetRangeBytes: 64L * MiB,
            estimatedLaneCount: 33);
        var result = context.Evaluate(evidence);
        RequireBlocked(result, "parallel_capacity_exceeded");
        Require(!result.ReasonCodes.Contains(
                "worker_source_capacity_exceeded",
                StringComparer.Ordinal),
            "Lane-capacity fixture also exceeded the independent source limit.");
    }

    private static void ReportWorkerCapacityPressure(TestContext context)
    {
        var evidence = context.CreateReadyEvidence();
        var profile = evidence.ExecutionProfile with
        {
            MaximumInputBytes = 4L * GiB,
            MaximumSourceBytes = 256L * MiB,
            MaximumCandidateDatabaseBytes = 1L * GiB
        };
        evidence = context.RelockExecution(evidence with { ExecutionProfile = profile });
        var result = context.Evaluate(evidence);
        RequireBlocked(result, "worker_input_capacity_exceeded");
        Require(result.ReasonCodes.Contains(
                "worker_source_capacity_exceeded",
                StringComparer.Ordinal),
            "Largest-source capacity pressure was not retained.");
        Require(result.ReasonCodes.Contains(
                "candidate_database_capacity_exceeded",
                StringComparer.Ordinal),
            "Candidate database pressure was not retained.");
    }

    private static void ReportMemoryAndDiskPressure(TestContext context)
    {
        var evidence = context.CreateReadyEvidence();
        evidence = evidence with
        {
            Resources = new RepresentativeEntryResources(
                new RepresentativeEntryHeadroom(
                    ObservedAvailableBytes: 2L * GiB,
                    RequiredAvailableBytes: 3L * GiB,
                    RemainingHeadroomBytes: 0),
                new RepresentativeEntryHeadroom(
                    ObservedAvailableBytes: 2L * GiB,
                    RequiredAvailableBytes: 3L * GiB,
                    RemainingHeadroomBytes: 0))
        };
        var result = context.Evaluate(evidence);
        RequireBlocked(result, "memory_headroom_insufficient");
        Require(result.ReasonCodes.Contains(
                "disk_headroom_insufficient",
                StringComparer.Ordinal),
            "Disk headroom pressure was not retained.");
    }

    private static void RejectStaleCapture(TestContext context)
    {
        var evidence = context.CreateReadyEvidence() with
        {
            CapturedUtc = FormatUtc(context.Now.AddMinutes(-20)),
            ExpiresUtc = FormatUtc(context.Now.AddMinutes(-5))
        };
        RequireBlocked(context.Evaluate(evidence), "entry_evidence_stale");
    }

    private static void RequireExplicitAuthorization(TestContext context)
    {
        var evidence = context.CreateReadyEvidence() with
        {
            Authorization = new RepresentativeEntryAuthorization(
                Status: "pending",
                Stage: "stage_4_canary",
                AuthorizationId: string.Empty,
                AuthorizedUtc: string.Empty,
                ExpiresUtc: string.Empty,
                SingleRun: true,
                LargeSourceReadAuthorized: false,
                FullBuildAuthorized: false)
        };
        RequireBlocked(context.Evaluate(evidence), "stage_4_authorization_missing");
    }

    private static void RequireRollbackAndZeroOwnership(TestContext context)
    {
        var evidence = context.CreateReadyEvidence();
        evidence = evidence with
        {
            Safety = evidence.Safety with
            {
                ProtectedInputsUnchanged = false,
                ActiveWorkerCount = 1
            }
        };
        var result = context.Evaluate(evidence);
        RequireBlocked(result, "rollback_baseline_invalid");
        Require(result.ReasonCodes.Contains(
                "outstanding_resources_detected",
                StringComparer.Ordinal),
            "Outstanding Worker ownership was not retained.");
    }

    private static void CliPropagatesReadyAndBlocked(TestContext context)
    {
        var now = DateTimeOffset.UtcNow;
        var ready = context.CreateReadyEvidence() with
        {
            CapturedUtc = FormatUtc(now.AddMinutes(-1)),
            ExpiresUtc = FormatUtc(now.AddMinutes(10)),
            Authorization = context.CreateReadyEvidence().Authorization with
            {
                AuthorizedUtc = FormatUtc(now.AddMinutes(-1)),
                ExpiresUtc = FormatUtc(now.AddMinutes(10))
            }
        };
        var blocked = ready with
        {
            Authorization = new RepresentativeEntryAuthorization(
                Status: "pending",
                Stage: "stage_4_canary",
                AuthorizationId: string.Empty,
                AuthorizedUtc: string.Empty,
                ExpiresUtc: string.Empty,
                SingleRun: true,
                LargeSourceReadAuthorized: false,
                FullBuildAuthorized: false)
        };

        var readyRoot = context.CreateCaseRoot("cli-ready");
        var blockedRoot = context.CreateCaseRoot("cli-blocked");
        var readyEvidence = Path.Combine(readyRoot, "entry.json");
        var readyReport = Path.Combine(readyRoot, "result.json");
        var blockedEvidence = Path.Combine(blockedRoot, "entry.json");
        var blockedReport = Path.Combine(blockedRoot, "result.json");
        context.WriteEvidence(readyEvidence, ready);
        context.WriteEvidence(blockedEvidence, blocked);

        var originalOutput = Console.Out;
        var originalError = Console.Error;
        using var output = new StringWriter();
        using var error = new StringWriter();
        int readyExit;
        int blockedExit;
        try
        {
            Console.SetOut(output);
            Console.SetError(error);
            readyExit = RepresentativeProjectCommandDispatcher.Run(
                RepresentativeProjectCommandDispatcher.PreflightCommand,
                new[]
                {
                    "--project-root", context.ProjectRoot,
                    "--evidence", readyEvidence,
                    "--report", readyReport
                });
            blockedExit = RepresentativeProjectCommandDispatcher.Run(
                RepresentativeProjectCommandDispatcher.PreflightCommand,
                new[]
                {
                    "--project-root", context.ProjectRoot,
                    "--evidence", blockedEvidence,
                    "--report", blockedReport
                });
        }
        finally
        {
            Console.SetOut(originalOutput);
            Console.SetError(originalError);
        }

        var consoleOutput = output.ToString();
        Require(readyExit == 0 && blockedExit == 2 && error.ToString().Length == 0 &&
            File.Exists(readyReport) && File.Exists(blockedReport),
            "The shared preflight CLI did not propagate ready and blocked exit codes.");
        Require(!consoleOutput.Contains(context.ProjectRoot, StringComparison.OrdinalIgnoreCase),
            "The shared preflight CLI disclosed its generated project path.");
    }

    private static void ConfineEvidenceAndResultPaths(TestContext context)
    {
        var evidence = context.CreateReadyEvidence();
        var outside = Path.Combine(context.Paths.RunRoot, "representative-entry.json");
        File.WriteAllText(
            outside,
            RepresentativeProjectEntryHarness.SerializeEvidence(evidence),
            new UTF8Encoding(false));
        var report = Path.Combine(context.CreateCaseRoot("containment"), "result.json");
        try
        {
            RepresentativeProjectEntryHarness.Run(
                context.ProjectRoot,
                outside,
                report,
                context.Now);
            throw new InvalidDataException(
                "Representative preflight accepted evidence outside its report root.");
        }
        catch (ProjectServiceContractException exception) when (
            exception.Code == "representative_entry_path_outside_report_root")
        {
        }
    }

    private static void RequireBlocked(
        RepresentativeProjectEntryResult result,
        string reason)
    {
        Require(!result.Ready && result.Decision ==
            RepresentativeProjectEntryHarness.BlockedDecision,
            "Representative entry failure did not remain blocked.");
        Require(result.ReasonCodes.Contains(reason, StringComparer.Ordinal),
            $"Representative entry result omitted reason '{reason}'.");
    }

    private static long ToMicroseconds(long ticks) =>
        checked(ticks * 1_000_000L / Stopwatch.Frequency);

    private static string FormatUtc(DateTimeOffset value) =>
        value.ToUniversalTime().ToString(
            "yyyy-MM-dd'T'HH:mm:ss'Z'",
            System.Globalization.CultureInfo.InvariantCulture);

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidDataException(message);
        }
    }

    private sealed class TestContext
    {
        private const string ProjectIdentity =
            "1111111111111111111111111111111111111111111111111111111111111111";
        private const string CheckoutIdentity =
            "2222222222222222222222222222222222222222222222222222222222222222";
        private const string RuntimeIdentity =
            "3333333333333333333333333333333333333333333333333333333333333333";
        private const string SettingsIdentity =
            "4444444444444444444444444444444444444444444444444444444444444444";
        private const string EffectiveProfileIdentity =
            "5555555555555555555555555555555555555555555555555555555555555555";

        private readonly string testRoot;

        public TestContext(ProjectServicePaths paths)
        {
            Paths = paths;
            ProjectRoot = paths.ProjectRoot;
            Now = new DateTimeOffset(2026, 8, 10, 4, 0, 0, TimeSpan.Zero);
            var entryPaths = new RepresentativeProjectEntryPaths(ProjectRoot);
            testRoot = Path.Combine(
                entryPaths.ReportRoot,
                "contract-tests",
                Path.GetFileName(paths.RunRoot));
            Directory.CreateDirectory(testRoot);
        }

        public ProjectServicePaths Paths { get; }

        public string ProjectRoot { get; }

        public DateTimeOffset Now { get; }

        public string CreateCaseRoot(string name)
        {
            var path = Path.Combine(testRoot, name);
            Directory.CreateDirectory(path);
            return path;
        }

        public RepresentativeProjectEntryResult Evaluate(
            RepresentativeProjectEntryEvidence evidence)
        {
            return RepresentativeProjectEntryHarness.Evaluate(
                Encoding.UTF8.GetBytes(
                    RepresentativeProjectEntryHarness.SerializeEvidence(evidence)),
                Now);
        }

        public void WriteEvidence(
            string path,
            RepresentativeProjectEntryEvidence evidence)
        {
            File.WriteAllText(
                path,
                RepresentativeProjectEntryHarness.SerializeEvidence(evidence),
                new UTF8Encoding(false));
        }

        public RepresentativeProjectEntryEvidence CreateReadyEvidence()
        {
            var totalSourceBytes = 8L * GiB;
            var totalMetaBytes = 64L * MiB;
            var largeSourceBytes = 512L * MiB;
            var smallSceneBytes = 16L * MiB;
            var sceneSourceBytes = largeSourceBytes + smallSceneBytes;
            var sceneMetaBytes = 4096L;
            var dataset = new RepresentativeEntryDataset(
                DatasetId: "22222222-2222-4222-8222-222222222222",
                ManifestSha256:
                    "6666666666666666666666666666666666666666666666666666666666666666",
                AggregateLockSha256: new string('0', 64),
                ResourceCount: 100_000,
                SourceBytes: totalSourceBytes,
                MetaBytes: totalMetaBytes,
                LargestSourceBytes: largeSourceBytes,
                EstimatedCandidateDatabaseBytes: 2L * GiB,
                ProviderBuckets: new[]
                {
                    new RepresentativeEntryProviderBucket(
                        "unity_yaml_v1",
                        "scene",
                        FileCount: 2,
                        SourceBytes: sceneSourceBytes,
                        MetaBytes: sceneMetaBytes,
                        LargestSourceBytes: largeSourceBytes),
                    new RepresentativeEntryProviderBucket(
                        "opaque_identity_v1",
                        "opaque",
                        FileCount: 99_998,
                        SourceBytes: totalSourceBytes - sceneSourceBytes,
                        MetaBytes: totalMetaBytes - sceneMetaBytes,
                        LargestSourceBytes: 4L * MiB)
                });
            var execution = new RepresentativeEntryExecutionProfile(
                ProfileId: "representative-entry-v1",
                ProfileVersion: 1,
                LockedConfigurationSha256: new string('0', 64),
                ObservedConfigurationSha256: new string('0', 64),
                OrdinaryParserConcurrency: 2,
                MaximumOpenAttempts: 4,
                MaximumInputBytes: 16L * GiB,
                MaximumSourceBytes: 4L * GiB,
                MaximumWorkingSetBytes: 2L * GiB,
                MinimumAvailableMemoryBytes: 1L * GiB,
                MaximumCandidateDatabaseBytes: 4L * GiB,
                MaximumSessionSpillBytes: 1L * GiB,
                MinimumLaunchDiskBytes: 8L * GiB,
                MinimumRuntimeDiskBytes: 4L * GiB,
                MaximumWorkerCpuMillicores: 6000,
                CpuSampleWindowMilliseconds: 30_000,
                FullBuildTargetMilliseconds: 300_000,
                MaximumElapsedMilliseconds: 330_000,
                OrdinaryYamlFileTimeoutMilliseconds: 0,
                DocumentRangeDeadlineMilliseconds: 300_000,
                CancellationGraceMilliseconds: 5_000);
            var evidence = new RepresentativeProjectEntryEvidence(
                RepresentativeProjectEntryHarness.ContractId,
                SchemaVersion: 1,
                EntryId: "11111111-1111-4111-8111-111111111111",
                CapturedUtc: FormatUtc(Now.AddMinutes(-1)),
                ExpiresUtc: FormatUtc(Now.AddMinutes(10)),
                Identity: new RepresentativeEntryIdentity(
                    ProjectIdentity,
                    ProjectIdentity,
                    CheckoutIdentity,
                    CheckoutIdentity,
                    LockedProductCommit: new string('a', 40),
                    ObservedProductCommit: new string('a', 40),
                    PackageVersion: "0.3.0-preview.1",
                    RuntimeVersion: "0.3.0-preview.1",
                    RuntimeIdentity,
                    RuntimeIdentity,
                    WorkerRequestSchema: "resdb-index-worker-request-v3",
                    SettingsSchema:
                        "unity-yaml-document-range-v4-user-settings-schema/v1",
                    SettingsIdentity,
                    SettingsIdentity,
                    LockedSettingsProfileEpoch: 7,
                    ObservedSettingsProfileEpoch: 7,
                    EffectiveProfileIdentity,
                    EffectiveProfileIdentity,
                    SettingsDeadlineMilliseconds: 300_000),
                dataset,
                Routing: new RepresentativeEntryRouting(
                    Mode: "automatic",
                    ParallelActivationThresholdBytes: 256L * MiB,
                    TargetRangeBytes: 128L * MiB,
                    HardLaneLimit: 32,
                    WorkerCountUserConfigurable: false,
                    ParserCountUserConfigurable: false,
                    FallbackAllowed: false,
                    ProviderCapableFileCount: 2,
                    AutomaticAdmissionCandidateCount: 1,
                    OrdinaryRouteFileCount: 99_999,
                    MaximumEstimatedLaneCount: 4,
                    EstimatedCapacityExceededFileCount: 0,
                    LaneEstimateBuckets: new[]
                    {
                        new RepresentativeEntryLaneEstimateBucket(
                            EstimatedLaneCount: 4,
                            FileCount: 1,
                            SourceBytes: largeSourceBytes,
                            LargestSourceBytes: largeSourceBytes)
                    }),
                execution,
                Resources: new RepresentativeEntryResources(
                    new RepresentativeEntryHeadroom(
                        ObservedAvailableBytes: 16L * GiB,
                        RequiredAvailableBytes: 8L * GiB,
                        RemainingHeadroomBytes: 8L * GiB),
                    new RepresentativeEntryHeadroom(
                        ObservedAvailableBytes: 64L * GiB,
                        RequiredAvailableBytes: 16L * GiB,
                        RemainingHeadroomBytes: 48L * GiB)),
                Safety: new RepresentativeEntrySafety(
                    SourceAccess: "read_only",
                    ProtectedInputsUnchanged: true,
                    RollbackContractVerified: true,
                    ActiveStatePreservedOnFailure: true,
                    ActiveGenerationState: "valid_complete",
                    QueryFreshness: "fresh",
                    QueryCanTriggerBuild: false,
                    QueryWaitsForBuild: false,
                    EditorState: "ready_idle",
                    ServiceState: "idle",
                    ActiveWorkerCount: 0,
                    ActiveParserCount: 0,
                    OwnedSourceHandleCount: 0,
                    OwnedStagingEntryCount: 0),
                Authorization: new RepresentativeEntryAuthorization(
                    Status: "approved",
                    Stage: "stage_4_canary",
                    AuthorizationId: "33333333-3333-4333-8333-333333333333",
                    AuthorizedUtc: FormatUtc(Now.AddSeconds(-30)),
                    ExpiresUtc: FormatUtc(Now.AddMinutes(10)),
                    SingleRun: true,
                    LargeSourceReadAuthorized: true,
                    FullBuildAuthorized: true));
            evidence = RelockExecution(evidence);
            return RelockDataset(evidence);
        }

        public RepresentativeProjectEntryEvidence RelockExecution(
            RepresentativeProjectEntryEvidence evidence)
        {
            var profile = evidence.ExecutionProfile with
            {
                LockedConfigurationSha256 = new string('0', 64),
                ObservedConfigurationSha256 = new string('0', 64)
            };
            var hash = RepresentativeProjectEntryHarness.ComputeExecutionProfileHash(profile);
            return evidence with
            {
                ExecutionProfile = profile with
                {
                    LockedConfigurationSha256 = hash,
                    ObservedConfigurationSha256 = hash
                }
            };
        }

        public RepresentativeProjectEntryEvidence WithLargeSource(
            RepresentativeProjectEntryEvidence evidence,
            long largeSourceBytes,
            long targetRangeBytes,
            int estimatedLaneCount)
        {
            var smallSceneBytes = 16L * MiB;
            var sceneSourceBytes = checked(largeSourceBytes + smallSceneBytes);
            var buckets = evidence.Dataset.ProviderBuckets.ToArray();
            buckets[0] = buckets[0] with
            {
                SourceBytes = sceneSourceBytes,
                LargestSourceBytes = largeSourceBytes
            };
            buckets[1] = buckets[1] with
            {
                SourceBytes = checked(evidence.Dataset.SourceBytes - sceneSourceBytes)
            };
            evidence = evidence with
            {
                Dataset = evidence.Dataset with
                {
                    LargestSourceBytes = largeSourceBytes,
                    ProviderBuckets = buckets
                },
                Routing = evidence.Routing with
                {
                    TargetRangeBytes = targetRangeBytes,
                    MaximumEstimatedLaneCount = estimatedLaneCount,
                    EstimatedCapacityExceededFileCount =
                        estimatedLaneCount > 32 ? 1 : 0,
                    LaneEstimateBuckets = new[]
                    {
                        new RepresentativeEntryLaneEstimateBucket(
                            estimatedLaneCount,
                            FileCount: 1,
                            SourceBytes: largeSourceBytes,
                            LargestSourceBytes: largeSourceBytes)
                    }
                }
            };
            return RelockDataset(evidence);
        }

        private static RepresentativeProjectEntryEvidence RelockDataset(
            RepresentativeProjectEntryEvidence evidence)
        {
            evidence = evidence with
            {
                Dataset = evidence.Dataset with
                {
                    AggregateLockSha256 = new string('0', 64)
                }
            };
            var hash = RepresentativeProjectEntryHarness.ComputeDatasetAggregateLock(evidence);
            return evidence with
            {
                Dataset = evidence.Dataset with { AggregateLockSha256 = hash }
            };
        }
    }
}
