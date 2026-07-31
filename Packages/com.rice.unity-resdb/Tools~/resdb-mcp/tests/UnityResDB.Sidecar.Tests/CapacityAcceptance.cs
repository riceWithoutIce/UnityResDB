using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using ModelContextProtocol.Client;
using Rice.UnityResDB.Sidecar;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar.Tests;

internal static class CapacityAcceptance
{
    private const int AssetCount = 100_000;
    private const int EdgesPerAsset = 5;
    private const int EdgeCount = AssetCount * EdgesPerAsset;
    private const int DeltaOperationCount = 4096;
    private const int ConcurrentCallCount = 128;
    private const int QueuedCallCount = 32;
    private const int CancelledCallCount = 8;
    private const int InvalidCallCount = 16;
    private const int BusyCallCount = 79;

    public static string Run(string reportProjectRoot)
    {
        var projectRoot = Path.GetFullPath(reportProjectRoot);
        foreach (var directory in new[] { "Assets", "Packages", "ProjectSettings" })
        {
            if (!Directory.Exists(Path.Combine(projectRoot, directory)))
            {
                throw new InvalidDataException(
                    "Capacity report project is missing required directory '" + directory + "'.");
            }
        }

        var generatedRoot = Path.Combine(projectRoot, "Library", "ResDB");
        var fixtureParent = Path.Combine(generatedRoot, "capacity", "phase4-9b-v1");
        var reportRoot = Path.Combine(generatedRoot, "reports", "phase4-9b-v1");
        Directory.CreateDirectory(fixtureParent);
        if (Directory.Exists(reportRoot))
        {
            Directory.Delete(reportRoot, recursive: true);
        }

        Directory.CreateDirectory(reportRoot);
        using var fixture = SyntheticProjectFixture.CreateUnder(
            fixtureParent,
            "11111111-1111-4111-8111-111111111111");

        var fixtureTimer = Stopwatch.StartNew();
        fixture.PublishCapacity(AssetCount, EdgesPerAsset);
        fixtureTimer.Stop();

        var buildTimer = Stopwatch.StartNew();
        var built = new GenerationBuilder().Build(fixture.Root);
        buildTimer.Stop();
        AssertEx.Equal((long)AssetCount, built.AssetCount);
        AssertEx.Equal((long)EdgeCount, built.EdgeCount);
        AssertEx.Equal((long)AssetCount, QueryCount(built.DatabasePath, "assets"));
        AssertEx.Equal((long)EdgeCount, QueryCount(built.DatabasePath, "dependency_edges"));
        AssertEx.Equal((long)AssetCount, built.ImportMetrics.SnapshotAssetRecords);
        AssertEx.Equal((long)EdgeCount, built.ImportMetrics.SnapshotEdgeRecords);
        AssertEx.Equal(1, built.ImportMetrics.MaxInFlightSnapshotRecords);
        AssertEx.False(built.ImportMetrics.GraphMaterialized);
        AssertEx.True(
            built.ImportMetrics.PeakManagedBytes >= built.ImportMetrics.BaselineManagedBytes);
        AssertEx.True(
            built.ImportMetrics.PeakWorkingSetBytes >=
            built.ImportMetrics.BaselineWorkingSetBytes);
        AssertEx.True(
            built.ImportMetrics.PeakPrivateBytes >= built.ImportMetrics.BaselinePrivateBytes);

        var sqliteVersion = ReadSqliteVersion(built.DatabasePath);
        var project = ProjectContext.Load(fixture.Root);
        using var manager = new ResDbQueryManager(project);
        var service = new ResDbMcpQueryService(manager);

        var validationTimer = Stopwatch.StartNew();
        var warm = service.GetAsync(
                new[] { new ResDbGetRequest { Guid = SyntheticProjectFixture.CapacityGuid(0) } },
                requireFresh: false,
                CancellationToken.None)
            .GetAwaiter()
            .GetResult();
        validationTimer.Stop();
        AssertEx.Equal(1, warm.Results[0].Items.Count);
        var beforeLoad = manager.CaptureMetrics();
        AssertEx.Equal(1L, beforeLoad.FullValidationCount);
        AssertEx.Equal(1L, beforeLoad.SessionOpenCount);
        AssertEx.Equal(1, beforeLoad.ActiveConnections);

        var load = RunLoad(manager, service, beforeLoad);
        var afterLoad = manager.CaptureMetrics();
        AssertLoadMetrics(beforeLoad, afterLoad, load.Calls);

        var switchBuildTimer = Stopwatch.StartNew();
        fixture.AppendCapacityDelta(AssetCount, DeltaOperationCount, EdgesPerAsset);
        var replacement = new GenerationBuilder().Build(fixture.Root);
        switchBuildTimer.Stop();
        AssertEx.Equal(1L, replacement.Sequence);
        AssertEx.Equal((long)AssetCount, replacement.AssetCount);
        AssertEx.Equal((long)EdgeCount, replacement.EdgeCount);
        AssertEx.Equal(0L, replacement.ImportMetrics.SnapshotAssetRecords);
        AssertEx.Equal(0L, replacement.ImportMetrics.SnapshotEdgeRecords);
        AssertEx.Equal(0, replacement.ImportMetrics.MaxInFlightSnapshotRecords);
        AssertEx.True(replacement.ImportMetrics.DeltaOperationPasses >= 2);
        AssertEx.Equal(
            (long)DeltaOperationCount * replacement.ImportMetrics.DeltaOperationPasses,
            replacement.ImportMetrics.DeltaOperationRecords);
        AssertEx.Equal(1, replacement.ImportMetrics.MaxInFlightDeltaOperationRecords);
        AssertEx.False(replacement.ImportMetrics.GraphMaterialized);
        AssertEx.Equal(
            (long)DeltaOperationCount,
            QueryLabelCount(replacement.DatabasePath, "delta-updated"));
        AssertEx.True(
            replacement.ImportMetrics.PeakManagedBytes >=
            replacement.ImportMetrics.BaselineManagedBytes);
        AssertEx.True(
            replacement.ImportMetrics.PeakWorkingSetBytes >=
            replacement.ImportMetrics.BaselineWorkingSetBytes);
        AssertEx.True(
            replacement.ImportMetrics.PeakPrivateBytes >=
            replacement.ImportMetrics.BaselinePrivateBytes);

        var switchValidationTimer = Stopwatch.StartNew();
        var switched = service.GetAsync(
                new[]
                {
                    new ResDbGetRequest
                    {
                        Guid = SyntheticProjectFixture.CapacityGuid(0)
                    }
                },
                requireFresh: false,
                CancellationToken.None)
            .GetAwaiter()
            .GetResult();
        switchValidationTimer.Stop();
        AssertEx.Equal(1L, switched.Sequence);
        AssertEx.Equal(1, switched.Results[0].Items.Count);
        var afterSwitchValidation = manager.CaptureMetrics();
        AssertEx.Equal(2L, afterSwitchValidation.FullValidationCount);
        AssertEx.Equal(2L, afterSwitchValidation.SessionOpenCount);

        var switchTimer = Stopwatch.StartNew();
        var switchCalls = Enumerable.Range(0, 16)
            .Select(index => service.GetAsync(
                new[]
                {
                    new ResDbGetRequest
                    {
                        Guid = SyntheticProjectFixture.CapacityGuid(index)
                    }
                },
                requireFresh: false,
                CancellationToken.None))
            .ToArray();
        Task.WhenAll(switchCalls).GetAwaiter().GetResult();
        switchTimer.Stop();
        AssertEx.True(switchCalls.All(call => call.Result.Sequence == 1));
        var finalMetrics = manager.CaptureMetrics();
        AssertEx.Equal(2L, finalMetrics.FullValidationCount);
        AssertEx.Equal(2L, finalMetrics.SessionOpenCount);
        AssertEx.Equal(1, finalMetrics.ActiveConnections);
        AssertEx.Equal(1, finalMetrics.MaxActiveConnections);
        AssertEx.Equal(1, finalMetrics.MaxActiveDatabaseCalls);
        AssertEx.Equal(0, finalMetrics.ActiveDatabaseCalls);
        AssertEx.Equal(0, finalMetrics.QueueDepth);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Thread.Sleep(100);
        using var process = Process.GetCurrentProcess();
        process.Refresh();
        var postDrainWorkingSet = process.WorkingSet64;
        var processPeakWorkingSet = process.PeakWorkingSet64;
        var databaseBytes = new FileInfo(
            UnityResDBAtomicFile.GetFileSystemPath(replacement.DatabasePath)).Length;
        var outcomes = load.Calls
            .GroupBy(call => call.Outcome, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
        var completedTimings = load.Calls
            .Where(call => string.Equals(call.Outcome, "completed", StringComparison.Ordinal))
            .Select(call => call.ElapsedMilliseconds)
            .ToArray();
        var allTimings = load.Calls.Select(call => call.ElapsedMilliseconds).ToArray();
        var graphDepths = load.Calls
            .Where(call => call.GraphDepth.HasValue)
            .Select(call => call.GraphDepth!.Value)
            .OrderBy(value => value)
            .ToArray();

        var report = new
        {
            report_schema_version = 1,
            phase = "phase4-9b-v1",
            outcome = "pass",
            generated_utc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            dataset = new
            {
                asset_count = AssetCount,
                direct_edge_count = EdgeCount,
                edges_per_asset = EdgesPerAsset,
                database_bytes = databaseBytes,
                fixture_write_ms = Round(fixtureTimer.Elapsed.TotalMilliseconds),
                initial_index_build_ms = Round(buildTimer.Elapsed.TotalMilliseconds)
            },
            snapshot_import = new
            {
                asset_records_read = built.ImportMetrics.SnapshotAssetRecords,
                edge_records_read = built.ImportMetrics.SnapshotEdgeRecords,
                max_in_flight_records = built.ImportMetrics.MaxInFlightSnapshotRecords,
                graph_materialized = built.ImportMetrics.GraphMaterialized,
                baseline_managed_bytes = built.ImportMetrics.BaselineManagedBytes,
                peak_managed_bytes = built.ImportMetrics.PeakManagedBytes,
                managed_growth_bytes =
                    built.ImportMetrics.PeakManagedBytes - built.ImportMetrics.BaselineManagedBytes,
                baseline_working_set_bytes = built.ImportMetrics.BaselineWorkingSetBytes,
                peak_working_set_bytes = built.ImportMetrics.PeakWorkingSetBytes,
                working_set_growth_bytes =
                    built.ImportMetrics.PeakWorkingSetBytes -
                    built.ImportMetrics.BaselineWorkingSetBytes,
                baseline_private_bytes = built.ImportMetrics.BaselinePrivateBytes,
                peak_private_bytes = built.ImportMetrics.PeakPrivateBytes,
                private_growth_bytes =
                    built.ImportMetrics.PeakPrivateBytes - built.ImportMetrics.BaselinePrivateBytes
            },
            delta_import = new
            {
                operation_count = DeltaOperationCount,
                operation_passes = replacement.ImportMetrics.DeltaOperationPasses,
                operation_records_read = replacement.ImportMetrics.DeltaOperationRecords,
                max_in_flight_records =
                    replacement.ImportMetrics.MaxInFlightDeltaOperationRecords,
                snapshot_asset_records_read =
                    replacement.ImportMetrics.SnapshotAssetRecords,
                snapshot_edge_records_read = replacement.ImportMetrics.SnapshotEdgeRecords,
                graph_materialized = replacement.ImportMetrics.GraphMaterialized,
                baseline_managed_bytes = replacement.ImportMetrics.BaselineManagedBytes,
                peak_managed_bytes = replacement.ImportMetrics.PeakManagedBytes,
                managed_growth_bytes =
                    replacement.ImportMetrics.PeakManagedBytes -
                    replacement.ImportMetrics.BaselineManagedBytes,
                baseline_working_set_bytes =
                    replacement.ImportMetrics.BaselineWorkingSetBytes,
                peak_working_set_bytes = replacement.ImportMetrics.PeakWorkingSetBytes,
                working_set_growth_bytes =
                    replacement.ImportMetrics.PeakWorkingSetBytes -
                    replacement.ImportMetrics.BaselineWorkingSetBytes,
                baseline_private_bytes = replacement.ImportMetrics.BaselinePrivateBytes,
                peak_private_bytes = replacement.ImportMetrics.PeakPrivateBytes,
                private_growth_bytes =
                    replacement.ImportMetrics.PeakPrivateBytes -
                    replacement.ImportMetrics.BaselinePrivateBytes
            },
            environment = new
            {
                os = RuntimeInformation.OSDescription,
                process_architecture = RuntimeInformation.ProcessArchitecture.ToString(),
                processor_count = Environment.ProcessorCount,
                framework = RuntimeInformation.FrameworkDescription,
                runtime_version = Environment.Version.ToString(),
                server_version = GenerationBuilder.ConsumerVersion,
                server_assembly_version = typeof(ResDbMcpServer).Assembly.GetName().Version?.ToString(),
                mcp_sdk_version = typeof(McpClient).Assembly.GetName().Version?.ToString(),
                microsoft_data_sqlite_version = typeof(SqliteConnection).Assembly.GetName().Version?.ToString(),
                sqlite_version = sqliteVersion
            },
            limits = new
            {
                server_process_count = 1,
                database_worker_count = 1,
                active_connection_limit = 1,
                queued_call_limit = ResDbQueryManagerOptions.Default.MaxQueuedCalls,
                queue_wait_budget_ms = ResDbQueryManagerOptions.Default.QueueWaitBudget.TotalMilliseconds,
                active_database_budget_ms = ResDbQueryManagerOptions.Default.ActiveDatabaseBudget.TotalMilliseconds,
                search_batch_limit = ResDbMcpQueryLimits.MaxSearchRequests,
                get_batch_limit = ResDbMcpQueryLimits.MaxGetRequests,
                graph_batch_limit = ResDbMcpQueryLimits.MaxGraphRequests,
                paged_result_budget = ResDbMcpQueryLimits.MaxPagedResultBudget
            },
            load = new
            {
                submitted_calls = load.Calls.Count,
                requested_concurrency = ConcurrentCallCount,
                completed_calls = GetOutcome(outcomes, "completed"),
                invalid_argument_rejections = GetOutcome(
                    outcomes,
                    ResDbMcpErrorCodes.InvalidArguments),
                cancelled_calls = GetOutcome(outcomes, "cancelled"),
                server_busy_rejections = GetOutcome(outcomes, ResDbMcpErrorCodes.ServerBusy),
                query_budget_rejections = GetOutcome(
                    outcomes,
                    ResDbMcpErrorCodes.QueryBudgetExceeded),
                actual_batch_sizes = new
                {
                    search = 1,
                    get = ResDbMcpQueryLimits.MaxGetRequests,
                    dependencies = 1,
                    references = 1
                },
                timing_ms = DescribeTimings(allTimings),
                completed_timing_ms = DescribeTimings(completedTimings),
                graph_depths = graphDepths,
                cpu_time_ms = Round(load.CpuTime.TotalMilliseconds),
                pre_load_working_set_bytes = load.PreLoadWorkingSetBytes,
                observed_peak_working_set_bytes = load.PeakWorkingSetBytes
            },
            manager = new
            {
                process_id_matches_current = finalMetrics.ProcessId == Environment.ProcessId,
                admitted_calls_during_load = afterLoad.AdmittedCalls - beforeLoad.AdmittedCalls,
                completed_calls_during_load = afterLoad.CompletedCalls - beforeLoad.CompletedCalls,
                busy_rejections_during_load = afterLoad.BusyRejections - beforeLoad.BusyRejections,
                cancelled_calls_during_load = afterLoad.CancelledCalls - beforeLoad.CancelledCalls,
                budget_exceeded_calls_during_load =
                    afterLoad.BudgetExceededCalls - beforeLoad.BudgetExceededCalls,
                full_validation_count_after_load = afterLoad.FullValidationCount,
                session_open_count_after_load = afterLoad.SessionOpenCount,
                full_validation_count_after_revision_switch = finalMetrics.FullValidationCount,
                session_open_count_after_revision_switch = finalMetrics.SessionOpenCount,
                queue_high_water_mark = finalMetrics.QueueHighWaterMark,
                max_active_database_calls = finalMetrics.MaxActiveDatabaseCalls,
                active_connections = finalMetrics.ActiveConnections,
                max_active_connections = finalMetrics.MaxActiveConnections,
                final_queue_depth = finalMetrics.QueueDepth
            },
            revision_switch = new
            {
                replacement_sequence = replacement.Sequence,
                replacement_index_build_ms = Round(switchBuildTimer.Elapsed.TotalMilliseconds),
                replacement_validation_ms =
                    Round(switchValidationTimer.Elapsed.TotalMilliseconds),
                concurrent_query_count = switchCalls.Length,
                query_wall_time_ms = Round(switchTimer.Elapsed.TotalMilliseconds),
                replacement_full_validation_count =
                    finalMetrics.FullValidationCount - afterLoad.FullValidationCount,
                replacement_session_open_count =
                    finalMetrics.SessionOpenCount - afterLoad.SessionOpenCount
            },
            resources = new
            {
                initial_validation_ms = Round(validationTimer.Elapsed.TotalMilliseconds),
                process_peak_working_set_bytes = processPeakWorkingSet,
                post_drain_working_set_bytes = postDrainWorkingSet,
                post_drain_minus_pre_load_bytes =
                    postDrainWorkingSet - load.PreLoadWorkingSetBytes
            }
        };

        var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
        var jsonPath = Path.Combine(reportRoot, "report.json");
        File.WriteAllText(
            jsonPath,
            JsonSerializer.Serialize(report, jsonOptions) + Environment.NewLine,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        File.WriteAllText(
            Path.Combine(reportRoot, "report.md"),
            CreateMarkdown(
                fixtureTimer.Elapsed,
                buildTimer.Elapsed,
                validationTimer.Elapsed,
                load,
                outcomes,
                afterLoad,
                finalMetrics,
                switchBuildTimer.Elapsed,
                switchValidationTimer.Elapsed,
                switchTimer.Elapsed,
                databaseBytes,
                built.ImportMetrics,
                replacement.ImportMetrics,
                processPeakWorkingSet,
                postDrainWorkingSet,
                sqliteVersion),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return "FixtureProject/Library/ResDB/reports/phase4-9b-v1/report.md";
    }

    private static CapacityLoadResult RunLoad(
        ResDbQueryManager manager,
        ResDbMcpQueryService service,
        ResDbQueryManagerMetrics baseline)
    {
        var tasks = new List<Task<CapacityCallResult>>(ConcurrentCallCount);
        var cancellations = new List<CancellationTokenSource>(CancelledCallCount);
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var stopSampling = new ManualResetEventSlim();
        var preLoadWorkingSet = CurrentWorkingSet();
        var peakWorkingSet = preLoadWorkingSet;
        var sampler = new Thread(() =>
        {
            while (!stopSampling.Wait(TimeSpan.FromMilliseconds(5)))
            {
                UpdateMaximum(ref peakWorkingSet, CurrentWorkingSet());
            }

            UpdateMaximum(ref peakWorkingSet, CurrentWorkingSet());
        })
        {
            IsBackground = true,
            Name = "UnityResDB capacity memory sampler"
        };
        using var process = Process.GetCurrentProcess();
        process.Refresh();
        var cpuStart = process.TotalProcessorTime;
        sampler.Start();
        try
        {
            tasks.Add(MeasureCallAsync(
                "valid_get_control",
                () => manager.QueryAsync<int?>(
                    (session, token) =>
                    {
                        session.GetMany(
                            new[] { SyntheticProjectFixture.CapacityGuid(0) },
                            requireFresh: false,
                            token);
                        started.Set();
                        WaitHandle.WaitAny(new[] { release.WaitHandle, token.WaitHandle });
                        token.ThrowIfCancellationRequested();
                        return null;
                    })));
            AssertEx.True(started.Wait(TimeSpan.FromSeconds(5)));

            for (var index = 0; index < QueuedCallCount; index++)
            {
                CancellationToken token = CancellationToken.None;
                if (index < CancelledCallCount)
                {
                    var cancellation = new CancellationTokenSource();
                    cancellations.Add(cancellation);
                    token = cancellation.Token;
                }

                var captured = index;
                tasks.Add(MeasureCallAsync(
                    "queued_" + OperationName(captured),
                    () => ExecuteCapacityQuery(service, captured, token)));
            }

            AssertEx.True(SpinWait.SpinUntil(
                () => manager.CaptureMetrics().QueueDepth == QueuedCallCount,
                TimeSpan.FromSeconds(2)));

            for (var index = 0; index < InvalidCallCount; index++)
            {
                tasks.Add(MeasureCallAsync(
                    "invalid_get",
                    () => ExecuteInvalidQuery(service)));
            }

            for (var index = 0; index < BusyCallCount; index++)
            {
                var captured = index;
                tasks.Add(MeasureCallAsync(
                    "overflow_get",
                    () => ExecuteOverflowQuery(service, captured)));
            }

            AssertEx.Equal(ConcurrentCallCount, tasks.Count);
            foreach (var cancellation in cancellations)
            {
                cancellation.Cancel();
            }

            AssertEx.True(SpinWait.SpinUntil(
                () => manager.CaptureMetrics().QueueDepth ==
                    QueuedCallCount - CancelledCallCount,
                TimeSpan.FromSeconds(2)));
            Thread.Sleep(50);
            release.Set();
            var calls = Task.WhenAll(tasks).GetAwaiter().GetResult();
            process.Refresh();
            var cpuTime = process.TotalProcessorTime - cpuStart;
            return new CapacityLoadResult(
                Array.AsReadOnly(calls),
                cpuTime,
                preLoadWorkingSet,
                Volatile.Read(ref peakWorkingSet));
        }
        finally
        {
            release.Set();
            stopSampling.Set();
            sampler.Join(TimeSpan.FromSeconds(5));
            foreach (var cancellation in cancellations)
            {
                cancellation.Dispose();
            }
        }
    }

    private static Task<int?> ExecuteCapacityQuery(
        ResDbMcpQueryService service,
        int index,
        CancellationToken cancellationToken)
    {
        return (index % 4) switch
        {
            0 => ExecuteGet(service, index, cancellationToken),
            1 => ExecuteSearch(service, cancellationToken),
            2 => ExecuteDependencies(service, index, cancellationToken),
            _ => ExecuteReferences(service, index, cancellationToken)
        };
    }

    private static async Task<int?> ExecuteGet(
        ResDbMcpQueryService service,
        int index,
        CancellationToken cancellationToken)
    {
        var requests = Enumerable.Range(0, ResDbMcpQueryLimits.MaxGetRequests)
            .Select(offset => new ResDbGetRequest
            {
                Guid = SyntheticProjectFixture.CapacityGuid(
                    (index * ResDbMcpQueryLimits.MaxGetRequests + offset) % AssetCount)
            })
            .ToArray();
        var response = await service.GetAsync(
            requests,
            requireFresh: false,
            cancellationToken).ConfigureAwait(false);
        AssertEx.Equal(requests.Length, response.Results.Count);
        return null;
    }

    private static async Task<int?> ExecuteSearch(
        ResDbMcpQueryService service,
        CancellationToken cancellationToken)
    {
        var response = await service.SearchAsync(
            new[]
            {
                new ResDbSearchRequest
                {
                    Query = "capacityasset099999",
                    Limit = 1
                }
            },
            requireFresh: false,
            cancellationToken).ConfigureAwait(false);
        AssertEx.Equal(1, response.Results[0].Items.Count);
        return null;
    }

    private static async Task<int?> ExecuteDependencies(
        ResDbMcpQueryService service,
        int index,
        CancellationToken cancellationToken)
    {
        var response = await service.DependenciesAsync(
            new[]
            {
                new ResDbGraphRequest
                {
                    Guid = SyntheticProjectFixture.CapacityGuid(index),
                    MaxDepth = 4,
                    Limit = 20
                }
            },
            requireFresh: false,
            cancellationToken).ConfigureAwait(false);
        return response.Results[0].Items.Max(item => item.Depth);
    }

    private static async Task<int?> ExecuteReferences(
        ResDbMcpQueryService service,
        int index,
        CancellationToken cancellationToken)
    {
        var response = await service.ReferencesAsync(
            new[]
            {
                new ResDbGraphRequest
                {
                    Guid = SyntheticProjectFixture.CapacityGuid(index),
                    MaxDepth = 4,
                    Limit = 20
                }
            },
            requireFresh: false,
            cancellationToken).ConfigureAwait(false);
        return response.Results[0].Items.Max(item => item.Depth);
    }

    private static async Task<int?> ExecuteInvalidQuery(ResDbMcpQueryService service)
    {
        await service.GetAsync(
            new[]
            {
                new ResDbGetRequest { Guid = SyntheticProjectFixture.CapacityGuid(0) },
                new ResDbGetRequest { Guid = SyntheticProjectFixture.CapacityGuid(0) }
            },
            requireFresh: false,
            CancellationToken.None).ConfigureAwait(false);
        return null;
    }

    private static async Task<int?> ExecuteOverflowQuery(
        ResDbMcpQueryService service,
        int index)
    {
        await service.GetAsync(
            new[]
            {
                new ResDbGetRequest
                {
                    Guid = SyntheticProjectFixture.CapacityGuid(index % AssetCount)
                }
            },
            requireFresh: false,
            CancellationToken.None).ConfigureAwait(false);
        return null;
    }

    private static async Task<CapacityCallResult> MeasureCallAsync(
        string kind,
        Func<Task<int?>> action)
    {
        var timer = Stopwatch.StartNew();
        try
        {
            var graphDepth = await action().ConfigureAwait(false);
            return new CapacityCallResult(
                kind,
                "completed",
                timer.Elapsed.TotalMilliseconds,
                graphDepth);
        }
        catch (OperationCanceledException)
        {
            return new CapacityCallResult(
                kind,
                "cancelled",
                timer.Elapsed.TotalMilliseconds,
                null);
        }
        catch (ResDbMcpErrorException error)
        {
            return new CapacityCallResult(
                kind,
                error.Code,
                timer.Elapsed.TotalMilliseconds,
                null);
        }
    }

    private static void AssertLoadMetrics(
        ResDbQueryManagerMetrics before,
        ResDbQueryManagerMetrics after,
        IReadOnlyList<CapacityCallResult> calls)
    {
        AssertEx.Equal(ConcurrentCallCount, calls.Count);
        AssertEx.Equal(25, calls.Count(call => call.Outcome == "completed"));
        AssertEx.Equal(
            InvalidCallCount,
            calls.Count(call => call.Outcome == ResDbMcpErrorCodes.InvalidArguments));
        AssertEx.Equal(
            CancelledCallCount,
            calls.Count(call => call.Outcome == "cancelled"));
        AssertEx.Equal(
            BusyCallCount,
            calls.Count(call => call.Outcome == ResDbMcpErrorCodes.ServerBusy));
        AssertEx.Equal(0, calls.Count(call =>
            call.Outcome == ResDbMcpErrorCodes.QueryBudgetExceeded));
        AssertEx.Equal(33L, after.AdmittedCalls - before.AdmittedCalls);
        AssertEx.Equal(25L, after.CompletedCalls - before.CompletedCalls);
        AssertEx.Equal(79L, after.BusyRejections - before.BusyRejections);
        AssertEx.Equal(8L, after.CancelledCalls - before.CancelledCalls);
        AssertEx.Equal(0L, after.BudgetExceededCalls - before.BudgetExceededCalls);
        AssertEx.Equal(1L, after.FullValidationCount);
        AssertEx.Equal(1L, after.SessionOpenCount);
        AssertEx.Equal(32, after.QueueHighWaterMark);
        AssertEx.Equal(1, after.MaxActiveDatabaseCalls);
        AssertEx.Equal(0, after.ActiveDatabaseCalls);
        AssertEx.Equal(1, after.ActiveConnections);
        AssertEx.Equal(1, after.MaxActiveConnections);
        AssertEx.Equal(0, after.QueueDepth);
        AssertEx.True(calls.Where(call => call.GraphDepth.HasValue)
            .All(call => call.GraphDepth == 4));
    }

    private static long QueryCount(string databasePath, string table)
    {
        SqliteRuntime.Initialize();
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = UnityResDBAtomicFile.GetFileSystemPath(databasePath),
            Mode = SqliteOpenMode.ReadOnly,
            Cache = SqliteCacheMode.Private,
            Pooling = false
        }.ConnectionString);
        connection.CreateCollation(
            "RESDB_ORDINAL_V1",
            (left, right) => string.CompareOrdinal(left, right));
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT count(*) FROM " + table + ";";
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static long QueryLabelCount(string databasePath, string label)
    {
        SqliteRuntime.Initialize();
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = UnityResDBAtomicFile.GetFileSystemPath(databasePath),
            Mode = SqliteOpenMode.ReadOnly,
            Cache = SqliteCacheMode.Private,
            Pooling = false
        }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT count(*) FROM asset_labels WHERE label = $label;";
        command.Parameters.AddWithValue("$label", label);
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static string ReadSqliteVersion(string databasePath)
    {
        SqliteRuntime.Initialize();
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = UnityResDBAtomicFile.GetFileSystemPath(databasePath),
            Mode = SqliteOpenMode.ReadOnly,
            Cache = SqliteCacheMode.Private,
            Pooling = false
        }.ConnectionString);
        connection.CreateCollation(
            "RESDB_ORDINAL_V1",
            (left, right) => string.CompareOrdinal(left, right));
        connection.Open();
        return connection.ServerVersion;
    }

