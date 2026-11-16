#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using P = Rice.UnityResDB.UnityYamlProvider;
using S = Rice.UnityResDB.ProjectService.Task182SealedAnimationComparison;

namespace Rice.UnityResDB.ProjectService;

internal static class Task182HarnessContractTests
{
    private const string SourceGuid = "0123456789abcdef0123456789abcdef";
    private const string TargetGuid = "fedcba9876543210fedcba9876543210";
    private const string Prefix = "document[0]/object[74:74000000]/AnimationClip.";
    private sealed record Row(string Id, Func<Observation> Action);
    private sealed record Observation(object Input, object Actual, string Expected, bool Passed, int DefaultCalls = 0, int CandidateCalls = 0, int ProcessLaunches = 0);
    private sealed record Detail(string CaseId, Observation? Observation, string? Error);
    private static readonly P.UnityYamlResourceStrategyIdentity Identity = new(SourceGuid, new string('a', 64),
        "123e4567-e89b-42d3-a456-426614174000", "animation-base-v1", "resdb-base-facts-v1", "resdb-enrichment-facts-v1");
    private static readonly S.DeferredExpectation Expected = new(Identity, new[] { Prefix + "m_PositionCurves[0].curve.m_Curve", Prefix + "m_ScaleCurves[0].curve.m_Curve" });

    internal static S.Execution Fixture(bool candidate = true)
    {
        var facts = new[] { Fact("AnimationClip.first", 5), Fact("AnimationClip.second", 6) };
        var diagnostics = new[] { new P.ReferenceDiagnostic("null_reference", P.ReferenceRelation.SerializedReference,
            S.LogicalPath, new(0, 74, 74000000, false), "AnimationClip.empty", 7, 5, null, "0", null) };
        var messages = Messages(facts);
        return new(new(true, null, null, null, 3, 2, 1, 0, 0), messages, diagnostics,
            new(P.UnityYamlBaseStatus.Complete, "complete", Identity, facts,
                candidate ? new(Identity, Expected.OrderedPaths) : new(Identity, new[] { "resource-specific detailed semantics" }), true, false), facts);
    }
    private static P.NormalizedReferenceFact Fact(string path, int line) => new(SourceGuid, TargetGuid, P.ReferenceRelation.SerializedReference,
        new(S.LogicalPath, new(0, 74, 74000000, false), path, line, 5, 1, 3, "unity_yaml_v1"));
    private static P.ProviderFileMessage[] Messages(IReadOnlyList<P.NormalizedReferenceFact> facts)
    {
        var messages = new List<P.ProviderFileMessage>();
        var attempt = new P.ProviderFileAttempt("fixture", S.LogicalPath, SourceGuid, "unity_yaml_v1", S.Limits, messages.Add);
        foreach (var fact in facts) attempt.WriteFact(fact); attempt.Complete(); return messages.ToArray();
    }
    private static S.Execution WithFacts(S.Execution value, P.NormalizedReferenceFact[] facts) => value with {
        Messages = Messages(facts), Base = value.Base with { Facts = facts }, ObservedFacts = facts };
    private static S.Execution Failed(P.UnityYamlBaseStatus status = P.UnityYamlBaseStatus.Invalid) => Fixture() with {
        Provider = Fixture().Provider with { Success = false, FailureCode = "controlled_failure" },
        Messages = new P.ProviderFileMessage[] { new P.FileStarted("fixture", S.LogicalPath, SourceGuid, "unity_yaml_v1", P.UnityYamlExtensionRegistry.RegistryVersion),
            new P.FileFailed("fixture", S.LogicalPath, "controlled_failure", "controlled_failure", false, 0, 0) },
        Base = Fixture().Base with { Status = status, Reason = "controlled_failure", Facts = Array.Empty<P.NormalizedReferenceFact>(), DeferredSemantics = null, CanCommit = false }
    };

