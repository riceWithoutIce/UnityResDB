using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
#if RESDB_PROVIDER_VALIDATION_HARNESS
using EditorImportQueueV2 = RiceWithoutIce.UnityResDB.Editor.UnityResDBImportQueueV2;
using EditorImportQueueV2Configuration =
    RiceWithoutIce.UnityResDB.Editor.UnityResDBImportQueueV2Configuration;
using UnityResDBProjectBindingSettings =
    RiceWithoutIce.UnityResDB.Editor.UnityResDBProjectBindingSettings;
#endif

namespace Rice.UnityResDB.ProjectService;

#if RESDB_PROVIDER_VALIDATION_HARNESS
internal static class FullRebuildImportQueueV2ContractTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths parent)
    {
        return new[]
        {
            RunOne("v2_initial_inventory_and_fence_are_single_pass", () =>
                SingleInventory(parent)),
            RunOne("v2_editor_writer_and_service_reader_share_callback_wire", () =>
                EditorWriterRoundTrip(parent)),
            RunOne("v2_pending_queue_survives_writer_and_reader_restart", () =>
                PendingRestart(parent)),
            RunOne("v2_callback_during_build_waits_for_durable_incremental_outcome", () =>
                PostPublicationDrain(parent)),
            RunOne("v2_corrupt_observation_preserves_old_generation", () =>
                CorruptObservation(parent)),
            RunOne("v2_cancel_retains_pending_observation", () =>
                CancelRetainsQueue(parent))
        };
    }

    private static void SingleInventory(ProjectServicePaths parent)
    {
        var paths = NewPaths(parent, "single");
        using var fixture = NewFixture(paths, "single", NullSourceEpochProductionObserver.Instance);
        fixture.AddIdentityOnly("Assets/One.cs", Guid.NewGuid().ToString("N"));
        var result = fixture.RunFullRebuild();
        var session = fixture.LastCoordinator?.SessionFactory?.LastSession ??
            throw new InvalidOperationException("The v2 Worker session was not created.");
        var receipt = IndexWorkerProtocol.ReadSourceEpochWorkerReceipt(
            paths, fixture.WorkerPaths.ReceiptPath, fixture.Handoff,
            IndexWorkerProtocol.ComputeSha256(fixture.WorkerPaths.HandoffPath)).Receipt;
        Require(result.Published && !session.WatcherStarted &&
                receipt.InventoryCaptureCount == 1 && receipt.RoundCount == 1 &&
                receipt.ProofSchema == SourceEpochKernel.InitialInventoryProofSchema &&
                receipt.InitialInventoryIdentity is { Length: 64 } &&
                receipt.FinalInventoryIdentity == null &&
                receipt.ImportQueueFenceSha256 == fixture.Handoff.ImportQueueFenceSha256 &&
                session.Manifest != null && session.Manifest.Descriptor.RecordCount == 1,
            "The v2 Worker used a Watcher, repeated Inventory, or lost fence evidence.");
    }

    private static void EditorWriterRoundTrip(ProjectServicePaths parent)
    {
        var paths = NewPaths(parent, "editor-wire");
        var configuration = new ExternalControlStore(paths).ReadConfiguration();
        var guidReplacementPath = "Assets/GuidReplaced.prefab";
        var physicalPath = Path.Combine(
            paths.ProjectRoot, guidReplacementPath.Replace('/', Path.DirectorySeparatorChar));
        File.WriteAllText(physicalPath, "generated fixture\n", new UTF8Encoding(false));
        File.WriteAllText(physicalPath + ".meta",
            "fileFormatVersion: 2\nguid: 11111111111111111111111111111111\n",
            new UTF8Encoding(false));
        File.WriteAllText(physicalPath + ".meta",
            "fileFormatVersion: 2\nguid: 22222222222222222222222222222222\n",
            new UTF8Encoding(false));

        var writer = NewEditorWriter(paths, configuration);
        var sequence = writer.Append(
            new[]
            {
                "Assets/Modified.prefab",
                guidReplacementPath,
                "Assets/Created.prefab",
                "Packages/OutsideScope.asset"
            },
            new[] { "Assets/Deleted.prefab" },
            new[] { "Assets/Moved.prefab" },
            new[] { "Assets/BeforeMove.prefab" });
        var pending = new FullRebuildImportQueueV2(paths, configuration).ReadPending();
        var observation = pending.Single().Observation;
        var queueRoot = Path.Combine(paths.GeneratedRoot, "control", "import-queue-v2");
        Require(sequence == 1 && observation.Sequence == sequence &&
                observation.ProjectId == configuration.ProjectId &&
                observation.InstanceId == configuration.InstanceId &&
                observation.ConfigHash == configuration.ConfigurationHash &&
                observation.Imported.SequenceEqual(new[]
                {
                    "Assets/Created.prefab",
                    guidReplacementPath,
                    "Assets/Modified.prefab"
                }) &&
                observation.Deleted.SequenceEqual(new[] { "Assets/Deleted.prefab" }) &&
                observation.Moved.SequenceEqual(new[]
                {
                    new ImportQueueMoveV2("Assets/BeforeMove.prefab", "Assets/Moved.prefab")
                }) &&
                observation.Imported.Contains(guidReplacementPath, StringComparer.Ordinal) &&
                observation.Imported.All(path =>
                    !path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) &&
                !Directory.EnumerateFileSystemEntries(
                    queueRoot, ".tmp-*", SearchOption.AllDirectories).Any(),
            "The production Editor writer and Service reader disagreed on callback normalization, " +
            "identity, canonical publication, or the owning path for a GUID replacement.");
    }

    private static void PendingRestart(ProjectServicePaths parent)
    {
        var paths = NewPaths(parent, "restart");
        var configuration = new ExternalControlStore(paths).ReadConfiguration();
        using var fixture = NewFixture(paths, "restart", NullSourceEpochProductionObserver.Instance);
        fixture.AddIdentityOnly("Assets/Baseline.cs", Guid.NewGuid().ToString("N"));

        var firstWriter = NewEditorWriter(paths, configuration);
        var firstSequence = firstWriter.Append(
            new[] { "Assets/BeforeRestart.prefab" }, Array.Empty<string>(),
            Array.Empty<string>(), Array.Empty<string>());
        var firstPending = new FullRebuildImportQueueV2(paths, configuration).ReadPending();
        var secondWriter = NewEditorWriter(paths, configuration);
        var secondSequence = secondWriter.Append(
            new[] { "Assets/AfterRestart.prefab" }, Array.Empty<string>(),
            Array.Empty<string>(), Array.Empty<string>());
        var restartedReader = new FullRebuildImportQueueV2(paths, configuration);
        var restartedPending = restartedReader.ReadPending();
        Require(firstSequence == 1 && secondSequence == 2 && firstPending.Count == 1 &&
                restartedPending.Select(value => value.Observation.Sequence)
                    .SequenceEqual(new long[] { 1, 2 }) &&
                restartedPending[0].Observation.Imported
                    .SequenceEqual(new[] { "Assets/BeforeRestart.prefab" }) &&
                restartedPending[1].Observation.Imported
                    .SequenceEqual(new[] { "Assets/AfterRestart.prefab" }) &&
                !File.Exists(AcknowledgementPath(paths, 1)) &&
                !File.Exists(AcknowledgementPath(paths, 2)),
            "Restart lost, reordered, or prematurely acknowledged the nonempty pending queue.");

        var result = fixture.RunFullRebuild();
        var pendingAfterPublication =
            new FullRebuildImportQueueV2(paths, configuration).ReadPending();
        Require(result.Published && pendingAfterPublication.Count == 2 &&
                !File.Exists(AcknowledgementPath(paths, 1)) &&
                !File.Exists(AcknowledgementPath(paths, 2)),
            "Baseline publication prematurely acknowledged a restarted pending queue.");
        var sink = new SyntheticSink(paths);
        var drained = new FullRebuildImportQueueV2(paths, configuration)
            .DrainAfterPublicationAsync(fixture.Publisher, sink, CancellationToken.None)
            .GetAwaiter().GetResult();
        Require(drained == 2 && sink.AcceptedSequences.SequenceEqual(new long[] { 1, 2 }) &&
                new FullRebuildImportQueueV2(paths, configuration).ReadPending().Count == 0,
            "Restart recovery did not acknowledge in order after matching durable outcomes.");
    }

    private static void PostPublicationDrain(ProjectServicePaths parent)
    {
        var paths = NewPaths(parent, "drain");
        var configuration = new ExternalControlStore(paths).ReadConfiguration();
        var writer = NewEditorWriter(paths, configuration);
        long appendedSequence = 0;
        var observer = new CallbackObserver(() => appendedSequence = writer.Append(
            new[] { "Assets/New.prefab", "Assets/Repair.prefab" },
            new[] { "Assets/Deleted.prefab" },
            new[] { "Assets/Moved.prefab" },
            new[] { "Assets/Old.prefab" }));
        using var fixture = NewFixture(paths, "drain", observer);
        fixture.AddIdentityOnly("Assets/Baseline.cs", Guid.NewGuid().ToString("N"));
        var queue = new FullRebuildImportQueueV2(paths, configuration);
        Require(queue.ReadPending().Count == 0, "The callback arrived before build admission.");
        var result = fixture.RunFullRebuild(observer);
        Require(result.Published && observer.Invocations == 1 &&
                queue.ReadPending().Count == 1,
            "The build callback was lost or acknowledged at baseline publication.");
        var observed = queue.ReadPending().Single().Observation;
        Require(appendedSequence == 1 && observed.Sequence == appendedSequence &&
                observed.ProjectId == configuration.ProjectId &&
                observed.InstanceId == configuration.InstanceId &&
                observed.ConfigHash == configuration.ConfigurationHash &&
                observed.Imported.SequenceEqual(
                    new[] { "Assets/New.prefab", "Assets/Repair.prefab" }) &&
                observed.Deleted.SequenceEqual(new[] { "Assets/Deleted.prefab" }) &&
                observed.Moved.SequenceEqual(new[]
                {
                    new ImportQueueMoveV2("Assets/Old.prefab", "Assets/Moved.prefab")
                }),
            "The callback-during-build path did not cross the production Editor/Service wire.");
        var sink = new SyntheticSink(paths);
        var drained = queue.DrainAfterPublicationAsync(
            fixture.Publisher, sink, CancellationToken.None).GetAwaiter().GetResult();
        Require(drained == 1 && sink.AcceptedSequences.SequenceEqual(new long[] { 1 }) &&
                queue.ReadPending().Count == 0 &&
                new FullRebuildImportQueueV2(paths, configuration).ReadPending().Count == 0,
            "The queue did not acknowledge only after a durable incremental outcome.");
    }

    private static void CorruptObservation(ProjectServicePaths parent)
    {
        var paths = NewPaths(parent, "corrupt");
        var configuration = new ExternalControlStore(paths).ReadConfiguration();
        using var fixture = NewFixture(paths, "corrupt", NullSourceEpochProductionObserver.Instance);
        fixture.SeedPriorGeneration();
        var prior = fixture.Publisher.ReadActive()?.Generation;
        fixture.AddIdentityOnly("Assets/One.cs", Guid.NewGuid().ToString("N"));
        var sequence = NewEditorWriter(paths, configuration).Append(
            new[] { "Assets/New.prefab" }, Array.Empty<string>(),
            Array.Empty<string>(), Array.Empty<string>());
        File.WriteAllText(ObservationPath(paths, sequence), "{\"corrupt\":true}\n",
            new UTF8Encoding(false));
        var result = fixture.RunFullRebuild();
        Require(!result.Published && fixture.Publisher.ReadActive()?.Generation == prior &&
                !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
            "Corrupt queued evidence published or retained a v2 candidate.");
    }

    private static void CancelRetainsQueue(ProjectServicePaths parent)
    {
        var paths = NewPaths(parent, "cancel");
        var configuration = new ExternalControlStore(paths).ReadConfiguration();
        var writer = NewEditorWriter(paths, configuration);
        using var cancellation = new CancellationTokenSource();
        long appendedSequence = 0;
        var observer = new CallbackObserver(() =>
        {
            appendedSequence = writer.Append(
                new[] { "Assets/New.prefab" }, Array.Empty<string>(),
                Array.Empty<string>(), Array.Empty<string>());
            cancellation.Cancel();
        });
        using var fixture = NewFixture(paths, "cancel", observer);
        fixture.SeedPriorGeneration();
        var prior = fixture.Publisher.ReadActive()?.Generation;
        fixture.AddIdentityOnly("Assets/One.cs", Guid.NewGuid().ToString("N"));
        var result = fixture.RunFullRebuild(observer, cancellationToken: cancellation.Token);
        var pending = new FullRebuildImportQueueV2(paths, configuration).ReadPending();
        Require(result.Outcome == SourceEpochOutcome.Cancelled &&
                result.Reason == SourceEpochReason.Cancelled && !result.Published &&
                observer.Invocations == 1 && appendedSequence == 1 &&
                fixture.Publisher.ReadActive()?.Generation == prior && pending.Count == 1 &&
                pending[0].Observation.Sequence == appendedSequence &&
                pending[0].Observation.Imported.SequenceEqual(
                    new[] { "Assets/New.prefab" }) &&
                !Directory.Exists(fixture.WorkerPaths.CandidateRoot),
            "Cancellation published the baseline or consumed a callback.");
    }

    private static EditorImportQueueV2 NewEditorWriter(
        ProjectServicePaths paths,
        ExternalProjectConfiguration configuration)
    {
        return new EditorImportQueueV2(new EditorImportQueueV2Configuration(
            paths.ProjectRoot,
            paths.GeneratedRoot,
            configuration.ProjectId,
            configuration.InstanceId,
            configuration.ConfigurationHash,
            configuration.Roots,
            configuration.Excludes));
    }

    private static string ObservationPath(ProjectServicePaths paths, long sequence) =>
        Path.Combine(paths.GeneratedRoot, "control", "import-queue-v2", "observations",
            sequence.ToString("D20") + ".json");

    private static string AcknowledgementPath(ProjectServicePaths paths, long sequence) =>
        Path.Combine(paths.GeneratedRoot, "control", "import-queue-v2", "acknowledgements",
            sequence.ToString("D20") + ".json");

    private static ProjectServicePaths NewPaths(ProjectServicePaths parent, string name)
    {
        var root = parent.CreateCaseRoot("import-queue-v2-" + name);
        foreach (var directory in new[] { "Assets", "Packages", "ProjectSettings" })
            Directory.CreateDirectory(Path.Combine(root, directory));
        var paths = new ProjectServicePaths(root, "focused-import-queue-v2");
        var projectId = Guid.NewGuid().ToString("D");
        var settingsBytes = UnityResDBProjectBindingSettings.CreateDefaultAdoptionBytes(
            projectId);
        File.WriteAllBytes(
            Path.Combine(root, "ProjectSettings", "UnityResDBSettings.json"),
            settingsBytes);
        var settings = UnityResDBProjectBindingSettings.Parse(root, settingsBytes);
        var configuration = new ExternalProjectConfiguration(
            ExternalControlProtocol.ConfigurationSchema, Array.Empty<string>(),
            ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow),
            settings.InstanceId,
            ExternalControlProtocol.LimitsProfile,
            ExternalControlProtocol.PackageVersion, projectId,
            ExternalControlProtocol.RequiredProviders, new[] { "Assets" },
            "2022.3.47f1",
            CaptureEnabled: true,
            InstanceRuleVersion: ExternalControlProtocol.InstanceRuleVersion,
            SettingsHash: settings.SettingsHash);
        var store = new ExternalControlStore(paths);
        Directory.CreateDirectory(Path.GetDirectoryName(store.Paths.ConfigurationPath)!);
        ExternalControlProtocol.WriteCanonical(store.Paths,
            store.Paths.ConfigurationPath, configuration, replace: false);
        return paths;
    }

    private static FastRouteIntegrationContractTests.ProductionFixture NewFixture(
        ProjectServicePaths paths, string name, ISourceEpochProductionObserver observer) =>
        new(paths, "queue-v2-" + name, observer, deferLargeYaml: true,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);

    private static ContractFixtureResult RunOne(string name, Action action)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            action();
            return new ContractFixtureResult(name, true,
                watch.ElapsedTicks * 1_000_000 / System.Diagnostics.Stopwatch.Frequency,
                null);
        }
        catch (Exception exception)
        {
            return new ContractFixtureResult(name, false,
                watch.ElapsedTicks * 1_000_000 / System.Diagnostics.Stopwatch.Frequency,
                exception.ToString());
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class CallbackObserver : ISourceEpochProductionObserver
    {
        private readonly Action callback;
        public CallbackObserver(Action callback) => this.callback = callback;
        public int Invocations { get; private set; }
        public void Observe(SourceEpochProductionObservation observation)
        {
            if (observation.Phase != SourceEpochProductionPhases.ManifestReady ||
                Invocations != 0) return;
            callback();
            Invocations++;
        }
    }

    private sealed class SyntheticSink : IImportQueueIncrementalSinkV2
    {
        private readonly ProjectServicePaths paths;
        public SyntheticSink(ProjectServicePaths paths) => this.paths = paths;
        public List<long> AcceptedSequences { get; } = new();

        public ValueTask<ImportQueueOutcomeEvidenceV2> AcceptAsync(
            ImportObservationV2 observation, string observationSha256,
            string baselineGeneration, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var path = Path.Combine(paths.RunRoot, "incremental-outcomes",
                observation.Sequence.ToString("D20") + ".json");
            paths.AssertOwned(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var outcome = new ImportQueueDurableOutcomeV2(
                FullRebuildImportQueueV2.OutcomeSchema, observation.Sequence,
                observationSha256, baselineGeneration, "accepted");
            var json = JsonSerializer.SerializeToUtf8Bytes(outcome, JsonOptions);
            using (var stream = new FileStream(path, FileMode.CreateNew,
                FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            {
                stream.Write(json);
                stream.WriteByte((byte)'\n');
                stream.Flush(flushToDisk: true);
            }
            AcceptedSequences.Add(observation.Sequence);
            var sha = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)))
                .ToLowerInvariant();
            return ValueTask.FromResult(new ImportQueueOutcomeEvidenceV2(path, sha));
        }
    }
}
#else
internal static class FullRebuildImportQueueV2ContractTests
{
    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths parent)
    {
        _ = parent;
        return new[]
        {
            new ContractFixtureResult(
                "v2_editor_writer_validation_harness_required",
                false,
                0,
                "The focused Editor/Service queue fixtures require ResDBValidationHarness=true.")
        };
    }
}
#endif