    private static object DescribeTimings(IReadOnlyCollection<double> values)
    {
        if (values.Count == 0)
        {
            return new { p50 = 0.0, p95 = 0.0, max = 0.0 };
        }

        var ordered = values.OrderBy(value => value).ToArray();
        return new
        {
            p50 = Round(Percentile(ordered, 0.50)),
            p95 = Round(Percentile(ordered, 0.95)),
            max = Round(ordered[^1])
        };
    }

    private static double Percentile(IReadOnlyList<double> ordered, double percentile)
    {
        var index = Math.Max(0, (int)Math.Ceiling(ordered.Count * percentile) - 1);
        return ordered[index];
    }

    private static int GetOutcome(IReadOnlyDictionary<string, int> outcomes, string name)
    {
        return outcomes.TryGetValue(name, out var count) ? count : 0;
    }

    private static double Round(double value)
    {
        return Math.Round(value, 3, MidpointRounding.AwayFromZero);
    }

    private static long CurrentWorkingSet()
    {
        using var process = Process.GetCurrentProcess();
        process.Refresh();
        return process.WorkingSet64;
    }

    private static void UpdateMaximum(ref long target, long value)
    {
        var observed = Volatile.Read(ref target);
        while (value > observed)
        {
            var previous = Interlocked.CompareExchange(ref target, value, observed);
            if (previous == observed)
            {
                return;
            }

            observed = previous;
        }
    }