    public static int Run(ProjectServicePaths paths)
    {
        var runId = Path.GetFileName(paths.RunRoot); var root = Path.Combine(paths.RunRoot, "task182");
        paths.AssertOwned(root); Directory.CreateDirectory(root);
        var rows = Plan(paths); var details = new List<Detail>();
        if (rows.Count != 50 || rows.Select(x => x.Id).Distinct().Count() != 50) throw new InvalidOperationException("task182_frozen_plan");
        var mode = Environment.GetEnvironmentVariable("RESDB_TASK182_MODE");
        if (mode is not ("DEVELOPMENT" or "FORMAL")) throw new InvalidOperationException("task182_explicit_mode_required");
        var manifest = new { schema = "task182-controls-plan-v2", run_id = runId, mode, controls = rows.Select(x => x.Id),
            planned_controls = 50, planned_owned_helpers = 9, provider_calls = 0, sealed_samples_read = 0, imported = 0,
            source_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256"),
            follow_up = "C3.09 mutates attempt ID only; independent path rejection not proved" };
        Task182Evidence.WriteNew(root, "plan.json", manifest);
        using var parent = Task182RunControl.FromEnvironment(runId, root);
        var failed = false;
        foreach (var row in rows)
        {
            if (parent.IsCancellationRequested) { failed = true; break; }
            Observation? result = null; string? error = null;
            try { result = row.Action(); } catch (Exception exception) { error = exception.ToString(); }
            var detail = new Detail(row.Id, result, error); details.Add(detail);
            Task182Evidence.WriteNew(root, row.Id + ".raw.json", new { input_sha256 = result == null ? null : Hash(JsonSerializer.Serialize(result.Input)), detail });
            Console.WriteLine("TASK182_CONTROL|" + row.Id + "|" + (error == null && result?.Passed == true ? "passed" : "failed"));
            if (error != null || result?.Passed != true) { failed = true; break; }
        }
        var observations = details.Select(x => x.Observation).OfType<Observation>().ToArray();
        Task182Evidence.WriteNew(root, "detail.json", new { manifest, details });
        Task182Evidence.WriteNew(root, "receipt.json", new { schema = "task182-controls-receipt-v2", run_id = runId, mode,
            status = failed ? "FAILURE_STOP" : mode == "DEVELOPMENT" ? "PASS_DEVELOPMENT_CONTROLS_ONLY" : "PASS_FORMAL_CONTROLS",
            executed = details.Count, imported = 0, pending = rows.Skip(details.Count).Select(x => x.Id).ToArray(),
            passed = details.Count(x => x.Error == null && x.Observation?.Passed == true),
            provider_calls = 0, sealed_samples_read = 0, owned_helper_launches = observations.Sum(x => x.ProcessLaunches),
            stub_default_calls = observations.Sum(x => x.DefaultCalls), stub_candidate_calls = observations.Sum(x => x.CandidateCalls),
            historical_reference_used = false, historical_reference_count = 0,
            source_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"),
            harness_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"),
            production_sha256 = Environment.GetEnvironmentVariable("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256") });
        return failed ? 1 : 0;
    }

