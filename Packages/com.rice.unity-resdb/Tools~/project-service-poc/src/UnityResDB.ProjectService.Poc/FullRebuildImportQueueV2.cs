using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Aggregator = Rice.UnityResDB.FactAggregator;

namespace Rice.UnityResDB.ProjectService;

internal sealed record ImportQueueHeadV2(
    string Schema,
    string ProjectId,
    string InstanceId,
    string ConfigHash,
    long HighWatermark);

internal sealed record ImportQueueMoveV2(string FromPath, string ToPath);

internal sealed record ImportObservationV2(
    string Schema,
    string ProjectId,
    string InstanceId,
    string ConfigHash,
    long Sequence,
    IReadOnlyList<string> Imported,
    IReadOnlyList<string> Deleted,
    IReadOnlyList<ImportQueueMoveV2> Moved);

internal sealed record ImportQueueFenceV2(
    string Schema,
    string JobId,
    string ProjectId,
    string InstanceId,
    string ConfigHash,
    long HighWatermark,
    string HeadSha256);

internal sealed record ImportQueueDurableOutcomeV2(
    string Schema,
    long Sequence,
    string ObservationSha256,
    string Generation,
    string Outcome);

internal sealed record ImportQueueDurableSuccessorOutcomeV3(
    string Schema,
    long Sequence,
    string ObservationSha256,
    string ParentGeneration,
    string SuccessorGeneration,
    string Outcome);

internal sealed record ImportQueueOutcomeEvidenceV2(
    string Path,
    string Sha256);

internal sealed record ImportQueueUpdateStateV2(
    string Value,
    long? ObservedWatermark,
    long? AppliedWatermark)
{
    public const string CaughtUp = "caught_up";
    public const string Pending = "pending";
    public const string Unavailable = "unavailable";

    public ImportQueueUpdateStateV2 Validate()
    {
        if (Value is not (CaughtUp or Pending or Unavailable) ||
            ObservedWatermark is { } observed && (observed < 0 || observed > 100_000) ||
            AppliedWatermark is { } applied && (applied < 0 || applied > 100_000) ||
            ObservedWatermark is { } observedValue &&
                AppliedWatermark is { } appliedValue && appliedValue > observedValue ||
            Value == CaughtUp && (ObservedWatermark == null ||
                AppliedWatermark != ObservedWatermark) ||
            Value == Pending && (ObservedWatermark == null || AppliedWatermark == null ||
                AppliedWatermark.Value >= ObservedWatermark.Value) ||
            Value == Unavailable &&
                ((ObservedWatermark == null) != (AppliedWatermark == null)))
        {
            throw new ProjectServiceContractException(
                "full_rebuild_import_queue_state_invalid",
                "The v2 import update state is inconsistent.");
        }
        return this;
    }
}

internal interface IImportQueueIncrementalSinkV2
{
    ValueTask<ImportQueueOutcomeEvidenceV2> AcceptAsync(
        ImportObservationV2 observation,
        string observationSha256,
        string baselineGeneration,
        CancellationToken cancellationToken);
}

internal sealed class FullRebuildImportQueueV2
{
    internal const string FailureObservationSequenceDataKey =
        "resdb_incremental_observation_sequence";
    internal const string HeadSchema = "resdb-import-queue-head-v2";
    internal const string ObservationSchema = "resdb-import-observation-v2";
    internal const string FenceSchema = "resdb-import-queue-fence-v2";
    internal const string OutcomeSchema = "resdb-import-incremental-outcome-v2";
    internal const string SuccessorOutcomeSchema = "resdb-import-incremental-outcome-v3";
    private const int MaximumObservationBytes = 256 * 1024;
    private const int MaximumEntries = 100_000;
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly ProjectServicePaths paths;
    private readonly ExternalProjectConfiguration configuration;
    private readonly string root;
    private readonly string observationsRoot;
    private readonly string fencesRoot;
    private readonly string acknowledgementsRoot;
    private readonly string headPath;
    private readonly string lockPath;

