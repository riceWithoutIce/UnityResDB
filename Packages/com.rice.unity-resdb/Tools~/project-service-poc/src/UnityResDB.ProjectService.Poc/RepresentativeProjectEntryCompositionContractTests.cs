using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.ProjectService;

internal static class RepresentativeProjectEntryCompositionContractTests
{
    private const long MiB = 1024L * 1024L;
    private const long GiB = 1024L * MiB;
    private static readonly DateTimeOffset Now = new(
        2026,
        8,
        10,
        5,
        0,
        0,
        TimeSpan.Zero);

    public static IReadOnlyList<ContractFixtureResult> Run(ProjectServicePaths paths)
    {
        var context = new TestContext(paths);
        return new (string Name, Action<TestContext> Run)[]
        {
            ("representative_composition_projects_dataset_and_resources",
                ProjectsDatasetAndResources),
            ("representative_composition_retains_drift_and_capacity",
                RetainsDriftAndCapacity),
            ("representative_composition_rejects_request_and_dataset_tampering",
                RejectsRequestAndDatasetTampering),
            ("representative_composition_rejects_below_minimum_dataset",
                RejectsBelowMinimumDataset),
            ("representative_composition_confines_and_never_replaces",
                ConfinesAndNeverReplaces),
            ("representative_composition_cli_publishes_entry",
                CliPublishesEntry),
            ("representative_composition_observes_activated_execution_profile",
                ObservesActivatedExecutionProfile)
        }.Select(value => RunOne(context, value.Name, value.Run)).ToArray();
    }

    public static IReadOnlyList<ContractFixtureResult> RunCaptureReceiptFocused(
        ProjectServicePaths paths)
    {
        var context = new TestContext(paths);
        return new[]
        {
            RunOne(
                context,
                "representative_composition_requires_source_bound_capture_receipt",
                RequiresSourceBoundCaptureReceipt)
        };
    }

