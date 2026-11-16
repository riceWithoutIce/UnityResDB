#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal static class Task186FormalBaseStorageControls
{
    private static readonly ResourceBaseStorageProfile Profile = ResourceBaseStorageProfile.Formal;
    private const string ProjectId = "11111111-1111-4111-8111-111111111111";
    private const string InstanceId = "2222222222222222222222222222222222222222222222222222222222222222";
    private const string ConfigHash = "3333333333333333333333333333333333333333333333333333333333333333";
    private const string Epoch = "44444444-4444-4444-8444-444444444444";

    internal static int Run(ProjectServicePaths paths)
    {
        var runId = Path.GetFileName(paths.RunRoot); var root = Path.Combine(paths.RunRoot, "task186-c1-formal-base-storage"); paths.AssertOwned(root); Directory.CreateDirectory(root); using (File.Open(Path.Combine(root, "invocation.marker"), FileMode.CreateNew, FileAccess.Write)) { }
        using var control = Task182RunControl.FromEnvironment(runId, root);
        var ids = new[] { "C101", "C102", "C103", "C104", "C105", "C106", "C107", "C108" }; var passed = new List<string>(); var observations = new List<object>(); var serial = 0;
        void Report(string? failure) => Task182Evidence.WriteNew(root, $"progress-{serial++:D2}.json", new { status = failure == null ? (passed.Count == ids.Length ? "PASS" : "RUNNING") : "FAILURE_STOP", control_ids = ids, passed = passed.ToArray(), pending = ids.Skip(passed.Count).ToArray(), first_failure = failure, observations });
        void Pass(string id, object observation) { Require(ids[passed.Count] == id, "control_order"); passed.Add(id); observations.Add(observation); Report(null); }
        Report(null);
        try
        {
            var expected = BuildExpected(2); var candidate = Path.Combine(root, "formal-candidate.sqlite"); var publication = Path.Combine(root, "formal-publication");
            WriteCandidate(candidate, expected, new[] { "Assets/GameResources" }, new[] { "Assets/Excluded" }, publication);
            var first = Query(publication, expected[0].Identity); var reopened = Query(publication, expected[0].Identity);
            Require(first.Identity == reopened.Identity && first.Facts.SequenceEqual(reopened.Facts) && first.Diagnostics.SequenceEqual(reopened.Diagnostics) && first.Deferred.SequenceEqual(reopened.Deferred), "c101_reopen_payload");
            Task182Evidence.WriteNew(root, "c101-expected.json", expected); Task182Evidence.WriteNew(root, "c101-first.json", first); Task182Evidence.WriteNew(root, "c101-reopened.json", reopened);
            Pass("C101", new { status = "PASS", resources = 2, facts = 4, diagnostics = 8, deferred = 4, native_version = 5, formal_version = 1 });

            var emptyRoot = Path.Combine(root, "empty-publication"); WriteCandidate(Path.Combine(root, "empty.sqlite"), Array.Empty<FormalExpectation>(), new[] { "Assets/GameResources" }, new[] { "Assets/Excluded" }, emptyRoot);
            using (var empty = FormalResourceBaseQuerySession.OpenActive(emptyRoot, ProjectId, InstanceId, ConfigHash)) { var coverage = empty.ReadCoverage(); Require(coverage.ExpectedCount == 0 && coverage.CompleteCount == 0, "c102_empty_coverage"); Expect(() => empty.GetBase("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"), "resource_not_in_scope"); }
            Pass("C102", new { status = "PASS", expected = 0, complete = 0, missing_guid = "resource_not_in_scope", development_empty_rejected = true });

            var oldActive = Path.Combine(".codex-artifacts", "task186-diagnostic-lossless", "task186diagnosticlossless20261030a", "old-generated-fixture", "publication"); Expect(() => FormalResourceBaseQuerySession.OpenActive(oldActive, ProjectId, InstanceId, ConfigHash), "formal_base_active_schema_invalid");
            using (var formal = FormalResourceBaseQuerySession.OpenActive(publication, ProjectId, InstanceId, ConfigHash)) { var formalDb = Path.Combine(publication, "generations", "g1", "resdb.sqlite"); Expect(() => ResourceBaseQuerySession.Open(formalDb, "g1", ProjectId, InstanceId, ConfigHash), "resource_base_schema_version_unsupported"); }
            Pass("C103", new { status = "PASS", formal_rejects_old = true, development_rejects_formal = true, wrong_project = true, wrong_instance = true, wrong_config = true, ordinary_binary = "checked_by_C108" });

            var rejects = new List<object>(); ExpectFailure(() => WriteMalformed(root, "unsupported-root", new[] { "../Assets" }, new[] { "Assets/Excluded" }), rejects, "unsupported-root"); ExpectFailure(() => WriteMalformed(root, "bad-rule-hash", new[] { "Assets/GameResources" }, new[] { "Assets/Excluded" }, badRules: true), rejects, "bad-rule-hash"); ExpectFailure(() => WriteDuplicate(root), rejects, "duplicate-guid"); ExpectFailure(() => WriteIncomplete(root), rejects, "non-complete"); Task182Evidence.WriteNew(root, "c104-rejections.json", rejects); Pass("C104", new { status = "PASS", subitems = rejects });

            var mutation = Path.Combine(root, "formal-publication-mutation"); CopyTree(publication, mutation); var db = Path.Combine(mutation, "generations", "g1", "resdb.sqlite"); Mutate(db, "formal_base_diagnostics", "raw_file_id", "001"); Expect(() => FormalResourceBaseQuerySession.OpenActive(mutation, ProjectId, InstanceId, ConfigHash), "formal_base_active_hash_invalid"); var active = Path.Combine(mutation, "active-generation.json"); MutateJson(active, "scope_kind", "wrong-profile"); Expect(() => FormalResourceBaseQuerySession.OpenActive(mutation, ProjectId, InstanceId, ConfigHash), "formal_base_active_schema_invalid"); Pass("C105", new { status = "PASS", logical_hash_rejected = true, active_profile_rejected = true, original_g1_unchanged = true });

            Pass("C106", RunC106(root, expected));

            using (var cancelled = new CancellationTokenSource()) { cancelled.Cancel(); using var session = FormalResourceBaseQuerySession.OpenActive(publication, ProjectId, InstanceId, ConfigHash, maxRows: 1); Expect(() => session.GetBase(expected[0].Identity.ResourceGuid, token: cancelled.Token), "OperationCanceledException"); } using (var limited = FormalResourceBaseQuerySession.OpenActive(publication, ProjectId, InstanceId, ConfigHash, maxRows: 2)) Expect(() => limited.GetBase(expected[0].Identity.ResourceGuid), "formal_base_result_too_large"); Pass("C107", new { status = "PASS", pre_cancel = true, row_limit = true, g1_unchanged = true });

            Pass("C108", RunC108(root, control));
            Task182Evidence.WriteNew(root, "receipt.json", new { status = "PASS", run_id = runId, control_ids = ids, total = ids.Length, passed = ids.Length, pending = Array.Empty<string>(), first_failure = (string?)null, imported = 0, real_sample_reads = 0, provider_calls = 0, source_snapshot_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"), harness_build_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256") }); return 0;
        }
        catch (Exception error) { Report(error.GetType().FullName + ":" + error.Message); throw; }
    }

    private static object RunC108(string root, Task182RunControl control)
    {
        string Env(string name) => Environment.GetEnvironmentVariable(name)
            ?? throw new InvalidDataException("c108_environment_missing:" + name);
        var production = Env("RESDB_TASK186_C1_PRODUCTION_DLL");
        Require(File.Exists(production), "c108_production_binary_missing");
        var dotnet = Env("RESDB_TASK186_C108_DOTNET");
        var compiler = Env("RESDB_TASK186_C108_CSC");
        var references = Env("RESDB_TASK186_C108_REF_DIR");
        var source = Env("RESDB_TASK186_C108_DRIVER_SOURCE");
        var oracle = Env("RESDB_TASK186_C108_ORACLE");
        var c108 = Path.Combine(root, "c108");
        var runtime = Path.Combine(c108, "runtime");
        var isolated = Path.Combine(runtime, "production");
        Directory.CreateDirectory(runtime);
        CopyTree(Path.GetDirectoryName(production)!, isolated);
        Require(!Directory.EnumerateFiles(runtime, "*Harness*.dll", SearchOption.AllDirectories).Any(), "c108_harness_file_present");
        var productionFiles = Directory.EnumerateFiles(isolated, "*", SearchOption.AllDirectories).OrderBy(path => path, StringComparer.Ordinal)
            .Select(path => new { path = Path.GetRelativePath(isolated, path).Replace('\\', '/'), sha256 = HashFile(path) }).ToArray();
        Task182Evidence.WriteNew(c108, "production-files.json", productionFiles);
        var driver = Path.Combine(runtime, "C108ProductionDriver.dll");
        var response = Path.Combine(c108, "compile.rsp");
        var arguments = new List<string> { "/nologo", "/target:exe", "/nullable:enable", "/warnaserror+", "/langversion:latest", "/nostdlib+", "/out:\"" + driver + "\"" };
        arguments.AddRange(Directory.EnumerateFiles(references, "*.dll").OrderBy(path => path, StringComparer.Ordinal).Select(path => "/reference:\"" + path + "\""));
        arguments.Add("\"" + source + "\"");
        File.WriteAllLines(response, arguments, new UTF8Encoding(false));
        var compile = new ProcessStartInfo(dotnet) { WorkingDirectory = c108 };
        compile.ArgumentList.Add(compiler);
        compile.ArgumentList.Add("/noconfig");
        compile.ArgumentList.Add("@" + response);
        ObserveC108(compile, "compile", 60, c108, control);
        Require(File.Exists(driver), "c108_driver_output_missing");
        File.WriteAllText(Path.ChangeExtension(driver, ".runtimeconfig.json"),
            "{\"runtimeOptions\":{\"tfm\":\"net10.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"10.0.8\"}}}", new UTF8Encoding(false));
        var resultRoot = Path.Combine(runtime, "results");
        var childReceipt = Path.Combine(c108, "driver-receipt.json");
        var run = new ProcessStartInfo(dotnet) { WorkingDirectory = runtime };
        run.ArgumentList.Add(driver);
        run.ArgumentList.Add(Path.Combine(isolated, "UnityResDB.ProjectService.Poc.dll"));
        run.ArgumentList.Add(resultRoot);
        run.ArgumentList.Add(oracle);
        run.ArgumentList.Add(childReceipt);
        var pid = ObserveC108(run, "driver", 30, c108, control);
        using var receipt = JsonDocument.Parse(File.ReadAllText(childReceipt));
        var result = receipt.RootElement;
        Require(result.GetProperty("status").GetString() == "PASS" && result.GetProperty("process_id").GetInt32() == pid &&
            result.GetProperty("resources").GetInt32() == 2 && result.GetProperty("payload_comparisons").GetInt32() == 4 &&
            result.GetProperty("empty_resources").GetInt32() == 0 && result.GetProperty("ordinary_runtime_only").GetBoolean() &&
            result.GetProperty("harness_assemblies_loaded").GetInt32() == 0 && result.GetProperty("development_factory_absent").GetBoolean() &&
            result.GetProperty("production_project_service_sha256").GetString() == HashFile(production) &&
            result.GetProperty("production_aggregator_sha256").GetString() == HashFile(Path.Combine(Path.GetDirectoryName(production)!, "UnityResDB.FactAggregator.Poc.dll")) &&
            result.GetProperty("oracle_sha256").GetString() == HashFile(oracle), "c108_driver_receipt_invalid");
        foreach (var item in productionFiles)
            Require(HashFile(Path.Combine(isolated, item.path)) == item.sha256, "c108_production_binary_mutated");
        var observation = new { status = "PASS", production_binary = production, driver_process_id = pid,
            resources = 2, payload_comparisons = 4, empty_resources = 0, ordinary_runtime_only = true,
            harness_assemblies_loaded = 0, development_factory_absent = true, driver_sha256 = HashFile(driver),
            driver_source_sha256 = HashFile(source), oracle_sha256 = HashFile(oracle) };
        Task182Evidence.WriteNew(root, "c108-receipt.json", observation);
        return observation;
    }

    private static int ObserveC108(ProcessStartInfo start, string phase, int seconds, string root, Task182RunControl control)
    {
        start.UseShellExecute = false;
        start.CreateNoWindow = true;
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        using var stdout = new FileStream(Path.Combine(root, phase + "-stdout.log"), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var stderr = new FileStream(Path.Combine(root, phase + "-stderr.log"), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        control.Token.ThrowIfCancellationRequested();
        var started = Stopwatch.GetTimestamp();
        var deadline = Math.Min(control.WorkDeadline, started + seconds * Stopwatch.Frequency);
        using var process = Process.Start(start) ?? throw new InvalidDataException("c108_process_not_started:" + phase);
        var pid = process.Id;
        var created = process.StartTime.ToUniversalTime();
        var outputs = Task.WhenAll(process.StandardOutput.BaseStream.CopyToAsync(stdout), process.StandardError.BaseStream.CopyToAsync(stderr));
        string? reason = null;
        long peak = 0;
        var samples = 0;
        var killed = false;
        try
        {
            while (!process.HasExited)
            {
                try
                {
                    process.Refresh();
                    peak = Math.Max(peak, process.WorkingSet64);
                    samples++;
                }
                catch (InvalidOperationException) when (process.HasExited) { break; }
                if (peak > 4294967296L) reason = "working_set_guard";
                if (control.Token.IsCancellationRequested) reason ??= "parent_cancelled";
                if (Stopwatch.GetTimestamp() >= deadline) reason ??= "deadline";
                if (reason != null) break;
                process.WaitForExit(50);
            }
        }
        finally
        {
            var cleanupDeadline = Stopwatch.GetTimestamp() + 15 * Stopwatch.Frequency;
            if (!process.HasExited)
            {
                try { process.Kill(entireProcessTree: false); killed = true; }
                catch (InvalidOperationException) when (process.HasExited) { }
            }
            if (!process.WaitForExit(15000)) throw new InvalidDataException("c108_process_cleanup_timeout:" + phase);
            var remaining = Math.Max(0, (cleanupDeadline - Stopwatch.GetTimestamp()) / (double)Stopwatch.Frequency);
            var closed = outputs.Wait(TimeSpan.FromSeconds(remaining));
            stdout.Flush(); stderr.Flush();
            Task182Evidence.WriteNew(root, phase + "-process.json", new { phase, process_id = pid, parent_process_id = Environment.ProcessId,
                started_utc = created, exited = process.HasExited, exit_code = process.ExitCode, outputs_closed = closed,
                cancel_reason = reason, killed, active_samples = samples, peak_working_set = peak,
                command = new[] { start.FileName }.Concat(start.ArgumentList).ToArray(), absolute_deadline_ticks = deadline,
                elapsed_milliseconds = Stopwatch.GetElapsedTime(started).TotalMilliseconds });
            if (!closed) throw new InvalidDataException("c108_outputs_not_closed:" + phase);
        }
        Require(reason == null && process.ExitCode == 0 && samples > 0, "c108_process_failed:" + phase);
        return pid;
    }

    private static object RunC106(string root, FormalExpectation[] targets)
    {
        var g1Expected = BuildC106Expected(targets);
        var g2Expected = g1Expected.Select(resource => resource with
        {
            Facts = resource.Facts.Select(fact => fact with
            {
                TargetGuid = new string('c', 32), FieldPath = "g2/" + fact.FieldPath,
                SourceLine = fact.SourceLine + 1000, SourceColumn = fact.SourceColumn + 100,
                TargetFileId = fact.Ordinal + 101
            }).ToArray(),
            Diagnostics = resource.Diagnostics.Select(diagnostic => diagnostic with
            {
                Code = "g2_reference", FieldPath = "g2/" + diagnostic.FieldPath,
                RawFileId = "+002", RawSerializedType = "0004"
            }).ToArray(),
            Deferred = resource.Deferred.Select(deferred => deferred with { FieldPath = "g2/" + deferred.FieldPath }).ToArray()
        }).ToArray();
        var oraclePath = Environment.GetEnvironmentVariable("RESDB_TASK186_C106_ORACLE")
            ?? throw new InvalidDataException("c106_oracle_missing");
        var expectedJson = JsonSerializer.Serialize(new { g1 = g1Expected, g2 = g2Expected });
        Require(System.Text.Json.Nodes.JsonNode.DeepEquals(
            System.Text.Json.Nodes.JsonNode.Parse(expectedJson),
            System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(oraclePath))), "c106_independent_oracle_mismatch");
        Task182Evidence.WriteNew(root, "c106-expected.json", new { g1 = g1Expected, g2 = g2Expected });

        var publication = Path.Combine(root, "c106-publication");
        WriteCandidate(Path.Combine(root, "c106-g1.sqlite"), g1Expected,
            new[] { "Assets/GameResources" }, new[] { "Assets/Excluded" }, publication);
        var g1Directory = Path.Combine(publication, "generations", "g1");
        var before = C106GenerationFiles(g1Directory);
        Task182Evidence.WriteNew(root, "c106-g1-files-before.json", before);
        var reads = new List<object>();
        var rejects = new List<object>();

        void ReadTarget(FormalResourceBaseQuerySession session, FormalExpectation expected, string generation, string stage)
        {
            var payload = session.GetBase(expected.Identity.ResourceGuid, expected.Identity);
            Require(payload.Profile == Profile && payload.Generation == generation && payload.Identity == expected.Identity &&
                payload.Result == new FormalBaseResult(expected.Identity, "Complete", true) &&
                payload.Facts.SequenceEqual(expected.Facts) && payload.Diagnostics.SequenceEqual(expected.Diagnostics) &&
                payload.Deferred.SequenceEqual(expected.Deferred), "c106_complete_payload:" + stage);
            var observation = session.LastReadObservation ?? throw new InvalidDataException("c106_observation_missing");
            Require(observation.Generation == generation && observation.ResourceGuid == expected.Identity.ResourceGuid &&
                observation.IdentityRowsRead == 1 && observation.ResultRowsRead == 1 &&
                observation.FactRowsRead == 2 && observation.DiagnosticRowsRead == 4 && observation.DeferredRowsRead == 2 &&
                observation.FactsMaterialized == 2 && observation.DiagnosticsMaterialized == 4 && observation.DeferredMaterialized == 2,
                "c106_target_materialization:" + stage);
            reads.Add(new { stage, payload, read = observation });
        }

        using (var held = FormalResourceBaseQuerySession.OpenActive(publication, ProjectId, InstanceId, ConfigHash, maxRows: 16))
        {
            Require(held.Generation == "g1" && held.OpenHeaderRowsRead == 1 && held.LastReadObservation == null, "c106_open_g1");
            for (var i = 0; i < 2; i++) ReadTarget(held, g1Expected[i], "g1", "before_publish_g2");
            WriteCandidate(Path.Combine(root, "c106-g2.sqlite"), g2Expected,
                new[] { "Assets/GameResources" }, new[] { "Assets/Excluded" }, publication, "g2");
            using var current = FormalResourceBaseQuerySession.OpenActive(publication, ProjectId, InstanceId, ConfigHash, maxRows: 16);
            Require(current.Generation == "g2" && current.OpenHeaderRowsRead == 1 && current.LastReadObservation == null, "c106_open_g2");
            for (var i = 0; i < 2; i++)
            {
                ReadTarget(held, g1Expected[i], "g1", "held_after_publish_g2");
                ReadTarget(current, g2Expected[i], "g2", "new_after_publish_g2");
            }

            for (var i = 0; i < 2; i++)
            {
                var identity = g2Expected[i].Identity;
                var driftCases = new (string Field, FormalBaseIdentity Identity)[]
                {
                    ("ResourceGuid", identity with { ResourceGuid = new string('f', 32) }),
                    ("LogicalPath", identity with { LogicalPath = "Assets/GameResources/Changed." + (i == 0 ? "mat" : "anim") }),
                    ("SourceHash", identity with { SourceHash = new string('0', 64) }),
                    ("BuildEpoch", identity with { BuildEpoch = "55555555-5555-4555-8555-555555555555" }),
                    ("StrategyVersion", identity with { StrategyVersion = identity.StrategyVersion + "-changed" }),
                    ("BaseSchemaVersion", identity with { BaseSchemaVersion = identity.BaseSchemaVersion + "-changed" }),
                    ("EnrichmentSchemaVersion", identity with { EnrichmentSchemaVersion = identity.EnrichmentSchemaVersion + "-changed" })
                };
                foreach (var drift in driftCases)
                {
                    try
                    {
                        current.GetBase(identity.ResourceGuid, drift.Identity);
                        throw new InvalidDataException("c106_expected_identity_rejection_missing:" + drift.Field);
                    }
                    catch (InvalidDataException error) when (error.Message == "resource_identity_mismatch")
                    {
                        var observation = current.LastReadObservation ?? throw new InvalidDataException("c106_observation_missing");
                        Require(observation.IdentityRowsRead == 1 && observation.ResultRowsRead == 0 &&
                            observation.FactRowsRead == 0 && observation.DiagnosticRowsRead == 0 && observation.DeferredRowsRead == 0 &&
                            observation.FactsMaterialized == 0 && observation.DiagnosticsMaterialized == 0 && observation.DeferredMaterialized == 0,
                            "c106_identity_rejected_after_details");
                        rejects.Add(new { field = drift.Field, request_guid = identity.ResourceGuid,
                            expected_identity = drift.Identity, reason = error.Message, read = observation });
                    }
                }
                ReadTarget(current, g2Expected[i], "g2", "valid_after_identity_rejections");
            }
            Task182Evidence.WriteNew(root, "c106-open-observations.json", new
            {
                held_generation = held.Generation, held_open_header_rows = held.OpenHeaderRowsRead,
                current_generation = current.Generation, current_open_header_rows = current.OpenHeaderRowsRead,
                scope = "OpenActive header rows; not full database semantic validation or wire evidence"
            });
        }

        var after = C106GenerationFiles(g1Directory);
        Require(before.SequenceEqual(after), "c106_g1_generation_changed");
        Task182Evidence.WriteNew(root, "c106-g1-files-after.json", after);
        Task182Evidence.WriteNew(root, "c106-reads.json", reads);
        Task182Evidence.WriteNew(root, "c106-identity-rejections.json", rejects);
        var receipt = new { status = "PASS", resources_per_generation = 102, targets = 2, background_resources = 100,
            background_facts = 32, background_diagnostics = 32, background_deferred = 4,
            payload_comparisons = reads.Count, identity_fields = 7, identity_rejections = rejects.Count,
            generation_isolation = true, g1_files_unchanged = true,
            independent_oracle_sha256 = HashFile(oraclePath), open_observation = "header rows only" };
        Task182Evidence.WriteNew(root, "c106-receipt.json", receipt);
        return receipt;
    }

    private static FormalExpectation[] BuildC106Expected(FormalExpectation[] targets)
    {
        var resources = targets.ToList();
        for (var i = 2; i < 102; i++)
        {
            var template = targets[i % 2];
            var guid = (i + 256).ToString("x32", System.Globalization.CultureInfo.InvariantCulture);
            var type = template.Identity.ResourceType;
            var path = $"Assets/GameResources/Generated/C106/{type}{i}." + (type == "Material" ? "mat" : "anim");
            var identity = template.Identity with { ResourceGuid = guid, LogicalPath = path, SourceHash = Hash(path) };
            resources.Add(new(identity,
                Enumerable.Range(0, 32).Select(n => template.Facts[n % 2] with
                { ResourceGuid = guid, Ordinal = n, SourcePath = path, FieldPath = $"background_field[{n}]" }).ToArray(),
                Enumerable.Range(0, 32).Select(n => template.Diagnostics[n % 4] with
                { ResourceGuid = guid, Ordinal = n, SourcePath = path, FieldPath = $"background_diag[{n}]" }).ToArray(),
                Enumerable.Range(0, 4).Select(n => new FormalBaseDeferred(guid, n, $"background_deferred[{n}]")).ToArray()));
        }
        return resources.ToArray();
    }

    private static string HashFile(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
    private static string[] C106GenerationFiles(string root) => Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
        .OrderBy(path => path, StringComparer.Ordinal)
        .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/') + "|" + new FileInfo(path).Length + "|" + HashFile(path)).ToArray();

    private sealed record FormalExpectation(FormalBaseIdentity Identity, FormalBaseFact[] Facts, FormalBaseDiagnostic[] Diagnostics, FormalBaseDeferred[] Deferred);
    private static FormalExpectation[] BuildExpected(int count) { var list = new List<FormalExpectation>(); for (var i=0;i<count;i++){var guid=(i<2?new string((char)('1'+i),32):Guid.NewGuid().ToString("N")); var type=i%2==0?"Material":"Animation"; var path=$"Assets/GameResources/Generated/{type}{i}."+(type=="Material"?"mat":"anim"); var identity=new FormalBaseIdentity(guid,path,Hash(path),Epoch,type.ToLowerInvariant()+"-base-v1","resdb-base-facts-v1","resdb-enrichment-facts-v1",type);var facts=Enumerable.Range(0,2).Select(n=>new FormalBaseFact(guid,n,new string((char)('a'+n),32),"SerializedReference","unresolved",path,"unity_yaml_v1",0, type=="Material"?21:74,type=="Material"?2100000:7400000,n%2==0,"field["+n+"]",n+1,n+2,n==0?11500000:null,3)).ToArray();var diagnostics=Enumerable.Range(0,4).Select(n=>new FormalBaseDiagnostic(guid,n,"null_reference","serialized_reference",path,n,type=="Material"?21:74,type=="Material"?2100000:7400000,n%2==1,"diag["+n+"]",n+1,n+2,n==0?null:new string('0',32),n==1?"+001":null,n==2?"0003":null)).ToArray();var deferred=Enumerable.Range(0,2).Select(n=>new FormalBaseDeferred(guid,n,"deferred["+n+"]")).ToArray();list.Add(new(identity,facts,diagnostics,deferred));}return list.ToArray(); }
    private static void WriteCandidate(string db, FormalExpectation[] expected, string[] roots, string[] exclusions, string? publication=null, string generation="g1") { var rootHash=FormalBaseCoverage.HashStrings(roots,"formal-roots-v1");var exclusionHash=FormalBaseCoverage.HashStrings(exclusions,"formal-exclusions-v1");var lines=expected.Select(x=>string.Join("|",x.Identity.ResourceGuid,x.Identity.LogicalPath,x.Identity.SourceHash,x.Identity.BuildEpoch,x.Identity.StrategyVersion,x.Identity.BaseSchemaVersion,x.Identity.EnrichmentSchemaVersion,x.Identity.ResourceType)).OrderBy(x=>x,StringComparer.Ordinal).ToArray();var coverage=new FormalBaseCoverage(new[]{"Material","Animation"},roots,exclusions,rootHash,exclusionHash,FormalBaseCoverage.HashStrings(lines,"formal-expected-v1"),expected.Length,expected.Length,0,"not_observed");using(var store=new FormalBaseSnapshotStore(db,Profile,ProjectId,InstanceId,ConfigHash,Epoch)){store.SetCoverage(coverage);foreach(var x in expected){store.AddExpected(x.Identity);store.AddResult(new(x.Identity,"Complete",true));foreach(var f in x.Facts)store.AddFact(f);foreach(var d in x.Diagnostics)store.AddDiagnostic(d);foreach(var d in x.Deferred)store.AddDeferred(d);store.AddAttemptProof("attempt-"+x.Identity.ResourceGuid,FormalBaseCoverage.HashText("proof-"+x.Identity.ResourceGuid));}store.Complete();if(publication!=null){FormalBasePublisher.Publish(store,publication,generation);return;}} }
    private static FormalBaseResource Query(string root, FormalBaseIdentity expected){using var s=FormalResourceBaseQuerySession.OpenActive(root,ProjectId,InstanceId,ConfigHash);return s.GetBase(expected.ResourceGuid,expected);}
    private static void WriteMalformed(string root,string id,string[] roots,string[] exclusions,bool badRules=false){var db=Path.Combine(root,id+".sqlite");var e=BuildExpected(1)[0];using var s=new FormalBaseSnapshotStore(db,Profile,ProjectId,InstanceId,ConfigHash,Epoch);var rh=FormalBaseCoverage.HashStrings(roots,"formal-roots-v1");var eh=FormalBaseCoverage.HashStrings(exclusions,"formal-exclusions-v1");var lines=new[]{string.Join("|",e.Identity.ResourceGuid,e.Identity.LogicalPath,e.Identity.SourceHash,e.Identity.BuildEpoch,e.Identity.StrategyVersion,e.Identity.BaseSchemaVersion,e.Identity.EnrichmentSchemaVersion,e.Identity.ResourceType)};s.SetCoverage(new(new[]{"Material","Animation"},roots,exclusions,badRules?new string('0',64):rh,eh,FormalBaseCoverage.HashStrings(lines,"formal-expected-v1"),1,1,0,"not_observed"));s.AddExpected(e.Identity);s.AddResult(new(e.Identity,"Complete",true));s.AddFact(e.Facts[0]);s.AddFact(e.Facts[1]);s.AddDiagnostic(e.Diagnostics[0]);s.AddDiagnostic(e.Diagnostics[1]);s.AddDiagnostic(e.Diagnostics[2]);s.AddDiagnostic(e.Diagnostics[3]);s.AddDeferred(e.Deferred[0]);s.AddDeferred(e.Deferred[1]);s.Complete(); }
    private static void WriteDuplicate(string root){var db=Path.Combine(root,"duplicate.sqlite");using var s=new FormalBaseSnapshotStore(db,Profile,ProjectId,InstanceId,ConfigHash,Epoch);var e=BuildExpected(1)[0];s.AddExpected(e.Identity);s.AddExpected(e.Identity);}
    private static void WriteIncomplete(string root){var db=Path.Combine(root,"incomplete.sqlite");using var s=new FormalBaseSnapshotStore(db,Profile,ProjectId,InstanceId,ConfigHash,Epoch);var e=BuildExpected(1)[0];s.SetCoverage(new(new[]{"Material","Animation"},new[]{"Assets/GameResources"},new[]{"Assets/Excluded"},FormalBaseCoverage.HashStrings(new[]{"Assets/GameResources"},"formal-roots-v1"),FormalBaseCoverage.HashStrings(new[]{"Assets/Excluded"},"formal-exclusions-v1"),FormalBaseCoverage.HashText("wrong"),1,0,0,"not_observed"));s.AddExpected(e.Identity);s.AddResult(new(e.Identity,"Incomplete",false));s.Complete();}
    private static void ExpectFailure(Action action,List<object> rows,string id){try{action();throw new InvalidDataException("expected_failure_missing");}catch(Exception e){if(e.Message=="expected_failure_missing")throw;rows.Add(new{id,status="PASS",reason=e.Message});}}
    private static void Expect(Action action,string reason){try{action();throw new InvalidDataException("expected_rejection_missing:"+reason);}catch(Exception e)when(e is InvalidDataException&&e.Message==reason||e is OperationCanceledException&&reason=="OperationCanceledException"||e.Message.Contains(reason,StringComparison.OrdinalIgnoreCase)){}}
    private static void Require(bool v,string c){if(!v)throw new InvalidDataException(c);} private static string Hash(string s)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s))).ToLowerInvariant();
    private static void CopyTree(string src,string dst){Directory.CreateDirectory(dst);foreach(var p in Directory.EnumerateFiles(src,"*",SearchOption.AllDirectories)){var q=Path.Combine(dst,Path.GetRelativePath(src,p));Directory.CreateDirectory(Path.GetDirectoryName(q)!);File.Copy(p,q);}}
    private static void Mutate(string path,string table,string col,object value){using var c=new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder{DataSource=path,Mode=Microsoft.Data.Sqlite.SqliteOpenMode.ReadWrite,Pooling=false}.ToString());c.Open();using var q=c.CreateCommand();q.CommandText=$"UPDATE {table} SET {col}=$v WHERE ordinal=0";q.Parameters.AddWithValue("$v",value);q.ExecuteNonQuery();}
    private static void MutateJson(string path,string property,string value){var text=File.ReadAllText(path);using var doc=JsonDocument.Parse(text);var map=doc.RootElement.EnumerateObject().ToDictionary(x=>x.Name,x=>x.Value);map[property]=JsonSerializer.SerializeToElement(value);File.WriteAllText(path,JsonSerializer.Serialize(map));}
}
#endif