    public FullRebuildImportQueueV2(
        ProjectServicePaths paths,
        ExternalProjectConfiguration configuration)
    {
        this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
        this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        configuration.Validate(paths.ProjectRoot);
        root = Path.Combine(paths.GeneratedRoot, "control", "import-queue-v2");
        observationsRoot = Path.Combine(root, "observations");
        fencesRoot = Path.Combine(root, "fences");
        acknowledgementsRoot = Path.Combine(root, "acknowledgements");
        headPath = Path.Combine(root, "head.json");
        lockPath = Path.Combine(root, "queue.lock");
        AssertOwned(root);
    }

    public (ImportQueueFenceV2 Fence, string Sha256) EstablishFence(string jobId)
    {
        if (!IndexWorkerProtocol.IsJobId(jobId)) throw Invalid("The queue fence job is invalid.");
        Prepare();
        using (AcquireLock())
        {
            RequireCurrentBinding();
            var head = ReadHead(createIfMissing: true);
            var fence = new ImportQueueFenceV2(
                FenceSchema, jobId, configuration.ProjectId,
                configuration.InstanceId, configuration.ConfigurationHash,
                head.HighWatermark, Hash(ReadBounded(headPath)));
            var fencePath = FencePath(jobId);
            if (File.Exists(fencePath))
            {
                var prior = ReadCanonical<ImportQueueFenceV2>(fencePath);
                if (prior != fence)
                    throw Invalid("The queue fence already belongs to different evidence.");
            }
            else
            {
                WriteNew(fencePath, Serialize(fence));
            }
            return (fence, Hash(ReadBounded(fencePath)));
        }
    }

    public ImportQueueFenceV2 ReadFence(string jobId, string expectedSha256)
    {
        if (!IndexWorkerProtocol.IsJobId(jobId)) throw Invalid("The queue fence job is invalid.");
        ExternalControlProtocol.RequireSha256(expectedSha256, "import_queue.fence_sha256");
        Prepare();
        using (AcquireLock())
        {
            RequireCurrentBinding();
            return ReadFenceLocked(jobId, expectedSha256);
        }
    }

    private ImportQueueFenceV2 ReadFenceLocked(string jobId, string expectedSha256)
    {
        var path = FencePath(jobId);
        var bytes = ReadBounded(path);
        if (Hash(bytes) != expectedSha256)
            throw Invalid("The queue fence changed after Worker handoff.");
        var fence = ReadCanonical<ImportQueueFenceV2>(path);
        if (fence.Schema != FenceSchema || fence.JobId != jobId ||
            fence.ProjectId != configuration.ProjectId ||
            fence.InstanceId != configuration.InstanceId ||
            fence.ConfigHash != configuration.ConfigurationHash ||
            fence.HighWatermark < 0 || fence.HighWatermark > MaximumEntries)
            throw Invalid("The queue fence belongs to another project or configuration.");
        ExternalControlProtocol.RequireSha256(fence.HeadSha256, "import_queue.head_sha256");
        var fencedHead = new ImportQueueHeadV2(
            HeadSchema,
            configuration.ProjectId,
            configuration.InstanceId,
            configuration.ConfigurationHash,
            fence.HighWatermark);
        if (fence.HeadSha256 != Hash(Serialize(fencedHead)))
            throw Invalid("The queue fence does not bind its canonical fenced head.");
        return fence;
    }

    public IReadOnlyList<(ImportObservationV2 Observation, string Sha256)> ReadPending()
    {
        Prepare();
        using (AcquireLock())
        {
            RequireCurrentBinding();
            return ReadPendingLocked(ReadHead(createIfMissing: false));
        }
    }

