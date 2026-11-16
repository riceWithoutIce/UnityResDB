#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using P = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class Task182SealedAnimationComparison
{
    internal const string LogicalPath = "Assets/Task182/sample-2.anim";
    internal static readonly P.FactBatchLimits Limits = new(1, 1_000_000);
    internal sealed record Execution(P.UnityYamlProviderRunResult Provider,
        IReadOnlyList<P.ProviderFileMessage> Messages, IReadOnlyList<P.ReferenceDiagnostic> Diagnostics,
        P.UnityYamlBaseParseResult Base, IReadOnlyList<P.NormalizedReferenceFact> ObservedFacts);
    internal sealed record Difference(string Collection, int? Index, string Member, object? Expected, object? Actual);
    internal sealed record Check(bool Passed, string Reason, Difference? Difference = null);
    internal sealed record DeferredExpectation(P.UnityYamlResourceStrategyIdentity Identity, string[] OrderedPaths);
    internal sealed record InputExpectation(long AssetBytes, string AssetHash, long MetaBytes, string MetaHash,
        string Guid, string StrategyVersion, string BaseSchemaVersion, string EnrichmentSchemaVersion, string[] OrderedPaths);
    internal sealed record Outcome(string Status, string? Reason, int DefaultCalls, int CandidateCalls,
        Execution? Default, Execution? Candidate, Check? Comparison);
    private sealed record FileSeal(long Bytes, string Sha256, long LastWriteUtcTicks);

    // Shared by real default/candidate calls and by generated delegate controls.
    internal static Outcome ExecutePair(Func<CancellationToken, Execution> first, Func<CancellationToken, Execution> second,
        P.UnityYamlResourceStrategyIdentity identity, DeferredExpectation deferred, Task182RunControl control,
        Action<string, Execution> persist, TimeSpan? perCall = null)
    {
        var defaultCalls = 0; var candidateCalls = 0;
        Execution? a = null; Execution? b = null;
        var cap = perCall ?? TimeSpan.FromSeconds(280);
        try
        {
            using (var call = control.LinkCall(cap))
            {
                defaultCalls++;
                a = first(call.Token);
                persist("default", a);
                control.ObserveCall(call);
            }
            var valid = Validate(a, identity);
            if (!valid.Passed || !a.Provider.Success || control.IsCancellationRequested)
                return new("DEFAULT_NOT_COMPLETE", control.Reason ?? valid.Reason, defaultCalls, 0, a, null, valid);
            using (var call = control.LinkCall(cap))
            {
                candidateCalls++;
                b = second(call.Token);
                persist("candidate", b);
                control.ObserveCall(call);
            }
            if (control.IsCancellationRequested)
                return new("CANCELLED", control.Reason, defaultCalls, candidateCalls, a, b, null);
            var comparison = Compare(a, b, identity, deferred);
            return new(comparison.Passed ? "PASS" : "DIFFERENCE", comparison.Reason, defaultCalls, candidateCalls, a, b, comparison);
        }
        catch (OperationCanceledException error)
        {
            control.Cancel(control.Reason ?? "call_cancelled");
            return new("CANCELLED", error.Message, defaultCalls, candidateCalls, a, b, null);
        }
    }

    internal static Check Validate(Execution value, P.UnityYamlResourceStrategyIdentity identity)
    {
        P.ProviderAttemptTerminal? terminal = null;
        try
        {
            var validator = new P.ProviderAttemptLifecycleValidator(Limits);
            foreach (var message in value.Messages) terminal = validator.Accept(message) ?? terminal;
        }
        catch (P.ProviderContractException error) { return new(false, error.Code); }
        if (terminal == null) return new(false, "provider_terminal_missing");
        var started = value.Messages.OfType<P.FileStarted>().Single();
        if (started.SourceGuid != identity.ResourceGuid || started.Provider != "unity_yaml_v1" ||
            started.RegistryVersion != P.UnityYamlExtensionRegistry.RegistryVersion)
            return new(false, "provider_started_binding");
        if (value.Provider.Success != terminal.CanCommit) return new(false, "provider_terminal_success");
        if (!value.Provider.Success)
        {
            if (value.Base.CanCommit || value.Base.EnrichmentJobCreated || value.Base.DeferredSemantics != null)
                return new(false, "failed_result_admission");
            return new(true, "closed_failure:" + value.Base.Status + ":" + value.Base.Reason);
        }
        var facts = value.Messages.OfType<P.FactBatchProduced>().SelectMany(x => x.Batch.Facts).ToArray();
        if (value.Provider.FactCount != facts.Length)
            return new(false, "provider_fact_count", new("Counts", null, "FactCount", facts.Length, value.Provider.FactCount));
        if (value.Provider.DiagnosticCount != value.Diagnostics.Count)
            return new(false, "provider_diagnostic_count", new("Counts", null, "DiagnosticCount", value.Diagnostics.Count, value.Provider.DiagnosticCount));
        if (value.Provider.OccurrenceCount != facts.Length + value.Diagnostics.Count)
            return new(false, "provider_occurrence_count", new("Counts", null, "OccurrenceCount", facts.Length + value.Diagnostics.Count, value.Provider.OccurrenceCount));
        var difference = FirstDifference(facts, value.Base.Facts, "BaseFacts") ?? FirstDifference(facts, value.ObservedFacts, "ObservedFacts");
        if (difference != null) return new(false, "fact_projection", difference);
        if (value.Base.Identity != identity) return new(false, "base_identity", FirstDifference(identity, value.Base.Identity, "BaseIdentity"));
        if (value.Base.Status != P.UnityYamlBaseStatus.Complete || value.Base.Reason != "complete" || !value.Base.CanCommit || value.Base.EnrichmentJobCreated)
            return new(false, "base_not_complete");
        return new(true, "complete");
    }

    internal static Check Compare(Execution first, Execution second, P.UnityYamlResourceStrategyIdentity identity, DeferredExpectation expected)
    {
        var a = Validate(first, identity); if (!a.Passed) return a;
        var b = Validate(second, identity); if (!b.Passed) return b;
        if (!first.Provider.Success || !second.Provider.Success) return new(false, "provider_not_complete");
        var difference = FirstDifference(first.Base.Facts, second.Base.Facts, "Facts") ??
            FirstDifference(first.Diagnostics, second.Diagnostics, "Diagnostics") ??
            FirstDifference(first.Provider.OccurrenceCount, second.Provider.OccurrenceCount, "OccurrenceCount");
        if (difference != null) return new(false, "semantic_difference", difference);
        return CheckDeferred(second.Base.DeferredSemantics, expected);
    }

    internal static Check CheckDeferred(P.DeferredSemanticDescriptor? actual, DeferredExpectation expected)
    {
        expected.Identity.Validate();
        if (expected.OrderedPaths.Distinct(StringComparer.Ordinal).Count() != expected.OrderedPaths.Length ||
            expected.OrderedPaths.Any(path => !Regex.IsMatch(path, @"^document\[\d+\]/object\[-?\d+:-?\d+\]/AnimationClip\.\S+$")))
            return new(false, "expected_deferred_paths_invalid");
        if (expected.OrderedPaths.Length == 0)
            return actual == null ? new(true, "empty_deferred") : new(false, "unexpected_deferred_descriptor");
        if (actual == null) return new(false, "deferred_descriptor_missing");
        var difference = FirstDifference(expected.Identity, actual.Identity, "DeferredIdentity") ??
            FirstDifference(expected.OrderedPaths, actual.DeferredFields, "DeferredFields");
        return difference == null ? new(true, "match") : new(false, "deferred_difference", difference);
    }

    // JSON is a typed field projection here, never the equality oracle: descend
    // to the first differing member and retain both original scalar values.
    internal static Difference? FirstDifference(object? expected, object? actual, string collection) =>
        DifferenceAt(JsonSerializer.SerializeToElement(expected), JsonSerializer.SerializeToElement(actual), collection, null, "");
    private static Difference? DifferenceAt(JsonElement a, JsonElement b, string collection, int? index, string member)
    {
        if (a.ValueKind != b.ValueKind) return new(collection, index, member, a.Clone(), b.Clone());
        if (a.ValueKind == JsonValueKind.Array)
        {
            var x = a.EnumerateArray().ToArray(); var y = b.EnumerateArray().ToArray();
            for (var i = 0; i < Math.Min(x.Length, y.Length); i++)
            {
                var diff = DifferenceAt(x[i], y[i], collection, index ?? i, member + "[" + i + "]");
                if (diff != null) return diff;
            }
            return x.Length == y.Length ? null : new(collection, index, member + ".Count", x.Length, y.Length);
        }
        if (a.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in a.EnumerateObject())
            {
                if (!b.TryGetProperty(property.Name, out var right)) return new(collection, index, member + "." + property.Name, property.Value.Clone(), null);
                var diff = DifferenceAt(property.Value, right, collection, index, member + "." + property.Name);
                if (diff != null) return diff;
            }
            foreach (var property in b.EnumerateObject())
                if (!a.TryGetProperty(property.Name, out _)) return new(collection, index, member + "." + property.Name, null, property.Value.Clone());
            return null;
        }
        return a.GetRawText() == b.GetRawText() ? null : new(collection, index, member, a.Clone(), b.Clone());
    }

    public static int Run(ProjectServicePaths paths)
    {
        var runId = Path.GetFileName(paths.RunRoot);
        if (Env("RESDB_TASK182_REAL_ADMISSION") != runId) throw new InvalidOperationException("task182_real_sample_not_admitted");
        var root = Path.Combine(paths.RunRoot, "task182"); paths.AssertOwned(root); Directory.CreateDirectory(root);
        var asset = Path.GetFullPath(Env("RESDB_TASK182_INPUT_ASSET"));
        var meta = Path.GetFullPath(Env("RESDB_TASK182_INPUT_META"));
        var expectationPath = Path.GetFullPath(Env("RESDB_TASK182_EXPECTED_INPUT"));
        var expected = JsonSerializer.Deserialize<InputExpectation>(File.ReadAllText(expectationPath)) ?? throw new InvalidOperationException("expected_input_missing");
        if (expected.AssetBytes != 13_496_335 || expected.AssetHash != "4d3bd7316d953c4aa020f1ec032938d382abeb36e3fb5977e340d0e163540595" ||
            expected.MetaBytes != 188 || expected.MetaHash != "54ccbd6280ac11a7731cae08efc3cc27248025437d9a52beadd6ff070ad3f6a7" ||
            expected.Guid != "c7c6e0e4671c7a44ab37996b7b9e5a50") throw new InvalidOperationException("unique_sealed_input_expectation");
        var before = Seal(asset); var metaBefore = Seal(meta);
        if (before.Bytes != expected.AssetBytes || before.Sha256 != expected.AssetHash || metaBefore.Bytes != expected.MetaBytes || metaBefore.Sha256 != expected.MetaHash)
            throw new InvalidOperationException("input_binding_mismatch");
        var guid = Regex.Match(File.ReadAllText(meta), @"(?m)^guid:\s*([0-9a-f]{32})\s*$").Groups[1].Value;
        if (guid != expected.Guid) throw new InvalidOperationException("input_guid_mismatch");
        var identity = new P.UnityYamlResourceStrategyIdentity(guid, before.Sha256, Env("RESDB_TASK182_BUILD_EPOCH"),
            expected.StrategyVersion, expected.BaseSchemaVersion, expected.EnrichmentSchemaVersion);
        identity.Validate();
        var deferred = new DeferredExpectation(identity, expected.OrderedPaths);
        var lookup = P.UnityYamlResourceStrategyRegistry.CreateDefault().Lookup(LogicalPath, 74, "AnimationClip");
        using var control = Task182RunControl.FromEnvironment(runId, root);
        Task182Evidence.WriteNew(root, "plan.json", new { run_id = runId, identity, deferred, input_expectation_sha256 = Seal(expectationPath).Sha256,
            asset = before, meta = metaBefore, expected_provider_calls = 2, imported = 0 });
        var outcome = ExecutePair(token =>
        {
            VerifySeal(asset, before); VerifySeal(meta, metaBefore);
            var messages = new List<P.ProviderFileMessage>(); var diagnostics = new List<P.ReferenceDiagnostic>();
            using var reader = Open(asset);
            var result = new P.UnityYamlReferenceProvider().Execute(reader, "task182-default", LogicalPath, guid, Limits, messages.Add, diagnostics.Add, token, null);
            var adapted = P.UnityYamlBaseResultAdapter.Adapt(lookup, identity, identity, result, messages, Limits);
            return new(result, messages, diagnostics, adapted, messages.OfType<P.FactBatchProduced>().SelectMany(x => x.Batch.Facts).ToArray());
        }, token =>
        {
            VerifySeal(asset, before); VerifySeal(meta, metaBefore);
            using var reader = Open(asset);
            var result = P.UnityYamlSemanticCandidate.Execute(reader, LogicalPath, identity, identity, token);
            return new(result.ProviderResult, result.Messages, result.Diagnostics, result.BaseResult, result.ObservedFacts);
        }, identity, deferred, control, (name, value) =>
        {
            Task182Evidence.WriteNew(root, name + ".raw.json", Raw(value)); VerifySeal(asset, before); VerifySeal(meta, metaBefore);
        });
        Task182Evidence.WriteNew(root, "comparison.json", outcome);
        Task182Evidence.WriteNew(root, "receipt.json", new { run_id = runId, outcome.Status, outcome.Reason,
            executed = outcome.DefaultCalls + outcome.CandidateCalls, imported = 0, pending = outcome.CandidateCalls == 0 ? new[] { "candidate" } : Array.Empty<string>(),
            cancellation = control.Reason, historical_reference_used = false, historical_reference_count = 0 });
        return outcome.Status == "PASS" ? 0 : 1;
    }
    internal static object Raw(Execution value) => new { value.Provider, messages = value.Messages.Cast<object>().ToArray(), value.Diagnostics,
        base_result = value.Base, value.ObservedFacts };
    internal static string Env(string key) => Environment.GetEnvironmentVariable(key) is { Length: > 0 } value ? value : throw new InvalidOperationException(key + "_missing");
    private static StreamReader Open(string path) => new(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read));
    private static FileSeal Seal(string path)
    {
        var info = new FileInfo(path);
        if (!info.Exists || info.Length > 4_294_967_296L || (info.Attributes & FileAttributes.ReparsePoint) != 0) throw new InvalidOperationException("input_path_or_size");
        for (var directory = info.Directory; directory != null; directory = directory.Parent)
            if ((directory.Attributes & FileAttributes.ReparsePoint) != 0) throw new InvalidOperationException("input_reparse_boundary");
        using var file = info.OpenRead();
        return new(info.Length, Convert.ToHexString(SHA256.HashData(file)).ToLowerInvariant(), info.LastWriteTimeUtc.Ticks);
    }
    private static void VerifySeal(string path, FileSeal seal) { if (Seal(path) != seal) throw new InvalidOperationException("input_changed"); }
}

