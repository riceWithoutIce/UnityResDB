namespace Rice.UnityResDB.ProjectService;

internal static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            if (args.Length != 0 && string.Equals(
                    args[0],
                    ProjectionRouteEvidencePlanningCommand.Command,
                    StringComparison.Ordinal))
            {
                return ProjectionRouteEvidencePlanningCommand.Run(args[1..]);
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    ProjectionRouteEvidenceMaterializationCommand.Command,
                    StringComparison.Ordinal))
            {
                return ProjectionRouteEvidenceMaterializationCommand.Run(args[1..]);
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    RebuildProjectionExecutionCommand.Command,
                    StringComparison.Ordinal))
            {
                return RebuildProjectionExecutionCommand.Run(args[1..]);
            }

            if (args.Length != 0 &&
                RepresentativeProjectCommandDispatcher.IsSupportedCommand(args[0]))
            {
                return RepresentativeProjectCommandDispatcher.Run(args[0], args[1..]);
            }

            if (args.Length != 0 && string.Equals(args[0], "service", StringComparison.Ordinal))
            {
                var service = ServiceOptions.Parse(args[1..]);
                return ProjectServiceRuntime.RunHostAsync(service.ProjectRoot)
                    .GetAwaiter()
                    .GetResult();
            }

            if (args.Length != 0 && string.Equals(args[0], "worker", StringComparison.Ordinal))
            {
                var worker = WorkerOptions.Parse(args[1..]);
                return ProjectServiceRuntime.RunWorkerAsync(
                        worker.ProjectRoot,
                        worker.RequestPath,
                        worker.Production,
                        worker.RunId)
                    .GetAwaiter()
                    .GetResult();
            }

            if (args.Length != 0 && string.Equals(args[0], "fast-worker", StringComparison.Ordinal))
            {
                var worker = FastWorkerOptions.Parse(args[1..]);
                return ProjectServiceRuntime.RunFastWorkerAsync(
                        worker.ProjectRoot,
                        worker.HandoffPath,
                        worker.Production,
                        worker.RunId)
                    .GetAwaiter()
                    .GetResult();
            }

            if (args.Length != 0 && string.Equals(args[0], "focused-lifecycle", StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = ExternalControlContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused lifecycle fixtures: {fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-worker-terminal-convergence",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = ExternalControlContractTests.RunWorkerTerminalConvergenceFocused(
                    focusedPaths);
                Console.WriteLine(
                    $"Focused Worker terminal convergence fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(args[0], "focused-host", StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = ProductionHostContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused host fixtures: {fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(args[0], "focused-timing", StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = IndexJobPhaseTimingContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused timing fixtures: {fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-identity-only-lane",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = IndexWorkerContractTests.RunIdentityOnlyFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused identity-only lane fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-ordinary-yaml-single-stream",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = IndexWorkerContractTests
                    .RunOrdinaryYamlSingleStreamFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused ordinary YAML single-stream fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-rebuild-measurement",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = RebuildMeasurementContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused rebuild measurement fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-source-evidence-schema",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = SourceEvidenceSchemaContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Source Evidence schema fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-source-epoch-kernel",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = SourceEpochKernelContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Source Epoch kernel fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-source-epoch-worker-gate",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = SourceEpochWorkerGateContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Source Epoch Worker gate fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-fast-route-integration",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = FastRouteIntegrationContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Fast route integration fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-fast-full-rebuild-integration",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = FastFullRebuildIntegrationContractTests.RunFocused(
                    focusedPaths);
                Console.WriteLine(
                    $"Focused Fast Full Rebuild integration fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-full-rebuild-v1",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = FullRebuildV1ContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Full Rebuild v1 fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-coverage-timing-closure",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = CoverageTimingClosureContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused coverage/timing closure fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-fast-production-activation",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = FastProductionActivationContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Fast production activation fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-fast-production-progress-repair",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = ExternalControlContractTests
                    .RunWorkerLiveWaitRepairFocused(focusedPaths)
                    .Concat(FastProductionActivationContractTests
                        .RunLiveProgressRepairFocused(focusedPaths))
                    .ToArray();
                Console.WriteLine(
                    $"Focused Fast production progress repair fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Length}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0], "focused-fast-terminal-repair", StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot, focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = ExternalControlContractTests
                    .RunFastTerminalRepairFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Fast terminal repair fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (!fixtures.All(value => value.Passed))
                {
                    return 1;
                }
                var adjacent = FastProductionActivationContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Adjacent Fast production activation fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-representative-v1-advisory",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var fixtures = RepresentativeV1RebuildAdvisoryContractTests.RunFocused(
                    focusedPaths,
                    sourceSnapshotSha256);
                Console.WriteLine(
                    $"Focused representative v1 advisory fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-rebuild-projection-input",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var inputFixtures = RebuildProjectionInputContractTests.RunFocused(
                    focusedPaths,
                    sourceSnapshotSha256);
                var regressionPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId + "-task032");
                regressionPaths.AssertOwned(regressionPaths.RunRoot);
                Directory.CreateDirectory(regressionPaths.RunRoot);
                var regressionFixtures = RebuildProjectionGateContractTests.RunFocused(
                    regressionPaths,
                    sourceSnapshotSha256);
                Console.WriteLine(
                    $"Focused rebuild projection input fixtures: " +
                    $"{inputFixtures.Count(value => value.Passed)}/{inputFixtures.Count}");
                Console.WriteLine(
                    $"Adjacent rebuild projection gate fixtures: " +
                    $"{regressionFixtures.Count(value => value.Passed)}/" +
                    $"{regressionFixtures.Count}");
                foreach (var fixture in inputFixtures.Concat(regressionFixtures)
                    .Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return inputFixtures.Concat(regressionFixtures)
                    .All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-rebuild-projection-gate",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var fixtures = RebuildProjectionGateContractTests.RunFocused(
                    focusedPaths,
                    sourceSnapshotSha256);
                Console.WriteLine(
                    $"Focused rebuild projection gate fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-rebuild-projection-execution",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var fixtures = RebuildProjectionExecutionContractTests.RunFocused(
                    focusedPaths,
                    sourceSnapshotSha256);
                Console.WriteLine(
                    $"Focused rebuild projection execution fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-integrated-dataset-route-capture",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var integrated = IntegratedDatasetRouteEvidenceContractTests
                    .RunFocused(focusedPaths);
                var manifest = RepresentativeDatasetManifestContractTests
                    .Run(focusedPaths);
                var ordinary = IndexWorkerContractTests
                    .RunOrdinaryYamlSingleStreamFocused(focusedPaths);
                var sourceEpoch = SourceEpochKernelContractTests
                    .RunFocused(focusedPaths);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var projection = RebuildProjectionInputContractTests.RunFocused(
                    focusedPaths, sourceSnapshotSha256);
                var fixtures = integrated.Concat(manifest).Concat(ordinary)
                    .Concat(sourceEpoch).Concat(projection).ToArray();
                Console.WriteLine(
                    $"Focused integrated Dataset route fixtures: " +
                    $"{integrated.Count(value => value.Passed)}/{integrated.Count}");
                Console.WriteLine(
                    $"Adjacent Dataset, ordinary, Source Epoch and projection fixtures: " +
                    $"{fixtures.Count(value => value.Passed) - integrated.Count(value => value.Passed)}/" +
                    $"{fixtures.Length - integrated.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-projection-route-evidence",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var routeFixtures = ProjectionRouteEvidenceMaterializerContractTests
                    .RunFocused(focusedPaths);
                var adjacentPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId + "-task033");
                adjacentPaths.AssertOwned(adjacentPaths.RunRoot);
                Directory.CreateDirectory(adjacentPaths.RunRoot);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var adjacentFixtures = RebuildProjectionInputContractTests.RunFocused(
                    adjacentPaths,
                    sourceSnapshotSha256);
                Console.WriteLine(
                    $"Focused projection route evidence fixtures: " +
                    $"{routeFixtures.Count(value => value.Passed)}/{routeFixtures.Count}");
                Console.WriteLine(
                    $"Adjacent rebuild projection input fixtures: " +
                    $"{adjacentFixtures.Count(value => value.Passed)}/{adjacentFixtures.Count}");
                foreach (var fixture in routeFixtures.Concat(adjacentFixtures)
                    .Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return routeFixtures.Concat(adjacentFixtures)
                    .All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-global-capacity-governor",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = GlobalCapacityGovernorContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused global capacity Governor fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-representative-observability",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = RepresentativeCaptureObservabilityContractTests.Run(focusedPaths)
                    .Concat(RepresentativeDatasetManifestContractTests.Run(focusedPaths))
                    .Concat(RepresentativeProjectEntryCompositionContractTests
                        .RunCaptureReceiptFocused(focusedPaths))
                    .ToArray();
                Console.WriteLine(
                    $"Focused representative observability fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Length}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-representative-contracts",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = RepresentativeDatasetManifestContractTests.Run(focusedPaths)
                    .Concat(RepresentativeProjectEntryCompositionContractTests.Run(focusedPaths))
                    .Concat(RepresentativeProjectEntryContractTests.Run(focusedPaths))
                    .ToArray();
                Console.WriteLine(
                    $"Focused representative fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Length}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            var options = PocOptions.Parse(args);
            var paths = new ProjectServicePaths(options.ProjectRoot, options.RunId);
            paths.AssertOwned(paths.RunRoot);
            paths.AssertOwned(paths.ReportRoot, allowReport: true);
            Directory.CreateDirectory(paths.RunRoot);
            Directory.CreateDirectory(paths.ReportRoot);
            var report = ContractTestSuite.Run(
                paths,
                options.RunId,
                Environment.GetEnvironmentVariable("PROJECT_SERVICE_RESDB_COMMIT") ?? "unknown",
                Environment.GetEnvironmentVariable("PROJECT_SERVICE_SOURCE_STATE") ?? "unknown");
            ContractReportWriter.Write(paths, report);
            Console.WriteLine(
                $"Project Service contract fixtures: {report.PassedCount}/{report.Fixtures.Count}");
            Console.WriteLine(
                $"Decision: {(report.Passed ? "ready_for_integration_c_service_host_slice" : "stop_and_fix_project_service_contract")}");
            Console.WriteLine($"Report Markdown: {Path.Combine(paths.ReportRoot, "report.md")}");
            return report.Passed ? 0 : 1;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

}

internal sealed record WorkerOptions(
    string ProjectRoot,
    string? RunId,
    bool Production,
    string RequestPath)
{
    public static WorkerOptions Parse(string[] args)
    {
        string? projectRoot = null;
        string? runId = null;
        string? mode = null;
        string? requestPath = null;
        for (var index = 0; index < args.Length; index++)
        {
            var option = args[index];
            var value = ReadValue(args, ref index, option);
            switch (option)
            {
                case "--project-root":
                    projectRoot = value;
                    break;
                case "--run-id":
                    runId = value;
                    break;
                case "--mode":
                    mode = value;
                    break;
                case "--request":
                    requestPath = value;
                    break;
                default:
                    throw new ArgumentException($"Unknown worker argument: {option}");
            }
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(mode);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestPath);
        if (mode is not ("poc" or "production") || (mode == "poc" && runId == null))
        {
            throw new ArgumentException("Worker mode or run identity is invalid.");
        }

        return new WorkerOptions(
            Path.GetFullPath(projectRoot),
            runId,
            mode == "production",
            Path.GetFullPath(requestPath));
    }

    private static string ReadValue(string[] args, ref int index, string option)
    {
        if (++index >= args.Length || string.IsNullOrWhiteSpace(args[index]))
        {
            throw new ArgumentException($"Missing value for {option}.");
        }

        return args[index];
    }
}

internal sealed record FastWorkerOptions(
    string ProjectRoot,
    string? RunId,
    bool Production,
    string HandoffPath)
{
    public static FastWorkerOptions Parse(string[] args)
    {
        string? projectRoot = null;
        string? runId = null;
        string? mode = null;
        string? handoffPath = null;
        for (var index = 0; index < args.Length; index++)
        {
            var option = args[index];
            if (++index >= args.Length || string.IsNullOrWhiteSpace(args[index]))
            {
                throw new ArgumentException($"Missing value for {option}.");
            }
            switch (option)
            {
                case "--project-root": projectRoot = args[index]; break;
                case "--run-id": runId = args[index]; break;
                case "--mode": mode = args[index]; break;
                case "--handoff": handoffPath = args[index]; break;
                default: throw new ArgumentException($"Unknown Fast Worker argument: {option}");
            }
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(mode);
        ArgumentException.ThrowIfNullOrWhiteSpace(handoffPath);
        if (mode is not ("poc" or "production") || (mode == "poc" && runId == null))
        {
            throw new ArgumentException("Fast Worker mode or run identity is invalid.");
        }
        return new FastWorkerOptions(
            Path.GetFullPath(projectRoot),
            runId,
            mode == "production",
            Path.GetFullPath(handoffPath));
    }
}

internal sealed record ServiceOptions(string ProjectRoot)
{
    public static ServiceOptions Parse(string[] args)
    {
        if (args.Length != 2 || args[0] != "--project-root" ||
            string.IsNullOrWhiteSpace(args[1]))
        {
            throw new ArgumentException("Service requires exactly --project-root <path>.");
        }

        return new ServiceOptions(Path.GetFullPath(args[1]));
    }
}

internal sealed record PocOptions(string ProjectRoot, string RunId)
{
    public static PocOptions Parse(string[] args)
    {
        string? projectRoot = null;
        string? runId = null;
        for (var index = 0; index < args.Length; index++)
        {
            var value = args[index];
            if (value == "--project-root")
            {
                projectRoot = ReadValue(args, ref index, value);
            }
            else if (value == "--run-id")
            {
                runId = ReadValue(args, ref index, value);
            }
            else
            {
                throw new ArgumentException($"Unknown argument: {value}");
            }
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        return new PocOptions(Path.GetFullPath(projectRoot), runId);
    }

    private static string ReadValue(string[] args, ref int index, string option)
    {
        if (++index >= args.Length || string.IsNullOrWhiteSpace(args[index]))
        {
            throw new ArgumentException($"Missing value for {option}.");
        }

        return args[index];
    }
}
