using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Aggregator = Rice.UnityResDB.FactAggregator;
using Microsoft.Data.Sqlite;
using RiceWithoutIce.UnityResDB.Editor;

#if RESDB_PROVIDER_VALIDATION_HARNESS
namespace Rice.UnityResDB.ProjectService;

internal sealed record AggregatorBatchWindowSample(
    string Label,
    int FillWindowMilliseconds,
    string LogicalContentSha256,
    long AssetCount,
    long EdgeCount,
    long IdentityRouteCount,
    long OrdinaryRouteCount,
    long CandidateBuildInclusiveMicroseconds,
    long EndToEndInclusiveMicroseconds,
    long ProviderExecutionInclusiveMicroseconds,
    long ProviderBridgePublicationInclusiveMicroseconds,
    long BackpressureWaitCount,
    long BackpressureWaitInclusiveMicroseconds,
    long DrainWaitCount,
    long DrainWaitInclusiveMicroseconds,
    long WriterInclusiveMicroseconds,
    long TransactionCount,
    long TransactionInclusiveMicroseconds,
    long CommitCount,
    long CommitInclusiveMicroseconds,
    Aggregator.AggregatorBatchMetrics Batches);

internal sealed record AggregatorBatchWindowEvidence(
    IReadOnlyList<AggregatorBatchWindowSample> Samples,
    string OrderBiasDisclosure,
    string PerformanceConclusion);

internal static class AggregatorBatchWindowContractTests
{
    public const int ExpectedPrimaryFixtureCount = 6;
    private const int OrdinaryCount = 512;
    private const int IdentityOnlyCount = 64;
    private static readonly Aggregator.AggregatorBatchFillSettings VariantFill = new(2);

