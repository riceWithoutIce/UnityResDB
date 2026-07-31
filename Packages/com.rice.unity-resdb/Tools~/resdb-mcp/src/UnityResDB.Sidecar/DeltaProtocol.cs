using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar;

internal interface IDeltaOperation
{
    string AffectedGuid { get; }

    IDictionary<string, object> ToJsonObject();
}

internal sealed record PutAssetOperation(
    string? PreviousPath,
    AssetRecord Asset,
    IReadOnlyList<string> DirectDependencyGuids) : IDeltaOperation
{
    public string AffectedGuid => Asset.Guid;

    public static PutAssetOperation Parse(
        IDictionary<string, object> root,
        string context,
        CoverageContract coverage)
    {
        UnityResDBJson.RequireExactMembers(
            root,
            context,
            "asset",
            "direct_dependency_guids",
            "previous_path",
            "record_type");
        UnityResDBProtocol.RequireConstant(root, "record_type", "put_asset", context);
        var previousValue = UnityResDBJson.RequireMember(root, "previous_path", context);
        var previousPath = previousValue == null
            ? null
            : UnityResDBJson.RequireString(root, "previous_path", context);
        if (previousPath != null)
        {
            UnityResDBProtocol.RequireAssetPath(previousPath, context + ".previous_path");
        }

        var asset = AssetRecord.Parse(
            UnityResDBJson.RequireObject(
                UnityResDBJson.RequireMember(root, "asset", context),
                context + ".asset"),
            context + ".asset",
            coverage);
        var dependencies = UnityResDBProtocol.RequireSortedStrings(
            root,
            "direct_dependency_guids",
            context,
            (value, dependencyContext) =>
                AssetRecord.RequireUnityGuid(value, dependencyContext));
        if (dependencies.Any(value => string.Equals(
            value,
            asset.Guid,
            StringComparison.Ordinal)))
        {
            throw new InvalidDataException(context + " contains a self dependency.");
        }

        return new PutAssetOperation(
            previousPath,
            asset,
            Array.AsReadOnly(dependencies));
    }

    public IDictionary<string, object> ToJsonObject()
    {
        return UnityResDBJson.Object(
            UnityResDBJson.Member("record_type", "put_asset"),
            UnityResDBJson.Member("previous_path", PreviousPath!),
            UnityResDBJson.Member("asset", Asset.ToJsonObject()),
            UnityResDBJson.Member(
                "direct_dependency_guids",
                UnityResDBJson.Array(DirectDependencyGuids)));
    }
}

internal sealed record DeleteAssetOperation(
    string Guid,
    string PreviousPath,
    string Reason) : IDeltaOperation
{
    private static readonly HashSet<string> Reasons = new(
        new[] { "deleted", "guid_replaced", "out_of_scope" },
        StringComparer.Ordinal);

    public string AffectedGuid => Guid;

    public static DeleteAssetOperation Parse(
        IDictionary<string, object> root,
        string context)
    {
        UnityResDBJson.RequireExactMembers(
            root,
            context,
            "guid",
            "previous_path",
            "reason",
            "record_type");
        UnityResDBProtocol.RequireConstant(root, "record_type", "delete_asset", context);
        var guid = UnityResDBJson.RequireString(root, "guid", context);
        AssetRecord.RequireUnityGuid(guid, context + ".guid");
        var previousPath = UnityResDBJson.RequireString(root, "previous_path", context);
        UnityResDBProtocol.RequireAssetPath(previousPath, context + ".previous_path");
        var reason = UnityResDBJson.RequireString(root, "reason", context);
        if (!Reasons.Contains(reason))
        {
            throw new InvalidDataException(context + " contains an unsupported delete reason.");
        }

        return new DeleteAssetOperation(guid, previousPath, reason);
    }

    public IDictionary<string, object> ToJsonObject()
    {
        return UnityResDBJson.Object(
            UnityResDBJson.Member("record_type", "delete_asset"),
            UnityResDBJson.Member("guid", Guid),
            UnityResDBJson.Member("previous_path", PreviousPath),
            UnityResDBJson.Member("reason", Reason));
    }
}

internal sealed class DeltaOperations
{
    public DeltaOperations(IEnumerable<IDeltaOperation> operations)
    {
        Operations = operations
            .OrderBy(operation => operation.AffectedGuid, StringComparer.Ordinal)
            .ToArray();
        for (var index = 1; index < Operations.Count; index++)
        {
            if (string.Equals(
                Operations[index - 1].AffectedGuid,
                Operations[index].AffectedGuid,
                StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "A delta may contain at most one operation for each GUID.");
            }
        }
    }

