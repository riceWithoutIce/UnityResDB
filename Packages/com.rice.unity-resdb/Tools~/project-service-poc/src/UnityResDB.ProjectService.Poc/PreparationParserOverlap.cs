#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Aggregator = Rice.UnityResDB.FactAggregator;
using Provider = Rice.UnityResDB.UnityYamlProvider;
using Stable = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

// Experiment only. No production scheduler, schema, publisher or profile changes.
internal static partial class PreparationParserOverlap
{
    internal static readonly JsonSerializerOptions Json = new() { WriteIndented = false };
    internal const int MainCount = 2048;
    internal const long DirectoryLimit = 1L << 30;
    internal static readonly Aggregator.AggregatorLimits Limits = new(8, 4,
        new(64, 65536), new(64, 65536));
    internal sealed record Input(string LogicalPath, string Guid, string SourceSha256,
        string MetaSha256, long SourceBytes, long MetaBytes);
    internal sealed record Expected(string SourceGuid, string TargetGuid, string SourcePath,
        string FieldPath, long SourceLine, long SourceColumn, long TargetFileId, int SerializedType);
    internal sealed record Corpus(string Root, Input[] Inputs, Expected[] References, string Sha256);
    internal sealed record Seal(string RecordSha256, Aggregator.AssetIdentityInput Identity,
        string BodySha256, int BatchCount, int FactCount, long FactBytes);
    internal sealed record Envelope(string Kind, JsonElement Payload);
    internal sealed record Sample(double Seconds, int Prepared, long PreparedBytes, int Sealed,
        int Imported, int Preparing, int Parsing, int Queue, object Writer, double CpuSeconds,
        long WorkingSetBytes, long DirectoryBytes, long StagedBytes);
    internal sealed record Cell(string Name, string Nonce, int ProcessId, long ProcessStartUtcTicks,
        string SourceSnapshot, string HarnessHash, string ProductionHash, string InputHash,
        double CombinedSeconds, double ManifestSeconds, double FirstParserSeconds,
        double CpuSeconds, double PreparationCpuSeconds, int PeakSlots, int PeakPreparing,
        int PeakParsing, long PeakDirectoryBytes, long PeakStagedBytes, int Sealed, int Imported,
        string LogicalSha256, string SemanticSha256, string ManifestSha256, bool Joined,
        double OutputCheckSeconds, long PeakWorkingSetBytes);

