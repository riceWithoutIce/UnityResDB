#nullable disable

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal static class UnityResDBChangeReconcileReasons
    {
        public const string BaseActiveMismatch = "base_active_mismatch";
        public const string CounterOverflow = "counter_overflow";
        public const string DirectoryPathObserved = "directory_path_observed";
        public const string EventThresholdExceeded = "event_threshold_exceeded";
        public const string InvalidCallbackPath = "invalid_callback_path";
        public const string MoveArrayLengthMismatch = "move_array_length_mismatch";
        public const string PendingBatchInvalid = "pending_batch_invalid";
        public const string PendingCountMismatch = "pending_count_mismatch";
        public const string SettingsChanged = "settings_changed";

        private static readonly HashSet<string> Allowed = new HashSet<string>(
            new[]
            {
                BaseActiveMismatch,
                CounterOverflow,
                DirectoryPathObserved,
                EventThresholdExceeded,
                InvalidCallbackPath,
                MoveArrayLengthMismatch,
                PendingBatchInvalid,
                PendingCountMismatch,
                SettingsChanged
            },
            StringComparer.Ordinal);

        public static void Validate(string value, string context)
        {
            value = UnityResDBProtocol.Normalize(value, context);
            if (!Allowed.Contains(value))
            {
                throw new InvalidDataException(context + " is not a supported reconcile reason.");
            }
        }
    }

    internal sealed class UnityResDBChangeMove : IEquatable<UnityResDBChangeMove>
    {
        public UnityResDBChangeMove(string fromPath, string toPath)
        {
            FromPath = RequireCanonicalPath(fromPath, nameof(fromPath));
            ToPath = RequireCanonicalPath(toPath, nameof(toPath));
            if (string.Equals(FromPath, ToPath, StringComparison.Ordinal))
            {
                throw new InvalidDataException("A change move must alter the exact asset path.");
            }
        }

        public string FromPath { get; }

        public string ToPath { get; }

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("from_path", FromPath),
                UnityResDBJson.Member("to_path", ToPath));
        }

        public bool Equals(UnityResDBChangeMove other)
        {
            return other != null &&
                string.Equals(FromPath, other.FromPath, StringComparison.Ordinal) &&
                string.Equals(ToPath, other.ToPath, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as UnityResDBChangeMove);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (StringComparer.Ordinal.GetHashCode(FromPath) * 397) ^
                    StringComparer.Ordinal.GetHashCode(ToPath);
            }
        }

        internal static int Compare(UnityResDBChangeMove left, UnityResDBChangeMove right)
        {
            var fromComparison = string.CompareOrdinal(left.FromPath, right.FromPath);
            return fromComparison != 0
                ? fromComparison
                : string.CompareOrdinal(left.ToPath, right.ToPath);
        }

        internal static string RequireCanonicalPath(string value, string context)
        {
            if (value == null)
            {
                throw new InvalidDataException(context + " must be a string.");
            }

            var normalized = value.Normalize(NormalizationForm.FormC);
            if (!string.Equals(value, normalized, StringComparison.Ordinal))
            {
                throw new InvalidDataException(context + " must already be normalized to NFC.");
            }

            UnityResDBProtocol.RequireAssetPath(value, context);
            return value;
        }
    }

    internal sealed class UnityResDBChangeBatch
    {
        public const string RecordTypeValue = "change_observation_batch";
        public const int QueueSchemaVersionValue = 1;
        public const int LegacyQueueTransportProtocolSchemaVersion =
            UnityResDBProtocol.LegacySchemaVersion;

        public UnityResDBChangeBatch(
            string producerVersion,
            string batchId,
            string projectId,
            string instanceId,
            string settingsHash,
            UnityResDBProducerActive baseActive,
            IEnumerable<string> imported,
            IEnumerable<string> deleted,
            IEnumerable<UnityResDBChangeMove> moved,
            IEnumerable<string> reasons)
        {
            ProducerVersion = UnityResDBProtocol.RequireVersion(
                producerVersion,
                nameof(producerVersion));
            BatchId = UnityResDBProtocol.RequireUuidV4(batchId, nameof(batchId));
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            InstanceId = UnityResDBProtocol.RequireSha256(instanceId, nameof(instanceId));
            SettingsHash = UnityResDBProtocol.RequireSha256(settingsHash, nameof(settingsHash));
            BaseActive = baseActive;
            Imported = FreezePaths(imported, nameof(imported));
            Deleted = FreezePaths(deleted, nameof(deleted));
            Moved = FreezeMoves(moved);
            Reasons = FreezeReasons(reasons);
            RequiresBulkReconcile = Reasons.Count != 0;

            if (BaseActive != null &&
                !string.Equals(BaseActive.SettingsHash, SettingsHash, StringComparison.Ordinal) &&
                !Reasons.Contains(UnityResDBChangeReconcileReasons.BaseActiveMismatch) &&
                !Reasons.Contains(UnityResDBChangeReconcileReasons.SettingsChanged))
            {
                throw new InvalidDataException(
                    "A change batch with incompatible base settings must require bulk reconcile.");
            }

            var eventCount = (long)Imported.Count + Deleted.Count + Moved.Count;
            if (eventCount > UnityResDBProtocol.MaxSafeInteger)
            {
                throw new InvalidDataException("Change batch event_count exceeds the safe-integer range.");
            }

            EventCount = eventCount;
            if (EventCount == 0 && !RequiresBulkReconcile)
            {
                throw new InvalidDataException(
                    "A change batch requires an event or a bulk reconcile reason.");
            }
        }

        public string RecordType => RecordTypeValue;

        public int QueueSchemaVersion => QueueSchemaVersionValue;

        // Queue observations remain a v1 transport. Protocol v2 treats them only
        // as dirty evidence and routes them through the authoritative bulk builder.
        public int ProtocolSchemaVersion => LegacyQueueTransportProtocolSchemaVersion;

        public string ProducerVersion { get; }

        public string BatchId { get; }

        public string ProjectId { get; }

        public string InstanceId { get; }

        public string SettingsHash { get; }

        public UnityResDBProducerActive BaseActive { get; }

        public IReadOnlyList<string> Imported { get; }

        public IReadOnlyList<string> Deleted { get; }

        public IReadOnlyList<UnityResDBChangeMove> Moved { get; }

        public long EventCount { get; }

        public bool RequiresBulkReconcile { get; }

        public IReadOnlyList<string> Reasons { get; }

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("record_type", RecordType),
                UnityResDBJson.Member("queue_schema_version", QueueSchemaVersion),
                UnityResDBJson.Member("protocol_schema_version", ProtocolSchemaVersion),
                UnityResDBJson.Member("producer_version", ProducerVersion),
                UnityResDBJson.Member("batch_id", BatchId),
                UnityResDBJson.Member("project_id", ProjectId),
                UnityResDBJson.Member("instance_id", InstanceId),
                UnityResDBJson.Member("settings_hash", SettingsHash),
                UnityResDBJson.Member("base_active", BaseActive?.ToJsonObject()),
                UnityResDBJson.Member("imported", UnityResDBJson.Array(Imported)),
                UnityResDBJson.Member("deleted", UnityResDBJson.Array(Deleted)),
                UnityResDBJson.Member(
                    "moved",
                    Moved.Select(move => (object)move.ToJsonObject()).ToList()),
                UnityResDBJson.Member("event_count", EventCount),
                UnityResDBJson.Member("requires_bulk_reconcile", RequiresBulkReconcile),
                UnityResDBJson.Member("reasons", UnityResDBJson.Array(Reasons)));
        }

        public byte[] ToCanonicalBytes()
        {
            return UnityResDBJson.Serialize(ToJsonObject(), appendLf: true);
        }

        public static UnityResDBChangeBatch ParseCanonical(byte[] bytes)
        {
            const string context = "change_observation_batch";
            var root = UnityResDBProtocol.ParseCanonicalObject(bytes, context);
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "base_active",
                "batch_id",
                "deleted",
                "event_count",
                "imported",
                "instance_id",
                "moved",
                "producer_version",
                "project_id",
                "protocol_schema_version",
                "queue_schema_version",
                "reasons",
                "record_type",
                "requires_bulk_reconcile",
                "settings_hash");
            UnityResDBProtocol.RequireConstant(root, "record_type", RecordTypeValue, context);
            UnityResDBProtocol.RequireConstant(
                root,
                "queue_schema_version",
                QueueSchemaVersionValue,
                context);
            UnityResDBProtocol.RequireConstant(
                root,
                "protocol_schema_version",
                LegacyQueueTransportProtocolSchemaVersion,
                context);

            var imported = UnityResDBProtocol.RequireSortedStrings(
                root,
                "imported",
                context,
                UnityResDBProtocol.RequireAssetPath);
            var deleted = UnityResDBProtocol.RequireSortedStrings(
                root,
                "deleted",
                context,
                UnityResDBProtocol.RequireAssetPath);
            var reasons = UnityResDBProtocol.RequireSortedStrings(
                root,
                "reasons",
                context,
                UnityResDBChangeReconcileReasons.Validate);
            var moved = ParseMoves(root, context);
            var baseValue = UnityResDBJson.RequireMember(root, "base_active", context);
            var result = new UnityResDBChangeBatch(
                UnityResDBJson.RequireString(root, "producer_version", context),
                UnityResDBProtocol.RequireUuidV4(root, "batch_id", context),
                UnityResDBProtocol.RequireUuidV4(root, "project_id", context),
                UnityResDBProtocol.RequireSha256(root, "instance_id", context),
                UnityResDBProtocol.RequireSha256(root, "settings_hash", context),
                baseValue == null ? null : UnityResDBProducerActive.Parse(baseValue),
                imported,
                deleted,
                moved,
                reasons);

            if (UnityResDBProtocol.RequireSafeInteger(root, "event_count", context) !=
                result.EventCount)
            {
                throw new InvalidDataException(
                    "change_observation_batch.event_count does not match its events.");
            }

            if (UnityResDBJson.RequireBoolean(root, "requires_bulk_reconcile", context) !=
                result.RequiresBulkReconcile)
            {
                throw new InvalidDataException(
                    "change_observation_batch.requires_bulk_reconcile must match reasons.");
            }

            if (!bytes.SequenceEqual(result.ToCanonicalBytes()))
            {
                throw new InvalidDataException(
                    "Change batch paths and arrays must be canonical and ordinally sorted.");
            }

            return result;
        }

        private static IReadOnlyList<string> FreezePaths(
            IEnumerable<string> values,
            string context)
        {
            if (values == null)
            {
                throw new ArgumentNullException(context);
            }

            return new ReadOnlyCollection<string>(values
                .Select(value => UnityResDBChangeMove.RequireCanonicalPath(value, context))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToList());
        }

        private static IReadOnlyList<string> FreezeReasons(IEnumerable<string> values)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            var result = values
                .Select(value => UnityResDBProtocol.Normalize(value, "reconcile reason"))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToList();
            foreach (var reason in result)
            {
                UnityResDBChangeReconcileReasons.Validate(reason, "reconcile reason");
            }

            return new ReadOnlyCollection<string>(result);
        }

        private static IReadOnlyList<UnityResDBChangeMove> FreezeMoves(
            IEnumerable<UnityResDBChangeMove> values)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            var result = values
                .Select(value => value ?? throw new InvalidDataException("Change move cannot be null."))
                .Distinct()
                .ToList();
            result.Sort(UnityResDBChangeMove.Compare);
            return new ReadOnlyCollection<UnityResDBChangeMove>(result);
        }

        private static IReadOnlyList<UnityResDBChangeMove> ParseMoves(
            IDictionary<string, object> root,
            string context)
        {
            var values = UnityResDBJson.RequireArray(
                UnityResDBJson.RequireMember(root, "moved", context),
                context + ".moved");
            var result = new List<UnityResDBChangeMove>(values.Count);
            UnityResDBChangeMove previous = null;
            for (var index = 0; index < values.Count; index++)
            {
                var moveContext = context + ".moved[" + index + "]";
                var value = UnityResDBJson.RequireObject(values[index], moveContext);
                UnityResDBJson.RequireExactMembers(value, moveContext, "from_path", "to_path");
                var move = new UnityResDBChangeMove(
                    UnityResDBJson.RequireString(value, "from_path", moveContext),
                    UnityResDBJson.RequireString(value, "to_path", moveContext));
                if (previous != null && UnityResDBChangeMove.Compare(previous, move) >= 0)
                {
                    throw new InvalidDataException(
                        "change_observation_batch.moved must be duplicate-free and ordinally sorted.");
                }

                result.Add(move);
                previous = move;
            }

            return new ReadOnlyCollection<UnityResDBChangeMove>(result);
        }
    }
}
