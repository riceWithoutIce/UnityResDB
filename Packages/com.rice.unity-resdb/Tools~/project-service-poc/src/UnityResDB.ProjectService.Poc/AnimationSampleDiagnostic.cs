#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;
using Provider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal static class AnimationSampleDiagnostic
{
    private const string GuidValue = "0123456789abcdef0123456789abcdef";
    private const string Target = "fedcba9876543210fedcba9876543210";
    internal const string Fixture = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!74 &74\nAnimationClip:\n  m_RotationCurves: [{curve: {m_Curve: [{time: 0, value: {x: 1, y: 2, z: 3, w: 1}}]}}]\n  m_PPtrCurves: [{curve: [{value: {fileID: 1, guid: fedcba9876543210fedcba9876543210, type: 3}}]}]\n  m_Events: [{objectReferenceParameter: {fileID: 2, guid: fedcba9876543210fedcba9876543210, type: 3}}]\n";
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private static string Env(string key) => Environment.GetEnvironmentVariable(key) ?? throw new InvalidOperationException("missing_environment:" + key);
    private static string Hash(string path) { using var s = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant(); }
    private static void Need(bool value, string reason) { if (!value) throw new InvalidOperationException(reason); }
    private static void Save(string path, object value) { File.WriteAllText(path, JsonSerializer.Serialize(value, Json), new UTF8Encoding(false)); }
    private static object Provenance() => new { repository_identity = Env("PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY"), source_snapshot_sha256 = Env("PROJECT_SERVICE_VALIDATION_SOURCE_SHA256"), harness_build_sha256 = Env("PROJECT_SERVICE_VALIDATION_HARNESS_BUILD_SHA256"), production_build_sha256 = Env("PROJECT_SERVICE_VALIDATION_PRODUCTION_BUILD_SHA256") };
    private sealed class Digest : IDisposable
    {
        private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        public void Add<T>(T value) { var bytes = JsonSerializer.SerializeToUtf8Bytes(value); hash.AppendData(BitConverter.GetBytes(bytes.Length)); hash.AppendData(bytes); }
        public string End() => Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
        public void Dispose() => hash.Dispose();
    }
    internal sealed record Pass(bool Success, string? FailureCode, string? FailureMessage, bool CanCommit,
        int Facts, int Diagnostics, string FactDigest, string DiagnosticDigest, string TerminalDigest,
        Provider.UnityYamlParseSummary? Summary, Provider.UnityYamlProviderDiagnosticsSnapshot? Counters,
        long BytesConsumed, double WallMilliseconds, double ProcessCpuMilliseconds, long ProcessAllocatedBytes,
        int Gen0, int Gen1, int Gen2);
    internal static Pass RunProvider(Stream stream, string logical, string guid, bool candidate, bool full, CancellationToken token,
        Action<bool, long>? boundary = null)
    {
        using var factDigest = new Digest(); using var diagnosticDigest = new Digest(); using var terminalDigest = new Digest();
        var limits = new Provider.FactBatchLimits(256, 1_000_000);
        var lifecycle = new Provider.ProviderAttemptLifecycleValidator(limits);
        Provider.ProviderAttemptTerminal? terminal = null;
        var counters = new Provider.UnityYamlProviderDiagnostics();
        var provider = new Provider.UnityYamlReferenceProvider(counters);
        using var reader = new StreamReader(stream, new UTF8Encoding(false, true), true, 65536, leaveOpen: true);
        var old = Provider.YamlDotNetUnitySyntaxParser.FullDiagnosticFingerprint.Value;
        Provider.YamlDotNetUnitySyntaxParser.FullDiagnosticFingerprint.Value = full;
        var process = Process.GetCurrentProcess(); var cpu = process.TotalProcessorTime;
        var allocation = GC.GetTotalAllocatedBytes(precise: true);
        var gc = new[] { GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2) };
        var clock = Stopwatch.StartNew();
        Provider.UnityYamlProviderRunResult result;
        try
        {
            boundary?.Invoke(true, Stopwatch.GetTimestamp());
            result = provider.Execute(reader, "equal-attempt", logical, guid, limits, message =>
            {
                if (message is Provider.FactBatchProduced batch) foreach (var fact in batch.Batch.Facts) factDigest.Add(fact);
                terminal = lifecycle.Accept(message) ?? terminal;
            }, value => diagnosticDigest.Add(value), token, null, retainDocumentSummaries: full,
                resourceProfile: candidate ? Provider.UnityYamlResourceProfile.ValueDenseCandidate : Provider.UnityYamlResourceProfile.Default);
        }
        finally { boundary?.Invoke(false, Stopwatch.GetTimestamp()); clock.Stop(); Provider.YamlDotNetUnitySyntaxParser.FullDiagnosticFingerprint.Value = old; }
        var cpuDelta = (process.TotalProcessorTime - cpu).TotalMilliseconds;
        var allocated = GC.GetTotalAllocatedBytes(precise: true) - allocation;
        Need(terminal != null && terminal.CanCommit == result.Success, "provider_terminal_invalid");
        terminalDigest.Add(terminal);
        return new(result.Success, result.FailureCode, result.FailureMessage, terminal!.CanCommit,
            result.FactCount, result.DiagnosticCount, factDigest.End(), diagnosticDigest.End(), terminalDigest.End(),
            result.SyntaxSummary, result.Diagnostics, stream.Position, clock.Elapsed.TotalMilliseconds, cpuDelta, allocated,
            GC.CollectionCount(0) - gc[0], GC.CollectionCount(1) - gc[1], GC.CollectionCount(2) - gc[2]);
    }
    internal static bool Equivalent(Pass a, Pass b, bool full) => a.Success && b.Success && a.CanCommit && b.CanCommit &&
        a.Facts == b.Facts && a.Diagnostics == b.Diagnostics && a.FactDigest == b.FactDigest &&
        a.DiagnosticDigest == b.DiagnosticDigest && a.TerminalDigest == b.TerminalDigest &&
        a.BytesConsumed == b.BytesConsumed && a.Counters!.ParserEventCount == b.Counters!.ParserEventCount &&
        a.Counters.ScalarCount == b.Counters.ScalarCount && (!full || JsonSerializer.Serialize(a.Summary) == JsonSerializer.Serialize(b.Summary));
    internal static Pass Generated(string yaml, bool candidate, bool full, CancellationToken token = default)
    { using var stream = new MemoryStream(Encoding.UTF8.GetBytes(yaml)); return RunProvider(stream, "Assets/Generated.anim", GuidValue, candidate, full, token); }

    public static int GeneratedControls(ProjectServicePaths paths)
    {
        var names = new List<string>();
        void Check(string name, Action test) { Console.WriteLine("ANIMATION_SAMPLE|" + name + "|starting"); test(); names.Add(name); Console.WriteLine("ANIMATION_SAMPLE|" + name + "|passed"); }
        Check("positive_reference_full_conformance", () => { var a = Generated(Fixture, false, true); var b = Generated(Fixture, true, true); Need(Equivalent(a, b, true) && a.Facts == 2 && a.Summary!.EventSha256 != null, "positive_conformance"); });
        Check("ordered_semantic_mismatch_detected", () => { var a = Generated(Fixture, false, true); var b = Generated(Fixture.Replace(Target, "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"), true, true); Need(!Equivalent(a, b, true), "mismatch_not_detected"); });
        Check("candidate_shape_rejection_terminal", () => { var result = Generated(Fixture.Replace("time: 0", "unknown: 0"), true, false); Need(!result.Success && result.FailureCode == "animation_candidate_shape" && !result.CanCommit, "shape_rejection"); });
        Check("cooperative_budget_cancellation", () => { using var cancel = new CancellationTokenSource(); cancel.Cancel(); var result = Generated(Fixture, true, false, cancel.Token); Need(!result.Success && result.FailureCode == "cancelled" && !result.CanCommit, "cancellation"); });
        Check("equal_measured_settings_and_work_counts", () => { var a = Generated(Fixture, false, false); var b = Generated(Fixture, true, false); Need(Equivalent(a, b, false) && a.Summary == null && b.Summary == null && b.Counters!.SuppressedEventCount > 0 && b.Counters.ProjectedEventCount < a.Counters!.ProjectedEventCount, "measurement_settings"); });
        Check("capture_containment_size_meta_and_receipt_binding", () =>
        {
            var root = Path.Combine(paths.RunRoot, "capture-control"); Directory.CreateDirectory(root);
            var asset = Path.Combine(root, "generated.anim"); File.WriteAllText(asset, Fixture);
            var meta = asset + ".meta"; File.WriteAllText(meta, "fileFormatVersion: 2\nguid: " + GuidValue + "\n");
            var copy = Capture(root, "generated.anim", new FileInfo(asset).Length, Path.Combine(root, "copy.anim"), CancellationToken.None);
            Need(copy.AssetSha256 == Hash(asset) && copy.MetaSha256 == Hash(meta) && copy.Guid == GuidValue, "receipt_binding");
            NeedThrows(() => Capture(root, "../generated.anim", 1, Path.Combine(root, "escape.anim"), CancellationToken.None));
            NeedThrows(() => Capture(root, "generated.anim", 1, Path.Combine(root, "wrong.anim"), CancellationToken.None));
            File.WriteAllText(meta, "guid: bad\n"); NeedThrows(() => Capture(root, "generated.anim", new FileInfo(asset).Length, Path.Combine(root, "bad.anim"), CancellationToken.None));
        });
        Save(Path.Combine(paths.RunRoot, "animation-sample-generated.json"), new { schema = "animation-sample-generated-v1", provenance = Provenance(), expected_count = 6, completed_names = names, complete = true });
        return 0;
    }
    private static void NeedThrows(Action action) { var failed = false; try { action(); } catch (InvalidOperationException) { failed = true; } Need(failed, "negative_control_succeeded"); }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandle(SafeFileHandle hFile, StringBuilder path, uint length, uint flags);
    private static void NoReparse(string path)
    {
        var current = Path.GetFullPath(path);
        while (!string.IsNullOrEmpty(current)) { Need((File.GetAttributes(current) & FileAttributes.ReparsePoint) == 0, "reparse_path:" + current); current = Path.GetDirectoryName(current); }
    }
    private static void FinalPath(FileStream stream, string expected)
    {
        var text = new StringBuilder(32768); var count = GetFinalPathNameByHandle(stream.SafeFileHandle, text, (uint)text.Capacity, 0);
        Need(count > 0 && count < text.Capacity && string.Equals(text.ToString(), "\\\\?\\" + Path.GetFullPath(expected), StringComparison.OrdinalIgnoreCase), "source_handle_path_identity");
    }
    private sealed record CaptureReceipt(string LogicalPath, string SourcePath, long AssetBytes, string AssetSha256,
        string CopyPath, string CopySha256, long MetaBytes, string MetaSha256, string Guid, string SourceLastWriteUtc, string MetaLastWriteUtc);
    private static CaptureReceipt Capture(string root, string logical, long expectedBytes, string copyPath, CancellationToken token)
    {
        Need(!Path.IsPathRooted(logical) && logical.Split('/', '\\').All(p => p is not ".." and not "."), "logical_escape");
        var source = Path.GetFullPath(Path.Combine(root, logical)); var rootFull = Path.GetFullPath(root).TrimEnd('\\') + "\\";
        Need(source.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase), "source_escape");
        NoReparse(source); NoReparse(source + ".meta"); NoReparse(Path.GetDirectoryName(copyPath)!);
        using var asset = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.SequentialScan);
        using var meta = new FileStream(source + ".meta", FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.SequentialScan);
        FinalPath(asset, source); FinalPath(meta, source + ".meta");
        Need(asset.Length == expectedBytes && asset.Length <= 32L * 1024 * 1024 && meta.Length <= 65536, "capture_size_drift_or_cap");
        var assetTime = File.GetLastWriteTimeUtc(source); var metaTime = File.GetLastWriteTimeUtc(source + ".meta");
        string Copy(FileStream input, string target)
        {
            using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var buffer = new byte[65536]; int count;
            while ((count = input.Read(buffer, 0, buffer.Length)) != 0) { token.ThrowIfCancellationRequested(); hash.AppendData(buffer, 0, count); output.Write(buffer, 0, count); }
            output.Flush(true); return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
        }
        var ah = Copy(asset, copyPath); var mh = Copy(meta, copyPath + ".meta");
        var metaText = File.ReadAllText(copyPath + ".meta", new UTF8Encoding(false, true));
        var matches = Regex.Matches(metaText, @"(?m)^guid: ([0-9a-f]{32})\r?$");
        Need(matches.Count == 1 && Regex.Matches(metaText, @"(?m)^guid:").Count == 1 && matches[0].Groups[1].Value != new string('0', 32), "invalid_meta_guid");
        Need(asset.Position == asset.Length && meta.Position == meta.Length && File.GetLastWriteTimeUtc(source) == assetTime && File.GetLastWriteTimeUtc(source + ".meta") == metaTime, "unstable_source");
        Need(ah == Hash(copyPath) && mh == Hash(copyPath + ".meta"), "copy_identity_mismatch");
        return new(logical, source, asset.Length, ah, copyPath, Hash(copyPath), meta.Length, mh, matches[0].Groups[1].Value, assetTime.ToString("O"), metaTime.ToString("O"));
    }
    public static int RealAttempt(string root, string proposedPath)
    {
        // Fixed generated warmup happens before the first real-file access/deadline.
        Generated(Fixture, false, false); Generated(Fixture, true, false);
        using var proposed = JsonDocument.Parse(File.ReadAllText(proposedPath));
        var manifest = proposed.RootElement; Need(manifest.GetProperty("schema").GetString() == "resdb-task153-proposed-samples-v1", "manifest_schema");
        var samples = manifest.GetProperty("samples").EnumerateArray().ToArray(); Need(samples.Length == 3, "manifest_count");
        var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
            .OrderBy(a => a.GetName().Name).Select(a => new { name = a.GetName().Name, location = a.Location, sha256 = Hash(a.Location) }).ToArray();
        Save(Path.Combine(root, "runtime-provenance.json"), new { provenance = Provenance(), loaded_assemblies = loaded,
            process_id = Environment.ProcessId, runtime = RuntimeInformation.FrameworkDescription, os = RuntimeInformation.OSDescription,
            processor_count = Environment.ProcessorCount, stopwatch_frequency = Stopwatch.Frequency,
            allocation_domain = "GC.GetTotalAllocatedBytes(precise:true), process-wide managed allocation; not peak memory", cpu_domain = "process TotalProcessorTime; not pure parser CPU",
            settings = "single sequential Provider; FactBatchLimits 256/1000000; identical streaming digest sinks and per-resource counters; full diagnostic/fingerprint only in conformance",
            warmup = "fixed generated A+B before first real access; conformance warms snapshots; no forced GC/cache flush; no cold disk claim" });
        var rows = new List<object>(); var receipts = new List<CaptureReceipt>();
        var started = DateTime.UtcNow; var clock = Stopwatch.StartNew(); using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(590));
        var status = "FAILED"; string? error = null;
        try
        {
            foreach (var sample in samples)
            {
                deadline.Token.ThrowIfCancellationRequested();
                var logical = sample.GetProperty("logical_path").GetString()!;
                var copy = Path.Combine(root, "sample-" + receipts.Count + ".anim");
                var receipt = Capture(manifest.GetProperty("project_root").GetString()!, logical, sample.GetProperty("source_bytes").GetInt64(), copy, deadline.Token);
                receipts.Add(receipt); Need(receipts.Sum(r => r.AssetBytes) <= 64L * 1024 * 1024, "total_asset_cap");
                Save(Path.Combine(root, "capture-" + receipts.Count + ".json"), receipt);
            }
            foreach (var receipt in receipts)
            {
                Pass Invoke(bool candidate, bool full, string label)
                {
                    deadline.Token.ThrowIfCancellationRequested();
                    Need(Hash(receipt.CopyPath) == receipt.AssetSha256 && Hash(receipt.CopyPath + ".meta") == receipt.MetaSha256, "snapshot_drift");
                    using var stream = new FileStream(receipt.CopyPath, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.SequentialScan);
                    var pass = RunProvider(stream, receipt.LogicalPath, receipt.Guid, candidate, full, deadline.Token);
                    var row = new { logical_path = receipt.LogicalPath, label, profile = candidate ? "B" : "A", full_conformance = full, source_sha256 = receipt.AssetSha256, pass };
                    rows.Add(row); Save(Path.Combine(root, "pass-" + rows.Count.ToString("D2") + ".json"), row);
                    Need(pass.Success && pass.CanCommit, "provider_failure:" + pass.FailureCode + ":" + pass.FailureMessage);
                    Need(pass.BytesConsumed == receipt.AssetBytes && Hash(receipt.CopyPath) == receipt.AssetSha256, "pass_source_identity");
                    return pass;
                }
                var a = Invoke(false, true, "conformance-A"); var b = Invoke(true, true, "conformance-B");
                Need(Equivalent(a, b, true), "semantic_difference");
                var measured = new[] { Invoke(false, false, "measured-A1"), Invoke(true, false, "measured-B1"), Invoke(true, false, "measured-B2"), Invoke(false, false, "measured-A2") };
                foreach (var pass in measured) Need(Equivalent(measured[0], pass, false), "measured_semantic_difference");
                Save(Path.Combine(root, "comparison-" + receipts.IndexOf(receipt) + ".json"), new { receipt.LogicalPath, all_four = measured, a_mean_ms = (measured[0].WallMilliseconds + measured[3].WallMilliseconds) / 2, b_mean_ms = (measured[1].WallMilliseconds + measured[2].WallMilliseconds) / 2, first_last_a_drift_ms = measured[3].WallMilliseconds - measured[0].WallMilliseconds });
            }
            status = "PASS";
        }
        catch (Exception exception) { error = exception.ToString(); Console.Error.WriteLine(exception); }
        finally
        {
            clock.Stop(); Save(Path.Combine(root, "real-result.json"), new { schema = "animation-sample-real-v1", status, error, started_utc = started, elapsed_seconds = clock.Elapsed.TotalSeconds, total_budget_seconds = 600, cooperative_cancel_seconds = 590, closure_reserve_seconds = 10, acquired_count = receipts.Count, executed_provider_calls = rows.Count, later_work = status == "PASS" ? "complete" : "NOT_RUN_first_failure_no_retry", provenance = Provenance(), captures = receipts, passes = rows,
                functional_verdict = status == "PASS" ? "PASS" : "FAIL", timing_verdict = status == "PASS" ? "DESCRIPTIVE_ONLY" : "PARTIAL_INCONCLUSIVE", claim = "biased three-sample sequential local diagnostic only; no representative or Full Rebuild speedup claim" });
        }
        return status == "PASS" ? 0 : 1;
    }
}
#endif
