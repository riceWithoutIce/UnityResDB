namespace Rice.UnityResDB.ProjectService;

internal static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            if (args.Length != 0 && string.Equals(
                args[0],
                "representative-prepare-manifest",
                StringComparison.Ordinal))
            {
                return RunRepresentativeManifestPreparation(args[1..]);
            }

            if (args.Length != 0 && string.Equals(
                args[0],
                "representative-preflight",
                StringComparison.Ordinal))
            {
                var preflightOptions = RepresentativePreflightOptions.Parse(args[1..]);
                var result = RepresentativeProjectEntryHarness.Run(
                    preflightOptions.ProjectRoot,
                    preflightOptions.EvidencePath,
                    preflightOptions.ReportPath);
                Console.WriteLine(
                    $"Representative entry decision: {result.Decision}; " +
                    $"reasons={string.Join(',', result.ReasonCodes)}");
                return result.Ready ? 0 : 2;
            }

            if (args.Length != 0 && string.Equals(
                args[0],
                "representative-compose-entry",
                StringComparison.Ordinal))
            {
                return RunRepresentativeEntryComposition(args[1..]);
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

    private static int RunRepresentativeManifestPreparation(string[] args)
    {
        using var cancellation = new CancellationTokenSource();
        ConsoleCancelEventHandler cancelHandler = (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellation.Cancel();
        };
        Console.CancelKeyPress += cancelHandler;
        try
        {
            var options = RepresentativeDatasetPrepareOptions.Parse(args);
            _ = new RepresentativeDatasetPreparer()
                .PrepareAsync(options, cancellation.Token)
                .GetAwaiter()
                .GetResult();
            Console.WriteLine("Representative dataset capture: published.");
            return 0;
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("Representative dataset capture failed: cancelled.");
            return 1;
        }
        catch (ProjectServiceContractException exception)
        {
            Console.Error.WriteLine(
                "Representative dataset capture failed: " + exception.Code + ".");
            return 1;
        }
        catch (ArgumentException)
        {
            Console.Error.WriteLine(
                "Representative dataset capture failed: invalid_arguments.");
            return 1;
        }
        catch (Exception)
        {
            Console.Error.WriteLine(
                "Representative dataset capture failed: unexpected_failure.");
            return 1;
        }
        finally
        {
            Console.CancelKeyPress -= cancelHandler;
        }
    }

    private static int RunRepresentativeEntryComposition(string[] args)
    {
        try
        {
            var options = RepresentativeEntryComposeOptions.Parse(args);
            _ = RepresentativeProjectEntryComposer.Compose(options);
            Console.WriteLine("Representative entry composition: published.");
            return 0;
        }
        catch (ProjectServiceContractException exception)
        {
            Console.Error.WriteLine(
                "Representative entry composition failed: " + exception.Code + ".");
            return 1;
        }
        catch (ArgumentException)
        {
            Console.Error.WriteLine(
                "Representative entry composition failed: invalid_arguments.");
            return 1;
        }
        catch (Exception)
        {
            Console.Error.WriteLine(
                "Representative entry composition failed: unexpected_failure.");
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