    public IReadOnlyList<IDeltaOperation> Operations { get; }

    public byte[] ToCanonicalBytes()
    {
        using var stream = new MemoryStream();
        foreach (var operation in Operations)
        {
            var bytes = UnityResDBJson.Serialize(operation.ToJsonObject(), appendLf: true);
            stream.Write(bytes, 0, bytes.Length);
        }

        return stream.ToArray();
    }
}

internal sealed record DeltaManifest(
    string ProducerVersion,
    string ProjectId,
    string InstanceId,
    string SettingsHash,
    CoverageContract Coverage,
    string Generation,
    string CreatedUtc,
    long FromSequence,
    long ToSequence,
    string PreviousManifestSha256,
    PayloadDescriptor Operations)
{
    public static DeltaManifest ParseCanonical(byte[] bytes)
    {
        const string context = "delta";
        var root = UnityResDBProtocol.ParseCanonicalObject(bytes, context);
        UnityResDBJson.RequireExactMembers(
            root,
            context,
            "coverage",
            "created_utc",
            "delta_kind",
            "from_sequence",
            "generation",
            "instance_id",
            "manifest_type",
            "operations",
            "previous_manifest_sha256",
            "producer_version",
            "project_id",
            "protocol_schema_version",
            "settings_hash",
            "to_sequence");
        UnityResDBProtocol.RequireConstant(root, "manifest_type", "delta", context);
        UnityResDBProtocol.RequireConstant(root, "protocol_schema_version", 1, context);
        UnityResDBProtocol.RequireConstant(
            root,
            "delta_kind",
            "declarative_final_state",
            context);
        var coverage = CoverageContract.ParseManifest(
            UnityResDBJson.RequireMember(root, "coverage", context));
        var settingsHash = UnityResDBProtocol.RequireSha256(root, "settings_hash", context);
        if (!string.Equals(
            coverage.ComputeSettingsHash(),
            settingsHash,
            StringComparison.Ordinal))
        {
            throw new InvalidDataException("Delta coverage does not reproduce settings_hash.");
        }

        var from = UnityResDBProtocol.RequireSafeInteger(root, "from_sequence", context);
        var to = UnityResDBProtocol.RequireSafeInteger(root, "to_sequence", context);
        if (from >= UnityResDBProtocol.MaxSafeInteger || to != from + 1)
        {
            throw new InvalidDataException("Delta sequences must advance by exactly one.");
        }

        return new DeltaManifest(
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
            from,
            to,
            UnityResDBProtocol.RequireSha256(root, "previous_manifest_sha256", context),
            PayloadDescriptor.Parse(
                UnityResDBJson.RequireMember(root, "operations", context),
                "operations.jsonl",
                context + ".operations"));
    }
}

internal sealed class ValidatedDelta
{
    private readonly ISnapshotImportObserver? importObserver;

    public ValidatedDelta(
        ProjectContext project,
        DeltaManifest manifest,
        string manifestSha256,
        string operationsPath,
        ISnapshotImportObserver? importObserver)
    {
        Project = project;
        Manifest = manifest;
        ManifestSha256 = manifestSha256;
        OperationsPath = operationsPath;
        this.importObserver = importObserver;
    }

    public ProjectContext Project { get; }

    public DeltaManifest Manifest { get; }

    public string ManifestSha256 { get; }

    public string OperationsPath { get; }

    public void ValidateOperations()
    {
        ForEachOperation(_ => { });
    }

    public void ForEachOperation(Action<IDeltaOperation> callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        importObserver?.BeginDeltaOperationPass();
        string? previousGuid = null;
        ValidatedSnapshot.ParsePayloadRecords(
            Project,
            OperationsPath,
            Manifest.Operations,
            "delta operations sequence " + Manifest.ToSequence,
            (root, context) =>
            {
                var recordType = UnityResDBJson.RequireString(root, "record_type", context);
                IDeltaOperation operation = recordType switch
                {
                    "put_asset" => PutAssetOperation.Parse(root, context, Manifest.Coverage),
                    "delete_asset" => DeleteAssetOperation.Parse(root, context),
                    _ => throw new InvalidDataException(
                        "Unsupported delta operation record_type: " + recordType + ".")
                };
                if (previousGuid != null &&
                    string.CompareOrdinal(previousGuid, operation.AffectedGuid) >= 0)
                {
                    throw new InvalidDataException(
                        "Delta operations must be strictly GUID-ordered and unique.");
                }

                previousGuid = operation.AffectedGuid;
                importObserver?.BeginDeltaOperationRecord();
                try
                {
                    callback(operation);
                }
                finally
                {
                    importObserver?.EndDeltaOperationRecord();
                }
            });
    }
}