    public static AggregatorBatchWindowEvidence? LastEvidence { get; private set; }

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        LastEvidence = null;
        PrepareV2Configuration(paths);
        var cases = new (string Name, Action Test)[]
        {
            ("aggregator_batch_window_production_routes_are_equivalent",
                () => ProductionRoutesAreEquivalent(paths)),
            ("aggregator_batch_window_operation_cap_is_enforced",
                () => OperationCapIsEnforced(paths)),
            ("aggregator_batch_window_byte_cap_preserves_pending_message",
                () => ByteCapPreservesPendingMessage(paths)),
            ("aggregator_batch_window_completed_queue_drains_promptly",
                () => CompletedQueueDrainsPromptly(paths)),
            ("aggregator_batch_window_cancellation_during_fill_is_fail_closed",
                () => CancellationDuringFillIsFailClosed(paths)),
            ("aggregator_batch_window_writer_failure_rolls_back",
                () => WriterFailureRollsBack(paths))
        };
        var results = new List<ContractFixtureResult>(cases.Length);
        foreach (var testCase in cases)
        {
            var result = RunOne(testCase.Name, testCase.Test);
            results.Add(result);
            if (!result.Passed)
            {
                break;
            }
        }
        return results;
    }

    private static ContractFixtureResult RunOne(string name, Action test)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            test();
            return new ContractFixtureResult(name, true, ElapsedMicroseconds(started), null);
        }
        catch (Exception exception)
        {
            return new ContractFixtureResult(name, false, ElapsedMicroseconds(started),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void ProductionRoutesAreEquivalent(ProjectServicePaths paths)
    {
        Require(Aggregator.AggregatorBatchFillExperiment.Current.MaximumWaitMilliseconds == 0,
            "The production Aggregator default batch-fill window is not zero.");
        var sharedCaseRoot = paths.CreateCaseRoot(
            "aggregator-batch-window-production-source");
        var sharedSourceRoot = Path.Combine(sharedCaseRoot, "generated-source");
        try
        {
            var samples = new[]
            {
                RunProductionSample(
                    paths, "pair1-baseline", 0, sharedSourceRoot, materializeSource: true),
                RunProductionSample(
                    paths, "pair1-variant", 2, sharedSourceRoot, materializeSource: false),
                RunProductionSample(
                    paths, "pair2-variant", 2, sharedSourceRoot, materializeSource: false),
                RunProductionSample(
                    paths, "pair2-baseline", 0, sharedSourceRoot, materializeSource: false)
            };
            LastEvidence = new AggregatorBatchWindowEvidence(
                samples,
                "Two fixed pairs ran baseline/variant then variant/baseline; cold/warm order bias remains and no adaptive rerun was used.",
                "no_performance_conclusion; all four samples completed, but correctness and evidence assertions have not all passed.");
            var expectedDigest = samples[0].LogicalContentSha256;
            Require(samples.All(sample =>
                    sample.LogicalContentSha256 == expectedDigest &&
                    sample.AssetCount == OrdinaryCount + IdentityOnlyCount &&
                    sample.EdgeCount == OrdinaryCount &&
                    sample.IdentityRouteCount == IdentityOnlyCount &&
                    sample.OrdinaryRouteCount == OrdinaryCount),
                "Baseline and variant production routes did not produce equivalent canonical candidates and counts.");
            Require(samples.Where(sample => sample.FillWindowMilliseconds == 0)
                    .All(sample => sample.Batches.ConfiguredFillWindowMicroseconds == 0) &&
                samples.Where(sample => sample.FillWindowMilliseconds == 2)
                    .All(sample => sample.Batches.ConfiguredFillWindowMicroseconds == 2_000),
                "The measured production samples did not retain their injected fill-window identity.");
            foreach (var sample in samples)
            {
                RequireBatchBounds(sample.Batches, 32,
                    Aggregator.AggregatorTransactionBatchPolicy.HardMaximumWorkBytes);
                Require(sample.ProviderExecutionInclusiveMicroseconds >=
                        sample.ProviderBridgePublicationInclusiveMicroseconds,
                    "Provider inclusive wall time was smaller than its nested bridge publication time.");
            }

            var baselineTotal = samples.Where(value => value.FillWindowMilliseconds == 0)
                .Sum(value => value.CandidateBuildInclusiveMicroseconds);
            var variantTotal = samples.Where(value => value.FillWindowMilliseconds == 2)
                .Sum(value => value.CandidateBuildInclusiveMicroseconds);
            var baselineCommits = samples.Where(value => value.FillWindowMilliseconds == 0)
                .Sum(value => value.CommitCount);
            var variantCommits = samples.Where(value => value.FillWindowMilliseconds == 2)
                .Sum(value => value.CommitCount);
            var viable = variantCommits < baselineCommits && variantTotal < baselineTotal;
            LastEvidence = new AggregatorBatchWindowEvidence(
                samples,
                "Two fixed pairs ran baseline/variant then variant/baseline; cold/warm order bias remains and no adaptive rerun was used.",
                viable
                    ? "viable_next_production_change=true_for_separate_review; the generated samples reduced commits and candidate time, but do not prove real-project speed."
                    : "viable_next_production_change=false_from_this_experiment; the generated samples did not reduce both commits and candidate time; correctness remains satisfied.");
        }
        finally
        {
            if (Directory.Exists(sharedSourceRoot))
            {
                Directory.Delete(sharedSourceRoot, recursive: true);
            }
        }
    }

    private static AggregatorBatchWindowSample RunProductionSample(
        ProjectServicePaths paths,
        string label,
        int fillWindowMilliseconds,
        string sharedSourceRoot,
        bool materializeSource)
    {
        using var fillScope = Aggregator.AggregatorBatchFillExperiment.Push(
            new Aggregator.AggregatorBatchFillSettings(fillWindowMilliseconds));
        using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
            paths,
            "batch-window-" + label,
            NullSourceEpochProductionObserver.Instance,
            deferLargeYaml: true,
            requireCompleteCandidate: true,
            commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity,
            productionSourceRoot: sharedSourceRoot,
            externalSourceIsSynthetic: true);
        if (materializeSource)
        {
            for (var index = 0; index < OrdinaryCount; index++)
            {
                var guid = GuidFor(index + 1);
                var target = GuidFor(((index + 17) % (OrdinaryCount + IdentityOnlyCount)) + 1);
                fixture.AddOrdinaryYaml(
                    $"Assets/Data/Ordinary-{index.ToString("D3", CultureInfo.InvariantCulture)}.asset",
                    guid,
                    target);
            }
            for (var index = 0; index < IdentityOnlyCount; index++)
            {
                fixture.AddIdentityOnly(
                    $"Assets/Code/Identity-{index.ToString("D3", CultureInfo.InvariantCulture)}.cs",
                    GuidFor(OrdinaryCount + index + 1));
            }
        }

        var run = fixture.RunFullRebuild();
        Require(run.Outcome == SourceEpochOutcome.Converged && run.Published &&
                run.CandidateStatus == "valid_complete",
            "The generated production workload did not converge and publish: " +
            $"label={label};outcome={run.Outcome};reason={run.Reason};published={run.Published}.");
        var active = fixture.Publisher.ReadActive() ?? throw new InvalidOperationException(
            "The generated production sample did not publish an active generation.");
        var database = Aggregator.AggregatorDatabase.Inspect(active.DatabasePath);
        var metrics = run.WorkerMetrics ?? throw new InvalidOperationException(
            "The generated production sample did not retain Worker metrics.");
        var batches = metrics.Aggregator.BatchMetrics ?? throw new InvalidOperationException(
            "The generated production sample did not retain Aggregator batch metrics.");
        var identity = metrics.Routes.Single(value =>
            value.Owner == IndexWorkerProductionRouteOwners.IdentityOnly);
        var ordinary = metrics.Routes.Single(value =>
            value.Owner == IndexWorkerProductionRouteOwners.OrdinaryYaml);
        Require(identity.Measurement == "measured" && ordinary.Measurement == "measured" &&
                identity.Count == IdentityOnlyCount && identity.CompletedCount == IdentityOnlyCount &&
                ordinary.Count == OrdinaryCount && ordinary.CompletedCount == OrdinaryCount,
            "The generated workload did not use the expected sequential production route distribution.");

        return new AggregatorBatchWindowSample(
            label,
            fillWindowMilliseconds,
            database.LogicalContentSha256,
            database.AssetCount,
            database.EdgeCount,
            identity.Count ?? 0,
            ordinary.Count ?? 0,
            metrics.CandidateBuildInclusiveMicroseconds,
            run.Timing.TotalInclusiveMicroseconds,
            metrics.OrdinaryProviderExecutionMicroseconds,
            metrics.OrdinaryProviderBridgePublicationMicroseconds,
            metrics.Aggregator.BackpressureWaitCount,
            metrics.Aggregator.BackpressureWaitMicroseconds,
            metrics.Aggregator.DrainWaitCount,
            metrics.Aggregator.DrainWaitMicroseconds,
            metrics.Aggregator.WriterOperationMicroseconds,
            metrics.Aggregator.TransactionCount,
            metrics.Aggregator.TransactionMicroseconds,
            metrics.Aggregator.CommitCount,
            metrics.Aggregator.CommitMicroseconds,
            batches);
    }

    private static void OperationCapIsEnforced(ProjectServicePaths paths)
    {
        var identities = Enumerable.Range(0, 65)
            .Select(index => CreateIdentity(1_000 + index,
                $"Assets/Operation-{index.ToString("D2", CultureInfo.InvariantCulture)}.asset"))
            .ToArray();
        var messages = identities.Select(identity =>
                (Aggregator.AggregatorMessage)new Aggregator.AssetIdentityAccepted(identity))
            .Append(new Aggregator.CandidateCatalogCompleted(identities.Length, 0, 0, 0))
            .ToArray();
        var result = ExecuteSuccessfulAggregator(
            paths,
            "operation-cap",
            messages,
            DefaultLimits(messages.Length + 1),
            Aggregator.AggregatorTransactionBatchPolicy.Default);
        Require(result.Database.AssetCount == identities.Length &&
                result.Metrics.BatchMetrics.OperationCountSum == identities.Length &&
                result.Metrics.BatchMetrics.OperationCountMaximum == 32 &&
                result.Metrics.BatchMetrics.CommittedBatchCount == 3,
            "The fill window exceeded or concealed the selected 32-operation transaction cap.");
        RequireBatchBounds(result.Metrics.BatchMetrics, 32,
            Aggregator.AggregatorTransactionBatchPolicy.HardMaximumWorkBytes);
    }

    private static void ByteCapPreservesPendingMessage(ProjectServicePaths paths)
    {
        var first = Aggregator.TargetCatalogBatchInput.Create(0, new[]
        {
            new Aggregator.TargetCatalogEntryInput(
                GuidFor(2_001), Aggregator.TargetCatalogKind.ExcludedTarget)
        });
        var second = Aggregator.TargetCatalogBatchInput.Create(1, new[]
        {
            new Aggregator.TargetCatalogEntryInput(
                GuidFor(2_002), Aggregator.TargetCatalogKind.PackageUnavailable)
        });
        var maximumWorkBytes = checked((long)first.SerializedByteCount +
            second.SerializedByteCount - 1);
        var limits = new Aggregator.AggregatorLimits(
            ChannelCapacity: 8,
            MaximumOpenAttempts: 1,
            new Aggregator.FactBatchLimits(1, 2),
            new Aggregator.TargetCatalogBatchLimits(
                1, Math.Max(first.SerializedByteCount, second.SerializedByteCount)));
        var result = ExecuteSuccessfulAggregator(
            paths,
            "byte-cap",
            new Aggregator.AggregatorMessage[]
            {
                new Aggregator.TargetCatalogBatchAccepted(first),
                new Aggregator.TargetCatalogBatchAccepted(second),
                new Aggregator.CandidateCatalogCompleted(
                    0, 2, 2, first.SerializedByteCount + second.SerializedByteCount)
            },
            limits,
            new Aggregator.AggregatorTransactionBatchPolicy(32, maximumWorkBytes));
        Require(result.Database.TargetCatalogCount == 2 &&
                result.Metrics.TargetCatalogBatchCount == 2 &&
                result.Metrics.BatchMetrics.CommittedBatchCount == 2 &&
                result.Metrics.BatchMetrics.DeclaredWorkBytesSum ==
                    first.SerializedByteCount + second.SerializedByteCount,
            "The byte cap lost the consumed over-limit pending message.");
        RequireBatchBounds(result.Metrics.BatchMetrics, 32, maximumWorkBytes);
    }

    private static void CompletedQueueDrainsPromptly(ProjectServicePaths paths)
    {
        var first = CreateIdentity(3_001, "Assets/Tail-First.asset");
        var second = CreateIdentity(3_002, "Assets/Tail-Second.asset");
        var started = Stopwatch.GetTimestamp();
        var result = ExecuteSuccessfulAggregator(
            paths,
            "completed-tail",
            new Aggregator.AggregatorMessage[]
            {
                new Aggregator.AssetIdentityAccepted(first),
                new Aggregator.AssetIdentityAccepted(second),
                new Aggregator.CandidateCatalogCompleted(2, 0, 0, 0)
            },
            DefaultLimits(8),
            Aggregator.AggregatorTransactionBatchPolicy.Default);
        Require(ElapsedMicroseconds(started) < 2_000_000 &&
                result.Database.AssetCount == 2 &&
                result.Metrics.BatchMetrics.CommittedBatchCount == 1 &&
                result.Metrics.BatchMetrics.OperationCountSum == 2,
            "A completed queue did not stop the fill window and drain its tail promptly.");
    }

    private static void CancellationDuringFillIsFailClosed(ProjectServicePaths paths)
    {
        var databasePath = DatabasePath(paths, "fill-cancel");
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cancellation = new CancellationTokenSource();
        var aggregator = new Aggregator.SingleWriterFactAggregator(
            databasePath,
            DefaultLimits(4),
            cancellationToken: cancellation.Token,
            writerStartGate: gate.Task,
            batchFillSettings: VariantFill,
            batchFillWaitStarted: cancellation.Cancel);
        aggregator.PublishAsync(new Aggregator.AssetIdentityAccepted(
                CreateIdentity(4_001, "Assets/Cancelled.asset")))
            .AsTask().GetAwaiter().GetResult();
        var completion = aggregator.CompleteAsync();
        gate.SetResult();
        RequireThrows<OperationCanceledException>(() => completion.GetAwaiter().GetResult(),
            "Cancellation during batch fill did not preserve the cancellation terminal.");
        var metrics = aggregator.CaptureMetrics();
        aggregator.DisposeAsync().AsTask().GetAwaiter().GetResult();
        Require(metrics.BatchMetrics is
                {
                    ConfiguredFillWindowMicroseconds: 2_000,
                    CollectionWaitCount: 1,
                    CommittedBatchCount: 0
                } && ScalarLong(databasePath, "SELECT count(*) FROM assets;") == 0,
            "Cancellation during fill began or committed a SQLite write transaction.");
    }

    private static void WriterFailureRollsBack(ProjectServicePaths paths)
    {
        var databasePath = DatabasePath(paths, "writer-failure");
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var duplicate = CreateIdentity(5_001, "Assets/Duplicate.asset");
        var aggregator = new Aggregator.SingleWriterFactAggregator(
            databasePath,
            DefaultLimits(8),
            transactionBatchPolicy: Aggregator.AggregatorTransactionBatchPolicy.Default,
            writerStartGate: gate.Task,
            batchFillSettings: VariantFill);
        aggregator.PublishAsync(new Aggregator.AssetIdentityAccepted(duplicate))
            .AsTask().GetAwaiter().GetResult();
        aggregator.PublishAsync(new Aggregator.AssetIdentityAccepted(duplicate))
            .AsTask().GetAwaiter().GetResult();
        var completion = aggregator.CompleteAsync();
        gate.SetResult();
        var failure = RequireThrows<Aggregator.AggregatorContractException>(
            () => completion.GetAwaiter().GetResult(),
            "The initiating SQLite writer failure did not fail the candidate.");
        var metrics = aggregator.CaptureMetrics();
        aggregator.DisposeAsync().AsTask().GetAwaiter().GetResult();
        Require(failure.Code == "sqlite_constraint_failure" &&
                metrics.CommitCount == 0 &&
                metrics.BatchMetrics is { CommittedBatchCount: 0 } &&
                ScalarLong(databasePath, "SELECT count(*) FROM assets;") == 0,
            "The initiating writer failure committed data or concealed rollback.");
    }

    private static Aggregator.AggregatorRunResult ExecuteSuccessfulAggregator(
        ProjectServicePaths paths,
        string name,
        IReadOnlyList<Aggregator.AggregatorMessage> messages,
        Aggregator.AggregatorLimits limits,
        Aggregator.AggregatorTransactionBatchPolicy policy)
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var aggregator = new Aggregator.SingleWriterFactAggregator(
            DatabasePath(paths, name),
            limits,
            transactionBatchPolicy: policy,
            writerStartGate: gate.Task,
            batchFillSettings: VariantFill);
        try
        {
            foreach (var message in messages)
            {
                aggregator.PublishAsync(message).AsTask().GetAwaiter().GetResult();
            }
            var completion = aggregator.CompleteAsync();
            gate.SetResult();
            return completion.GetAwaiter().GetResult();
        }
        finally
        {
            gate.TrySetResult();
            aggregator.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    private static Aggregator.AggregatorLimits DefaultLimits(int channelCapacity) => new(
        channelCapacity,
        MaximumOpenAttempts: 4,
        new Aggregator.FactBatchLimits(64, 256 * 1024),
        new Aggregator.TargetCatalogBatchLimits(16, 64 * 1024));

    private static Aggregator.AssetIdentityInput CreateIdentity(int value, string path)
    {
        var digest = Sha("identity:" + value.ToString(CultureInfo.InvariantCulture));
        return new Aggregator.AssetIdentityInput(
            GuidFor(value),
            path,
            "opaque",
            Aggregator.AssetNodeKind.Opaque,
            Aggregator.OutgoingCoverageKind.Opaque,
            Sha("meta:" + value.ToString(CultureInfo.InvariantCulture)),
            digest,
            Aggregator.SourceEvidenceKinds.ContentSha256V1,
            digest,
            sourceLength: 1);
    }

    private static void RequireBatchBounds(
        Aggregator.AggregatorBatchMetrics metrics,
        int maximumOperations,
        long maximumWorkBytes)
    {
        var operationBuckets = metrics.OperationCountBuckets;
        var byteBuckets = metrics.DeclaredWorkByteBuckets;
        Require(metrics.CommittedBatchCount > 0 &&
                metrics.OperationCountMinimum >= 1 &&
                metrics.OperationCountMaximum <= maximumOperations &&
                metrics.DeclaredWorkBytesMinimum >= 0 &&
                metrics.DeclaredWorkBytesMaximum <= maximumWorkBytes &&
                operationBuckets.One + operationBuckets.TwoToFour +
                    operationBuckets.FiveToEight + operationBuckets.NineToSixteen +
                    operationBuckets.SeventeenToThirtyTwo +
                    operationBuckets.ThirtyThreeToSixtyFour == metrics.CommittedBatchCount &&
                byteBuckets.Zero + byteBuckets.OneToFourKiB +
                    byteBuckets.OverFourKiBToSixtyFourKiB +
                    byteBuckets.OverSixtyFourKiBToOneMiB +
                    byteBuckets.OverOneMiBToFourMiB == metrics.CommittedBatchCount,
            "Aggregator batch distribution or selected transaction bounds are inconsistent.");
    }

    private static long ScalarLong(string databasePath, string sql)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static TException RequireThrows<TException>(Action action, string message)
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
        throw new InvalidOperationException(message);
    }

    private static string DatabasePath(ProjectServicePaths paths, string name)
    {
        var root = paths.CreateCaseRoot("aggregator-batch-window-" + name);
        var databasePath = Path.Combine(root, "candidate", "resdb.sqlite");
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
        return databasePath;
    }

    private static void PrepareV2Configuration(ProjectServicePaths paths)
    {
        var store = new ExternalControlStore(paths);
        if (File.Exists(store.Paths.ConfigurationPath))
        {
            _ = store.ReadFormalConfiguration();
            return;
        }
        var projectId = Guid.NewGuid().ToString("D");
        var settingsBytes = UnityResDBProjectBindingSettings.CreateDefaultAdoptionBytes(projectId);
        File.WriteAllBytes(
            Path.Combine(paths.ProjectRoot, "ProjectSettings", "UnityResDBSettings.json"),
            settingsBytes);
        var settings = UnityResDBProjectBindingSettings.Parse(paths.ProjectRoot, settingsBytes);
        var configuration = new ExternalProjectConfiguration(
            ExternalControlProtocol.ConfigurationSchema,
            settings.Excludes,
            ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow),
            settings.InstanceId,
            ExternalControlProtocol.LimitsProfile,
            ExternalControlProtocol.PackageVersion,
            settings.ProjectId,
            ExternalControlProtocol.RequiredProviders,
            settings.Roots,
            "2022.3.47f1",
            CaptureEnabled: true,
            InstanceRuleVersion: ExternalControlProtocol.InstanceRuleVersion,
            SettingsHash: settings.SettingsHash);
        Directory.CreateDirectory(Path.GetDirectoryName(store.Paths.ConfigurationPath)!);
        ExternalControlProtocol.WriteCanonical(
            store.Paths, store.Paths.ConfigurationPath, configuration, replace: false);
    }

    private static long ElapsedMicroseconds(long started) => checked(
        (Stopwatch.GetTimestamp() - started) * 1_000_000L / Stopwatch.Frequency);

    private static string GuidFor(int value) => value.ToString("x32", CultureInfo.InvariantCulture);

    private static string Sha(string value) => Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
#endif
