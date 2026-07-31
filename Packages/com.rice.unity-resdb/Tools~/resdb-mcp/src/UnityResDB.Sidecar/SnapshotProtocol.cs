using System.Security.Cryptography;
using System.Text;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar;

internal sealed record PayloadDescriptor(
    string FileName,
    long RecordCount,
    long ByteCount,
    string Sha256)
{
    public static PayloadDescriptor Parse(object value, string expectedFileName, string context)
    {
        var root = UnityResDBJson.RequireObject(value, context);
        UnityResDBJson.RequireExactMembers(
            root,
            context,
            "byte_count",
            "file",
            "record_count",
            "sha256");
        var fileName = UnityResDBJson.RequireString(root, "file", context);
        if (!string.Equals(fileName, expectedFileName, StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                context + ".file must equal '" + expectedFileName + "'.");
        }

        return new PayloadDescriptor(
            fileName,
            UnityResDBProtocol.RequireSafeInteger(root, "record_count", context),
            UnityResDBProtocol.RequireSafeInteger(root, "byte_count", context),
            UnityResDBProtocol.RequireSha256(root, "sha256", context));
    }

    public IDictionary<string, object> ToJsonObject()
    {
        return UnityResDBJson.Object(
            UnityResDBJson.Member("file", FileName),
            UnityResDBJson.Member("record_count", RecordCount),
            UnityResDBJson.Member("byte_count", ByteCount),
            UnityResDBJson.Member("sha256", Sha256));
    }
}

internal sealed record SnapshotManifest(
    string ProducerVersion,
    string ProjectId,
    string InstanceId,
    string SettingsHash,
    CoverageContract Coverage,
    string Generation,
    string CreatedUtc,
    PayloadDescriptor Assets,
    PayloadDescriptor DependencyEdges)
{
    public int ProtocolSchemaVersion => Coverage.ProtocolSchemaVersion;

    public static SnapshotManifest ParseCanonical(byte[] bytes)
    {
        const string context = "snapshot";
        var root = UnityResDBProtocol.ParseCanonicalObject(bytes, context);
        UnityResDBJson.RequireExactMembers(
            root,
            context,
            "assets",
            "coverage",
            "created_utc",
            "dependency_edges",
            "generation",
            "instance_id",
            "manifest_type",
            "producer_version",
            "project_id",
            "protocol_schema_version",
            "sequence",
            "settings_hash",
            "snapshot_kind");
        UnityResDBProtocol.RequireConstant(root, "manifest_type", "snapshot", context);
        var protocolSchemaVersion = UnityResDBProtocol.RequireSupportedSchemaVersion(
            root,
            "protocol_schema_version",
            context);
        UnityResDBProtocol.RequireConstant(root, "snapshot_kind", "complete", context);
        UnityResDBProtocol.RequireConstant(root, "sequence", 0, context);
        var coverage = CoverageContract.ParseManifest(
            UnityResDBJson.RequireMember(root, "coverage", context));
        if (protocolSchemaVersion != coverage.ProtocolSchemaVersion)
        {
            throw new InvalidDataException(
                "Snapshot protocol_schema_version does not match its coverage version.");
        }

        var settingsHash = UnityResDBProtocol.RequireSha256(root, "settings_hash", context);
        if (!string.Equals(
                coverage.ComputeSettingsHash(),
                settingsHash,
                StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "Snapshot coverage does not reproduce its settings_hash.");
        }

        return new SnapshotManifest(
            UnityResDBProtocol.RequireVersion(
                UnityResDBJson.RequireString(root, "producer_version", context),
                context + ".producer_version"),
            UnityResDBProtocol.RequireUuidV4(root, "project_id", context),
            UnityResDBProtocol.RequireSha256(root, "instance_id", context),
            settingsHash,
            coverage,
            UnityResDBProtocol.RequireUuidV4(root, "generation", context),
            UnityResDBProtocol.RequireCreatedUtc(
                UnityResDBJson.RequireString(root, "created_utc", context),
                context + ".created_utc"),
            PayloadDescriptor.Parse(
                UnityResDBJson.RequireMember(root, "assets", context),
                "assets.jsonl",
                context + ".assets"),
            PayloadDescriptor.Parse(
                UnityResDBJson.RequireMember(root, "dependency_edges", context),
                "edges.jsonl",
                context + ".dependency_edges"));
    }

    public IDictionary<string, object> ToJsonObject()
    {
        return UnityResDBJson.Object(
            UnityResDBJson.Member("manifest_type", "snapshot"),
            UnityResDBJson.Member("protocol_schema_version", ProtocolSchemaVersion),
            UnityResDBJson.Member("producer_version", ProducerVersion),
            UnityResDBJson.Member("project_id", ProjectId),
            UnityResDBJson.Member("instance_id", InstanceId),
            UnityResDBJson.Member("settings_hash", SettingsHash),
            UnityResDBJson.Member("coverage", Coverage.ToJsonObject()),
            UnityResDBJson.Member("generation", Generation),
            UnityResDBJson.Member("created_utc", CreatedUtc),
            UnityResDBJson.Member("snapshot_kind", "complete"),
            UnityResDBJson.Member("sequence", 0),
            UnityResDBJson.Member("assets", Assets.ToJsonObject()),
            UnityResDBJson.Member("dependency_edges", DependencyEdges.ToJsonObject()));
    }
}

