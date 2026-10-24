#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using A = Rice.UnityResDB.FactAggregator;
namespace Rice.UnityResDB.ProjectService;

internal static class PreparationWriterWriterContractTests
{
    public const int ExpectedPrimaryCount = 10;
    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths paths)
    {
        var cases = new (string Name, Action Test)[]
        {
            ("writer_fresh_operation_bound_and_order", () => OperationBound(paths)),
            ("writer_fresh_byte_bound_preserves_pending", () => ByteBound(paths)),
            ("writer_fresh_empty_queue_has_no_transaction", () => EmptyQueue(paths)),
            ("writer_fresh_catalog_barrier_and_final_flush", () => CatalogBarrier(paths)),
            ("writer_fresh_multifile_order_and_isolation", () => MultiFile(paths)),
            ("writer_fresh_cancellation_while_collecting", () => CancelCollect(paths)),
            ("writer_fresh_cancellation_while_executing_rolls_back", () => CancelExecute(paths)),
            ("writer_fresh_commit_fault_rolls_back", () => Faults(paths)),
            ("writer_fresh_blocked_publisher_wakes", () => BlockedPublisher(paths)),
            ("writer_fresh_caller_selects_collection_and_preserves_active", () => Callers(paths))
        };
        var results = new List<ContractFixtureResult>();
        foreach (var item in cases)
        {
            var start = Stopwatch.GetTimestamp();
            Console.WriteLine("PREPARATION_WRITER_CASE|" + item.Name + "|starting");
            try { item.Test(); results.Add(new(item.Name, true, Elapsed(start), null)); }
            catch (Exception e) { results.Add(new(item.Name, false, Elapsed(start), e.ToString())); Console.Error.WriteLine(item.Name + ": " + e); break; }
            finally { PreparationWriterContractTests.Save(paths, "writer-progress", results, ExpectedPrimaryCount); }
        }
        foreach (var r in results) Console.WriteLine($"PREPARATION_WRITER_CASE|{r.Name}|{(r.Passed ? "passed" : "failed")}");
        return results;
    }
    private static void OperationBound(ProjectServicePaths paths)
    {
        var messages = Enumerable.Range(0, 65).Select(i => (A.AggregatorMessage)new A.AssetIdentityAccepted(Identity(i)))
            .Append(new A.CandidateCatalogCompleted(65, 0, 0, 0)).ToArray();
        var r = Execute(paths, "operation", messages, Limits(128)); var m = r.Metrics.BatchMetrics;
        Require(r.Database.AssetCount == 65 && m is { OperationCountMaximum: 32, OperationCountMinimum: 1, OperationCountSum: 65, CommittedBatchCount: 3 } &&
            m.OperationCountBuckets.SeventeenToThirtyTwo == 2, "expected exact 32/32/1 batches");
        Require(r.Database.Assets.Select(v => v.SourcePath).Order(StringComparer.Ordinal).SequenceEqual(
            Enumerable.Range(0, 65).Select(v => $"Assets/Writer-{v}.asset").Order(StringComparer.Ordinal)), "identity content differs");
        Require(!r.Metrics.ProducerBatchMetrics.Enabled && r.Metrics.ProducerBatchMetrics.InFlightHighWaterLogicalMessages <= 33, "operation ownership differs");
        Observe("operation", r);
    }
    private static void ByteBound(ProjectServicePaths paths)
    {
        var batches = Enumerable.Range(1, 3).Select(v => Catalog(v + 100, v - 1)).ToArray(); var bytes = batches[0].SerializedByteCount;
        Require(batches.All(v => v.SerializedByteCount == bytes), "catalog fixture widths differ");
        foreach (var exact in new[] { true, false })
        {
            var bound = bytes * 2L - (exact ? 0 : 1);
            var r = Execute(paths, "bytes-" + exact, batches.Select(v => (A.AggregatorMessage)new A.TargetCatalogBatchAccepted(v))
                .Append(new A.CandidateCatalogCompleted(0, 3, 3, bytes * 3L)).ToArray(), new(8, 4, new(1, 2), new(1, bytes)), new(32, bound));
            Require(r.Database.TargetCatalogCount == 3 && r.Metrics.BatchMetrics.CommittedBatchCount == (exact ? 2 : 3) &&
                r.Metrics.BatchMetrics.DeclaredWorkBytesMaximum == (exact ? bytes * 2L : bytes) && r.Metrics.BatchMetrics.DeclaredWorkBytesSum == bytes * 3L &&
                r.Metrics.ProducerBatchMetrics.InFlightHighWaterLogicalMessages <= 3 && r.Metrics.ProducerBatchMetrics.InFlightHighWaterDeclaredWorkBytes <= bound + bytes,
                "exact-byte/pending overflow lost content or ownership");
            Observe("bytes-" + exact, r);
        }
        // 512 KiB is the bootstrap production message cap; 4 MiB is the generic
        // aggregator cap, not a claim that every caller permits a 4 MiB message.
        foreach (var maximum in new[] { 512 * 1024, 4 * 1024 * 1024 })
        {
            var id = Structured(130 + maximum / 1024); var seed = Batch(id, "x");
            var batch = Batch(id, new string('x', maximum - seed.SerializedByteCount + 1));
            Require(batch.SerializedByteCount == maximum, "maximum message fixture accounting differs");
            var r = Execute(paths, "maximum-" + maximum, new A.AggregatorMessage[] { new A.AssetIdentityAccepted(id), Started(id),
                new A.FactBatchProduced(Attempt(id), id.SourcePath, batch), Completed(id, batch), new A.CandidateCatalogCompleted(1, 0, 0, 0) },
                new(8, 4, new(1, maximum), new(1, 2)));
            Require(r.Database.EvidenceCount == 1 && r.Database.Evidence.Single().FieldPath.Length == maximum - seed.SerializedByteCount + 1 &&
                r.Metrics.BatchMetrics.DeclaredWorkBytesMaximum == maximum, "single legal maximum message differs"); Observe("maximum-" + maximum, r);
        }
        Throws<A.AggregatorContractException>(() => new A.AggregatorTransactionBatchPolicy(32, 4L * 1024 * 1024 + 1).Validate(Limits(8)));
        Throws<A.AggregatorContractException>(() => new A.AggregatorLimits(8, 4, new(1, 4 * 1024 * 1024 + 1), new(1, 2)).Validate());
    }
    private static void EmptyQueue(ProjectServicePaths paths)
    {
        using var cancel = new CancellationTokenSource(); var gate = Gate(); var waiting = Gate(); var waitCount = 0;
        var a = Fresh(paths, "empty", Limits(8), cancel.Token, gate.Task, wait: () => { Interlocked.Increment(ref waitCount); waiting.TrySetResult(); });
        try
        {
            Publish(a, new A.AssetIdentityAccepted(Identity(10))); gate.SetResult(); Await(waiting.Task); var before = a.CaptureMetrics();
            Require(before.TransactionCount == 0 && before.CommitCount == 0 && !a.HasOpenWriterTransaction && waitCount == 1, "collector waited with transaction or duplicate stage hook");
            PreparationWriterContractTests.Observe("empty_queue", new { before.TransactionCount, before.CommitCount, waiting_transaction = a.HasOpenWriterTransaction, waitCount });
            Publish(a, new A.CandidateCatalogCompleted(1, 0, 0, 0)); Require(Await(a.CompleteAsync()).Metrics.BatchMetrics.CommittedBatchCount == 1, "final flush missing");
        }
        finally { cancel.Cancel(); gate.TrySetResult(); Dispose(a); }
    }
    private static void CatalogBarrier(ProjectServicePaths paths)
    {
        foreach (var requested in new[] { false, true })
        {
            var name = "barrier-" + requested; var prior = false; var processed = 0; using var cancel = new CancellationTokenSource();
            var a = Fresh(paths, name, Limits(8), cancel.Token, processed: _ =>
            {
                if (Interlocked.Increment(ref processed) == 2)
                {
                    Require(Scalar(Database(paths, name), "SELECT count(*) FROM assets;") == 1, "catalog metadata barrier preceded prior commit"); prior = true;
                }
            }, schema: A.AggregatorDatabase.MetaCoverageSchema);
            try
            {
                Publish(a, new A.AssetIdentityAccepted(Identity(20))); var evidence = new A.MetaCoverageEvidence(1, new[] { "Assets/Conflict.asset" }, false);
                Publish(a, requested ? new A.CandidateCatalogCompletionRequested(0, 0, 0, evidence) : new A.CandidateCatalogCompleted(1, 0, 0, 0) { MetaCoverage = evidence });
                var r = Await(a.CompleteAsync()); Require(prior && r.Database.ConflictedMetaSkippedCount == 1 &&
                    r.Database.ConflictedMetaPaths.SequenceEqual(new[] { "Assets/Conflict.asset" }) && r.Metrics.CandidateCatalogCompletionCount == 1, "metadata finalization differs"); Observe(name, r);
            }
            finally { cancel.Cancel(); Dispose(a); }
        }
        var empty = Execute(paths, "zero", new A.AggregatorMessage[] { new A.CandidateCatalogCompleted(0, 0, 0, 0) }, Limits(8));
        Require(empty.Database.AssetCount == 0 && empty.Database.CandidateStatus == "valid_complete" && empty.Metrics.BatchMetrics.CommittedBatchCount == 0, "zero-data completion differs"); Observe("zero", empty);
        var id = Structured(29); var batch = Batch(id);
        var final = Execute(paths, "input-end", new A.AggregatorMessage[] { new A.AssetIdentityAccepted(id), new A.CandidateCatalogCompleted(1, 0, 0, 0),
            Started(id), new A.FactBatchProduced(Attempt(id), id.SourcePath, batch), Completed(id, batch) }, Limits(8));
        Require(final.Database.EvidenceCount == 1 && final.Metrics.BatchMetrics is { CommittedBatchCount: 2, OperationCountSum: 4, OperationCountMaximum: 3 },
            "normal input-end partial provider batch was not flushed"); Observe("input_end", final);
    }
    private static void MultiFile(ProjectServicePaths paths)
    {
        var ids = new[] { Structured(30), Structured(31), Structured(32) }; var batches = ids.Select(v => Batch(v)).ToArray();
        var messages = ids.Select(v => (A.AggregatorMessage)new A.AssetIdentityAccepted(v)).ToList(); messages.AddRange(ids.Select(Started));
        for (var i = 0; i < ids.Length; i++) messages.Add(new A.FactBatchProduced(Attempt(ids[i]), ids[i].SourcePath, batches[i]));
        messages.Add(Completed(ids[0], batches[0])); messages.Add(new A.ProviderFileFailed(Attempt(ids[1]), ids[1].SourcePath, "writer_file_failure", "expected file failure", false, 1, 1, new(7, 13, 1)));
        messages.Add(Completed(ids[2], batches[2])); messages.Add(new A.CandidateCatalogCompleted(3, 0, 0, 0));
        var r = Execute(paths, "multifile", messages, Limits(32)); var db = r.Database;
        Require(db.AssetCount == 3 && db.EdgeCount == 2 && db.CompletedAttemptCount == 2 && db.FailedAttemptCount == 1 && db.ProvisionalFactCount == 0 &&
            db.CandidateStatus == "valid_degraded" && r.Metrics.BatchMetrics.CommittedBatchCount == 1, "multi-file terminal/isolation differs: " + db.CandidateStatus);
        var successes = new[] { ids[0], ids[2] };
        var evidence = successes.Select(v => new A.StoredEvidence(v.Guid, Guid(90), "serialized_reference", "missing_target", v.SourcePath, "writer_test",
            0, 114, 101, true, "Root.target", 3, 5, 2100000, 2, null, null, null)).ToArray();
        Require(db.Evidence.SequenceEqual(evidence) && db.Edges.SequenceEqual(successes.Select(v => new A.StoredEdge(v.Guid, Guid(90), "serialized_reference"))), "independent exact graph/evidence differs");
        foreach (var id in ids)
        {
            var stored = db.Attempts.Single(v => v.SourceGuid == id.Guid); var failed = id == ids[1];
            Require(stored.State == (failed ? "failed" : "completed") && stored.ProvisionalBatchCount == 1 && stored.ProvisionalFactCount == 1 &&
                stored.CommittedFactCount == (failed ? 0 : 1) && stored.ElapsedMilliseconds == 7 && stored.SourceBytesRead == 13 && stored.DiagnosticCount == (failed ? 1 : 0) &&
                stored.FailureCode == (failed ? "writer_file_failure" : null), "attempt accounting differs");
        }
        // The legacy staging contract retains a degraded candidate; the actual
        // complete-required production caller below must refuse publication.
        Observe("multifile", r);
    }
    private static void CancelCollect(ProjectServicePaths paths)
    {
        using var cancel = new CancellationTokenSource(); var gate = Gate(); var waiting = Gate();
        var a = Fresh(paths, "cancel-collect", Limits(4), cancel.Token, gate.Task, wait: () => waiting.TrySetResult());
        try
        {
            Publish(a, new A.AssetIdentityAccepted(Identity(40))); gate.SetResult(); Await(waiting.Task); Require(!a.HasOpenWriterTransaction, "collect stage had transaction");
            cancel.Cancel(); Throws<OperationCanceledException>(() => Await(a.CompleteAsync())); Require(a.CaptureMetrics().CommitCount == 0, "collect cancellation committed");
        }
        finally { cancel.Cancel(); gate.TrySetResult(); Dispose(a); }
        RolledBack(paths, "cancel-collect");
    }
    private static void CancelExecute(ProjectServicePaths paths)
    {
        using var cancel = new CancellationTokenSource(); var gate = Gate(); var seen = 0; A.SingleWriterFactAggregator? a = null;
        a = Fresh(paths, "cancel-execute", Limits(8), cancel.Token, gate.Task, processed: count =>
        { if (count == 3) { seen = count; Require(a!.HasOpenWriterTransaction, "execution lacked transaction"); cancel.Cancel(); } });
        try
        {
            var id = Structured(50); Publish(a, new A.AssetIdentityAccepted(id)); Publish(a, Started(id)); Publish(a, new A.FactBatchProduced(Attempt(id), id.SourcePath, Batch(id)));
            Publish(a, new A.CandidateCatalogCompleted(1, 0, 0, 0)); var completion = a.CompleteAsync(); gate.SetResult(); Throws<OperationCanceledException>(() => Await(completion));
            Require(seen == 3 && a.CaptureMetrics().CommitCount == 0, "execution cancellation did not roll back");
        }
        finally { cancel.Cancel(); gate.TrySetResult(); Dispose(a); }
        RolledBack(paths, "cancel-execute");
    }
    private static void Faults(ProjectServicePaths paths)
    {
        foreach (var commit in new[] { true, false })
        {
            var name = "fault-" + commit; using var cancel = new CancellationTokenSource(); var gate = Gate();
            if (commit) A.CandidateWriteCostHarnessControl.BeforeWriterBatchCommit.Value = () => throw new A.AggregatorContractException("writer_test_commit_failure", "deterministic commit fault");
            var a = Fresh(paths, name, Limits(8), cancel.Token, gate.Task);
            try
            {
                var id = Identity(60); Publish(a, new A.AssetIdentityAccepted(id)); if (!commit) Publish(a, new A.AssetIdentityAccepted(id));
                Publish(a, new A.CandidateCatalogCompleted(commit ? 1 : 2, 0, 0, 0)); var completion = a.CompleteAsync(); gate.SetResult();
                var error = Throws<A.AggregatorContractException>(() => Await(completion));
                Require(error.Code == (commit ? "writer_test_commit_failure" : "sqlite_constraint_failure") && a.CaptureMetrics().CommitCount == 0, "initiating fault differs: " + error.Code);
                PreparationWriterContractTests.Observe(name, new { error.Code, a.CaptureMetrics().CommitCount });
            }
            finally { cancel.Cancel(); gate.TrySetResult(); Dispose(a); A.CandidateWriteCostHarnessControl.BeforeWriterBatchCommit.Value = null; }
            RolledBack(paths, name);
        }
    }
    private static void BlockedPublisher(ProjectServicePaths paths)
    {
        var executing = Gate(); var release = Gate(); var blocked = Gate(); using var cancel = new CancellationTokenSource();
        var a = Fresh(paths, "blocked", Limits(1), cancel.Token, processed: _ =>
        { executing.TrySetResult(); Await(release.Task); throw new A.AggregatorContractException("writer_test_write_failure", "deterministic writer fault"); },
            blocked: () => blocked.TrySetResult(), policy: new(1, 4L * 1024 * 1024)); Task? third = null;
        try
        {
            Publish(a, new A.AssetIdentityAccepted(Identity(70))); Await(executing.Task); Publish(a, new A.AssetIdentityAccepted(Identity(71)));
            third = a.PublishAsync(new A.AssetIdentityAccepted(Identity(72))).AsTask(); Await(blocked.Task); Require(!third.IsCompleted, "publisher was not blocked"); release.SetResult();
            var pe = Throws<A.AggregatorContractException>(() => Await(third)); var we = Throws<A.AggregatorContractException>(() => Await(a.CompleteAsync()));
            Require(pe.Code == "writer_test_write_failure" && we.Code == pe.Code && a.CaptureMetrics().BackpressureWaitCount > 0, "blocked publisher lost initiating failure");
            PreparationWriterContractTests.Observe("blocked_failure", new { pe.Code, a.CaptureMetrics().BackpressureWaitCount });
        }
        finally { release.TrySetResult(); cancel.Cancel(); Dispose(a); if (third != null) { try { Await(third); } catch (Exception) { } } }
        RolledBack(paths, "blocked");
    }
    private static void Callers(ProjectServicePaths paths)
    {
        CandidateCostDiagnosticsContractTests.PrepareV2Configuration(paths);
        using (var legacy = new FastRouteIntegrationContractTests.ProductionFixture(paths, "writer-legacy", NullSourceEpochProductionObserver.Instance))
        {
            legacy.AddIdentityOnly("Assets/WriterLegacy.cs", Guid(80)); var run = legacy.Run();
            Require(run.Published && legacy.Factory.LastSession?.ConsumerCollectionPolicy == A.AggregatorConsumerCollectionPolicy.ImmediateDrain, "legacy caller policy changed");
        }
        using var f = new FastRouteIntegrationContractTests.ProductionFixture(paths, "writer-fresh", NullSourceEpochProductionObserver.Instance,
            deferLargeYaml: true, commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity, coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        f.AddIdentityOnly("Assets/WriterCaller.cs", Guid(81)); f.AddOrdinaryYaml("Assets/WriterCaller.asset", Guid(82), Guid(90)); var success = f.RunFullRebuild();
        Require(success.Published && success.Outcome == SourceEpochOutcome.Converged && f.LastCoordinator?.SessionFactory?.LastSession?.ConsumerCollectionPolicy == A.AggregatorConsumerCollectionPolicy.FreshFullRebuild,
            "fresh caller failed: " + success.Outcome + "/" + success.Reason);
        var receipt = CandidateCostDiagnosticsContractTests.PublishAndRead(paths, f, success);
        Require(receipt.WriterBatches is { CommittedBatchCount: > 0, OperationCountMaximum: <= 32 } && receipt.WriterOwnership is { Enabled: false }, "canonical production aggregates missing");
        var bytes = ExternalControlProtocol.SerializeCanonical(receipt); var restored = JsonSerializer.Deserialize<CandidateCostDiagnosticsReceipt>(bytes, ProjectServiceJson.CanonicalOptions)!;
        restored.Validate(f.Handoff); Require(ExternalControlProtocol.SerializeCanonical(restored).AsSpan().SequenceEqual(bytes), "canonical roundtrip drift");
        foreach (var invalid in new[] { receipt.WriterBatches! with { OperationCountMaximum = 65 }, receipt.WriterBatches! with { DeclaredWorkBytesMaximum = 4L * 1024 * 1024 + 1 },
            receipt.WriterBatches! with { CommittedBatchCount = -1 }, receipt.WriterBatches! with { OperationCountBuckets = receipt.WriterBatches!.OperationCountBuckets with { One = -1 } } })
            Throws<ProjectServiceContractException>(() => (receipt with { WriterBatches = invalid }).Validate(f.Handoff));
        PreparationWriterContractTests.Observe("s3_canonical", new { receipt.WriterBatches, receipt.WriterOwnership, canonical_bytes = bytes.Length, receipt.TimingSemantics,
            database_commit_operation = receipt.Operations.Single(v => v.Name == "aggregator_commit") });
        var prior = f.Publisher.ReadActive()!.Generation; var fault = new PublicationFault();
        using var failed = new FastRouteIntegrationContractTests.ProductionFixture(paths, "writer-publication-failure", NullSourceEpochProductionObserver.Instance,
            publicationFailureInjector: fault, deferLargeYaml: true, commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity,
            coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        failed.AddIdentityOnly("Assets/Failure.cs", Guid(83)); var failure = failed.RunFullRebuild();
        Require(fault.Hits == 1 && !failure.Published && failure.Outcome != SourceEpochOutcome.Converged && failed.Publisher.ReadActive()!.Generation == prior &&
            !Directory.Exists(failed.WorkerPaths.CandidateRoot), "publication fault changed prior active/cleanup");
        PreparationWriterContractTests.Observe("caller_publication", new { fresh = success.Outcome, failed = failure.Outcome, fault.Hits, preserved_active = prior });
        using var degraded = new FastRouteIntegrationContractTests.ProductionFixture(paths, "writer-provider-failure", NullSourceEpochProductionObserver.Instance,
            deferLargeYaml: true, commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity, coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        degraded.AddOrdinaryYaml("Assets/Broken.asset", Guid(84), Guid(90));
        File.WriteAllText(Path.Combine(degraded.SourceRoot, "Broken.asset"), "%YAML 1.1\n--- !u!114 &1\nMonoBehaviour:\n  broken: [unterminated\n");
        var providerFailure = degraded.RunFullRebuild();
        Require(!providerFailure.Published && providerFailure.Outcome != SourceEpochOutcome.Converged && degraded.Publisher.ReadActive()!.Generation == prior &&
            !Directory.Exists(degraded.WorkerPaths.CandidateRoot), "complete-required caller published failed provider candidate");
        PreparationWriterContractTests.Observe("provider_failure_publication", new { providerFailure.Outcome, providerFailure.Reason, preserved_active = prior });
        using var writerFault = new FastRouteIntegrationContractTests.ProductionFixture(paths, "writer-production-commit-failure", NullSourceEpochProductionObserver.Instance,
            deferLargeYaml: true, commandIdentity: SourceEpochWorkerFastHandoff.MetaCoverageCommandIdentity, coveragePolicyIdentity: SourceEpochWorkerFastHandoff.MetaCoveragePolicyIdentity);
        writerFault.AddIdentityOnly("Assets/CommitFailure.cs", Guid(85)); var commitHits = 0;
        A.CandidateWriteCostHarnessControl.BeforeWriterBatchCommit.Value = () =>
        { Interlocked.Increment(ref commitHits); throw new A.AggregatorContractException("writer_test_commit_failure", "actual production caller commit fault"); };
        try
        {
            var writerFailure = writerFault.RunFullRebuild();
            Require(commitHits > 0 && !writerFailure.Published && writerFailure.Outcome == SourceEpochOutcome.Failed && writerFailure.Reason == "writer_test_commit_failure" &&
                writerFault.Publisher.ReadActive()!.Generation == prior && !Directory.Exists(writerFault.WorkerPaths.CandidateRoot), "actual writer fault changed failure/publication/cleanup");
            PreparationWriterContractTests.Observe("writer_failure_publication", new { writerFailure.Outcome, writerFailure.Reason, commitHits, preserved_active = prior });
        }
        finally { A.CandidateWriteCostHarnessControl.BeforeWriterBatchCommit.Value = null; }
        FullRebuildMetaCoverageContractTests.VerifyPreparationWriterIncrementalPolicy(paths);
    }
    private static A.SingleWriterFactAggregator Fresh(ProjectServicePaths p, string n, A.AggregatorLimits l, CancellationToken token = default, Task? gate = null,
        Action? wait = null, Action<int>? processed = null, Action? blocked = null, A.AggregatorTransactionBatchPolicy? policy = null, string schema = A.AggregatorDatabase.CoverageSchema) =>
        new(Database(p, n), l, cancellationToken: token, writerStartGate: gate, batchFillWaitStarted: wait, batchMessageProcessed: processed,
            backpressureWaitStarted: blocked, transactionBatchPolicy: policy, coverageSchema: schema, consumerCollectionPolicy: A.AggregatorConsumerCollectionPolicy.FreshFullRebuild);
    private static A.AggregatorRunResult Execute(ProjectServicePaths p, string n, IReadOnlyList<A.AggregatorMessage> messages, A.AggregatorLimits l, A.AggregatorTransactionBatchPolicy? policy = null)
    {
        using var cancel = new CancellationTokenSource(); var gate = Gate(); var a = Fresh(p, n, l, cancel.Token, gate.Task, policy: policy);
        try { Require(messages.Count <= l.ChannelCapacity, "preload exceeds fixture queue"); foreach (var m in messages) Publish(a, m); var done = a.CompleteAsync(); gate.SetResult(); return Await(done); }
        finally { cancel.Cancel(); gate.TrySetResult(); Dispose(a); }
    }
    private static void Observe(string n, A.AggregatorRunResult r) => PreparationWriterContractTests.Observe(n, new { r.Metrics.WriterBreakdown, r.Metrics.ValidationBreakdown, r.Metrics.BatchMetrics, r.Metrics.ProducerBatchMetrics,
        r.Metrics.CommitCount, r.Metrics.TransactionCount, r.Database.AssetCount, r.Database.EvidenceCount, r.Database.EdgeCount, r.Database.CandidateStatus });
    private static void RolledBack(ProjectServicePaths p, string n)
    {
        foreach (var t in new[] { "assets", "file_attempts", "provisional_reference_facts", "reference_edges", "reference_evidence" }) Require(Scalar(Database(p, n), "SELECT count(*) FROM " + t) == 0, n + " persisted " + t);
        PreparationWriterContractTests.Observe(n + "_rollback", new { assets = 0, attempts = 0, facts = 0 });
    }
    private static void Dispose(A.SingleWriterFactAggregator a) => Await(a.DisposeAsync().AsTask());
    private static void Await(Task t) => t.WaitAsync(TimeSpan.FromSeconds(10)).GetAwaiter().GetResult();
    private static T Await<T>(Task<T> t) => t.WaitAsync(TimeSpan.FromSeconds(10)).GetAwaiter().GetResult();
    private static TaskCompletionSource Gate() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static void Publish(A.SingleWriterFactAggregator a, A.AggregatorMessage m) => Await(a.PublishAsync(m).AsTask());
    private static string Database(ProjectServicePaths p, string n) => Path.Combine(p.RunRoot, "writer-" + n + ".sqlite");
    private static A.AggregatorLimits Limits(int capacity) => new(capacity, 4, new(64, 256 * 1024), new(16, 64 * 1024));
    private static A.AssetIdentityInput Identity(int v) => new(Guid(v), $"Assets/Writer-{v}.asset", "opaque", A.AssetNodeKind.Opaque, A.OutgoingCoverageKind.Opaque, Sha("meta" + v), Sha("source" + v), A.SourceEvidenceKinds.ContentSha256V1, Sha("source" + v), 1);
    private static A.AssetIdentityInput Structured(int v) => new(Guid(v), $"Assets/Writer-{v}.asset", "yaml_candidate", A.AssetNodeKind.Structured, A.OutgoingCoverageKind.Structured, Sha("meta" + v), Sha("source" + v), A.SourceEvidenceKinds.ContentSha256V1, Sha("source" + v), 1);
    private static string Attempt(A.AssetIdentityInput i) => "attempt-" + i.Guid;
    private static A.ProviderFileStarted Started(A.AssetIdentityInput i) => new(Attempt(i), i.SourcePath, i.Guid, "writer_test", "v1");
    private static A.FactBatchInput Batch(A.AssetIdentityInput i, string field = "Root.target") => A.FactBatchInput.Create(0, new[] { new A.ReferenceFactInput(i.Guid, Guid(90), A.ReferenceRelation.SerializedReference,
        new A.ReferenceEvidenceInput(i.SourcePath, "writer_test", new(0, 114, 101, true), field, 3, 5, 2100000, 2, null)) });
    private static A.ProviderFileCompleted Completed(A.AssetIdentityInput i, A.FactBatchInput b) => new(Attempt(i), i.SourcePath, 1, 1, b.SerializedByteCount, new(7, 13, 0));
    private static A.TargetCatalogBatchInput Catalog(int v, int seq) => A.TargetCatalogBatchInput.Create(seq, new[] { new A.TargetCatalogEntryInput(Guid(v), A.TargetCatalogKind.ExcludedTarget) });
    private static string Guid(int v) => checked(v + 1).ToString("x32", CultureInfo.InvariantCulture);
    private static string Sha(string v) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(v))).ToLowerInvariant();
    private static long Elapsed(long start) => CandidatePhaseAttribution.ToMicroseconds(Stopwatch.GetTimestamp() - start, Stopwatch.Frequency);
    private static void Require(bool c, string m) { if (!c) throw new InvalidOperationException(m); }
    private static T Throws<T>(Action action) where T : Exception { try { action(); } catch (T e) { return e; } throw new InvalidOperationException("Expected " + typeof(T).Name); }
    private static long Scalar(string p, string sql) { using var c = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = p, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString()); c.Open(); using var q = c.CreateCommand(); q.CommandText = sql; return Convert.ToInt64(q.ExecuteScalar(), CultureInfo.InvariantCulture); }
    private sealed class PublicationFault : A.IPublicationFailureInjector
    {
        public int Hits;
        public void Hit(A.PublicationFailurePoint point) { if (point == A.PublicationFailurePoint.AfterCandidateCopy) { Hits++; throw new IOException("writer_test_publication_failure"); } }
    }
}
#endif
