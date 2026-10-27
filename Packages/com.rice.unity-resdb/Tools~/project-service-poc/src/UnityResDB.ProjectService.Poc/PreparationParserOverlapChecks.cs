#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Text.Json;
using Aggregator = Rice.UnityResDB.FactAggregator;
using Provider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static partial class PreparationParserOverlap
{
    internal static void Checks(ProjectServicePaths paths)
    {
        var results = new List<string>();
        var checkRoot = paths.CreateCaseRoot("overlap-checks"); Directory.CreateDirectory(checkRoot);
        var corpus = Generate(Path.Combine(Work, "checks-corpus"), new[] { 0, 1, 1536 });
        var root = Root(corpus); var records = Scan(Capture(root, CancellationToken.None), root, 2, CancellationToken.None).ToArray();
        var stage = new StageStore(Path.Combine(checkRoot, "stage"));
        void Mark(string name) { results.Add(name); Console.WriteLine("OVERLAP_CHECK|" + name + "|PASS"); }
        void Expect(Action action, string expected)
        {
            try { action(); }
            catch (Exception error) when (error.Message.Contains(expected, StringComparison.Ordinal)) { return; }
            throw new InvalidOperationException("overlap_negative_not_rejected:" + expected);
        }

        var zero = records[0]; var attemptId = "check-" + zero.Guid;
        stage.Append(zero, new Provider.FileStarted(attemptId, zero.LogicalPath, zero.Guid!, "unity_yaml_v1", "check-v1"));
        Expect(() => stage.Validate(zero, true, CancellationToken.None), "overlap_stage_unsealed");
        Require(!File.Exists(stage.PathFor(zero) + ".complete.json"), "overlap_partial_marker_present");
        File.Delete(stage.PathFor(zero)); stage.Bytes = 0;
        Mark("unsealed_outcome_rejected");

        foreach (var record in records)
            IndexWorkerProcess.PreparationParserOverlapParse(record,
                Path.Combine(corpus.Root, record.LogicalPath.Replace('/', Path.DirectorySeparatorChar)),
                "check-" + record.Guid, null, stage, CancellationToken.None).GetAwaiter().GetResult();
        var zeroSeal = stage.Validate(zero, true, CancellationToken.None);
        Require(zeroSeal.FactCount == 0 && zeroSeal.BatchCount == 0 && stage.Sealed == 3, "overlap_zero_complete_missing");
        Mark("zero_fact_explicit_completion_and_real_codec");

        var positive = records.Single(r => r.LogicalPath.EndsWith(".mat", StringComparison.Ordinal));
        var path = stage.PathFor(positive); var original = File.ReadAllText(path);
        var lines = File.ReadAllLines(path);
        Require(lines.Length >= 3, "overlap_positive_batch_missing");
        // Tamper only this owned check copy; marker is intentionally left untouched.
        var start = (Provider.FileStarted)StageStore.Decode(lines[0]);
        var wrong = start with { AttemptId = "other-stream" };
        lines[0] = JsonSerializer.Serialize(new Envelope(nameof(Provider.FileStarted), JsonSerializer.SerializeToElement(wrong, Json)), Json);
        File.WriteAllLines(path, lines);
        Expect(() => stage.Validate(positive, true, CancellationToken.None), "overlap_stage_attempt_binding");
        File.WriteAllText(path, original);
        File.WriteAllLines(path, File.ReadAllLines(path).Where(line => StageStore.Decode(line) is not Provider.FactBatchProduced));
        Expect(() => stage.Validate(positive, true, CancellationToken.None), "overlap_stage_terminal_counts");
        File.WriteAllText(path, original);
        Require(stage.Validate(positive, true, CancellationToken.None).FactCount == 8, "overlap_material_reference_count");
        Mark("cross_stream_and_missing_batch_rejected");

        var duplicateCorpus = Generate(Path.Combine(Work, "duplicate-corpus"), new[] { 0, 1 });
        var duplicatePath = Path.Combine(duplicateCorpus.Root, Logical(1).Replace('/', Path.DirectorySeparatorChar)) + ".meta";
        File.WriteAllText(duplicatePath, "fileFormatVersion: 2\nguid: " + GuidFor(0) + "\n");
        var duplicateRoot = Root(duplicateCorpus); var duplicateInventory = Capture(duplicateRoot, CancellationToken.None);
        var duplicateRejected = false;
        try
        {
            _ = ReconcileManifestStore.Publish(paths, Path.Combine(checkRoot, "duplicate-manifest"),
                new(new string('a', 64), new[] { duplicateRoot.Scope }),
                Scan(duplicateInventory, duplicateRoot, 2, CancellationToken.None), IndexWorkerProcess.ManifestOptions);
        }
        catch (ProjectServiceContractException error) when (error.Code == "manifest_duplicate_guid") { duplicateRejected = true; }
        Require(duplicateRejected, "overlap_duplicate_guid_not_rejected");
        Mark("global_duplicate_guid_rejected");

        var driftRecord = records[1];
        var driftPath = Path.Combine(corpus.Root, driftRecord.LogicalPath.Replace('/', Path.DirectorySeparatorChar));
        File.AppendAllText(driftPath, "  m_Drift: 1\n");
        var driftRejected = false;
        try
        {
            IndexWorkerProcess.PreparationParserOverlapParse(driftRecord, driftPath, "drift-" + driftRecord.Guid,
                null, stage, CancellationToken.None).GetAwaiter().GetResult();
        }
        catch (IndexWorkerContractException error) when (error.Code == "manifest_source_drift") { driftRejected = true; }
        Require(driftRejected, "overlap_input_drift_not_rejected");
        Mark("prepared_input_drift_rejected");

        var cancelledStage = new StageStore(Path.Combine(checkRoot, "cancel-stage"));
        cancelledStage.Append(zero, new Provider.FileStarted("cancel-" + zero.Guid, zero.LogicalPath, zero.Guid!, "unity_yaml_v1", "check-v1"));
        cancelledStage.Append(zero, new Provider.FileCompleted("cancel-" + zero.Guid, zero.LogicalPath, 0, 0, 0));
        using (var cancellation = new CancellationTokenSource())
        {
            cancellation.Cancel();
            var rejected = false;
            try { cancelledStage.Complete(zero, zeroSeal.Identity, cancellation.Token); }
            catch (OperationCanceledException) { rejected = true; }
            Require(rejected && cancelledStage.Sealed == 0 && !File.Exists(cancelledStage.PathFor(zero) + ".complete.json"),
                "overlap_cancelled_outcome_sealed");
        }
        Expect(() => cancelledStage.Validate(zero, true, CancellationToken.None), "overlap_stage_marker_missing");
        Mark("cancelled_partial_not_admitted");

        // Import real complete outcomes and check independent references. The drifted input is not reread/imported.
        var importCorpus = corpus with { Inputs = corpus.Inputs.Where(i => i.Guid != driftRecord.Guid).ToArray() };
        var db = Path.Combine(checkRoot, "import.sqlite");
        using var task = ImportCheck(); task.GetAwaiter().GetResult();
        async Task ImportCheck()
        {
            await using var writer = new Aggregator.SingleWriterFactAggregator(db, Limits,
                coverageSchema: Aggregator.AggregatorDatabase.MetaCoverageSchema,
                storagePolicy: Aggregator.AggregatorStoragePolicy.FreshFullCandidateFast,
                consumerCollectionPolicy: Aggregator.AggregatorConsumerCollectionPolicy.FreshFullRebuild);
            await stage.Import(zero, writer, CancellationToken.None);
            await stage.Import(positive, writer, CancellationToken.None);
            await writer.PublishAsync(new Aggregator.CandidateCatalogCompleted(2, 0, 0, 0)
                { MetaCoverage = new(0, Array.Empty<string>(), false) });
            var result = await writer.CompleteAsync(); ValidateExpected(importCorpus, result.Database);
        }
        Require(results.Count == 6, "overlap_check_count");
        Write(Path.Combine(Evidence, "checks.json"), new { status = "PASS", expected_count = 6,
            completed = results, source_snapshot = SourceSnapshot, harness_hash = HarnessHash,
            production_hash = ProductionHash, real_inventory_prepare_provider_writer = true });
        Directory.Delete(corpus.Root, recursive: true); Directory.Delete(duplicateCorpus.Root, recursive: true);
    }
}
#endif
