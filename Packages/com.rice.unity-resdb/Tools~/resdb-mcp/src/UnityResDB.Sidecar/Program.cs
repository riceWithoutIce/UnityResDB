using Rice.UnityResDB.ProjectService;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        try
        {
            if (args.Length == 0 || args[0] is "help" or "--help" or "-h")
            {
                WriteHelp();
                return args.Length == 0 ? 2 : 0;
            }

            if (TryRunRepresentativeCommand(
                    args,
                    RepresentativeProjectCommandDispatcher.Run,
                    out var representativeExitCode))
            {
                return representativeExitCode;
            }

            switch (args[0])
            {
                case "build":
                    RunBuild(ParseOptions(args, 1));
                    return 0;
                case "measure-build":
                    RunMeasureBuild(ParseOptions(args, 1));
                    return 0;
                case "mcp":
                    await RunMcpAsync(ParseOptions(args, 1)).ConfigureAwait(false);
                    return 0;
                case "mcp-bridge":
                    await RunMcpBridgeAsync(ParseOptions(args, 1)).ConfigureAwait(false);
                    return 0;
                case "service":
                    return await RunProjectServiceAsync(args[1..])
                        .ConfigureAwait(false);
                case "worker":
                    return await RunIndexWorkerAsync(ParseOptions(args, 1))
                        .ConfigureAwait(false);
                case "fast-worker":
                    return await RunFastWorkerAsync(ParseOptions(args, 1))
                        .ConfigureAwait(false);
                case "projection-route-evidence-plan":
                    return ProjectServiceRuntime.RunProjectionRouteEvidencePlan(args[1..]);
                case "native-info":
                    RunNativeInfo(ParseOptions(args, 1));
                    return 0;
                case "version":
                case "--version":
                    Console.WriteLine(UnityResDBExternalControlProtocol.PackageVersion);
                    return 0;
                default:
                    throw new ArgumentException("Unknown command: " + args[0]);
            }
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(FormatFailure(args, error));
            return 1;
        }
    }

    internal static string FormatFailure(IReadOnlyList<string> args, Exception error)
    {
        const int maximumCharacters = 8192;
        var operation = args.Count == 0 ? "startup" : args[0];
        var chain = new List<string>();
        for (Exception? current = error;
             current != null && chain.Count < 8;
             current = current.InnerException)
        {
            chain.Add((current.GetType().FullName ?? current.GetType().Name) + ": " + current.Message);
        }
        var text = "operation=" + operation +
            ";hresult=" + error.HResult +
            ";exception_chain=" + string.Join(" > ", chain) +
            ";stack=" + (error.StackTrace ?? "unavailable");
        text = text.Replace('\r', ' ').Replace('\n', ' ').Replace('\0', ' ');
        return text.Length <= maximumCharacters ? text : text[..maximumCharacters];
    }

    internal static bool TryRunRepresentativeCommand(
        string[] args,
        Func<string, string[], int> dispatch,
        out int exitCode)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(dispatch);
        if (args.Length == 0)
        {
            exitCode = 0;
            return false;
        }

        switch (args[0])
        {
            case RepresentativeProjectCommandDispatcher.PrepareManifestCommand:
            case RepresentativeProjectCommandDispatcher.ComposeEntryCommand:
            case RepresentativeProjectCommandDispatcher.PreflightCommand:
                exitCode = dispatch(args[0], args[1..]);
                return true;
            default:
                exitCode = 0;
                return false;
        }
    }

    private static Task RunMcpAsync(IReadOnlyDictionary<string, string> options)
    {
        var projectRoot = RequireOption(options, "--project-root");
        RequireOnly(options, "--project-root");
        return ResDbMcpServer.RunAsync(projectRoot);
    }

    private static Task RunMcpBridgeAsync(IReadOnlyDictionary<string, string> options)
    {
        var projectRoot = RequireOption(options, "--project-root");
        RequireOnly(options, "--project-root");
        return ResDbMcpBridgeServer.RunAsync(projectRoot);
    }

    private static Task<int> RunProjectServiceAsync(string[] args)
    {
        var options = UnityResDBServiceCommandOptions.Parse(args);
        return ProjectServiceRuntime.RunHostAsync(
            options.ProjectRoot,
            recoverPublishedCommand: options.RecoverPublishedCommand);
    }

    private static Task<int> RunIndexWorkerAsync(
        IReadOnlyDictionary<string, string> options)
    {
        var projectRoot = RequireOption(options, "--project-root");
        var requestPath = RequireOption(options, "--request");
        var mode = RequireOption(options, "--mode");
        options.TryGetValue("--run-id", out var runId);
        RequireOnly(options, "--project-root", "--request", "--mode", "--run-id");
        if (mode is not ("production" or "poc") || (mode == "poc" && runId == null))
        {
            throw new ArgumentException("Worker mode or run identity is invalid.");
        }

        return ProjectServiceRuntime.RunWorkerAsync(
            projectRoot,
            requestPath,
            mode == "production",
            runId);
    }

    private static Task<int> RunFastWorkerAsync(
        IReadOnlyDictionary<string, string> options)
    {
        var projectRoot = RequireOption(options, "--project-root");
        var handoffPath = RequireOption(options, "--handoff");
        var mode = RequireOption(options, "--mode");
        options.TryGetValue("--run-id", out var runId);
        RequireOnly(options, "--project-root", "--handoff", "--mode", "--run-id");
        if (mode is not ("production" or "poc") || (mode == "poc" && runId == null))
        {
            throw new ArgumentException("Fast Worker mode or run identity is invalid.");
        }

        return ProjectServiceRuntime.RunFastWorkerAsync(
            projectRoot,
            handoffPath,
            mode == "production",
            runId);
    }

    private static void RunBuild(IReadOnlyDictionary<string, string> options)
    {
        var projectRoot = RequireOption(options, "--project-root");
        RequireOnly(options, "--project-root");
        var result = new GenerationBuilder().Build(projectRoot);
        WriteJson(UnityResDBJson.Object(
            UnityResDBJson.Member("operation", "build"),
            UnityResDBJson.Member("project_id", result.ProjectId),
            UnityResDBJson.Member("instance_id", result.InstanceId),
            UnityResDBJson.Member("settings_hash", result.SettingsHash),
            UnityResDBJson.Member("generation", result.Generation),
            UnityResDBJson.Member("sequence", result.Sequence),
            UnityResDBJson.Member("asset_count", result.AssetCount),
            UnityResDBJson.Member("edge_count", result.EdgeCount),
            UnityResDBJson.Member("database_path", result.DatabasePath),
            UnityResDBJson.Member(
                "reused_existing_generation",
                result.ReusedExistingGeneration),
            UnityResDBJson.Member(
                "snapshot_import",
                UnityResDBJson.Object(
                    UnityResDBJson.Member(
                        "asset_records_read",
                        result.ImportMetrics.SnapshotAssetRecords),
                    UnityResDBJson.Member(
                        "edge_records_read",
                        result.ImportMetrics.SnapshotEdgeRecords),
                    UnityResDBJson.Member(
                        "max_in_flight_records",
                        result.ImportMetrics.MaxInFlightSnapshotRecords),
                    UnityResDBJson.Member(
                        "graph_materialized",
                        result.ImportMetrics.GraphMaterialized),
                    UnityResDBJson.Member(
                        "baseline_managed_bytes",
                        result.ImportMetrics.BaselineManagedBytes),
                    UnityResDBJson.Member(
                        "peak_managed_bytes",
                        result.ImportMetrics.PeakManagedBytes),
                    UnityResDBJson.Member(
                        "baseline_working_set_bytes",
                        result.ImportMetrics.BaselineWorkingSetBytes),
                    UnityResDBJson.Member(
                        "peak_working_set_bytes",
                        result.ImportMetrics.PeakWorkingSetBytes),
                    UnityResDBJson.Member(
                        "baseline_private_bytes",
                        result.ImportMetrics.BaselinePrivateBytes),
                    UnityResDBJson.Member(
                        "peak_private_bytes",
                        result.ImportMetrics.PeakPrivateBytes))),
            UnityResDBJson.Member(
                "delta_import",
                UnityResDBJson.Object(
                    UnityResDBJson.Member(
                        "operation_payload_passes",
                        result.ImportMetrics.DeltaOperationPasses),
                    UnityResDBJson.Member(
                        "operation_records_read",
                        result.ImportMetrics.DeltaOperationRecords),
                    UnityResDBJson.Member(
                        "max_in_flight_records",
                        result.ImportMetrics.MaxInFlightDeltaOperationRecords),
                    UnityResDBJson.Member(
                        "graph_materialized",
                        result.ImportMetrics.GraphMaterialized))),
            UnityResDBJson.Member(
                "stage_timings_us",
                UnityResDBJson.Object(
                    UnityResDBJson.Member(
                        "snapshot_validation",
                        result.Timings.SnapshotValidationMicroseconds),
                    UnityResDBJson.Member(
                        "sqlite_construction",
                        result.Timings.SqliteConstructionMicroseconds),
                    UnityResDBJson.Member(
                        "sqlite_full_validation",
                        result.Timings.SqliteFullValidationMicroseconds),
                    UnityResDBJson.Member(
                        "consumer_pointer_commit",
                        result.Timings.ConsumerPointerCommitMicroseconds),
                    UnityResDBJson.Member("total", result.Timings.TotalMicroseconds)))));
    }

    private static void RunMeasureBuild(IReadOnlyDictionary<string, string> options)
    {
        var projectRoot = RequireOption(options, "--project-root");
        var measurementRoot = RequireOption(options, "--measurement-root");
        RequireOnly(options, "--project-root", "--measurement-root");
        WriteJson(MeasurementBuildRunner.Run(projectRoot, measurementRoot));
    }

    private static void RunNativeInfo(IReadOnlyDictionary<string, string> options)
    {
        var runtimeRoot = RequireOption(options, "--runtime-root");
        options.TryGetValue("--expected-sqlite-version", out var expectedVersion);
        RequireOnly(options, "--runtime-root", "--expected-sqlite-version");
        var result = NativeSqliteInfo.Read(runtimeRoot, expectedVersion);
        WriteJson(UnityResDBJson.Object(
            UnityResDBJson.Member("operation", "native-info"),
            UnityResDBJson.Member("raw_sqlite_version", result.RawVersion),
            UnityResDBJson.Member("query_sqlite_version", result.QueryVersion),
            UnityResDBJson.Member("native_library_path", result.LibraryPath),
            UnityResDBJson.Member("native_library_sha256", result.LibrarySha256)));
    }

    private static Dictionary<string, string> ParseOptions(string[] args, int start)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = start; index < args.Length; index += 2)
        {
            var name = args[index];
            if (!name.StartsWith("--", StringComparison.Ordinal) || index + 1 >= args.Length)
            {
                throw new ArgumentException("Expected --name value option pair near: " + name);
            }

            if (!result.TryAdd(name, args[index + 1]))
            {
                throw new ArgumentException("Duplicate option: " + name);
            }
        }

        return result;
    }

    private static string RequireOption(
        IReadOnlyDictionary<string, string> options,
        string name)
    {
        if (!options.TryGetValue(name, out var value) || string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Missing required option: " + name);
        }

        return value;
    }

    private static void RequireOnly(
        IReadOnlyDictionary<string, string> options,
        params string[] expected)
    {
        var allowed = new HashSet<string>(expected, StringComparer.Ordinal);
        foreach (var name in options.Keys)
        {
            if (!allowed.Contains(name))
            {
                throw new ArgumentException("Unsupported option: " + name);
            }
        }
    }

    private static void WriteJson(IDictionary<string, object> value)
    {
        var bytes = UnityResDBJson.Serialize(value, appendLf: true);
        using var output = Console.OpenStandardOutput();
        output.Write(bytes, 0, bytes.Length);
    }

    private static void WriteHelp()
    {
        Console.WriteLine(
            "UnityResDB.Sidecar " + UnityResDBExternalControlProtocol.PackageVersion);
        Console.WriteLine("  build --project-root <Unity project root>");
        Console.WriteLine(
            "  measure-build --project-root <Unity project root> " +
            "--measurement-root <reports/phase5-large-project-v1/work/<workspace-id>>");
        Console.WriteLine("  mcp --project-root <Unity project root>");
        Console.WriteLine("  mcp-bridge --project-root <Unity project root>");
        Console.WriteLine(
            "  service --project-root <Unity project root> " +
            "[--recover-published-command]");
        Console.WriteLine(
            "  worker --project-root <Unity project root> --mode <production|poc> " +
            "[--run-id <id>] --request <path>");
        Console.WriteLine(
            "  projection-route-evidence-plan --project-root <Unity project root> " +
            "--dataset <project-local dataset directory> " +
            "--expected-manifest-sha256 <sha256>");
        Console.WriteLine(
            "  representative-prepare-manifest --project-root <Unity project root> " +
            "--output <project-local dataset directory> --root <logical root> " +
            "[--root <logical root>] [--exclude <logical path>]...");
        Console.WriteLine(
            "  representative-compose-entry --project-root <Unity project root> " +
            "--dataset <project-local dataset directory> " +
            "--request <project-local request JSON> --entry <project-local entry JSON>");
        Console.WriteLine(
            "  representative-preflight --project-root <Unity project root> " +
            "--evidence <project-local entry JSON> --report <project-local result JSON>");
        Console.WriteLine(
            "  native-info --runtime-root <published runtime root> " +
            "[--expected-sqlite-version <version>]");
    }
}