    private static List<Row> Plan(ProjectServicePaths paths)
    {
        var rows = new List<Row>();
        void Add(string id, Func<Observation> run) => rows.Add(new(id, run));
        Observation Compared(S.Execution a, S.Execution b, bool pass, string? member = null)
        {
            var check = S.Compare(a, b, Identity, Expected);
            return new(new { first = S.Raw(a), second = S.Raw(b), Expected }, check, pass ? "match" : "difference:" + member,
                check.Passed == pass && (member == null || check.Difference?.Member.Contains(member, StringComparison.Ordinal) == true));
        }
        Add("C1.01", () => Compared(Fixture(false), Fixture(), true));
        Add("C1.02", () => Compared(Fixture(false), WithFacts(Fixture(), Fixture().ObservedFacts.Reverse().ToArray()), false, "FieldPath"));
        Add("C1.03", () => Compared(Fixture(false), WithFacts(Fixture(), new[] { Fact("AnimationClip.first", 51), Fixture().ObservedFacts[1] }), false, "SourceLine"));
        Add("C1.04", () => Compared(Fixture(false), Fixture() with { Diagnostics = new[] { Fixture().Diagnostics[0] with { SourceColumn = 9 } } }, false, "SourceColumn"));
        Observation Deferred(string[] fields, bool pass, P.UnityYamlResourceStrategyIdentity? actualIdentity = null, bool empty = false)
        {
            var expected = empty ? new S.DeferredExpectation(Identity, Array.Empty<string>()) : Expected;
            P.DeferredSemanticDescriptor? descriptor = empty ? null : new(actualIdentity ?? Identity, fields);
            var check = S.CheckDeferred(descriptor, expected);
            return new(new { expected, descriptor }, check, pass ? "match" : "reject", check.Passed == pass);
        }
        Add("C2.01", () => Deferred(Expected.OrderedPaths, true));
        Add("C2.02", () => Deferred(Expected.OrderedPaths.Take(1).ToArray(), false));
        Add("C2.03", () => Deferred(Expected.OrderedPaths.Append(Prefix + "m_FloatCurves[0].curve.m_Curve").ToArray(), false));
        Add("C2.04", () => Deferred(Expected.OrderedPaths.Reverse().ToArray(), false));
        Add("C2.05", () => Deferred(Array.Empty<string>(), true, empty: true));
        Add("C2.06", () => Deferred(Expected.OrderedPaths, false, Identity with { BuildEpoch = "223e4567-e89b-42d3-a456-426614174000" }));
        Observation Validated(S.Execution input, bool pass, string reason)
        {
            var check = S.Validate(input, Identity);
            return new(S.Raw(input), check, reason, check.Passed == pass && check.Reason.StartsWith(reason, StringComparison.Ordinal));
        }
        S.Execution MessagesChanged(Func<P.ProviderFileMessage[], P.ProviderFileMessage[]> mutate) => Fixture() with { Messages = mutate(Fixture().Messages.ToArray()) };
        Add("C3.01", () => Validated(Fixture(), true, "complete"));
        Add("C3.02", () => Validated(Failed(), true, "closed_failure"));
        Add("C3.03", () => Validated(MessagesChanged(m => m.Skip(1).ToArray()), false, "file_started_required"));
        Add("C3.04", () => Validated(MessagesChanged(m => m.Select(x => x is P.FactBatchProduced b ? b with { Batch = new P.FactBatch(b.Batch.Sequence + 1, b.Batch.Facts, b.Batch.SerializedByteCount) } : x).ToArray()), false, "batch_sequence_mismatch"));
        Add("C3.05", () => Validated(MessagesChanged(m => m.Append(m[0]).ToArray()), false, "message_after_terminal"));
        Add("C3.06", () => Validated(MessagesChanged(m => m.Select(x => x is P.FileCompleted c ? c with { BatchCount = c.BatchCount + 1 } : x).ToArray()), false, "completed_attempt_count_mismatch"));
        Add("C3.07", () => Validated(MessagesChanged(m => m.Select(x => x is P.FileCompleted c ? c with { FactCount = c.FactCount + 1 } : x).ToArray()), false, "completed_attempt_count_mismatch"));
        Add("C3.08", () => Validated(MessagesChanged(m => m.Select(x => x is P.FileCompleted c ? c with { SerializedFactBytes = c.SerializedFactBytes + 1 } : x).ToArray()), false, "completed_attempt_count_mismatch"));
        Add("C3.09", () => Validated(MessagesChanged(m => m.Select(x => x is P.FactBatchProduced b ? b with { AttemptId = "drift" } : x).ToArray()), false, "attempt_identity_mismatch"));
        Add("C3.10", () => Validated(Fixture() with { Provider = Fixture().Provider with { FactCount = 3 } }, false, "provider_fact_count"));
        Add("C3.11", () => Validated(Fixture() with { Provider = Fixture().Provider with { DiagnosticCount = 2 } }, false, "provider_diagnostic_count"));
        Add("C3.12", () => Validated(Fixture() with { Provider = Fixture().Provider with { OccurrenceCount = 4 } }, false, "provider_occurrence_count"));
        Add("C4.01", () => Pair(paths, "C4.01", Fixture(false), Fixture(), 1, 1, "PASS"));
        Add("C4.02", () => Pair(paths, "C4.02", Failed(), Fixture(), 1, 0, "DEFAULT_NOT_COMPLETE"));
        Add("C4.03", () => Pair(paths, "C4.03", Fixture(false) with { Messages = Fixture(false).Messages.SkipLast(1).ToArray() }, Fixture(), 1, 0, "DEFAULT_NOT_COMPLETE"));
        Add("C4.04", () => Pair(paths, "C4.04", Fixture(false), Failed(P.UnityYamlBaseStatus.Unsupported), 1, 1, "DIFFERENCE", P.UnityYamlBaseStatus.Unsupported));
        Add("C4.05", () => Compared(Fixture(false), Fixture() with { Messages = Fixture().Messages.SkipLast(1).ToArray() }, false));
        Add("C4.06", () => Pair(paths, "C4.06", Fixture(false), Fixture() with { Base = Fixture().Base with { EnrichmentJobCreated = true } }, 1, 1, "DIFFERENCE"));
        Add("C5.01", () => CancelControl(paths, "C5.01", "normal"));
        Add("C5.02", () => CancelControl(paths, "C5.02", "call"));
        Add("C5.03", () => CancelControl(paths, "C5.03", "work"));
        Add("C5.04", () => CancelControl(paths, "C5.04", "unlinked"));
        Add("C5.05", () => ProcessControl(paths, "C5.05"));
        Add("C5.06", () => CancelControl(paths, "C5.06", "wrong_run"));
        Add("C5.07", () => CancelControl(paths, "C5.07", "pre"));
        Add("C6.01", () => ExportControl(paths, "C6.01", "normal"));
        Add("C6.02", () => ExportControl(paths, "C6.02", "old_run"));
        Add("C6.03", () => ExportControl(paths, "C6.03", "fallback"));
        Add("C6.04", () => ExportControl(paths, "C6.04", "escape"));
        Add("C6.05", () => ExportControl(paths, "C6.05", "open"));
        Add("C6.06", () => ExportControl(paths, "C6.06", "duplicate"));
        Add("C6.07", () => ExportControl(paths, "C6.07", "imported"));
        Add("M.01", () => ProcessControl(paths, "M.01")); Add("M.02", () => ProcessControl(paths, "M.02"));
        Add("M.03", () => ProcessControl(paths, "M.03")); Add("M.04", () => ProcessControl(paths, "M.04"));
        Add("T.01", () => ProcessControl(paths, "T.01")); Add("T.02", () => ProcessControl(paths, "T.02"));
        Add("T.03", () => ProcessControl(paths, "T.03")); Add("T.04", () => ProcessControl(paths, "T.04"));
        return rows;
    }