internal sealed class Task182RunControl : IDisposable
{
    private readonly CancellationTokenSource root = new();
    private readonly CancellationTokenSource stopMonitor = new();
    private readonly Task monitor;
    private string? reason;
    internal string RunId { get; }
    internal string CancelPath { get; }
    internal long WorkDeadline { get; }
    internal string? Reason => Volatile.Read(ref reason);
    internal bool IsCancellationRequested => root.IsCancellationRequested;
    internal CancellationToken Token => root.Token;
    internal bool MonitorJoined { get; private set; }
    internal Task182RunControl(string runId, string cancelPath, long workDeadline)
    {
        RunId = runId; CancelPath = cancelPath; WorkDeadline = workDeadline;
        monitor = Task.Run(async () =>
        {
            while (!stopMonitor.IsCancellationRequested)
            {
                if (Stopwatch.GetTimestamp() >= WorkDeadline) Cancel("work_deadline");
                if (File.Exists(CancelPath))
                {
                    using var document = JsonDocument.Parse(await File.ReadAllTextAsync(CancelPath, stopMonitor.Token));
                    if (document.RootElement.GetProperty("run_id").GetString() == RunId)
                        Cancel(document.RootElement.GetProperty("reason").GetString() ?? "external_cancel");
                }
                try { await Task.Delay(10, stopMonitor.Token); } catch (OperationCanceledException) { break; }
            }
        });
    }
    internal static Task182RunControl FromEnvironment(string runId, string root) => new(runId,
        Environment.GetEnvironmentVariable("RESDB_TASK182_CANCEL_PATH") ?? Path.Combine(root, "cancel.json"),
        long.TryParse(Environment.GetEnvironmentVariable("RESDB_TASK182_WORK_DEADLINE_TICKS"), out var ticks) ? ticks : Stopwatch.GetTimestamp() + 570 * Stopwatch.Frequency);
    internal void Cancel(string value) { if (Interlocked.CompareExchange(ref reason, value, null) == null) root.Cancel(); }
    internal TimeSpan CallBudget(TimeSpan maximum)
    {
        var remaining = TimeSpan.FromSeconds(Math.Max(0, (WorkDeadline - Stopwatch.GetTimestamp()) / (double)Stopwatch.Frequency));
        return maximum < remaining ? maximum : remaining;
    }
    internal CancellationTokenSource LinkCall(TimeSpan maximum)
    {
        root.Token.ThrowIfCancellationRequested();
        var budget = CallBudget(maximum);
        if (budget <= TimeSpan.Zero) { Cancel("work_deadline"); root.Token.ThrowIfCancellationRequested(); }
        var linked = CancellationTokenSource.CreateLinkedTokenSource(root.Token); linked.CancelAfter(budget); return linked;
    }
    internal void ObserveCall(CancellationTokenSource call) { if (call.IsCancellationRequested && !IsCancellationRequested) Cancel("call_deadline"); }
    public void Dispose()
    {
        stopMonitor.Cancel();
        try { monitor.GetAwaiter().GetResult(); } catch (OperationCanceledException) { }
        MonitorJoined = true; stopMonitor.Dispose(); root.Dispose();
    }
}