internal sealed record ProducerActive(
    string Generation,
    string SettingsHash,
    string SnapshotManifestSha256,
    long ProducedSequence,
    string HeadManifestSha256)
{
    public static ProducerActive Parse(object value)
    {
        const string context = "producer_state.active";
        var root = UnityResDBJson.RequireObject(value, context);
        UnityResDBJson.RequireExactMembers(
            root,
            context,
            "generation",
            "head_manifest_sha256",
            "produced_sequence",
            "settings_hash",
            "snapshot_manifest_sha256");
        var result = new ProducerActive(
            UnityResDBProtocol.RequireUuidV4(root, "generation", context),
            UnityResDBProtocol.RequireSha256(root, "settings_hash", context),
            UnityResDBProtocol.RequireSha256(root, "snapshot_manifest_sha256", context),
            UnityResDBProtocol.RequireSafeInteger(root, "produced_sequence", context),
            UnityResDBProtocol.RequireSha256(root, "head_manifest_sha256", context));
        if (result.ProducedSequence == 0 && !string.Equals(
                result.HeadManifestSha256,
                result.SnapshotManifestSha256,
                StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "A sequence-zero producer head must equal the snapshot manifest hash.");
        }

        return result;
    }
}

internal sealed record ProducerState(
    int ProtocolSchemaVersion,
    string ProducerVersion,
    string ProjectId,
    string InstanceId,
    string SettingsHash,
    string Phase,
    bool Dirty,
    long PendingCount,
    ProducerActive? Active,
    string? StagingGeneration,
    string? LastError)
{
    private static readonly HashSet<string> ValidPhases = new(
        new[] { "building", "reconciling", "ready", "failed", "resource_limit" },
        StringComparer.Ordinal);

    public static ProducerState ParseCanonical(byte[] bytes)
    {
        const string context = "producer_state";
        var root = UnityResDBProtocol.ParseCanonicalObject(bytes, context);
        UnityResDBJson.RequireExactMembers(
            root,
            context,
            "active",
            "dirty",
            "instance_id",
            "last_error",
            "pending_count",
            "phase",
            "producer_version",
            "project_id",
            "protocol_schema_version",
            "settings_hash",
            "staging_generation",
            "state_type");
        UnityResDBProtocol.RequireConstant(root, "state_type", "producer", context);
        var protocolSchemaVersion = UnityResDBProtocol.RequireSupportedSchemaVersion(
            root,
            "protocol_schema_version",
            context);
        var phase = UnityResDBJson.RequireString(root, "phase", context);
        if (!ValidPhases.Contains(phase))
        {
            throw new InvalidDataException("Unsupported producer phase: " + phase + ".");
        }

        var activeValue = UnityResDBJson.RequireMember(root, "active", context);
        var stagingValue = UnityResDBJson.RequireMember(root, "staging_generation", context);
        var errorValue = UnityResDBJson.RequireMember(root, "last_error", context);
        var active = activeValue == null ? null : ProducerActive.Parse(activeValue);
        var staging = stagingValue == null
            ? null
            : RequireNullableString(stagingValue, context + ".staging_generation");
        if (staging != null)
        {
            UnityResDBProtocol.RequireUuidV4(staging, context + ".staging_generation");
        }

        var lastError = errorValue == null
            ? null
            : RequireNullableString(errorValue, context + ".last_error");
        if (lastError is { Length: 0 } || lastError?.Length > UnityResDBProtocol.MaxErrorLength)
        {
            throw new InvalidDataException(
                "producer_state.last_error must contain between 1 and 4096 characters.");
        }

        var result = new ProducerState(
            protocolSchemaVersion,
            UnityResDBProtocol.RequireVersion(
                UnityResDBJson.RequireString(root, "producer_version", context),
                context + ".producer_version"),
            UnityResDBProtocol.RequireUuidV4(root, "project_id", context),
            UnityResDBProtocol.RequireSha256(root, "instance_id", context),
            UnityResDBProtocol.RequireSha256(root, "settings_hash", context),
            phase,
            UnityResDBJson.RequireBoolean(root, "dirty", context),
            UnityResDBProtocol.RequireSafeInteger(root, "pending_count", context),
            active,
            staging,
            lastError);
        result.ValidateInvariants();
        return result;
    }

    private static string RequireNullableString(object value, string context)
    {
        if (value is not string result)
        {
            throw new InvalidDataException(context + " must be a string or null.");
        }

        return result.Normalize(NormalizationForm.FormC);
    }

    private void ValidateInvariants()
    {
        if (Active != null && StagingGeneration != null && string.Equals(
                Active.Generation,
                StagingGeneration,
                StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "staging_generation must differ from the published active generation.");
        }

        if (string.Equals(Phase, "ready", StringComparison.Ordinal))
        {
            if (Active == null)
            {
                throw new InvalidDataException("A ready producer state requires an active snapshot.");
            }

            if (!string.Equals(Active.SettingsHash, SettingsHash, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "A ready producer active settings_hash must equal the target settings_hash.");
            }
        }

        if (string.Equals(Phase, "resource_limit", StringComparison.Ordinal) &&
            LastError == null)
        {
            throw new InvalidDataException(
                "A resource_limit producer state requires diagnostic last_error.");
        }
    }
}

