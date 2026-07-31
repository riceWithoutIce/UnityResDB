using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBCoverage
    {
        private readonly HashSet<string> additionalExcludedExtensionSet;
        private readonly HashSet<string> excludedMainTypeSet;
        private readonly HashSet<string> includedMainTypeSet;
        private readonly HashSet<string> includedTextExtensionSet;
        private readonly HashSet<string> referenceTargetMainTypeSet;

        private UnityResDBCoverage(
            int settingsSchemaVersion,
            string policy,
            string[] roots,
            string[] excludes,
            string[] includedMainTypes,
            string[] excludedMainTypes,
            string[] includedTextExtensions,
            string[] additionalExcludedExtensions,
            string[] referenceTargetMainTypes)
        {
            SettingsSchemaVersion = settingsSchemaVersion;
            Policy = policy;
            ProtocolSchemaVersion = UnityResDBProtocol.ResolveSchemaVersion(
                SettingsSchemaVersion,
                Policy);
            Roots = Array.AsReadOnly((string[])roots.Clone());
            Excludes = Array.AsReadOnly((string[])excludes.Clone());
            IncludedMainTypes = Array.AsReadOnly((string[])includedMainTypes.Clone());
            ExcludedMainTypes = Array.AsReadOnly((string[])excludedMainTypes.Clone());
            IncludedTextExtensions = Array.AsReadOnly((string[])includedTextExtensions.Clone());
            AdditionalExcludedExtensions = Array.AsReadOnly(
                (string[])additionalExcludedExtensions.Clone());
            ReferenceTargetMainTypes = Array.AsReadOnly(
                (string[])referenceTargetMainTypes.Clone());
            includedMainTypeSet = new HashSet<string>(IncludedMainTypes, StringComparer.Ordinal);
            excludedMainTypeSet = new HashSet<string>(ExcludedMainTypes, StringComparer.Ordinal);
            includedTextExtensionSet = new HashSet<string>(
                IncludedTextExtensions,
                StringComparer.Ordinal);
            additionalExcludedExtensionSet = new HashSet<string>(
                AdditionalExcludedExtensions,
                StringComparer.Ordinal);
            referenceTargetMainTypeSet = new HashSet<string>(
                ReferenceTargetMainTypes,
                StringComparer.Ordinal);
            ValidatePathRelationships();
            ValidatePolicySelections();
        }

        public int SettingsSchemaVersion { get; }
        public string Policy { get; }
        public int ProtocolSchemaVersion { get; }
        public IReadOnlyList<string> Roots { get; }
        public IReadOnlyList<string> Excludes { get; }
        public IReadOnlyList<string> IncludedMainTypes { get; }
        public IReadOnlyList<string> ExcludedMainTypes { get; }
        public IReadOnlyList<string> IncludedTextExtensions { get; }
        public IReadOnlyList<string> AdditionalExcludedExtensions { get; }
        public IReadOnlyList<string> ReferenceTargetMainTypes { get; }

        public static UnityResDBCoverage FromSettings(UnityResDBSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            return new UnityResDBCoverage(
                settings.SettingsSchemaVersion,
                settings.Policy,
                settings.Roots.ToArray(),
                settings.Excludes.ToArray(),
                settings.IncludedMainTypes.ToArray(),
                settings.ExcludedMainTypes.ToArray(),
                settings.IncludedTextExtensions.ToArray(),
                settings.AdditionalExcludedExtensions.ToArray(),
                settings.ReferenceTargetMainTypes.ToArray());
        }

        public IDictionary<string, object> ToJsonObject()
        {
            if (SettingsSchemaVersion == UnityResDBSettings.LegacySettingsSchemaVersion)
            {
                return UnityResDBJson.Object(
                    UnityResDBJson.Member(
                        "settings_schema_version",
                        (long)UnityResDBSettings.LegacySettingsSchemaVersion),
                    UnityResDBJson.Member("policy", UnityResDBSettings.LegacyPolicy),
                    UnityResDBJson.Member("roots", UnityResDBJson.Array(Roots)),
                    UnityResDBJson.Member("excludes", UnityResDBJson.Array(Excludes)),
                    UnityResDBJson.Member(
                        "included_main_types",
                        UnityResDBJson.Array(IncludedMainTypes)),
                    UnityResDBJson.Member(
                        "excluded_main_types",
                        UnityResDBJson.Array(ExcludedMainTypes)),
                    UnityResDBJson.Member(
                        "included_text_extensions",
                        UnityResDBJson.Array(IncludedTextExtensions)),
                    UnityResDBJson.Member(
                        "additional_excluded_extensions",
                        UnityResDBJson.Array(AdditionalExcludedExtensions)),
                    UnityResDBJson.Member("asset_identity", "main_asset_guid"),
                    UnityResDBJson.Member(
                        "dependency_extraction",
                        "asset_database_get_dependencies_recursive_false"),
                    UnityResDBJson.Member("dependency_scope", "direct"),
                    UnityResDBJson.Member("dependency_targets", "in_scope_targets_only"),
                    UnityResDBJson.Member("sub_assets", "excluded"),
                    UnityResDBJson.Member("dynamic_references", "excluded"));
            }

            return UnityResDBJson.Object(
                UnityResDBJson.Member(
                    "settings_schema_version",
                    (long)UnityResDBSettings.ReferenceTargetSettingsSchemaVersion),
                UnityResDBJson.Member("policy", UnityResDBSettings.ReferenceTargetPolicy),
                UnityResDBJson.Member("roots", UnityResDBJson.Array(Roots)),
                UnityResDBJson.Member("excludes", UnityResDBJson.Array(Excludes)),
                UnityResDBJson.Member("included_main_types", UnityResDBJson.Array(IncludedMainTypes)),
                UnityResDBJson.Member("excluded_main_types", UnityResDBJson.Array(ExcludedMainTypes)),
                UnityResDBJson.Member(
                    "included_text_extensions",
                    UnityResDBJson.Array(IncludedTextExtensions)),
                UnityResDBJson.Member(
                    "additional_excluded_extensions",
                    UnityResDBJson.Array(AdditionalExcludedExtensions)),
                UnityResDBJson.Member(
                    "reference_target_main_types",
                    UnityResDBJson.Array(ReferenceTargetMainTypes)),
                UnityResDBJson.Member("asset_identity", "main_asset_guid"),
                UnityResDBJson.Member("asset_name", "path_derived"),
                UnityResDBJson.Member("asset_labels", "excluded"),
                UnityResDBJson.Member(
                    "dependency_extraction",
                    "asset_database_get_dependencies_recursive_false"),
                UnityResDBJson.Member("dependency_scope", "direct"),
                UnityResDBJson.Member(
                    "dependency_targets",
                    "in_scope_resources_plus_reference_targets"),
                UnityResDBJson.Member("reference_target_metadata", "identity_only"),
                UnityResDBJson.Member(
                    "reference_target_outgoing_dependencies",
                    "excluded"),
                UnityResDBJson.Member("sub_assets", "excluded"),
                UnityResDBJson.Member("dynamic_references", "excluded"));
        }

        public string ComputeSettingsHash()
        {
            IDictionary<string, object> hashObject;
            if (SettingsSchemaVersion == UnityResDBSettings.LegacySettingsSchemaVersion)
            {
                hashObject = UnityResDBJson.Object(
                    UnityResDBJson.Member("algorithm", "unity_resdb_settings_v1"),
                    UnityResDBJson.Member(
                        "settings_schema_version",
                        UnityResDBSettings.LegacySettingsSchemaVersion),
                    UnityResDBJson.Member("policy", UnityResDBSettings.LegacyPolicy),
                    UnityResDBJson.Member("roots", UnityResDBJson.Array(Roots)),
                    UnityResDBJson.Member("excludes", UnityResDBJson.Array(Excludes)),
                    UnityResDBJson.Member(
                        "included_main_types",
                        UnityResDBJson.Array(IncludedMainTypes)),
                    UnityResDBJson.Member(
                        "excluded_main_types",
                        UnityResDBJson.Array(ExcludedMainTypes)),
                    UnityResDBJson.Member(
                        "included_text_extensions",
                        UnityResDBJson.Array(IncludedTextExtensions)),
                    UnityResDBJson.Member(
                        "additional_excluded_extensions",
                        UnityResDBJson.Array(AdditionalExcludedExtensions)));
            }
            else
            {
                hashObject = UnityResDBJson.Object(
                    UnityResDBJson.Member("algorithm", "unity_resdb_settings_v2"),
                    UnityResDBJson.Member(
                        "settings_schema_version",
                        UnityResDBSettings.ReferenceTargetSettingsSchemaVersion),
                    UnityResDBJson.Member("policy", UnityResDBSettings.ReferenceTargetPolicy),
                    UnityResDBJson.Member("roots", UnityResDBJson.Array(Roots)),
                    UnityResDBJson.Member("excludes", UnityResDBJson.Array(Excludes)),
                    UnityResDBJson.Member(
                        "included_main_types",
                        UnityResDBJson.Array(IncludedMainTypes)),
                    UnityResDBJson.Member(
                        "excluded_main_types",
                        UnityResDBJson.Array(ExcludedMainTypes)),
                    UnityResDBJson.Member(
                        "included_text_extensions",
                        UnityResDBJson.Array(IncludedTextExtensions)),
                    UnityResDBJson.Member(
                        "additional_excluded_extensions",
                        UnityResDBJson.Array(AdditionalExcludedExtensions)),
                    UnityResDBJson.Member(
                        "reference_target_main_types",
                        UnityResDBJson.Array(ReferenceTargetMainTypes)));
            }

            return UnityResDBJson.Sha256Hex(UnityResDBJson.Serialize(hashObject));
        }

        public bool Matches(UnityResDBSettings settings)
        {
            if (settings == null)
            {
                return false;
            }

            return UnityResDBJson.Serialize(ToJsonObject()).SequenceEqual(
                UnityResDBJson.Serialize(settings.CreateCoverageObject()));
        }

        public bool Includes(string path, string mainTypeId, string importerTypeId)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            var inRoot = Roots.Any(root => IsSameOrDescendant(path, root));
            var excludedByPath = Excludes.Any(exclude => IsSameOrDescendant(path, exclude));
            if (!inRoot || excludedByPath)
            {
                return false;
            }

            var extension = Path.GetExtension(path).ToLowerInvariant();
            if (UnityResDBSettings.IsHardExcludedExtension(extension) ||
                UnityResDBSettings.IsHardExcludedMainType(mainTypeId) ||
                UnityResDBSettings.IsHardExcludedImporterType(importerTypeId) ||
                additionalExcludedExtensionSet.Contains(extension))
            {
                return false;
            }

            if (UnityResDBSettings.IsOpaqueTextMainType(mainTypeId) &&
                !includedTextExtensionSet.Contains(extension))
            {
                return false;
            }

            if (includedMainTypeSet.Count > 0 && !includedMainTypeSet.Contains(mainTypeId))
            {
                return false;
            }

            return !excludedMainTypeSet.Contains(mainTypeId);
        }

        public bool IsReferenceTarget(
            string path,
            string mainTypeId,
            string importerTypeId)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            var inRoot = Roots.Any(root => IsSameOrDescendant(path, root));
            var excludedByPath = Excludes.Any(exclude => IsSameOrDescendant(path, exclude));
            if (!inRoot || excludedByPath || !referenceTargetMainTypeSet.Contains(mainTypeId))
            {
                return false;
            }

            return UnityResDBSettings.MatchesReferenceTargetType(
                Path.GetExtension(path).ToLowerInvariant(),
                mainTypeId,
                importerTypeId);
        }

        public bool TryClassifyNode(
            string path,
            string mainTypeId,
            string importerTypeId,
            out UnityResDBAssetNodeRole role)
        {
            if (Includes(path, mainTypeId, importerTypeId))
            {
                role = UnityResDBAssetNodeRole.Resource;
                return true;
            }

            if (IsReferenceTarget(path, mainTypeId, importerTypeId))
            {
                role = UnityResDBAssetNodeRole.ReferenceTarget;
                return true;
            }

            role = default(UnityResDBAssetNodeRole);
            return false;
        }

        public static UnityResDBCoverage Parse(object value)
        {
            const string context = "snapshot.coverage";
            var root = UnityResDBJson.RequireObject(value, context);
            var rawSettingsSchemaVersion = UnityResDBJson.RequireInteger(
                root,
                "settings_schema_version",
                context);
            if (rawSettingsSchemaVersion != UnityResDBSettings.LegacySettingsSchemaVersion &&
                rawSettingsSchemaVersion != UnityResDBSettings.ReferenceTargetSettingsSchemaVersion)
            {
                throw new InvalidDataException(
                    "Unsupported snapshot.coverage.settings_schema_version: " +
                    rawSettingsSchemaVersion + ".");
            }

            var settingsSchemaVersion = checked((int)rawSettingsSchemaVersion);
            if (settingsSchemaVersion == UnityResDBSettings.LegacySettingsSchemaVersion)
            {
                UnityResDBJson.RequireExactMembers(
                    root,
                    context,
                    "additional_excluded_extensions",
                    "asset_identity",
                    "dependency_extraction",
                    "dependency_scope",
                    "dependency_targets",
                    "dynamic_references",
                    "excluded_main_types",
                    "excludes",
                    "included_main_types",
                    "included_text_extensions",
                    "policy",
                    "roots",
                    "settings_schema_version",
                    "sub_assets");
            }
            else
            {
                UnityResDBJson.RequireExactMembers(
                    root,
                    context,
                    "additional_excluded_extensions",
                    "asset_identity",
                    "asset_labels",
                    "asset_name",
                    "dependency_extraction",
                    "dependency_scope",
                    "dependency_targets",
                    "dynamic_references",
                    "excluded_main_types",
                    "excludes",
                    "included_main_types",
                    "included_text_extensions",
                    "policy",
                    "reference_target_main_types",
                    "reference_target_metadata",
                    "reference_target_outgoing_dependencies",
                    "roots",
                    "settings_schema_version",
                    "sub_assets");
            }

            var policy = UnityResDBJson.RequireString(root, "policy", context);
            UnityResDBProtocol.ResolveSchemaVersion(settingsSchemaVersion, policy);
            UnityResDBProtocol.RequireConstant(root, "asset_identity", "main_asset_guid", context);
            if (settingsSchemaVersion == UnityResDBSettings.ReferenceTargetSettingsSchemaVersion)
            {
                UnityResDBProtocol.RequireConstant(root, "asset_name", "path_derived", context);
                UnityResDBProtocol.RequireConstant(root, "asset_labels", "excluded", context);
            }

            UnityResDBProtocol.RequireConstant(
                root,
                "dependency_extraction",
                "asset_database_get_dependencies_recursive_false",
                context);
            UnityResDBProtocol.RequireConstant(root, "dependency_scope", "direct", context);
            if (settingsSchemaVersion == UnityResDBSettings.LegacySettingsSchemaVersion)
            {
                UnityResDBProtocol.RequireConstant(
                    root,
                    "dependency_targets",
                    "in_scope_targets_only",
                    context);
            }
            else
            {
                UnityResDBProtocol.RequireConstant(
                    root,
                    "dependency_targets",
                    "in_scope_resources_plus_reference_targets",
                    context);
                UnityResDBProtocol.RequireConstant(
                    root,
                    "reference_target_metadata",
                    "identity_only",
                    context);
                UnityResDBProtocol.RequireConstant(
                    root,
                    "reference_target_outgoing_dependencies",
                    "excluded",
                    context);
            }

            UnityResDBProtocol.RequireConstant(root, "sub_assets", "excluded", context);
            UnityResDBProtocol.RequireConstant(root, "dynamic_references", "excluded", context);

            var roots = UnityResDBProtocol.RequireSortedStrings(
                root, "roots", context, UnityResDBProtocol.RequireAssetPath);
            if (roots.Length == 0)
            {
                throw new InvalidDataException("snapshot.coverage.roots must not be empty.");
            }

            return new UnityResDBCoverage(
                settingsSchemaVersion,
                policy,
                roots,
                UnityResDBProtocol.RequireSortedStrings(
                    root, "excludes", context, UnityResDBProtocol.RequireAssetPath),
                UnityResDBProtocol.RequireSortedStrings(
                    root, "included_main_types", context, UnityResDBProtocol.RequireTypeId),
                UnityResDBProtocol.RequireSortedStrings(
                    root, "excluded_main_types", context, UnityResDBProtocol.RequireTypeId),
                UnityResDBProtocol.RequireSortedStrings(
                    root,
                    "included_text_extensions",
                    context,
                    UnityResDBProtocol.RequireExtension),
                UnityResDBProtocol.RequireSortedStrings(
                    root,
                    "additional_excluded_extensions",
                    context,
                    UnityResDBProtocol.RequireExtension),
                settingsSchemaVersion == UnityResDBSettings.ReferenceTargetSettingsSchemaVersion
                    ? UnityResDBProtocol.RequireSortedStrings(
                        root,
                        "reference_target_main_types",
                        context,
                        UnityResDBProtocol.RequireTypeId)
                    : Array.Empty<string>());
        }

        private void ValidatePathRelationships()
        {
            for (var left = 0; left < Roots.Count; left++)
            {
                for (var right = left + 1; right < Roots.Count; right++)
                {
                    if (IsSameOrDescendant(Roots[left], Roots[right]) ||
                        IsSameOrDescendant(Roots[right], Roots[left]))
                    {
                        throw new InvalidDataException("Coverage roots must not overlap or nest.");
                    }
                }
            }

            foreach (var exclude in Excludes)
            {
                if (!Roots.Any(root => IsStrictDescendant(exclude, root)))
                {
                    throw new InvalidDataException(
                        "Coverage exclude must be strictly below a configured root: " + exclude);
                }
            }

            for (var left = 0; left < Excludes.Count; left++)
            {
                for (var right = left + 1; right < Excludes.Count; right++)
                {
                    if (IsSameOrDescendant(Excludes[left], Excludes[right]) ||
                        IsSameOrDescendant(Excludes[right], Excludes[left]))
                    {
                        throw new InvalidDataException("Coverage excludes must not overlap or nest.");
                    }
                }
            }
        }

        private void ValidatePolicySelections()
        {
            foreach (var mainType in IncludedMainTypes)
            {
                if (UnityResDBSettings.IsHardExcludedMainType(mainType))
                {
                    throw new InvalidDataException(
                        "Coverage included_main_types restores a policy hard-excluded type: " +
                        mainType + ".");
                }
            }

            foreach (var extension in IncludedTextExtensions)
            {
                if (UnityResDBSettings.IsHardExcludedExtension(extension))
                {
                    throw new InvalidDataException(
                        "Coverage included_text_extensions restores a policy hard-excluded extension: " +
                        extension + ".");
                }
            }

            foreach (var extension in AdditionalExcludedExtensions)
            {
                if (UnityResDBSettings.IsHardExcludedExtension(extension))
                {
                    throw new InvalidDataException(
                        "Coverage additional_excluded_extensions repeats a policy hard exclusion: " +
                        extension + ".");
                }
            }

            foreach (var mainType in ReferenceTargetMainTypes)
            {
                if (!UnityResDBSettings.IsAllowedReferenceTargetMainType(mainType))
                {
                    throw new InvalidDataException(
                        "Coverage reference_target_main_types contains an unsupported type: " +
                        mainType + ".");
                }

                if (excludedMainTypeSet.Contains(mainType))
                {
                    throw new InvalidDataException(
                        "Coverage reference_target_main_types overlaps excluded_main_types: " +
                        mainType + ".");
                }
            }

            if (SettingsSchemaVersion == UnityResDBSettings.LegacySettingsSchemaVersion &&
                ReferenceTargetMainTypes.Count != 0)
            {
                throw new InvalidDataException(
                    "Coverage settings schema v1 cannot configure reference_target_main_types.");
            }
        }

        private static bool IsSameOrDescendant(string path, string ancestor)
        {
            return string.Equals(path, ancestor, StringComparison.Ordinal) ||
                IsStrictDescendant(path, ancestor);
        }

        private static bool IsStrictDescendant(string path, string ancestor)
        {
            return path.StartsWith(ancestor + "/", StringComparison.Ordinal);
        }
    }

    internal sealed class UnityResDBPayloadDescriptor : IEquatable<UnityResDBPayloadDescriptor>
    {
        public const string AssetsFileName = "assets.jsonl";
        public const string EdgesFileName = "edges.jsonl";
        public const string OperationsFileName = "operations.jsonl";

        public UnityResDBPayloadDescriptor(
            string fileName,
            long recordCount,
            long byteCount,
            string sha256)
        {
            FileName = ValidateFileName(fileName);
            RecordCount = ValidateCount(recordCount, nameof(recordCount));
            ByteCount = ValidateCount(byteCount, nameof(byteCount));
            Sha256 = UnityResDBProtocol.RequireSha256(sha256, nameof(sha256));
        }

        public string FileName { get; }
        public long RecordCount { get; }
        public long ByteCount { get; }
        public string Sha256 { get; }

        public static UnityResDBPayloadDescriptor FromBytes(
            string fileName,
            long recordCount,
            byte[] bytes)
        {
            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }

            return new UnityResDBPayloadDescriptor(
                fileName,
                recordCount,
                bytes.LongLength,
                UnityResDBJson.Sha256Hex(bytes));
        }

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("file", FileName),
                UnityResDBJson.Member("record_count", RecordCount),
                UnityResDBJson.Member("byte_count", ByteCount),
                UnityResDBJson.Member("sha256", Sha256));
        }

        public static UnityResDBPayloadDescriptor Parse(object value, string context)
        {
            var root = UnityResDBJson.RequireObject(value, context);
            UnityResDBJson.RequireExactMembers(
                root, context, "byte_count", "file", "record_count", "sha256");
            return new UnityResDBPayloadDescriptor(
                UnityResDBJson.RequireString(root, "file", context),
                UnityResDBProtocol.RequireSafeInteger(root, "record_count", context),
                UnityResDBProtocol.RequireSafeInteger(root, "byte_count", context),
                UnityResDBProtocol.RequireSha256(root, "sha256", context));
        }

        public bool Equals(UnityResDBPayloadDescriptor other)
        {
            return other != null &&
                string.Equals(FileName, other.FileName, StringComparison.Ordinal) &&
                RecordCount == other.RecordCount &&
                ByteCount == other.ByteCount &&
                string.Equals(Sha256, other.Sha256, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as UnityResDBPayloadDescriptor);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = StringComparer.Ordinal.GetHashCode(FileName);
                hash = (hash * 397) ^ RecordCount.GetHashCode();
                hash = (hash * 397) ^ ByteCount.GetHashCode();
                hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(Sha256);
                return hash;
            }
        }

        private static string ValidateFileName(string value)
        {
            value = UnityResDBProtocol.Normalize(value, nameof(value));
            if (value.Length == 0 ||
                !string.Equals(Path.GetFileName(value), value, StringComparison.Ordinal) ||
                value.IndexOf(Path.DirectorySeparatorChar) >= 0 ||
                value.IndexOf(Path.AltDirectorySeparatorChar) >= 0)
            {
                throw new InvalidDataException("Payload descriptor file must be a basename.");
            }

            return value;
        }

        private static long ValidateCount(long value, string name)
        {
            if (value < 0 || value > UnityResDBProtocol.MaxSafeInteger)
            {
                throw new ArgumentOutOfRangeException(name);
            }

            return value;
        }
    }

    internal sealed class UnityResDBSnapshotManifest
    {
        private UnityResDBSnapshotManifest(
            string producerVersion,
            string projectId,
            string instanceId,
            string settingsHash,
            UnityResDBCoverage coverage,
            string generation,
            string createdUtc,
            UnityResDBPayloadDescriptor assets,
            UnityResDBPayloadDescriptor dependencyEdges)
        {
            ProducerVersion = UnityResDBProtocol.RequireVersion(producerVersion, nameof(producerVersion));
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            InstanceId = UnityResDBProtocol.RequireSha256(instanceId, nameof(instanceId));
            SettingsHash = UnityResDBProtocol.RequireSha256(settingsHash, nameof(settingsHash));
            Coverage = coverage ?? throw new ArgumentNullException(nameof(coverage));
            Generation = UnityResDBProtocol.RequireUuidV4(generation, nameof(generation));
            CreatedUtc = UnityResDBProtocol.RequireCreatedUtc(createdUtc, nameof(createdUtc));
            Assets = assets ?? throw new ArgumentNullException(nameof(assets));
            DependencyEdges = dependencyEdges ?? throw new ArgumentNullException(nameof(dependencyEdges));
            if (!string.Equals(Assets.FileName, UnityResDBPayloadDescriptor.AssetsFileName, StringComparison.Ordinal) ||
                !string.Equals(
                    DependencyEdges.FileName,
                    UnityResDBPayloadDescriptor.EdgesFileName,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException("Snapshot payload descriptor filenames are fixed by protocol.");
            }

            if (!string.Equals(Coverage.ComputeSettingsHash(), SettingsHash, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Snapshot coverage does not reproduce its settings_hash.");
            }
        }

        public int ProtocolSchemaVersion => Coverage.ProtocolSchemaVersion;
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
        public UnityResDBPayloadDescriptor Assets { get; }
        public UnityResDBPayloadDescriptor DependencyEdges { get; }

        public static UnityResDBSnapshotManifest Create(
            UnityResDBSettings settings,
            string generation,
            DateTime createdUtc,
            UnityResDBPayloadDescriptor assets,
            UnityResDBPayloadDescriptor dependencyEdges)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            return new UnityResDBSnapshotManifest(
                UnityResDBBuildEpoch.PackageVersion,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                UnityResDBCoverage.FromSettings(settings),
                generation,
                UnityResDBProtocol.FormatCreatedUtc(createdUtc),
                assets,
                dependencyEdges);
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

        public byte[] ToCanonicalBytes()
        {
            return UnityResDBJson.Serialize(ToJsonObject(), appendLf: true);
        }

        public void ValidateFor(UnityResDBSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (!string.Equals(ProjectId, settings.ProjectId, StringComparison.Ordinal) ||
                !string.Equals(InstanceId, settings.InstanceId, StringComparison.Ordinal) ||
                !string.Equals(SettingsHash, settings.SettingsHash, StringComparison.Ordinal) ||
                !Coverage.Matches(settings))
            {
                throw new InvalidDataException(
                    "Snapshot manifest identity or coverage does not match the selected Unity project.");
            }
        }

        public static UnityResDBSnapshotManifest ParseCanonical(byte[] bytes)
        {
            return Parse(UnityResDBProtocol.ParseCanonicalObject(bytes, "snapshot"));
        }

        public static UnityResDBSnapshotManifest Parse(object value)
        {
            const string context = "snapshot";
            var root = UnityResDBJson.RequireObject(value, context);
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
            var coverage = UnityResDBCoverage.Parse(
                UnityResDBJson.RequireMember(root, "coverage", context));
            if (protocolSchemaVersion != coverage.ProtocolSchemaVersion)
            {
                throw new InvalidDataException(
                    "Snapshot protocol_schema_version does not match its coverage version.");
            }

            return new UnityResDBSnapshotManifest(
                UnityResDBProtocol.RequireVersion(
                    UnityResDBJson.RequireString(root, "producer_version", context),
                    context + ".producer_version"),
                UnityResDBProtocol.RequireUuidV4(root, "project_id", context),
                UnityResDBProtocol.RequireSha256(root, "instance_id", context),
                UnityResDBProtocol.RequireSha256(root, "settings_hash", context),
                coverage,
                UnityResDBProtocol.RequireUuidV4(root, "generation", context),
                UnityResDBProtocol.RequireCreatedUtc(
                    UnityResDBJson.RequireString(root, "created_utc", context),
                    context + ".created_utc"),
                UnityResDBPayloadDescriptor.Parse(
                    UnityResDBJson.RequireMember(root, "assets", context),
                    context + ".assets"),
                UnityResDBPayloadDescriptor.Parse(
                    UnityResDBJson.RequireMember(root, "dependency_edges", context),
                    context + ".dependency_edges"));
        }
    }

    internal sealed class UnityResDBProducerActive : IEquatable<UnityResDBProducerActive>
    {
        public UnityResDBProducerActive(
            string generation,
            string settingsHash,
            string snapshotManifestSha256,
            long producedSequence,
            string headManifestSha256)
        {
            Generation = UnityResDBProtocol.RequireUuidV4(generation, nameof(generation));
            SettingsHash = UnityResDBProtocol.RequireSha256(settingsHash, nameof(settingsHash));
            SnapshotManifestSha256 = UnityResDBProtocol.RequireSha256(
                snapshotManifestSha256,
                nameof(snapshotManifestSha256));
            if (producedSequence < 0 || producedSequence > UnityResDBProtocol.MaxSafeInteger)
            {
                throw new ArgumentOutOfRangeException(nameof(producedSequence));
            }

            ProducedSequence = producedSequence;
            HeadManifestSha256 = UnityResDBProtocol.RequireSha256(
                headManifestSha256,
                nameof(headManifestSha256));
            if (ProducedSequence == 0 && !string.Equals(
                HeadManifestSha256,
                SnapshotManifestSha256,
                StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "A sequence-zero producer head must equal the snapshot manifest hash.");
            }
        }

        public string Generation { get; }
        public string SettingsHash { get; }
        public string SnapshotManifestSha256 { get; }
        public long ProducedSequence { get; }
        public string HeadManifestSha256 { get; }

        public static UnityResDBProducerActive ForSnapshot(
            string generation,
            string settingsHash,
            string snapshotManifestSha256)
        {
            return new UnityResDBProducerActive(
                generation,
                settingsHash,
                snapshotManifestSha256,
                0,
                snapshotManifestSha256);
        }

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("generation", Generation),
                UnityResDBJson.Member("settings_hash", SettingsHash),
                UnityResDBJson.Member("snapshot_manifest_sha256", SnapshotManifestSha256),
                UnityResDBJson.Member("produced_sequence", ProducedSequence),
                UnityResDBJson.Member("head_manifest_sha256", HeadManifestSha256));
        }

        public static UnityResDBProducerActive Parse(object value)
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
            return new UnityResDBProducerActive(
                UnityResDBProtocol.RequireUuidV4(root, "generation", context),
                UnityResDBProtocol.RequireSha256(root, "settings_hash", context),
                UnityResDBProtocol.RequireSha256(root, "snapshot_manifest_sha256", context),
                UnityResDBProtocol.RequireSafeInteger(root, "produced_sequence", context),
                UnityResDBProtocol.RequireSha256(root, "head_manifest_sha256", context));
        }

        public bool Equals(UnityResDBProducerActive other)
        {
            return other != null &&
                string.Equals(Generation, other.Generation, StringComparison.Ordinal) &&
                string.Equals(SettingsHash, other.SettingsHash, StringComparison.Ordinal) &&
                string.Equals(
                    SnapshotManifestSha256,
                    other.SnapshotManifestSha256,
                    StringComparison.Ordinal) &&
                ProducedSequence == other.ProducedSequence &&
                string.Equals(HeadManifestSha256, other.HeadManifestSha256, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as UnityResDBProducerActive);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = StringComparer.Ordinal.GetHashCode(Generation);
                hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(SettingsHash);
                hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(SnapshotManifestSha256);
                hash = (hash * 397) ^ ProducedSequence.GetHashCode();
                hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(HeadManifestSha256);
                return hash;
            }
        }
    }

    internal static class UnityResDBProducerPhases
    {
        public const string Building = "building";
        public const string Reconciling = "reconciling";
        public const string Ready = "ready";
        public const string Failed = "failed";
        public const string ResourceLimit = "resource_limit";

        public static string Validate(string value)
        {
            value = UnityResDBProtocol.Normalize(value, nameof(value));
            if (value != Building && value != Reconciling && value != Ready && value != Failed &&
                value != ResourceLimit)
            {
                throw new InvalidDataException("Unsupported producer phase: " + value + ".");
            }

            return value;
        }
    }

    internal sealed class UnityResDBProducerState : IEquatable<UnityResDBProducerState>
    {
        public UnityResDBProducerState(
            string producerVersion,
            string projectId,
            string instanceId,
            string settingsHash,
            string phase,
            bool dirty,
            long pendingCount,
            UnityResDBProducerActive active,
            string stagingGeneration,
            string lastError)
            : this(
                UnityResDBProtocol.LegacySchemaVersion,
                producerVersion,
                projectId,
                instanceId,
                settingsHash,
                phase,
                dirty,
                pendingCount,
                active,
                stagingGeneration,
                lastError)
        {
        }

        public UnityResDBProducerState(
            int protocolSchemaVersion,
            string producerVersion,
            string projectId,
            string instanceId,
            string settingsHash,
            string phase,
            bool dirty,
            long pendingCount,
            UnityResDBProducerActive active,
            string stagingGeneration,
            string lastError)
        {
            ProtocolSchemaVersion = UnityResDBProtocol.RequireSupportedSchemaVersion(
                protocolSchemaVersion,
                nameof(protocolSchemaVersion));
            ProducerVersion = UnityResDBProtocol.RequireVersion(producerVersion, nameof(producerVersion));
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, nameof(projectId));
            InstanceId = UnityResDBProtocol.RequireSha256(instanceId, nameof(instanceId));
            SettingsHash = UnityResDBProtocol.RequireSha256(settingsHash, nameof(settingsHash));
            Phase = UnityResDBProducerPhases.Validate(phase);
            Dirty = dirty;
            if (pendingCount < 0 || pendingCount > UnityResDBProtocol.MaxSafeInteger)
            {
                throw new ArgumentOutOfRangeException(nameof(pendingCount));
            }

            PendingCount = pendingCount;
            Active = active;
            StagingGeneration = stagingGeneration == null
                ? null
                : UnityResDBProtocol.RequireUuidV4(stagingGeneration, nameof(stagingGeneration));
            LastError = ValidateLastError(lastError);
            ValidateInvariants();
        }

        public int ProtocolSchemaVersion { get; }
        public string ProducerVersion { get; }
        public string ProjectId { get; }
        public string InstanceId { get; }
        public string SettingsHash { get; }
        public string Phase { get; }
        public bool Dirty { get; }
        public long PendingCount { get; }
        public UnityResDBProducerActive Active { get; }
        public string StagingGeneration { get; }
        public string LastError { get; }

        public static UnityResDBProducerState CreateInitial(UnityResDBSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            return new UnityResDBProducerState(
                settings.ProtocolSchemaVersion,
                UnityResDBBuildEpoch.PackageVersion,
                settings.ProjectId,
                settings.InstanceId,
                settings.SettingsHash,
                UnityResDBProducerPhases.Building,
                false,
                0,
                null,
                null,
                null);
        }

        public IDictionary<string, object> ToJsonObject()
        {
            return UnityResDBJson.Object(
                UnityResDBJson.Member("state_type", "producer"),
                UnityResDBJson.Member("protocol_schema_version", ProtocolSchemaVersion),
                UnityResDBJson.Member("producer_version", ProducerVersion),
                UnityResDBJson.Member("project_id", ProjectId),
                UnityResDBJson.Member("instance_id", InstanceId),
                UnityResDBJson.Member("settings_hash", SettingsHash),
                UnityResDBJson.Member("phase", Phase),
                UnityResDBJson.Member("dirty", Dirty),
                UnityResDBJson.Member("pending_count", PendingCount),
                UnityResDBJson.Member("active", Active?.ToJsonObject()),
                UnityResDBJson.Member("staging_generation", StagingGeneration),
                UnityResDBJson.Member("last_error", LastError));
        }

        public byte[] ToCanonicalBytes()
        {
            return UnityResDBJson.Serialize(ToJsonObject(), appendLf: true);
        }

        public static UnityResDBProducerState ParseCanonical(byte[] bytes)
        {
            return Parse(UnityResDBProtocol.ParseCanonicalObject(bytes, "producer_state"));
        }

        public static UnityResDBProducerState Parse(object value)
        {
            const string context = "producer_state";
            var root = UnityResDBJson.RequireObject(value, context);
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

            var activeValue = UnityResDBJson.RequireMember(root, "active", context);
            var stagingValue = UnityResDBJson.RequireMember(root, "staging_generation", context);
            var errorValue = UnityResDBJson.RequireMember(root, "last_error", context);
            return new UnityResDBProducerState(
                protocolSchemaVersion,
                UnityResDBProtocol.RequireVersion(
                    UnityResDBJson.RequireString(root, "producer_version", context),
                    context + ".producer_version"),
                UnityResDBProtocol.RequireUuidV4(root, "project_id", context),
                UnityResDBProtocol.RequireSha256(root, "instance_id", context),
                UnityResDBProtocol.RequireSha256(root, "settings_hash", context),
                UnityResDBJson.RequireString(root, "phase", context),
                UnityResDBJson.RequireBoolean(root, "dirty", context),
                UnityResDBProtocol.RequireSafeInteger(root, "pending_count", context),
                activeValue == null ? null : UnityResDBProducerActive.Parse(activeValue),
                stagingValue == null
                    ? null
                    : RequireStringValue(stagingValue, context + ".staging_generation"),
                errorValue == null ? null : RequireStringValue(errorValue, context + ".last_error"));
        }

        public bool Equals(UnityResDBProducerState other)
        {
            return other != null &&
                ProtocolSchemaVersion == other.ProtocolSchemaVersion &&
                string.Equals(ProducerVersion, other.ProducerVersion, StringComparison.Ordinal) &&
                string.Equals(ProjectId, other.ProjectId, StringComparison.Ordinal) &&
                string.Equals(InstanceId, other.InstanceId, StringComparison.Ordinal) &&
                string.Equals(SettingsHash, other.SettingsHash, StringComparison.Ordinal) &&
                string.Equals(Phase, other.Phase, StringComparison.Ordinal) &&
                Dirty == other.Dirty && PendingCount == other.PendingCount &&
                Equals(Active, other.Active) &&
                string.Equals(StagingGeneration, other.StagingGeneration, StringComparison.Ordinal) &&
                string.Equals(LastError, other.LastError, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as UnityResDBProducerState);
        }

        public override int GetHashCode()
        {
            return UnityResDBJson.Sha256Hex(ToCanonicalBytes()).GetHashCode();
        }

        private static string RequireStringValue(object value, string context)
        {
            if (!(value is string result))
            {
                throw new InvalidDataException(context + " must be a string or null.");
            }

            return result.Normalize(NormalizationForm.FormC);
        }

        private static string ValidateLastError(string value)
        {
            if (value == null)
            {
                return null;
            }

            value = value.Normalize(NormalizationForm.FormC);
            if (value.Length == 0 || value.Length > UnityResDBProtocol.MaxErrorLength)
            {
                throw new InvalidDataException(
                    "last_error must contain between 1 and " +
                    UnityResDBProtocol.MaxErrorLength + " characters when present.");
            }

            return value;
        }

        private void ValidateInvariants()
        {
            if (Active != null && StagingGeneration != null &&
                string.Equals(Active.Generation, StagingGeneration, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "staging_generation must differ from the published active generation.");
            }

            if (Phase == UnityResDBProducerPhases.Ready)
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


            if (Phase == UnityResDBProducerPhases.ResourceLimit && LastError == null)
            {
                throw new InvalidDataException(
                    "A resource_limit producer state requires diagnostic last_error.");
            }
        }
    }
}