internal static class Task182Evidence
{
    internal static void WriteNew(string root, string name, object value)
    {
        Directory.CreateDirectory(root);
        var path = Path.Combine(root, name);
        if (Path.GetFileName(name) != name) throw new InvalidOperationException("evidence_name_escape");
        var temporary = path + ".writing";
        using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            JsonSerializer.Serialize(file, value, new JsonSerializerOptions { WriteIndented = true });
        File.Move(temporary, path, false);
    }
    internal static void Export(ProjectServicePaths paths, string runId, string source, string target, bool outputClosed, int executed, int imported)
    {
        paths.AssertOwned(source);
        var expected = Path.Combine(paths.RunRoot, "task182");
        if (runId != Path.GetFileName(paths.RunRoot) || Path.GetFullPath(source) != Path.GetFullPath(expected)) throw new InvalidOperationException("export_run_binding");
        if (!outputClosed) throw new InvalidOperationException("export_outputs_open");
        using var receipt = JsonDocument.Parse(File.ReadAllText(Path.Combine(source, "receipt.json")));
        if (receipt.RootElement.GetProperty("run_id").GetString() != runId) throw new InvalidOperationException("export_receipt_run_binding");
        if (imported != 0 || receipt.RootElement.GetProperty("executed").GetInt32() != executed || receipt.RootElement.GetProperty("imported").GetInt32() != imported)
            throw new InvalidOperationException("export_counts");
        if (Directory.Exists(target)) throw new InvalidOperationException("export_target_exists");
        Directory.CreateDirectory(target);
        foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) throw new InvalidOperationException("export_reparse");
            var relative = Path.GetRelativePath(source, file); var destination = Path.Combine(target, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!); File.Copy(file, destination, false);
        }
    }
}
#endif
#if RESDB_PROVIDER_VALIDATION_HARNESS
internal static class Task182ProcessControl
{
    internal sealed record Policy(int WorkMilliseconds, int CleanupMilliseconds, int HardMilliseconds, int GraceMilliseconds, int SampleMilliseconds = 250);
    internal sealed record Sample(long WorkingSet, long PrivateMemory);
    internal sealed record Receipt(string RunId, int ProcessId, long StartUtcTicks, string LaunchId, string? CancellationReason,
        bool Exited, bool OutputsClosed, bool CleanupAttempted, string CleanupOutcome, int? ExitCode,
        long PeakWorkingSet, long PeakPrivateMemory, int ActiveSamples, long StartedTicks, long EndedTicks,
        long? CancelTicks, long? CleanupTicks, string[] Command, bool SameProcessVerified)
    {
        public bool CanAdmit => Exited && OutputsClosed && SameProcessVerified && ActiveSamples > 0 && CancellationReason == null && ExitCode == 0;
    }