internal sealed record AssetRecord(
    string Guid,
    string Path,
    string NormalizedPath,
    string Name,
    string NormalizedName,
    string Extension,
    string MainType,
    string ImporterType,
    IReadOnlyList<string> Labels,
    AssetNodeRole NodeRole,
    int ProtocolSchemaVersion)
{
    public AssetRecord(
        string guid,
        string path,
        string normalizedPath,
        string name,
        string normalizedName,
        string extension,
        string mainType,
        string importerType,
        IReadOnlyList<string> labels)
        : this(
            guid,
            path,
            normalizedPath,
            name,
            normalizedName,
            extension,
            mainType,
            importerType,
            labels,
            AssetNodeRole.Resource,
            UnityResDBProtocol.LegacySchemaVersion)
    {
    }

    public static AssetRecord Parse(
        IDictionary<string, object> root,
        string context,
        CoverageContract coverage)
    {
        if (coverage.ProtocolSchemaVersion == UnityResDBProtocol.LegacySchemaVersion)
        {
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "extension",
                "guid",
                "importer_type",
                "labels",
                "main_type",
                "name",
                "normalized_path",
                "path",
                "record_type",
                "state");
        }
        else
        {
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "extension",
                "guid",
                "importer_type",
                "labels",
                "main_type",
                "name",
                "node_role",
                "normalized_path",
                "path",
                "record_type",
                "state");
        }

        UnityResDBProtocol.RequireConstant(root, "record_type", "asset", context);
        UnityResDBProtocol.RequireConstant(root, "state", "present", context);
        var guid = UnityResDBJson.RequireString(root, "guid", context);
        RequireUnityGuid(guid, context + ".guid");
        var path = UnityResDBJson.RequireString(root, "path", context);
        UnityResDBProtocol.RequireAssetPath(path, context + ".path");
        var normalizedPath = UnityResDBJson.RequireString(root, "normalized_path", context);
        var expectedNormalizedPath = path.Normalize(NormalizationForm.FormC).ToLowerInvariant();
        if (!string.Equals(normalizedPath, expectedNormalizedPath, StringComparison.Ordinal))
        {
            throw new InvalidDataException(context + ".normalized_path does not match path.");
        }

        var extension = UnityResDBJson.RequireString(root, "extension", context);
        if (!string.Equals(extension, System.IO.Path.GetExtension(path).ToLowerInvariant(), StringComparison.Ordinal))
        {
            throw new InvalidDataException(context + ".extension does not match path.");
        }

        if (extension.Length > 0)
        {
            UnityResDBProtocol.RequireExtension(extension, context + ".extension");
        }

        var mainType = UnityResDBJson.RequireString(root, "main_type", context);
        var importerType = UnityResDBJson.RequireString(root, "importer_type", context);
        UnityResDBProtocol.RequireTypeId(mainType, context + ".main_type");
        UnityResDBProtocol.RequireTypeId(importerType, context + ".importer_type");
        var nodeRole = AssetNodeRole.Resource;
        if (coverage.ProtocolSchemaVersion == UnityResDBProtocol.ReferenceTargetSchemaVersion)
        {
            var rawNodeRole = UnityResDBJson.RequireString(root, "node_role", context);
            nodeRole = rawNodeRole switch
            {
                "resource" => AssetNodeRole.Resource,
                "reference_target" => AssetNodeRole.ReferenceTarget,
                _ => throw new InvalidDataException(context + ".node_role is invalid.")
            };
        }

        var labels = UnityResDBProtocol.RequireSortedStrings(
            root,
            "labels",
            context,
            (label, labelContext) =>
            {
                if (label.Length == 0)
                {
                    throw new InvalidDataException(labelContext + " must not be empty.");
                }
            });
        var name = UnityResDBJson.RequireString(root, "name", context);
        var result = FromStored(
            guid,
            path,
            normalizedPath,
            name,
            name.Normalize(NormalizationForm.FormC).ToLowerInvariant(),
            extension,
            mainType,
            importerType,
            Array.AsReadOnly(labels),
            coverage);
        if (result.NodeRole != nodeRole)
        {
            throw new InvalidDataException(context + ".node_role does not match asset identity.");
        }

        return result;
    }

    public static AssetRecord FromStored(
        string guid,
        string path,
        string normalizedPath,
        string name,
        string normalizedName,
        string extension,
        string mainType,
        string importerType,
        IReadOnlyList<string> labels,
        CoverageContract coverage)
    {
        ArgumentNullException.ThrowIfNull(coverage);
        if (!coverage.TryClassifyNode(path, mainType, importerType, out var nodeRole))
        {
            throw new InvalidDataException("Stored asset is outside its manifest coverage.");
        }

        if (coverage.ProtocolSchemaVersion == UnityResDBProtocol.ReferenceTargetSchemaVersion)
        {
            var expectedName = System.IO.Path.GetFileNameWithoutExtension(path)
                .Normalize(NormalizationForm.FormC);
            if (!string.Equals(name, expectedName, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Stored asset name must be the canonical path-derived file name.");
            }

            if (labels.Count != 0)
            {
                throw new InvalidDataException(
                    "Stored asset labels must be empty under protocol v2 coverage.");
            }
        }

        return new AssetRecord(
            guid,
            path,
            normalizedPath,
            name,
            normalizedName,
            extension,
            mainType,
            importerType,
            labels,
            nodeRole,
            coverage.ProtocolSchemaVersion);
    }

    public IDictionary<string, object> ToJsonObject()
    {
        var result = UnityResDBJson.Object(
            UnityResDBJson.Member("record_type", "asset"),
            UnityResDBJson.Member("guid", Guid),
            UnityResDBJson.Member("path", Path),
            UnityResDBJson.Member("normalized_path", NormalizedPath),
            UnityResDBJson.Member("name", Name),
            UnityResDBJson.Member("extension", Extension),
            UnityResDBJson.Member("main_type", MainType),
            UnityResDBJson.Member("importer_type", ImporterType),
            UnityResDBJson.Member("labels", UnityResDBJson.Array(Labels)),
            UnityResDBJson.Member("state", "present"));
        if (ProtocolSchemaVersion == UnityResDBProtocol.ReferenceTargetSchemaVersion)
        {
            result.Add(
                "node_role",
                NodeRole == AssetNodeRole.Resource ? "resource" : "reference_target");
        }

        return result;
    }

    public static void RequireUnityGuid(string value, string context)
    {
        if (value.Length != 32 || value.Any(character =>
                (character < '0' || character > '9') &&
                (character < 'a' || character > 'f')))
        {
            throw new InvalidDataException(context + " is not a lowercase Unity GUID.");
        }
    }
}

