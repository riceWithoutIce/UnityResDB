using System.Diagnostics;
using System.Text;
using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class FastProductionActivationContractTests
{
    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var results = new List<ContractFixtureResult>();
        results.AddRange(FastFullRebuildIntegrationContractTests.RunFocused(paths));
        results.Add(RunOne(paths, "external_fast_identity_uses_exclusive_index_slot",
            ExternalFastIdentityUsesExclusiveIndexSlot));
        results.Add(RunOne(paths, "production_fast_process_dispatches_without_request_v3",
            ProductionFastProcessDispatchesWithoutRequestV3));
        results.Add(RunOne(paths, "fast_live_progress_is_monotonic_and_source_bounded",
            FastLiveProgressIsMonotonicAndSourceBounded));
        return results;
    }

    public static IReadOnlyList<ContractFixtureResult> RunLiveProgressRepairFocused(
        ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return new[]
        {
            RunOne(
                paths,
                "fast_live_progress_is_monotonic_and_source_bounded",
                FastLiveProgressIsMonotonicAndSourceBounded)
        };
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
            return new ContractFixtureResult(name, true, ToMicroseconds(stopwatch), null);
        }
        catch (Exception exception)
        {
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void ExternalFastIdentityUsesExclusiveIndexSlot(ProjectServicePaths paths)
    {
        _ = paths;
        Require(
            ExternalControlProtocol.GetSlot("fast_full_rebuild_v1") == ExternalCommandSlot.Index &&
            SourceEpochWorkerFastHandoff.ExpectedCommandIdentity == "fast_full_rebuild_v1" &&
            SourceEpochWorkerFastHandoff.ExpectedProfileIdentity ==
                "fast_full_rebuild_profile_v1" &&
            FastFullRebuildWorkerResult.ExpectedSchema == "fast_full_rebuild_result_v1" &&
            FastFullRebuildWorkerResult.ExpectedSchema != IndexWorkerResult.ExpectedSchema,
            "Fast command, profile, result, and exclusive slot identities were conflated.");
    }

    private static void ProductionFastProcessDispatchesWithoutRequestV3(ProjectServicePaths paths)
    {
        const string includedLogical = "Assets/Task052ConfiguredGlob/Included.cs";
        const string excludedLogical = "Assets/AIWork/Task052ConfiguredGlob/Excluded.cs";
        var includedRoot = Path.Combine(paths.ProjectRoot, "Assets", "Task052ConfiguredGlob");
        var excludedRoot = Path.Combine(
            paths.ProjectRoot,
            "Assets",
            "AIWork",
            "Task052ConfiguredGlob");
        Require(
            !Directory.Exists(includedRoot) && !Directory.Exists(excludedRoot),
            "Production Fast owned Assets fixture admission expected=absent actual=present.");
        Directory.CreateDirectory(includedRoot);
        Directory.CreateDirectory(excludedRoot);
        try
        {
            var sourcePath = Path.Combine(includedRoot, "Included.cs");
            File.WriteAllText(
                sourcePath,
                "internal sealed class Task052Included {}\n",
                new UTF8Encoding(false, true));
            File.WriteAllText(
                sourcePath + ".meta",
                "fileFormatVersion: 2\nguid: 00000000000000000000000000000521\n",
                new UTF8Encoding(false, true));
            var excludedPath = Path.Combine(excludedRoot, "Excluded.cs");
            File.WriteAllText(
                excludedPath,
                "internal sealed class Task052Excluded {}\n",
                new UTF8Encoding(false, true));
            File.WriteAllText(
                excludedPath + ".meta",
                "fileFormatVersion: 2\nguid: 00000000000000000000000000000522\n",
                new UTF8Encoding(false, true));

            using var priorFixture = new FastRouteIntegrationContractTests.ProductionFixture(
                paths,
                "configured-glob-prior",
                NullSourceEpochProductionObserver.Instance);
            priorFixture.SeedPriorGeneration();
            var publisher = new Aggregator.ImmutableGenerationPublisher(
                paths.RunRoot,
                paths.PublicationRoot);
            var prior = publisher.ReadActive() ?? throw new InvalidOperationException(
                "Production Fast configured-glob prior generation expected=present actual=absent.");
            var projectId = Guid.NewGuid().ToString("D");
            var configuration = new ExternalProjectConfiguration(
                ExternalControlProtocol.ConfigurationSchema,
                new[] { "**/AIWork/**" },
                ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow),
                ExternalControlProtocol.ComputeInstanceId(paths.ProjectRoot, projectId),
                ExternalControlProtocol.LimitsProfile,
                ExternalControlProtocol.PackageVersion,
                projectId,
                ExternalControlProtocol.RequiredProviders,
                new[] { "Assets" },
                "2022.3.62f3");
            configuration.Validate(paths.ProjectRoot);
            var commandId = Guid.NewGuid().ToString("D");
            var result = ProductionFastFullRebuildJob.RunAsync(
                    paths,
                    configuration,
                    commandId,
                    typeof(ProjectServiceRuntime).Assembly.Location,
                    CancellationToken.None,
                    launchObserver: null,
                    duplicateLaunchRejected: null,
                    timing: null)
                .GetAwaiter()
                .GetResult();
            var jobId = "job-" + Guid.Parse(commandId).ToString("N");
            var fastPaths = new SourceEpochWorkerPaths(paths, jobId);
            var legacyPaths = new IndexWorkerPaths(paths, jobId);
            var handoff = IndexWorkerProtocol.ReadFastHandoff(
                paths,
                fastPaths.HandoffPath).Handoff;
            var binding = handoff.Validate(paths);
            var persisted = IndexWorkerProtocol.ReadFastResult(
                paths,
                fastPaths.ResultPath,
                handoff);
            var active = publisher.ReadActive();
            var database = active == null
                ? null
                : Aggregator.AggregatorDatabase.Inspect(active.DatabasePath);

            Require(
                result.Published,
                $"Production Fast configured-glob publication expected=true " +
                $"actual={result.Published}; outcome={result.Outcome}; reason={result.Reason}; " +
                $"recovered={result.Recovered}; active_generation_equal=" +
                $"{result.ActiveGenerationBefore == result.ActiveGenerationAfter}.");
            Require(
                persisted == result,
                "Production Fast persisted result equality expected=true actual=false.");
            Require(
                result.JobId == jobId,
                "Production Fast job identity equality expected=true actual=false.");
            Require(
                result.ProcessedRecords == 1,
                $"Production Fast processed record count expected=1 actual={result.ProcessedRecords}.");
            Require(
                result.TotalRecords == 1,
                $"Production Fast total record count expected=1 actual={result.TotalRecords}.");
            var actualRoots = handoff.SourceRoots.Select(value => value.LogicalRoot).ToArray();
            Require(
                actualRoots.SequenceEqual(configuration.Roots),
                $"Production Fast roots expected={string.Join(',', configuration.Roots)} " +
                $"actual={string.Join(',', actualRoots)}.");
            Require(
                handoff.ConfigurationSha256 == configuration.ConfigurationHash &&
                binding.ConfigurationHash == handoff.ScopeSha256,
                "Production Fast configured scope digest binding expected=true actual=false.");
            Require(
                handoff.Excludes.SequenceEqual(configuration.Excludes),
                $"Production Fast configured excludes expected={string.Join(',', configuration.Excludes)} " +
                $"actual={string.Join(',', handoff.Excludes)}.");
            Require(
                binding.Excludes.Count == 0,
                $"Production Fast kernel prefix exclude count expected=0 actual={binding.Excludes.Count}.");
            Require(
                database?.Assets.Select(value => value.SourcePath)
                    .SequenceEqual(new[] { includedLogical }) == true,
                $"Production Fast indexed logical paths expected={includedLogical} " +
                $"actual_count={database?.Assets.Count ?? -1}; excluded_present=" +
                $"{database?.Assets.Any(value => value.SourcePath == excludedLogical) ?? false}.");
            Require(
                result.ActiveGenerationBefore == prior.Generation &&
                active is not null && active.Generation == result.Generation &&
                result.ActiveGenerationAfter == active.Generation,
                "Production Fast generation closure expected=true actual=false.");
            Require(
                File.Exists(prior.DatabasePath) &&
                IndexWorkerProtocol.ComputeSha256(prior.DatabasePath) == prior.DatabaseSha256,
                "Production Fast prior generation readability expected=true actual=false.");
            Require(
                File.Exists(fastPaths.HandoffPath),
                "Production Fast handoff evidence expected=true actual=false.");
            Require(
                File.Exists(fastPaths.ResultPath),
                "Production Fast result evidence expected=true actual=false.");
            Require(
                !File.Exists(legacyPaths.RequestPath),
                "Production Fast legacy request-v3 absence expected=true actual=false.");
            Require(
                !File.Exists(legacyPaths.ResultPath),
                "Production Fast legacy result-v3 absence expected=true actual=false.");
            Require(
                File.Exists(fastPaths.ReceiptPath),
                "Production Fast receipt evidence expected=true actual=false.");
        }
        finally
        {
            if (Directory.Exists(includedRoot))
            {
                Directory.Delete(includedRoot, recursive: true);
            }
            if (Directory.Exists(excludedRoot))
            {
                Directory.Delete(excludedRoot, recursive: true);
            }
            Require(
                !Directory.Exists(includedRoot) && !Directory.Exists(excludedRoot),
                "Production Fast owned Assets fixture cleanup expected=removed actual=retained.");
        }
    }

    private static void FastLiveProgressIsMonotonicAndSourceBounded(ProjectServicePaths paths)
    {
        _ = paths;
        var observer = new FastFullRebuildProgressObserver();
        observer.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.InventoryCapture));
        var inventory = observer.Capture();
        observer.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.ManifestReady,
            TotalRecords: 7));
        observer.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.Progress,
            ProcessedRecords: 3,
            TotalRecords: 7));
        observer.Observe(new SourceEpochProductionObservation(
            SourceEpochProductionPhases.Progress,
            ProcessedRecords: 2,
            TotalRecords: 7));
        var active = observer.Capture();
        Require(
            inventory.Phase == "validating_manifest" && inventory.TotalRecords == 0 &&
            active.Phase == "building_candidate" && active.ProcessedRecords == 3 &&
            active.TotalRecords == 7,
            "Fast progress invented an early total or regressed live bounded work.");
    }

    private static long ToMicroseconds(Stopwatch stopwatch)
    {
        stopwatch.Stop();
        return checked(stopwatch.ElapsedTicks * 1_000_000L / Stopwatch.Frequency);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