    private IReadOnlyList<(ImportObservationV2 Observation, string Sha256)> ReadPendingLocked(
        ImportQueueHeadV2 head)
    {
            var pending = new List<(ImportObservationV2, string)>();
            var pendingObserved = false;
            for (long sequence = 1; sequence <= head.HighWatermark; sequence++)
            {
                var observationPath = ObservationPath(sequence);
                var bytes = ReadBounded(observationPath);
                var observation = ReadCanonical<ImportObservationV2>(observationPath);
                ValidateObservation(observation, sequence);
                var digest = Hash(bytes);
                var ackPath = AcknowledgementPath(sequence);
                if (File.Exists(ackPath))
                {
                    if (pendingObserved)
                        throw Invalid("The queue acknowledgement order is not contiguous.");
                    ValidateAcknowledgement(ackPath, sequence, digest);
                    continue;
                }
                pendingObserved = true;
                pending.Add((observation, digest));
            }
            if (Directory.EnumerateFileSystemEntries(observationsRoot).Any(path =>
                    !long.TryParse(Path.GetFileNameWithoutExtension(path), out var sequence) ||
                    sequence < 1 || sequence > head.HighWatermark ||
                    Path.GetFileName(path) != sequence.ToString("D20") + ".json"))
                throw Invalid("The queue contains an unowned or uncommitted observation.");
            if (Directory.EnumerateFileSystemEntries(acknowledgementsRoot).Any(path =>
                    !long.TryParse(Path.GetFileNameWithoutExtension(path), out var sequence) ||
                    sequence < 1 || sequence > head.HighWatermark ||
                    Path.GetFileName(path) != sequence.ToString("D20") + ".json"))
                throw Invalid("The queue contains an unowned acknowledgement.");
            return pending;
    }

    public ImportQueueUpdateStateV2 ObserveUpdateState()
    {
        try
        {
            Prepare();
            using (AcquireLock())
            {
                RequireCurrentBinding();
                var head = ReadHead(createIfMissing: false);
                var pending = ReadPendingLocked(head);
                var applied = pending.Count == 0
                    ? head.HighWatermark
                    : pending[0].Observation.Sequence - 1;
                return new ImportQueueUpdateStateV2(
                    pending.Count == 0
                        ? ImportQueueUpdateStateV2.CaughtUp
                        : ImportQueueUpdateStateV2.Pending,
                    head.HighWatermark,
                    applied).Validate();
            }
        }
        catch (Exception exception) when (exception is
            IOException or UnauthorizedAccessException or ProjectServiceContractException)
        {
            return new ImportQueueUpdateStateV2(
                ImportQueueUpdateStateV2.Unavailable,
                null,
                null).Validate();
        }
    }

    public async Task<int> DrainAfterPublicationAsync(
        Aggregator.ImmutableGenerationPublisher publisher,
        IImportQueueIncrementalSinkV2 sink,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(publisher);
        ArgumentNullException.ThrowIfNull(sink);
        var active = publisher.ReadActive();
        if (active?.CoverageSchema != Aggregator.AggregatorDatabase.MetaCoverageSchema)
            throw Invalid("A v2 baseline must be durable before queue drain.");
        var expectedGeneration = active.Generation;
        var accepted = 0;
        foreach (var (observation, digest) in ReadPending())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = publisher.ReadActive();
            if (current?.Generation != expectedGeneration ||
                current.CoverageSchema != Aggregator.AggregatorDatabase.MetaCoverageSchema)
                throw Invalid("The v2 active generation drifted outside the serial queue chain.");
            ImportQueueOutcomeEvidenceV2 evidence;
            try
            {
                evidence = await sink.AcceptAsync(
                    observation, digest, expectedGeneration, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                exception.Data[FailureObservationSequenceDataKey] = observation.Sequence;
                throw;
            }
            expectedGeneration = AcknowledgeAccepted(
                publisher,
                observation,
                digest,
                expectedGeneration,
                evidence.Path,
                evidence.Sha256);
            accepted++;
        }
        return accepted;
    }

    public void VerifyFence(string jobId, string fenceSha256)
    {
        if (!IndexWorkerProtocol.IsJobId(jobId)) throw Invalid("The queue fence job is invalid.");
        ExternalControlProtocol.RequireSha256(fenceSha256, "import_queue.fence_sha256");
        Prepare();
        using (AcquireLock())
        {
            RequireCurrentBinding();
            var fence = ReadFenceLocked(jobId, fenceSha256);
            var head = ReadHead(createIfMissing: false);
            if (head.HighWatermark < fence.HighWatermark)
                throw Invalid("The queue head regressed below the baseline fence.");
            _ = ReadPendingLocked(head);
        }
    }