internal sealed record DependencyEdge(string SourceGuid, string TargetGuid)
{
    public static DependencyEdge Parse(IDictionary<string, object> root, string context)
    {
        UnityResDBJson.RequireExactMembers(
            root,
            context,
            "record_type",
            "relation_kind",
            "source_guid",
            "target_guid");
        UnityResDBProtocol.RequireConstant(root, "record_type", "dependency_edge", context);
        UnityResDBProtocol.RequireConstant(
            root,
            "relation_kind",
            "asset_database_direct",
            context);
        var sourceGuid = UnityResDBJson.RequireString(root, "source_guid", context);
        var targetGuid = UnityResDBJson.RequireString(root, "target_guid", context);
        AssetRecord.RequireUnityGuid(sourceGuid, context + ".source_guid");
        AssetRecord.RequireUnityGuid(targetGuid, context + ".target_guid");
        return new DependencyEdge(sourceGuid, targetGuid);
    }

    public IDictionary<string, object> ToJsonObject()
    {
        return UnityResDBJson.Object(
            UnityResDBJson.Member("record_type", "dependency_edge"),
            UnityResDBJson.Member("source_guid", SourceGuid),
            UnityResDBJson.Member("target_guid", TargetGuid),
            UnityResDBJson.Member("relation_kind", "asset_database_direct"));
    }
}