    private static void RequiresSourceBoundCaptureReceipt(TestContext context)
    {
        var missing = context.CreateSmallCapture("missing-capture-receipt");
        File.Delete(Path.Combine(missing.CaptureDirectory, "capture-result.json"));
        context.WriteRequest(missing, context.CreateReadyRequest(missing.ManifestSha256));
        var missingFailure = RequireThrows<ProjectServiceContractException>(() =>
            context.Compose(missing));
        Require(missingFailure.Code == "representative_capture_evidence_invalid",
            "Composition accepted a Dataset without terminal capture evidence.");

        var mismatch = context.CreateSmallCapture("mismatched-capture-receipt");
        var paths = new RepresentativeDatasetPaths(context.ProjectRoot, mismatch.DatasetDirectory);
        var store = new RepresentativeCaptureEvidenceStore(paths);
        var receipt = store.ReadResult();
        File.Delete(store.ResultPath);
        store.PublishResult(receipt with
        {
            Dataset = receipt.Dataset with { ManifestSha256 = new string('f', 64) }
        });
        context.WriteRequest(mismatch, context.CreateReadyRequest(mismatch.ManifestSha256));
        var mismatchFailure = RequireThrows<ProjectServiceContractException>(() =>
            context.Compose(mismatch));
        Require(mismatchFailure.Code == "representative_entry_capture_receipt_mismatch",
            "Composition accepted terminal capture evidence bound to another Manifest.");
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

    private static void ProjectsDatasetAndResources(TestContext context)
    {
        var capture = context.CreateLargeCapture("complete", 512L * MiB);
        var request = context.CreateReadyRequest(capture.ManifestSha256);
        context.WriteRequest(capture, request);
        using var sourceLock = new FileStream(
            context.SentinelSourcePath,
            FileMode.Open,
            FileAccess.ReadWrite,
            FileShare.None);
        var evidence = context.Compose(capture);
        Require(evidence.Dataset.ResourceCount == 100_000 &&
            evidence.Dataset.SourceBytes == capture.SourceBytes &&
            evidence.Dataset.ManifestSha256 == capture.ManifestSha256,
            "Composition changed the locked dataset aggregate.");
        Require(evidence.Routing.ProviderCapableFileCount == 2 &&
            evidence.Routing.AutomaticAdmissionCandidateCount == 1 &&
            evidence.Routing.OrdinaryRouteFileCount == 99_999 &&
            evidence.Routing.MaximumEstimatedLaneCount == 4 &&
            evidence.Routing.EstimatedCapacityExceededFileCount == 0,
            "Composition produced the wrong automatic routing projection.");
        var lane = evidence.Routing.LaneEstimateBuckets.Single();
        Require(lane.EstimatedLaneCount == 4 && lane.FileCount == 1 &&
            lane.SourceBytes == 512L * MiB && lane.LargestSourceBytes == 512L * MiB,
            "Composition produced the wrong size-derived lane bucket.");
        Require(evidence.ExecutionProfile.MaximumInputBytes == 4L * GiB &&
            evidence.ExecutionProfile.MaximumSourceBytes == 4L * GiB,
            "Composition did not retain the observed production Worker limits.");
        Require(evidence.Resources.Memory.RequiredAvailableBytes == 5L * GiB / 2 &&
            evidence.Resources.Memory.RemainingHeadroomBytes == 27L * GiB / 2 &&
            evidence.Resources.Disk.RequiredAvailableBytes == 3L * GiB &&
            evidence.Resources.Disk.RemainingHeadroomBytes == 61L * GiB,
            "Composition produced incorrect exact resource arithmetic.");
        Require(evidence.CapturedUtc == "2026-08-10T05:00:00Z" &&
            evidence.ExpiresUtc == "2026-08-10T05:15:00Z",
            "Composition refreshed or miscomputed the reviewed freshness interval.");
        Require(evidence.Identity.ObservedSettingsConfigurationSha256 ==
                context.Settings.SettingsConfigurationHash &&
            evidence.Identity.ObservedSettingsProfileEpoch ==
                context.Settings.SettingsProfileEpoch &&
            evidence.Identity.ObservedEffectiveProfileSha256 ==
                context.Settings.EffectiveProfileConfigurationHash,
            "Composition did not bind the production settings observation.");
        var bytes = File.ReadAllBytes(capture.EntryPath);
        var preflight = RepresentativeProjectEntryHarness.Evaluate(bytes, Now.AddMinutes(1));
        Require(preflight.Ready, "A complete generated entry did not pass preflight.");
        var output = Encoding.UTF8.GetString(bytes);
        Require(!output.Contains(context.ProjectRoot, StringComparison.OrdinalIgnoreCase) &&
            !output.Contains("Assets/", StringComparison.Ordinal) &&
            !output.Contains(context.Configuration.ProjectId, StringComparison.Ordinal),
            "Generated entry exposed a project path, logical path, or local project identity.");
        context.RequireNoComposerStaging(capture);
    }

    private static void ObservesActivatedExecutionProfile(TestContext context)
    {
        var activated = context.ActivateDevelopmentExecutionProfile();
        var registered = ProductionExecutionProfileRegistry.Package.Resolve(
            ProductionExecutionProfileRegistry.DevelopmentValidationProfileId,
            ProductionExecutionProfileRegistry.DevelopmentValidationProfileVersion);
        Require(activated == registered.CreateSnapshot(activationEpoch: 1),
            "The composition fixture did not activate the registered development tuple.");

        var capture = context.CreateLargeCapture("activated-profile", 512L * MiB);
        var request = context.CreateReadyRequest(capture.ManifestSha256, registered);
        context.WriteRequest(capture, request);
        var evidence = context.Compose(capture);
        var observed = evidence.ExecutionProfile;
        Require(observed.ProfileId == activated.ProfileId &&
            observed.ProfileVersion == activated.ProfileVersion &&
            observed.LockedConfigurationSha256 ==
                request.ExecutionProfile.LockedConfigurationSha256 &&
            observed.ObservedConfigurationSha256 == observed.LockedConfigurationSha256,
            "Composition did not retain one locked and observed development tuple.");
        Require(observed.MaximumInputBytes == 128L * GiB &&
            observed.MaximumSourceBytes == 4L * GiB &&
            observed.MaximumWorkingSetBytes == 2L * GiB &&
            observed.MaximumCandidateDatabaseBytes == 8L * GiB &&
            observed.FullBuildTargetMilliseconds == 30 * 60 * 1000 &&
            observed.MaximumElapsedMilliseconds == 2 * 60 * 60 * 1000,
            "Composition did not project the exact scoped development limits.");
        context.RequireNoComposerStaging(capture);
    }

    private static void RetainsDriftAndCapacity(TestContext context)
    {
        var baseCapture = context.CreateLargeCapture("drift-source", 512L * MiB);
        var driftCapture = context.CloneCapture(baseCapture, "drift");
        var driftRequest = context.CreateReadyRequest(driftCapture.ManifestSha256);
        driftRequest = driftRequest with
        {
            Identity = driftRequest.Identity with
            {
                LockedSettingsConfigurationSha256 = new string('e', 64),
                LockedSettingsProfileEpoch = checked(context.Settings.SettingsProfileEpoch + 1),
                LockedEffectiveProfileSha256 = new string('d', 64)
            },
            ExecutionProfile = context.CreateReviewedReplacementProfile()
        };
        context.WriteRequest(driftCapture, driftRequest);
        var driftEvidence = context.Compose(driftCapture);
        Require(driftEvidence.Identity.ObservedSettingsConfigurationSha256 ==
                context.Settings.SettingsConfigurationHash &&
            driftEvidence.Identity.LockedSettingsConfigurationSha256 == new string('e', 64),
            "Composition normalized a reviewed settings drift.");
        var driftResult = RepresentativeProjectEntryHarness.Evaluate(
            File.ReadAllBytes(driftCapture.EntryPath),
            Now.AddMinutes(1));
        Require(!driftResult.Ready &&
            driftResult.ReasonCodes.Contains("identity_drift", StringComparer.Ordinal) &&
            driftResult.ReasonCodes.Contains(
                "execution_profile_drift",
                StringComparer.Ordinal),
            "Preflight did not retain composed settings and execution drift.");

        var capacityCapture = context.CreateLargeCapture("capacity", 512L * MiB);
        var capacityRequest = context.CreateReadyRequest(capacityCapture.ManifestSha256) with
        {
            EstimatedCandidateDatabaseBytes = 9L * GiB
        };
        context.WriteRequest(capacityCapture, capacityRequest);
        var capacityEvidence = context.Compose(capacityCapture);
        Require(capacityEvidence.Dataset.EstimatedCandidateDatabaseBytes == 9L * GiB,
            "Composition changed the reviewed candidate database estimate.");
        var capacityResult = RepresentativeProjectEntryHarness.Evaluate(
            File.ReadAllBytes(capacityCapture.EntryPath),
            Now.AddMinutes(1));
        Require(!capacityResult.Ready &&
            capacityResult.ReasonCodes.Contains(
                "candidate_database_capacity_exceeded",
                StringComparer.Ordinal),
            "Composition hid a reviewed candidate database capacity failure.");
    }

    private static void RejectsRequestAndDatasetTampering(TestContext context)
    {
        var validCapture = context.CreateLargeCapture("strict-request", 512L * MiB);
        var request = context.CreateReadyRequest(validCapture.ManifestSha256);
        var canonical = JsonSerializer.Serialize(
            request,
            ProjectServiceJson.CanonicalOptions);
        var unknownPath = Path.Combine(validCapture.CaptureDirectory, "unknown-request.json");
        File.WriteAllText(
            unknownPath,
            canonical[..^1] + ",\"unknown\":true}",
            new UTF8Encoding(false));
        RequireThrows(
            () => RepresentativeProjectEntryComposer.ReadRequest(unknownPath),
            "representative_entry_composition_request_invalid");
        var duplicatePath = Path.Combine(validCapture.CaptureDirectory, "duplicate-request.json");
        File.WriteAllText(
            duplicatePath,
            "{\"contract_id\":\"duplicate\"," + canonical[1..],
            new UTF8Encoding(false));
        RequireThrows(
            () => RepresentativeProjectEntryComposer.ReadRequest(duplicatePath),
            "representative_entry_composition_request_invalid");

        var wrongManifest = context.CloneCapture(validCapture, "wrong-manifest-lock");
        var wrongRequest = context.CreateReadyRequest(new string('f', 64));
        context.WriteRequest(wrongManifest, wrongRequest);
        RequireThrows(
            () => context.Compose(wrongManifest),
            "representative_entry_composition_manifest_lock_mismatch");
        Require(!File.Exists(wrongManifest.EntryPath),
            "Manifest-lock failure published an entry.");

        var unordered = context.CreateUnorderedCapture("unordered");
        context.WriteRequest(
            unordered,
            context.CreateReadyRequest(unordered.ManifestSha256));
        RequireThrows(
            () => context.Compose(unordered),
            "representative_entry_composition_dataset_invalid");
        Require(!File.Exists(unordered.EntryPath),
            "Noncanonical dataset order published an entry.");
        context.RequireNoComposerStaging(unordered);
    }

    private static void ConfinesAndNeverReplaces(TestContext context)
    {
        var capture = context.CreatePlaceholderCapture("nonreplace");
        var original = Encoding.UTF8.GetBytes("existing-entry\n");
        File.WriteAllBytes(capture.EntryPath, original);
        RequireThrows(
            () => context.Compose(capture),
            "representative_entry_composition_output_exists");
        Require(File.ReadAllBytes(capture.EntryPath).SequenceEqual(original),
            "Composition replaced an existing entry.");

        var outside = Path.Combine(context.ProjectRoot, "Library", "outside-request.json");
        var options = new RepresentativeEntryComposeOptions(
            context.ProjectRoot,
            capture.DatasetDirectory,
            outside,
            capture.EntryPath);
        RequireThrows(
            () => RepresentativeProjectEntryComposer.Compose(options),
            "representative_entry_path_outside_report_root");
        RequireThrows(
            () => RepresentativeEntryComposeOptions.Parse(new[]
            {
                "--project-root", context.ProjectRoot,
                "--dataset", capture.DatasetDirectory,
                "--request", capture.RequestPath,
                "--entry", capture.EntryPath,
                "--entry", capture.EntryPath
            }),
            expectedCode: null);
        context.RequireNoComposerStaging(capture);
    }

    private static void RejectsBelowMinimumDataset(TestContext context)
    {
        var capture = context.CreateSmallCapture("below-minimum");
        context.WriteRequest(
            capture,
            context.CreateReadyRequest(capture.ManifestSha256));
        RequireThrows(
            () => context.Compose(capture),
            "representative_entry_composition_dataset_below_minimum");
        Require(!File.Exists(capture.EntryPath),
            "Below-minimum composition published an entry.");

        var originalError = Console.Error;
        using var error = new StringWriter(CultureInfo.InvariantCulture);
        int exitCode;
        try
        {
            Console.SetError(error);
            exitCode = Program.Main(new[]
            {
                "representative-compose-entry",
                "--project-root", context.ProjectRoot,
                "--dataset", capture.DatasetDirectory,
                "--request", capture.RequestPath,
                "--entry", capture.EntryPath
            });
        }
        finally
        {
            Console.SetError(originalError);
        }

        Require(exitCode == 1 && error.ToString().Trim() ==
            "Representative entry composition failed: " +
            "representative_entry_composition_dataset_below_minimum.",
            "The CLI did not preserve the below-minimum dataset failure code.");
        Require(!File.Exists(capture.EntryPath),
            "Below-minimum CLI composition published an entry.");
        context.RequireNoComposerStaging(capture);
    }

    private static void CliPublishesEntry(TestContext context)
    {
        var capture = context.CreateLargeCapture("cli", 512L * MiB);
        context.WriteRequest(
            capture,
            context.CreateReadyRequest(capture.ManifestSha256));
        var exitCode = Program.Main(new[]
        {
            "representative-compose-entry",
            "--project-root", context.ProjectRoot,
            "--dataset", capture.DatasetDirectory,
            "--request", capture.RequestPath,
            "--entry", capture.EntryPath
        });
        Require(exitCode == 0 && File.Exists(capture.EntryPath),
            "The representative composition CLI did not publish its entry.");
        var result = RepresentativeProjectEntryHarness.Evaluate(
            File.ReadAllBytes(capture.EntryPath),
            Now.AddMinutes(1));
        Require(result.Ready, "The CLI-published representative entry was not trustworthy.");
        context.RequireNoComposerStaging(capture);
    }

    private static void RequireThrows(Action action, string? expectedCode)
    {
        try
        {
            action();
        }
        catch (ProjectServiceContractException exception) when (expectedCode != null)
        {
            Require(exception.Code == expectedCode,
                $"Expected {expectedCode}, observed {exception.Code}.");
            return;
        }
        catch (ArgumentException) when (expectedCode == null)
        {
            return;
        }

        throw new InvalidOperationException("Expected the operation to fail.");
    }

    private static TException RequireThrows<TException>(Action action)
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

        throw new InvalidOperationException(
            "Expected " + typeof(TException).Name + ".");
    }