    private static Observation Pair(ProjectServicePaths paths, string id, S.Execution a, S.Execution b, int expectedDefault, int expectedCandidate, string expectedStatus,
        P.UnityYamlBaseStatus? expectedBaseStatus = null)
    {
        var root = CaseRoot(paths, id); using var control = new Task182RunControl(id, Path.Combine(root, "cancel.json"), Stopwatch.GetTimestamp() + Stopwatch.Frequency * 5);
        var d = 0; var c = 0;
        var outcome = S.ExecutePair(_ => { d++; return a; }, _ => { c++; return b; }, Identity, Expected, control,
            (name, result) => Task182Evidence.WriteNew(root, name + ".json", S.Raw(result)));
        var preserved = expectedBaseStatus == null || outcome.Candidate?.Base.Status == expectedBaseStatus;
        return new(new { first = S.Raw(a), second = S.Raw(b), expectedDefault, expectedCandidate, expectedStatus }, outcome, expectedStatus,
            d == expectedDefault && c == expectedCandidate && outcome.Status == expectedStatus && preserved, d, c);
    }

    private static Observation CancelControl(ProjectServicePaths paths, string id, string mode)
    {
        var root = CaseRoot(paths, id); var deadline = Stopwatch.GetTimestamp() + Stopwatch.Frequency * (mode == "work" ? 0.1 : 5);
        var control = new Task182RunControl(id, Path.Combine(root, "cancel.json"), (long)deadline);
        var d = 0; var c = 0; var observed = false;
        if (mode == "wrong_run") Task182Evidence.WriteNew(root, "cancel.json", new { run_id = "other", reason = "wrong_run" });
        if (mode == "pre") control.Cancel("pre_cancel");
        var outcome = S.ExecutePair(token =>
        {
            d++;
            if (mode == "unlinked")
            {
                Task182Evidence.WriteNew(root, "cancel.json", new { run_id = id, reason = "external_cancel" });
                Thread.Sleep(70); observed = CancellationToken.None.IsCancellationRequested; return Fixture(false);
            }
            if (mode is "call" or "work") { token.WaitHandle.WaitOne(2000); observed = token.IsCancellationRequested; token.ThrowIfCancellationRequested(); }
            else Thread.Sleep(30);
            return Fixture(false);
        }, token => { c++; return Fixture(); }, Identity, Expected, control, (_, _) => { }, mode == "call" ? TimeSpan.FromMilliseconds(80) : TimeSpan.FromSeconds(2));
        var reason = control.Reason; var cancelled = control.IsCancellationRequested; control.Dispose();
        var passed = mode switch {
            "normal" or "wrong_run" => !cancelled && outcome.Status == "PASS" && control.MonitorJoined,
            "pre" => cancelled && d == 0 && c == 0,
            "unlinked" => cancelled && !observed && c == 0 && outcome.Status != "PASS",
            _ => cancelled && observed && c == 0 && outcome.Status == "CANCELLED"
        };
        return new(new { mode, root }, new { outcome, observed, cancelled, reason, control.MonitorJoined }, mode, passed, d, c);
    }