    internal static string Env(string name) => Environment.GetEnvironmentVariable(name) ??
        throw new InvalidOperationException("overlap_environment_missing:" + name);
    internal static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    internal static string HashFile(string path) { using var stream = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(); }
    internal static void Require(bool condition, string reason) { if (!condition) throw new InvalidOperationException(reason); }
    internal static void Write(string path, object value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(value, Json));
        File.Move(temp, path, overwrite: false);
    }
    internal static T Read<T>(string path) => JsonSerializer.Deserialize<T>(File.ReadAllBytes(path), Json)!;
    internal static string GuidFor(int index) => (index + 1).ToString("x32");
    internal static string Missing => 900000.ToString("x32");
    internal static string Logical(int index) => $"Assets/R{index:D4}." +
        (index < 1024 ? "asset" : index < 1536 ? "anim" : "mat");
    internal static string Body(int index, List<Expected> expected)
    {
        var family = index < 1024 ? "MonoBehaviour" : index < 1536 ? "AnimationClip" : "Material";
        var classId = index < 1024 ? 114 : index < 1536 ? 74 : 21;
        var text = new StringBuilder($"%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!{classId} &1\n{family}:\n");
        if (index < 1024) text.Append("  m_Name: Generated163\n");
        else if (index < 1536)
        {
            text.Append("  m_NumericValues:\n");
            for (var j = 0; j < 2048; j++) text.Append("  - ").Append(j).Append(".125\n");
        }
        else
        {
            for (var j = 0; j < 8; j++)
            {
                var target = j % 2 == 0 ? GuidFor(0) : Missing;
                var line = 5 + j;
                var prefix = $"  link_{j}: {{fileID: 21, guid: ";
                text.Append(prefix).Append(target).Append(", type: 2}\n");
                // Reference evidence is positioned at the guid scalar, not the enclosing map.
                expected.Add(new(GuidFor(index), target, Logical(index), "Material.link_" + j,
                    line, prefix.Length + 1, 21, 2));
            }
            text.Append("  m_SavedProperties:\n    m_Colors:\n");
            for (var j = 0; j < 32; j++) text.Append("      data:\n        first: _Color").Append(j)
                .Append("\n        second: {r: 1, g: 0.5, b: 0.25, a: 1}\n");
            text.Append("    m_Floats:\n");
            for (var j = 0; j < 32; j++) text.Append("      data:\n        first: _Float").Append(j).Append("\n        second: 0.5\n");
        }
        return text.ToString();
    }
    internal static Corpus Generate(string root, int[] indices)
    {
        Require(!Directory.Exists(root), "overlap_corpus_exists"); Directory.CreateDirectory(Path.Combine(root, "Assets"));
        var inputs = new List<Input>(); var refs = new List<Expected>();
        foreach (var index in indices)
        {
            var body = Encoding.UTF8.GetBytes(Body(index, refs));
            var meta = Encoding.UTF8.GetBytes("fileFormatVersion: 2\nguid: " + GuidFor(index) + "\n");
            var logical = Logical(index); var path = Path.Combine(root, logical.Replace('/', Path.DirectorySeparatorChar));
            File.WriteAllBytes(path, body); File.WriteAllBytes(path + ".meta", meta);
            inputs.Add(new(logical, GuidFor(index), Hash(body), Hash(meta), body.Length, meta.Length));
        }
        Require(inputs.Count <= 8192 && inputs.Sum(i => i.SourceBytes) <= 128L * 1024 * 1024 && refs.Count <= 100000,
            "overlap_input_cap");
        var lines = new StringBuilder();
        foreach (var input in inputs.OrderBy(i => i.LogicalPath, StringComparer.Ordinal))
        {
            lines.Append(input.LogicalPath).Append('\0').Append(input.SourceBytes).Append('\0').Append(input.SourceSha256).Append('\n');
            lines.Append(input.LogicalPath).Append(".meta\0").Append(input.MetaBytes).Append('\0').Append(input.MetaSha256).Append('\n');
        }
        var corpus = new Corpus(root, inputs.ToArray(), refs.ToArray(), Hash(Encoding.UTF8.GetBytes(lines.ToString())));
        Write(Path.Combine(root, "input-manifest.json"), corpus); return corpus;
    }
    internal static void VerifyCorpus(Corpus corpus)
    {
        foreach (var input in corpus.Inputs)
        {
            var path = Path.Combine(corpus.Root, input.LogicalPath.Replace('/', Path.DirectorySeparatorChar));
            Require(new FileInfo(path).Length == input.SourceBytes && new FileInfo(path + ".meta").Length == input.MetaBytes &&
                HashFile(path) == input.SourceSha256 && HashFile(path + ".meta") == input.MetaSha256, "overlap_input_drift");
        }
    }
    internal static ProductionSourceRoot Root(Corpus corpus) => new(
        new("Assets", ManifestRootKind.Assets, new string('b', 64)),
        new("Assets", Path.Combine(corpus.Root, "Assets"), ManifestRootKind.Assets, new string('b', 64), SyntheticFixture: true));
    internal static SourceEpochInventoryCapture Capture(ProductionSourceRoot root, CancellationToken token) =>
        new SourceEpochProductionInventory(new[] { root }, new(Array.Empty<string>()), NullSourceEpochProductionObserver.Instance)
            .CaptureAsync(SourceEpochKernel.FreezeBindingForIntegration(new(new[] { "Assets" }, Array.Empty<string>(),
                SourceEpochPathComparison.OrdinalIgnoreCase, "coverage_policy", "coverage_profile", new string('a', 64))), token)
            .AsTask().GetAwaiter().GetResult();
    internal static IEnumerable<ManifestRecord> Scan(SourceEpochInventoryCapture inventory, ProductionSourceRoot root,
        int width, CancellationToken token) => ProductionManifestScanner.EnumerateFromInventory(inventory.Entries,
            new[] { root }, new(Array.Empty<string>()), token, preparationWidth: width);

    internal sealed class StageStore
    {
        private readonly object gate = new(); private readonly string root;
        internal long Bytes, PeakBytes; internal int Sealed, Imported;
        internal StageStore(string root) { this.root = root; Directory.CreateDirectory(root); }
        internal string PathFor(ManifestRecord record) => Path.Combine(root, record.Guid + ".jsonl");
        internal static string RecordHash(ManifestRecord record) => Hash(JsonSerializer.SerializeToUtf8Bytes(record, Json));
        internal void Append(ManifestRecord record, Provider.ProviderFileMessage message)
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(new Envelope(message.GetType().Name,
                JsonSerializer.SerializeToElement(message, message.GetType(), Json)), Json);
            Require(bytes.Length <= 2 * 1024 * 1024, "overlap_stage_record_cap");
            lock (gate)
            {
                Require(Bytes + bytes.Length + 1 <= 512L * 1024 * 1024, "overlap_stage_cap");
                using var file = new FileStream(PathFor(record), FileMode.Append, FileAccess.Write, FileShare.None);
                file.Write(bytes); file.WriteByte(10); Bytes += bytes.Length + 1; PeakBytes = Math.Max(PeakBytes, Bytes);
            }
        }
        internal static Provider.ProviderFileMessage Decode(string line)
        {
            var envelope = JsonSerializer.Deserialize<Envelope>(line, Json)!;
            return envelope.Kind switch
            {
                nameof(Provider.FileStarted) => envelope.Payload.Deserialize<Provider.FileStarted>(Json)!,
                nameof(Provider.FactBatchProduced) => envelope.Payload.Deserialize<Provider.FactBatchProduced>(Json)!,
                nameof(Provider.FileCompleted) => envelope.Payload.Deserialize<Provider.FileCompleted>(Json)!,
                _ => throw new InvalidOperationException("overlap_stage_message_type")
            };
        }
        internal Seal Validate(ManifestRecord record, bool requireMarker, CancellationToken token)
        {
            token.ThrowIfCancellationRequested(); var path = PathFor(record);
            var messages = File.ReadLines(path).Select(Decode); var started = false; var terminal = false;
            var batches = 0; var facts = 0; long bytes = 0; string? attempt = null;
            foreach (var message in messages)
            {
                token.ThrowIfCancellationRequested(); Require(!terminal && message.SourcePath == record.LogicalPath,
                    "overlap_stage_binding_or_after_terminal");
                if (message is Provider.FileStarted start)
                {
                    Require(!started && start.SourceGuid == record.Guid, "overlap_stage_start_binding");
                    started = true; attempt = start.AttemptId;
                }
                else
                {
                    Require(started && message.AttemptId == attempt, "overlap_stage_attempt_binding");
                    if (message is Provider.FactBatchProduced batch)
                    {
                        Require(batch.Batch.Sequence == batches && batch.Batch.Facts.Count <= 64 && batch.Batch.SerializedByteCount <= 65536,
                            "overlap_stage_sequence_or_batch_cap");
                        batch.Batch.ValidateCanonicalSize();
                        Require(batch.Batch.Facts.All(f => f.SourceGuid == record.Guid && f.Evidence.SourcePath == record.LogicalPath),
                            "overlap_stage_fact_binding");
                        batches++; facts += batch.Batch.Facts.Count; bytes += batch.Batch.SerializedByteCount;
                    }
                    else if (message is Provider.FileCompleted completed)
                    {
                        Require(completed.BatchCount == batches && completed.FactCount == facts && completed.SerializedFactBytes == bytes,
                            "overlap_stage_terminal_counts"); terminal = true;
                    }
                }
            }
            Require(started && terminal, "overlap_stage_unsealed");
            if (!requireMarker) return new(RecordHash(record), null!, HashFile(path), batches, facts, bytes);
            var marker = path + ".complete.json"; Require(File.Exists(marker), "overlap_stage_marker_missing");
            var seal = Read<Seal>(marker);
            Require(seal.RecordSha256 == RecordHash(record) && seal.BodySha256 == HashFile(path) &&
                seal.BatchCount == batches && seal.FactCount == facts && seal.FactBytes == bytes &&
                seal.Identity.Guid == record.Guid && seal.Identity.SourcePath == record.LogicalPath,
                "overlap_stage_seal_binding"); return seal;
        }
        internal void Complete(ManifestRecord record, Aggregator.AssetIdentityInput identity, CancellationToken token)
        {
            lock (gate)
            {
                var seal = Validate(record, false, token) with { Identity = identity };
                token.ThrowIfCancellationRequested(); Write(PathFor(record) + ".complete.json", seal); Sealed++;
                Bytes += new FileInfo(PathFor(record) + ".complete.json").Length;
                PeakBytes = Math.Max(PeakBytes, Bytes); Require(Bytes <= 512L * 1024 * 1024, "overlap_stage_seal_cap");
            }
        }
        internal async Task Import(ManifestRecord record, Aggregator.SingleWriterFactAggregator writer, CancellationToken token)
        {
            var seal = Validate(record, true, token);
            await writer.PublishAsync(new Aggregator.AssetIdentityAccepted(seal.Identity), token);
            var bridge = new Aggregator.ProviderAttemptAggregatorBridge(writer, Limits.FactBatchLimits, token);
            foreach (var line in File.ReadLines(PathFor(record)))
            {
                var message = Decode(line);
                bridge.Accept(message, message is Provider.FileCompleted ? new Aggregator.ProviderAttemptEvidence(0, seal.Identity.SourceLength, 0) : null);
            }
            Require(bridge.IsTerminal, "overlap_import_terminal");
            lock (gate)
            {
                var path = PathFor(record); var marker = path + ".complete.json";
                var size = new FileInfo(path).Length + new FileInfo(marker).Length;
                File.Delete(path); File.Delete(marker); Bytes -= size; Imported++;
            }
        }
        internal void AssertEmpty() { Require(Bytes == 0 && !Directory.EnumerateFileSystemEntries(root).Any(), "overlap_stage_cleanup"); Directory.Delete(root); }
    }
}