    public string AcknowledgeAccepted(
        Aggregator.ImmutableGenerationPublisher publisher,
        ImportObservationV2 observation,
        string observationSha256,
        string parentGeneration,
        string durableOutcomePath,
        string durableOutcomeSha256)
    {
        ArgumentNullException.ThrowIfNull(publisher);
        ArgumentNullException.ThrowIfNull(observation);
        ExternalControlProtocol.RequireSha256(observationSha256, "import_queue.observation_sha256");
        ExternalControlProtocol.RequireSha256(durableOutcomeSha256, "import_queue.outcome_sha256");
        paths.AssertOwned(durableOutcomePath);
        var outcomeBytes = ReadBounded(durableOutcomePath);
        if (Hash(outcomeBytes) != durableOutcomeSha256)
            throw Invalid("The incremental outcome changed before queue acknowledgement.");
        var outcomeSchema = ReadSchema(outcomeBytes, "incremental outcome");
        string successorGeneration;
        if (outcomeSchema == OutcomeSchema)
        {
            var outcome = ReadCanonical<ImportQueueDurableOutcomeV2>(durableOutcomePath);
            if (outcome.Outcome != "accepted" ||
                outcome.Sequence != observation.Sequence ||
                outcome.ObservationSha256 != observationSha256 ||
                outcome.Generation != parentGeneration ||
                publisher.ReadActive()?.Generation != parentGeneration)
                throw Invalid("The legacy incremental outcome does not bind the active observation.");
            successorGeneration = parentGeneration;
        }
        else if (outcomeSchema == SuccessorOutcomeSchema)
        {
            var outcome = ReadCanonical<ImportQueueDurableSuccessorOutcomeV3>(durableOutcomePath);
            if (outcome.Outcome != "accepted" ||
                outcome.Sequence != observation.Sequence ||
                outcome.ObservationSha256 != observationSha256 ||
                outcome.ParentGeneration == outcome.SuccessorGeneration ||
                (outcome.ParentGeneration != parentGeneration &&
                    outcome.SuccessorGeneration != parentGeneration) ||
                !IsGeneration(outcome.ParentGeneration) ||
                !IsGeneration(outcome.SuccessorGeneration) ||
                publisher.ReadActive() is not { } current ||
                current.Generation != outcome.SuccessorGeneration ||
                current.CoverageSchema != Aggregator.AggregatorDatabase.MetaCoverageSchema)
                throw Invalid("The successor outcome does not bind the active publication chain.");
            successorGeneration = outcome.SuccessorGeneration;
        }
        else
        {
            throw Invalid("The incremental outcome schema is unsupported.");
        }
        using (AcquireLock())
        {
            RequireCurrentBinding();
            var bytes = ReadBounded(ObservationPath(observation.Sequence));
            if (Hash(bytes) != observationSha256 ||
                !bytes.AsSpan().SequenceEqual(Serialize(observation)))
                throw Invalid("The queued observation changed before acknowledgement.");
            var ackPath = AcknowledgementPath(observation.Sequence);
            if (File.Exists(ackPath))
            {
                if (!ReadBounded(ackPath).AsSpan().SequenceEqual(outcomeBytes))
                    throw Invalid("The queue sequence already has a different acknowledgement.");
                return successorGeneration;
            }
            WriteNew(ackPath, outcomeBytes);
        }
        return successorGeneration;
    }

    private void ValidateAcknowledgement(
        string path,
        long sequence,
        string observationSha256)
    {
        var bytes = ReadBounded(path);
        var schema = ReadSchema(bytes, "queue acknowledgement");
        if (schema == OutcomeSchema)
        {
            var value = ReadCanonical<ImportQueueDurableOutcomeV2>(path);
            if (value.Sequence != sequence ||
                value.ObservationSha256 != observationSha256 ||
                value.Outcome != "accepted" ||
                !IsGeneration(value.Generation))
                throw Invalid("The queue acknowledgement is not a durable matching outcome.");
            return;
        }
        if (schema == SuccessorOutcomeSchema)
        {
            var value = ReadCanonical<ImportQueueDurableSuccessorOutcomeV3>(path);
            if (value.Sequence != sequence ||
                value.ObservationSha256 != observationSha256 ||
                value.Outcome != "accepted" ||
                value.ParentGeneration == value.SuccessorGeneration ||
                !IsGeneration(value.ParentGeneration) ||
                !IsGeneration(value.SuccessorGeneration))
                throw Invalid("The queue successor acknowledgement is invalid.");
            return;
        }
        throw Invalid("The queue acknowledgement schema is unsupported.");
    }