    private static Observation ExportControl(ProjectServicePaths parent, string id, string mode)
    {
        var runId = Path.GetFileName(parent.RunRoot) + "-" + id.Replace('.', '-');
        var paths = new ProjectServicePaths(parent.ProjectRoot, runId); var root = Path.Combine(paths.RunRoot, "task182");
        paths.AssertOwned(root); Directory.CreateDirectory(root);
        Task182Evidence.WriteNew(root, "receipt.json", new { run_id = mode == "old_run" ? "old" : runId, executed = 1, imported = 0 });
        var target = Path.Combine(parent.RunRoot, "export-" + id);
        var exportSource = mode == "fallback" ? Path.Combine(paths.PocRoot, "runs", "old", "task182") : mode == "escape" ? parent.ProjectRoot : root;
        string? error = null;
        try
        {
            if (mode == "duplicate") Task182Evidence.WriteNew(root, "receipt.json", new { overwrite = true });
            Task182Evidence.Export(paths, runId, exportSource, target, mode != "open", 1, mode == "imported" ? 1 : 0);
        }
        catch (Exception exception) when (exception is InvalidOperationException or ProjectServiceContractException or IOException) { error = exception.Message; }
        var passed = mode == "normal" ? error == null && File.Exists(Path.Combine(target, "receipt.json")) : error != null && !Directory.Exists(target);
        return new(new { mode, runId, exportSource, target }, new { error, exported = Directory.Exists(target) }, mode, passed);
    }

    private static Observation ProcessControl(ProjectServicePaths paths, string id)
    {
        var root = CaseRoot(paths, id); var runId = Path.GetFileName(paths.RunRoot) + "-" + id;
        var mode = id is "M.02" or "T.02" ? "cooperative" : id is "C5.05" or "T.03" ? "unresponsive" : "normal";
        var start = Task182ProcessControl.StartInfo("task182-control-child", new[] { runId, root, mode, id });
        var policy = new Task182ProcessControl.Policy(id is "T.01" or "T.02" ? 500 : 3000, 4000, 5000, id == "T.03" ? 100 : 700, 20);
        Func<Process, Task182ProcessControl.Sample?>? sample = id switch {
            "M.01" => _ => new(4096L * 1024 * 1024, 100),
            "M.02" => _ => new(4096L * 1024 * 1024 + 1, 100),
            "M.03" => _ => new(100, 4096L * 1024 * 1024 + 1),
            "M.04" => _ => null,
            _ => null
        };
        Task182ProcessControl.Receipt receipt; var sentinelSurvived = true; var launches = 1;
        Process? sentinel = null; long sentinelStart = 0; object? sentinelReceipt = null;
        var sentinelClosed = id != "T.03";
        try
        {
            if (id == "T.03")
            {
                var sentinelRoot = Path.Combine(root, "sentinel"); Directory.CreateDirectory(sentinelRoot);
                sentinel = Process.Start(Task182ProcessControl.StartInfo("task182-control-child", new[] { runId + "-sentinel", sentinelRoot, "sentinel", id }))!;
                sentinelStart = sentinel.StartTime.ToUniversalTime().Ticks; launches++;
                // Reject deliberately mismatched creation identity before any cleanup.
                sentinelSurvived = !Task182ProcessControl.IsOwned(sentinel, sentinel.Id, sentinelStart + 1);
            }
            receipt = Task182ProcessControl.Observe(start, runId, root, policy, sample,
                outputState: id is "C5.05" or "T.04" ? _ => false : null);
            if (sentinel != null) sentinelSurvived &= !sentinel.HasExited;
        }
        finally
        {
            if (sentinel != null)
            {
                var sentinelPid = sentinel.Id;
                var sentinelOwned = Task182ProcessControl.IsOwned(sentinel, sentinelPid, sentinelStart);
                File.WriteAllText(Path.Combine(root, "sentinel", "stop"), "stop");
                var sentinelExited = sentinel.WaitForExit(1000);
                var sentinelCleanup = false;
                if (!sentinelExited && sentinelOwned)
                {
                    sentinel.Kill(false); sentinelCleanup = true;
                    sentinelExited = sentinel.WaitForExit(1000);
                }
                // The sentinel has no descendants and writes no output. Capture both
                // redirected EOFs only after its recorded process has exited.
                var sentinelStdout = sentinelExited ? sentinel.StandardOutput.ReadToEnd() : null;
                var sentinelStderr = sentinelExited ? sentinel.StandardError.ReadToEnd() : null;
                sentinelClosed = sentinelExited && sentinelOwned && !sentinelCleanup && sentinel.ExitCode == 0;
                sentinelReceipt = new { run_id = runId + "-sentinel", process_id = sentinelPid, start_utc_ticks = sentinelStart,
                    same_process_verified = sentinelOwned, survived_rejected_identity = sentinelSurvived,
                    exited = sentinelExited, outputs_closed = sentinelExited, cleanup_attempted = sentinelCleanup,
                    exit_code = sentinelExited ? (int?)sentinel.ExitCode : null, stdout = sentinelStdout, stderr = sentinelStderr };
                Task182Evidence.WriteNew(Path.Combine(root, "sentinel"), "process-receipt.json", sentinelReceipt);
                sentinel.Dispose();
            }
        }
        var helperPath = Path.Combine(root, "helper-receipt.json");
        JsonElement? helper = File.Exists(helperPath) ? JsonDocument.Parse(File.ReadAllText(helperPath)).RootElement.Clone() : null;
        var normal = receipt.Exited && receipt.OutputsClosed && receipt.SameProcessVerified;
        var passed = id switch {
            "M.01" => normal && receipt.CancellationReason == null && receipt.ActiveSamples > 0,
            "M.02" => normal && receipt.CancellationReason == "working_set_guard" && helper?.GetProperty("observed_cancel").GetBoolean() == true,
            "M.03" => normal && receipt.CancellationReason == null && receipt.PeakPrivateMemory > 4096L * 1024 * 1024,
            "M.04" => normal && receipt.ActiveSamples == 0 && !receipt.CanAdmit,
            "T.01" => normal && helper?.GetProperty("call_budget_bounded").GetBoolean() == true,
            "T.02" => normal && receipt.CancellationReason == "work_deadline" && helper?.GetProperty("observed_cancel").GetBoolean() == true,
            "T.03" => normal && receipt.CleanupAttempted && sentinelSurvived && sentinelClosed && receipt.CleanupTicks != null && receipt.CancelTicks != null,
            "C5.05" => receipt.Exited && receipt.SameProcessVerified && receipt.CleanupAttempted &&
                receipt.CancellationReason != null && receipt.CancelTicks != null &&
                !receipt.OutputsClosed && !receipt.CanAdmit,
            "T.04" => receipt.Exited && !receipt.OutputsClosed && !receipt.CanAdmit,
            _ => false
        };
        return new(new { id, mode, policy }, new { receipt, helper, sentinelSurvived, sentinelClosed, sentinelReceipt }, id, passed, ProcessLaunches: launches);
    }
    private static string CaseRoot(ProjectServicePaths paths, string id)
    {
        var root = Path.Combine(paths.RunRoot, "task182", "cases", id);
        paths.AssertOwned(root); Directory.CreateDirectory(root); return root;
    }