internal interface ISnapshotImportObserver
{
    void BeginSnapshotAssetRecord();

    void BeginSnapshotEdgeRecord();

    void EndSnapshotRecord();

    void BeginDeltaOperationPass();

    void BeginDeltaOperationRecord();

    void EndDeltaOperationRecord();

    void MarkGraphMaterialized();
}

internal sealed class ValidatedSnapshot
{
    private const int StreamBufferSize = 64 * 1024;

    private readonly ISnapshotImportObserver? importObserver;

    public ValidatedSnapshot(
        ProjectContext project,
        byte[] producerStateBytes,
        ProducerState producerState,
        SnapshotManifest manifest,
        string manifestSha256,
        string assetsPath,
        string edgesPath,
        IReadOnlyList<ValidatedDelta> deltas,
        ISnapshotImportObserver? importObserver = null)
    {
        Project = project;
        ProducerStateBytes = producerStateBytes;
        ProducerState = producerState;
        Manifest = manifest;
        ManifestSha256 = manifestSha256;
        AssetsPath = assetsPath;
        EdgesPath = edgesPath;
        Deltas = deltas;
        this.importObserver = importObserver;
    }

    public ProjectContext Project { get; }

    public byte[] ProducerStateBytes { get; }

    public ProducerState ProducerState { get; }

    public SnapshotManifest Manifest { get; }

    public string ManifestSha256 { get; }

    public string AssetsPath { get; }

    public string EdgesPath { get; }

    public IReadOnlyList<ValidatedDelta> Deltas { get; }

    public ProducerActive Active => ProducerState.Active ?? throw new InvalidDataException(
        "Validated producer graph has no active pointer.");

    public string GetHeadManifestSha256(long sequence)
    {
        if (sequence < 0 || sequence > Active.ProducedSequence)
        {
            throw new ArgumentOutOfRangeException(nameof(sequence));
        }

        return sequence == 0
            ? ManifestSha256
            : Deltas[checked((int)sequence - 1)].ManifestSha256;
    }

    public void ForEachAsset(Action<AssetRecord> callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        string? previousGuid = null;
        ParsePayloadRecords(
            Project,
            AssetsPath,
            Manifest.Assets,
            "snapshot assets",
            (root, context) =>
            {
                var asset = AssetRecord.Parse(root, context, Manifest.Coverage);
                if (previousGuid != null && string.CompareOrdinal(previousGuid, asset.Guid) >= 0)
                {
                    throw new InvalidDataException(
                        "Snapshot assets are not strictly ordered by GUID.");
                }

                previousGuid = asset.Guid;
                importObserver?.BeginSnapshotAssetRecord();
                try
                {
                    callback(asset);
                }
                finally
                {
                    importObserver?.EndSnapshotRecord();
                }
            });
    }

    public void ForEachEdge(Action<DependencyEdge> callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        DependencyEdge? previousEdge = null;
        ParsePayloadRecords(
            Project,
            EdgesPath,
            Manifest.DependencyEdges,
            "snapshot dependency edges",
            (root, context) =>
            {
                var edge = DependencyEdge.Parse(root, context);
                if (string.Equals(edge.SourceGuid, edge.TargetGuid, StringComparison.Ordinal) ||
                    previousEdge != null && CompareEdges(previousEdge, edge) >= 0)
                {
                    throw new InvalidDataException(
                        "Snapshot dependency edges are self-referential or unordered.");
                }

                previousEdge = edge;
                importObserver?.BeginSnapshotEdgeRecord();
                try
                {
                    callback(edge);
                }
                finally
                {
                    importObserver?.EndSnapshotRecord();
                }
            });
    }

