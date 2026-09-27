using System.Diagnostics;
using System.Text;
using StableReader = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal static class IntegratedDatasetRouteEvidenceContractTests
{
    private static readonly (string Name, Action<ProjectServicePaths> Run)[] Fixtures =
    {
        ("integrated_capture_binds_one_stable_pass_and_canonical_evidence",
            StableCaptureAndCanonicalEvidence),
        ("prefix_rejection_and_mode_denial_do_not_publish_a_pair",
            PrefixRejectionAndModeDenial),
        ("guid_source_and_settings_drift_fail_closed", DriftFailsClosed),
        ("cancellation_and_deadline_leave_no_published_pair", CancellationFailsClosed),
        ("ownership_and_partial_publication_fail_closed", OwnershipFailsClosed),
        ("cleanup_failure_preserves_initiating_reason", CleanupFailure)
    };

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths) =>
        Fixtures.Select(item => RunOne(paths, item.Name, item.Run)).ToArray();

    private static ContractFixtureResult RunOne(
        ProjectServicePaths paths, string name, Action<ProjectServicePaths> action)
    {
        var timer = Stopwatch.StartNew();
        try
        {
            action(paths);
            return new ContractFixtureResult(name, true,
                checked(timer.ElapsedTicks * 1_000_000L / Stopwatch.Frequency), null);
        }
        catch (Exception exception)
        {
            return new ContractFixtureResult(name, false,
                checked(timer.ElapsedTicks * 1_000_000L / Stopwatch.Frequency),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void StableCaptureAndCanonicalEvidence(ProjectServicePaths paths)
    {
        var fixture = new GeneratedProject(paths, "integrated-success");
        fixture.WritePair("001-code.cs", "sealed class GeneratedCode {}\n",
            "a1000000000000000000000000000001");
        fixture.WritePair("002-small.asset", "%YAML 1.1\n--- !u!21 &1\nMaterial:\n",
            "a1000000000000000000000000000002");
        fixture.WriteLargeScene(structured: true);
        var settings = Settings();
        var streams = new List<string>();
        var preparer = Preparer(settings, dependencies:
            RepresentativeCaptureDependencies.Production with
            {
                BeforeContentStream = streams.Add
            });
        var result = Capture(preparer, fixture, "capture");
        var datasetPaths = fixture.Paths("capture");
        var committed = IntegratedDatasetRouteEvidence.ReadCommitted(datasetPaths);
        var records = BoundedExternalJsonlSorter.Read<RepresentativeDatasetRecord>(
            Path.Combine(fixture.Output("capture"),
                RepresentativeDatasetPreparer.RecordsFileName),
            RepresentativeDatasetPreparer.MaximumRecordBytes).ToArray();
        var routes = committed.Pair.RouteEvidence.Records;
        var routeText = File.ReadAllText(Path.Combine(datasetPaths.CaptureDirectory,
            RebuildProjectionExecutionArtifactCodec.RouteEvidenceFileName));
        var bindingText = File.ReadAllText(Path.Combine(datasetPaths.CaptureDirectory,
            IntegratedDatasetRouteEvidence.BindingFileName));
        Require(records.Length == 3 && routes.Count == 3 &&
            routes.Select(value => value.RouteOwner).SequenceEqual(new[]
            {
                IndexWorkerProductionRouteOwners.IdentityOnly,
                IndexWorkerProductionRouteOwners.OrdinaryYaml,
                IndexWorkerProductionRouteOwners.LargeYamlV4
            }) &&
            routes.Select(value => value.YamlPrefixAdmission).SequenceEqual(new[]
            {
                RebuildProjectionPrefixAdmission.NotApplicable,
                RebuildProjectionPrefixAdmission.NotApplicable,
                RebuildProjectionPrefixAdmission.Admitted
            }) &&
            records.Select(RebuildProjectionRouteEvidence.ComputeRecordBindingSha256)
                .SequenceEqual(routes.Select(value => value.RecordBindingSha256)) &&
            streams.Count(value => value == "source") == 3 &&
            streams.Count(value => value == "meta") == 3 &&
            streams.Count(value => value == "meta_revalidation") == 3 &&
            result.Manifest.Integrity.RecordsSha256 ==
                committed.Binding.DatasetRecordsSha256 &&
            result.ManifestSha256 == committed.Binding.DatasetManifestSha256 &&
            committed.Binding.SettingsConfigurationSha256 ==
                settings.SettingsConfigurationHash &&
            committed.Binding.EffectiveProfileConfigurationSha256 ==
                settings.EffectiveProfileConfigurationHash &&
            !routeText.Contains(fixture.Root, StringComparison.OrdinalIgnoreCase) &&
            !routeText.Contains("Assets/", StringComparison.Ordinal) &&
            !routeText.Contains(fixture.ScenePrefix, StringComparison.Ordinal) &&
            !bindingText.Contains(fixture.Root, StringComparison.OrdinalIgnoreCase) &&
            records.All(record => record.Guid == null ||
                !routeText.Contains(record.Guid, StringComparison.Ordinal) &&
                !bindingText.Contains(record.Guid, StringComparison.Ordinal)),
            "The integrated capture reopened a route source, lost order or binding, or leaked source identity.");
        RequireNoStaging(datasetPaths);

        var routePath = Path.Combine(datasetPaths.CaptureDirectory,
            RebuildProjectionExecutionArtifactCodec.RouteEvidenceFileName);
        File.AppendAllText(routePath, " ", Encoding.UTF8);
        RequireFailure(() => IntegratedDatasetRouteEvidence.ReadCommitted(datasetPaths));
    }

    private static void PrefixRejectionAndModeDenial(ProjectServicePaths paths)
    {
        var rejected = new GeneratedProject(paths, "integrated-rejected");
        rejected.WriteLargeScene(structured: false);
        var failure = RequireFailure(() => Capture(
            Preparer(Settings()), rejected, "capture"));
        Require(failure.Code == "projection_route_evidence_v4_not_admitted",
            "The production prefix classifier did not reject generated non-YAML input.");
        RequireNoPair(rejected, "capture");

        foreach (var mode in new[]
                 {
                     IndexWorkerAttemptSettingsHandoff.OffMode,
                     IndexWorkerAttemptSettingsHandoff.ManualOnlyMode
                 })
        {
            var project = new GeneratedProject(paths, "integrated-" + mode);
            project.WritePair("small.asset", "%YAML 1.1\n",
                "a2000000000000000000000000000001");
            var denied = RequireFailure(() => Capture(
                Preparer(Settings(mode: mode)), project, "capture"));
            Require(denied.Code == "projection_route_evidence_mode_unsupported",
                "A nonautomatic effective mode was not rejected.");
            RequireNoPair(project, "capture");
        }
    }

    private static void DriftFailsClosed(ProjectServicePaths paths)
    {
        var guidProject = new GeneratedProject(paths, "integrated-guid-drift");
        guidProject.WriteLargeScene(structured: true);
        var changed = false;
        var guidDependencies = RepresentativeCaptureDependencies.Production with
        {
            BeforeContentStream = kind =>
            {
                if (kind == "meta" && !changed)
                {
                    changed = true;
                    var metaPath = guidProject.ScenePath + ".meta";
                    var originalLength = new FileInfo(metaPath).Length;
                    var originalWriteTime = File.GetLastWriteTimeUtc(metaPath);
                    File.WriteAllText(metaPath,
                        GeneratedProject.Meta("a3000000000000000000000000000002"),
                        new UTF8Encoding(false));
                    File.SetLastWriteTimeUtc(metaPath, originalWriteTime);
                    Require(new FileInfo(metaPath).Length == originalLength &&
                        File.GetLastWriteTimeUtc(metaPath) == originalWriteTime,
                        "The GUID drift fixture did not preserve the inventory fingerprint.");
                }
            }
        };
        var guidFailure = RequireFailure(() => Capture(
            Preparer(Settings(), dependencies: guidDependencies),
            guidProject, "capture"));
        Require(changed && guidFailure.Code == "projection_route_evidence_guid_mismatch",
            "A changed stable meta GUID did not fail closed: " + guidFailure.Code);
        RequireNoPair(guidProject, "capture");

        var sourceProject = new GeneratedProject(paths, "integrated-source-drift");
        sourceProject.WritePair("small.asset", "%YAML 1.1\n",
            "a4000000000000000000000000000001");
        var sourceChanged = false;
        var source = Path.Combine(sourceProject.Root, "Assets", "small.asset");
        var sourcePreparer = Preparer(Settings(), afterHash: observation =>
        {
            if (observation.ContentKind == "source" && !sourceChanged)
            {
                sourceChanged = true;
                File.WriteAllText(source, "%YAML 2.2\n", new UTF8Encoding(false));
            }
        });
        _ = RequireFailure(() => Capture(sourcePreparer, sourceProject, "capture"));
        Require(sourceChanged, "The source drift fixture did not change the captured source.");
        RequireNoPair(sourceProject, "capture");

        var settingsProject = new GeneratedProject(paths, "integrated-settings-drift");
        settingsProject.WritePair("small.asset", "%YAML 1.1\n",
            "a5000000000000000000000000000001");
        var initial = Settings();
        var calls = 0;
        var drifted = Preparer(initial, provider: _ => ++calls == 1
            ? initial
            : Settings(thresholdBytes: 512L * 1024 * 1024));
        var settingsFailure = RequireFailure(() => Capture(
            drifted, settingsProject, "capture"));
        Require(calls == 2 &&
            settingsFailure.Code == "projection_route_evidence_settings_drift",
            "A changed activation threshold or profile did not fail closed.");
        RequireNoPair(settingsProject, "capture");
    }

    private static void CancellationFailsClosed(ProjectServicePaths paths)
    {
        foreach (var sourceName in new[]
                 {
                     RepresentativeCaptureContract.UserCancellation,
                     RepresentativeCaptureContract.DeadlineCancellation
                 })
        {
            var project = new GeneratedProject(paths, "integrated-" + sourceName);
            project.WritePair("small.asset", "%YAML 1.1\n",
                "a6000000000000000000000000000001");
            using var source = new CancellationTokenSource();
            var state = new RepresentativeCaptureCancellationState(
                SystemIndexJobMonotonicClock.Instance);
            var dependencies = RepresentativeCaptureDependencies.Production with
            {
                BeforeContentStream = kind =>
                {
                    if (kind != "source") return;
                    state.Request(sourceName);
                    source.Cancel();
                }
            };
            try
            {
                _ = Preparer(Settings(), dependencies: dependencies)
                    .PrepareAsync(project.Options("capture"), source.Token, state)
                    .GetAwaiter().GetResult();
                throw new InvalidDataException("Cancellation did not interrupt capture.");
            }
            catch (OperationCanceledException)
            {
            }
            RequireNoPair(project, "capture");
        }
    }

    private static void OwnershipFailsClosed(ProjectServicePaths paths)
    {
        var conflict = new GeneratedProject(paths, "integrated-ownership");
        conflict.WritePair("small.asset", "%YAML 1.1\n",
            "a7000000000000000000000000000001");
        var captureDirectory = conflict.Paths("capture").CaptureDirectory;
        Directory.CreateDirectory(captureDirectory);
        var foreign = Path.Combine(captureDirectory,
            IntegratedDatasetRouteEvidence.BindingFileName);
        File.WriteAllText(foreign, "foreign", new UTF8Encoding(false));
        _ = RequireFailure(() => Capture(Preparer(Settings()), conflict, "capture"));
        Require(File.ReadAllText(foreign) == "foreign" &&
            !Directory.Exists(conflict.Output("capture")),
            "The capture replaced conflicting evidence or published a Dataset.");

        var partial = new GeneratedProject(paths, "integrated-partial");
        partial.WritePair("small.asset", "%YAML 1.1\n",
            "a8000000000000000000000000000001");
        var partialPath = partial.Paths("capture").CaptureDirectory;
        var dependencies = RepresentativeCaptureDependencies.Production with
        {
            BeforePublish = () => File.WriteAllText(
                Path.Combine(partialPath,
                    RebuildProjectionExecutionArtifactCodec.SettingsFileName),
                "foreign", new UTF8Encoding(false))
        };
        _ = RequireFailure(() => Capture(
            Preparer(Settings(), dependencies: dependencies), partial, "capture"));
        Require(!Directory.Exists(partial.Output("capture")) &&
            !File.Exists(Path.Combine(partialPath,
                IntegratedDatasetRouteEvidence.BindingFileName)),
            "A partial route artifact allowed Dataset publication.");
    }

    private static void CleanupFailure(ProjectServicePaths paths)
    {
        var project = new GeneratedProject(paths, "integrated-cleanup");
        project.WritePair("small.asset", "%YAML 1.1\n",
            "a9000000000000000000000000000001");
        var dependencies = RepresentativeCaptureDependencies.Production with
        {
            BeforeContentStream = kind =>
            {
                if (kind == "source") throw new ProjectServiceContractException(
                    "generated_initiating_failure", "Generated failure.");
            },
            BeforeCleanup = () => throw new IOException("Generated cleanup failure.")
        };
        var failure = RequireFailure(() => Capture(
            Preparer(Settings(), dependencies: dependencies), project, "capture"));
        Require(failure.Code == "representative_dataset_cleanup_failed" &&
            failure.InnerException is AggregateException aggregate &&
            aggregate.InnerExceptions[0] is ProjectServiceContractException initial &&
            initial.Code == "generated_initiating_failure",
            "Cleanup failure obscured the initiating capture failure.");
        RequireNoPair(project, "capture");

        var publishedThenFailed = new GeneratedProject(paths, "integrated-post-publication-failure");
        publishedThenFailed.WritePair("small.asset", "%YAML 1.1\n",
            "aa000000000000000000000000000000");
        var postPublication = RepresentativeCaptureDependencies.Production with
        {
            AfterDatasetPublish = () => throw new ProjectServiceContractException(
                "generated_post_publication_failure", "Generated post-publication failure.")
        };
        var postFailure = RequireFailure(() => Capture(
            Preparer(Settings(), dependencies: postPublication),
            publishedThenFailed, "capture"));
        Require(postFailure.Code == "generated_post_publication_failure" &&
            !Directory.Exists(publishedThenFailed.Output("capture")) &&
            !File.Exists(Path.Combine(publishedThenFailed.Paths("capture").CaptureDirectory,
                IntegratedDatasetRouteEvidence.BindingFileName)),
            "A post-publication failure left Dataset or route evidence behind.");
    }

    private static RepresentativeDatasetPreparer Preparer(
        IndexWorkerAttemptSettingsHandoff settings,
        RepresentativeCaptureDependencies? dependencies = null,
        Action<RepresentativeDatasetHashObservation>? afterHash = null,
        Func<string, IndexWorkerAttemptSettingsHandoff>? provider = null) =>
        new(new StableReader.StableFileReader(),
            () => new DateTimeOffset(2026, 9, 1, 0, 0, 0, TimeSpan.Zero),
            () => Guid.Parse("11111111-1111-4111-8111-111111111111"),
            afterHash,
            dependencies,
            provider ?? (_ => settings));

    private static RepresentativeDatasetPrepareResult Capture(
        RepresentativeDatasetPreparer preparer, GeneratedProject project,
        string name) => preparer.PrepareAsync(
            project.Options(name), CancellationToken.None).GetAwaiter().GetResult();

    private static IndexWorkerAttemptSettingsHandoff Settings(
        string mode = IndexWorkerAttemptSettingsHandoff.AutomaticMode,
        long thresholdBytes = IndexWorkerAttemptSettingsHandoff.PreviewActivationThresholdBytes)
    {
        const string projectId = "22222222-2222-4222-8222-222222222222";
        if (thresholdBytes == IndexWorkerAttemptSettingsHandoff.PreviewActivationThresholdBytes)
        {
            return RebuildProjectionInputContractTests.CreateSettings(projectId, mode);
        }
        var document = IndexWorkerParallelSettingsDocument.CreateDefault(projectId) with
        {
            Source = IndexWorkerAttemptSettingsHandoff.ProjectOverrideSource,
            ParallelActivationThresholdBytes = thresholdBytes,
            ConfigurationHash = IndexWorkerAttemptSettingsHandoff
                .ComputeSettingsConfigurationHash(projectId, mode,
                    thresholdBytes,
                    IndexWorkerAttemptSettingsHandoff.PreviewTargetRangeBytes,
                    IndexWorkerAttemptSettingsHandoff.PreviewDeadlineMilliseconds)
        };
        return IndexWorkerPreviewProfileComposer.Compose(document);
    }

    private static ProjectServiceContractException RequireFailure(Action action)
    {
        try { action(); }
        catch (ProjectServiceContractException exception) { return exception; }
        throw new InvalidDataException("The generated capture did not fail closed.");
    }

    private static void RequireNoPair(GeneratedProject project, string name)
    {
        var paths = project.Paths(name);
        Require(!Directory.Exists(project.Output(name)) &&
            !File.Exists(Path.Combine(paths.CaptureDirectory,
                IntegratedDatasetRouteEvidence.BindingFileName)) &&
            !File.Exists(Path.Combine(paths.CaptureDirectory,
                ProjectionEvidencePairCodec.CommitFileName)),
            "A failed capture published Dataset or route evidence.");
    }

    private static void RequireNoStaging(RepresentativeDatasetPaths paths)
    {
        Require(!Directory.EnumerateFileSystemEntries(paths.CaptureDirectory)
            .Select(Path.GetFileName).Any(value => value?.StartsWith(
                ".dataset.representative-staging-", StringComparison.Ordinal) == true),
            "An owned capture staging directory remains.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }

    private sealed class GeneratedProject
    {
        public GeneratedProject(ProjectServicePaths paths, string name)
        {
            Root = Path.Combine(paths.RunRoot, name);
            Directory.CreateDirectory(Path.Combine(Root, "Assets"));
            Directory.CreateDirectory(Path.Combine(Root, "Packages"));
            Directory.CreateDirectory(Path.Combine(Root, "ProjectSettings"));
            ScenePath = Path.Combine(Root, "Assets", "003-scene.unity");
        }

        public string Root { get; }
        public string ScenePath { get; }
        public string ScenePrefix { get; private set; } = string.Empty;

        public void WritePair(string name, string content, string guid)
        {
            var path = Path.Combine(Root, "Assets", name);
            File.WriteAllText(path, content, new UTF8Encoding(false));
            File.WriteAllText(path + ".meta", Meta(guid), new UTF8Encoding(false));
        }

        public void WriteLargeScene(bool structured)
        {
            ScenePrefix = structured
                ? "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!1 &1\nGameObject:\n"
                : "%YAML 1.1\nnot a structured Unity YAML document\n";
            using (var stream = new FileStream(ScenePath, FileMode.CreateNew,
                       FileAccess.Write, FileShare.Read, 64 * 1024,
                       FileOptions.WriteThrough))
            {
                var prefix = Encoding.UTF8.GetBytes(ScenePrefix);
                var scannerPrefix = new byte[StableReader.StableResourceClassPolicy
                    .BinaryEvidencePrefixBytes];
                Array.Fill(scannerPrefix, (byte)' ');
                prefix.CopyTo(scannerPrefix, 0);
                stream.Write(scannerPrefix);
                stream.SetLength(IndexWorkerAttemptSettingsHandoff
                    .PreviewActivationThresholdBytes);
                stream.Flush(flushToDisk: true);
            }
            File.WriteAllText(ScenePath + ".meta",
                Meta("a3000000000000000000000000000001"), new UTF8Encoding(false));
        }

        public static string Meta(string guid) =>
            "fileFormatVersion: 2\nguid: " + guid +
            "\nDefaultImporter:\n  externalObjects: {}\n";

        public RepresentativeDatasetPrepareOptions Options(string name) =>
            new(Root, Output(name), new[] { "Assets" }, Array.Empty<string>());

        public string Output(string name) => Path.Combine(Root, "Library", "ResDB",
            "reports", "representative-project-entry-v1", name, "dataset");

        public RepresentativeDatasetPaths Paths(string name) => new(Root, Output(name));
    }
}
