using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal interface IUnityResDBDeltaOperation
    {
        string AffectedGuid { get; }

        IDictionary<string, object> ToJsonObject();
    }

    internal sealed class UnityResDBPutAssetOperation : IUnityResDBDeltaOperation
    {
        public UnityResDBPutAssetOperation(
            string previousPath,
            UnityResDBAssetRecord asset,
            IEnumerable<string> directDependencyGuids)
        {
            PreviousPath = previousPath == null
                ? null
                : RequireCanonicalPath(previousPath, nameof(previousPath));
            Asset = asset ?? throw new ArgumentNullException(nameof(asset));
            if (!UnityResDBSettings.IsUnityGuid(Asset.Guid))
            {
                throw new InvalidDataException("put_asset.asset.guid is invalid.");
            }

            if (directDependencyGuids == null)
            {
                throw new ArgumentNullException(nameof(directDependencyGuids));
            }

            var dependencies = directDependencyGuids
                .Select(value => RequireGuid(value, "put_asset direct dependency"))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
            if (dependencies.Any(value => string.Equals(value, Asset.Guid, StringComparison.Ordinal)))
            {
                throw new InvalidDataException("put_asset cannot contain a self dependency.");
            }

            DirectDependencyGuids = new ReadOnlyCollection<string>(dependencies);
        }

        public string RecordType => "put_asset";

        public string PreviousPath { get; }

        public UnityResDBAssetRecord Asset { get; }

        public IReadOnlyList<string> DirectDependencyGuids { get; }

        public string AffectedGuid => Asset.Guid;

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("record_type", RecordType),
                UnityResDBJson.Member("previous_path", PreviousPath),
                UnityResDBJson.Member("asset", Asset.ToJsonObject()),
                UnityResDBJson.Member(
                    "direct_dependency_guids",
                    UnityResDBJson.Array(DirectDependencyGuids)));
        }

        internal static UnityResDBPutAssetOperation Parse(
            IDictionary<string, object> root,
            string context,
            UnityResDBCoverage coverage)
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
            var asset = UnityResDBProtocolRecordCodec.ParseAsset(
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
                {
                    if (!UnityResDBSettings.IsUnityGuid(value))
                    {
                        throw new InvalidDataException(
                            dependencyContext + " is not a lowercase Unity GUID.");
                    }
                });
            return new UnityResDBPutAssetOperation(previousPath, asset, dependencies);
        }

        private static string RequireCanonicalPath(string value, string context)
        {
            value = UnityResDBProtocol.Normalize(value, context);
            UnityResDBProtocol.RequireAssetPath(value, context);
            return value;
        }

        private static string RequireGuid(string value, string context)
        {
            value = UnityResDBProtocol.Normalize(value, context);
            if (!UnityResDBSettings.IsUnityGuid(value))
            {
                throw new InvalidDataException(context + " is not a lowercase Unity GUID.");
            }

            return value;
        }
    }

    internal static class UnityResDBDeleteReasons
    {
        public const string Deleted = "deleted";
        public const string OutOfScope = "out_of_scope";
        public const string GuidReplaced = "guid_replaced";

        public static string Validate(string value)
        {
            value = UnityResDBProtocol.Normalize(value, nameof(value));
            if (value != Deleted && value != OutOfScope && value != GuidReplaced)
            {
                throw new InvalidDataException("Unsupported delete_asset reason: " + value + ".");
            }

            return value;
        }
    }

    internal sealed class UnityResDBDeleteAssetOperation : IUnityResDBDeltaOperation
    {
        public UnityResDBDeleteAssetOperation(string guid, string previousPath, string reason)
        {
            Guid = UnityResDBProtocol.Normalize(guid, nameof(guid));
            if (!UnityResDBSettings.IsUnityGuid(Guid))
            {
                throw new InvalidDataException("delete_asset.guid is invalid.");
            }

            PreviousPath = UnityResDBProtocol.Normalize(previousPath, nameof(previousPath));
            UnityResDBProtocol.RequireAssetPath(PreviousPath, nameof(previousPath));
            Reason = UnityResDBDeleteReasons.Validate(reason);
        }

        public string RecordType => "delete_asset";

        public string Guid { get; }

        public string PreviousPath { get; }

        public string Reason { get; }

        public string AffectedGuid => Guid;

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("record_type", RecordType),
                UnityResDBJson.Member("guid", Guid),
                UnityResDBJson.Member("previous_path", PreviousPath),
                UnityResDBJson.Member("reason", Reason));
        }

        internal static UnityResDBDeleteAssetOperation Parse(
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
            return new UnityResDBDeleteAssetOperation(
                UnityResDBJson.RequireString(root, "guid", context),
                UnityResDBJson.RequireString(root, "previous_path", context),
                UnityResDBJson.RequireString(root, "reason", context));
        }
    }

    internal sealed class UnityResDBDelta
    {
        public UnityResDBDelta(IEnumerable<IUnityResDBDeltaOperation> operations)
        {
            if (operations == null)
            {
                throw new ArgumentNullException(nameof(operations));
            }

            var ordered = operations
                .Select(value => value ?? throw new InvalidDataException(
                    "Delta operation cannot be null."))
                .OrderBy(value => value.AffectedGuid, StringComparer.Ordinal)
                .ToList();
            for (var index = 1; index < ordered.Count; index++)
            {
                if (string.Equals(
                    ordered[index - 1].AffectedGuid,
                    ordered[index].AffectedGuid,
                    StringComparison.Ordinal))
                {
                    throw new InvalidDataException(
                        "A delta may contain at most one operation for each GUID.");
                }
            }

            Operations = new ReadOnlyCollection<IUnityResDBDeltaOperation>(ordered);
        }

        public IReadOnlyList<IUnityResDBDeltaOperation> Operations { get; }

        public byte[] ToCanonicalBytes()
        {
            using (var stream = new MemoryStream())
            {
                foreach (var operation in Operations)
                {
                    var bytes = UnityResDBJson.Serialize(operation.ToJsonObject(), appendLf: true);
                    stream.Write(bytes, 0, bytes.Length);
                }

                return stream.ToArray();
            }
        }

        public static UnityResDBDelta ParseCanonical(
            byte[] bytes,
            UnityResDBCoverage coverage)
        {
            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }

            if (coverage == null)
            {
                throw new ArgumentNullException(nameof(coverage));
            }

            var operations = new List<IUnityResDBDeltaOperation>();
            var start = 0;
            for (var index = 0; index < bytes.Length; index++)
            {
                if (bytes[index] != (byte)'\n')
                {
                    continue;
                }

                var length = index - start + 1;
                if (length == 1)
                {
                    throw new InvalidDataException("Delta operations contain a blank JSONL line.");
                }

                var recordBytes = new byte[length];
                Buffer.BlockCopy(bytes, start, recordBytes, 0, length);
                var context = "delta operation " + operations.Count;
                var root = UnityResDBProtocol.ParseCanonicalObject(recordBytes, context);
                var recordType = UnityResDBJson.RequireString(root, "record_type", context);
                switch (recordType)
                {
                    case "put_asset":
                        operations.Add(UnityResDBPutAssetOperation.Parse(root, context, coverage));
                        break;
                    case "delete_asset":
                        operations.Add(UnityResDBDeleteAssetOperation.Parse(root, context));
                        break;
                    default:
                        throw new InvalidDataException(
                            "Unsupported delta operation record_type: " + recordType + ".");
                }

                start = index + 1;
            }

            if (start != bytes.Length)
            {
                throw new InvalidDataException(
                    "Delta operations must be empty or end every JSONL record with LF.");
            }

            var result = new UnityResDBDelta(operations);
            if (!bytes.SequenceEqual(result.ToCanonicalBytes()))
            {
                throw new InvalidDataException(
                    "Delta operations must be canonical and strictly GUID-ordered.");
            }

            return result;
        }
    }

    internal sealed class UnityResDBDeltaManifest
    {
        private UnityResDBDeltaManifest(
            string producerVersion,
            string projectId,
            string instanceId,
            string settingsHash,
            UnityResDBCoverage coverage,
            string generation,
            string createdUtc,
            long fromSequence,
            long toSequence,
            string previousManifestSha256,
            UnityResDBPayloadDescriptor operations)
        {
            ProducerVersion = UnityResDBProtocol.RequireVersion(
                producerVersion,
                nameof(producerVersion));
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            InstanceId = UnityResDBProtocol.RequireSha256(instanceId, nameof(instanceId));
            SettingsHash = UnityResDBProtocol.RequireSha256(settingsHash, nameof(settingsHash));
            Coverage = coverage ?? throw new ArgumentNullException(nameof(coverage));
            Generation = UnityResDBProtocol.RequireUuidV4(generation, nameof(generation));
            CreatedUtc = UnityResDBProtocol.RequireCreatedUtc(createdUtc, nameof(createdUtc));
            if (fromSequence < 0 || fromSequence >= UnityResDBProtocol.MaxSafeInteger ||
                toSequence != fromSequence + 1)
            {
                throw new InvalidDataException(
                    "Delta sequences must be one consecutive safe-integer step.");
            }

            FromSequence = fromSequence;
            ToSequence = toSequence;
            PreviousManifestSha256 = UnityResDBProtocol.RequireSha256(
                previousManifestSha256,
                nameof(previousManifestSha256));
            Operations = operations ?? throw new ArgumentNullException(nameof(operations));
            if (!string.Equals(
                Operations.FileName,
                UnityResDBPayloadDescriptor.OperationsFileName,
                StringComparison.Ordinal))
            {
                throw new InvalidDataException("Delta operations filename is fixed by protocol.");
            }

            if (!string.Equals(Coverage.ComputeSettingsHash(), SettingsHash, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Delta coverage does not reproduce settings_hash.");
            }
        }

        public int ProtocolSchemaVersion => UnityResDBProtocol.SchemaVersion;

        public string ProducerVersion { get; }

        public string ProjectId { get; }

        public string InstanceId { get; }

        public string SettingsHash { get; }

        public UnityResDBCoverage Coverage { get; }

        public string Generation { get; }

        public string CreatedUtc { get; }

        public DateTime CreatedUtcValue => DateTime.ParseExact(
            CreatedUtc,
            "yyyy-MM-dd'T'HH:mm:ss'Z'",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

        public long FromSequence { get; }

        public long ToSequence { get; }

        public string PreviousManifestSha256 { get; }

        public UnityResDBPayloadDescriptor Operations { get; }

        public static UnityResDBDeltaManifest Create(
            UnityResDBSettings settings,
            UnityResDBProducerActive active,
            DateTime createdUtc,
            UnityResDBPayloadDescriptor operations)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (active == null)
            {
                throw new ArgumentNullException(nameof(active));
            }

            return new UnityResDBDeltaManifest(
                UnityResDBBuildEpoch.PackageVersion,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                UnityResDBCoverage.FromSettings(settings),
                active.Generation,
                UnityResDBProtocol.FormatCreatedUtc(createdUtc),
                active.ProducedSequence,
                checked(active.ProducedSequence + 1),
                active.HeadManifestSha256,
                operations);
        }

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("manifest_type", "delta"),
                UnityResDBJson.Member("protocol_schema_version", ProtocolSchemaVersion),
                UnityResDBJson.Member("producer_version", ProducerVersion),
                UnityResDBJson.Member("project_id", ProjectId),
                UnityResDBJson.Member("instance_id", InstanceId),
                UnityResDBJson.Member("settings_hash", SettingsHash),
                UnityResDBJson.Member("coverage", Coverage.ToJsonObject()),
                UnityResDBJson.Member("generation", Generation),
                UnityResDBJson.Member("created_utc", CreatedUtc),
                UnityResDBJson.Member("delta_kind", "declarative_final_state"),
                UnityResDBJson.Member("from_sequence", FromSequence),
                UnityResDBJson.Member("to_sequence", ToSequence),
                UnityResDBJson.Member(
                    "previous_manifest_sha256",
                    PreviousManifestSha256),
                UnityResDBJson.Member("operations", Operations.ToJsonObject()));
        }

        public byte[] ToCanonicalBytes()
        {
            return UnityResDBJson.Serialize(ToJsonObject(), appendLf: true);
        }

        public void ValidateFor(
            UnityResDBSettings settings,
            UnityResDBProducerActive baseActive)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (baseActive == null)
            {
                throw new ArgumentNullException(nameof(baseActive));
            }

            if (!string.Equals(ProjectId, settings.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(InstanceId, settings.InstanceId, StringComparison.Ordinal) ||
                !string.Equals(SettingsHash, settings.SettingsHash, StringComparison.Ordinal) ||
                !Coverage.Matches(settings) ||
                !string.Equals(Generation, baseActive.Generation, StringComparison.Ordinal) ||
                !string.Equals(SettingsHash, baseActive.SettingsHash, StringComparison.Ordinal) ||
                FromSequence != baseActive.ProducedSequence ||
                ToSequence != baseActive.ProducedSequence + 1 ||
                !string.Equals(
                    PreviousManifestSha256,
                    baseActive.HeadManifestSha256,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Delta manifest does not extend the selected active producer head.");
            }
        }

        public static UnityResDBDeltaManifest ParseCanonical(byte[] bytes)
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
            UnityResDBProtocol.RequireConstant(
                root,
                "protocol_schema_version",
                UnityResDBProtocol.SchemaVersion,
                context);
            UnityResDBProtocol.RequireConstant(
                root,
                "delta_kind",
                "declarative_final_state",
                context);
            return new UnityResDBDeltaManifest(
                UnityResDBJson.RequireString(root, "producer_version", context),
                UnityResDBProtocol.RequireUuidV4(root, "project_id", context),
                UnityResDBProtocol.RequireSha256(root, "instance_id", context),
                UnityResDBProtocol.RequireSha256(root, "settings_hash", context),
                UnityResDBCoverage.Parse(UnityResDBJson.RequireMember(root, "coverage", context)),
                UnityResDBProtocol.RequireUuidV4(root, "generation", context),
                UnityResDBJson.RequireString(root, "created_utc", context),
                UnityResDBProtocol.RequireSafeInteger(root, "from_sequence", context),
                UnityResDBProtocol.RequireSafeInteger(root, "to_sequence", context),
                UnityResDBProtocol.RequireSha256(
                    root,
                    "previous_manifest_sha256",
                    context),
                UnityResDBPayloadDescriptor.Parse(
                    UnityResDBJson.RequireMember(root, "operations", context),
                    context + ".operations"));
        }
    }
}