    public void EnsureProducerStateStable()
    {
        ValidatePayloadDescriptor(Project, AssetsPath, Manifest.Assets, "snapshot assets");
        ValidatePayloadDescriptor(
            Project,
            EdgesPath,
            Manifest.DependencyEdges,
            "snapshot dependency edges");
        foreach (var delta in Deltas)
        {
            var directory = UnityResDBAtomicFile.RequireUnder(
                Project.ResDbRoot,
                System.IO.Path.Combine(
                    Project.ResDbRoot,
                    "export",
                    "deltas",
                    delta.Manifest.Generation,
                    delta.Manifest.ToSequence.ToString(
                        System.Globalization.CultureInfo.InvariantCulture)),
                "stable delta sequence");
            var manifestPath = UnityResDBAtomicFile.RequireUnder(
                Project.ResDbRoot,
                System.IO.Path.Combine(directory, "manifest.json"),
                "stable delta manifest");
            var manifestBytes = ReadImmutableFile(
                Project,
                manifestPath,
                "stable delta manifest");
            if (!string.Equals(
                UnityResDBJson.Sha256Hex(manifestBytes),
                delta.ManifestSha256,
                StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Delta manifest changed while the consumer revision was being built.");
            }

            var operationsPath = RequirePayloadPath(
                Project,
                directory,
                delta.Manifest.Operations,
                "stable delta operations");
            ValidatePayloadDescriptor(
                Project,
                operationsPath,
                delta.Manifest.Operations,
                "stable delta operations");
        }

        var path = GetProducerStatePath(Project);
        var observed = ReadAtomicPointer(Project, path, "producer state");
        if (!ProducerStateBytes.SequenceEqual(observed))
        {
            throw new InvalidDataException(
                "Producer state changed while the consumer generation was being built.");
        }
    }

    public static ValidatedSnapshot ReadActive(
        ProjectContext project,
        ISnapshotImportObserver? importObserver = null)
    {
        var statePath = GetProducerStatePath(project);
        RequireSafePath(project, statePath, "producer state");
        if (!File.Exists(statePath))
        {
            throw new InvalidOperationException(
                "No producer state exists for the selected project checkout.");
        }

        var selectedStateBytes = ReadAtomicPointer(project, statePath, "producer state");
        var state = ProducerState.ParseCanonical(selectedStateBytes);
        if (!string.Equals(state.ProjectId, project.Settings.ProjectId, StringComparison.Ordinal) ||
            !string.Equals(state.InstanceId, project.Settings.InstanceId, StringComparison.Ordinal) ||
            !string.Equals(state.SettingsHash, project.Settings.SettingsHash, StringComparison.Ordinal) ||
            state.ProtocolSchemaVersion != project.Settings.ProtocolSchemaVersion)
        {
            throw new InvalidDataException(
                "Producer state does not match the explicit project, checkout, or tracked settings.");
        }

        var active = state.Active ?? throw new InvalidOperationException(
            "Producer state has no active complete snapshot.");
        var generationDirectory = UnityResDBAtomicFile.RequireUnder(
            project.ResDbRoot,
            Path.Combine(
                project.ResDbRoot,
                "export",
                "snapshots",
                active.Generation),
            "active snapshot generation");
        RequireSafePath(project, generationDirectory, "active snapshot generation");
        if (!Directory.Exists(generationDirectory))
        {
            throw new InvalidDataException(
                "Producer active references a missing snapshot generation directory.");
        }

        var manifestPath = UnityResDBAtomicFile.RequireUnder(
            project.ResDbRoot,
            Path.Combine(generationDirectory, "manifest.json"),
            "active snapshot manifest");
        var manifestBytes = ReadImmutableFile(project, manifestPath, "active snapshot manifest");
        var manifestSha256 = UnityResDBJson.Sha256Hex(manifestBytes);
        if (!string.Equals(
                manifestSha256,
                active.SnapshotManifestSha256,
                StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "Active snapshot manifest hash does not match producer state.");
        }

        var manifest = SnapshotManifest.ParseCanonical(manifestBytes);
        if (!string.Equals(manifest.ProjectId, state.ProjectId, StringComparison.Ordinal) ||
            !string.Equals(manifest.InstanceId, state.InstanceId, StringComparison.Ordinal) ||
            !string.Equals(manifest.SettingsHash, active.SettingsHash, StringComparison.Ordinal) ||
            !string.Equals(manifest.Generation, active.Generation, StringComparison.Ordinal) ||
            manifest.ProtocolSchemaVersion != state.ProtocolSchemaVersion ||
            !manifest.Coverage.ToCanonicalBytes().SequenceEqual(
                project.Settings.Coverage.ToCanonicalBytes()))
        {
            throw new InvalidDataException(
                "Active snapshot manifest identity does not match its producer pointer.");
        }

        if (manifest.ProtocolSchemaVersion == UnityResDBProtocol.ReferenceTargetSchemaVersion &&
            active.ProducedSequence != 0)
        {
            throw new InvalidDataException(
                "Protocol v2 producer snapshots must be replaced atomically at sequence zero.");
        }

        var assetsPath = RequirePayloadPath(
            project,
            generationDirectory,
            manifest.Assets,
            "snapshot assets");
        var edgesPath = RequirePayloadPath(
            project,
            generationDirectory,
            manifest.DependencyEdges,
            "snapshot dependency edges");
        ValidatePayloadDescriptor(project, assetsPath, manifest.Assets, "snapshot assets");
        ValidatePayloadDescriptor(
            project,
            edgesPath,
            manifest.DependencyEdges,
            "snapshot dependency edges");

        var deltas = new List<ValidatedDelta>();
        if (active.ProducedSequence > SidecarResourceLimits.MaximumDeltaChainLength)
        {
            throw new InvalidDataException(
                "Producer delta chain exceeds the bounded sidecar import limit; " +
                "publish a replacement sequence-zero snapshot.");
        }

        var previousHead = manifestSha256;
        for (long sequence = 1; sequence <= active.ProducedSequence; sequence++)
        {
            var deltaDirectory = UnityResDBAtomicFile.RequireUnder(
                project.ResDbRoot,
                Path.Combine(
                    project.ResDbRoot,
                    "export",
                    "deltas",
                    active.Generation,
                    sequence.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                "active delta sequence");
            RequireSafePath(project, deltaDirectory, "active delta sequence");
            if (!Directory.Exists(deltaDirectory))
            {
                throw new InvalidDataException(
                    "Producer active delta chain contains a missing sequence.");
            }

            var entries = Directory.EnumerateFileSystemEntries(deltaDirectory)
                .Select(Path.GetFileName)
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
            if (!entries.SequenceEqual(
                new[] { "manifest.json", "operations.jsonl" },
                StringComparer.Ordinal))
            {
                throw new InvalidDataException(
                    "Active delta sequence contains missing or unexpected files.");
            }

            var deltaManifestPath = UnityResDBAtomicFile.RequireUnder(
                project.ResDbRoot,
                Path.Combine(deltaDirectory, "manifest.json"),
                "active delta manifest");
            var deltaManifestBytes = ReadImmutableFile(
                project,
                deltaManifestPath,
                "active delta manifest");
            var deltaManifestSha256 = UnityResDBJson.Sha256Hex(deltaManifestBytes);
            var deltaManifest = DeltaManifest.ParseCanonical(deltaManifestBytes);
            if (!string.Equals(deltaManifest.ProjectId, state.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(deltaManifest.InstanceId, state.InstanceId, StringComparison.Ordinal) ||
                !string.Equals(deltaManifest.SettingsHash, active.SettingsHash, StringComparison.Ordinal) ||
                !string.Equals(deltaManifest.Generation, active.Generation, StringComparison.Ordinal) ||
                deltaManifest.FromSequence != sequence - 1 ||
                deltaManifest.ToSequence != sequence ||
                !string.Equals(
                    deltaManifest.PreviousManifestSha256,
                    previousHead,
                    StringComparison.Ordinal) ||
                !deltaManifest.Coverage.ToCanonicalBytes().SequenceEqual(
                    manifest.Coverage.ToCanonicalBytes()))
            {
                throw new InvalidDataException(
                    "Active delta manifest does not extend the selected producer chain.");
            }

            var operationsPath = RequirePayloadPath(
                project,
                deltaDirectory,
                deltaManifest.Operations,
                "delta operations");
            ValidatePayloadDescriptor(
                project,
                operationsPath,
                deltaManifest.Operations,
                "delta operations");
            var validatedDelta = new ValidatedDelta(
                project,
                deltaManifest,
                deltaManifestSha256,
                operationsPath,
                importObserver);
            validatedDelta.ValidateOperations();
            deltas.Add(validatedDelta);
            previousHead = deltaManifestSha256;
        }

        if (!string.Equals(previousHead, active.HeadManifestSha256, StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "Producer active head does not match the complete validated delta chain.");
        }

        var result = new ValidatedSnapshot(
            project,
            selectedStateBytes,
            state,
            manifest,
            manifestSha256,
            assetsPath,
            edgesPath,
            deltas.AsReadOnly(),
            importObserver);
        result.EnsureProducerStateStable();
        return result;
    }

    private static int CompareEdges(DependencyEdge left, DependencyEdge right)
    {
        var source = string.CompareOrdinal(left.SourceGuid, right.SourceGuid);
        return source != 0 ? source : string.CompareOrdinal(left.TargetGuid, right.TargetGuid);
    }

    private static string RequirePayloadPath(
        ProjectContext project,
        string generationDirectory,
        PayloadDescriptor descriptor,
        string description)
    {
        var path = UnityResDBAtomicFile.RequireUnder(
            project.ResDbRoot,
            Path.Combine(generationDirectory, descriptor.FileName),
            description);
        RequireSafePath(project, path, description);
        if (!File.Exists(path))
        {
            throw new InvalidDataException(description + " payload is missing.");
        }

        return path;
    }

    private static void ValidatePayloadDescriptor(
        ProjectContext project,
        string path,
        PayloadDescriptor descriptor,
        string description)
    {
        RequireSafePath(project, path, description);
        var buffer = new byte[StreamBufferSize];
        long byteCount = 0;
        long recordCount = 0;
        var lastByte = -1;
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            StreamBufferSize,
            FileOptions.SequentialScan);
        using var sha256 = SHA256.Create();
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            sha256.TransformBlock(buffer, 0, read, null, 0);
            byteCount = checked(byteCount + read);
            for (var index = 0; index < read; index++)
            {
                if (buffer[index] == (byte)'\n')
                {
                    recordCount++;
                }
            }

            lastByte = buffer[read - 1];
        }

        sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        var actualSha256 = Convert.ToHexString(sha256.Hash!).ToLowerInvariant();
        if (byteCount != descriptor.ByteCount ||
            recordCount != descriptor.RecordCount ||
            !string.Equals(actualSha256, descriptor.Sha256, StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                description + " byte count, record count, or SHA-256 does not match its manifest.");
        }

        if ((byteCount == 0 && descriptor.RecordCount != 0) ||
            (byteCount > 0 && lastByte != (byte)'\n'))
        {
            throw new InvalidDataException(
                description + " must be empty or end every JSONL record with LF.");
        }
    }

    internal static void ParsePayloadRecords(
        ProjectContext project,
        string path,
        PayloadDescriptor descriptor,
        string description,
        Action<IDictionary<string, object>, string> callback)
    {
        if (descriptor.RecordCount > int.MaxValue)
        {
            throw new NotSupportedException(
                description + " exceeds the current record iteration capacity.");
        }

        RequireSafePath(project, path, description);
        var parsedCount = 0;
        var buffer = new byte[StreamBufferSize];
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            StreamBufferSize,
            FileOptions.SequentialScan);
        using var line = new MemoryStream();
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            var segmentStart = 0;
            for (var index = 0; index < read; index++)
            {
                if (buffer[index] != (byte)'\n')
                {
                    continue;
                }

                var segmentLength = index - segmentStart + 1;
                RequireJsonlRecordCapacity(line.Length, segmentLength, description);
                line.Write(buffer, segmentStart, segmentLength);
                if (line.Length == 1)
                {
                    throw new InvalidDataException(description + " contains a blank JSONL line.");
                }

                var context = description + " record " + parsedCount;
                callback(UnityResDBProtocol.ParseCanonicalObject(line.ToArray(), context), context);
                parsedCount++;
                line.SetLength(0);
                segmentStart = index + 1;
            }

            if (segmentStart < read)
            {
                var segmentLength = read - segmentStart;
                RequireJsonlRecordCapacity(line.Length, segmentLength, description);
                line.Write(buffer, segmentStart, segmentLength);
            }
        }

