using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Rice.UnityResDB.ProjectService;

internal static class ProjectionRouteEvidenceMaterializerContractTests
{
    private static readonly (string Name, Action<ProjectServicePaths> Run)[] Fixtures =
    {
        ("two_tier_routes_and_source_free_plan_share_exact_read_volume",
            TwoTierRoutesAndSourceFreePlanShareExactReadVolume),
        ("large_yaml_requires_automatic_strong_identity_and_prefix_admission",
            LargeYamlRequiresAutomaticStrongIdentityAndPrefixAdmission),
        ("off_and_manual_settings_fail_closed_without_pair",
            OffAndManualSettingsFailClosedWithoutPair),
        ("source_meta_drift_and_settings_drift_fail_closed",
            SourceMetaDriftAndSettingsDriftFailClosed),
        ("partial_duplicate_and_ownership_pair_inputs_fail_closed",
            PartialDuplicateAndOwnershipPairInputsFailClosed),
        ("cancellation_and_containment_fail_closed",
            CancellationAndContainmentFailClosed)
    };

    public static IReadOnlyList<ContractFixtureResult> RunFocused(
        ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return Fixtures.Select(value => RunOne(paths, value.Name, value.Run)).ToArray();
    }

    private static ContractFixtureResult RunOne(
        ProjectServicePaths paths,
        string name,
        Action<ProjectServicePaths> run)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            run(paths);
            stopwatch.Stop();
            return new ContractFixtureResult(name, true, ToMicroseconds(stopwatch), null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void TwoTierRoutesAndSourceFreePlanShareExactReadVolume(
        ProjectServicePaths paths)
    {
        using var fixture = SourceDatasetFixture.Create(paths, "valid");
        fixture.HideSources();
        ProjectionRouteEvidencePlan plan;
        try
        {
            plan = new ProjectionRouteEvidencePlanner(paths, () => fixture.Settings).Plan(
                fixture.Dataset.DatasetDirectory,
                fixture.Dataset.ManifestSha256);
        }
        finally
        {
            fixture.RestoreSources();
        }

        var settingsPath = Path.Combine(
            fixture.Dataset.CaptureRoot,
            RebuildProjectionExecutionArtifactCodec.SettingsFileName);
        var routePath = Path.Combine(
            fixture.Dataset.CaptureRoot,
            RebuildProjectionExecutionArtifactCodec.RouteEvidenceFileName);
        var commitPath = Path.Combine(
            fixture.Dataset.CaptureRoot,
            ProjectionEvidencePairCodec.CommitFileName);
        var planText = JsonSerializer.Serialize(plan, ProjectServiceJson.CanonicalOptions);
        Require(
            !File.Exists(settingsPath) && !File.Exists(routePath) && !File.Exists(commitPath) &&
            plan.Volume.IndexedRecordCount == 4 &&
            plan.Volume.IdentityOnlyRecordCount == 1 &&
            plan.Volume.DeterministicOrdinaryYamlRecordCount == 2 &&
            plan.Volume.PrefixDependentYamlRecordCount == 1 &&
            plan.Volume.PrefixDependentSourceLockedBytes == fixture.SceneLength &&
            plan.Volume.PrefixDependentMetaLockedBytes == fixture.SceneMetaLength &&
            plan.Volume.PrefixProbeBytesWithinSourceStream == 4_096 &&
            plan.ConservativeReadBytes == checked(
                plan.DatasetRecordsJsonlBytes + fixture.SceneLength +
                fixture.SceneMetaLength) &&
            !planText.Contains(paths.ProjectRoot, StringComparison.OrdinalIgnoreCase) &&
            !planText.Contains("Assets/", StringComparison.Ordinal) &&
            fixture.Records.All(record => record.Guid == null ||
                !planText.Contains(record.Guid, StringComparison.Ordinal)) &&
            !planText.Contains(fixture.ScenePrefix, StringComparison.Ordinal),
            "The source-free plan opened resources, published evidence, or leaked identity.");

        fixture.DeleteDeterministicResources();
        var resolvedLeafNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var materializer = new ProjectionRouteEvidenceMaterializer(
            paths,
            () => fixture.Settings,
            reparseProbe: path =>
            {
                resolvedLeafNames.Add(Path.GetFileName(path));
                return false;
            });
        var result = materializer.MaterializeAndPublish(
            fixture.Dataset.DatasetDirectory,
            fixture.Dataset.ManifestSha256);
        var pair = ProjectionEvidencePairCodec.ReadCommitted(
            new RepresentativeDatasetPaths(paths.ProjectRoot, fixture.Dataset.DatasetDirectory),
            fixture.Settings);
        var routeText = File.ReadAllText(routePath, Encoding.UTF8);
        Require(
            result.RouteEvidence.Records.Select(value => value.RouteOwner).SequenceEqual(
                new[]
                {
                    IndexWorkerProductionRouteOwners.IdentityOnly,
                    IndexWorkerProductionRouteOwners.OrdinaryYaml,
                    IndexWorkerProductionRouteOwners.OrdinaryYaml,
                    IndexWorkerProductionRouteOwners.LargeYamlV4
                }) &&
            result.RouteEvidence.Records.All(value =>
                value.RecordBindingSha256.Length == 64) &&
            pair.RouteEvidence.Records.Count == 4 &&
            File.Exists(commitPath) &&
            result.ReadObservation.Volume == plan.Volume &&
            result.ReadObservation.SourceContentOpenCount == 1 &&
            result.ReadObservation.MetaContentOpenCount == 1 &&
            result.ReadObservation.SourceContentBytesScheduled == fixture.SceneLength &&
            result.ReadObservation.MetaContentBytesScheduled == fixture.SceneMetaLength &&
            result.ReadObservation.PrefixBytesObservedWithinSourceStream == 4_096 &&
            result.ReadObservation.TerminalSourceIdentityCheckCount == 1 &&
            result.ReadObservation.TerminalMetaIdentityOpenCount == 1 &&
            !resolvedLeafNames.Contains("001-script.cs") &&
            !resolvedLeafNames.Contains("001-script.cs.meta") &&
            !resolvedLeafNames.Contains("002-material.asset") &&
            !resolvedLeafNames.Contains("002-material.asset.meta") &&
            !resolvedLeafNames.Contains("003-small-scene.unity") &&
            !resolvedLeafNames.Contains("003-small-scene.unity.meta") &&
            !routeText.Contains(paths.ProjectRoot, StringComparison.Ordinal) &&
            !routeText.Contains("Assets/", StringComparison.Ordinal) &&
            fixture.Records.All(record =>
                record.Guid == null ||
                !routeText.Contains(record.Guid, StringComparison.Ordinal)) &&
            !routeText.Contains(fixture.ScenePrefix, StringComparison.Ordinal) &&
            !routeText.Contains("GeneratedProjectionCode", StringComparison.Ordinal) &&
            !routeText.Contains("m_Name", StringComparison.Ordinal),
            "The two-tier route owners, read observations, or pair binding were invalid.");
        RequireNoOwnedPublicationStaging(fixture.Dataset.CaptureRoot);
    }

    private static void LargeYamlRequiresAutomaticStrongIdentityAndPrefixAdmission(
        ProjectServicePaths paths)
    {
        using (var fixture = SourceDatasetFixture.Create(paths, "large-yaml"))
        {
            var materializer = new ProjectionRouteEvidenceMaterializer(
                paths,
                () => fixture.Settings);
            var result = materializer.MaterializeAndPublish(
                fixture.Dataset.DatasetDirectory,
                fixture.Dataset.ManifestSha256);
            var large = result.RouteEvidence.Records.Single(value =>
                value.RouteOwner == IndexWorkerProductionRouteOwners.LargeYamlV4);
            Require(
                large.YamlPrefixAdmission == RebuildProjectionPrefixAdmission.Admitted &&
                fixture.SceneLength >= fixture.Settings.ParallelActivationThresholdBytes &&
                fixture.SceneLength >= 256L * 1024 * 1024,
                "The generated large YAML did not prove the production V4 admission boundary.");
        }

        using (var rejected = SourceDatasetFixture.Create(
                   paths,
                   "prefix-rejected",
                   structuredScenePrefix: false))
        {
            var materializer = new ProjectionRouteEvidenceMaterializer(
                paths,
                () => rejected.Settings);
            ExpectCode(
                () => materializer.MaterializeAndPublish(
                    rejected.Dataset.DatasetDirectory,
                    rejected.Dataset.ManifestSha256),
                "projection_route_evidence_v4_not_admitted");
        }

        using (var weak = SourceDatasetFixture.Create(paths, "weak-identity"))
        {
            var materializer = new ProjectionRouteEvidenceMaterializer(
                paths,
                () => weak.Settings,
                forceWeakSourceIdentity: true);
            ExpectAnyContractFailure(
                () => materializer.MaterializeAndPublish(
                    weak.Dataset.DatasetDirectory,
                    weak.Dataset.ManifestSha256));
        }
    }

    private static void OffAndManualSettingsFailClosedWithoutPair(
        ProjectServicePaths paths)
    {
        foreach (var mode in new[]
                 {
                     IndexWorkerAttemptSettingsHandoff.OffMode,
                     IndexWorkerAttemptSettingsHandoff.ManualOnlyMode
                 })
        {
            using var fixture = SourceDatasetFixture.Create(paths, "mode-" + mode);
            var settings = RebuildProjectionInputContractTests.CreateSettings(mode: mode);
            var resourceProbeCalled = false;
            var materializer = new ProjectionRouteEvidenceMaterializer(
                paths,
                () => settings,
                reparseProbe: _ =>
                {
                    resourceProbeCalled = true;
                    return false;
                });
            ExpectCode(
                () => materializer.MaterializeAndPublish(
                    fixture.Dataset.DatasetDirectory,
                    fixture.Dataset.ManifestSha256),
                "projection_route_evidence_mode_unsupported");
            Require(
                !resourceProbeCalled && !File.Exists(Path.Combine(
                    fixture.Dataset.CaptureRoot,
                    ProjectionEvidencePairCodec.CommitFileName)),
                "A non-automatic settings mode published a committed pair.");
        }
    }

    private static void SourceMetaDriftAndSettingsDriftFailClosed(
        ProjectServicePaths paths)
    {
        using (var fixture = SourceDatasetFixture.Create(paths, "source-drift"))
        {
            File.AppendAllText(fixture.ScenePath, "drift\n", Encoding.UTF8);
            var materializer = new ProjectionRouteEvidenceMaterializer(
                paths,
                () => fixture.Settings);
            ExpectAnyContractFailure(
                () => materializer.MaterializeAndPublish(
                    fixture.Dataset.DatasetDirectory,
                    fixture.Dataset.ManifestSha256));
            Require(
                !File.Exists(Path.Combine(
                    fixture.Dataset.CaptureRoot,
                    ProjectionEvidencePairCodec.CommitFileName)),
                "A source lock drift published a committed pair.");
        }

        using (var fixture = SourceDatasetFixture.Create(paths, "meta-drift"))
        {
            File.AppendAllText(fixture.ScenePath + ".meta", "# drift\n", Encoding.UTF8);
            var materializer = new ProjectionRouteEvidenceMaterializer(
                paths,
                () => fixture.Settings);
            ExpectAnyContractFailure(
                () => materializer.MaterializeAndPublish(
                    fixture.Dataset.DatasetDirectory,
                    fixture.Dataset.ManifestSha256));
            Require(
                !File.Exists(Path.Combine(
                    fixture.Dataset.CaptureRoot,
                    ProjectionEvidencePairCodec.CommitFileName)),
                "A meta lock drift published a committed pair.");
        }

        using (var fixture = SourceDatasetFixture.Create(
                   paths,
                   "guid-mismatch",
                   records => records.Select((record, index) => index == 3
                       ? record with { Guid = "91000000000000000000000000000009" }
                       : record).ToArray()))
        {
            var materializer = new ProjectionRouteEvidenceMaterializer(
                paths,
                () => fixture.Settings);
            ExpectCode(
                () => materializer.MaterializeAndPublish(
                    fixture.Dataset.DatasetDirectory,
                    fixture.Dataset.ManifestSha256),
                "projection_route_evidence_guid_mismatch");
            Require(
                !File.Exists(Path.Combine(
                    fixture.Dataset.CaptureRoot,
                    ProjectionEvidencePairCodec.CommitFileName)),
                "A candidate GUID mismatch published a committed pair.");
        }

        using (var fixture = SourceDatasetFixture.Create(paths, "settings-drift"))
        {
            var calls = 0;
            var drifted = RebuildProjectionInputContractTests.CreateSettings(
                projectId: "00000000-0000-4000-8000-000000000999");
            var materializer = new ProjectionRouteEvidenceMaterializer(
                paths,
                () => ++calls == 1 ? fixture.Settings : drifted);
            ExpectCode(
                () => materializer.MaterializeAndPublish(
                    fixture.Dataset.DatasetDirectory,
                    fixture.Dataset.ManifestSha256),
                "projection_route_evidence_settings_drift");
            Require(
                !File.Exists(Path.Combine(
                    fixture.Dataset.CaptureRoot,
                    ProjectionEvidencePairCodec.CommitFileName)),
                "Settings drift published a committed pair.");
        }

        using (var fixture = SourceDatasetFixture.Create(paths, "plan-settings-drift"))
        {
            var calls = 0;
            var drifted = RebuildProjectionInputContractTests.CreateSettings(
                projectId: "00000000-0000-4000-8000-000000000998");
            fixture.HideSources();
            try
            {
                var planner = new ProjectionRouteEvidencePlanner(
                    paths,
                    () => ++calls == 1 ? fixture.Settings : drifted);
                ExpectCode(
                    () => planner.Plan(
                        fixture.Dataset.DatasetDirectory,
                        fixture.Dataset.ManifestSha256),
                    "projection_route_evidence_settings_drift");
            }
            finally
            {
                fixture.RestoreSources();
            }

            Require(
                !File.Exists(Path.Combine(
                    fixture.Dataset.CaptureRoot,
                    ProjectionEvidencePairCodec.CommitFileName)),
                "Source-free planner settings drift published a committed pair.");
        }

        using (var fixture = SourceDatasetFixture.Create(paths, "terminal-source-drift"))
        {
            var changed = false;
            var materializer = new ProjectionRouteEvidenceMaterializer(
                paths,
                () => fixture.Settings,
                beforeFinalSourceValidation: sourcePath =>
                {
                    if (!changed && string.Equals(
                            sourcePath,
                            fixture.ScenePath,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        File.AppendAllText(sourcePath, "terminal drift\n", Encoding.UTF8);
                        changed = true;
                    }
                });
            ExpectCode(
                () => materializer.MaterializeAndPublish(
                    fixture.Dataset.DatasetDirectory,
                    fixture.Dataset.ManifestSha256),
                "projection_route_evidence_source_failed");
            Require(
                changed && !File.Exists(Path.Combine(
                    fixture.Dataset.CaptureRoot,
                    ProjectionEvidencePairCodec.CommitFileName)),
                "Terminal source drift published a committed pair.");
        }

        using (var fixture = SourceDatasetFixture.Create(paths, "terminal-meta-drift"))
        {
            var changed = false;
            var materializer = new ProjectionRouteEvidenceMaterializer(
                paths,
                () => fixture.Settings,
                beforeFinalSourceValidation: sourcePath =>
                {
                    if (!changed && string.Equals(
                            sourcePath,
                            fixture.ScenePath,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        File.AppendAllText(sourcePath + ".meta", "# terminal drift\n",
                            Encoding.UTF8);
                        changed = true;
                    }
                });
            ExpectCode(
                () => materializer.MaterializeAndPublish(
                    fixture.Dataset.DatasetDirectory,
                    fixture.Dataset.ManifestSha256),
                "projection_route_evidence_meta_drift");
            Require(
                changed && !File.Exists(Path.Combine(
                    fixture.Dataset.CaptureRoot,
                    ProjectionEvidencePairCodec.CommitFileName)),
                "Terminal candidate meta drift published a committed pair.");
        }
    }

    private static void PartialDuplicateAndOwnershipPairInputsFailClosed(
        ProjectServicePaths paths)
    {
        using var fixture = SourceDatasetFixture.Create(paths, "pair-boundary");
        var datasetPaths = new RepresentativeDatasetPaths(
            paths.ProjectRoot,
            fixture.Dataset.DatasetDirectory);
        var settingsPath = Path.Combine(
            fixture.Dataset.CaptureRoot,
            RebuildProjectionExecutionArtifactCodec.SettingsFileName);
        var routePath = Path.Combine(
            fixture.Dataset.CaptureRoot,
            RebuildProjectionExecutionArtifactCodec.RouteEvidenceFileName);
        ExpectCode(
            () => ProjectionEvidencePairCodec.ReadCommitted(datasetPaths),
            "rebuild_projection_settings_invalid");
        RebuildProjectionExecutionArtifactCodec.WriteSettings(settingsPath, fixture.Settings);
        ExpectCode(
            () => ProjectionEvidencePairCodec.ReadCommitted(datasetPaths),
            "rebuild_projection_route_evidence_invalid");
        File.Delete(settingsPath);

        var materializer = new ProjectionRouteEvidenceMaterializer(
            paths,
            () => fixture.Settings);
        _ = materializer.MaterializeAndPublish(
            fixture.Dataset.DatasetDirectory,
            fixture.Dataset.ManifestSha256);
        var commitPath = ProjectionEvidencePairCodec.CommitPath(datasetPaths);
        var originalCommit = File.ReadAllBytes(commitPath);
        File.WriteAllText(
            commitPath,
            "{\"schema\":\"" + ProjectionEvidencePairCommit.ExpectedSchema +
            "\",\"schema\":\"duplicate\"}\n",
            new UTF8Encoding(false));
        ExpectCode(
            () => ProjectionEvidencePairCodec.ReadCommitted(datasetPaths),
            "projection_pair_commit_invalid");
        File.WriteAllBytes(commitPath, originalCommit);

        ExpectCode(
            () => materializer.MaterializeAndPublish(
                fixture.Dataset.DatasetDirectory,
                fixture.Dataset.ManifestSha256),
            "projection_evidence_pair_exists");
        Require(File.Exists(routePath), "The committed route artifact was unexpectedly removed.");

        using var cleanup = SourceDatasetFixture.Create(paths, "cleanup-failure");
        var cleanupEvidence = RebuildProjectionInputContractTests.CreateRouteEvidence(
            cleanup.Dataset,
            cleanup.Records,
            cleanup.Settings);
        ExpectAnyContractFailure(() => ProjectionEvidencePairCodec.Publish(
            new RepresentativeDatasetPaths(
                paths.ProjectRoot,
                cleanup.Dataset.DatasetDirectory),
            cleanup.Settings,
            cleanupEvidence,
            staging => File.WriteAllText(
                Path.Combine(staging, "cleanup-blocker"),
                "owned",
                Encoding.ASCII)));
        Require(
            !File.Exists(Path.Combine(
                cleanup.Dataset.CaptureRoot,
                ProjectionEvidencePairCodec.CommitFileName)) &&
            !File.Exists(Path.Combine(
                cleanup.Dataset.CaptureRoot,
                RebuildProjectionExecutionArtifactCodec.SettingsFileName)) &&
            !File.Exists(Path.Combine(
                cleanup.Dataset.CaptureRoot,
                RebuildProjectionExecutionArtifactCodec.RouteEvidenceFileName)),
            "A staging cleanup failure left an acceptable evidence pair.");
        RequireNoOwnedPublicationStaging(cleanup.Dataset.CaptureRoot);

        using var cancelled = SourceDatasetFixture.Create(paths, "publish-cancelled");
        var cancelledEvidence = RebuildProjectionInputContractTests.CreateRouteEvidence(
            cancelled.Dataset,
            cancelled.Records,
            cancelled.Settings);
        using var cancellation = new CancellationTokenSource();
        try
        {
            ProjectionEvidencePairCodec.Publish(
                new RepresentativeDatasetPaths(
                    paths.ProjectRoot,
                    cancelled.Dataset.DatasetDirectory),
                cancelled.Settings,
                cancelledEvidence,
                beforeStagingCleanup: _ => cancellation.Cancel(),
                cancellationToken: cancellation.Token);
        }
        catch (OperationCanceledException)
        {
        }
        Require(
            !File.Exists(Path.Combine(
                cancelled.Dataset.CaptureRoot,
                ProjectionEvidencePairCodec.CommitFileName)) &&
            !File.Exists(Path.Combine(
                cancelled.Dataset.CaptureRoot,
                RebuildProjectionExecutionArtifactCodec.SettingsFileName)) &&
            !File.Exists(Path.Combine(
                cancelled.Dataset.CaptureRoot,
                RebuildProjectionExecutionArtifactCodec.RouteEvidenceFileName)),
            "Terminal publication cancellation left an acceptable evidence pair.");
        RequireNoOwnedPublicationStaging(cancelled.Dataset.CaptureRoot);
    }

    private static void CancellationAndContainmentFailClosed(ProjectServicePaths paths)
    {
        using (var fixture = SourceDatasetFixture.Create(paths, "cancelled"))
        using (var cancellation = new CancellationTokenSource())
        {
            cancellation.Cancel();
            var materializer = new ProjectionRouteEvidenceMaterializer(
                paths,
                () => fixture.Settings);
            try
            {
                _ = materializer.MaterializeAndPublish(
                    fixture.Dataset.DatasetDirectory,
                    fixture.Dataset.ManifestSha256,
                    cancellation.Token);
            }
            catch (OperationCanceledException)
            {
            }

            Require(
                !File.Exists(Path.Combine(
                    fixture.Dataset.CaptureRoot,
                    ProjectionEvidencePairCodec.CommitFileName)),
                "Cancellation left an accepted pair marker.");
        }

        using (var timedOut = SourceDatasetFixture.Create(paths, "timed-out"))
        {
            var materializer = new ProjectionRouteEvidenceMaterializer(
                paths,
                () => timedOut.Settings,
                hardRunBound: TimeSpan.FromMilliseconds(1));
            ExpectCancellationOrContractFailure(
                () => materializer.MaterializeAndPublish(
                    timedOut.Dataset.DatasetDirectory,
                    timedOut.Dataset.ManifestSha256));
            Require(
                !File.Exists(Path.Combine(
                    timedOut.Dataset.CaptureRoot,
                    ProjectionEvidencePairCodec.CommitFileName)),
                "The bounded timeout left an accepted pair marker.");
        }

        using (var escape = SourceDatasetFixture.Create(
                   paths,
                   "escape",
                   records => new[]
                    {
                        records[0] with { LogicalPath = "Assets/../Packages/escape.cs" },
                        records[1],
                        records[2],
                        records[3]
                   }))
        {
            var materializerEscape = new ProjectionRouteEvidenceMaterializer(
                paths,
                () => escape.Settings);
            ExpectAnyContractFailure(
                () => materializerEscape.MaterializeAndPublish(
                    escape.Dataset.DatasetDirectory,
                    escape.Dataset.ManifestSha256));
        }

        using (var duplicate = SourceDatasetFixture.Create(
                   paths,
                   "duplicate",
                   records => new[] { records[0], records[0], records[3] }))
        {
            var materializerDuplicate = new ProjectionRouteEvidenceMaterializer(
                paths,
                () => duplicate.Settings);
            ExpectAnyContractFailure(
                () => materializerDuplicate.MaterializeAndPublish(
                    duplicate.Dataset.DatasetDirectory,
                duplicate.Dataset.ManifestSha256));
        }

        using (var reparse = SourceDatasetFixture.Create(paths, "reparse-probe"))
        {
            var materializer = new ProjectionRouteEvidenceMaterializer(
                paths,
                () => reparse.Settings,
                reparseProbe: path => string.Equals(
                    Path.GetFileName(path),
                    "004-scene.unity",
                    StringComparison.OrdinalIgnoreCase));
            ExpectCode(
                () => materializer.MaterializeAndPublish(
                    reparse.Dataset.DatasetDirectory,
                    reparse.Dataset.ManifestSha256),
                "projection_route_evidence_reparse_boundary");
            Require(
                !File.Exists(Path.Combine(
                    reparse.Dataset.CaptureRoot,
                    ProjectionEvidencePairCodec.CommitFileName)),
                "A reparse boundary left an accepted pair marker.");
        }

        using (var ancestor = SourceDatasetFixture.Create(
                   paths,
                   "reparse-ancestor",
                   scopeRoot: "Assets/ProjectionRouteEvidence/reparse-ancestor"))
        {
            var materializer = new ProjectionRouteEvidenceMaterializer(
                paths,
                () => ancestor.Settings,
                reparseProbe: path => string.Equals(
                    Path.GetFileName(path),
                    "ProjectionRouteEvidence",
                    StringComparison.OrdinalIgnoreCase));
            ExpectCode(
                () => materializer.MaterializeAndPublish(
                    ancestor.Dataset.DatasetDirectory,
                    ancestor.Dataset.ManifestSha256),
                "projection_route_evidence_reparse_boundary");
            Require(
                !File.Exists(Path.Combine(
                    ancestor.Dataset.CaptureRoot,
                    ProjectionEvidencePairCodec.CommitFileName)),
                "An ancestor reparse boundary left an accepted pair marker.");
        }

        using (var excluded = SourceDatasetFixture.Create(
                   paths,
                   "excluded",
                   excludes: new[] { "Assets/ProjectionRouteEvidence/excluded" }))
        {
            var sourcePathResolved = false;
            var materializer = new ProjectionRouteEvidenceMaterializer(
                paths,
                () => excluded.Settings,
                reparseProbe: _ =>
                {
                    sourcePathResolved = true;
                    return false;
                });
            ExpectAnyContractFailure(
                () => materializer.MaterializeAndPublish(
                    excluded.Dataset.DatasetDirectory,
                    excluded.Dataset.ManifestSha256));
            Require(
                !sourcePathResolved && !File.Exists(Path.Combine(
                    excluded.Dataset.CaptureRoot,
                    ProjectionEvidencePairCodec.CommitFileName)),
                "An excluded Dataset record reached source resolution or publication.");
        }
    }

    private static ProjectServiceContractException ExpectCode(
        Action action,
        string code)
    {
        try
        {
            action();
        }
        catch (ProjectServiceContractException exception) when (exception.Code == code)
        {
            return exception;
        }

        throw new InvalidOperationException("Expected contract code " + code + ".");
    }

    private static void ExpectAnyContractFailure(Action action)
    {
        try
        {
            action();
        }
        catch (ProjectServiceContractException)
        {
            return;
        }

        throw new InvalidOperationException("Expected a fail-closed contract error.");
    }

    private static void ExpectCancellationOrContractFailure(Action action)
    {
        try
        {
            action();
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (ProjectServiceContractException)
        {
            return;
        }

        throw new InvalidOperationException(
            "Expected cancellation or a fail-closed contract error.");
    }

    private static long ToMicroseconds(Stopwatch stopwatch) =>
        Math.Max(1, stopwatch.ElapsedTicks * 1_000_000L / Stopwatch.Frequency);

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void RequireNoOwnedPublicationStaging(string captureRoot)
    {
        Require(
            !Directory.EnumerateFileSystemEntries(captureRoot)
                .Select(Path.GetFileName)
                .Any(value => value != null && value.StartsWith(
                    ".projection-evidence-",
                    StringComparison.Ordinal)),
            "Projection evidence publication left current-invocation staging behind.");
    }

    private sealed class SourceDatasetFixture : IDisposable
    {
        private readonly string sourceRoot;
        private readonly string hiddenSourceRoot;
        private readonly IReadOnlyList<string> deterministicSourcePaths;
        private bool disposed;
        private bool sourcesHidden;

        private SourceDatasetFixture(
            RebuildProjectionInputContractTests.OwnedDatasetFixture dataset,
            IndexWorkerAttemptSettingsHandoff settings,
            string sourceRoot,
            IReadOnlyList<RepresentativeDatasetRecord> records,
            IReadOnlyList<string> deterministicSourcePaths,
            string scenePath,
            string scenePrefix,
            long sceneLength,
            long sceneMetaLength)
        {
            Dataset = dataset;
            Settings = settings;
            this.sourceRoot = sourceRoot;
            hiddenSourceRoot = sourceRoot + ".hidden";
            this.deterministicSourcePaths = deterministicSourcePaths;
            Records = records;
            ScenePath = scenePath;
            ScenePrefix = scenePrefix;
            SceneLength = sceneLength;
            SceneMetaLength = sceneMetaLength;
        }

        public RebuildProjectionInputContractTests.OwnedDatasetFixture Dataset { get; }

        public IndexWorkerAttemptSettingsHandoff Settings { get; }

        public IReadOnlyList<RepresentativeDatasetRecord> Records { get; private set; }

        public string ScenePath { get; }

        public string ScenePrefix { get; }

        public long SceneLength { get; }

        public long SceneMetaLength { get; }

        public static SourceDatasetFixture Create(
            ProjectServicePaths paths,
            string name,
            Func<IReadOnlyList<RepresentativeDatasetRecord>,
                IReadOnlyList<RepresentativeDatasetRecord>>? mutateRecords = null,
            bool structuredScenePrefix = true,
            IReadOnlyList<string>? excludes = null,
            string scopeRoot = "Assets")
        {
            var settings = RebuildProjectionInputContractTests.CreateSettings(
                projectId: ProjectId(name));
            var dataset = RebuildProjectionInputContractTests.OwnedDatasetFixture.Create(
                paths,
                "route-evidence-" + name);
            var sourceRoot = Path.Combine(
                paths.ProjectRoot,
                "Assets",
                "ProjectionRouteEvidence",
                name);
            Directory.CreateDirectory(sourceRoot);
            try
            {
                var codePath = Path.Combine(sourceRoot, "001-script.cs");
                var ordinaryPath = Path.Combine(sourceRoot, "002-material.asset");
                var smallScenePath = Path.Combine(sourceRoot, "003-small-scene.unity");
                var scenePath = Path.Combine(sourceRoot, "004-scene.unity");
                var codeGuid = "91000000000000000000000000000001";
                var ordinaryGuid = "91000000000000000000000000000002";
                var smallSceneGuid = "91000000000000000000000000000003";
                var sceneGuid = "91000000000000000000000000000004";
                File.WriteAllText(
                    codePath,
                    "sealed class GeneratedProjectionCode {}\n",
                    new UTF8Encoding(false, true));
                File.WriteAllText(
                    ordinaryPath,
                    "%YAML 1.1\n--- !u!21 &1\nMaterial:\n  m_Name: Generated\n",
                    new UTF8Encoding(false, true));
                File.WriteAllText(
                    smallScenePath,
                    "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
                    "--- !u!1 &1\nGameObject:\n  m_Name: SmallGeneratedScene\n",
                    new UTF8Encoding(false, true));
                var scenePrefix = structuredScenePrefix
                    ? "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
                      "--- !u!1 &1\nGameObject:\n  m_Name: GeneratedScene\n"
                    : "not a structured Unity YAML document\n";
                using (var stream = new FileStream(
                           scenePath,
                           FileMode.CreateNew,
                           FileAccess.Write,
                           FileShare.Read,
                           64 * 1024,
                           FileOptions.WriteThrough))
                {
                    var bytes = Encoding.UTF8.GetBytes(scenePrefix);
                    stream.Write(bytes);
                    stream.SetLength(settings.ParallelActivationThresholdBytes);
                    stream.Flush(flushToDisk: true);
                }

                WriteMeta(codePath, codeGuid);
                WriteMeta(ordinaryPath, ordinaryGuid);
                WriteMeta(smallScenePath, smallSceneGuid);
                WriteMeta(scenePath, sceneGuid);
                var ordinaryRecord = CreateRecord(
                    "Assets/ProjectionRouteEvidence/" + name + "/002-material.asset",
                    "unity_yaml_v1",
                    "yaml_candidate",
                    ordinaryGuid,
                    ordinaryPath);
                ordinaryRecord = ordinaryRecord with
                {
                    Source = new RepresentativeDatasetContentLock(
                        settings.ParallelActivationThresholdBytes,
                        ordinaryRecord.Source!.Sha256)
                };
                IReadOnlyList<RepresentativeDatasetRecord> records = new[]
                {
                    CreateRecord(
                        "Assets/ProjectionRouteEvidence/" + name + "/001-script.cs",
                        "opaque_identity_v1",
                        "code_target",
                        codeGuid,
                        codePath),
                    ordinaryRecord,
                    CreateRecord(
                        "Assets/ProjectionRouteEvidence/" + name +
                        "/003-small-scene.unity",
                        "unity_yaml_v1",
                        "yaml_candidate",
                        smallSceneGuid,
                        smallScenePath),
                    CreateRecord(
                        "Assets/ProjectionRouteEvidence/" + name + "/004-scene.unity",
                        "unity_yaml_v1",
                        "yaml_candidate",
                        sceneGuid,
                        scenePath)
                };
                if (scopeRoot != "Assets")
                {
                    records = records.Select(record => record with
                    {
                        ScopeRoot = scopeRoot
                    }).ToArray();
                }
                if (mutateRecords != null)
                {
                    records = mutateRecords(records);
                }
                dataset.Publish(
                    records,
                    excludes: excludes,
                    logicalRoots: new[] { scopeRoot });
                return new SourceDatasetFixture(
                    dataset,
                    settings,
                    sourceRoot,
                    records,
                    new[] { codePath, ordinaryPath, smallScenePath },
                    scenePath,
                    scenePrefix,
                    new FileInfo(scenePath).Length,
                    new FileInfo(scenePath + ".meta").Length);
            }
            catch
            {
                if (Directory.Exists(sourceRoot))
                {
                    Directory.Delete(sourceRoot, recursive: true);
                }

                dataset.Dispose();
                throw;
            }
        }

        public void HideSources()
        {
            Require(!sourcesHidden && Directory.Exists(sourceRoot),
                "Generated sources cannot be hidden in their current state.");
            Directory.Move(sourceRoot, hiddenSourceRoot);
            sourcesHidden = true;
        }

        public void RestoreSources()
        {
            if (!sourcesHidden)
            {
                return;
            }

            Directory.Move(hiddenSourceRoot, sourceRoot);
            sourcesHidden = false;
        }

        public void DeleteDeterministicResources()
        {
            Require(!sourcesHidden, "Generated sources must be restored before deletion.");
            foreach (var sourcePath in deterministicSourcePaths)
            {
                File.Delete(sourcePath);
                File.Delete(sourcePath + ".meta");
                Require(!File.Exists(sourcePath) && !File.Exists(sourcePath + ".meta"),
                    "A generated deterministic resource was not removed.");
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            Dataset.Dispose();
            if (Directory.Exists(hiddenSourceRoot))
            {
                Directory.Delete(hiddenSourceRoot, recursive: true);
            }
            if (Directory.Exists(sourceRoot))
            {
                Directory.Delete(sourceRoot, recursive: true);
            }
        }

        private static RepresentativeDatasetRecord CreateRecord(
            string logicalPath,
            string provider,
            string resourceClass,
            string guid,
            string sourcePath)
        {
            var source = ReadLock(sourcePath);
            var meta = ReadLock(sourcePath + ".meta");
            return new RepresentativeDatasetRecord(
                logicalPath,
                "Assets",
                ManifestRecordState.Indexed,
                provider,
                resourceClass,
                guid,
                source,
                meta,
                FailureCode: null);
        }

        private static RepresentativeDatasetContentLock ReadLock(string path)
        {
            using var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                64 * 1024,
                FileOptions.SequentialScan);
            return new RepresentativeDatasetContentLock(
                stream.Length,
                Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant());
        }

        private static void WriteMeta(string sourcePath, string guid)
        {
            File.WriteAllText(
                sourcePath + ".meta",
                "fileFormatVersion: 2\nguid: " + guid +
                "\nNativeFormatImporter:\n  externalObjects: {}\n",
                new UTF8Encoding(false, true));
        }

        private static string ProjectId(string name) =>
            "00000000-0000-4000-8000-" +
            (BitConverter.ToUInt32(SHA256.HashData(Encoding.UTF8.GetBytes(name)), 0) %
                1_000_000_000_000L).ToString("D12", CultureInfo.InvariantCulture);
    }
}
