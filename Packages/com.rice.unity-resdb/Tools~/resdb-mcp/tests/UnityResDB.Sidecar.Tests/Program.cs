using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Rice.UnityResDB.Sidecar;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar.Tests;

internal static partial class Program
{
    public static int Main(string[] args)
    {
        if (args.Length == 4 && args[0] == "--focused-task189-mcp" && args[2] == "--sidecar")
            return Task189McpControls.Run(Path.GetFullPath(args[1]), Path.GetFullPath(args[3]));

        if (args.Length == 4 && args[0] == "--focused-task188-mcp" && args[2] == "--sidecar")
            return Task188McpControls.Run(Path.GetFullPath(args[1]), Path.GetFullPath(args[3]));

        if (args.Length == 3 &&
            string.Equals(args[0], "--focused-representative-cli", StringComparison.Ordinal) &&
            string.Equals(args[1], "--sidecar", StringComparison.Ordinal))
        {
            return RepresentativeCliFocusedTests.Run(Path.GetFullPath(args[2]));
        }

        if (args.Length == 9 &&
            string.Equals(args[0], "--client-acceptance", StringComparison.Ordinal) &&
            string.Equals(args[1], "--workspace-root", StringComparison.Ordinal) &&
            string.Equals(args[3], "--project-root", StringComparison.Ordinal) &&
            string.Equals(args[5], "--launcher", StringComparison.Ordinal) &&
            string.Equals(args[7], "--flavor", StringComparison.Ordinal))
        {
            try
            {
                var report = ClientLaunchAcceptance.Run(args[2], args[4], args[6], args[8]);
                Console.WriteLine("CLIENT ACCEPTANCE PASS report=" + report);
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine("CLIENT ACCEPTANCE FAIL " + error);
                return 1;
            }
        }

        if (args.Length == 2 &&
            string.Equals(args[0], "--capacity-project-root", StringComparison.Ordinal))
        {
            try
            {
                var report = CapacityAcceptance.Run(Path.GetFullPath(args[1]));
                Console.WriteLine("CAPACITY PASS report=" + report);
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine("CAPACITY FAIL " + error);
                return 1;
            }
        }

        var realProjectRoot = ParseRealProjectRoot(args);
        var tests = new List<(string Name, Action Body)>
        {
            ("synthetic graph builds and reuses immutably", BuildSyntheticGraph),
            ("Phase 5 measurement build stays in its shadow workspace", BuildMeasurementGraphInIsolation),
            ("older consumer state version is rebuilt under the current sidecar", RebuildOlderConsumerStateVersion),
            ("empty snapshot builds", BuildEmptySnapshot),
            ("sequence-zero snapshot import stays streaming", ImportSequenceZeroSnapshotStreaming),
            ("sequence-one delta import stays streaming", ImportSequenceOneDeltaStreaming),
            ("protocol v2 imports Shader and MonoScript reference targets", BuildReferenceTargetGraph),
            ("protocol v2 rejects malformed reference-target records", RejectMalformedReferenceTargetRecords),
            ("copied producer state is checkout-isolated", RejectCopiedProducerState),
            ("invalid protocol inputs fail closed", RejectInvalidProtocolInputs),
            ("producer state change prevents generation commit", RejectProducerStateChange),
            ("crash windows preserve the old active generation", PreserveOldActiveAtFailurePoints),
            ("old SQLite generation remains readable during replacement", KeepOldGenerationReadable),
            ("tampered immutable generation is not reused", RejectTamperedExistingGeneration),
            ("tampered old active generation blocks replacement", RejectTamperedOldActiveDuringReplacement),
            ("mutated SQLite schema is rejected", RejectMutatedSqliteSchema),
            ("SQLite database reparse point is rejected", RejectSqliteDatabaseReparsePoint),
            ("payload reparse point after validation is rejected", RejectPayloadReparsePointAfterValidation),
            ("active SQLite read index matches the frozen query contract", QueryActiveSqliteIndex),
            ("SQLite search normalizes NFC and preserves stable order", QuerySearchNormalizationAndOrder),
            ("SQLite graph traversal reports shortest depth through cycles", QueryGraphCycles),
            ("SQLite query inputs and offsets fail or page consistently", QueryValidationAndOffsets),
            ("SQLite response envelopes bind opaque cursors", QueryEnvelopeAndCursors),
            ("SQLite sessions default to conservative offline freshness", QueryDefaultFreshness),
            ("old SQLite query session stays pinned during replacement", KeepOldQuerySessionPinned),
            ("SQLite query sessions and cursors are checkout-isolated", QueryCheckoutIsolation),
            ("SQLite query open rejects active content tampering", RejectTamperedQueryGeneration),
            ("SQLite applies a producer delta into a new immutable revision", ApplyProducerDelta),
            ("SQLite applies path exchange and zero-operation sequences", ApplyPathExchangeAndNoOp),
            ("delta apply failure preserves the previous consumer revision", PreserveConsumerDuringDeltaFailure),
            ("legacy schema v1 rebuilds into a sequence-addressed v3 revision", RebuildLegacySchemaForDelta),
            ("previous schema v2 remains readable and rebuilds as v3", RebuildPreviousSchema),
            ("delta chain gaps and forks fail closed", RejectDeltaGapAndFork),
            ("tampered delta payload preserves the previous consumer revision", RejectTamperedDeltaPayload),
            ("producer A/B change during delta apply preserves the previous consumer revision", RejectProducerChangeDuringDeltaApply),
            ("MCP status does not create missing project state", ReadMissingMcpStatusWithoutWrites),
            ("MCP status validates active state without mutation", ReadActiveMcpStatusWithoutWrites),
            ("MCP process lease is exclusive per Unity project", EnforceProjectMcpProcessLease),
            ("MCP query batches preserve results and reuse one revision", QueryMcpBatchesAndRevisionReuse),
            ("MCP query manager switches revisions once and rejects old cursors", SwitchMcpQueryRevisionOnce),
            ("MCP query manager enforces queue cancellation and budgets", EnforceMcpQueryBackpressure),
            ("MCP query validation maps bounded stable errors", ValidateMcpQueryErrors),
            ("official MCP client lists and calls all five tools", CallToolsThroughOfficialMcpClient),
            ("two external MCP bridges share one read-only project broker", CallToolsThroughTwoExternalMcpBridges)
        };
        if (realProjectRoot != null)
        {
            tests.Add(("real FixtureProject active snapshot imports", () => BuildRealProject(realProjectRoot)));
        }

        var suite = Stopwatch.StartNew();
        var failures = new List<string>();
        foreach (var test in tests)
        {
            var timer = Stopwatch.StartNew();
            try
            {
                test.Body();
                Console.WriteLine("PASS " + test.Name + " " + timer.Elapsed.TotalMilliseconds.ToString("F1") + " ms");
            }
            catch (Exception error)
            {
                failures.Add(test.Name + ": " + error);
                Console.WriteLine("FAIL " + test.Name + " " + timer.Elapsed.TotalMilliseconds.ToString("F1") + " ms");
            }
        }

        Console.WriteLine(
            "RESULT total=" + tests.Count +
            " passed=" + (tests.Count - failures.Count) +
            " failed=" + failures.Count +
            " duration_ms=" + suite.Elapsed.TotalMilliseconds.ToString("F1"));
        foreach (var failure in failures)
        {
            Console.Error.WriteLine(failure);
        }

        return failures.Count == 0 ? 0 : 1;
    }

    private static void BuildSyntheticGraph()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var first = new GenerationBuilder().Build(fixture.Root);
        AssertEx.Equal(4L, first.AssetCount);
        AssertEx.Equal(3L, first.EdgeCount);
        AssertEx.False(first.ReusedExistingGeneration);
        AssertEx.Equal(4L, QueryInt64(first.DatabasePath, "SELECT count(*) FROM assets;"));
        AssertEx.Equal(3L, QueryInt64(first.DatabasePath, "SELECT count(*) FROM dependency_edges;"));
        AssertEx.Equal(
            fixture.MaterialGuid,
            QueryString(
                first.DatabasePath,
                "SELECT source_guid FROM dependency_edges WHERE target_guid = $target;",
                ("$target", fixture.TextureGuid)));