    private static string ReadSchema(byte[] canonicalBytes, string description)
    {
        try
        {
            StrictJson.RejectDuplicateProperties(
                canonicalBytes.AsSpan(0, canonicalBytes.Length - 1));
            using var document = JsonDocument.Parse(
                canonicalBytes.AsMemory(0, canonicalBytes.Length - 1));
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("schema", out var schema) ||
                schema.ValueKind != JsonValueKind.String ||
                schema.GetString() is not { } value)
                throw Invalid(description + " has no schema identity.");
            return value;
        }
        catch (JsonException exception)
        {
            throw Invalid(description + " is malformed.", exception);
        }
    }

    private void ValidateObservation(ImportObservationV2 value, long sequence)
    {
        if (value.Schema != ObservationSchema || value.Sequence != sequence ||
            value.ProjectId != configuration.ProjectId ||
            value.InstanceId != configuration.InstanceId ||
            value.ConfigHash != configuration.ConfigurationHash ||
            value.Imported == null || value.Deleted == null || value.Moved == null ||
            (long)value.Imported.Count + value.Deleted.Count + value.Moved.Count is < 1 or > 4096 ||
            !value.Imported.SequenceEqual(value.Imported.OrderBy(path => path, StringComparer.Ordinal)) ||
            !value.Deleted.SequenceEqual(value.Deleted.OrderBy(path => path, StringComparer.Ordinal)) ||
            value.Imported.Distinct(StringComparer.Ordinal).Count() != value.Imported.Count ||
            value.Deleted.Distinct(StringComparer.Ordinal).Count() != value.Deleted.Count ||
            value.Moved.Any(move => move == null || move.FromPath == move.ToPath) ||
            !value.Moved.SequenceEqual(value.Moved.OrderBy(move => move.FromPath,
                    StringComparer.Ordinal).ThenBy(move => move.ToPath, StringComparer.Ordinal)) ||
            value.Moved.Select(move => move.FromPath + "\n" + move.ToPath)
                .Distinct(StringComparer.Ordinal).Count() != value.Moved.Count)
            throw Invalid("The queued import observation has invalid identity or ordering.");
        foreach (var path in value.Imported.Concat(value.Deleted).Concat(
                     value.Moved.SelectMany(move => new[] { move.FromPath, move.ToPath })))
        {
            var canonical = ManifestInvariant.NormalizeResourcePath(path);
            if (canonical != path ||
                !configuration.Roots.Any(root => ManifestInvariant.IsUnder(path, root)) ||
                new ProductionExcludeMatcher(configuration.Excludes).IsExcluded(path))
                throw Invalid("The queued import path crossed the frozen scope.");
        }
    }

    private ImportQueueHeadV2 ReadHead(bool createIfMissing)
    {
        if (!File.Exists(headPath))
        {
            if (!createIfMissing) throw Invalid("The v2 import queue head is unavailable.");
            if (Directory.EnumerateFileSystemEntries(observationsRoot).Any())
                throw Invalid("The v2 import queue lost its head.");
            WriteNew(headPath, Serialize(new ImportQueueHeadV2(
                HeadSchema, configuration.ProjectId, configuration.InstanceId,
                configuration.ConfigurationHash, 0)));
        }
        var head = ReadCanonical<ImportQueueHeadV2>(headPath);
        if (head.Schema != HeadSchema || head.ProjectId != configuration.ProjectId ||
            head.InstanceId != configuration.InstanceId ||
            head.ConfigHash != configuration.ConfigurationHash ||
            head.HighWatermark is < 0 or > MaximumEntries)
            throw Invalid("The v2 import queue head has incompatible ownership.");
        return head;
    }

    private void Prepare()
    {
        foreach (var path in new[] { root, observationsRoot, fencesRoot, acknowledgementsRoot })
        {
            AssertOwned(path);
            Directory.CreateDirectory(path);
            AssertOwned(path);
        }
    }

    private void RequireCurrentBinding()
    {
        var active = new ExternalControlStore(paths).ReadFormalConfiguration();
        if (active.ProjectId != configuration.ProjectId ||
            active.InstanceId != configuration.InstanceId ||
            active.ConfigurationHash != configuration.ConfigurationHash)
        {
            throw Invalid(
                "The active project binding changed before import queue consumption.");
        }
    }

    private string FencePath(string jobId) => Owned(Path.Combine(fencesRoot, jobId + ".json"));
    private string ObservationPath(long sequence) => Owned(Path.Combine(
        observationsRoot, sequence.ToString("D20") + ".json"));
    private string AcknowledgementPath(long sequence) => Owned(Path.Combine(
        acknowledgementsRoot, sequence.ToString("D20") + ".json"));
    private string Owned(string path) { AssertOwned(path); return path; }

    private void AssertOwned(string path)
    {
        var full = Path.GetFullPath(path);
        var project = Path.GetFullPath(paths.ProjectRoot).TrimEnd('\\', '/');
        var generated = Path.GetFullPath(paths.GeneratedRoot).TrimEnd('\\', '/');
        if (!full.StartsWith(generated + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
            throw Invalid("The import queue escaped project-local generated storage.");
        var current = project;
        foreach (var segment in Path.GetRelativePath(project, full).Split(
                     Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if ((File.Exists(current) || Directory.Exists(current)) &&
                (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw Invalid("The import queue crossed a reparse point.");
        }
    }

    private FileStream AcquireLock()
    {
        AssertOwned(lockPath);
        for (var attempt = 0; attempt < 20; attempt++)
        {
            try { return new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException exception) when ((exception.HResult & 0xffff) is 32 or 33)
            {
                if (attempt == 19) throw;
                Thread.Sleep(10);
            }
        }
        throw Invalid("The import queue lock is unavailable.");
    }

    private T ReadCanonical<T>(string path)
    {
        var bytes = ReadBounded(path);
        StrictJson.RejectDuplicateProperties(bytes.AsSpan(0, bytes.Length - 1));
        T value;
        try { value = JsonSerializer.Deserialize<T>(bytes.AsSpan(0, bytes.Length - 1), Options)!; }
        catch (JsonException exception) { throw Invalid("The import queue JSON is malformed.", exception); }
        if (value == null || !bytes.AsSpan().SequenceEqual(Serialize(value)))
            throw Invalid("The import queue JSON is not canonical.");
        return value;
    }

    private byte[] ReadBounded(string path)
    {
        AssertOwned(path);
        var info = new FileInfo(path);
        if (!info.Exists || info.Length is < 2 or > MaximumObservationBytes)
            throw Invalid("The import queue evidence is missing or oversized.");
        var bytes = File.ReadAllBytes(path);
        if (bytes[^1] != (byte)'\n') throw Invalid("The import queue evidence lacks its canonical terminator.");
        return bytes;
    }

    private void WriteNew(string path, byte[] bytes)
    {
        AssertOwned(path);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew,
                       FileAccess.Write, FileShare.None, 16 * 1024, FileOptions.WriteThrough))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    private static byte[] Serialize<T>(T value)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(value, Options);
        var bytes = new byte[json.Length + 1];
        json.CopyTo(bytes, 0);
        bytes[^1] = (byte)'\n';
        return bytes;
    }

    private static string Hash(byte[] bytes) =>
        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static bool IsGeneration(string value)
    {
        try
        {
            Aggregator.GenerationControlDocument.RequireGeneration(value);
            return true;
        }
        catch (Aggregator.PublicationContractException)
        {
            return false;
        }
    }

    private static ProjectServiceContractException Invalid(string message, Exception? inner = null) =>
        new("full_rebuild_import_queue_invalid", message, inner);
}
