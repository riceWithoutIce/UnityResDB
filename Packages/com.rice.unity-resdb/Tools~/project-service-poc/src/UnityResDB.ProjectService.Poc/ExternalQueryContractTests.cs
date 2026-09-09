using System.Globalization;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Aggregator = Rice.UnityResDB.FactAggregator;
using Rice.UnityResDB.QueryTransport;

namespace Rice.UnityResDB.ProjectService;

internal sealed record ExternalQueryIntegrationObservation(
    int QueryTools,
    int PipeListeners,
    int AcceptedPipeClients,
    int MaximumPipeClients,
    int MaximumDatabaseWorkers,
    int MaximumReadConnections,
    int QueueHighWater,
    long FullValidationCount,
    long SessionOpenCount,
    bool BatchFirst,
    bool OldReaderPinned,
    bool FreshnessFailedFast,
    bool ForeignIdentityRejected,
    bool SameUserCrossIntegrityPipeSecurity,
    int MaximumRequestBytes,
    int MaximumResponseBytes);

internal sealed record ExternalQueryContractExecution(
    IReadOnlyList<ContractFixtureResult> Fixtures,
    ExternalQueryIntegrationObservation Observation);

internal static class ExternalQueryContractTests
{
    private static readonly (string Name, Action<QueryTestContext> Run)[] Fixtures =
    {
        ("query_wire_is_canonical_bounded_and_project_bound", QueryWireIsCanonicalBoundedAndProjectBound),
        ("named_pipe_security_is_current_user_and_cross_integrity", NamedPipeSecurityIsCurrentUserAndCrossIntegrity),
        ("external_generation_batch_queries_preserve_relation_semantics", ExternalGenerationBatchQueriesPreserveRelationSemantics),
        ("one_query_manager_reuses_one_validated_connection", OneQueryManagerReusesOneValidatedConnection),
        ("named_pipe_clients_share_one_database_worker", NamedPipeClientsShareOneDatabaseWorker),
        ("replacement_pins_old_reader_and_rejects_old_cursor", ReplacementPinsOldReaderAndRejectsOldCursor),
        ("freshness_and_invalid_active_fail_without_index_work", FreshnessAndInvalidActiveFailWithoutIndexWork),
        ("query_queue_cancellation_and_budgets_are_bounded", QueryQueueCancellationAndBudgetsAreBounded)
    };

    public static ExternalQueryContractExecution Run(ProjectServicePaths paths)
    {
        using var context = new QueryTestContext(paths);
        var fixtures = Fixtures.Select(fixture => RunOne(context, fixture.Name, fixture.Run)).ToArray();
        var manager = context.Manager.CaptureMetrics();
        var broker = context.Broker.CaptureMetrics();
        return new ExternalQueryContractExecution(
            fixtures,
            new ExternalQueryIntegrationObservation(
                QueryTools: 5,
                broker.ListenerCount,
                checked((int)broker.AcceptedClients),
                broker.MaximumActiveClients,
                manager.MaximumActiveDatabaseCalls,
                manager.MaximumActiveConnections,
                manager.QueueHighWaterMark,
                manager.FullValidationCount,
                manager.SessionOpenCount,
                context.BatchFirst,
                context.OldReaderPinned,
                context.FreshnessFailedFast,
                context.ForeignIdentityRejected,
                context.SameUserCrossIntegrityPipeSecurity,
                broker.MaximumRequestBytes,
                broker.MaximumResponseBytes));
    }