    internal static System.Diagnostics.ProcessStartInfo StartInfo(string selector, IEnumerable<string> arguments)
    {
        var dotnet = Task182SealedAnimationComparison.Env("RESDB_TASK182_DOTNET_PATH");
        var start = new System.Diagnostics.ProcessStartInfo(dotnet) { UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add(typeof(Task182ProcessControl).Assembly.Location);
        start.ArgumentList.Add(selector);
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        return start;
    }

    internal static Receipt Observe(System.Diagnostics.ProcessStartInfo start, string runId, string root, Policy policy,
        Func<System.Diagnostics.Process, Sample?>? sampleSource = null, CancellationToken parent = default, Func<Task, bool>? outputState = null,
        long? originTicks = null)
    {
        Directory.CreateDirectory(root);
        var cancelPath = Path.Combine(root, "cancel.json");
        if (File.Exists(cancelPath)) throw new InvalidOperationException("cancel_request_already_exists");
        var now = originTicks ?? System.Diagnostics.Stopwatch.GetTimestamp();
        long Tick(int milliseconds) => now + (long)(milliseconds / 1000.0 * System.Diagnostics.Stopwatch.Frequency);
        var hard = Tick(policy.HardMilliseconds); var work = Tick(policy.WorkMilliseconds); var cleanup = Tick(policy.CleanupMilliseconds);
        if (long.TryParse(Environment.GetEnvironmentVariable("RESDB_TASK182_DEVELOPMENT_DEADLINE_TICKS"), out var development))
        {
            hard = Math.Min(hard, development);
            work = Math.Min(work, hard - (long)((policy.HardMilliseconds - policy.WorkMilliseconds) / 1000.0 * System.Diagnostics.Stopwatch.Frequency));
            cleanup = Math.Min(cleanup, hard - (long)((policy.HardMilliseconds - policy.CleanupMilliseconds) / 1000.0 * System.Diagnostics.Stopwatch.Frequency));
        }
        if (work <= now) throw new InvalidOperationException("insufficient_run_budget");
        start.Environment["RESDB_TASK182_CANCEL_PATH"] = cancelPath;
        start.Environment["RESDB_TASK182_WORK_DEADLINE_TICKS"] = work.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var launchId = System.Guid.NewGuid().ToString("D");
        start.Environment["RESDB_TASK182_LAUNCH_ID"] = launchId;
        using var process = new System.Diagnostics.Process { StartInfo = start };
        if (!process.Start()) throw new InvalidOperationException("owned_process_not_started");
        var pid = process.Id; var created = process.StartTime.ToUniversalTime().Ticks;
        using var stdout = new FileStream(Path.Combine(root, "stdout.log"), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        using var stderr = new FileStream(Path.Combine(root, "stderr.log"), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        var output = Task.WhenAll(process.StandardOutput.BaseStream.CopyToAsync(stdout), process.StandardError.BaseStream.CopyToAsync(stderr));
        string? reason = null; long? cancelled = null; long? cleanupTicks = null;
        var peakWorking = 0L; var peakPrivate = 0L; var samples = 0; var killed = false; var same = true;
        var cleanupOutcome = "not_needed";
        while (!process.HasExited && System.Diagnostics.Stopwatch.GetTimestamp() < hard)
        {
            process.Refresh();
            if (!process.HasExited)
            {
                var sample = sampleSource == null ? new Sample(process.WorkingSet64, process.PrivateMemorySize64) : sampleSource(process);
                if (sample != null)
                {
                    samples++; peakWorking = Math.Max(peakWorking, sample.WorkingSet); peakPrivate = Math.Max(peakPrivate, sample.PrivateMemory);
                    if (sample.WorkingSet > 4096L * 1024 * 1024) reason ??= "working_set_guard";
                }
            }
            var current = System.Diagnostics.Stopwatch.GetTimestamp();
            if (parent.IsCancellationRequested) reason ??= "parent_cancel";
            if (current >= work) reason ??= "work_deadline";
            if (reason != null && cancelled == null)
            {
                cancelled = current;
                Task182Evidence.WriteNew(root, "cancel.json", new { run_id = runId, reason });
            }
            var grace = cancelled == null ? long.MaxValue : cancelled.Value + (long)(policy.GraceMilliseconds / 1000.0 * System.Diagnostics.Stopwatch.Frequency);
            if (cancelled != null && current >= Math.Min(grace, cleanup) && !process.HasExited && !killed)
            {
                cleanupTicks = current; killed = true;
                same = IsOwned(process, pid, created);
                if (same) { process.Kill(false); cleanupOutcome = "owned_process_kill_requested"; }
                else cleanupOutcome = "ownership_mismatch_not_killed";
            }
            var remaining = (hard - System.Diagnostics.Stopwatch.GetTimestamp()) * 1000 / System.Diagnostics.Stopwatch.Frequency;
            if (remaining > 0) Thread.Sleep((int)Math.Min(policy.SampleMilliseconds, remaining));
        }
        var exited = process.HasExited;
        bool Closed() => outputState == null ? output.IsCompletedSuccessfully : outputState(output);
        var outputClosed = Closed();
        while (exited && !outputClosed && System.Diagnostics.Stopwatch.GetTimestamp() < hard)
        {
            var remaining = (int)Math.Clamp((hard - System.Diagnostics.Stopwatch.GetTimestamp()) * 1000 / System.Diagnostics.Stopwatch.Frequency, 0, int.MaxValue);
            if (remaining > 0) Thread.Sleep(Math.Min(20, remaining));
            outputClosed = Closed();
        }
        if (outputClosed) { stdout.Flush(); stderr.Flush(); }
        var receipt = new Receipt(runId, pid, created, launchId, reason, exited, outputClosed, killed,
            exited ? cleanupOutcome : "UNCONFIRMED_EXIT", exited ? process.ExitCode : null,
            peakWorking, peakPrivate, samples, now, System.Diagnostics.Stopwatch.GetTimestamp(), cancelled, cleanupTicks,
            new[] { start.FileName }.Concat(start.ArgumentList).ToArray(), same);
        Task182Evidence.WriteNew(root, "process-receipt.json", receipt);
        return receipt;
    }

    internal static bool IsOwned(System.Diagnostics.Process process, int pid, long created)
    {
        try { return process.Id == pid && process.StartTime.ToUniversalTime().Ticks == created; }
        catch (InvalidOperationException) { return false; }
    }

    public static int Supervise(string[] args)
    {
        var selector = args[0];
        if (selector is not ("focused-task182-harness-controls" or "focused-task182-real-sample")) throw new InvalidOperationException("task182_child_selector");
        var options = PocOptions.Parse(args[1..]);
        var paths = new ProjectServicePaths(options.ProjectRoot, options.RunId);
        var root = Path.Combine(paths.RunRoot, "task182"); paths.AssertOwned(root);
        var start = StartInfo(selector, args[1..]);
        var receipt = Observe(start, options.RunId, root, new(570000, 585000, 600000, 15000),
            originTicks: long.TryParse(Environment.GetEnvironmentVariable("RESDB_TASK182_RUNNER_ORIGIN_TICKS"), out var origin) ? origin : null);
        var target = Task182SealedAnimationComparison.Env("RESDB_TASK182_EXPORT_ROOT");
        if (receipt.OutputsClosed && File.Exists(Path.Combine(root, "receipt.json")))
        {
            using var result = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "receipt.json")));
            Task182Evidence.Export(paths, options.RunId, root, target, true,
                result.RootElement.GetProperty("executed").GetInt32(), result.RootElement.GetProperty("imported").GetInt32());
        }
        else if (receipt.OutputsClosed)
        {
            Task182Evidence.WriteNew(root, "receipt.json", new { run_id = options.RunId, status = "RUNNER_FAILED_WITHOUT_RECEIPT", executed = 0, imported = 0 });
            Task182Evidence.Export(paths, options.RunId, root, target, true, 0, 0);
        }
        return receipt.CanAdmit ? 0 : 1;
    }
}
#endif