internal static partial class IndexWorkerProcess
{
    internal static async Task PreparationParserOverlapParse(ManifestRecord record, string physicalPath,
        string attemptId, Aggregator.SingleWriterFactAggregator? writer,
        PreparationParserOverlap.StageStore? stage, CancellationToken token)
    {
        using var gate = new SemaphoreSlim(1);
        var settings = IndexWorkerV4PinnedSettings.FromHandoff(IndexWorkerPreviewProfileComposer.Compose(
            IndexWorkerParallelSettingsDocument.CreateDefault("16300000-0000-4000-8000-000000000001")));
        var metrics = new IndexWorkerRuntimeMetrics(false);
        using var preparation = await PrepareYamlRouteAsync(new Stable.StableFileReader(), new Stable.MetaYamlAdapter(),
            record, physicalPath, new IndexWorkerDocumentRangeV4Executor(gate), settings, metrics, token);
        PreparationParserOverlap.Require(!preparation.Route.ParallelAttemptAdmitted && preparation.ExternalObjectEdges.Count == 0,
            "overlap_ordinary_only");
        Aggregator.ProviderAttemptAggregatorBridge? bridge = null;
        if (writer != null)
        {
            await writer.PublishAsync(new Aggregator.ProvisionalAssetIdentityAccepted(new(record.Guid!, record.LogicalPath,
                record.ResourceClass, Aggregator.AssetNodeKind.Structured, Aggregator.OutgoingCoverageKind.Structured,
                preparation.MetaSha256, record.SourceFingerprint!.Length)), token);
            bridge = new(writer, PreparationParserOverlap.Limits.FactBatchLimits, token);
        }
        Provider.FileCompleted? terminal = null;
        void Accept(Provider.ProviderFileMessage message)
        {
            if (message is Provider.FileFailed failed) throw new InvalidOperationException("overlap_provider_failed:" + failed.FailureCode);
            if (message is Provider.FileCompleted completed) { PreparationParserOverlap.Require(terminal == null, "overlap_duplicate_terminal"); terminal = completed; return; }
            if (stage != null) stage.Append(record, message); else bridge!.Accept(message);
        }
        var run = new Provider.UnityYamlReferenceProvider().Execute(preparation.SourceSession.OpenReaderAfterPrefix(), attemptId,
            record.LogicalPath, record.Guid!, new(64, 65536), Accept, _ => { }, token);
        PreparationParserOverlap.Require(run.Success && terminal != null, "overlap_provider_terminal");
        var identity = CompleteOrdinaryIdentity(record, physicalPath, preparation, metrics, token);
        token.ThrowIfCancellationRequested();
        if (stage != null) { stage.Append(record, terminal!); stage.Complete(record, identity, token); }
        else
        {
            await writer!.PublishAsync(new Aggregator.AssetIdentityFinalized(identity), token);
            bridge!.Accept(terminal!, new(0, identity.SourceLength, 0));
        }
    }
}
#endif