        var second = new GenerationBuilder().Build(fixture.Root);
        AssertEx.True(second.ReusedExistingGeneration);
        AssertEx.Equal(first.DatabasePath, second.DatabasePath);
        var state = fixture.ReadConsumerState();
        AssertEx.Equal("ready", state.Phase);
        AssertEx.Equal(first.Generation, state.Active?.Generation);
    }

    private static void BuildMeasurementGraphInIsolation()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var productionRoot = Path.Combine(fixture.Root, "Library", "ResDB");
        var productionState = Path.Combine(productionRoot, "state", "producer-state.json");
        var productionStateHash = UnityResDBJson.Sha256Hex(productionState);
        const string relativeRoot =
            "reports/phase5-large-project-v1/work/1234abcd";
        var workspace = Path.Combine(
            productionRoot,
            relativeRoot.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(workspace);
        CopyDirectory(Path.Combine(productionRoot, "state"), Path.Combine(workspace, "state"));
        CopyDirectory(Path.Combine(productionRoot, "export"), Path.Combine(workspace, "export"));

        var report = MeasurementBuildRunner.Run(fixture.Root, relativeRoot);
        AssertEx.Equal("measure-build", Convert.ToString(report["operation"]));
        AssertEx.Equal(productionStateHash, UnityResDBJson.Sha256Hex(productionState));
        AssertEx.False(File.Exists(Path.Combine(productionRoot, "index", "consumer-state.json")));
        AssertEx.True(File.Exists(Path.Combine(workspace, "index", "consumer-state.json")));

        var build = (IDictionary<string, object>)report["build"];
        var databasePath = Convert.ToString(build["database_path"]) ?? string.Empty;
        AssertEx.True(databasePath.StartsWith(
            workspace.Replace('\\', '/'),
            StringComparison.OrdinalIgnoreCase));
        var timings = (IDictionary<string, object>)report["stage_timings_us"];
        foreach (var name in new[]
        {
            "snapshot_validation",
            "sqlite_construction",
            "sqlite_full_validation",
            "consumer_shadow_pointer_commit",
            "generation_build_total",
            "first_query_session_open",
            "first_bounded_search",
            "sidecar_end_to_end"
        })
        {
            AssertEx.True(Convert.ToInt64(timings[name]) >= 0L);
        }

        AssertEx.Throws<ArgumentException>(() =>
            ProjectContext.LoadMeasurement(fixture.Root, workspace));
        AssertEx.Throws<InvalidDataException>(() =>
            ProjectContext.LoadMeasurement(
                fixture.Root,
                "reports/phase5-large-project-v1/work/not-a-workspace"));
        AssertEx.Throws<InvalidDataException>(() =>
            ProjectContext.LoadMeasurement(
                fixture.Root,
                relativeRoot + "/index"));
    }

    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.EnumerateFiles(source))
        {
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), overwrite: false);
        }

        foreach (var directory in Directory.EnumerateDirectories(source))
        {
            CopyDirectory(
                directory,
                Path.Combine(destination, Path.GetFileName(directory)));
        }
    }

    private static void RebuildOlderConsumerStateVersion()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var first = new GenerationBuilder().Build(fixture.Root);
        var project = ProjectContext.Load(fixture.Root);
        var stateStore = new ConsumerStateStore(project);
        var current = stateStore.Read() ?? throw new InvalidDataException(
            "Consumer version fixture is missing state.");
        stateStore.Commit(new ConsumerState(
            "0.1.0",
            current.ProjectId,
            current.InstanceId,
            current.Phase,
            current.Active,
            current.LastError));

        var rebuilt = new GenerationBuilder().Build(fixture.Root);
        var upgraded = stateStore.Read() ?? throw new InvalidDataException(
            "Consumer version fixture was not rebuilt.");

        AssertEx.True(rebuilt.ReusedExistingGeneration);
        AssertEx.Equal(first.DatabasePath, rebuilt.DatabasePath);
        AssertEx.Equal(GenerationBuilder.ConsumerVersion, upgraded.ConsumerVersion);
    }

    private static void BuildReferenceTargetGraph()
    {
        using var fixture = SyntheticProjectFixture.CreateV2();
        fixture.PublishReferenceTargetGraph();
        var project = ProjectContext.Load(fixture.Root);
        AssertEx.Equal(2, project.Settings.ProtocolSchemaVersion);
        AssertEx.Equal("unity_non_code_refs_v1", project.Settings.Coverage.Policy);

        var built = new GenerationBuilder().Build(fixture.Root);
        AssertEx.Equal(4L, built.AssetCount);
        AssertEx.Equal(2L, built.EdgeCount);
        AssertEx.Equal(
            3L,
            QueryInt64(built.DatabasePath, "PRAGMA user_version;"));
        AssertEx.Equal(
            2L,
            QueryInt64(
                built.DatabasePath,
                "SELECT protocol_schema_version FROM index_metadata WHERE singleton = 1;"));

        using var index = SqliteReadIndex.OpenActive(fixture.Root);
        var shader = index.Get(fixture.ShaderGuid).Asset ?? throw new InvalidDataException(
            "Shader reference target is missing.");
        var script = index.Get(fixture.ScriptGuid).Asset ?? throw new InvalidDataException(
            "MonoScript reference target is missing.");
        AssertEx.Equal(AssetNodeRole.ReferenceTarget, shader.NodeRole);
        AssertEx.Equal(AssetNodeRole.ReferenceTarget, script.NodeRole);
        AssertEx.Equal("Example", shader.Name);
        AssertEx.Equal(0, shader.Labels.Count);
        AssertEx.Equal("reference_target", ResDbAssetItem.From(shader).NodeRole);

        var shaderReferences = index.References(fixture.ShaderGuid);
        AssertEx.Equal(1, shaderReferences.Items.Count);
        AssertEx.Equal(fixture.MaterialGuid, shaderReferences.Items[0].Asset.Guid);
        AssertEx.Equal(0, index.Dependencies(fixture.ShaderGuid).Items.Count);

        var scriptReferences = index.References(fixture.ScriptGuid);
        AssertEx.Equal(1, scriptReferences.Items.Count);
        AssertEx.Equal(fixture.PrefabGuid, scriptReferences.Items[0].Asset.Guid);
        AssertEx.Equal(0, index.Dependencies(fixture.ScriptGuid).Items.Count);

        using var manager = new ResDbQueryManager(project);
        var status = new ResDbStatusService(project, manager).Read();
        AssertEx.Equal(2, status.Coverage.SettingsSchemaVersion);
        AssertEx.Equal(2, status.Coverage.ProtocolSchemaVersion);
        AssertEx.Equal("unity_non_code_refs_v1", status.Coverage.Policy);
        AssertEx.SequenceEqual(
            new[]
            {
                "UnityEditor.CoreModule:UnityEditor.MonoScript",
                "UnityEngine.CoreModule:UnityEngine.Shader"
            },
            status.Coverage.ReferenceTargetMainTypes);
    }

    private static void RejectMalformedReferenceTargetRecords()
    {
        RunInvalidV2Case(
            fixture => fixture.MutateAsset(
                fixture.MaterialGuid,
                asset => asset.Remove("node_role")));
        RunInvalidV2Case(
            fixture => fixture.MutateAsset(
                fixture.MaterialGuid,
                asset => asset["name"] = "NotPathDerived"));
        RunInvalidV2Case(
            fixture => fixture.MutateAsset(
                fixture.MaterialGuid,
                asset => asset["labels"] = UnityResDBJson.Array(new[] { "forbidden" })));
        RunInvalidV2Case(
            fixture => fixture.MutateAsset(
                fixture.MaterialGuid,
                asset => asset["node_role"] = "reference_target"));
        RunInvalidV2Case(
            fixture => fixture.MutateAsset(
                fixture.ShaderGuid,
                asset => asset["importer_type"] =
                    "UnityEditor.CoreModule:UnityEditor.AssetImporter"));
        RunInvalidV2Case(fixture => fixture.AddReferenceTargetOutgoingEdge());
    }

    private static void RunInvalidV2Case(Action<SyntheticProjectFixture> corrupt)
    {
        using var fixture = SyntheticProjectFixture.CreateV2();
        fixture.PublishReferenceTargetGraph();
        corrupt(fixture);
        AssertEx.Throws<InvalidDataException>(() => new GenerationBuilder().Build(fixture.Root));
        var state = new ConsumerStateStore(ProjectContext.Load(fixture.Root)).Read();
        AssertEx.True(state != null);
        AssertEx.Equal("failed", state!.Phase);
        AssertEx.True(state.Active == null);
    }

    private static void ReadMissingMcpStatusWithoutWrites()
    {
        using var fixture = SyntheticProjectFixture.Create();
        var libraryPath = Path.Combine(fixture.Root, "Library");
        var project = ProjectContext.Load(fixture.Root);
        using var manager = new ResDbQueryManager(project);

        var status = new ResDbStatusService(project, manager).Read();

        AssertEx.Equal(1, status.StatusSchemaVersion);
        AssertEx.Equal(GenerationBuilder.ConsumerVersion, status.ServerVersion);
        AssertEx.Equal("stdio", status.Transport);
        AssertEx.True(status.ReadOnly);
        AssertEx.Equal(ResDbStatusStateValues.Missing, status.Producer.State);
        AssertEx.Equal(ResDbStatusStateValues.Missing, status.Consumer.State);
        AssertEx.False(status.Query.Available);
        AssertEx.Equal(
            ResDbQueryUnavailableReasons.ConsumerStateMissing,
            status.Query.UnavailableReason);
        AssertEx.False(Directory.Exists(libraryPath));
    }

    private static void ReadActiveMcpStatusWithoutWrites()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var built = new GenerationBuilder().Build(fixture.Root);
        var before = CaptureFileHashes(fixture.Root);
        var project = ProjectContext.Load(fixture.Root);

        ResDbStatusResponse status;
        using (var manager = new ResDbQueryManager(project))
        {
            var service = new ResDbStatusService(project, manager);
            status = service.Read();
            var second = service.Read();
            AssertEx.True(second.Query.Available);
            AssertEx.Equal(1L, manager.CaptureMetrics().FullValidationCount);
        }

        AssertEx.Equal(ResDbStatusStateValues.Valid, status.Producer.State);
        AssertEx.Equal("ready", status.Producer.Phase);
        AssertEx.False(status.Producer.Dirty ?? true);
        AssertEx.Equal(0L, status.Producer.PendingCount ?? -1L);
        AssertEx.Equal(built.Generation, status.Producer.Generation);
        AssertEx.Equal(0L, status.Producer.Sequence ?? -1L);
        AssertEx.Equal(ResDbStatusStateValues.Valid, status.Consumer.State);
        AssertEx.Equal("ready", status.Consumer.Phase);
        AssertEx.Equal(built.Generation, status.Consumer.Generation);
        AssertEx.Equal(0L, status.Consumer.Sequence ?? -1L);
        AssertEx.True(status.Query.Available);
        AssertEx.Equal(built.Generation, status.Query.Generation);
        AssertEx.Equal(0L, status.Query.Sequence ?? -1L);
        AssertEx.Equal(ReadQueryFreshnessValues.OfflineSnapshot, status.Query.Freshness);
        AssertEx.SequenceEqual(
            new[] { ReadQueryFreshnessReasons.ProducerAvailabilityUnknown },
            status.Query.FreshnessReasons);
        AssertEx.SequenceEqual(before, CaptureFileHashes(fixture.Root));

        File.WriteAllText(built.DatabasePath, "not a SQLite database");
        var invalidBefore = CaptureFileHashes(fixture.Root);
        using var invalidManager = new ResDbQueryManager(project);
        var invalidStatus = new ResDbStatusService(project, invalidManager).Read();
        AssertEx.False(invalidStatus.Query.Available);
        AssertEx.Equal(
            ResDbQueryUnavailableReasons.ActiveRevisionInvalid,
            invalidStatus.Query.UnavailableReason);
        AssertEx.SequenceEqual(invalidBefore, CaptureFileHashes(fixture.Root));
    }

    private static void QueryMcpBatchesAndRevisionReuse()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var built = new GenerationBuilder().Build(fixture.Root);
        var before = CaptureFileHashes(fixture.Root);
        var project = ProjectContext.Load(fixture.Root);
        using var manager = new ResDbQueryManager(project);
        var service = new ResDbMcpQueryService(manager);

        var firstSearch = service.SearchAsync(
                new[]
                {
                    new ResDbSearchRequest { Query = "example", Limit = 2 },
                    new ResDbSearchRequest { Query = "texture", Limit = 1 }
                },
                requireFresh: false,
                CancellationToken.None)
            .GetAwaiter()
            .GetResult();
        AssertEx.Equal(built.Generation, firstSearch.Generation);
        AssertEx.Equal(2, firstSearch.Results.Count);
        AssertEx.Equal(2, firstSearch.Results[0].Items.Count);
        AssertEx.True(firstSearch.Results[0].Truncated);
        AssertEx.Equal(fixture.TextureGuid, firstSearch.Results[1].Items.Single().Guid);

        var continuation = service.SearchAsync(
                new[]
                {
                    new ResDbSearchRequest
                    {
                        Query = "EXAMPLE",
                        Limit = 2,
                        Cursor = firstSearch.Results[0].NextCursor
                    }
                },
                requireFresh: false,
                CancellationToken.None)
            .GetAwaiter()
            .GetResult();
        AssertEx.Equal(2, continuation.Results[0].Items.Count);
        AssertEx.False(continuation.Results[0].Truncated);

        var missingGuid = SyntheticProjectFixture.NewUnityGuid();
        var get = service.GetAsync(
                new[]
                {
                    new ResDbGetRequest { Guid = fixture.TextureGuid },
                    new ResDbGetRequest { Guid = fixture.MaterialGuid },
                    new ResDbGetRequest { Guid = missingGuid }
                },
                requireFresh: false,
                CancellationToken.None)
            .GetAwaiter()
            .GetResult();
        AssertEx.Equal(fixture.TextureGuid, get.Results[0].Items.Single().Guid);
        AssertEx.Equal(fixture.MaterialGuid, get.Results[1].Items.Single().Guid);
        AssertEx.Equal(0, get.Results[2].Items.Count);

        var dependencies = service.DependenciesAsync(
                new[]
                {
                    new ResDbGraphRequest
                    {
                        Guid = fixture.SceneGuid,
                        MaxDepth = 3,
                        Limit = 3
                    },
                    new ResDbGraphRequest
                    {
                        Guid = missingGuid,
                        MaxDepth = 1,
                        Limit = 1
                    }
                },
                requireFresh: false,
                CancellationToken.None)
            .GetAwaiter()
            .GetResult();
        AssertEx.SequenceEqual(
            new[] { 1, 2, 3 },
            dependencies.Results[0].Items.Select(item => item.Depth));
        AssertEx.Equal(
            ResDbMcpErrorCodes.AssetNotFound,
            dependencies.Results[1].Error?.Code);

        var references = service.ReferencesAsync(
                new[]
                {
                    new ResDbGraphRequest
                    {
                        Guid = fixture.TextureGuid,
                        MaxDepth = 3,
                        Limit = 3
                    }
                },
                requireFresh: false,
                CancellationToken.None)
            .GetAwaiter()
            .GetResult();
        AssertEx.SequenceEqual(
            new[] { fixture.MaterialGuid, fixture.PrefabGuid, fixture.SceneGuid },
            references.Results[0].Items.Select(item => item.Asset.Guid));

        var status = new ResDbStatusService(project, manager).Read();
        AssertEx.True(status.Query.Available);
        var metrics = manager.CaptureMetrics();
        AssertEx.Equal(1L, metrics.FullValidationCount);
        AssertEx.Equal(1L, metrics.SessionOpenCount);
        AssertEx.Equal(1, metrics.MaxActiveDatabaseCalls);
        AssertEx.Equal(1, metrics.ActiveConnections);
        AssertEx.Equal(1, metrics.MaxActiveConnections);
        AssertEx.SequenceEqual(before, CaptureFileHashes(fixture.Root));
    }

    private static void SwitchMcpQueryRevisionOnce()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        new GenerationBuilder().Build(fixture.Root);
        var project = ProjectContext.Load(fixture.Root);
        using var manager = new ResDbQueryManager(project);
        var service = new ResDbMcpQueryService(manager);
        var first = service.SearchAsync(
                new[] { new ResDbSearchRequest { Query = "example", Limit = 1 } },
                requireFresh: false,
                CancellationToken.None)
            .GetAwaiter()
            .GetResult();
        var oldCursor = first.Results[0].NextCursor;
        AssertEx.True(oldCursor != null);

        fixture.AppendDelta();
        var replacement = new GenerationBuilder().Build(fixture.Root);
        AssertEx.Equal(1L, replacement.Sequence);
        var calls = Enumerable.Range(0, 16)
            .Select(_ => service.GetAsync(
                new[] { new ResDbGetRequest { Guid = fixture.MaterialGuid } },
                requireFresh: false,
                CancellationToken.None))
            .ToArray();
        Task.WhenAll(calls).GetAwaiter().GetResult();
        AssertEx.True(calls.All(call => call.Result.Sequence == 1));
        var metrics = manager.CaptureMetrics();
        AssertEx.Equal(2L, metrics.FullValidationCount);
        AssertEx.Equal(2L, metrics.SessionOpenCount);
        AssertEx.Equal(1, metrics.MaxActiveConnections);

        AssertMcpError(
            service.SearchAsync(
                new[]
                {
                    new ResDbSearchRequest
                    {
                        Query = "example",
                        Limit = 1,
                        Cursor = oldCursor
                    }
                },
                requireFresh: false,
                CancellationToken.None),
            ResDbMcpErrorCodes.InvalidCursor);
    }

    private static void EnforceMcpQueryBackpressure()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        new GenerationBuilder().Build(fixture.Root);
        var project = ProjectContext.Load(fixture.Root);

        using (var manager = new ResDbQueryManager(project))
        using (var started = new ManualResetEventSlim())
        using (var release = new ManualResetEventSlim())
        {
            var active = manager.QueryAsync(
                (_, token) =>
                {
                    started.Set();
                    WaitHandle.WaitAny(new[] { release.WaitHandle, token.WaitHandle });
                    token.ThrowIfCancellationRequested();
                    return 1;
                });
            AssertEx.True(started.Wait(TimeSpan.FromSeconds(5)));
            var queued = Enumerable.Range(0, 32)
                .Select(index => manager.QueryAsync((_, _) => index))
                .ToArray();
            AssertEx.True(SpinWait.SpinUntil(
                () => manager.CaptureMetrics().QueueDepth == 32,
                TimeSpan.FromSeconds(2)));
            AssertMcpError(
                manager.QueryAsync((_, _) => -1),
                ResDbMcpErrorCodes.ServerBusy);
            var metrics = manager.CaptureMetrics();
            AssertEx.Equal(32, metrics.QueueHighWaterMark);
            AssertEx.Equal(1, metrics.MaxActiveDatabaseCalls);
            release.Set();
            AssertEx.Equal(1, active.GetAwaiter().GetResult());
            Task.WhenAll(queued).GetAwaiter().GetResult();
        }

        using (var manager = new ResDbQueryManager(project))
        using (var started = new ManualResetEventSlim())
        using (var release = new ManualResetEventSlim())
        using (var cancellation = new CancellationTokenSource())
        {
            var active = manager.QueryAsync(
                (_, token) =>
                {
                    started.Set();
                    WaitHandle.WaitAny(new[] { release.WaitHandle, token.WaitHandle });
                    token.ThrowIfCancellationRequested();
                    return 1;
                });
            AssertEx.True(started.Wait(TimeSpan.FromSeconds(5)));
            var cancelled = manager.QueryAsync((_, _) => 2, cancellation.Token);
            AssertEx.True(SpinWait.SpinUntil(
                () => manager.CaptureMetrics().QueueDepth == 1,
                TimeSpan.FromSeconds(2)));
            cancellation.Cancel();
            AssertCancelled(cancelled);
            AssertEx.True(SpinWait.SpinUntil(
                () => manager.CaptureMetrics().QueueDepth == 0,
                TimeSpan.FromSeconds(2)));
            release.Set();
            active.GetAwaiter().GetResult();
        }

        using (var manager = new ResDbQueryManager(
            new ProjectResDbQueryBackend(project),
            new ResDbQueryManagerOptions(
                32,
                TimeSpan.FromMilliseconds(75),
                TimeSpan.FromSeconds(2))))
        using (var started = new ManualResetEventSlim())
        using (var release = new ManualResetEventSlim())
        {
            var active = manager.QueryAsync(
                (_, token) =>
                {
                    started.Set();
                    WaitHandle.WaitAny(new[] { release.WaitHandle, token.WaitHandle });
                    token.ThrowIfCancellationRequested();
                    return 1;
                });
            AssertEx.True(started.Wait(TimeSpan.FromSeconds(5)));
            var expired = manager.QueryAsync((_, _) => 2);
            AssertMcpError(expired, ResDbMcpErrorCodes.ServerBusy);
            release.Set();
            active.GetAwaiter().GetResult();
        }

        using (var manager = new ResDbQueryManager(
            new ProjectResDbQueryBackend(project),
            new ResDbQueryManagerOptions(
                32,
                TimeSpan.FromSeconds(5),
                TimeSpan.FromMilliseconds(250))))
        {
            var exceeded = manager.QueryAsync(
                (_, token) =>
                {
                    token.WaitHandle.WaitOne();
                    token.ThrowIfCancellationRequested();
                    return 1;
                });
            AssertMcpError(exceeded, ResDbMcpErrorCodes.QueryBudgetExceeded);
            AssertEx.Equal(1L, manager.CaptureMetrics().BudgetExceededCalls);
        }
    }

    private static void ValidateMcpQueryErrors()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        new GenerationBuilder().Build(fixture.Root);
        var project = ProjectContext.Load(fixture.Root);
        using var manager = new ResDbQueryManager(project);
        var service = new ResDbMcpQueryService(manager);

        AssertMcpError(
            service.SearchAsync(null, false, CancellationToken.None),
            ResDbMcpErrorCodes.InvalidArguments);
        AssertMcpError(
            service.SearchAsync(
                new[]
                {
                    new ResDbSearchRequest { Query = " example " },
                    new ResDbSearchRequest { Query = "EXAMPLE" }
                },
                false,
                CancellationToken.None),
            ResDbMcpErrorCodes.InvalidArguments);
        AssertMcpError(
            service.SearchAsync(
                new[]
                {
                    new ResDbSearchRequest { Query = "a", Limit = 101 },
                    new ResDbSearchRequest { Query = "b", Limit = 100 }
                },
                false,
                CancellationToken.None),
            ResDbMcpErrorCodes.InvalidArguments);
        AssertMcpError(
            service.GetAsync(
                new[]
                {
                    new ResDbGetRequest { Guid = fixture.MaterialGuid },
                    new ResDbGetRequest { Guid = fixture.MaterialGuid }
                },
                false,
                CancellationToken.None),
            ResDbMcpErrorCodes.InvalidArguments);
        AssertMcpError(
            service.DependenciesAsync(
                Enumerable.Range(1, 9)
                    .Select(depth => new ResDbGraphRequest
                    {
                        Guid = fixture.SceneGuid,
                        MaxDepth = depth,
                        Limit = 1
                    })
                    .ToArray(),
                false,
                CancellationToken.None),
            ResDbMcpErrorCodes.InvalidArguments);
        AssertMcpError(
            service.SearchAsync(
                new[] { new ResDbSearchRequest { Query = "example", Cursor = "invalid" } },
                false,
                CancellationToken.None),
            ResDbMcpErrorCodes.InvalidCursor);
        AssertMcpError(
            service.GetAsync(
                new[] { new ResDbGetRequest { Guid = fixture.MaterialGuid } },
                true,
                CancellationToken.None),
            ResDbMcpErrorCodes.FreshnessRequired);

        using var missing = SyntheticProjectFixture.Create();
        var missingProject = ProjectContext.Load(missing.Root);
        using var missingManager = new ResDbQueryManager(missingProject);
        var missingService = new ResDbMcpQueryService(missingManager);
        AssertMcpError(
            missingService.GetAsync(
                new[] { new ResDbGetRequest { Guid = fixture.MaterialGuid } },
                false,
                CancellationToken.None),
            ResDbMcpErrorCodes.QueryUnavailable);
    }

    private static ResDbMcpErrorException AssertMcpError<T>(
        Task<T> task,
        string expectedCode)
    {
        try
        {
            task.GetAwaiter().GetResult();
        }
        catch (ResDbMcpErrorException error)
        {
            AssertEx.Equal(expectedCode, error.Code);
            return error;
        }

        throw new InvalidOperationException(
            "Expected ResDB MCP error code '" + expectedCode + "'.");
    }

    private static void AssertCancelled<T>(Task<T> task)
    {
        try
        {
            task.GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
            return;
        }

        throw new InvalidOperationException("Expected query task cancellation.");
    }

    private static void CallToolsThroughOfficialMcpClient()
    {
        using var fixture = SyntheticProjectFixture.CreateLongPath();
        fixture.PublishGraph();
        var built = new GenerationBuilder().Build(fixture.Root);
        AssertEx.True(built.DatabasePath.Length >= 248);
        var sidecarExecutable = GetSidecarExecutablePath();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var standardError = new ConcurrentQueue<string>();
        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "unity-resdb-9a-test",
            Command = sidecarExecutable,
            Arguments =
            [
                "mcp",
                "--project-root",
                fixture.Root
            ],
            WorkingDirectory = Path.GetDirectoryName(sidecarExecutable),
            ShutdownTimeout = TimeSpan.FromSeconds(5),
            StandardErrorLines = standardError.Enqueue
        });
        var client = McpClient.CreateAsync(
                transport,
                cancellationToken: timeout.Token)
            .GetAwaiter()
            .GetResult();
        try
        {
            AssertDuplicateMcpProcessRejected(sidecarExecutable, fixture.Root);
            var tools = client.ListToolsAsync(cancellationToken: timeout.Token)
                .GetAwaiter()
                .GetResult();
            AssertEx.Equal(5, tools.Count);
            AssertEx.SequenceEqual(
                new[]
                {
                    "res_dependencies",
                    "res_get",
                    "res_references",
                    "res_search",
                    "resdb_status"
                },
                tools.Select(tool => tool.Name).OrderBy(name => name, StringComparer.Ordinal));
            AssertEx.True(tools.All(tool => tool.ProtocolTool.Annotations?.ReadOnlyHint == true));
            AssertEx.True(tools.All(tool => tool.ProtocolTool.Annotations?.DestructiveHint == false));
            AssertEx.True(tools.All(tool => tool.ProtocolTool.Annotations?.IdempotentHint == true));
            AssertEx.True(tools.All(tool => tool.ProtocolTool.Annotations?.OpenWorldHint == false));

            JsonDocument CallSuccess(
                string name,
                IReadOnlyDictionary<string, object?> arguments)
            {
                var result = client.CallToolAsync(
                        name,
                        arguments,
                        cancellationToken: timeout.Token)
                    .GetAwaiter()
                    .GetResult();
                var text = string.Join(
                    " | ",
                    result.Content.OfType<TextContentBlock>().Select(item => item.Text));
                if (result.IsError == true)
                {
                    throw new InvalidOperationException(
                        "MCP " + name + " call failed. Content: " + text +
                        ". stderr: " + string.Join(" | ", standardError));
                }

                AssertEx.False(text.Contains(fixture.Root, StringComparison.OrdinalIgnoreCase));
                return JsonDocument.Parse(text);
            }

            void CallError(
                string name,
                IReadOnlyDictionary<string, object?> arguments,
                string code)
            {
                var result = client.CallToolAsync(
                        name,
                        arguments,
                        cancellationToken: timeout.Token)
                    .GetAwaiter()
                    .GetResult();
                AssertEx.True(result.IsError == true);
                var text = string.Join(
                    " | ",
                    result.Content.OfType<TextContentBlock>().Select(item => item.Text));
                AssertEx.True(text.Contains(code + ":", StringComparison.Ordinal));
                AssertEx.False(text.Contains(fixture.Root, StringComparison.OrdinalIgnoreCase));
            }

            using (var status = CallSuccess(
                "resdb_status",
                new Dictionary<string, object?>()))
            {
                var root = status.RootElement;
                AssertEx.Equal(1, root.GetProperty("status_schema_version").GetInt32());
                AssertEx.Equal("stdio", root.GetProperty("transport").GetString());
                AssertEx.True(root.GetProperty("read_only").GetBoolean());
                AssertEx.Equal(
                    built.Generation,
                    root.GetProperty("query").GetProperty("generation").GetString());
            }

            using (var search = CallSuccess(
                "res_search",
                new Dictionary<string, object?>
                {
                    ["requests"] = new object[]
                    {
                        new Dictionary<string, object?>
                        {
                            ["query"] = "example",
                            ["limit"] = 1
                        }
                    }
                }))
            {
                var root = search.RootElement;
                AssertEx.Equal(1, root.GetProperty("query_schema_version").GetInt32());
                AssertEx.Equal(built.Generation, root.GetProperty("generation").GetString());
                var result = root.GetProperty("results")[0];
                AssertEx.Equal(1, result.GetProperty("items").GetArrayLength());
                AssertEx.True(result.GetProperty("truncated").GetBoolean());
            }

            var getRequests = new List<object>
            {
                new Dictionary<string, object?> { ["guid"] = fixture.MaterialGuid },
                new Dictionary<string, object?> { ["guid"] = fixture.PrefabGuid },
                new Dictionary<string, object?> { ["guid"] = fixture.SceneGuid },
                new Dictionary<string, object?> { ["guid"] = fixture.TextureGuid }
            };
            while (getRequests.Count < ResDbMcpQueryLimits.MaxGetRequests)
            {
                getRequests.Add(new Dictionary<string, object?>
                {
                    ["guid"] = SyntheticProjectFixture.NewUnityGuid()
                });
            }

            using (var get = CallSuccess(
                "res_get",
                new Dictionary<string, object?> { ["requests"] = getRequests.ToArray() }))
            {
                var results = get.RootElement.GetProperty("results");
                AssertEx.Equal(ResDbMcpQueryLimits.MaxGetRequests, results.GetArrayLength());
                AssertEx.Equal(
                    fixture.MaterialGuid,
                    results[0].GetProperty("items")[0].GetProperty("guid").GetString());
                AssertEx.Equal(0, results[127].GetProperty("items").GetArrayLength());
            }

            var graphRequests = Enumerable.Range(1, ResDbMcpQueryLimits.MaxGraphRequests)
                .Select(depth => (object)new Dictionary<string, object?>
                {
                    ["guid"] = fixture.SceneGuid,
                    ["max_depth"] = depth,
                    ["limit"] = 1
                })
                .ToArray();
            using (var dependencies = CallSuccess(
                "res_dependencies",
                new Dictionary<string, object?> { ["requests"] = graphRequests }))
            {
                AssertEx.Equal(
                    ResDbMcpQueryLimits.MaxGraphRequests,
                    dependencies.RootElement.GetProperty("results").GetArrayLength());
            }

            var referenceRequests = Enumerable.Range(1, ResDbMcpQueryLimits.MaxGraphRequests)
                .Select(depth => (object)new Dictionary<string, object?>
                {
                    ["guid"] = fixture.TextureGuid,
                    ["max_depth"] = depth,
                    ["limit"] = 1
                })
                .ToArray();
            using (var references = CallSuccess(
                "res_references",
                new Dictionary<string, object?> { ["requests"] = referenceRequests }))
            {
                AssertEx.Equal(
                    ResDbMcpQueryLimits.MaxGraphRequests,
                    references.RootElement.GetProperty("results").GetArrayLength());
            }

            var searchRequests = Enumerable.Range(0, ResDbMcpQueryLimits.MaxSearchRequests)
                .Select(index => (object)new Dictionary<string, object?>
                {
                    ["query"] = "bounded-query-" + index,
                    ["limit"] = 1
                })
                .ToArray();
            using (var searchBatch = CallSuccess(
                "res_search",
                new Dictionary<string, object?> { ["requests"] = searchRequests }))
            {
                AssertEx.Equal(
                    ResDbMcpQueryLimits.MaxSearchRequests,
                    searchBatch.RootElement.GetProperty("results").GetArrayLength());
            }

            CallError(
                "res_search",
                new Dictionary<string, object?>
                {
                    ["requests"] = new object[]
                    {
                        new Dictionary<string, object?> { ["query"] = " " }
                    }
                },
                ResDbMcpErrorCodes.InvalidArguments);
            CallError(
                "res_get",
                new Dictionary<string, object?>
                {
                    ["requests"] = new object[]
                    {
                        new Dictionary<string, object?> { ["guid"] = fixture.MaterialGuid }
                    },
                    ["require_fresh"] = true
                },
                ResDbMcpErrorCodes.FreshnessRequired);
            CallError(
                "resdb_status",
                new Dictionary<string, object?> { ["project_root"] = fixture.Root },
                ResDbMcpErrorCodes.InvalidArguments);
            CallError(
                "res_search",
                new Dictionary<string, object?>
                {
                    ["requests"] = new object[]
                    {
                        new Dictionary<string, object?>
                        {
                            ["query"] = "example",
                            ["limt"] = 1
                        }
                    }
                },
                ResDbMcpErrorCodes.InvalidArguments);
            CallError(
                "res_get",
                new Dictionary<string, object?>
                {
                    ["requests"] = new object[]
                    {
                        new Dictionary<string, object?> { ["guid"] = fixture.MaterialGuid }
                    },
                    ["require_freh"] = false
                },
                ResDbMcpErrorCodes.InvalidArguments);
            CallError(
                "res_dependencies",
                new Dictionary<string, object?>
                {
                    ["requests"] = new object[]
                    {
                        new Dictionary<string, object?>
                        {
                            ["guid"] = fixture.SceneGuid,
                            ["max_depth"] = "2"
                        }
                    }
                },
                ResDbMcpErrorCodes.InvalidArguments);
        }
        finally
        {
            client.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    private static void AssertDuplicateMcpProcessRejected(
        string sidecarExecutable,
        string projectRoot)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = sidecarExecutable,
            WorkingDirectory = Path.GetDirectoryName(sidecarExecutable),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };
        startInfo.ArgumentList.Add("mcp");
        startInfo.ArgumentList.Add("--project-root");
        startInfo.ArgumentList.Add(projectRoot);

        using var duplicate = Process.Start(startInfo) ??
            throw new InvalidOperationException("Duplicate MCP process did not start.");
        if (!duplicate.WaitForExit(5000))
        {
            duplicate.Kill(entireProcessTree: true);
            duplicate.WaitForExit();
            throw new InvalidOperationException(
                "Duplicate MCP process did not fail within the bounded startup window.");
        }

        var standardError = duplicate.StandardError.ReadToEnd();
        AssertEx.Equal(1, duplicate.ExitCode);
        AssertEx.True(standardError.Contains(
            "project_mcp_already_running",
            StringComparison.Ordinal));
    }

    private static void EnforceProjectMcpProcessLease()
    {
        using var fixture = SyntheticProjectFixture.CreateV2();
        var project = ProjectContext.Load(fixture.Root);

        using (ResDbProjectProcessLease.Acquire(project))
        {
            var error = AssertEx.Throws<InvalidOperationException>(() =>
                ResDbProjectProcessLease.Acquire(project));
            AssertEx.True(error.Message.Contains(
                "project_mcp_already_running",
                StringComparison.Ordinal));
        }

        using var reacquired = ResDbProjectProcessLease.Acquire(project);
    }

    private static string GetSidecarExecutablePath()
    {
        var targetFrameworkDirectory = new DirectoryInfo(AppContext.BaseDirectory);
        var configurationDirectory = targetFrameworkDirectory.Parent ??
            throw new InvalidDataException("Test output has no configuration directory.");
        var fixtureProjectDirectory = configurationDirectory.Parent ??
            throw new InvalidDataException("Test output has no project directory.");
        var binDirectory = fixtureProjectDirectory.Parent ??
            throw new InvalidDataException("Test output has no bin directory.");
        var executable = Path.Combine(
            binDirectory.FullName,
            "UnityResDB.Sidecar",
            configurationDirectory.Name,
            "net10.0",
            "win-x64",
            "UnityResDB.Sidecar.exe");
        if (!File.Exists(executable))
        {
            throw new FileNotFoundException(
                "Sidecar apphost was not produced beside the test build.",
                executable);
        }

        return executable;
    }

    private static IReadOnlyList<string> CaptureFileHashes(string root)
    {
        return Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(path =>
            {
                var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
                var hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)))
                    .ToLowerInvariant();
                return relative + "=" + hash;
            })
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();
    }

    private static void BuildEmptySnapshot()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishEmpty();
        var result = new GenerationBuilder().Build(fixture.Root);
        AssertEx.Equal(0L, result.AssetCount);
        AssertEx.Equal(0L, result.EdgeCount);
        AssertEx.Equal(0L, QueryInt64(result.DatabasePath, "SELECT count(*) FROM assets;"));
        AssertEx.Equal("ready", fixture.ReadConsumerState().Phase);
    }

    private static void ImportSequenceZeroSnapshotStreaming()
    {
        const int assetCount = 4096;
        const int edgesPerAsset = 4;
        const int edgeCount = assetCount * edgesPerAsset;
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishCapacity(assetCount, edgesPerAsset);

        var result = new GenerationBuilder().Build(fixture.Root);

        AssertEx.Equal((long)assetCount, result.AssetCount);
        AssertEx.Equal((long)edgeCount, result.EdgeCount);
        AssertEx.Equal((long)assetCount, result.ImportMetrics.SnapshotAssetRecords);
        AssertEx.Equal((long)edgeCount, result.ImportMetrics.SnapshotEdgeRecords);
        AssertEx.Equal(1, result.ImportMetrics.MaxInFlightSnapshotRecords);
        AssertEx.False(result.ImportMetrics.GraphMaterialized);
        AssertEx.True(
            result.ImportMetrics.PeakManagedBytes >= result.ImportMetrics.BaselineManagedBytes);
        AssertEx.True(
            result.ImportMetrics.PeakWorkingSetBytes >=
            result.ImportMetrics.BaselineWorkingSetBytes);
        AssertEx.True(
            result.ImportMetrics.PeakPrivateBytes >= result.ImportMetrics.BaselinePrivateBytes);
    }

    private static void ImportSequenceOneDeltaStreaming()
    {
        const int assetCount = 4096;
        const int edgesPerAsset = 4;
        const int edgeCount = assetCount * edgesPerAsset;
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishCapacity(assetCount, edgesPerAsset);
        new GenerationBuilder().Build(fixture.Root);
        fixture.AppendCapacityDelta(assetCount, assetCount, edgesPerAsset);

        var result = new GenerationBuilder().Build(fixture.Root);

        AssertEx.Equal(1L, result.Sequence);
        AssertEx.Equal((long)assetCount, result.AssetCount);
        AssertEx.Equal((long)edgeCount, result.EdgeCount);
        AssertEx.Equal(0L, result.ImportMetrics.SnapshotAssetRecords);
        AssertEx.Equal(0L, result.ImportMetrics.SnapshotEdgeRecords);
        AssertEx.Equal(0, result.ImportMetrics.MaxInFlightSnapshotRecords);
        AssertEx.True(result.ImportMetrics.DeltaOperationPasses >= 2);
        AssertEx.Equal(
            (long)assetCount * result.ImportMetrics.DeltaOperationPasses,
            result.ImportMetrics.DeltaOperationRecords);
        AssertEx.Equal(1, result.ImportMetrics.MaxInFlightDeltaOperationRecords);
        AssertEx.False(result.ImportMetrics.GraphMaterialized);
        AssertEx.Equal(
            (long)assetCount,
            QueryInt64(
                result.DatabasePath,
                "SELECT count(*) FROM asset_labels WHERE label = $label;",
                ("$label", "delta-updated")));
        AssertEx.True(
            result.ImportMetrics.PeakManagedBytes >= result.ImportMetrics.BaselineManagedBytes);
        AssertEx.True(
            result.ImportMetrics.PeakWorkingSetBytes >=
            result.ImportMetrics.BaselineWorkingSetBytes);
        AssertEx.True(
            result.ImportMetrics.PeakPrivateBytes >= result.ImportMetrics.BaselinePrivateBytes);
    }

    private static void ApplyProducerDelta()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var first = new GenerationBuilder().Build(fixture.Root);
        using var oldIndex = SqliteReadIndex.OpenActive(fixture.Root);
        var movedMaterial = SyntheticProjectFixture.CreateAsset(
            fixture.MaterialGuid,
            "Assets/Materials/Moved.mat",
            "Moved",
            "UnityEngine.CoreModule:UnityEngine.Material",
            "UnityEditor.CoreModule:UnityEditor.AssetImporter",
            "moved");
        var extra = SyntheticProjectFixture.CreateAsset(
            fixture.ExtraGuid,
            "Assets/Audio/Extra.wav",
            "Extra",
            "UnityEngine.AudioModule:UnityEngine.AudioClip",
            "UnityEditor.CoreModule:UnityEditor.AudioImporter",
            "audio");
        fixture.AppendDelta(
            new PutAssetOperation(
                "Assets/Materials/Example.mat",
                movedMaterial,
                new[] { fixture.TextureGuid }),
            new DeleteAssetOperation(
                fixture.PrefabGuid,
                "Assets/Prefabs/Example.prefab",
                "deleted"),
            new PutAssetOperation(
                null,
                extra,
                new[] { fixture.MaterialGuid }));

        var second = new GenerationBuilder().Build(fixture.Root);
        AssertEx.Equal(first.Generation, second.Generation);
        AssertEx.Equal(1L, second.Sequence);
        AssertEx.False(second.ReusedExistingGeneration);
        AssertEx.False(string.Equals(first.DatabasePath, second.DatabasePath, StringComparison.Ordinal));
        AssertEx.Equal(4L, second.AssetCount);
        AssertEx.Equal(2L, second.EdgeCount);
        AssertEx.Equal(
            "Assets/Materials/Moved.mat",
            QueryString(second.DatabasePath, "SELECT path FROM assets WHERE guid = $guid;", ("$guid", fixture.MaterialGuid)));
        AssertEx.Equal(0L, QueryInt64(
            second.DatabasePath,
            "SELECT count(*) FROM assets WHERE guid = $guid;",
            ("$guid", fixture.PrefabGuid)));
        AssertEx.Equal(0L, QueryInt64(
            second.DatabasePath,
            "SELECT count(*) FROM dependency_edges WHERE target_guid = $guid;",
            ("$guid", fixture.PrefabGuid)));
        AssertEx.True(oldIndex.Get(fixture.PrefabGuid).Found);
        using var current = SqliteReadIndex.OpenActive(fixture.Root);
        AssertEx.Equal(1L, current.Context.Sequence);
        AssertEx.False(current.Get(fixture.PrefabGuid).Found);
        AssertEx.True(current.Get(fixture.ExtraGuid).Found);
    }

    private static void ApplyPathExchangeAndNoOp()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        new GenerationBuilder().Build(fixture.Root);
        fixture.AppendDelta(
            new PutAssetOperation(
                "Assets/Materials/Example.mat",
                SyntheticProjectFixture.CreateAsset(
                    fixture.MaterialGuid,
                    "Assets/Prefabs/Example.prefab",
                    "Example",
                    "UnityEngine.CoreModule:UnityEngine.Material",
                    "UnityEditor.CoreModule:UnityEditor.AssetImporter",
                    "material"),
                new[] { fixture.TextureGuid }),
            new PutAssetOperation(
                "Assets/Prefabs/Example.prefab",
                SyntheticProjectFixture.CreateAsset(
                    fixture.PrefabGuid,
                    "Assets/Materials/Example.mat",
                    "Example",
                    "UnityEngine.CoreModule:UnityEngine.GameObject",
                    "UnityEditor.CoreModule:UnityEditor.PrefabImporter",
                    "prefab"),
                new[] { fixture.MaterialGuid }));
        var sequenceOne = new GenerationBuilder().Build(fixture.Root);
        fixture.AppendDelta();
        var sequenceTwo = new GenerationBuilder().Build(fixture.Root);
        AssertEx.Equal(1L, sequenceOne.Sequence);
        AssertEx.Equal(2L, sequenceTwo.Sequence);
        AssertEx.Equal(sequenceOne.AssetCount, sequenceTwo.AssetCount);
        AssertEx.Equal(sequenceOne.EdgeCount, sequenceTwo.EdgeCount);
        AssertEx.False(string.Equals(
            sequenceOne.DatabasePath,
            sequenceTwo.DatabasePath,
            StringComparison.Ordinal));
        AssertEx.Equal(
            "Assets/Prefabs/Example.prefab",
            QueryString(sequenceTwo.DatabasePath, "SELECT path FROM assets WHERE guid = $guid;", ("$guid", fixture.MaterialGuid)));
        AssertEx.Equal(
            "Assets/Materials/Example.mat",
            QueryString(sequenceTwo.DatabasePath, "SELECT path FROM assets WHERE guid = $guid;", ("$guid", fixture.PrefabGuid)));
    }

    private static void PreserveConsumerDuringDeltaFailure()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var first = new GenerationBuilder().Build(fixture.Root);
        fixture.AppendDelta(new DeleteAssetOperation(
            fixture.SceneGuid,
            "Assets/Scenes/Example.unity",
            "deleted"));
        var injector = new CallbackFailureInjector(
            FailurePoint.BeforeGenerationCommit,
            () => throw new InjectedFailureException(FailurePoint.BeforeGenerationCommit));
        AssertEx.Throws<InjectedFailureException>(() =>
            new GenerationBuilder(injector).Build(fixture.Root));
        var state = fixture.ReadConsumerState();
        AssertEx.Equal(first.Generation, state.Active?.Generation);
        AssertEx.Equal(0L, state.Active?.AppliedSequence ?? -1L);
        using var old = SqliteReadIndex.OpenActive(fixture.Root);
        AssertEx.True(old.Get(fixture.SceneGuid).Found);
    }

    private static void RebuildLegacySchemaForDelta()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var first = new GenerationBuilder().Build(fixture.Root);
        fixture.ConvertActiveRevisionToLegacy(first.DatabasePath);
        using (var legacy = SqliteReadIndex.OpenActive(fixture.Root))
        {
            AssertEx.Equal(0L, legacy.Context.Sequence);
            AssertEx.True(legacy.Get(fixture.MaterialGuid).Found);
        }

        fixture.AppendDelta();
        var injector = new CallbackFailureInjector(
            FailurePoint.BeforeReadyStateCommit,
            () => throw new InjectedFailureException(FailurePoint.BeforeReadyStateCommit));
        AssertEx.Throws<InjectedFailureException>(() =>
            new GenerationBuilder(injector).Build(fixture.Root));
        using (var old = SqliteReadIndex.OpenActive(fixture.Root))
        {
            AssertEx.Equal(0L, old.Context.Sequence);
            AssertEx.True(old.Get(fixture.MaterialGuid).Found);
        }

        var rebuilt = new GenerationBuilder().Build(fixture.Root);

        AssertEx.Equal(first.Generation, rebuilt.Generation);
        AssertEx.Equal(1L, rebuilt.Sequence);
        AssertEx.True(rebuilt.ReusedExistingGeneration);
        AssertEx.Equal(3L, QueryInt64(rebuilt.DatabasePath, "PRAGMA user_version;"));
        AssertEx.False(string.Equals(first.DatabasePath, rebuilt.DatabasePath, StringComparison.Ordinal));
        using var current = SqliteReadIndex.OpenActive(fixture.Root);
        AssertEx.Equal(1L, current.Context.Sequence);
        AssertEx.True(current.Get(fixture.MaterialGuid).Found);
    }

    private static void RebuildPreviousSchema()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var first = new GenerationBuilder().Build(fixture.Root);
        var previousDatabasePath = fixture.ConvertActiveRevisionToPrevious(first.DatabasePath);
        using (var previous = SqliteReadIndex.OpenActive(fixture.Root))
        {
            AssertEx.Equal(0L, previous.Context.Sequence);
            AssertEx.True(previous.Get(fixture.MaterialGuid).Found);
        }

        var rebuilt = new GenerationBuilder().Build(fixture.Root);
        AssertEx.Equal(3L, QueryInt64(rebuilt.DatabasePath, "PRAGMA user_version;"));
        AssertEx.Equal(first.Generation, rebuilt.Generation);
        AssertEx.Equal(4L, rebuilt.AssetCount);
        AssertEx.False(rebuilt.ReusedExistingGeneration);
        AssertEx.False(string.Equals(
            previousDatabasePath,
            rebuilt.DatabasePath,
            StringComparison.Ordinal));
        AssertEx.True(File.Exists(previousDatabasePath));
    }

    private static void RejectDeltaGapAndFork()
    {
        using (var gap = SyntheticProjectFixture.Create())
        {
            gap.PublishGraph();
            var first = new GenerationBuilder().Build(gap.Root);
            gap.AppendDelta();
            gap.AppendDelta();
            gap.DeleteDeltaDirectory(1);

            AssertEx.Throws<InvalidDataException>(() => new GenerationBuilder().Build(gap.Root));
            AssertConsumerRemainsAt(first, gap);
        }

        using (var fork = SyntheticProjectFixture.Create())
        {
            fork.PublishGraph();
            var first = new GenerationBuilder().Build(fork.Root);
            fork.AppendDelta();
            fork.AppendDelta();
            fork.RewriteDeltaPreviousHead(2, new string('f', 64));

            AssertEx.Throws<InvalidDataException>(() => new GenerationBuilder().Build(fork.Root));
            AssertConsumerRemainsAt(first, fork);
        }
    }

    private static void RejectTamperedDeltaPayload()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var first = new GenerationBuilder().Build(fixture.Root);
        fixture.AppendDelta();
        fixture.CorruptDeltaOperations(1);

        AssertEx.Throws<InvalidDataException>(() => new GenerationBuilder().Build(fixture.Root));
        AssertConsumerRemainsAt(first, fixture);
    }

    private static void RejectProducerChangeDuringDeltaApply()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var first = new GenerationBuilder().Build(fixture.Root);
        fixture.AppendDelta();
        var injector = new CallbackFailureInjector(
            FailurePoint.BeforeGenerationCommit,
            () => fixture.AppendDelta());

        AssertEx.Throws<InvalidDataException>(() =>
            new GenerationBuilder(injector).Build(fixture.Root));
        AssertConsumerRemainsAt(first, fixture);
    }

    private static void AssertConsumerRemainsAt(
        GenerationBuildResult expected,
        SyntheticProjectFixture fixture)
    {
        var state = fixture.ReadConsumerState();
        AssertEx.Equal(expected.Generation, state.Active?.Generation);
        AssertEx.Equal(expected.Sequence, state.Active?.AppliedSequence ?? -1L);
        using var old = SqliteReadIndex.OpenActive(fixture.Root);
        AssertEx.True(old.Get(fixture.MaterialGuid).Found);
    }

    private static void RejectCopiedProducerState()
    {
        var projectId = Guid.NewGuid().ToString("D");
        using var checkoutA = SyntheticProjectFixture.Create(projectId);
        using var checkoutB = SyntheticProjectFixture.Create(projectId);
        checkoutA.PublishGraph();
        checkoutB.CopyProducerStateFrom(checkoutA);
        AssertEx.NotEqual(
            ProjectContext.Load(checkoutA.Root).Settings.InstanceId,
            ProjectContext.Load(checkoutB.Root).Settings.InstanceId);
        AssertEx.Throws<InvalidDataException>(() => new GenerationBuilder().Build(checkoutB.Root));
        AssertEx.False(Directory.Exists(Path.Combine(
            checkoutB.Root,
            "Library",
            "ResDB",
            "index")));
    }

    private static void RejectInvalidProtocolInputs()
    {
        RunInvalidCase(
            fixture => fixture.CorruptManifestWithoutUpdatingPointer(),
            buildStarted: false);
        RunInvalidCase(
            fixture => fixture.CorruptAssetsWithoutUpdatingManifest(),
            buildStarted: false);
        RunInvalidCase(
            fixture => fixture.MakeAssetsPayloadNonCanonical(),
            buildStarted: true);
        RunInvalidCase(
            fixture => fixture.MakeDependencyGraphDangling(),
            buildStarted: true);
        AssertEx.Throws<InvalidDataException>(() => new ConsumerState(
            GenerationBuilder.ConsumerVersion,
            Guid.NewGuid().ToString("D").ToLowerInvariant(),
            new string('a', 64),
            "applying",
            null,
            null).ToCanonicalBytes());
    }

    private static void RunInvalidCase(
        Action<SyntheticProjectFixture> corrupt,
        bool buildStarted)
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        corrupt(fixture);
        AssertEx.Throws<InvalidDataException>(() => new GenerationBuilder().Build(fixture.Root));
        var indexRoot = Path.Combine(
            fixture.Root,
            "Library",
            "ResDB",
            "index");
        var consumerState = new ConsumerStateStore(ProjectContext.Load(fixture.Root)).Read();
        if (buildStarted)
        {
            AssertEx.True(consumerState != null);
            AssertEx.Equal("failed", consumerState!.Phase);
            AssertEx.True(consumerState.Active == null);
            AssertEx.True(!string.IsNullOrWhiteSpace(consumerState.LastError));
        }
        else
        {
            AssertEx.True(consumerState == null);
            AssertEx.False(Directory.Exists(indexRoot));
        }

        var stagingRoot = Path.Combine(indexRoot, "staging");
        AssertEx.True(
            !Directory.Exists(stagingRoot) ||
            !Directory.EnumerateFileSystemEntries(stagingRoot).Any());
        AssertEx.False(Directory.Exists(Path.Combine(indexRoot, "generations")));
        AssertEx.True(
            !Directory.Exists(indexRoot) ||
            !Directory.EnumerateFiles(indexRoot, "*.sqlite", SearchOption.AllDirectories).Any());
    }

    private static void RejectProducerStateChange()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var oldResult = new GenerationBuilder().Build(fixture.Root);
        fixture.PublishGraph(includeExtraAsset: true);
        var attemptedGeneration = fixture.Generation;
        var injector = new CallbackFailureInjector(
            FailurePoint.BeforeGenerationCommit,
            () => fixture.PublishGraph(includeExtraAsset: false));
        AssertEx.Throws<InvalidDataException>(() => new GenerationBuilder(injector).Build(fixture.Root));
        var state = fixture.ReadConsumerState();
        AssertEx.Equal("failed", state.Phase);
        AssertEx.Equal(oldResult.Generation, state.Active?.Generation);
        AssertEx.False(Directory.Exists(Path.Combine(
            fixture.Root,
            "Library",
            "ResDB",
            "index",
            "generations",
            attemptedGeneration)));
        AssertEx.Equal(4L, QueryInt64(oldResult.DatabasePath, "SELECT count(*) FROM assets;"));
    }

    private static void PreserveOldActiveAtFailurePoints()
    {
        foreach (var point in Enum.GetValues<FailurePoint>())
        {
            using var fixture = SyntheticProjectFixture.Create();
            fixture.PublishGraph();
            var oldResult = new GenerationBuilder().Build(fixture.Root);
            fixture.PublishGraph(includeExtraAsset: true);
            var replacementGeneration = fixture.Generation;
            var injector = new CallbackFailureInjector(
                point,
                () => throw new InjectedFailureException(point));
            var error = AssertEx.Throws<InjectedFailureException>(
                () => new GenerationBuilder(injector).Build(fixture.Root));
            AssertEx.Equal(point, error.Point);
            var state = fixture.ReadConsumerState();
            AssertEx.Equal("building", state.Phase);
            AssertEx.Equal(oldResult.Generation, state.Active?.Generation);
            AssertEx.Equal(4L, QueryInt64(oldResult.DatabasePath, "SELECT count(*) FROM assets;"));

            var finalExists = Directory.Exists(Path.Combine(
                fixture.Root,
                "Library",
                "ResDB",
                "index",
                "generations",
                replacementGeneration));
            AssertEx.Equal(point == FailurePoint.BeforeReadyStateCommit, finalExists);

            var recovered = new GenerationBuilder().Build(fixture.Root);
            AssertEx.Equal(replacementGeneration, recovered.Generation);
            AssertEx.Equal("ready", fixture.ReadConsumerState().Phase);
            var staging = Path.Combine(
                fixture.Root,
                "Library",
                "ResDB",
                "index",
                "staging");
            AssertEx.True(!Directory.Exists(staging) || !Directory.EnumerateFileSystemEntries(staging).Any());
        }
    }

    private static void KeepOldGenerationReadable()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var oldResult = new GenerationBuilder().Build(fixture.Root);
        using var oldConnection = OpenConnection(oldResult.DatabasePath, SqliteOpenMode.ReadOnly);
        AssertEx.Equal(4L, QueryInt64(oldConnection, "SELECT count(*) FROM assets;"));
        fixture.PublishGraph(includeExtraAsset: true);
        var newResult = new GenerationBuilder().Build(fixture.Root);
        AssertEx.Equal(5L, newResult.AssetCount);
        AssertEx.Equal(4L, QueryInt64(oldConnection, "SELECT count(*) FROM assets;"));
        AssertEx.Equal(5L, QueryInt64(newResult.DatabasePath, "SELECT count(*) FROM assets;"));
        AssertEx.True(File.Exists(oldResult.DatabasePath));
    }

    private static void RejectTamperedExistingGeneration()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var result = new GenerationBuilder().Build(fixture.Root);
        using (var connection = OpenConnection(result.DatabasePath, SqliteOpenMode.ReadWrite))
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "UPDATE assets SET name = 'tampered' WHERE guid = $guid;";
            command.Parameters.AddWithValue("$guid", fixture.MaterialGuid);
            AssertEx.Equal(1, command.ExecuteNonQuery());
        }

        AssertEx.Throws<InvalidDataException>(() => new GenerationBuilder().Build(fixture.Root));
        var state = fixture.ReadConsumerState();
        AssertEx.Equal(result.Generation, state.Active?.Generation);
    }

    private static void RejectTamperedOldActiveDuringReplacement()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var oldResult = new GenerationBuilder().Build(fixture.Root);
        using (var connection = OpenConnection(oldResult.DatabasePath, SqliteOpenMode.ReadWrite))
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "UPDATE assets SET name = 'tampered' WHERE guid = $guid;";
            command.Parameters.AddWithValue("$guid", fixture.MaterialGuid);
            AssertEx.Equal(1, command.ExecuteNonQuery());
        }

        fixture.PublishGraph(includeExtraAsset: true);
        AssertEx.Throws<InvalidDataException>(() => new GenerationBuilder().Build(fixture.Root));
        AssertEx.Equal(oldResult.Generation, fixture.ReadConsumerState().Active?.Generation);
    }

    private static void RejectMutatedSqliteSchema()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var result = new GenerationBuilder().Build(fixture.Root);
        using (var connection = OpenConnection(result.DatabasePath, SqliteOpenMode.ReadWrite))
        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                PRAGMA writable_schema=ON;
                UPDATE sqlite_schema
                SET sql = replace(sql, 'STRICT, WITHOUT ROWID', 'STRICT')
                WHERE type = 'table' AND name = 'assets';
                PRAGMA writable_schema=OFF;
                """;
            command.ExecuteNonQuery();
        }

        AssertEx.Throws<InvalidDataException>(() => new GenerationBuilder().Build(fixture.Root));
        AssertEx.Equal(result.Generation, fixture.ReadConsumerState().Active?.Generation);
    }

    private static void RejectSqliteDatabaseReparsePoint()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var result = new GenerationBuilder().Build(fixture.Root);
        var target = Path.Combine(
            Path.GetTempPath(),
            "unity-resdb-sidecar-tests",
            Guid.NewGuid().ToString("N") + ".sqlite");
        try
        {
            File.Move(result.DatabasePath, target);
            CreateFileSymbolicLink(result.DatabasePath, target);
            AssertEx.Throws<InvalidDataException>(() => new GenerationBuilder().Build(fixture.Root));
        }
        finally
        {
            TryDeleteFile(result.DatabasePath);
            TryDeleteFile(target);
        }
    }

    private static void RejectPayloadReparsePointAfterValidation()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var target = Path.Combine(
            Path.GetTempPath(),
            "unity-resdb-sidecar-tests",
            Guid.NewGuid().ToString("N") + ".jsonl");
        var injector = new CallbackFailureInjector(
            FailurePoint.AfterBuildingStateCommit,
            () => fixture.ReplaceAssetsPayloadWithSymbolicLink(target));
        try
        {
            AssertEx.Throws<InvalidDataException>(() => new GenerationBuilder(injector).Build(fixture.Root));
            AssertEx.Equal("failed", fixture.ReadConsumerState().Phase);
        }
        finally
        {
            TryDeleteFile(target);
        }
    }

    private static void QueryActiveSqliteIndex()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var built = new GenerationBuilder().Build(fixture.Root);
        var project = ProjectContext.Load(fixture.Root);
        using var index = SqliteReadIndex.OpenActive(fixture.Root);

        AssertEx.Equal(project.Settings.ProjectId, index.Context.ProjectId);
        AssertEx.Equal(project.Settings.InstanceId, index.Context.InstanceId);
        AssertEx.Equal(project.Settings.SettingsHash, index.Context.SettingsHash);
        AssertEx.Equal(built.Generation, index.Context.Generation);
        AssertEx.Equal(0L, index.Context.Sequence);
        AssertEx.Equal(
            project.Settings.SettingsHash,
            index.Context.Coverage.ComputeSettingsHash());
        AssertEx.Equal(built.DatabasePath, index.DatabasePath);

        AssertEx.SequenceEqual(
            new[]
            {
                fixture.MaterialGuid,
                fixture.PrefabGuid,
                fixture.SceneGuid,
                fixture.TextureGuid
            },
            index.Search("  EXAMPLE  ").Items.Select(asset => asset.Guid));
        var found = index.Get(fixture.MaterialGuid);
        AssertEx.True(found.Found);
        AssertEx.Equal(fixture.MaterialGuid, found.Asset?.Guid);
        AssertEx.SequenceEqual(new[] { "fixture", "material" }, found.Asset?.Labels ?? Array.Empty<string>());
        AssertEx.False(index.Get(SyntheticProjectFixture.NewUnityGuid()).Found);

        AssertGraph(
            index.Dependencies(fixture.SceneGuid, 3).Items,
            (fixture.PrefabGuid, 1),
            (fixture.MaterialGuid, 2),
            (fixture.TextureGuid, 3));
        AssertGraph(
            index.References(fixture.TextureGuid, 3).Items,
            (fixture.MaterialGuid, 1),
            (fixture.PrefabGuid, 2),
            (fixture.SceneGuid, 3));
    }

    private static void QuerySearchNormalizationAndOrder()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishSearchVariants();
        new GenerationBuilder().Build(fixture.Root);
        using var index = SqliteReadIndex.OpenActive(fixture.Root);

        AssertEx.SequenceEqual(
            new[] { fixture.TextureGuid },
            index.Search("CAFE\u0301").Items.Select(asset => asset.Guid));
        AssertEx.SequenceEqual(
            new[] { fixture.MaterialGuid, fixture.PrefabGuid },
            index.Search("collision").Items.Select(asset => asset.Guid));
        AssertEx.Equal(
            index.Get(fixture.MaterialGuid).Asset?.NormalizedPath,
            index.Get(fixture.PrefabGuid).Asset?.NormalizedPath);

        AssertEx.Equal(0, index.Search(fixture.SceneGuid).Items.Count);
        AssertEx.Equal(0, index.Search("sceneasset").Items.Count);
        AssertEx.Equal(0, index.Search("assetimporter").Items.Count);
        AssertEx.Equal(0, index.Search("label-only-token").Items.Count);
    }

    private static void QueryGraphCycles()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph(includeCycle: true);
        new GenerationBuilder().Build(fixture.Root);
        using var index = SqliteReadIndex.OpenActive(fixture.Root);

        AssertGraph(
            index.Dependencies(fixture.SceneGuid, ReadQueryLimits.MaxDepth).Items,
            (fixture.PrefabGuid, 1),
            (fixture.MaterialGuid, 2),
            (fixture.TextureGuid, 3));
        AssertGraph(
            index.References(fixture.TextureGuid, ReadQueryLimits.MaxDepth).Items,
            (fixture.MaterialGuid, 1),
            (fixture.PrefabGuid, 2),
            (fixture.SceneGuid, 3));
        AssertGraph(
            index.Dependencies(fixture.SceneGuid, 2).Items,
            (fixture.PrefabGuid, 1),
            (fixture.MaterialGuid, 2));
    }

    private static void QueryValidationAndOffsets()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        new GenerationBuilder().Build(fixture.Root);
        using var index = SqliteReadIndex.OpenActive(fixture.Root);

        var first = index.Search("example", 0, 2);
        var second = index.Search("example", first.NextOffset ?? -1, 2);
        var atEnd = index.Search("example", 4, 2);
        var beyondEnd = index.Search("example", 1000, 2);
        var dependencyFirst = index.Dependencies(fixture.SceneGuid, 3, 0, 2);
        var dependencySecond = index.Dependencies(
            fixture.SceneGuid,
            3,
            dependencyFirst.NextOffset ?? -1,
            2);
        AssertEx.SequenceEqual(
            index.Search("example").Items.Select(asset => asset.Guid),
            first.Items.Concat(second.Items).Select(asset => asset.Guid));
        AssertEx.SequenceEqual(
            new[]
            {
                fixture.PrefabGuid,
                fixture.MaterialGuid,
                fixture.TextureGuid
            },
            dependencyFirst.Items.Concat(dependencySecond.Items)
                .Select(item => item.Asset.Guid));
        AssertEx.Equal(0, atEnd.Items.Count);
        AssertEx.Equal(0, beyondEnd.Items.Count);
        AssertEx.False(atEnd.HasMore);
        AssertEx.False(beyondEnd.HasMore);

        AssertEx.Throws<ArgumentException>(() => index.Search("   "));
        AssertEx.Throws<ArgumentOutOfRangeException>(() => index.Search("example", -1, 1));
        AssertEx.Throws<ArgumentOutOfRangeException>(() => index.Search("example", 0, 0));
        AssertEx.Throws<ArgumentOutOfRangeException>(() =>
            index.Search("example", 0, ReadQueryLimits.MaxPageSize + 1));
        AssertEx.Throws<ArgumentException>(() => index.Get(fixture.TextureGuid.ToUpperInvariant()));
        AssertEx.Throws<ArgumentException>(() => index.Get(null!));
        AssertEx.Throws<ArgumentOutOfRangeException>(() =>
            index.Dependencies(fixture.SceneGuid, 0));
        AssertEx.Throws<ArgumentOutOfRangeException>(() =>
            index.Dependencies(fixture.SceneGuid, ReadQueryLimits.MaxDepth + 1));
        AssertEx.Throws<KeyNotFoundException>(() =>
            index.Dependencies(SyntheticProjectFixture.NewUnityGuid()));
    }

    private static void QueryEnvelopeAndCursors()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        new GenerationBuilder().Build(fixture.Root);
        using var session = ReadQuerySession.OpenActive(
            fixture.Root,
            ReadQueryFreshness.Fresh());

        var first = session.Search("  EXAMPLE  ", limit: 1);
        AssertEx.Equal(ReadQueryFreshnessValues.Fresh, first.Freshness);
        AssertEx.Equal(0, first.FreshnessReasons.Count);
        AssertEx.Equal(session.Context.ProjectId, first.ProjectId);
        AssertEx.Equal(session.Context.InstanceId, first.InstanceId);
        AssertEx.Equal(session.Context.SettingsHash, first.SettingsHash);
        AssertEx.Equal(session.Context.Generation, first.Generation);
        AssertEx.Equal(session.Context.Sequence, first.Sequence);
        AssertEx.Equal(
            session.Context.SettingsHash,
            first.Coverage.ComputeSettingsHash());
        AssertEx.True(first.Truncated);
        AssertEx.True(!string.IsNullOrEmpty(first.NextCursor));
        var second = session.Search("example", limit: 2, cursor: first.NextCursor);
        var third = session.Search("example", limit: 10, cursor: second.NextCursor);
        AssertEx.SequenceEqual(
            new[]
            {
                fixture.MaterialGuid,
                fixture.PrefabGuid,
                fixture.SceneGuid,
                fixture.TextureGuid
            },
            first.Items.Concat(second.Items).Concat(third.Items).Select(asset => asset.Guid));
        AssertEx.False(third.Truncated);
        AssertEx.Equal(null, third.NextCursor);

        var graphCursor = session.Dependencies(
            fixture.SceneGuid,
            maxDepth: 3,
            limit: 1).NextCursor;
        AssertEx.Throws<ReadInvalidCursorException>(() =>
            session.References(
                fixture.SceneGuid,
                maxDepth: 3,
                limit: 1,
                cursor: graphCursor));
        AssertEx.Throws<ReadInvalidCursorException>(() =>
            session.Dependencies(
                fixture.SceneGuid,
                maxDepth: 2,
                limit: 1,
                cursor: graphCursor));
        AssertEx.Throws<ReadInvalidCursorException>(() =>
            session.Dependencies(
                fixture.PrefabGuid,
                maxDepth: 3,
                limit: 1,
                cursor: graphCursor));
        AssertEx.Throws<ReadInvalidCursorException>(() =>
            session.Search("textures", limit: 1, cursor: first.NextCursor));

        var cursor = first.NextCursor ?? throw new InvalidOperationException("Cursor is missing.");
        var tampered = cursor[..^1] + (cursor[^1] == '0' ? '1' : '0');
        AssertEx.Throws<ReadInvalidCursorException>(() =>
            session.Search("example", limit: 1, cursor: tampered));

        var found = session.Get(fixture.TextureGuid);
        var missing = session.Get(SyntheticProjectFixture.NewUnityGuid());
        AssertEx.Equal(1, found.Items.Count);
        AssertEx.Equal(0, missing.Items.Count);
        AssertEx.Equal(null, found.NextCursor);
        AssertEx.Equal(null, missing.NextCursor);
    }

    private static void QueryDefaultFreshness()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        new GenerationBuilder().Build(fixture.Root);
        using var session = ReadQuerySession.OpenActive(fixture.Root);

        var response = session.Search("example");
        AssertEx.Equal(ReadQueryFreshnessValues.OfflineSnapshot, response.Freshness);
        AssertEx.SequenceEqual(
            new[] { ReadQueryFreshnessReasons.ProducerAvailabilityUnknown },
            response.FreshnessReasons);
        var error = AssertEx.Throws<ReadFreshnessRequiredException>(() =>
            session.Search("example", requireFresh: true));
        AssertEx.Equal(ReadQueryFreshnessValues.OfflineSnapshot, error.Freshness.Value);
    }

    private static void KeepOldQuerySessionPinned()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var oldResult = new GenerationBuilder().Build(fixture.Root);
        fixture.PublishGraph(includeExtraAsset: true);
        ReadQuerySession? oldSession = null;
        var injector = new CallbackFailureInjector(
            FailurePoint.AfterBuildingStateCommit,
            () =>
            {
                oldSession = ReadQuerySession.OpenActive(fixture.Root);
                AssertEx.Equal(oldResult.Generation, oldSession.Context.Generation);
                AssertEx.Equal(4, oldSession.Search("example").Items.Count);
            });
        try
        {
            var replacement = new GenerationBuilder(injector).Build(fixture.Root);
            AssertEx.True(oldSession != null);
            AssertEx.Equal(oldResult.Generation, oldSession!.Context.Generation);
            AssertEx.Equal(0, oldSession.Search("extra").Items.Count);
            AssertEx.Equal(4, oldSession.Search("example").Items.Count);

            using var currentSession = ReadQuerySession.OpenActive(fixture.Root);
            AssertEx.Equal(replacement.Generation, currentSession.Context.Generation);
            AssertEx.Equal(1, currentSession.Search("extra").Items.Count);
            AssertEx.True(File.Exists(oldResult.DatabasePath));
        }
        finally
        {
            oldSession?.Dispose();
        }
    }

    private static void QueryCheckoutIsolation()
    {
        var projectId = Guid.NewGuid().ToString("D");
        using var checkoutA = SyntheticProjectFixture.Create(projectId);
        using var checkoutB = SyntheticProjectFixture.Create(projectId);
        checkoutA.PublishGraph();
        checkoutB.PublishGraph(includeExtraAsset: true);
        new GenerationBuilder().Build(checkoutA.Root);
        new GenerationBuilder().Build(checkoutB.Root);
        using var sessionA = ReadQuerySession.OpenActive(checkoutA.Root);
        using var sessionB = ReadQuerySession.OpenActive(checkoutB.Root);

        AssertEx.Equal(sessionA.Context.ProjectId, sessionB.Context.ProjectId);
        AssertEx.NotEqual(sessionA.Context.InstanceId, sessionB.Context.InstanceId);
        AssertEx.Equal(0, sessionA.Search("extra").Items.Count);
        AssertEx.Equal(1, sessionB.Search("extra").Items.Count);
        var cursor = sessionA.Search("example", limit: 1).NextCursor;
        AssertEx.Throws<ReadInvalidCursorException>(() =>
            sessionB.Search("example", limit: 1, cursor: cursor));
    }

    private static void RejectTamperedQueryGeneration()
    {
        using var fixture = SyntheticProjectFixture.Create();
        fixture.PublishGraph();
        var result = new GenerationBuilder().Build(fixture.Root);
        using (var connection = OpenConnection(result.DatabasePath, SqliteOpenMode.ReadWrite))
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "UPDATE assets SET name = 'tampered' WHERE guid = $guid;";
            command.Parameters.AddWithValue("$guid", fixture.MaterialGuid);
            AssertEx.Equal(1, command.ExecuteNonQuery());
        }

        AssertEx.Throws<InvalidDataException>(() => SqliteReadIndex.OpenActive(fixture.Root));
    }

    private static void AssertGraph(
        IReadOnlyList<ReadGraphResult> actual,
        params (string Guid, int Depth)[] expected)
    {
        AssertEx.SequenceEqual(
            expected.Select(item => item.Guid + ":" + item.Depth),
            actual.Select(item => item.Asset.Guid + ":" + item.Depth));
    }

    private static void BuildRealProject(string projectRoot)
    {
        var result = new GenerationBuilder().Build(projectRoot);
        AssertEx.True(result.AssetCount >= 0);
        AssertEx.True(result.EdgeCount >= 0);
        AssertEx.True(File.Exists(result.DatabasePath));
        AssertEx.Equal(result.AssetCount, QueryInt64(result.DatabasePath, "SELECT count(*) FROM assets;"));
        using var session = ReadQuerySession.OpenActive(projectRoot);
        AssertEx.Equal(result.ProjectId, session.Context.ProjectId);
        AssertEx.Equal(result.InstanceId, session.Context.InstanceId);
        AssertEx.Equal(result.SettingsHash, session.Context.SettingsHash);
        AssertEx.Equal(result.Generation, session.Context.Generation);
        var response = session.Search("assets", limit: 1);
        AssertEx.Equal(
            ReadQueryFreshnessValues.OfflineSnapshot,
            response.Freshness);
        AssertEx.Equal(result.AssetCount > 0 ? 1 : 0, response.Items.Count);
    }

    private static string? ParseRealProjectRoot(string[] args)
    {
        if (args.Length == 0)
        {
            return null;
        }

        if (args.Length != 2 || !string.Equals(args[0], "--real-project-root", StringComparison.Ordinal))
        {
            throw new ArgumentException("Expected optional --real-project-root <path>.");
        }

        return Path.GetFullPath(args[1]);
    }

    private static SqliteConnection OpenConnection(string path, SqliteOpenMode mode)
    {
        SqliteRuntime.Initialize();
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = mode,
            Cache = SqliteCacheMode.Private,
            Pooling = false
        }.ConnectionString);
        connection.CreateCollation(
            "RESDB_ORDINAL_V1",
            (left, right) => string.CompareOrdinal(left, right));
        connection.Open();
        return connection;
    }

    internal static SqliteConnection OpenConnectionForFixture(
        string path,
        SqliteOpenMode mode)
    {
        return OpenConnection(path, mode);
    }

    private static long QueryInt64(
        string path,
        string sql,
        params (string Name, object Value)[] parameters)
    {
        using var connection = OpenConnection(path, SqliteOpenMode.ReadOnly);
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var parameter in parameters)
        {
            command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        }

        return Convert.ToInt64(command.ExecuteScalar());
    }

    private static long QueryInt64(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar());
    }

    private static string QueryString(
        string path,
        string sql,
        params (string Name, object Value)[] parameters)
    {
        using var connection = OpenConnection(path, SqliteOpenMode.ReadOnly);
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var parameter in parameters)
        {
            command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        }

        return Convert.ToString(command.ExecuteScalar()) ?? throw new InvalidDataException(
            "Query returned null: " + sql);
    }

    private static void CreateFileSymbolicLink(string linkPath, string targetPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
        File.WriteAllBytes(targetPath, Array.Empty<byte>());
        File.CreateSymbolicLink(linkPath, targetPath);
        var attributes = File.GetAttributes(linkPath);
        if ((attributes & FileAttributes.ReparsePoint) == 0)
        {
            throw new InvalidOperationException("Created link is not a file reparse point: " + linkPath);
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
        }
    }
}

internal sealed class CallbackFailureInjector : IFailureInjector
{
    private readonly FailurePoint point;
    private readonly Action callback;
    private bool invoked;

    public CallbackFailureInjector(FailurePoint point, Action callback)
    {
        this.point = point;
        this.callback = callback;
    }

    public void Hit(FailurePoint candidate)
    {
        if (!invoked && candidate == point)
        {
            invoked = true;
            callback();
        }
    }
}

internal sealed class SyntheticProjectFixture : IDisposable
{
    private readonly string projectId;
    private readonly int settingsSchemaVersion;
    private byte[] assetsBytes = Array.Empty<byte>();
    private byte[] edgesBytes = Array.Empty<byte>();
    private string headManifestSha256 = string.Empty;
    private long sequence;
    private string snapshotManifestSha256 = string.Empty;

    private SyntheticProjectFixture(string root, string projectId, int settingsSchemaVersion)
    {
        Root = root;
        this.projectId = projectId;
        this.settingsSchemaVersion = settingsSchemaVersion;
        Directory.CreateDirectory(Path.Combine(root, "Assets"));
        Directory.CreateDirectory(Path.Combine(root, "Packages"));
        Directory.CreateDirectory(Path.Combine(root, "ProjectSettings"));
        WriteSettings();
        TextureGuid = NewUnityGuid();
        MaterialGuid = NewUnityGuid();
        PrefabGuid = NewUnityGuid();
        SceneGuid = NewUnityGuid();
        ExtraGuid = NewUnityGuid();
    }

    public string Root { get; }

    public string Generation { get; private set; } = string.Empty;

    public string TextureGuid { get; }

    public string MaterialGuid { get; }

    public string PrefabGuid { get; }

    public string SceneGuid { get; }

    public string ExtraGuid { get; }

    public string ShaderGuid => TextureGuid;

    public string ScriptGuid => SceneGuid;

    public static SyntheticProjectFixture Create(string? projectId = null)
    {
        var root = Path.Combine(
            Path.GetTempPath(),
            "unity-resdb-sidecar-tests",
            Guid.NewGuid().ToString("N"));
        return new SyntheticProjectFixture(
            root,
            projectId ?? Guid.NewGuid().ToString("D"),
            UnityResDBProtocol.LegacySettingsSchemaVersion);
    }

    public static SyntheticProjectFixture CreateV2(string? projectId = null)
    {
        var root = Path.Combine(
            Path.GetTempPath(),
            "unity-resdb-sidecar-tests",
            Guid.NewGuid().ToString("N"));
        return new SyntheticProjectFixture(
            root,
            projectId ?? Guid.NewGuid().ToString("D"),
            UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion);
    }

    public static SyntheticProjectFixture CreateLongPath(string? projectId = null)
    {
        var root = Path.Combine(
            Path.GetTempPath(),
            "unity-resdb-sidecar-tests",
            Guid.NewGuid().ToString("N") + "-" + new string('p', 112));
        return new SyntheticProjectFixture(
            root,
            projectId ?? Guid.NewGuid().ToString("D"),
            UnityResDBProtocol.LegacySettingsSchemaVersion);
    }

    public static SyntheticProjectFixture CreateUnder(string parent, string? projectId = null)
    {
        var root = Path.Combine(
            Path.GetFullPath(parent),
            "fixture-" + Guid.NewGuid().ToString("N"));
        return new SyntheticProjectFixture(
            root,
            projectId ?? Guid.NewGuid().ToString("D"),
            UnityResDBProtocol.LegacySettingsSchemaVersion);
    }

    public void PublishEmpty()
    {
        Publish(Array.Empty<AssetRecord>(), Array.Empty<DependencyEdge>());
    }

    public void PublishGraph(bool includeExtraAsset = false, bool includeCycle = false)
    {
        var assets = new List<AssetRecord>
        {
            CreateAsset(
                TextureGuid,
                "Assets/Textures/Example.png",
                "Example",
                "UnityEngine.CoreModule:UnityEngine.Texture2D",
                "UnityEditor.CoreModule:UnityEditor.TextureImporter",
                "fixture",
                "texture"),
            CreateAsset(
                MaterialGuid,
                "Assets/Materials/Example.mat",
                "Example",
                "UnityEngine.CoreModule:UnityEngine.Material",
                "UnityEditor.CoreModule:UnityEditor.AssetImporter",
                "fixture",
                "material"),
            CreateAsset(
                PrefabGuid,
                "Assets/Prefabs/Example.prefab",
                "Example",
                "UnityEngine.CoreModule:UnityEngine.GameObject",
                "UnityEditor.CoreModule:UnityEditor.PrefabImporter",
                "fixture",
                "prefab"),
            CreateAsset(
                SceneGuid,
                "Assets/Scenes/Example.unity",
                "Example",
                "UnityEditor.CoreModule:UnityEditor.SceneAsset",
                "UnityEditor.CoreModule:UnityEditor.AssetImporter",
                "fixture",
                "scene")
        };
        if (includeExtraAsset)
        {
            assets.Add(CreateAsset(
                ExtraGuid,
                "Assets/Audio/Extra.wav",
                "Extra",
                "UnityEngine.AudioModule:UnityEngine.AudioClip",
                "UnityEditor.CoreModule:UnityEditor.AudioImporter",
                "audio",
                "fixture"));
        }

        var edges = new List<DependencyEdge>
        {
            new DependencyEdge(MaterialGuid, TextureGuid),
            new DependencyEdge(PrefabGuid, MaterialGuid),
            new DependencyEdge(SceneGuid, PrefabGuid)
        };
        if (includeCycle)
        {
            edges.Add(new DependencyEdge(TextureGuid, SceneGuid));
        }

        Publish(assets, edges);
    }

    public void PublishReferenceTargetGraph()
    {
        if (settingsSchemaVersion != UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion)
        {
            throw new InvalidOperationException("Reference-target graph requires protocol v2.");
        }

        var assets = new[]
        {
            CreateV2Asset(
                ShaderGuid,
                "Assets/Shaders/Example.shader",
                "UnityEngine.CoreModule:UnityEngine.Shader",
                "UnityEditor.CoreModule:UnityEditor.ShaderImporter",
                AssetNodeRole.ReferenceTarget),
            CreateV2Asset(
                MaterialGuid,
                "Assets/Materials/ExampleMaterial.mat",
                "UnityEngine.CoreModule:UnityEngine.Material",
                "UnityEditor.CoreModule:UnityEditor.AssetImporter",
                AssetNodeRole.Resource),
            CreateV2Asset(
                PrefabGuid,
                "Assets/Prefabs/ExamplePrefab.prefab",
                "UnityEngine.CoreModule:UnityEngine.GameObject",
                "UnityEditor.CoreModule:UnityEditor.PrefabImporter",
                AssetNodeRole.Resource),
            CreateV2Asset(
                ScriptGuid,
                "Assets/Scripts/ExampleBehaviour.cs",
                "UnityEditor.CoreModule:UnityEditor.MonoScript",
                "UnityEditor.CoreModule:UnityEditor.MonoImporter",
                AssetNodeRole.ReferenceTarget)
        };
        var edges = new[]
        {
            new DependencyEdge(MaterialGuid, ShaderGuid),
            new DependencyEdge(PrefabGuid, ScriptGuid)
        };
        Publish(assets, edges);
    }

    public void AddReferenceTargetOutgoingEdge()
    {
        if (settingsSchemaVersion != UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion ||
            string.IsNullOrEmpty(Generation))
        {
            throw new InvalidOperationException(
                "Reference-target outgoing edge corruption requires a published protocol v2 graph.");
        }

        edgesBytes = ConcatenateRecords(new[]
        {
            new DependencyEdge(MaterialGuid, ShaderGuid),
            new DependencyEdge(PrefabGuid, ScriptGuid),
            new DependencyEdge(ShaderGuid, MaterialGuid)
        }
            .OrderBy(edge => edge.SourceGuid, StringComparer.Ordinal)
            .ThenBy(edge => edge.TargetGuid, StringComparer.Ordinal)
            .Select(edge => edge.ToJsonObject()));
        RewriteCurrentManifestAndState();
    }

    public void PublishSearchVariants()
    {
        var assets = new[]
        {
            CreateAsset(
                TextureGuid,
                "Assets/Textures/Caf\u00e9.png",
                "Cafe\u0301",
                "UnityEngine.CoreModule:UnityEngine.Texture2D",
                "UnityEditor.CoreModule:UnityEditor.TextureImporter",
                "label-only-token"),
            CreateAsset(
                MaterialGuid,
                "Assets/Collision/Asset.mat",
                "Collision",
                "UnityEngine.CoreModule:UnityEngine.Material",
                "UnityEditor.CoreModule:UnityEditor.AssetImporter"),
            CreateAsset(
                PrefabGuid,
                "Assets/collision/asset.mat",
                "Collision",
                "UnityEngine.CoreModule:UnityEngine.Material",
                "UnityEditor.CoreModule:UnityEditor.AssetImporter"),
            CreateAsset(
                SceneGuid,
                "Assets/Scenes/Plain.unity",
                "Plain",
                "UnityEditor.CoreModule:UnityEditor.SceneAsset",
                "UnityEditor.CoreModule:UnityEditor.AssetImporter",
                "label-only-token")
        };
        Publish(assets, Array.Empty<DependencyEdge>());
    }

    public void PublishCapacity(int assetCount, int edgesPerAsset)
    {
        if (assetCount < 1 || edgesPerAsset < 1 || edgesPerAsset >= assetCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(assetCount),
                "Capacity fixture counts must define a non-empty bounded graph.");
        }

        Generation = Guid.NewGuid().ToString("D");
        var directory = GetSnapshotDirectory();
        Directory.CreateDirectory(directory);

        using (var stream = new FileStream(
                   GetAssetsPath(),
                   FileMode.CreateNew,
                   FileAccess.Write,
                   FileShare.None,
                   1024 * 1024,
                   FileOptions.SequentialScan))
        {
            for (var index = 0; index < assetCount; index++)
            {
                var name = "CapacityAsset" + index.ToString("D6");
                var asset = CreateAsset(
                    CapacityGuid(index),
                    "Assets/Capacity/" + (index / 1000).ToString("D3") + "/" + name + ".asset",
                    name,
                    "UnityEngine.CoreModule:UnityEngine.Object",
                    "UnityEditor.CoreModule:UnityEditor.AssetImporter");
                WriteRecord(stream, asset.ToJsonObject());
            }
        }

        using (var stream = new FileStream(
                   GetEdgesPath(),
                   FileMode.CreateNew,
                   FileAccess.Write,
                   FileShare.None,
                   1024 * 1024,
                   FileOptions.SequentialScan))
        {
            for (var source = 0; source < assetCount; source++)
            {
                var sourceGuid = CapacityGuid(source);
                var targets = Enumerable.Range(1, edgesPerAsset)
                    .Select(offset => CapacityGuid((source + offset) % assetCount))
                    .OrderBy(value => value, StringComparer.Ordinal);
                foreach (var targetGuid in targets)
                {
                    WriteRecord(
                        stream,
                        new DependencyEdge(sourceGuid, targetGuid).ToJsonObject());
                }
            }
        }

        WriteManifestAndState(
            CreateDescriptor(GetAssetsPath(), assetCount),
            CreateDescriptor(GetEdgesPath(), checked((long)assetCount * edgesPerAsset)));
    }

    public void AppendDelta(params IDeltaOperation[] operations)
    {
        if (string.IsNullOrEmpty(Generation) || string.IsNullOrEmpty(headManifestSha256))
        {
            throw new InvalidOperationException("A snapshot must be published before a delta.");
        }

        var context = ProjectContext.Load(Root);
        var delta = new DeltaOperations(operations);
        var operationsBytes = delta.ToCanonicalBytes();
        var nextSequence = checked(sequence + 1);
        var directory = Path.Combine(
            Root,
            "Library",
            "ResDB",
            "export",
            "deltas",
            Generation,
            nextSequence.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Directory.CreateDirectory(directory);
        File.WriteAllBytes(Path.Combine(directory, "operations.jsonl"), operationsBytes);
        WriteDeltaManifestAndState(
            context,
            nextSequence,
            CreateDescriptor("operations.jsonl", operationsBytes));
    }

    public void AppendCapacityDelta(
        int assetCount,
        int operationCount,
        int edgesPerAsset)
    {
        if (assetCount < 1 ||
            operationCount < 1 ||
            operationCount > assetCount ||
            edgesPerAsset < 1 ||
            edgesPerAsset >= assetCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(operationCount),
                "Capacity delta counts must define a non-empty bounded update.");
        }

        if (string.IsNullOrEmpty(Generation) || string.IsNullOrEmpty(headManifestSha256))
        {
            throw new InvalidOperationException("A snapshot must be published before a delta.");
        }

        var context = ProjectContext.Load(Root);
        var nextSequence = checked(sequence + 1);
        var directory = GetDeltaDirectory(nextSequence);
        Directory.CreateDirectory(directory);
        var operationsPath = Path.Combine(directory, "operations.jsonl");
        using (var stream = new FileStream(
                   operationsPath,
                   FileMode.CreateNew,
                   FileAccess.Write,
                   FileShare.None,
                   1024 * 1024,
                   FileOptions.SequentialScan))
        {
            for (var index = 0; index < operationCount; index++)
            {
                var name = "CapacityAsset" + index.ToString("D6");
                var path =
                    "Assets/Capacity/" +
                    (index / 1000).ToString("D3") +
                    "/" +
                    name +
                    ".asset";
                var asset = CreateAsset(
                    CapacityGuid(index),
                    path,
                    name,
                    "UnityEngine.CoreModule:UnityEngine.Object",
                    "UnityEditor.CoreModule:UnityEditor.AssetImporter",
                    "delta-updated");
                var dependencies = Enumerable.Range(1, edgesPerAsset)
                    .Select(offset => CapacityGuid((index + offset) % assetCount))
                    .OrderBy(value => value, StringComparer.Ordinal)
                    .ToArray();
                WriteRecord(
                    stream,
                    new PutAssetOperation(path, asset, dependencies).ToJsonObject());
            }
        }

        WriteDeltaManifestAndState(
            context,
            nextSequence,
            CreateDescriptor(operationsPath, operationCount));
    }

    private void WriteDeltaManifestAndState(
        ProjectContext context,
        long nextSequence,
        IDictionary<string, object> operationsDescriptor)
    {
        if (nextSequence != checked(sequence + 1))
        {
            throw new InvalidOperationException("Delta sequence does not advance the fixture head.");
        }

        var directory = GetDeltaDirectory(nextSequence);
        var manifest = UnityResDBJson.Object(
            UnityResDBJson.Member("manifest_type", "delta"),
            UnityResDBJson.Member("protocol_schema_version", 1),
            UnityResDBJson.Member("producer_version", "0.1.0"),
            UnityResDBJson.Member("project_id", context.Settings.ProjectId),
            UnityResDBJson.Member("instance_id", context.Settings.InstanceId),
            UnityResDBJson.Member("settings_hash", context.Settings.SettingsHash),
            UnityResDBJson.Member("coverage", context.Settings.Coverage.ToJsonObject()),
            UnityResDBJson.Member("generation", Generation),
            UnityResDBJson.Member(
                "created_utc",
                UnityResDBProtocol.FormatCreatedUtc(DateTime.UtcNow)),
            UnityResDBJson.Member("delta_kind", "declarative_final_state"),
            UnityResDBJson.Member("from_sequence", sequence),
            UnityResDBJson.Member("to_sequence", nextSequence),
            UnityResDBJson.Member("previous_manifest_sha256", headManifestSha256),
            UnityResDBJson.Member("operations", operationsDescriptor));
        var manifestBytes = UnityResDBJson.Serialize(manifest, appendLf: true);
        File.WriteAllBytes(Path.Combine(directory, "manifest.json"), manifestBytes);
        sequence = nextSequence;
        headManifestSha256 = UnityResDBJson.Sha256Hex(manifestBytes);
        WriteProducerState(context);
    }

    public void DeleteDeltaDirectory(long targetSequence)
    {
        var directory = GetDeltaDirectory(targetSequence);
        if (!Directory.Exists(directory))
        {
            throw new InvalidOperationException("Delta fixture directory is missing: " + directory);
        }

        Directory.Delete(directory, recursive: true);
    }

    public void RewriteDeltaPreviousHead(long targetSequence, string previousHead)
    {
        if (targetSequence != sequence)
        {
            throw new InvalidOperationException(
                "The fixture can only repoint the current producer head delta.");
        }

        UnityResDBProtocol.RequireSha256(previousHead, nameof(previousHead));
        var path = Path.Combine(GetDeltaDirectory(targetSequence), "manifest.json");
        var root = UnityResDBJson.RequireObject(
            UnityResDBJson.Parse(File.ReadAllBytes(path)),
            "delta fixture manifest");
        root["previous_manifest_sha256"] = previousHead;
        var bytes = UnityResDBJson.Serialize(root, appendLf: true);
        File.WriteAllBytes(path, bytes);
        headManifestSha256 = UnityResDBJson.Sha256Hex(bytes);
        WriteProducerState(ProjectContext.Load(Root));
    }

    public void CorruptDeltaOperations(long targetSequence)
    {
        var path = Path.Combine(GetDeltaDirectory(targetSequence), "operations.jsonl");
        File.WriteAllBytes(
            path,
            File.ReadAllBytes(path).Concat(new byte[] { (byte)' ' }).ToArray());
    }

    public void ConvertActiveRevisionToLegacy(string currentDatabasePath)
    {
        var revisionDirectory = Path.GetDirectoryName(currentDatabasePath) ??
            throw new InvalidOperationException("Current SQLite fixture has no revision directory.");
        var schemaDirectory = Path.GetDirectoryName(revisionDirectory) ??
            throw new InvalidOperationException("Current SQLite fixture has no schema directory.");
        var generationRoot = Path.GetDirectoryName(schemaDirectory) ??
            throw new InvalidOperationException("Current SQLite fixture has no generation root.");
        var temporary = Path.Combine(
            generationRoot,
            ".legacy-" + Guid.NewGuid().ToString("N") + ".sqlite");
        var legacy = Path.Combine(generationRoot, "resdb.sqlite");
        var schemaField = typeof(SqliteIndex).GetField(
            "LegacySchemaSql",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var schema = schemaField?.GetRawConstantValue() as string ??
            throw new InvalidOperationException("Legacy SQLite schema fixture is unavailable.");

        using (var connection = Program.OpenConnectionForFixture(
            temporary,
            SqliteOpenMode.ReadWriteCreate))
        {
            using (var schemaCommand = connection.CreateCommand())
            {
                schemaCommand.CommandText =
                    "PRAGMA foreign_keys=ON; PRAGMA journal_mode=DELETE; PRAGMA synchronous=FULL;" +
                    schema;
                schemaCommand.ExecuteNonQuery();
            }

            using (var attach = connection.CreateCommand())
            {
                attach.CommandText = "ATTACH DATABASE $source AS current_index;";
                attach.Parameters.AddWithValue("$source", currentDatabasePath);
                attach.ExecuteNonQuery();
            }

            using var transaction = connection.BeginTransaction();
            using (var copy = connection.CreateCommand())
            {
                copy.Transaction = transaction;
                copy.CommandText = """
                    INSERT INTO index_metadata (
                      singleton, index_schema_version, protocol_schema_version,
                      producer_version, consumer_version, project_id, instance_id,
                      settings_hash, generation, created_utc, applied_sequence,
                      snapshot_manifest_sha256, applied_head_manifest_sha256,
                      coverage_jcs, assets_payload_sha256, assets_payload_byte_count,
                      edges_payload_sha256, edges_payload_byte_count,
                      asset_count, edge_count)
                    SELECT singleton, 1, protocol_schema_version,
                           producer_version, consumer_version, project_id, instance_id,
                           settings_hash, generation, created_utc, applied_sequence,
                           snapshot_manifest_sha256, applied_head_manifest_sha256,
                           coverage_jcs, assets_payload_sha256, assets_payload_byte_count,
                           edges_payload_sha256, edges_payload_byte_count,
                           asset_count, edge_count
                    FROM current_index.index_metadata;
                    INSERT INTO assets SELECT * FROM current_index.assets;
                    INSERT INTO asset_labels SELECT * FROM current_index.asset_labels;
                    INSERT INTO dependency_edges SELECT * FROM current_index.dependency_edges;
                    """;
                copy.ExecuteNonQuery();
            }

            transaction.Commit();
        }

        Directory.Delete(revisionDirectory, recursive: true);
        if (!Directory.EnumerateFileSystemEntries(schemaDirectory).Any())
        {
            Directory.Delete(schemaDirectory);
        }

        File.Move(temporary, legacy);
    }

    public string ConvertActiveRevisionToPrevious(string currentDatabasePath)
    {
        var revisionDirectory = Path.GetDirectoryName(currentDatabasePath) ??
            throw new InvalidOperationException("Current SQLite fixture has no revision directory.");
        var schemaDirectory = Path.GetDirectoryName(revisionDirectory) ??
            throw new InvalidOperationException("Current SQLite fixture has no schema directory.");
        var generationDirectory = Path.GetDirectoryName(schemaDirectory) ??
            throw new InvalidOperationException("Current SQLite fixture has no generation directory.");
        var temporary = Path.Combine(
            generationDirectory,
            ".previous-" + Guid.NewGuid().ToString("N") + ".sqlite");
        var schemaField = typeof(SqliteIndex).GetField(
            "PreviousSchemaSql",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var schema = schemaField?.GetValue(null) as string ??
            throw new InvalidOperationException("Previous SQLite schema fixture is unavailable.");

        using (var connection = Program.OpenConnectionForFixture(
            temporary,
            SqliteOpenMode.ReadWriteCreate))
        {
            using (var schemaCommand = connection.CreateCommand())
            {
                schemaCommand.CommandText =
                    "PRAGMA foreign_keys=ON; PRAGMA journal_mode=DELETE; PRAGMA synchronous=FULL;" +
                    schema;
                schemaCommand.ExecuteNonQuery();
            }

            using (var attach = connection.CreateCommand())
            {
                attach.CommandText = "ATTACH DATABASE $source AS current_index;";
                attach.Parameters.AddWithValue("$source", currentDatabasePath);
                attach.ExecuteNonQuery();
            }

            using var transaction = connection.BeginTransaction();
            using (var copy = connection.CreateCommand())
            {
                copy.Transaction = transaction;
                copy.CommandText = """
                    INSERT INTO index_metadata (
                      singleton, index_schema_version, protocol_schema_version,
                      producer_version, consumer_version, project_id, instance_id,
                      settings_hash, generation, created_utc, applied_sequence,
                      snapshot_manifest_sha256, applied_head_manifest_sha256,
                      coverage_jcs, assets_payload_sha256, assets_payload_byte_count,
                      assets_payload_record_count,
                      edges_payload_sha256, edges_payload_byte_count,
                      edges_payload_record_count,
                      materialized_assets_sha256, materialized_assets_byte_count,
                      materialized_edges_sha256, materialized_edges_byte_count,
                      asset_count, edge_count)
                    SELECT singleton, 2, protocol_schema_version,
                           producer_version, consumer_version, project_id, instance_id,
                           settings_hash, generation, created_utc, applied_sequence,
                           snapshot_manifest_sha256, applied_head_manifest_sha256,
                           coverage_jcs, assets_payload_sha256, assets_payload_byte_count,
                           assets_payload_record_count,
                           edges_payload_sha256, edges_payload_byte_count,
                           edges_payload_record_count,
                           materialized_assets_sha256, materialized_assets_byte_count,
                           materialized_edges_sha256, materialized_edges_byte_count,
                           asset_count, edge_count
                    FROM current_index.index_metadata;
                    INSERT INTO assets SELECT * FROM current_index.assets;
                    INSERT INTO asset_labels SELECT * FROM current_index.asset_labels;
                    INSERT INTO dependency_edges SELECT * FROM current_index.dependency_edges;
                    """;
                copy.ExecuteNonQuery();
            }

            transaction.Commit();
        }

        var previousDirectory = Path.Combine(
            generationDirectory,
            Path.GetFileName(revisionDirectory));
        Directory.Delete(revisionDirectory, recursive: true);
        if (!Directory.EnumerateFileSystemEntries(schemaDirectory).Any())
        {
            Directory.Delete(schemaDirectory);
        }

        Directory.CreateDirectory(previousDirectory);
        var previousDatabasePath = Path.Combine(previousDirectory, "resdb.sqlite");
        File.Move(temporary, previousDatabasePath);
        return previousDatabasePath;
    }

    public void CopyProducerStateFrom(SyntheticProjectFixture source)
    {
        var sourcePath = source.GetProducerStatePath();
        var destination = GetProducerStatePath();
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        File.Copy(sourcePath, destination, overwrite: true);
    }

    public void CorruptManifestWithoutUpdatingPointer()
    {
        var path = GetManifestPath();
        var bytes = File.ReadAllBytes(path);
        File.WriteAllBytes(path, bytes.Concat(new byte[] { (byte)' ' }).ToArray());
    }

    public void CorruptAssetsWithoutUpdatingManifest()
    {
        File.WriteAllBytes(GetAssetsPath(), assetsBytes.Concat(new byte[] { (byte)'\n' }).ToArray());
    }

    public void MakeAssetsPayloadNonCanonical()
    {
        if (assetsBytes.Length == 0)
        {
            throw new InvalidOperationException("Fixture has no asset payload.");
        }

        assetsBytes = new byte[] { (byte)' ' }.Concat(assetsBytes).ToArray();
        RewriteCurrentManifestAndState();
    }

    public void MakeDependencyGraphDangling()
    {
        var edge = new DependencyEdge(MaterialGuid, NewUnityGuid());
        edgesBytes = UnityResDBJson.Serialize(edge.ToJsonObject(), appendLf: true);
        RewriteCurrentManifestAndState();
    }

    public void MutateAsset(
        string guid,
        Action<IDictionary<string, object>> mutation)
    {
        ArgumentNullException.ThrowIfNull(mutation);
        var records = new List<IDictionary<string, object>>();
        var found = false;
        using (var reader = new StringReader(Encoding.UTF8.GetString(assetsBytes)))
        {
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Length == 0)
                {
                    continue;
                }

                var record = UnityResDBJson.RequireObject(
                    UnityResDBJson.Parse(Encoding.UTF8.GetBytes(line)),
                    "asset mutation fixture");
                if (string.Equals(
                    UnityResDBJson.RequireString(record, "guid", "asset mutation fixture"),
                    guid,
                    StringComparison.Ordinal))
                {
                    mutation(record);
                    found = true;
                }

                records.Add(record);
            }
        }

        if (!found)
        {
            throw new InvalidOperationException("Asset mutation target was not found: " + guid);
        }

        assetsBytes = ConcatenateRecords(records);
        RewriteCurrentManifestAndState();
    }

    public void ReplaceAssetsPayloadWithSymbolicLink(string targetPath)
    {
        var assetsPath = GetAssetsPath();
        File.WriteAllBytes(targetPath, assetsBytes);
        File.Delete(assetsPath);
        File.CreateSymbolicLink(assetsPath, targetPath);
        var attributes = File.GetAttributes(assetsPath);
        if ((attributes & FileAttributes.ReparsePoint) == 0)
        {
            throw new InvalidOperationException("Created link is not a file reparse point: " + assetsPath);
        }
    }

    public ConsumerState ReadConsumerState()
    {
        var context = ProjectContext.Load(Root);
        return new ConsumerStateStore(context).Read() ?? throw new InvalidDataException(
            "Consumer state is missing.");
    }

    public void Dispose()
    {
        var deadline = Stopwatch.StartNew();
        while (Directory.Exists(Root))
        {
            try
            {
                Directory.Delete(Root, recursive: true);
                return;
            }
            catch (Exception exception) when (
                (exception is IOException || exception is UnauthorizedAccessException) &&
                deadline.Elapsed < TimeSpan.FromSeconds(5))
            {
                Thread.Sleep(50);
            }
        }
    }

    private void Publish(IEnumerable<AssetRecord> assets, IEnumerable<DependencyEdge> edges)
    {
        Generation = Guid.NewGuid().ToString("D");
        assetsBytes = ConcatenateRecords(assets.OrderBy(asset => asset.Guid, StringComparer.Ordinal)
            .Select(asset => asset.ToJsonObject()));
        edgesBytes = ConcatenateRecords(edges
            .OrderBy(edge => edge.SourceGuid, StringComparer.Ordinal)
            .ThenBy(edge => edge.TargetGuid, StringComparer.Ordinal)
            .Select(edge => edge.ToJsonObject()));
        var directory = GetSnapshotDirectory();
        Directory.CreateDirectory(directory);
        File.WriteAllBytes(GetAssetsPath(), assetsBytes);
        File.WriteAllBytes(GetEdgesPath(), edgesBytes);
        RewriteCurrentManifestAndState();
    }

    private void RewriteCurrentManifestAndState()
    {
        var directory = GetSnapshotDirectory();
        Directory.CreateDirectory(directory);
        File.WriteAllBytes(GetAssetsPath(), assetsBytes);
        File.WriteAllBytes(GetEdgesPath(), edgesBytes);
        var assetsDescriptor = CreateDescriptor("assets.jsonl", assetsBytes);
        var edgesDescriptor = CreateDescriptor("edges.jsonl", edgesBytes);
        WriteManifestAndState(assetsDescriptor, edgesDescriptor);
    }

    private void WriteManifestAndState(
        IDictionary<string, object> assetsDescriptor,
        IDictionary<string, object> edgesDescriptor)
    {
        var context = ProjectContext.Load(Root);
        var manifest = UnityResDBJson.Object(
            UnityResDBJson.Member("manifest_type", "snapshot"),
            UnityResDBJson.Member(
                "protocol_schema_version",
                context.Settings.ProtocolSchemaVersion),
            UnityResDBJson.Member("producer_version", "0.1.0"),
            UnityResDBJson.Member("project_id", context.Settings.ProjectId),
            UnityResDBJson.Member("instance_id", context.Settings.InstanceId),
            UnityResDBJson.Member("settings_hash", context.Settings.SettingsHash),
            UnityResDBJson.Member("coverage", context.Settings.Coverage.ToJsonObject()),
            UnityResDBJson.Member("generation", Generation),
            UnityResDBJson.Member(
                "created_utc",
                UnityResDBProtocol.FormatCreatedUtc(DateTime.UtcNow)),
            UnityResDBJson.Member("snapshot_kind", "complete"),
            UnityResDBJson.Member("sequence", 0),
            UnityResDBJson.Member("assets", assetsDescriptor),
            UnityResDBJson.Member("dependency_edges", edgesDescriptor));
        var manifestBytes = UnityResDBJson.Serialize(manifest, appendLf: true);
        File.WriteAllBytes(GetManifestPath(), manifestBytes);
        snapshotManifestSha256 = UnityResDBJson.Sha256Hex(manifestBytes);
        headManifestSha256 = snapshotManifestSha256;
        sequence = 0;
        WriteProducerState(context);
    }

    private void WriteProducerState(ProjectContext context)
    {
        var active = UnityResDBJson.Object(
            UnityResDBJson.Member("generation", Generation),
            UnityResDBJson.Member("settings_hash", context.Settings.SettingsHash),
            UnityResDBJson.Member("snapshot_manifest_sha256", snapshotManifestSha256),
            UnityResDBJson.Member("produced_sequence", sequence),
            UnityResDBJson.Member("head_manifest_sha256", headManifestSha256));
        var state = UnityResDBJson.Object(
            UnityResDBJson.Member("state_type", "producer"),
            UnityResDBJson.Member(
                "protocol_schema_version",
                context.Settings.ProtocolSchemaVersion),
            UnityResDBJson.Member("producer_version", "0.1.0"),
            UnityResDBJson.Member("project_id", context.Settings.ProjectId),
            UnityResDBJson.Member("instance_id", context.Settings.InstanceId),
            UnityResDBJson.Member("settings_hash", context.Settings.SettingsHash),
            UnityResDBJson.Member("phase", "ready"),
            UnityResDBJson.Member("dirty", false),
            UnityResDBJson.Member("pending_count", 0),
            UnityResDBJson.Member("active", active),
            UnityResDBJson.Member("staging_generation", null!),
            UnityResDBJson.Member("last_error", null!));
        var statePath = GetProducerStatePath();
        Directory.CreateDirectory(Path.GetDirectoryName(statePath)!);
        File.WriteAllBytes(statePath, UnityResDBJson.Serialize(state, appendLf: true));
    }

    private void WriteSettings()
    {
        var coverage = UnityResDBJson.Object(
            UnityResDBJson.Member(
                "policy",
                settingsSchemaVersion == UnityResDBProtocol.LegacySettingsSchemaVersion
                    ? UnityResDBProtocol.LegacyCoveragePolicy
                    : UnityResDBProtocol.ReferenceTargetCoveragePolicy),
            UnityResDBJson.Member("roots", UnityResDBJson.Array(new[] { "Assets" })),
            UnityResDBJson.Member("excludes", UnityResDBJson.Array(Array.Empty<string>())),
            UnityResDBJson.Member(
                "included_main_types",
                UnityResDBJson.Array(Array.Empty<string>())),
            UnityResDBJson.Member(
                "excluded_main_types",
                UnityResDBJson.Array(Array.Empty<string>())),
            UnityResDBJson.Member(
                "included_text_extensions",
                UnityResDBJson.Array(Array.Empty<string>())),
            UnityResDBJson.Member(
                "additional_excluded_extensions",
                UnityResDBJson.Array(Array.Empty<string>())));
        if (settingsSchemaVersion == UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion)
        {
            coverage.Add(
                "reference_target_main_types",
                UnityResDBJson.Array(new[]
                {
                    "UnityEditor.CoreModule:UnityEditor.MonoScript",
                    "UnityEngine.CoreModule:UnityEngine.Shader"
                }));
        }

        var settings = UnityResDBJson.Object(
            UnityResDBJson.Member("settings_schema_version", settingsSchemaVersion),
            UnityResDBJson.Member("project_id", projectId),
            UnityResDBJson.Member("coverage", coverage));
        File.WriteAllBytes(
            Path.Combine(Root, "ProjectSettings", "UnityResDBSettings.json"),
            UnityResDBJson.Serialize(settings, appendLf: true));
    }

    public static AssetRecord CreateAsset(
        string guid,
        string path,
        string name,
        string mainType,
        string importerType,
        params string[] labels)
    {
        return new AssetRecord(
            guid,
            path,
            path.Normalize(NormalizationForm.FormC).ToLowerInvariant(),
            name,
            name.Normalize(NormalizationForm.FormC).ToLowerInvariant(),
            Path.GetExtension(path).ToLowerInvariant(),
            mainType,
            importerType,
            labels.OrderBy(label => label, StringComparer.Ordinal).ToArray());
    }

    private static AssetRecord CreateV2Asset(
        string guid,
        string path,
        string mainType,
        string importerType,
        AssetNodeRole nodeRole)
    {
        var name = Path.GetFileNameWithoutExtension(path).Normalize(NormalizationForm.FormC);
        return new AssetRecord(
            guid,
            path,
            path.Normalize(NormalizationForm.FormC).ToLowerInvariant(),
            name,
            name.ToLowerInvariant(),
            Path.GetExtension(path).ToLowerInvariant(),
            mainType,
            importerType,
            Array.Empty<string>(),
            nodeRole,
            UnityResDBProtocol.ReferenceTargetSchemaVersion);
    }

    private static IDictionary<string, object> CreateDescriptor(string file, byte[] bytes)
    {
        return UnityResDBJson.Object(
            UnityResDBJson.Member("file", file),
            UnityResDBJson.Member("record_count", bytes.LongCount(value => value == (byte)'\n')),
            UnityResDBJson.Member("byte_count", bytes.LongLength),
            UnityResDBJson.Member("sha256", UnityResDBJson.Sha256Hex(bytes)));
    }

    private static IDictionary<string, object> CreateDescriptor(string path, long recordCount)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            1024 * 1024,
            FileOptions.SequentialScan);
        var sha256 = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        return UnityResDBJson.Object(
            UnityResDBJson.Member("file", Path.GetFileName(path)),
            UnityResDBJson.Member("record_count", recordCount),
            UnityResDBJson.Member("byte_count", stream.Length),
            UnityResDBJson.Member("sha256", sha256));
    }

    private static void WriteRecord(
        Stream stream,
        IDictionary<string, object> record)
    {
        var bytes = UnityResDBJson.Serialize(record, appendLf: true);
        stream.Write(bytes, 0, bytes.Length);
    }

    private static byte[] ConcatenateRecords(IEnumerable<IDictionary<string, object>> records)
    {
        using var stream = new MemoryStream();
        foreach (var record in records)
        {
            var bytes = UnityResDBJson.Serialize(record, appendLf: true);
            stream.Write(bytes, 0, bytes.Length);
        }

        return stream.ToArray();
    }

    private string GetSnapshotDirectory()
    {
        return Path.Combine(Root, "Library", "ResDB", "export", "snapshots", Generation);
    }

    private string GetDeltaDirectory(long targetSequence)
    {
        return Path.Combine(
            Root,
            "Library",
            "ResDB",
            "export",
            "deltas",
            Generation,
            targetSequence.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private string GetAssetsPath()
    {
        return Path.Combine(GetSnapshotDirectory(), "assets.jsonl");
    }

    private string GetEdgesPath()
    {
        return Path.Combine(GetSnapshotDirectory(), "edges.jsonl");
    }

    private string GetManifestPath()
    {
        return Path.Combine(GetSnapshotDirectory(), "manifest.json");
    }

    private string GetProducerStatePath()
    {
        return Path.Combine(Root, "Library", "ResDB", "state", "producer-state.json");
    }

    public static string NewUnityGuid()
    {
        return Guid.NewGuid().ToString("N");
    }

    public static string CapacityGuid(int index)
    {
        return index.ToString("x32", System.Globalization.CultureInfo.InvariantCulture);
    }
}

internal static class AssertEx
{
    public static void True(bool value)
    {
        if (!value)
        {
            throw new InvalidOperationException("Expected true.");
        }
    }

    public static void False(bool value)
    {
        if (value)
        {
            throw new InvalidOperationException("Expected false.");
        }
    }

    public static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException(
                "Expected '" + expected + "', actual '" + actual + "'.");
        }
    }

    public static void NotEqual<T>(T left, T right)
    {
        if (EqualityComparer<T>.Default.Equals(left, right))
        {
            throw new InvalidOperationException("Expected values to differ: " + left);
        }
    }

    public static void SequenceEqual<T>(IEnumerable<T> expected, IEnumerable<T> actual)
    {
        var expectedItems = expected.ToArray();
        var actualItems = actual.ToArray();
        if (!expectedItems.SequenceEqual(actualItems))
        {
            throw new InvalidOperationException(
                "Expected sequence ['" + string.Join("', '", expectedItems) +
                "'], actual ['" + string.Join("', '", actualItems) + "'].");
        }
    }

    public static T Throws<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T error)
        {
            return error;
        }

        throw new InvalidOperationException("Expected exception " + typeof(T).Name + ".");
    }
}