        if (line.Length != 0)
        {
            throw new InvalidDataException(description + " has a record without a final LF.");
        }

        if (parsedCount != descriptor.RecordCount)
        {
            throw new InvalidDataException(
                description + " parsed record count changed during reading.");
        }
    }

    private static string GetProducerStatePath(ProjectContext project)
    {
        return UnityResDBAtomicFile.RequireUnder(
            project.ResDbRoot,
            Path.Combine(project.ResDbRoot, "state", "producer-state.json"),
            "producer state");
    }

    private static byte[] ReadAtomicPointer(
        ProjectContext project,
        string path,
        string description)
    {
        RequireSafePath(project, path, description);
        return SidecarBoundedFile.ReadAllBytes(
            path,
            SidecarResourceLimits.MaximumControlFileBytes,
            description,
            FileShare.ReadWrite | FileShare.Delete);
    }

    private static byte[] ReadImmutableFile(
        ProjectContext project,
        string path,
        string description)
    {
        RequireSafePath(project, path, description);
        if (!File.Exists(path))
        {
            throw new InvalidDataException(description + " is missing.");
        }

        return SidecarBoundedFile.ReadAllBytes(
            path,
            SidecarResourceLimits.MaximumManifestBytes,
            description);
    }

    private static void RequireJsonlRecordCapacity(
        long currentLength,
        int appendedLength,
        string description)
    {
        if (currentLength + appendedLength > SidecarResourceLimits.MaximumJsonlRecordBytes)
        {
            throw new InvalidDataException(
                description + " contains a JSONL record larger than the " +
                SidecarResourceLimits.MaximumJsonlRecordBytes + " byte limit.");
        }
    }

    private static void RequireSafePath(
        ProjectContext project,
        string path,
        string description)
    {
        UnityResDBAtomicFile.RequireNoReparsePointsBelow(
            path,
            project.ProjectRoot,
            description);
    }
}
