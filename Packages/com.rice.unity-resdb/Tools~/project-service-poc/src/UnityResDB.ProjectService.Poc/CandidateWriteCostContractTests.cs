#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Aggregator = Rice.UnityResDB.FactAggregator;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.ProjectService;

internal static class CandidateWriteCostContractTests
{
    public const int ExpectedPrimaryCount = 8;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false
    };

    public static int Run(ProjectServicePaths paths, string runId)
    {
        var cases = new (string Name, Action Run)[]
        {
            ("write_cost_explicit_policy_and_durable_defaults", () => Settings(paths)),
            ("write_cost_reused_nullable_attempt_transaction_canonical_equivalence",
                () => Canonical(paths)),
            ("write_cost_constraint_rollback_failure_and_cancel_isolation", () => Isolation(paths)),
            ("write_cost_failed_rollback_invalidates_candidate", () => FailedRollback(paths)),
            ("write_cost_closed_writer_complete_durable_publication", () => Publication(paths, null, false)),
            ("write_cost_pre_switch_failure_preserves_prior", () => Publication(paths,
                Aggregator.PublicationFailurePoint.AfterActivePointerTempWrite, false)),
            ("write_cost_post_switch_failure_preserves_active_recovery", () => Publication(paths, null, true))
            ,
            ("write_cost_cancellation_preserves_prior_active", () => Cancellation(paths))
        };
        foreach (var item in cases)
        {
            Console.WriteLine("WRITE_COST_FIXTURE|" + item.Name + "|starting");
            try { item.Run(); }
            catch (Exception exception)
            {
                Console.Error.WriteLine(item.Name + ": " + exception);
                return 1;
            }
            Console.WriteLine("WRITE_COST_FIXTURE|" + item.Name + "|passed");
        }
        Console.WriteLine($"Candidate write-cost primary fixtures: {ExpectedPrimaryCount}/{ExpectedPrimaryCount}");
        var adjacent = CandidateCostDiagnosticsContractTests.RunFocused(paths, stopOnFirstFailure: true);
        foreach (var result in adjacent)
            Console.WriteLine($"WRITE_COST_ADJACENT|{result.Name}|{(result.Passed ? "passed" : "failed")}");
        if (adjacent.Count != 11 || adjacent.Any(value => !value.Passed))
        {
            foreach (var failed in adjacent.Where(value => !value.Passed))
                Console.Error.WriteLine(failed.Name + ": " + failed.Difference);
            return 1;
        }
        Console.WriteLine("Candidate Cost adjacent fixtures: 11/11");
        return Comparison(paths, runId);
    }

    private static string NewDb(ProjectServicePaths paths, string name) =>
        Path.Combine(paths.CreateCaseRoot("write-cost-" + name), "candidate.sqlite");

    private static void Settings(ProjectServicePaths paths)
    {
        using (var standalone = new Aggregator.AggregatorDatabase(NewDb(paths, "default")))
            Require(standalone.EffectiveJournalMode == "delete" && standalone.EffectiveSynchronous == 2,
                "Fresh standalone storage default changed.");
        using (var scoped = new Aggregator.AggregatorDatabase(NewDb(paths, "scoped-default"),
                   coverageSchema: Aggregator.AggregatorDatabase.ScopedCoverageSchema))
            Require(scoped.EffectiveSynchronous == 2, "No-baseline inferred fast storage.");
        using (var full = new Aggregator.AggregatorDatabase(NewDb(paths, "explicit"),
                   coverageSchema: Aggregator.AggregatorDatabase.MetaCoverageSchema,
                   storagePolicy: Aggregator.AggregatorStoragePolicy.FreshFullCandidateFast))
            Require(full.EffectiveJournalMode == "delete" && full.EffectiveSynchronous == 0,
                "Explicit Full candidate policy readback changed.");
        var rejected = false;
        try
        {
            using var invalid = new Aggregator.AggregatorDatabase(NewDb(paths, "invalid"),
                storagePolicy: Aggregator.AggregatorStoragePolicy.FreshFullCandidateFast);
        }
        catch (Aggregator.AggregatorContractException exception) when (exception.Code == "storage_policy_invalid")
        { rejected = true; }
        Require(rejected, "Fast storage admitted a standalone caller.");
        var baselinePath = NewDb(paths, "baseline");
        Aggregator.StagingDatabaseSnapshot baseline;
        using (var db = new Aggregator.AggregatorDatabase(baselinePath,
                   coverageSchema: Aggregator.AggregatorDatabase.MetaCoverageSchema))
        {
            db.AcceptIdentity(Identity(99, identityOnly: true));
            baseline = db.ValidateAndSnapshot();
        }
        var baselineInput = new Aggregator.BaselineGenerationInput(
            baselinePath, baseline.LogicalContentSha256, preserveUnchangedContributions: true);
        using (var incremental = new Aggregator.AggregatorDatabase(NewDb(paths, "incremental"),
                   baselineInput, Aggregator.AggregatorDatabase.MetaCoverageSchema))
            Require(incremental.EffectiveSynchronous == 2,
                "Incremental preserved-baseline storage default changed.");
        rejected = false;
        try
        {
            using var invalid = new Aggregator.AggregatorDatabase(NewDb(paths, "invalid-incremental"),
                baselineInput, Aggregator.AggregatorDatabase.MetaCoverageSchema,
                Aggregator.AggregatorStoragePolicy.FreshFullCandidateFast);
        }
        catch (Aggregator.AggregatorContractException exception) when (exception.Code == "storage_policy_invalid")
        { rejected = true; }
        Require(rejected, "Fast storage admitted a baseline/incremental caller.");
    }

    private static void Canonical(ProjectServicePaths paths)
    {
        string? digest = null;
        foreach (var (mode, original, fast) in new[]
        {
            ("A", true, false), ("B", true, true), ("C", false, false), ("D", false, true)
        })
        {
            using var scope = new Control(original, fast);
            using var db = new Aggregator.AggregatorDatabase(NewDb(paths, "canonical-" + mode),
                coverageSchema: Aggregator.AggregatorDatabase.MetaCoverageSchema,
                storagePolicy: fast ? Aggregator.AggregatorStoragePolicy.FreshFullCandidateFast :
                    Aggregator.AggregatorStoragePolicy.DurableDefault);
            for (var source = 1; source <= 2; source++)
            {
                var identity = Identity(source);
                db.AcceptIdentity(identity);
                var started = Start("attempt-" + source, identity);
                db.StartAttempt(started);
                var facts = new[]
                {
                    Fact(identity, 1, true), Fact(identity, 2, false), Fact(identity, 3, true),
                    Fact(identity, 4, false)
                };
                var first = Aggregator.FactBatchInput.Create(0, facts[..2]);
                var second = Aggregator.FactBatchInput.Create(1, facts[2..]);
                using (var transaction = db.BeginWriterBatch())
                {
                    db.WriteBatch(started, new Aggregator.FactBatchProduced(
                        started.AttemptId, identity.SourcePath, first));
                    transaction.Commit();
                }
                using (var transaction = db.BeginWriterBatch())
                {
                    db.WriteBatch(started, new Aggregator.FactBatchProduced(
                        started.AttemptId, identity.SourcePath, second));
                    db.CompleteAttempt(started, new Aggregator.ProviderFileCompleted(
                        started.AttemptId, identity.SourcePath, 2, 4,
                        first.SerializedByteCount + second.SerializedByteCount));
                    transaction.Commit();
                }
            }
            var snapshot = db.ValidateAndSnapshot();
            Require(snapshot.AssetCount == 2 && snapshot.CompletedAttemptCount == 2 &&
                snapshot.EvidenceCount == 8 && snapshot.EdgeCount == 2 &&
                snapshot.ProvisionalFactCount == 0 && snapshot.CandidateStatus == "valid_complete",
                "Canonical counts or coverage changed.");
            foreach (var evidence in snapshot.Evidence)
            {
                var nullable = evidence.SourceLine % 2 == 0;
                Require(nullable
                    ? evidence.DocumentIndex == null && evidence.DocumentClassId == null &&
                      evidence.DocumentAnchor == null && evidence.DocumentStripped == null &&
                      evidence.TargetFileId == null && evidence.SerializedType == null &&
                      evidence.MetaFirstType == null && evidence.MetaFirstAssembly == null &&
                      evidence.MetaFirstName == null
                    : evidence.DocumentIndex == 0 && evidence.DocumentClassId == 114 &&
                      evidence.DocumentAnchor == 101 && evidence.DocumentStripped == true &&
                      evidence.TargetFileId == 2100000 && evidence.SerializedType == 2 &&
                      evidence.MetaFirstType == "T" && evidence.MetaFirstAssembly == "A" &&
                      evidence.MetaFirstName == "N", "Reusable nullable values leaked.");
            }
            digest ??= snapshot.LogicalContentSha256;
            Require(snapshot.LogicalContentSha256 == digest, "A/B/C/D canonical identity/evidence/edge drift.");
        }
    }

    private static void Isolation(ProjectServicePaths paths)
    {
        using var db = new Aggregator.AggregatorDatabase(NewDb(paths, "isolation"),
            coverageSchema: Aggregator.AggregatorDatabase.MetaCoverageSchema,
            storagePolicy: Aggregator.AggregatorStoragePolicy.FreshFullCandidateFast);
        var constraintIdentity = Identity(20);
        db.AcceptIdentity(constraintIdentity);
        var started = Start("constraint", constraintIdentity);
        db.StartAttempt(started);
        var constraintBatch = Aggregator.FactBatchInput.Create(0,
            new[] { Fact(constraintIdentity, 1, true) });
        var constrained = false;
        try
        {
            using var transaction = db.BeginWriterBatch();
            db.WriteBatch(started, new Aggregator.FactBatchProduced(
                started.AttemptId, constraintIdentity.SourcePath, constraintBatch));
            db.WriteBatch(started, new Aggregator.FactBatchProduced(
                started.AttemptId, constraintIdentity.SourcePath, constraintBatch));
            transaction.Commit();
        }
        catch (Aggregator.AggregatorContractException exception) when (exception.Code == "sqlite_constraint_failure")
        { constrained = true; }
        Require(constrained && Count(db.DatabasePath, "provisional_reference_facts") == 0,
            "Constraint failed to rollback the complete transaction.");
        for (var i = 0; i < 2; i++)
        {
            // Each terminal outcome is an independent source. The production
            // UNIQUE(source_guid, provider) rule permits one attempt per source;
            // sharing the constraint source here would make this fixture invalid.
            var terminalIdentity = Identity(21 + i);
            db.AcceptIdentity(terminalIdentity);
            var terminalBatch = Aggregator.FactBatchInput.Create(0,
                new[] { Fact(terminalIdentity, 1, true) });
            var attempt = Start("terminal-" + i, terminalIdentity);
            db.StartAttempt(attempt);
            db.WriteBatch(attempt, new Aggregator.FactBatchProduced(
                attempt.AttemptId, terminalIdentity.SourcePath, terminalBatch));
            db.FailAttempt(attempt, new Aggregator.ProviderFileFailed(
                attempt.AttemptId, terminalIdentity.SourcePath,
                i == 0 ? "fixture_failure" : "fixture_cancelled",
                "Generated failure isolation.", i == 1, 1, 1));
            Require(Count(db.DatabasePath, "provisional_reference_facts") == 0 &&
                Count(db.DatabasePath, "reference_evidence") == 0,
                "Failed/cancelled attempt exposed Fact contributions.");
        }
        var healthyIdentity = Identity(23);
        db.AcceptIdentity(healthyIdentity);
        var healthyBatch = Aggregator.FactBatchInput.Create(0,
            new[] { Fact(healthyIdentity, 1, true) });
        var after = Start("after-rollback", healthyIdentity);
        db.StartAttempt(after);
        db.WriteBatch(after, new Aggregator.FactBatchProduced(
            after.AttemptId, healthyIdentity.SourcePath, healthyBatch));
        db.CompleteAttempt(after, new Aggregator.ProviderFileCompleted(
            after.AttemptId, healthyIdentity.SourcePath, 1, 1, healthyBatch.SerializedByteCount));
        Require(Count(db.DatabasePath, "reference_evidence") == 1 &&
            Count(db.DatabasePath, "provisional_reference_facts") == 0,
            "Healthy subsequent transaction retained a stale transaction or lost contributions.");
    }

    private static long Count(string path, string table)
    {
        using var connection = new SqliteConnection($"Data Source={path};Mode=ReadOnly;Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT count(*) FROM " + table + ";";
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private static void FailedRollback(ProjectServicePaths paths)
    {
        using var db = new Aggregator.AggregatorDatabase(NewDb(paths, "failed-rollback"),
            coverageSchema: Aggregator.AggregatorDatabase.MetaCoverageSchema,
            storagePolicy: Aggregator.AggregatorStoragePolicy.FreshFullCandidateFast);
        var transaction = db.BeginWriterBatch();
        var connection = (SqliteConnection)typeof(Aggregator.AggregatorDatabase)
            .GetField("connection", System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance)!.GetValue(db)!;
        connection.Close();
        var failed = false;
        try { transaction.Dispose(); }
        catch (InvalidOperationException) { failed = true; }
        Require(failed, "Injected closed connection did not fail rollback.");
        var invalidated = false;
        try { db.ValidateAndSnapshot(); }
        catch (InvalidOperationException exception) when (exception.Message.Contains("failed rollback"))
        { invalidated = true; }
        Require(invalidated, "Failed rollback candidate remained eligible for validation.");
    }

    private static void Cancellation(ProjectServicePaths paths)
    {
        PrepareConfiguration(paths);
        var prior = new Aggregator.ImmutableGenerationPublisher(paths.RunRoot, paths.PublicationRoot).ReadActive();
        using var cancellation = new CancellationTokenSource();
        using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
            paths, "write-cost-cancellation", NullSourceEpochProductionObserver.Instance,
            deferLargeYaml: true,
            commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        fixture.AddIdentityOnly("Assets/Cancel.cs", GuidFor(65));
        var observer = new CancelObserver(cancellation);
        var run = fixture.RunFullRebuild(publicationObserver: observer,
            cancellationToken: cancellation.Token);
        Require(!run.Published && run.Outcome == SourceEpochOutcome.Cancelled &&
            fixture.Publisher.ReadActive()?.Generation == prior?.Generation,
            "Candidate cancellation changed the prior active generation or reported success.");
    }

    private sealed class CancelObserver(CancellationTokenSource cancellation) :
        ISourceEpochWorkerPublicationObserver
    {
        public void BeforePublish(string receiptPath, string receiptSha256) => cancellation.Cancel();
        public void AfterCommit(Aggregator.PublishedGeneration published) =>
            throw new InvalidOperationException("Cancelled candidate switched active.");
    }

    private static void Publication(ProjectServicePaths paths,
        Aggregator.PublicationFailurePoint? failure, bool postSwitch)
    {
        PrepareConfiguration(paths);
        var prior = new Aggregator.ImmutableGenerationPublisher(paths.RunRoot, paths.PublicationRoot).ReadActive();
        using var fixture = new FastRouteIntegrationContractTests.ProductionFixture(
            paths, "write-cost-publish-" + (failure?.ToString() ?? (postSwitch ? "post" : "healthy")),
            NullSourceEpochProductionObserver.Instance,
            deferLargeYaml: true,
            publicationFailureInjector: failure.HasValue ? new Injector(failure.Value) : null,
            commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        fixture.AddIdentityOnly("Assets/Target.cs", GuidFor(40));
        fixture.AddOrdinaryYaml("Assets/Source.asset", GuidFor(41), GuidFor(40));
        var observer = new BoundaryObserver(fixture, postSwitch);
        var settings = new List<(string Journal, int Sync)>();
        using var control = new Control(false, true, (journal, sync) => settings.Add((journal, sync)));
        var run = fixture.RunFullRebuild(publicationObserver: observer);
        var active = fixture.Publisher.ReadActive();
        Require(settings.Count == 1 && settings[0] == ("delete", 0),
            "Real fresh Full entry failed explicit storage selection.");
        Require(observer.ClosedBeforeCopy, "Publication proceeded with an open writer or incomplete final DB.");
        if (failure.HasValue)
        {
            Require(!run.Published && active?.Generation == prior?.Generation,
                "Pre-switch failure changed the prior active generation.");
        }
        else
        {
            Require(active?.Generation == fixture.Handoff.Generation,
                "Healthy/post-switch path lost the newly active generation.");
            var snapshot = Aggregator.AggregatorDatabase.Inspect(active!.DatabasePath);
            Require(snapshot.CandidateStatus == "valid_complete" && snapshot.AssetCount == 2 &&
                    snapshot.EvidenceCount == 1 && snapshot.EdgeCount == 1 &&
                    snapshot.WalBytes == 0 && snapshot.JournalBytes == 0,
                "Published generation depends on sidecars or has incomplete content.");
            if (postSwitch)
                Require(run.Outcome != SourceEpochOutcome.Converged &&
                    run.Reason == "write_cost_post_switch_injected",
                    "Post-switch injected failure reported successful command closure.");
            else
                Require(run.Published && run.Outcome == SourceEpochOutcome.Converged,
                    "Healthy publication did not converge.");
        }
        Console.WriteLine($"WRITE_COST_PUBLICATION|pre_failure={failure}|post_failure={postSwitch}|" +
            $"outcome={run.Outcome}|reason={run.Reason}|published={run.Published}|" +
            $"prior={prior?.Generation}|active={active?.Generation}|closed_before_copy={observer.ClosedBeforeCopy}");
    }

    private sealed class Injector(Aggregator.PublicationFailurePoint point) :
        Aggregator.IPublicationFailureInjector
    {
        public void Hit(Aggregator.PublicationFailurePoint reached)
        {
            if (reached == point) throw new Aggregator.InjectedPublicationException(point);
        }
    }

    private sealed class BoundaryObserver(
        FastRouteIntegrationContractTests.ProductionFixture fixture, bool failAfter) :
        ISourceEpochWorkerPublicationObserver
    {
        public bool ClosedBeforeCopy { get; private set; }
        public void BeforePublish(string receiptPath, string receiptSha256)
        {
            var session = fixture.LastCoordinator?.SessionFactory?.LastSession;
            ClosedBeforeCopy = session is { WriterClosed: true, IsDisposed: true };
            using var exclusive = new FileStream(fixture.WorkerPaths.CandidateDatabasePath,
                FileMode.Open, FileAccess.Read, FileShare.None);
            Require(exclusive.Length > 0, "Closed candidate DB is empty.");
        }
        public void AfterCommit(Aggregator.PublishedGeneration published)
        {
            if (failAfter)
                throw new ProjectServiceContractException("write_cost_post_switch_injected",
                    "Generated failure after active pointer switch.");
        }
    }

    private static int Comparison(ProjectServicePaths paths, string runId)
    {
        var root = paths.CreateCaseRoot("write-cost-comparison");
        var source = Path.Combine(root, "generated-source");
        var reportPath = Path.Combine(paths.RunRoot, "candidate-write-cost.json");
        var samples = new List<object>(12);
        string? canonical = null;
        string status = "partial", partialReason = "not_started";
        void Save() => UnityResDBAtomicFile.Replace(paths.GeneratedRoot, reportPath,
            JsonSerializer.SerializeToUtf8Bytes(new
            {
                schema = "unity-resdb-candidate-write-cost-v1",
                repository_identity = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY"),
                run_id = runId,
                source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
                harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
                production_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
                expected_sample_count = 12, completed_sample_count = samples.Count,
                status, partial_reason = partialReason, samples,
                limits = "512 ordinary +64 identity immutable generated sources; two parser layout, bounded queue/writer/grouping unchanged; producer batching disabled. CPU/allocation/GC are process-wide and sampled Worker memory includes process activity; peaks are sampled or process-lifetime as named. Nested timings are not additive. Physical power-loss durability and real-project <=600s are not measured."
            }, JsonOptions));
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
            if (!File.Exists(reportPath))
                UnityResDBAtomicFile.WriteNew(paths.GeneratedRoot, reportPath,
                    JsonSerializer.SerializeToUtf8Bytes(new { schema = "pending" }, JsonOptions));
            Save();
            var modes = new[] { "A", "B", "B", "A", "A", "C", "C", "A", "A", "D", "D", "A" };
            for (var i = 0; i < modes.Length; i++)
            {
                var mode = modes[i];
                var fast = mode is "B" or "D";
                var original = mode is "A" or "B";
                var settings = new List<(string Journal, int Sync)>();
                using var control = new Control(original, fast, (journal, sync) => settings.Add((journal, sync)));
                Aggregator.StagingDatabaseSnapshot? database = null;
                var sample = AggregatorProducerBatchContractTests.RunProductionSample(
                    paths, $"writecost-{i + 1:D2}-{mode}", false, source, i == 0, runId,
                    databaseObserved: value => database = value);
                Require(settings.Count == 1 && settings[0] == ("delete", fast ? 0 : 2),
                    "Attribution effective PRAGMA mismatch.");
                canonical ??= sample.LogicalContentSha256;
                Require(sample.LogicalContentSha256 == canonical && sample.AssetCount == 576 &&
                    sample.EdgeCount == 512 && sample.OrdinaryRouteCount == 512 &&
                    sample.IdentityRouteCount == 64 && !sample.Grouped && !sample.Producer.Enabled,
                    "Attribution canonical result or disabled producer/layout drift.");
                Require(database is { EvidenceCount: 512, AttemptCount: 512,
                    CompletedAttemptCount: 512, FailedAttemptCount: 0,
                    CancelledAttemptCount: 0, ProvisionalFactCount: 0,
                    CandidateStatus: "valid_complete", ConflictedMetaSkippedCount: 0 },
                    "Attribution Fact/evidence/coverage/attempt counts drifted.");
                samples.Add(new
                {
                    ordinal = i + 1, mode, original_sql = original,
                    journal_mode = settings[0].Journal, synchronous = settings[0].Sync,
                    evidence_count = database!.EvidenceCount,
                    provisional_fact_count = database.ProvisionalFactCount,
                    completed_attempt_count = database.CompletedAttemptCount,
                    candidate_status = database.CandidateStatus,
                    sample
                });
                partialReason = "sample_completed";
                Save();
                Console.WriteLine("WRITE_COST_SAMPLE|" + JsonSerializer.Serialize(samples[^1], JsonOptions));
            }
            status = "complete"; partialReason = "none"; Save();
            Console.WriteLine("Candidate write-cost comparison samples: 12/12");
            return 0;
        }
        catch (Exception exception)
        {
            partialReason = exception.ToString();
            Save();
            Console.Error.WriteLine("write_cost_attribution: " + exception);
            return 1;
        }
        finally
        {
            if (Directory.Exists(source))
            {
                paths.AssertOwned(source);
                Directory.Delete(source, recursive: true);
            }
        }
    }

    private sealed class Control : IDisposable
    {
        private readonly Aggregator.AggregatorStoragePolicy? storage =
            Aggregator.CandidateWriteCostHarnessControl.StorageOverride.Value;
        private readonly Action<string, int>? observer =
            Aggregator.CandidateWriteCostHarnessControl.SettingsObserved.Value;
        private readonly Action<SqliteConnection, SqliteTransaction,
            Aggregator.ProviderFileStarted, int, int, Aggregator.ReferenceFactInput>? original =
            Aggregator.CandidateWriteCostHarnessControl.OriginalInsert.Value;
        public Control(bool originalSql, bool fast, Action<string, int>? settings = null)
        {
            Aggregator.CandidateWriteCostHarnessControl.StorageOverride.Value = fast
                ? Aggregator.AggregatorStoragePolicy.FreshFullCandidateFast
                : Aggregator.AggregatorStoragePolicy.DurableDefault;
            Aggregator.CandidateWriteCostHarnessControl.SettingsObserved.Value = settings;
            Aggregator.CandidateWriteCostHarnessControl.OriginalInsert.Value =
                originalSql ? Aggregator.CandidateWriteCostHarnessControl.InsertOriginal : null;
        }
        public void Dispose()
        {
            Aggregator.CandidateWriteCostHarnessControl.StorageOverride.Value = storage;
            Aggregator.CandidateWriteCostHarnessControl.SettingsObserved.Value = observer;
            Aggregator.CandidateWriteCostHarnessControl.OriginalInsert.Value = original;
        }
    }

    private static Aggregator.AssetIdentityInput Identity(int n, bool identityOnly = false) =>
        new(GuidFor(n), $"Assets/Generated-{n}.asset", identityOnly ? "identity_only" : "yaml_candidate",
            identityOnly ? Aggregator.AssetNodeKind.IdentityOnly : Aggregator.AssetNodeKind.Structured,
            identityOnly ? Aggregator.OutgoingCoverageKind.IdentityOnly : Aggregator.OutgoingCoverageKind.Structured,
            new string('a', 64), new string('b', 64),
            Aggregator.SourceEvidenceKinds.ContentSha256V1, new string('b', 64), 100);

    private static Aggregator.ProviderFileStarted Start(string id, Aggregator.AssetIdentityInput identity) =>
        new(id, identity.SourcePath, identity.Guid, "unity_yaml_v1", "fixture_v1");

    private static Aggregator.ReferenceFactInput Fact(Aggregator.AssetIdentityInput identity, int line, bool full) =>
        new(identity.Guid, GuidFor(500), Aggregator.ReferenceRelation.SerializedReference,
            new Aggregator.ReferenceEvidenceInput(identity.SourcePath, "unity_yaml_v1",
                full ? new Aggregator.SourceDocumentIdentity(0, 114, 101, true) : null,
                "Root.target" + line, line, 1, full ? 2100000L : null, full ? 2 : null,
                full ? new Aggregator.MetaExternalObjectFirst("T", "A", "N") : null));

    private static string GuidFor(int value) => value.ToString("x32", CultureInfo.InvariantCulture);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void PrepareConfiguration(ProjectServicePaths paths)
    {
        var store = new ExternalControlStore(paths);
        if (File.Exists(store.Paths.ConfigurationPath)) return;
        var settingsBytes = UnityResDBProjectBindingSettings.CreateDefaultAdoptionBytes(Guid.NewGuid().ToString("D"));
        File.WriteAllBytes(Path.Combine(paths.ProjectRoot, "ProjectSettings", "UnityResDBSettings.json"), settingsBytes);
        var settings = UnityResDBProjectBindingSettings.Parse(paths.ProjectRoot, settingsBytes);
        var configuration = new ExternalProjectConfiguration(
            ExternalControlProtocol.ConfigurationSchema, settings.Excludes,
            ExternalControlProtocol.FormatUtc(DateTimeOffset.UtcNow), settings.InstanceId,
            ExternalControlProtocol.LimitsProfile, ExternalControlProtocol.PackageVersion,
            settings.ProjectId, ExternalControlProtocol.RequiredProviders, settings.Roots,
            "2022.3.47f1", CaptureEnabled: true,
            InstanceRuleVersion: ExternalControlProtocol.InstanceRuleVersion, SettingsHash: settings.SettingsHash);
        Directory.CreateDirectory(Path.GetDirectoryName(store.Paths.ConfigurationPath)!);
        ExternalControlProtocol.WriteCanonical(store.Paths, store.Paths.ConfigurationPath, configuration, replace: false);
    }
}
#endif