    private static ContractFixtureResult RunOne(
        QueryTestContext context,
        string name,
        Action<QueryTestContext> run)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            run(context);
            stopwatch.Stop();
            return new ContractFixtureResult(name, true, ToMicroseconds(stopwatch.ElapsedTicks), null);
        }
        catch (Exception error)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch.ElapsedTicks),
                error.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void QueryWireIsCanonicalBoundedAndProjectBound(QueryTestContext context)
    {
        var request = context.Request(
            ExternalQueryOperations.Search,
            new[] { new { query = "Hero", limit = 2, cursor = (string?)null } });
        var bytes = ExternalQueryWireProtocol.SerializeRequest(request);
        var parsed = ExternalQueryWireProtocol.ParseRequest(bytes);
        Require(
            parsed.Schema == request.Schema &&
            parsed.RequestId == request.RequestId &&
            parsed.Identity == request.Identity &&
            parsed.Operation == request.Operation &&
            parsed.RequireFresh == request.RequireFresh &&
            JsonElement.DeepEquals(parsed.Requests, request.Requests),
            "Canonical query request did not round-trip.");
        var noncanonical = Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(JsonDocument.Parse(bytes).RootElement) + "\n");
        RequireThrows<InvalidDataException>(() =>
            ExternalQueryWireProtocol.ParseRequest(noncanonical));
        var failure = ExternalQueryWireProtocol.Failure(
            request.RequestId,
            ExternalQueryErrorCodes.QueryUnavailable,
            "No validated external query generation is available.");
        var failureBytes = ExternalQueryWireProtocol.SerializeResponse(failure);
        Require(ExternalQueryWireProtocol.ParseResponse(failureBytes) == failure,
            "Canonical query failure response did not round-trip.");
        RequireThrows<InvalidDataException>(() =>
            ExternalQueryWireProtocol.SerializeResponse(new ExternalQueryWireResponse(
                ExternalQueryWireProtocol.ResponseSchema,
                request.RequestId,
                Ok: false,
                Result: null,
                Error: null)));
        Require(
            ExternalQueryWireProtocol.GetPipeName(context.Identity.InstanceId)
                .EndsWith(context.Identity.InstanceId, StringComparison.Ordinal),
            "Pipe name is not deterministically bound to the checkout instance.");
    }

    private static void NamedPipeSecurityIsCurrentUserAndCrossIntegrity(QueryTestContext context)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "The Project Service named-pipe contract requires Windows.");
        }

        var currentUser = WindowsIdentity.GetCurrent().User ?? throw new InvalidOperationException(
            "The contract process has no Windows user SID.");
        var security = ExternalQueryPipeBroker.CreateCurrentUserPipeSecurity();
        var owner = security.GetOwner(typeof(SecurityIdentifier)) ??
            throw new InvalidOperationException("Named-pipe security omitted its owner SID.");
        var rules = security
            .GetAccessRules(includeExplicit: true, includeInherited: false, typeof(SecurityIdentifier))
            .Cast<PipeAccessRule>()
            .ToArray();
        var pipeName = "unity-resdb-contract-" + Guid.NewGuid().ToString("N");
        using var server = ExternalQueryPipeBroker.RunAsMediumIntegrity(() =>
            CreateContractPipe(pipeName, security));
        var accepting = server.WaitForConnectionAsync();
        var impersonatedUser = ExternalQueryPipeBroker.RunAsMediumIntegrity(
            () =>
            {
                if (!OperatingSystem.IsWindows())
                {
                    throw new PlatformNotSupportedException(
                        "The Project Service named-pipe contract requires Windows.");
                }

                using var client = new NamedPipeClientStream(
                    ".",
                    pipeName,
                    PipeDirection.InOut,
                    PipeOptions.None);
                client.Connect(5000);
                client.WriteByte(0x5a);
                client.Flush();
                return WindowsIdentity.GetCurrent().User;
            });
        if (!accepting.Wait(TimeSpan.FromSeconds(5)))
        {
            throw new TimeoutException(
                "The medium-integrity client did not reach the protected project pipe.");
        }

        Require(
            owner.Equals(currentUser) &&
            rules.Length == 1 &&
            rules[0].IdentityReference.Equals(currentUser) &&
            rules[0].AccessControlType == AccessControlType.Allow &&
            rules[0].PipeAccessRights == PipeAccessRights.FullControl,
            "Named-pipe access escaped the current Windows user boundary.");
        Require(
            impersonatedUser != null &&
            impersonatedUser.Equals(currentUser) &&
            server.ReadByte() == 0x5a,
            "Named pipe does not admit the same user from a non-elevated Codex process.");
        context.SameUserCrossIntegrityPipeSecurity = true;
    }

    private static NamedPipeServerStream CreateContractPipe(
        string pipeName,
        PipeSecurity security)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException(
                "The Project Service named-pipe contract requires Windows.");
        }

        return NamedPipeServerStreamAcl.Create(
            pipeName,
            PipeDirection.InOut,
            1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous,
            4096,
            4096,
            security,
            HandleInheritability.None,
            (PipeAccessRights)0);
    }

    private static void ExternalGenerationBatchQueriesPreserveRelationSemantics(
        QueryTestContext context)
    {
        var get = Execute(context, context.Request(
            ExternalQueryOperations.Get,
            new[]
            {
                new { guid = GuidFor(1) },
                new { guid = GuidFor(2) },
                new { guid = GuidFor(4) }
            }));
        var getResults = get.GetProperty("results");
        Require(getResults.GetArrayLength() == 3 &&
                getResults[0].GetProperty("items").GetArrayLength() == 1 &&
                getResults[1].GetProperty("items")[0]
                    .GetProperty("node_kind").GetString() == "identity_only" &&
                getResults[2].GetProperty("items")[0]
                    .GetProperty("node_kind").GetString() == "opaque",
            "Set-oriented Get did not preserve structured, identity-only, and opaque nodes.");

        var dependencies = Execute(context, context.Request(
            ExternalQueryOperations.Dependencies,
            new[] { new { guid = GuidFor(3), max_depth = 1, limit = 10, cursor = (string?)null } }));
        var dependencyItems = dependencies.GetProperty("results")[0].GetProperty("items");
        Require(dependencyItems.GetArrayLength() == 4,
            "Prefab dependency query did not return three assets plus one missing target.");
        Require(dependencyItems.EnumerateArray().Any(item =>
                item.GetProperty("guid").GetString() == GuidFor(5) &&
                item.GetProperty("relation_types").EnumerateArray()
                    .Any(relation => relation.GetString() == "component_script")),
            "Prefab to MonoScript relation classification was lost.");
        Require(dependencyItems.EnumerateArray().Any(item =>
                item.GetProperty("guid").GetString() == GuidFor(99) &&
                item.GetProperty("asset").ValueKind == JsonValueKind.Null &&
                item.GetProperty("target_state").GetString() == "missing_target"),
            "Missing target did not remain queryable as a classified graph node.");

        var references = Execute(context, context.Request(
            ExternalQueryOperations.References,
            new[]
            {
                new { guid = GuidFor(2), max_depth = 2, limit = 10, cursor = (string?)null },
                new { guid = GuidFor(4), max_depth = 1, limit = 10, cursor = (string?)null }
            }));
        var shaderReferences = references.GetProperty("results")[0].GetProperty("items");
        Require(shaderReferences.EnumerateArray().Any(item =>
                item.GetProperty("guid").GetString() == GuidFor(1) &&
                item.GetProperty("depth").GetInt32() == 1 &&
                item.GetProperty("relation_types").EnumerateArray()
                    .Any(relation => relation.GetString() == "material_shader")) &&
            shaderReferences.EnumerateArray().Any(item =>
                item.GetProperty("guid").GetString() == GuidFor(3) &&
                item.GetProperty("depth").GetInt32() == 2),
            "Shader reverse references did not preserve shortest depth and relation type.");
        Require(references.GetProperty("results")[1].GetProperty("items").GetArrayLength() == 2,
            "Texture reverse-reference batch did not return Material and Prefab.");
        context.BatchFirst = true;
    }

    private static void OneQueryManagerReusesOneValidatedConnection(QueryTestContext context)
    {
        for (var index = 0; index < 8; index++)
        {
            _ = Execute(context, context.Request(
                ExternalQueryOperations.Search,
                new[] { new { query = "Assets", limit = 3, cursor = (string?)null } }));
        }

        var metrics = context.Manager.CaptureMetrics();
        Require(metrics.FullValidationCount == 1 && metrics.SessionOpenCount == 1 &&
                metrics.ActiveConnections == 1 && metrics.MaximumActiveConnections == 1 &&
                metrics.MaximumActiveDatabaseCalls == 1,
            "Repeated calls did not reuse one fully validated read session and one worker.");
    }

    private static void NamedPipeClientsShareOneDatabaseWorker(QueryTestContext context)
    {
        var clients = Enumerable.Range(0, 4)
            .Select(_ => new ExternalQueryPipeClient(context.Identity, 5000))
            .ToArray();
        try
        {
            var tasks = clients.Select((client, index) => client.CallAsync(
                    index % 2 == 0 ? ExternalQueryOperations.Search : ExternalQueryOperations.Get,
                    index % 2 == 0
                        ? ExternalQueryWireProtocol.SerializeToElement(
                            new[] { new { query = "Assets", limit = 2, cursor = (string?)null } })
                        : ExternalQueryWireProtocol.SerializeToElement(
                            new[] { new { guid = GuidFor(index + 1) } }),
                    cancellationToken: CancellationToken.None))
                .ToArray();
            Task.WhenAll(tasks).GetAwaiter().GetResult();
            Require(tasks.All(task => task.Result.GetProperty("generation").GetString() ==
                    context.FirstGeneration.Generation),
                "Pipe clients did not share the selected immutable generation.");
        }
        finally
        {
            foreach (var client in clients)
            {
                client.Dispose();
            }
        }

        var manager = context.Manager.CaptureMetrics();
        var broker = context.Broker.CaptureMetrics();
        Require(broker.AcceptedClients >= 4 && broker.MaximumActiveClients >= 2 &&
                manager.MaximumActiveDatabaseCalls == 1 &&
                manager.MaximumActiveConnections == 1,
            "Multiple pipe clients multiplied database workers or read connections.");

        var foreign = context.Identity with { ConfigHash = new string('f', 64) };
        var foreignRequest = ExternalQueryWireProtocol.CreateRequest(
            foreign,
            ExternalQueryOperations.Status,
            requireFresh: false,
            ExternalQueryWireProtocol.SerializeToElement(Array.Empty<object>()));
        var response = RawPipeCall(
            context.Broker.PipeName,
            ExternalQueryWireProtocol.SerializeRequest(foreignRequest));
        Require(!response.Ok && response.Error?.Code == ExternalQueryErrorCodes.InvalidArguments,
            "Foreign project identity crossed the named-pipe dispatch boundary.");
        context.ForeignIdentityRejected = true;
    }

    private static void ReplacementPinsOldReaderAndRejectsOldCursor(QueryTestContext context)
    {
        var firstPage = Execute(context, context.Request(
            ExternalQueryOperations.Search,
            new[] { new { query = "Assets", limit = 1, cursor = (string?)null } }));
        var oldCursor = firstPage.GetProperty("results")[0]
            .GetProperty("next_cursor").GetString() ?? throw new InvalidOperationException(
                "Replacement fixture did not produce a cursor.");
        var oldPointer = context.Publisher.ObserveActiveControl() ??
            throw new InvalidOperationException("First active pointer is missing.");
        using var oldSession = context.Backend.Open(oldPointer, CancellationToken.None);
        context.SecondGeneration = context.PublishGeneration(includeSecondGenerationAsset: true);
        var pinned = oldSession.Search("OnlyInSecond", 10);
        Require(pinned.Items.Count == 0 &&
                oldSession.Context.Generation == context.FirstGeneration.Generation,
            "Old immutable reader changed after active pointer replacement.");
        var second = Execute(context, context.Request(
            ExternalQueryOperations.Search,
            new[] { new { query = "OnlyInSecond", limit = 10, cursor = (string?)null } }));
        Require(second.GetProperty("generation").GetString() == context.SecondGeneration.Generation &&
                second.GetProperty("results")[0].GetProperty("items").GetArrayLength() == 1,
            "Query Manager did not switch exactly to the replacement generation.");
        var exception = RequireThrows<ExternalQueryException>(() =>
            Execute(context, context.Request(
                ExternalQueryOperations.Search,
                new[] { new { query = "Assets", limit = 1, cursor = oldCursor } })));
        Require(exception.Code == ExternalQueryErrorCodes.InvalidCursor,
            "Cursor from the old generation was accepted after replacement.");
        var metrics = context.Manager.CaptureMetrics();
        Require(metrics.FullValidationCount == 2 && metrics.SessionOpenCount == 2 &&
                metrics.MaximumActiveConnections == 1,
            "Replacement caused duplicate validation or simultaneous read connections.");
        context.OldReaderPinned = true;
    }

    private static void FreshnessAndInvalidActiveFailWithoutIndexWork(QueryTestContext context)
    {
        context.Freshness.Set(new ExternalQueryFreshness(
            "lagging",
            new[] { "pending_changes" }));
        using var coldManager = new ExternalProjectQueryManager(
            context.Identity,
            context.Backend,
            context.Freshness,
            ExternalQueryManagerOptions.Default);
        var coldFreshness = RequireThrows<ExternalQueryException>(() =>
            coldManager.ExecuteAsync(context.Request(
                    ExternalQueryOperations.Get,
                    new[] { new { guid = GuidFor(1) } },
                    requireFresh: true))
                .GetAwaiter()
                .GetResult());
        Require(coldFreshness.Code == ExternalQueryErrorCodes.FreshnessRequired &&
                coldManager.CaptureMetrics().SessionOpenCount == 0,
            "Cold require_fresh failure opened a generation session.");
        var before = context.Manager.CaptureMetrics();
        var freshness = RequireThrows<ExternalQueryException>(() =>
            Execute(context, context.Request(
                ExternalQueryOperations.Get,
                new[] { new { guid = GuidFor(1) } },
                requireFresh: true)));
        Require(freshness.Code == ExternalQueryErrorCodes.FreshnessRequired,
            "require_fresh did not fail fast on lagging state.");
        var after = context.Manager.CaptureMetrics();
        Require(after.SessionOpenCount == before.SessionOpenCount,
            "Freshness failure opened another generation session.");
        context.FreshnessFailedFast = true;
        context.Freshness.Set(ExternalQueryFreshness.Fresh());

        var activePath = context.Publisher.ActivePointerPath;
        var valid = File.ReadAllBytes(activePath);
        var invalid = Encoding.UTF8.GetBytes("{\n");
        File.WriteAllBytes(activePath, invalid);
        try
        {
            var unavailable = RequireThrows<ExternalQueryException>(() =>
                Execute(context, context.Request(
                    ExternalQueryOperations.Get,
                    new[] { new { guid = GuidFor(1) } })));
            Require(unavailable.Code == ExternalQueryErrorCodes.QueryUnavailable,
                "Invalid new active state fell back to the cached generation.");
        }
        finally
        {
            File.WriteAllBytes(activePath, valid);
        }
    }

    private static void QueryQueueCancellationAndBudgetsAreBounded(QueryTestContext context)
    {
        using var pressured = new ExternalProjectQueryManager(
            context.Identity,
            context.Backend,
            context.Freshness,
            new ExternalQueryManagerOptions(
                MaximumQueuedCalls: 2,
                QueueWaitBudget: TimeSpan.FromSeconds(2),
                ActiveDatabaseBudget: TimeSpan.FromSeconds(2),
                ArtificialDispatchDelay: TimeSpan.FromMilliseconds(150)));
        var request = context.Request(
            ExternalQueryOperations.Status,
            Array.Empty<object>());
        var first = pressured.ExecuteAsync(request);
        Thread.Sleep(20);
        var second = pressured.ExecuteAsync(request);
        using var cancelled = new CancellationTokenSource();
        var third = pressured.ExecuteAsync(request, cancelled.Token);
        var fourth = pressured.ExecuteAsync(request);
        cancelled.Cancel();
        _ = first.GetAwaiter().GetResult();
        _ = second.GetAwaiter().GetResult();
        RequireThrows<TaskCanceledException>(() => third.GetAwaiter().GetResult());
        var busy = RequireThrows<ExternalQueryException>(() => fourth.GetAwaiter().GetResult());
        Require(busy.Code == ExternalQueryErrorCodes.ServerBusy,
            "Queue overflow did not fail fast with server_busy.");
        var pressureMetrics = pressured.CaptureMetrics();
        Require(pressureMetrics.QueueHighWaterMark == 2 &&
                pressureMetrics.MaximumActiveDatabaseCalls == 1 &&
                pressureMetrics.CancelledCalls >= 1 && pressureMetrics.BusyRejections >= 1,
            "Queue pressure expanded the worker or escaped its capacity.");

        using var budgeted = new ExternalProjectQueryManager(
            context.Identity,
            context.Backend,
            context.Freshness,
            new ExternalQueryManagerOptions(
                MaximumQueuedCalls: 1,
                QueueWaitBudget: TimeSpan.FromSeconds(1),
                ActiveDatabaseBudget: TimeSpan.FromMilliseconds(40),
                ArtificialDispatchDelay: TimeSpan.FromMilliseconds(120)));
        var budget = RequireThrows<ExternalQueryException>(() =>
            budgeted.ExecuteAsync(request).GetAwaiter().GetResult());
        Require(budget.Code == ExternalQueryErrorCodes.QueryBudgetExceeded &&
                budgeted.CaptureMetrics().BudgetExceededCalls == 1,
            "Active database budget did not stop the complete call.");
    }

    private static JsonElement Execute(
        QueryTestContext context,
        ExternalQueryWireRequest request)
    {
        return context.Manager.ExecuteAsync(request).GetAwaiter().GetResult();
    }

    private static ExternalQueryWireResponse RawPipeCall(string pipeName, byte[] request)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var pipe = new NamedPipeClientStream(
            ".",
            pipeName,
            PipeDirection.InOut,
            PipeOptions.Asynchronous);
        pipe.ConnectAsync(5000, timeout.Token).GetAwaiter().GetResult();
        ExternalQueryWireProtocol.WriteFrameAsync(
            pipe,
            request,
            ExternalQueryWireProtocol.MaximumRequestBytes,
            timeout.Token).GetAwaiter().GetResult();
        var response = ExternalQueryWireProtocol.ReadFrameAsync(
            pipe,
            ExternalQueryWireProtocol.MaximumResponseBytes,
            timeout.Token).GetAwaiter().GetResult() ?? throw new EndOfStreamException();
        return ExternalQueryWireProtocol.ParseResponse(response);
    }

    private static TException RequireThrows<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException error)
        {
            return error;
        }

        throw new InvalidOperationException("Expected " + typeof(TException).Name + ".");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static long ToMicroseconds(long elapsedTicks)
    {
        return (long)Math.Round(
            elapsedTicks * 1_000_000d / System.Diagnostics.Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private static string GuidFor(int value) =>
        value.ToString("x32", CultureInfo.InvariantCulture);

    private sealed class QueryTestContext : IDisposable
    {
        private readonly string caseRoot;
        private int generationOrdinal;

        public QueryTestContext(ProjectServicePaths paths)
        {
            caseRoot = paths.CreateCaseRoot("external-query-manager");
            PublicationRoot = Path.Combine(caseRoot, "index");
            Identity = new ExternalQueryWireIdentity(
                "11111111-1111-4111-8111-111111111111",
                new string('a', 64),
                new string('b', 64)).Validate();
            Publisher = new Aggregator.ImmutableGenerationPublisher(caseRoot, PublicationRoot);
            FirstGeneration = PublishGeneration(includeSecondGenerationAsset: false);
            Freshness = new FixedExternalQueryFreshnessSource(ExternalQueryFreshness.Fresh());
            Backend = new PublishedExternalGenerationQueryBackend(
                Identity,
                caseRoot,
                PublicationRoot);
            Manager = new ExternalProjectQueryManager(
                Identity,
                Backend,
                Freshness,
                new ExternalQueryManagerOptions(
                    32,
                    TimeSpan.FromSeconds(5),
                    TimeSpan.FromSeconds(10),
                    TimeSpan.FromMilliseconds(15)));
            Broker = new ExternalQueryPipeBroker(Identity, Manager, listenerCount: 4);
        }

        public ExternalQueryWireIdentity Identity { get; }

        public string PublicationRoot { get; }

        public Aggregator.ImmutableGenerationPublisher Publisher { get; }

        public PublishedExternalGenerationQueryBackend Backend { get; }

        public FixedExternalQueryFreshnessSource Freshness { get; }

        public ExternalProjectQueryManager Manager { get; }

        public ExternalQueryPipeBroker Broker { get; }

        public Aggregator.PublishedGeneration FirstGeneration { get; }

        public Aggregator.PublishedGeneration SecondGeneration { get; set; } = null!;

        public bool BatchFirst { get; set; }

        public bool OldReaderPinned { get; set; }

        public bool FreshnessFailedFast { get; set; }

        public bool ForeignIdentityRejected { get; set; }

        public bool SameUserCrossIntegrityPipeSecurity { get; set; }

        public ExternalQueryWireRequest Request<T>(
            string operation,
            IReadOnlyList<T> requests,
            bool requireFresh = false)
        {
            return ExternalQueryWireProtocol.CreateRequest(
                Identity,
                operation,
                requireFresh,
                ExternalQueryWireProtocol.SerializeToElement(requests));
        }

        public Aggregator.PublishedGeneration PublishGeneration(
            bool includeSecondGenerationAsset)
        {
            var ordinal = ++generationOrdinal;
            var candidateRoot = Path.Combine(caseRoot, "candidates");
            Directory.CreateDirectory(candidateRoot);
            var databasePath = Path.Combine(
                candidateRoot,
                "candidate-" + ordinal.ToString(CultureInfo.InvariantCulture) + ".sqlite");
            var identities = new List<Aggregator.AssetIdentityInput>
            {
                IdentityFor(1, "Assets/Materials/Hero.mat", "material", Aggregator.AssetNodeKind.Structured, Aggregator.OutgoingCoverageKind.Structured),
                IdentityFor(2, "Assets/Shaders/Hero.shader", "shader", Aggregator.AssetNodeKind.IdentityOnly, Aggregator.OutgoingCoverageKind.IdentityOnly),
                IdentityFor(3, "Assets/Prefabs/Hero.prefab", "prefab", Aggregator.AssetNodeKind.Structured, Aggregator.OutgoingCoverageKind.Structured),
                IdentityFor(4, "Assets/Textures/Hero.png", "texture", Aggregator.AssetNodeKind.Opaque, Aggregator.OutgoingCoverageKind.Opaque),
                IdentityFor(5, "Assets/Scripts/Hero.cs", "mono_script", Aggregator.AssetNodeKind.IdentityOnly, Aggregator.OutgoingCoverageKind.IdentityOnly),
                IdentityFor(6, "Assets/Scenes/Main.unity", "scene", Aggregator.AssetNodeKind.Structured, Aggregator.OutgoingCoverageKind.Structured)
            };
            if (includeSecondGenerationAsset)
            {
                identities.Add(IdentityFor(
                    7,
                    "Assets/OnlyInSecond.asset",
                    "scriptable_object",
                    Aggregator.AssetNodeKind.Opaque,
                    Aggregator.OutgoingCoverageKind.Opaque));
            }

            var messages = new List<Aggregator.AggregatorMessage>();
            messages.AddRange(identities.Select(identity =>
                (Aggregator.AggregatorMessage)new Aggregator.AssetIdentityAccepted(identity)));
            AddAttempt(messages, identities[0], "material", new[]
            {
                Fact(identities[0], GuidFor(2), Aggregator.ReferenceRelation.MaterialShader, "m_Shader", 4),
                Fact(identities[0], GuidFor(4), Aggregator.ReferenceRelation.SerializedReference, "m_Texture", 5)
            });
            AddAttempt(messages, identities[2], "prefab", new[]
            {
                Fact(identities[2], GuidFor(1), Aggregator.ReferenceRelation.SerializedReference, "m_Material", 7),
                Fact(identities[2], GuidFor(4), Aggregator.ReferenceRelation.SerializedReference, "m_Texture", 8),
                Fact(identities[2], GuidFor(5), Aggregator.ReferenceRelation.ComponentScript, "m_Script", 9),
                Fact(identities[2], GuidFor(99), Aggregator.ReferenceRelation.SerializedReference, "m_Missing", 10)
            });
            AddAttempt(messages, identities[5], "scene", new[]
            {
                Fact(identities[5], GuidFor(3), Aggregator.ReferenceRelation.PrefabSource, "m_SourcePrefab", 12)
            });
            messages.Add(new Aggregator.CandidateCatalogCompleted(
                identities.Count,
                TargetCatalogBatchCount: 0,
                TargetCatalogEntryCount: 0,
                SerializedTargetCatalogBytes: 0));

            Aggregator.AggregatorRunResult result;
            var limits = new Aggregator.AggregatorLimits(
                ChannelCapacity: 8,
                MaximumOpenAttempts: 4,
                new Aggregator.FactBatchLimits(32, 256 * 1024),
                new Aggregator.TargetCatalogBatchLimits(32, 256 * 1024));
            var aggregator = new Aggregator.SingleWriterFactAggregator(databasePath, limits);
            try
            {
                foreach (var message in messages)
                {
                    aggregator.PublishAsync(message).AsTask().GetAwaiter().GetResult();
                }

                result = aggregator.CompleteAsync().GetAwaiter().GetResult();
            }
            finally
            {
                aggregator.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }

            return Publisher.Publish(result, Guid.NewGuid().ToString("D"));
        }

        public void Dispose()
        {
            Broker.Dispose();
            Manager.Dispose();
        }

        private static Aggregator.AssetIdentityInput IdentityFor(
            int value,
            string path,
            string resourceClass,
            Aggregator.AssetNodeKind nodeKind,
            Aggregator.OutgoingCoverageKind coverage)
        {
            var hash = value.ToString("x", CultureInfo.InvariantCulture)[0];
            return new Aggregator.AssetIdentityInput(
                GuidFor(value),
                path,
                resourceClass,
                nodeKind,
                coverage,
                new string(hash, 64),
                new string(hash, 64),
                Aggregator.SourceEvidenceKinds.ContentSha256V1,
                new string(hash, 64),
                sourceLength: value + 1L);
        }

        private static Aggregator.ReferenceFactInput Fact(
            Aggregator.AssetIdentityInput source,
            string targetGuid,
            Aggregator.ReferenceRelation relation,
            string fieldPath,
            long line)
        {
            return new Aggregator.ReferenceFactInput(
                source.Guid,
                targetGuid,
                relation,
                new Aggregator.ReferenceEvidenceInput(
                    source.SourcePath,
                    "query_fixture_provider",
                    new Aggregator.SourceDocumentIdentity(0, 114, 1000 + line, false),
                    fieldPath,
                    line,
                    3,
                    4_800_000,
                    3,
                    null));
        }

        private static void AddAttempt(
            ICollection<Aggregator.AggregatorMessage> messages,
            Aggregator.AssetIdentityInput identity,
            string attemptPrefix,
            IReadOnlyList<Aggregator.ReferenceFactInput> facts)
        {
            var attemptId = attemptPrefix + "-attempt";
            var batch = Aggregator.FactBatchInput.Create(0, facts);
            messages.Add(new Aggregator.ProviderFileStarted(
                attemptId,
                identity.SourcePath,
                identity.Guid,
                "query_fixture_provider",
                "query-fixture-v1"));
            messages.Add(new Aggregator.FactBatchProduced(
                attemptId,
                identity.SourcePath,
                batch));
            messages.Add(new Aggregator.ProviderFileCompleted(
                attemptId,
                identity.SourcePath,
                BatchCount: 1,
                FactCount: facts.Count,
                SerializedFactBytes: batch.SerializedByteCount));
        }
    }
}