    private static long ToMicroseconds(long ticks)
    {
        return (long)Math.Round(
            ticks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class TestContext
    {
        private const int ResourceCount = 100_000;
        private const int OpaqueCount = ResourceCount - 2;
        private readonly string reportRoot;
        private DatasetCapture? largeBaseCapture;
        private long largeBaseSceneBytes;

        public TestContext(ProjectServicePaths suitePaths)
        {
            var caseRoot = suitePaths.CreateCaseRoot("representative-entry-composition");
            ProjectRoot = Path.Combine(caseRoot, "UnityProject");
            Directory.CreateDirectory(Path.Combine(ProjectRoot, "Assets"));
            Directory.CreateDirectory(Path.Combine(ProjectRoot, "Packages"));
            Directory.CreateDirectory(Path.Combine(ProjectRoot, "ProjectSettings"));
            SentinelSourcePath = Path.Combine(ProjectRoot, "Assets", "000000-large.unity");
            File.WriteAllText(
                SentinelSourcePath,
                "sentinel-source-must-not-be-read\n",
                new UTF8Encoding(false));
            reportRoot = Path.Combine(
                ProjectRoot,
                "Library",
                "ResDB",
                "reports",
                "representative-project-entry-v1");

            var projectId = "11111111-1111-4111-8111-111111111111";
            Configuration = new ExternalProjectConfiguration(
                ExternalControlProtocol.ConfigurationSchema,
                Array.Empty<string>(),
                "2026-08-10T04:00:00Z",
                ExternalControlProtocol.ComputeInstanceId(ProjectRoot, projectId),
                ExternalControlProtocol.LimitsProfile,
                ExternalControlProtocol.PackageVersion,
                projectId,
                ExternalControlProtocol.RequiredProviders,
                new[] { "Assets" },
                "2022.3.47f1");
            Configuration.Validate(ProjectRoot);
            var productionPaths = ProjectServicePaths.Production(ProjectRoot);
            var store = new ExternalControlStore(productionPaths);
            ExternalControlProtocol.WriteCanonical(
                store.Paths,
                store.Paths.ConfigurationPath,
                Configuration,
                replace: false);
            Settings = new IndexWorkerAttemptSettingsStore(productionPaths)
                .LoadOrDefault(projectId);
        }

        public string ProjectRoot { get; }

        public string SentinelSourcePath { get; }

        public ExternalProjectConfiguration Configuration { get; }

        public IndexWorkerAttemptSettingsHandoff Settings { get; }

        public DatasetCapture CreateLargeCapture(string name, long largeSceneBytes)
        {
            if (largeBaseCapture != null)
            {
                if (largeSceneBytes != largeBaseSceneBytes)
                {
                    throw new InvalidOperationException(
                        "The suite permits one immutable large Dataset shape.");
                }

                return LinkCapture(largeBaseCapture, name);
            }

            var capture = CreateCaptureDirectories(name);
            var recordsPath = Path.Combine(
                capture.DatasetDirectory,
                RepresentativeDatasetPreparer.RecordsFileName);
            const long smallSceneBytes = 16L * MiB;
            using (var writer = new BoundedJsonlWriter<RepresentativeDatasetRecord>(
                recordsPath,
                RepresentativeDatasetPreparer.MaximumRecordBytes))
            {
                writer.Write(Indexed(
                    "Assets/000000-large.unity",
                    1,
                    largeSceneBytes,
                    "unity_yaml_v1",
                    "yaml_candidate"));
                writer.Write(Indexed(
                    "Assets/000001-small.unity",
                    2,
                    smallSceneBytes,
                    "unity_yaml_v1",
                    "yaml_candidate"));
                for (var index = 0; index < OpaqueCount; index++)
                {
                    writer.Write(Indexed(
                        "Assets/opaque/" + index.ToString("D6", CultureInfo.InvariantCulture) +
                        ".bin",
                        index + 3,
                        sourceBytes: 1,
                        "opaque_identity_v1",
                        "opaque"));
                }
            }

            var opaqueSourceBytes = (long)OpaqueCount;
            var sourceBytes = checked(largeSceneBytes + smallSceneBytes + opaqueSourceBytes);
            var metaBytes = (long)ResourceCount;
            var providerBuckets = new[]
            {
                new RepresentativeDatasetProviderBucket(
                    "opaque_identity_v1",
                    "opaque",
                    OpaqueCount,
                    opaqueSourceBytes,
                    OpaqueCount,
                    LargestSourceBytes: 1),
                new RepresentativeDatasetProviderBucket(
                    "unity_yaml_v1",
                    "yaml_candidate",
                    FileCount: 2,
                    SourceBytes: checked(largeSceneBytes + smallSceneBytes),
                    MetaBytes: 2,
                    LargestSourceBytes: largeSceneBytes)
            };
            var published = PublishManifest(
                capture,
                ResourceCount,
                sourceBytes,
                metaBytes,
                largeSceneBytes,
                providerBuckets);
            largeBaseCapture = published;
            largeBaseSceneBytes = largeSceneBytes;
            return published;
        }

        public DatasetCapture CreateUnorderedCapture(string name)
        {
            var capture = CreateCaptureDirectories(name);
            var recordsPath = Path.Combine(
                capture.DatasetDirectory,
                RepresentativeDatasetPreparer.RecordsFileName);
            using (var writer = new BoundedJsonlWriter<RepresentativeDatasetRecord>(
                recordsPath,
                RepresentativeDatasetPreparer.MaximumRecordBytes))
            {
                writer.Write(Indexed(
                    "Assets/z.bin",
                    1,
                    sourceBytes: 1,
                    "opaque_identity_v1",
                    "opaque"));
                writer.Write(Indexed(
                    "Assets/a.bin",
                    2,
                    sourceBytes: 1,
                    "opaque_identity_v1",
                    "opaque"));
            }

            return PublishManifest(
                capture,
                resourceCount: 2,
                sourceBytes: 2,
                metaBytes: 2,
                largestSourceBytes: 1,
                new[]
                {
                    new RepresentativeDatasetProviderBucket(
                        "opaque_identity_v1",
                        "opaque",
                        FileCount: 2,
                        SourceBytes: 2,
                        MetaBytes: 2,
                        LargestSourceBytes: 1)
                });
        }

        public DatasetCapture CreateSmallCapture(string name)
        {
            var capture = CreateCaptureDirectories(name);
            var recordsPath = Path.Combine(
                capture.DatasetDirectory,
                RepresentativeDatasetPreparer.RecordsFileName);
            using (var writer = new BoundedJsonlWriter<RepresentativeDatasetRecord>(
                recordsPath,
                RepresentativeDatasetPreparer.MaximumRecordBytes))
            {
                writer.Write(Indexed(
                    "Assets/a.bin",
                    1,
                    sourceBytes: 1,
                    "opaque_identity_v1",
                    "opaque"));
                writer.Write(Indexed(
                    "Assets/b.bin",
                    2,
                    sourceBytes: 1,
                    "opaque_identity_v1",
                    "opaque"));
            }

            return PublishManifest(
                capture,
                resourceCount: 2,
                sourceBytes: 2,
                metaBytes: 2,
                largestSourceBytes: 1,
                new[]
                {
                    new RepresentativeDatasetProviderBucket(
                        "opaque_identity_v1",
                        "opaque",
                        FileCount: 2,
                        SourceBytes: 2,
                        MetaBytes: 2,
                        LargestSourceBytes: 1)
                });
        }

        public DatasetCapture CloneCapture(DatasetCapture source, string name)
        {
            return LinkCapture(source, name);
        }

        private DatasetCapture LinkCapture(DatasetCapture source, string name)
        {
            var clone = CreateCaptureDirectories(name);
            RepresentativeFixtureStorage.CreateImmutableLink(
                Path.Combine(
                    source.DatasetDirectory,
                    RepresentativeDatasetPreparer.ManifestFileName),
                Path.Combine(
                    clone.DatasetDirectory,
                    RepresentativeDatasetPreparer.ManifestFileName));
            RepresentativeFixtureStorage.CreateImmutableLink(
                Path.Combine(
                    source.DatasetDirectory,
                    RepresentativeDatasetPreparer.RecordsFileName),
                Path.Combine(
                    clone.DatasetDirectory,
                    RepresentativeDatasetPreparer.RecordsFileName));
            RepresentativeFixtureStorage.CreateImmutableLink(
                Path.Combine(source.CaptureDirectory, "capture-result.json"),
                Path.Combine(clone.CaptureDirectory, "capture-result.json"));
            return clone with
            {
                ManifestSha256 = source.ManifestSha256,
                SourceBytes = source.SourceBytes
            };
        }

        public DatasetCapture CreatePlaceholderCapture(string name)
        {
            var capture = CreateCaptureDirectories(name);
            File.WriteAllText(
                Path.Combine(
                    capture.DatasetDirectory,
                    RepresentativeDatasetPreparer.ManifestFileName),
                "{}\n",
                new UTF8Encoding(false));
            File.WriteAllText(
                Path.Combine(
                    capture.DatasetDirectory,
                    RepresentativeDatasetPreparer.RecordsFileName),
                "{}\n",
                new UTF8Encoding(false));
            File.WriteAllText(capture.RequestPath, "{}\n", new UTF8Encoding(false));
            return capture;
        }

        public RepresentativeEntryCompositionRequest CreateReadyRequest(
            string manifestSha256,
            ProductionExecutionProfileDocument? registeredProfile = null)
        {
            var execution = CreateExecutionProfile(registeredProfile: registeredProfile);
            return new RepresentativeEntryCompositionRequest(
                RepresentativeProjectEntryComposer.RequestContractId,
                SchemaVersion: 1,
                Guid.NewGuid().ToString("D", CultureInfo.InvariantCulture).ToLowerInvariant(),
                "2026-08-10T05:00:00Z",
                FreshnessWindowSeconds: 900,
                Configuration.ConfigurationHash,
                manifestSha256,
                new RepresentativeEntryCompositionIdentity(
                    new string('1', 64),
                    new string('1', 64),
                    new string('2', 64),
                    new string('2', 64),
                    new string('a', 40),
                    new string('a', 40),
                    ExternalControlProtocol.PackageVersion,
                    ExternalControlProtocol.PackageVersion,
                    new string('3', 64),
                    new string('3', 64),
                    Settings.SettingsConfigurationHash,
                    Settings.SettingsProfileEpoch,
                    Settings.EffectiveProfileConfigurationHash),
                EstimatedCandidateDatabaseBytes: 2L * GiB,
                execution,
                new RepresentativeEntryCompositionResources(
                    ObservedAvailableMemoryBytes: 16L * GiB,
                    ObservedAvailableDiskBytes: 64L * GiB),
                new RepresentativeEntrySafety(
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
                new RepresentativeEntryAuthorization(
                    Status: "approved",
                    Stage: "stage_4_canary",
                    AuthorizationId: "33333333-3333-4333-8333-333333333333",
                    AuthorizedUtc: "2026-08-10T04:59:00Z",
                    ExpiresUtc: "2026-08-10T05:15:00Z",
                    SingleRun: true,
                    LargeSourceReadAuthorized: true,
                    FullBuildAuthorized: true));
        }

        public RepresentativeEntryCompositionExecutionProfile
            CreateReviewedReplacementProfile()
        {
            return CreateExecutionProfile(
                maximumInputBytes: 16L * GiB,
                maximumSourceBytes: 8L * GiB,
                minimumAvailableMemoryBytes: 1L * GiB,
                minimumLaunchDiskBytes: 8L * GiB,
                minimumRuntimeDiskBytes: 4L * GiB,
                maximumWorkerCpuMillicores: 6000,
                maximumElapsedMilliseconds: 330_000);
        }

        public void WriteRequest(
            DatasetCapture capture,
            RepresentativeEntryCompositionRequest request)
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(
                request,
                ProjectServiceJson.CanonicalOptions);
            using var stream = new FileStream(
                capture.RequestPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None);
            stream.Write(bytes);
            stream.WriteByte((byte)'\n');
        }

        public RepresentativeProjectEntryEvidence Compose(DatasetCapture capture)
        {
            return RepresentativeProjectEntryComposer.Compose(
                new RepresentativeEntryComposeOptions(
                    ProjectRoot,
                    capture.DatasetDirectory,
                    capture.RequestPath,
                    capture.EntryPath));
        }

        public ProductionExecutionProfileSnapshot ActivateDevelopmentExecutionProfile()
        {
            var coordinator = new ProjectServiceCoordinator(
                initialized: true,
                hasCompleteActiveIndex: true);
            Require(coordinator.TryStart(ServiceStartOrigin.EditorOpened),
                "The composition fixture could not enter the idle service state.");
            var result = new ProductionExecutionProfileStore(
                    ProjectServicePaths.Production(ProjectRoot))
                .Activate(
                    coordinator.Snapshot(),
                    ProductionExecutionProfileRegistry.DevelopmentValidationProfileId,
                    ProductionExecutionProfileRegistry.DevelopmentValidationProfileVersion);
            Require(result.Disposition == "activated",
                "The composition fixture did not publish the development binding.");
            return result.Snapshot;
        }

        public void RequireNoComposerStaging(DatasetCapture capture)
        {
            Require(!Directory.EnumerateFileSystemEntries(capture.CaptureDirectory)
                    .Select(Path.GetFileName)
                    .Any(value => value != null && value.EndsWith(
                        ".representative-staging",
                        StringComparison.Ordinal)),
                "Composition left owned staging behind.");
        }

        private RepresentativeEntryCompositionExecutionProfile CreateExecutionProfile(
            long? maximumInputBytes = null,
            long? maximumSourceBytes = null,
            long? minimumAvailableMemoryBytes = null,
            long? minimumLaunchDiskBytes = null,
            long? minimumRuntimeDiskBytes = null,
            int? maximumWorkerCpuMillicores = null,
            int? maximumElapsedMilliseconds = null,
            ProductionExecutionProfileDocument? registeredProfile = null)
        {
            var registered = registeredProfile ??
                ProductionExecutionProfileRegistry.Package.Resolve(
                    ProductionExecutionProfileRegistry.BootstrapProfileId,
                    ProductionExecutionProfileRegistry.BootstrapProfileVersion);
            var limits = registered.Limits;
            var profile = new RepresentativeEntryExecutionProfile(
                registered.ProfileId,
                registered.ProfileVersion,
                LockedConfigurationSha256: new string('0', 64),
                ObservedConfigurationSha256: new string('0', 64),
                limits.ParserConcurrency,
                limits.MaximumOpenAttempts,
                maximumInputBytes ?? limits.MaximumInputBytes,
                maximumSourceBytes ?? limits.MaximumSourceBytes,
                limits.MaximumWorkingSetBytes,
                minimumAvailableMemoryBytes ?? limits.MinimumAvailableMemoryBytes,
                limits.MaximumCandidateDatabaseBytes,
                Settings.EffectiveProfile.MaximumSessionSpillBytes,
                minimumLaunchDiskBytes ?? limits.MinimumLaunchDiskBytes,
                minimumRuntimeDiskBytes ?? limits.MinimumAvailableDiskBytes,
                maximumWorkerCpuMillicores ?? limits.MaximumWorkerCpuMilliCores,
                limits.CpuSampleWindowMilliseconds,
                limits.FullBuildTargetMilliseconds,
                maximumElapsedMilliseconds ?? limits.MaximumElapsedMilliseconds,
                limits.YamlFileTimeoutMilliseconds,
                DocumentRangeDeadlineMilliseconds: checked((int)Settings.DeadlineMilliseconds),
                limits.CancellationGraceMilliseconds);
            var hash = RepresentativeProjectEntryHarness.ComputeExecutionProfileHash(profile);
            return new RepresentativeEntryCompositionExecutionProfile(
                profile.ProfileId,
                profile.ProfileVersion,
                hash,
                profile.OrdinaryParserConcurrency,
                profile.MaximumOpenAttempts,
                profile.MaximumInputBytes,
                profile.MaximumSourceBytes,
                profile.MaximumWorkingSetBytes,
                profile.MinimumAvailableMemoryBytes,
                profile.MaximumCandidateDatabaseBytes,
                profile.MaximumSessionSpillBytes,
                profile.MinimumLaunchDiskBytes,
                profile.MinimumRuntimeDiskBytes,
                profile.MaximumWorkerCpuMillicores,
                profile.CpuSampleWindowMilliseconds,
                profile.FullBuildTargetMilliseconds,
                profile.MaximumElapsedMilliseconds,
                profile.OrdinaryYamlFileTimeoutMilliseconds,
                profile.DocumentRangeDeadlineMilliseconds,
                profile.CancellationGraceMilliseconds);
        }

        private DatasetCapture PublishManifest(
            DatasetCapture capture,
            long resourceCount,
            long sourceBytes,
            long metaBytes,
            long largestSourceBytes,
            IReadOnlyList<RepresentativeDatasetProviderBucket> providerBuckets)
        {
            var recordsPath = Path.Combine(
                capture.DatasetDirectory,
                RepresentativeDatasetPreparer.RecordsFileName);
            var scopeProjection = new RepresentativeDatasetScopeProjection(
                new[] { "Assets" },
                Array.Empty<string>(),
                RepresentativeDatasetPreparer.ResourceClassPolicy,
                RepresentativeDatasetPreparer.ProviderMapping);
            var scopeBytes = JsonSerializer.SerializeToUtf8Bytes(
                scopeProjection,
                ProjectServiceJson.CanonicalOptions);
            var inventoryHash = new string('9', 64);
            var manifest = new RepresentativeDatasetManifest(
                RepresentativeDatasetPreparer.Schema,
                SchemaVersion: 1,
                DatasetId: Guid.NewGuid().ToString("D", CultureInfo.InvariantCulture)
                    .ToLowerInvariant(),
                CapturedUtc: "2026-08-10T04:12:41Z",
                new RepresentativeDatasetScope(
                    new[] { "Assets" },
                    Array.Empty<string>(),
                    RepresentativeDatasetPreparer.ResourceClassPolicy,
                    RepresentativeDatasetPreparer.ProviderMapping,
                    LowerHex(SHA256.HashData(scopeBytes))),
                new RepresentativeDatasetIntegrity(
                    RepresentativeDatasetPreparer.RecordsFileName,
                    new FileInfo(recordsPath).Length,
                    BoundedExternalJsonlSorter.ComputeSha256(recordsPath),
                    inventoryHash,
                    inventoryHash,
                    StrongIdentityRequired: true,
                    AllRecordsRevalidated: true),
                new RepresentativeDatasetAggregate(
                    RecordCount: resourceCount,
                    resourceCount,
                    MissingMetaCount: 0,
                    OrphanMetaCount: 0,
                    sourceBytes,
                    metaBytes,
                    largestSourceBytes,
                    providerBuckets,
                    InvalidMetaCount: 0),
                new RepresentativeDatasetTelemetry(
                    SourceContentBytesRead: sourceBytes,
                    MetaContentBytesRead: metaBytes,
                    StableHashPassCount: checked(resourceCount * 2),
                    FinalIdentityCheckCount: checked(resourceCount * 2),
                    MaximumOpenStreams: 1,
                    ElapsedMilliseconds: 1));
            var manifestPath = Path.Combine(
                capture.DatasetDirectory,
                RepresentativeDatasetPreparer.ManifestFileName);
            var bytes = JsonSerializer.SerializeToUtf8Bytes(
                manifest,
                ProjectServiceJson.CanonicalOptions);
            using (var stream = new FileStream(
                manifestPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                stream.Write(bytes);
                stream.WriteByte((byte)'\n');
            }

            var published = capture with
            {
                ManifestSha256 = BoundedExternalJsonlSorter.ComputeSha256(manifestPath),
                SourceBytes = sourceBytes
            };
            PublishCaptureReceipt(published, manifest);
            return published;
        }

        private void PublishCaptureReceipt(
            DatasetCapture capture,
            RepresentativeDatasetManifest manifest)
        {
            const long frequency = 10;
            var phases = RepresentativeCaptureContract.PhaseNames.Select((name, index) =>
            {
                var duration = index == RepresentativeCaptureContract.PhaseNames.Length - 1
                    ? 0L
                    : 1L;
                var target = RepresentativeCaptureContract.TicksForSeconds(
                    frequency,
                    RepresentativeCaptureContract.PhaseTargetSeconds[index]);
                return new RepresentativeCapturePhase(
                    name,
                    RepresentativeCaptureContract.PhaseRoles[index],
                    Entered: true,
                    Completed: true,
                    duration,
                    target,
                    TargetMissed: false);
            }).ToArray();
            var wall = phases.Sum(value => value.DurationTicks);
            var receipt = new RepresentativeCaptureResult(
                RepresentativeCaptureContract.ResultSchema,
                FinalHeartbeatSequence: 1,
                manifest.Scope.ScopeSha256,
                RepresentativeCaptureContract.TechnicalPass,
                TerminalReason: "completed",
                TerminalDetail: "none",
                frequency,
                wall,
                RepresentativeCaptureContract.TicksForSeconds(
                    frequency,
                    RepresentativeCaptureContract.CaptureTargetSeconds),
                CaptureTargetMissed: false,
                phases,
                new RepresentativeCaptureCounters(
                    manifest.Aggregate.RecordCount,
                    manifest.Telemetry.SourceContentBytesRead,
                    manifest.Telemetry.MetaContentBytesRead,
                    manifest.Telemetry.StableHashPassCount,
                    manifest.Telemetry.FinalIdentityCheckCount,
                    manifest.Telemetry.MaximumOpenStreams),
                RepresentativeCaptureContract.NoCancellation,
                CancellationRequestTick: 0,
                new RepresentativeCaptureDatasetBinding(
                    Published: true,
                    manifest.Schema,
                    manifest.DatasetId,
                    capture.ManifestSha256));
            var paths = new RepresentativeDatasetPaths(ProjectRoot, capture.DatasetDirectory);
            new RepresentativeCaptureEvidenceStore(paths).PublishResult(receipt);
        }

        private DatasetCapture CreateCaptureDirectories(string name)
        {
            var captureDirectory = Path.Combine(reportRoot, name);
            var datasetDirectory = Path.Combine(captureDirectory, "dataset");
            Directory.CreateDirectory(datasetDirectory);
            return new DatasetCapture(
                captureDirectory,
                datasetDirectory,
                Path.Combine(captureDirectory, "composition-request.json"),
                Path.Combine(captureDirectory, "entry.json"),
                ManifestSha256: string.Empty,
                SourceBytes: 0);
        }

        private static RepresentativeDatasetRecord Indexed(
            string logicalPath,
            int identity,
            long sourceBytes,
            string providerKind,
            string resourceClass)
        {
            return new RepresentativeDatasetRecord(
                logicalPath,
                "Assets",
                ManifestRecordState.Indexed,
                providerKind,
                resourceClass,
                identity.ToString("x32", CultureInfo.InvariantCulture),
                new RepresentativeDatasetContentLock(sourceBytes, new string('a', 64)),
                new RepresentativeDatasetContentLock(Bytes: 1, new string('b', 64)),
                FailureCode: null);
        }

        private static string LowerHex(ReadOnlySpan<byte> value) =>
            Convert.ToHexString(value).ToLowerInvariant();
    }

    private sealed record DatasetCapture(
        string CaptureDirectory,
        string DatasetDirectory,
        string RequestPath,
        string EntryPath,
        string ManifestSha256,
        long SourceBytes);
}