    public static int Child(string[] args)
    {
        var runId = args[0]; var root = Path.GetFullPath(args[1]); var mode = args[2]; var id = args[3];
        if (mode == "sentinel") { while (!File.Exists(Path.Combine(root, "stop"))) Thread.Sleep(10); return 0; }
        using var control = Task182RunControl.FromEnvironment(runId, root);
        var observed = false; var bounded = false; var candidateCalls = 0;
        if (mode == "unresponsive") { while (true) Thread.Sleep(50); }
        var cap = id == "T.01" ? TimeSpan.FromMilliseconds(280) : TimeSpan.FromSeconds(2);
        var effective = control.CallBudget(cap);
        var remaining = TimeSpan.FromSeconds(Math.Max(0, (control.WorkDeadline - Stopwatch.GetTimestamp()) / (double)Stopwatch.Frequency));
        bounded = effective <= cap && effective <= remaining + TimeSpan.FromMilliseconds(5);
        try
        {
            using var call = control.LinkCall(cap);
            if (mode == "cooperative" || id == "T.01") { call.Token.WaitHandle.WaitOne(3000); observed = call.IsCancellationRequested; control.ObserveCall(call); }
            else Thread.Sleep(100);
            if (!call.IsCancellationRequested && !control.IsCancellationRequested) candidateCalls++;
        }
        catch (OperationCanceledException) { observed = true; }
        if (observed) Thread.Sleep(50);
        Task182Evidence.WriteNew(root, "helper-receipt.json", new { run_id = runId, mode, observed_cancel = observed,
            call_budget_bounded = bounded, effective_call_ms = effective.TotalMilliseconds, remaining_work_ms = remaining.TotalMilliseconds,
            candidate_calls = candidateCalls, reason = control.Reason });
        return 0;
    }
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
}
#endif