    private static string OperationName(int index)
    {
        return (index % 4) switch
        {
            0 => "get",
            1 => "search",
            2 => "dependencies",
            _ => "references"
        };
    }

    private static string CreateMarkdown(
        TimeSpan fixtureTime,
        TimeSpan buildTime,
        TimeSpan validationTime,
        CapacityLoadResult load,
        IReadOnlyDictionary<string, int> outcomes,
        ResDbQueryManagerMetrics afterLoad,
        ResDbQueryManagerMetrics finalMetrics,
        TimeSpan switchBuildTime,
        TimeSpan switchValidationTime,
        TimeSpan switchQueryTime,
        long databaseBytes,
        GenerationBuildMetrics snapshotImportMetrics,
        GenerationBuildMetrics deltaImportMetrics,
        long peakWorkingSet,
        long postDrainWorkingSet,
        string sqliteVersion)
    {
        var allTimings = load.Calls.Select(call => call.ElapsedMilliseconds).OrderBy(x => x).ToArray();
        var completedTimings = load.Calls
            .Where(call => call.Outcome == "completed")
            .Select(call => call.ElapsedMilliseconds)
            .OrderBy(x => x)
            .ToArray();
        var builder = new StringBuilder();
        builder.AppendLine("# Unity ResDB Phase 4 9B Capacity Report");
        builder.AppendLine();
        builder.AppendLine("Outcome: PASS");
        builder.AppendLine();
        builder.AppendLine("## Dataset");
        builder.AppendLine();
        builder.AppendLine("| Metric | Value |");
        builder.AppendLine("| --- | ---: |");
        builder.AppendLine("| Assets | " + AssetCount + " |");
        builder.AppendLine("| Direct edges | " + EdgeCount + " |");
        builder.AppendLine("| Edges per Asset | " + EdgesPerAsset + " |");
        builder.AppendLine("| SQLite bytes | " + databaseBytes + " |");
        builder.AppendLine("| Fixture write ms | " + Round(fixtureTime.TotalMilliseconds) + " |");
        builder.AppendLine("| Initial index build ms | " + Round(buildTime.TotalMilliseconds) + " |");
        builder.AppendLine("| Initial revision validation ms | " + Round(validationTime.TotalMilliseconds) + " |");
        builder.AppendLine();
        builder.AppendLine("## Initial Snapshot Import");
        builder.AppendLine();
        builder.AppendLine("| Metric | Value |");
        builder.AppendLine("| --- | ---: |");
        builder.AppendLine("| Asset records read | " + snapshotImportMetrics.SnapshotAssetRecords + " |");
        builder.AppendLine("| Edge records read | " + snapshotImportMetrics.SnapshotEdgeRecords + " |");
        builder.AppendLine("| Max in-flight records | " + snapshotImportMetrics.MaxInFlightSnapshotRecords + " |");
        builder.AppendLine("| Full graph materialized | " + snapshotImportMetrics.GraphMaterialized + " |");
        builder.AppendLine("| Baseline managed bytes | " + snapshotImportMetrics.BaselineManagedBytes + " |");
        builder.AppendLine("| Peak managed bytes | " + snapshotImportMetrics.PeakManagedBytes + " |");
        builder.AppendLine("| Managed growth bytes | " +
            (snapshotImportMetrics.PeakManagedBytes -
             snapshotImportMetrics.BaselineManagedBytes) + " |");
        builder.AppendLine("| Baseline working set bytes | " +
            snapshotImportMetrics.BaselineWorkingSetBytes + " |");
        builder.AppendLine("| Peak working set bytes | " +
            snapshotImportMetrics.PeakWorkingSetBytes + " |");
        builder.AppendLine("| Working set growth bytes | " +
            (snapshotImportMetrics.PeakWorkingSetBytes -
             snapshotImportMetrics.BaselineWorkingSetBytes) + " |");
        builder.AppendLine("| Baseline private bytes | " +
            snapshotImportMetrics.BaselinePrivateBytes + " |");
        builder.AppendLine("| Peak private bytes | " +
            snapshotImportMetrics.PeakPrivateBytes + " |");
        builder.AppendLine("| Private growth bytes | " +
            (snapshotImportMetrics.PeakPrivateBytes -
             snapshotImportMetrics.BaselinePrivateBytes) + " |");
        builder.AppendLine();
        builder.AppendLine("## Delta Import");
        builder.AppendLine();
        builder.AppendLine("| Metric | Value |");
        builder.AppendLine("| --- | ---: |");
        builder.AppendLine("| Operations | " + DeltaOperationCount + " |");
        builder.AppendLine("| Operation passes | " +
            deltaImportMetrics.DeltaOperationPasses + " |");
        builder.AppendLine("| Operation records read | " +
            deltaImportMetrics.DeltaOperationRecords + " |");
        builder.AppendLine("| Max in-flight records | " +
            deltaImportMetrics.MaxInFlightDeltaOperationRecords + " |");
        builder.AppendLine("| Snapshot asset records read | " +
            deltaImportMetrics.SnapshotAssetRecords + " |");
        builder.AppendLine("| Snapshot edge records read | " +
            deltaImportMetrics.SnapshotEdgeRecords + " |");
        builder.AppendLine("| Full graph materialized | " +
            deltaImportMetrics.GraphMaterialized + " |");
        builder.AppendLine("| Baseline managed bytes | " +
            deltaImportMetrics.BaselineManagedBytes + " |");
        builder.AppendLine("| Peak managed bytes | " +
            deltaImportMetrics.PeakManagedBytes + " |");
        builder.AppendLine("| Managed growth bytes | " +
            (deltaImportMetrics.PeakManagedBytes -
             deltaImportMetrics.BaselineManagedBytes) + " |");
        builder.AppendLine("| Baseline working set bytes | " +
            deltaImportMetrics.BaselineWorkingSetBytes + " |");
        builder.AppendLine("| Peak working set bytes | " +
            deltaImportMetrics.PeakWorkingSetBytes + " |");
        builder.AppendLine("| Working set growth bytes | " +
            (deltaImportMetrics.PeakWorkingSetBytes -
             deltaImportMetrics.BaselineWorkingSetBytes) + " |");
        builder.AppendLine("| Baseline private bytes | " +
            deltaImportMetrics.BaselinePrivateBytes + " |");
        builder.AppendLine("| Peak private bytes | " +
            deltaImportMetrics.PeakPrivateBytes + " |");
        builder.AppendLine("| Private growth bytes | " +
            (deltaImportMetrics.PeakPrivateBytes -
             deltaImportMetrics.BaselinePrivateBytes) + " |");
        builder.AppendLine();
        builder.AppendLine("## Load");
        builder.AppendLine();
        builder.AppendLine("| Metric | Value |");
        builder.AppendLine("| --- | ---: |");
        builder.AppendLine("| Concurrent submitted calls | " + load.Calls.Count + " |");
        builder.AppendLine("| Completed | " + GetOutcome(outcomes, "completed") + " |");
        builder.AppendLine("| Invalid arguments | " + GetOutcome(outcomes, ResDbMcpErrorCodes.InvalidArguments) + " |");
        builder.AppendLine("| Cancelled | " + GetOutcome(outcomes, "cancelled") + " |");
        builder.AppendLine("| Server busy | " + GetOutcome(outcomes, ResDbMcpErrorCodes.ServerBusy) + " |");
        builder.AppendLine("| Queue high-water | " + afterLoad.QueueHighWaterMark + " |");
        builder.AppendLine("| All calls p50 ms | " + Round(Percentile(allTimings, 0.50)) + " |");
        builder.AppendLine("| All calls p95 ms | " + Round(Percentile(allTimings, 0.95)) + " |");
        builder.AppendLine("| All calls max ms | " + Round(allTimings[^1]) + " |");
        builder.AppendLine("| Completed p50 ms | " + Round(Percentile(completedTimings, 0.50)) + " |");
        builder.AppendLine("| Completed p95 ms | " + Round(Percentile(completedTimings, 0.95)) + " |");
        builder.AppendLine("| Completed max ms | " + Round(completedTimings[^1]) + " |");
        builder.AppendLine("| CPU time ms | " + Round(load.CpuTime.TotalMilliseconds) + " |");
        builder.AppendLine("| Pre-load working set bytes | " + load.PreLoadWorkingSetBytes + " |");
        builder.AppendLine("| Observed load peak working set bytes | " + load.PeakWorkingSetBytes + " |");
        builder.AppendLine();
        builder.AppendLine("## Bounds");
        builder.AppendLine();
        builder.AppendLine("| Metric | Value |");
        builder.AppendLine("| --- | ---: |");
        builder.AppendLine("| Server processes | 1 |");
        builder.AppendLine("| Database workers | 1 |");
        builder.AppendLine("| Max active database calls | " + finalMetrics.MaxActiveDatabaseCalls + " |");
        builder.AppendLine("| Max active SQLite connections | " + finalMetrics.MaxActiveConnections + " |");
        builder.AppendLine("| Full validations after first load | " + afterLoad.FullValidationCount + " |");
        builder.AppendLine("| Full validations after revision switch | " + finalMetrics.FullValidationCount + " |");
        builder.AppendLine("| Session opens after revision switch | " + finalMetrics.SessionOpenCount + " |");
        builder.AppendLine("| Final queue depth | " + finalMetrics.QueueDepth + " |");
        builder.AppendLine("| Process peak working set bytes | " + peakWorkingSet + " |");
        builder.AppendLine("| Post-drain working set bytes | " + postDrainWorkingSet + " |");
        builder.AppendLine("| Post-drain minus pre-load bytes | " +
            (postDrainWorkingSet - load.PreLoadWorkingSetBytes) + " |");
        builder.AppendLine();
        builder.AppendLine("## Revision Switch");
        builder.AppendLine();
        builder.AppendLine("| Metric | Value |");
        builder.AppendLine("| --- | ---: |");
        builder.AppendLine("| Replacement index build ms | " + Round(switchBuildTime.TotalMilliseconds) + " |");
        builder.AppendLine("| Replacement validation ms | " +
            Round(switchValidationTime.TotalMilliseconds) + " |");
        builder.AppendLine("| 16 concurrent query wall ms | " + Round(switchQueryTime.TotalMilliseconds) + " |");
        builder.AppendLine("| Replacement full validations | 1 |");
        builder.AppendLine("| Replacement session opens | 1 |");
        builder.AppendLine();
        builder.AppendLine("## Versions");
        builder.AppendLine();
        builder.AppendLine("- Server: " + GenerationBuilder.ConsumerVersion);
        builder.AppendLine("- Framework: " + RuntimeInformation.FrameworkDescription);
        builder.AppendLine("- Runtime: " + Environment.Version);
        builder.AppendLine("- MCP SDK: " + typeof(McpClient).Assembly.GetName().Version);
        builder.AppendLine("- Microsoft.Data.Sqlite: " + typeof(SqliteConnection).Assembly.GetName().Version);
        builder.AppendLine("- SQLite: " + sqliteVersion);
        builder.AppendLine("- OS: " + RuntimeInformation.OSDescription);
        return builder.ToString();
    }
}

internal sealed record CapacityCallResult(
    string Kind,
    string Outcome,
    double ElapsedMilliseconds,
    int? GraphDepth);

internal sealed record CapacityLoadResult(
    IReadOnlyList<CapacityCallResult> Calls,
    TimeSpan CpuTime,
    long PreLoadWorkingSetBytes,
    long PeakWorkingSetBytes);
