using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBSettings
    {
        public const int LegacySettingsSchemaVersion = UnityResDBProtocol.LegacySettingsSchemaVersion;
        public const int ReferenceTargetSettingsSchemaVersion =
            UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion;
        public const int SupportedSettingsSchemaVersion = ReferenceTargetSettingsSchemaVersion;
        public const string LegacyPolicy = UnityResDBProtocol.LegacyCoveragePolicy;
        public const string ReferenceTargetPolicy = UnityResDBProtocol.ReferenceTargetCoveragePolicy;
        public const string SupportedPolicy = ReferenceTargetPolicy;

        private static readonly HashSet<string> HardExcludedExtensions = new HashSet<string>(
            new[]
            {
                ".a", ".aar", ".asm", ".asmdef", ".asmref", ".bash", ".bat", ".boo",
                ".bundle", ".c", ".cc", ".cg", ".cginc", ".cjs", ".class", ".cmd",
                ".compute", ".cpp", ".cs", ".csx", ".cxx", ".dll", ".dylib", ".exe",
                ".fish", ".framework", ".fs", ".fsx", ".glsl", ".glslinc", ".go", ".h",
                ".hh", ".hlsl", ".hlslinc", ".hlsli", ".hpp", ".hxx", ".inc", ".jar",
                ".java", ".js", ".jsx", ".kt", ".kts", ".lib", ".lua", ".luac", ".m",
                ".mdb", ".metal", ".meta", ".mjs", ".mm", ".pdb", ".php", ".pl", ".ps1",
                ".psm1", ".py", ".pyw", ".raytrace", ".rb", ".rs", ".rsp", ".s", ".sh",
                ".shader", ".shadergraph", ".shadersubgraph", ".shadervariants", ".so",
                ".swift", ".ts", ".tsx", ".vb", ".vbs", ".vfx", ".vfxblock",
                ".vfxoperator", ".wasm", ".winmd", ".zsh"
            },
            StringComparer.Ordinal);

        private static readonly HashSet<string> HardExcludedMainTypes = new HashSet<string>(
            new[]
            {
                GetTypeId(typeof(MonoScript)),
                GetTypeId(typeof(Shader)),
                GetTypeId(typeof(ComputeShader)),
                GetTypeId(typeof(ShaderVariantCollection))
            },
            StringComparer.Ordinal);

        private static readonly HashSet<string> HardExcludedImporterTypes = new HashSet<string>(
            new[]
            {
                GetTypeId(typeof(MonoImporter)),
                GetTypeId(typeof(PluginImporter))
            },
            StringComparer.Ordinal);

        private static readonly HashSet<string> AllowedReferenceTargetMainTypes =
            new HashSet<string>(
                new[]
                {
                    GetTypeId(typeof(MonoScript)),
                    GetTypeId(typeof(Shader))
                },
                StringComparer.Ordinal);

        private readonly HashSet<string> additionalExcludedExtensionSet;
        private readonly HashSet<string> excludedMainTypeSet;
        private readonly HashSet<string> includedMainTypeSet;
        private readonly HashSet<string> includedTextExtensionSet;
        private readonly HashSet<string> referenceTargetMainTypeSet;
        private readonly UnityResDBCoverageExclusionMatcher coverageExclusions;

        private UnityResDBSettings(
            string projectRoot,
            string projectId,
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
            ProjectRoot = projectRoot;
            ProjectId = projectId;
            SettingsSchemaVersion = settingsSchemaVersion;
            Policy = policy;
            Roots = Freeze(roots);
            Excludes = Freeze(excludes);
            IncludedMainTypes = Freeze(includedMainTypes);
            ExcludedMainTypes = Freeze(excludedMainTypes);
            IncludedTextExtensions = Freeze(includedTextExtensions);
            AdditionalExcludedExtensions = Freeze(additionalExcludedExtensions);
            ReferenceTargetMainTypes = Freeze(referenceTargetMainTypes);

            includedMainTypeSet = new HashSet<string>(IncludedMainTypes, StringComparer.Ordinal);
            excludedMainTypeSet = new HashSet<string>(ExcludedMainTypes, StringComparer.Ordinal);
            includedTextExtensionSet = new HashSet<string>(IncludedTextExtensions, StringComparer.Ordinal);
            additionalExcludedExtensionSet = new HashSet<string>(AdditionalExcludedExtensions, StringComparer.Ordinal);
            referenceTargetMainTypeSet = new HashSet<string>(
                ReferenceTargetMainTypes,
                StringComparer.Ordinal);
            coverageExclusions = new UnityResDBCoverageExclusionMatcher(Excludes);

            NormalizedProjectRoot = UnityResDBProjectBindingIdentity.NormalizeProjectRoot(projectRoot);
            InstanceId = UnityResDBProjectBindingIdentity.ComputeInstanceId(projectRoot, ProjectId);
            SettingsHash = UnityResDBJson.Sha256Hex(UnityResDBJson.Serialize(CreateSettingsHashObject()));
        }

        public string ProjectRoot { get; }

        public string NormalizedProjectRoot { get; }

        public string ProjectId { get; }

        public string InstanceId { get; }

        public string SettingsHash { get; }

        public int SettingsSchemaVersion { get; }

        public string Policy { get; }

        public int ProtocolSchemaVersion => UnityResDBProtocol.ResolveSchemaVersion(
            SettingsSchemaVersion,
            Policy);

        public IReadOnlyList<string> Roots { get; }

        public IReadOnlyList<string> Excludes { get; }

        public IReadOnlyList<string> IncludedMainTypes { get; }

        public IReadOnlyList<string> ExcludedMainTypes { get; }

        public IReadOnlyList<string> IncludedTextExtensions { get; }

        public IReadOnlyList<string> AdditionalExcludedExtensions { get; }

        public IReadOnlyList<string> ReferenceTargetMainTypes { get; }

        internal void RequireBoundedProducerProtocol()
        {
            if (ProtocolSchemaVersion != UnityResDBProtocol.ReferenceTargetSchemaVersion)
            {
                throw new InvalidDataException(
                    "Unity ResDB production builds require settings schema v2 with policy '" +
                    ReferenceTargetPolicy + "'. Legacy schema v1 remains readable but cannot build.");
            }
        }

        public static UnityResDBSettings Load(string projectRoot)
        {
            var fullProjectRoot = ValidateProjectRoot(projectRoot);
            var settingsPath = Path.GetFullPath(
                Path.Combine(fullProjectRoot, "ProjectSettings", "UnityResDBSettings.json"));
            RequirePathUnder(settingsPath, Path.Combine(fullProjectRoot, "ProjectSettings"), "settings file");
            if (!File.Exists(settingsPath))
            {
                throw new FileNotFoundException("UnityResDB settings file was not found.", settingsPath);
            }

            return Parse(fullProjectRoot, File.ReadAllBytes(settingsPath), validateRootFolders: true);
        }

        public static UnityResDBSettings LoadOrCreateForAdoption(string projectRoot)
        {
            var fullProjectRoot = ValidateProjectRoot(projectRoot);
            var settingsPath = Path.GetFullPath(
                Path.Combine(fullProjectRoot, "ProjectSettings", "UnityResDBSettings.json"));
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                settingsPath,
                fullProjectRoot,
                "Unity ResDB settings file");
            if (File.Exists(UnityResDBAtomicFile.GetFileSystemPath(settingsPath)))
            {
                return Load(fullProjectRoot);
            }

            var bytes = CreateDefaultAdoptionBytes(Guid.NewGuid().ToString("D"));
            try
            {
                UnityResDBAtomicFile.WriteNew(fullProjectRoot, settingsPath, bytes);
            }
            catch (IOException) when (File.Exists(
                UnityResDBAtomicFile.GetFileSystemPath(settingsPath)))
            {
                // A concurrent explicit adoption won the create-new boundary.
            }
            return Load(fullProjectRoot);
        }

        internal static byte[] CreateDefaultAdoptionBytes(string projectId)
        {
            return UnityResDBProjectBindingSettings.CreateDefaultAdoptionBytes(projectId);
        }

        internal static UnityResDBSettings LoadWithoutAssetDatabase(string projectRoot)
        {
            var fullProjectRoot = ValidateProjectRoot(projectRoot);
            var settingsPath = Path.GetFullPath(
                Path.Combine(fullProjectRoot, "ProjectSettings", "UnityResDBSettings.json"));
            RequirePathUnder(settingsPath, Path.Combine(fullProjectRoot, "ProjectSettings"), "settings file");
            if (!File.Exists(settingsPath))
            {
                throw new FileNotFoundException("UnityResDB settings file was not found.", settingsPath);
            }

            return Parse(fullProjectRoot, File.ReadAllBytes(settingsPath), validateRootFolders: false);
        }

        internal static UnityResDBSettings Parse(string projectRoot, byte[] bytes)
        {
            return Parse(projectRoot, bytes, validateRootFolders: true);
        }

        private static UnityResDBSettings Parse(
            string projectRoot,
            byte[] bytes,
            bool validateRootFolders)
        {
            var fullProjectRoot = ValidateProjectRoot(projectRoot);
            var root = UnityResDBJson.RequireObject(UnityResDBJson.Parse(bytes), "settings");
            UnityResDBJson.RequireExactMembers(
                root,
                "settings",
                "settings_schema_version",
                "project_id",
                "coverage");

            var rawSchemaVersion = UnityResDBJson.RequireInteger(
                root,
                "settings_schema_version",
                "settings");
            if (rawSchemaVersion != LegacySettingsSchemaVersion &&
                rawSchemaVersion != ReferenceTargetSettingsSchemaVersion)
            {
                throw new InvalidDataException(
                    "Unsupported settings_schema_version: " + rawSchemaVersion + ".");
            }

            var schemaVersion = checked((int)rawSchemaVersion);

            var projectId = UnityResDBJson.RequireString(root, "project_id", "settings");
            ValidateUuidV4(projectId, "project_id");

            var coverage = UnityResDBJson.RequireObject(
                UnityResDBJson.RequireMember(root, "coverage", "settings"),
                "settings.coverage");
            if (schemaVersion == LegacySettingsSchemaVersion)
            {
                UnityResDBJson.RequireExactMembers(
                    coverage,
                    "settings.coverage",
                    "policy",
                    "roots",
                    "excludes",
                    "included_main_types",
                    "excluded_main_types",
                    "included_text_extensions",
                    "additional_excluded_extensions");
            }
            else
            {
                UnityResDBJson.RequireExactMembers(
                    coverage,
                    "settings.coverage",
                    "policy",
                    "roots",
                    "excludes",
                    "included_main_types",
                    "excluded_main_types",
                    "included_text_extensions",
                    "additional_excluded_extensions",
                    "reference_target_main_types");
            }

            var policy = UnityResDBJson.RequireString(coverage, "policy", "settings.coverage");
            UnityResDBProtocol.ResolveSchemaVersion(schemaVersion, policy);

            var roots = UnityResDBJson.RequireStringArray(coverage, "roots", "settings.coverage");
            var excludes = UnityResDBJson.RequireStringArray(coverage, "excludes", "settings.coverage");
            var includedMainTypes = UnityResDBJson.RequireStringArray(
                coverage, "included_main_types", "settings.coverage");
            var excludedMainTypes = UnityResDBJson.RequireStringArray(
                coverage, "excluded_main_types", "settings.coverage");
            var includedTextExtensions = UnityResDBJson.RequireStringArray(
                coverage, "included_text_extensions", "settings.coverage");
            var additionalExcludedExtensions = UnityResDBJson.RequireStringArray(
                coverage, "additional_excluded_extensions", "settings.coverage");
            var referenceTargetMainTypes = schemaVersion == ReferenceTargetSettingsSchemaVersion
                ? UnityResDBJson.RequireStringArray(
                    coverage,
                    "reference_target_main_types",
                    "settings.coverage")
                : Array.Empty<string>();

            ValidateCoverage(
                schemaVersion,
                policy,
                roots,
                excludes,
                includedMainTypes,
                excludedMainTypes,
                includedTextExtensions,
                additionalExcludedExtensions,
                referenceTargetMainTypes);
            if (validateRootFolders)
            {
                ValidateRootFolders(roots);
            }

            return new UnityResDBSettings(
                fullProjectRoot,
                projectId,
                schemaVersion,
                policy,
                roots,
                excludes,
                includedMainTypes,
                excludedMainTypes,
                includedTextExtensions,
                additionalExcludedExtensions,
                referenceTargetMainTypes);
        }

        public bool Includes(
            string path,
            string mainTypeId,
            string importerTypeId)
        {
            path = Normalize(path);
            if (!ContainsPath(path))
            {
                return false;
            }

            var extension = Path.GetExtension(path).ToLowerInvariant();
            if (IsHardExcludedExtension(extension) ||
                IsHardExcludedMainType(mainTypeId) ||
                IsHardExcludedImporterType(importerTypeId) ||
                additionalExcludedExtensionSet.Contains(extension))
            {
                return false;
            }

            if (IsOpaqueTextMainType(mainTypeId) && !includedTextExtensionSet.Contains(extension))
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
            path = Normalize(path);
            return ContainsPath(path) &&
                referenceTargetMainTypeSet.Contains(mainTypeId) &&
                MatchesReferenceTargetType(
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

        public bool ContainsPath(string path)
        {
            path = Normalize(path);
            return IsWithinAny(path, Roots) && !coverageExclusions.IsExcluded(path);
        }

        internal bool MayAffectIndexPath(string path)
        {
            path = Normalize(path);
            ValidateAssetPath(path, "observed");
            if (!ContainsPath(path))
            {
                return false;
            }

            var extension = Path.GetExtension(path).ToLowerInvariant();
            return (!IsHardExcludedExtension(extension) &&
                    !additionalExcludedExtensionSet.Contains(extension)) ||
                MayAffectReferenceTargetPath(path);
        }

        internal bool MayAffectReferenceTargetPath(string path)
        {
            path = Normalize(path);
            ValidateAssetPath(path, "observed reference target");
            if (!ContainsPath(path))
            {
                return false;
            }

            var extension = Path.GetExtension(path).ToLowerInvariant();
            return (string.Equals(extension, ".cs", StringComparison.Ordinal) &&
                    referenceTargetMainTypeSet.Contains(GetTypeId(typeof(MonoScript)))) ||
                (string.Equals(extension, ".shader", StringComparison.Ordinal) &&
                    referenceTargetMainTypeSet.Contains(GetTypeId(typeof(Shader))));
        }

        public IDictionary<string, object> CreateCoverageObject()
        {
            if (SettingsSchemaVersion == LegacySettingsSchemaVersion)
            {
                return UnityResDBJson.Object(
                    UnityResDBJson.Member("settings_schema_version", LegacySettingsSchemaVersion),
                    UnityResDBJson.Member("policy", LegacyPolicy),
                    UnityResDBJson.Member("roots", UnityResDBJson.Array(Roots)),
                    UnityResDBJson.Member("excludes", UnityResDBJson.Array(Excludes)),
                    UnityResDBJson.Member("included_main_types", UnityResDBJson.Array(IncludedMainTypes)),
                    UnityResDBJson.Member("excluded_main_types", UnityResDBJson.Array(ExcludedMainTypes)),
                    UnityResDBJson.Member("included_text_extensions", UnityResDBJson.Array(IncludedTextExtensions)),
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
                UnityResDBJson.Member("settings_schema_version", ReferenceTargetSettingsSchemaVersion),
                UnityResDBJson.Member("policy", ReferenceTargetPolicy),
                UnityResDBJson.Member("roots", UnityResDBJson.Array(Roots)),
                UnityResDBJson.Member("excludes", UnityResDBJson.Array(Excludes)),
                UnityResDBJson.Member("included_main_types", UnityResDBJson.Array(IncludedMainTypes)),
                UnityResDBJson.Member("excluded_main_types", UnityResDBJson.Array(ExcludedMainTypes)),
                UnityResDBJson.Member("included_text_extensions", UnityResDBJson.Array(IncludedTextExtensions)),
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
                UnityResDBJson.Member("reference_target_outgoing_dependencies", "excluded"),
                UnityResDBJson.Member("sub_assets", "excluded"),
                UnityResDBJson.Member("dynamic_references", "excluded"));
        }

        public static string GetTypeId(Type type)
        {
            if (type == null || string.IsNullOrEmpty(type.FullName))
            {
                throw new InvalidDataException("Unity asset type is missing a stable full name.");
            }

            return type.Assembly.GetName().Name + ":" + type.FullName;
        }

        internal static bool IsUnityGuid(string value)
        {
            return value != null &&
                value.Length == 32 &&
                value.All(character =>
                    (character >= '0' && character <= '9') ||
                    (character >= 'a' && character <= 'f'));
        }

        internal static bool IsHardExcludedExtension(string value)
        {
            return HardExcludedExtensions.Contains(value);
        }

        internal static bool IsHardExcludedMainType(string value)
        {
            return HardExcludedMainTypes.Contains(value);
        }

        internal static bool IsHardExcludedImporterType(string value)
        {
            return HardExcludedImporterTypes.Contains(value);
        }

        internal static bool IsOpaqueTextMainType(string value)
        {
            return string.Equals(value, GetTypeId(typeof(TextAsset)), StringComparison.Ordinal) ||
                string.Equals(value, GetTypeId(typeof(DefaultAsset)), StringComparison.Ordinal);
        }

        internal static bool IsAllowedReferenceTargetMainType(string value)
        {
            return AllowedReferenceTargetMainTypes.Contains(value);
        }

        internal static bool MatchesReferenceTargetType(
            string extension,
            string mainTypeId,
            string importerTypeId)
        {
            return (string.Equals(extension, ".cs", StringComparison.Ordinal) &&
                    string.Equals(mainTypeId, GetTypeId(typeof(MonoScript)), StringComparison.Ordinal) &&
                    string.Equals(importerTypeId, GetTypeId(typeof(MonoImporter)), StringComparison.Ordinal)) ||
                (string.Equals(extension, ".shader", StringComparison.Ordinal) &&
                    string.Equals(mainTypeId, GetTypeId(typeof(Shader)), StringComparison.Ordinal) &&
                    string.Equals(importerTypeId, GetTypeId(typeof(ShaderImporter)), StringComparison.Ordinal));
        }

        private IDictionary<string, object> CreateSettingsHashObject()
        {
            if (SettingsSchemaVersion == LegacySettingsSchemaVersion)
            {
                return UnityResDBJson.Object(
                    UnityResDBJson.Member("algorithm", "unity_resdb_settings_v1"),
                    UnityResDBJson.Member("settings_schema_version", LegacySettingsSchemaVersion),
                    UnityResDBJson.Member("policy", LegacyPolicy),
                    UnityResDBJson.Member("roots", UnityResDBJson.Array(Roots)),
                    UnityResDBJson.Member("excludes", UnityResDBJson.Array(Excludes)),
                    UnityResDBJson.Member("included_main_types", UnityResDBJson.Array(IncludedMainTypes)),
                    UnityResDBJson.Member("excluded_main_types", UnityResDBJson.Array(ExcludedMainTypes)),
                    UnityResDBJson.Member("included_text_extensions", UnityResDBJson.Array(IncludedTextExtensions)),
                    UnityResDBJson.Member(
                        "additional_excluded_extensions",
                        UnityResDBJson.Array(AdditionalExcludedExtensions)));
            }

            return UnityResDBJson.Object(
                UnityResDBJson.Member("algorithm", "unity_resdb_settings_v2"),
                UnityResDBJson.Member("settings_schema_version", ReferenceTargetSettingsSchemaVersion),
                UnityResDBJson.Member("policy", ReferenceTargetPolicy),
                UnityResDBJson.Member("roots", UnityResDBJson.Array(Roots)),
                UnityResDBJson.Member("excludes", UnityResDBJson.Array(Excludes)),
                UnityResDBJson.Member("included_main_types", UnityResDBJson.Array(IncludedMainTypes)),
                UnityResDBJson.Member("excluded_main_types", UnityResDBJson.Array(ExcludedMainTypes)),
                UnityResDBJson.Member("included_text_extensions", UnityResDBJson.Array(IncludedTextExtensions)),
                UnityResDBJson.Member(
                    "additional_excluded_extensions",
                    UnityResDBJson.Array(AdditionalExcludedExtensions)),
                UnityResDBJson.Member(
                    "reference_target_main_types",
                    UnityResDBJson.Array(ReferenceTargetMainTypes)));
        }

        private static string ValidateProjectRoot(string projectRoot)
        {
            if (string.IsNullOrWhiteSpace(projectRoot))
            {
                throw new ArgumentException("Unity project root is required.", nameof(projectRoot));
            }

            var result = Path.GetFullPath(projectRoot);
            foreach (var directory in new[] { "Assets", "Packages", "ProjectSettings" })
            {
                if (!Directory.Exists(Path.Combine(result, directory)))
                {
                    throw new InvalidDataException(
                        "Unity project root is missing required directory '" + directory + "'.");
                }
            }

            var currentProjectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."))
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            if (!string.Equals(
                result.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                currentProjectRoot,
                comparison))
            {
                throw new InvalidDataException(
                    "UnityResDB can only read AssetDatabase facts for the currently open Unity project.");
            }

            return result.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        private static void ValidateCoverage(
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
            UnityResDBProtocol.ResolveSchemaVersion(settingsSchemaVersion, policy);
            if (roots.Length == 0)
            {
                throw new InvalidDataException("settings.coverage.roots must contain at least one path.");
            }

            ValidateUnique(roots, "roots");
            ValidateUnique(excludes, "excludes");
            ValidateUnique(includedMainTypes, "included_main_types");
            ValidateUnique(excludedMainTypes, "excluded_main_types");
            ValidateUnique(includedTextExtensions, "included_text_extensions");
            ValidateUnique(additionalExcludedExtensions, "additional_excluded_extensions");
            ValidateUnique(referenceTargetMainTypes, "reference_target_main_types");

            foreach (var root in roots)
            {
                ValidateAssetPath(root, "root");
                if (string.Equals(root, "Packages", StringComparison.Ordinal))
                {
                    throw new InvalidDataException("Bare Packages is not a valid coverage root.");
                }
            }

            for (var left = 0; left < roots.Length; left++)
            {
                for (var right = left + 1; right < roots.Length; right++)
                {
                    if (IsSameOrDescendant(roots[left], roots[right]) ||
                        IsSameOrDescendant(roots[right], roots[left]))
                    {
                        throw new InvalidDataException("Coverage roots must not overlap or nest.");
                    }
                }
            }

            foreach (var exclude in excludes)
            {
                UnityResDBCoverageExclusion.RequireRule(exclude, "coverage exclude");
            }
            UnityResDBCoverageExclusion.RequireRulesWithinRoots(
                excludes,
                roots,
                "settings.coverage.excludes");

            for (var left = 0; left < excludes.Length; left++)
            {
                for (var right = left + 1; right < excludes.Length; right++)
                {
                    if (UnityResDBCoverageExclusion.ConcreteRulesOverlap(
                            excludes[left], excludes[right]))
                    {
                        throw new InvalidDataException("Coverage excludes must not overlap or nest.");
                    }
                }
            }

            foreach (var typeId in includedMainTypes.Concat(excludedMainTypes))
            {
                ValidateTypeId(typeId);
            }

            foreach (var typeId in includedMainTypes)
            {
                if (HardExcludedMainTypes.Contains(typeId))
                {
                    throw new InvalidDataException(
                        "included_main_types cannot restore a policy hard-excluded type: " + typeId);
                }
            }

            foreach (var extension in includedTextExtensions)
            {
                ValidateExtension(extension);
                if (HardExcludedExtensions.Contains(extension))
                {
                    throw new InvalidDataException(
                        "included_text_extensions cannot restore a hard-excluded extension: " + extension);
                }
            }

            foreach (var extension in additionalExcludedExtensions)
            {
                ValidateExtension(extension);
                if (HardExcludedExtensions.Contains(extension))
                {
                    throw new InvalidDataException(
                        "additional_excluded_extensions contains a redundant hard exclusion: " + extension);
                }
            }

            foreach (var typeId in referenceTargetMainTypes)
            {
                ValidateTypeId(typeId);
                if (!AllowedReferenceTargetMainTypes.Contains(typeId))
                {
                    throw new InvalidDataException(
                        "reference_target_main_types contains an unsupported type: " + typeId);
                }

                if (excludedMainTypes.Contains(typeId, StringComparer.Ordinal))
                {
                    throw new InvalidDataException(
                        "reference_target_main_types overlaps excluded_main_types: " + typeId);
                }
            }

            if (settingsSchemaVersion == LegacySettingsSchemaVersion &&
                referenceTargetMainTypes.Length != 0)
            {
                throw new InvalidDataException(
                    "settings schema v1 cannot configure reference_target_main_types.");
            }
        }

        private static void ValidateRootFolders(IEnumerable<string> roots)
        {
            foreach (var root in roots)
            {
                if (!AssetDatabase.IsValidFolder(root))
                {
                    throw new InvalidDataException("Coverage root is not a Unity asset folder: " + root);
                }

                var actual = ResolveFolderCasing(root);
                if (!string.Equals(actual, root, StringComparison.Ordinal))
                {
                    throw new InvalidDataException(
                        "Coverage root casing differs from AssetDatabase. Configured '" + root +
                        "', actual '" + actual + "'.");
                }
            }
        }

        private static string ResolveFolderCasing(string path)
        {
            if (string.Equals(path, "Assets", StringComparison.Ordinal))
            {
                return "Assets";
            }

            var guid = AssetDatabase.AssetPathToGUID(path);
            if (!string.IsNullOrEmpty(guid))
            {
                var roundTrip = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(roundTrip))
                {
                    return Normalize(roundTrip);
                }
            }

            var segments = path.Split('/');
            var current = segments[0];
            for (var index = 1; index < segments.Length; index++)
            {
                var expected = segments[index];
                var match = AssetDatabase.GetSubFolders(current)
                    .FirstOrDefault(candidate => string.Equals(
                        Path.GetFileName(candidate), expected, StringComparison.OrdinalIgnoreCase));
                if (string.IsNullOrEmpty(match))
                {
                    return path;
                }

                current = Normalize(match);
            }

            return current;
        }

        private static void ValidateAssetPath(string path, string context)
        {
            if (string.IsNullOrEmpty(path) || !string.Equals(path, Normalize(path), StringComparison.Ordinal))
            {
                throw new InvalidDataException("Invalid " + context + " asset path: " + path);
            }

            var segments = path.Split('/');
            var validPrefix = string.Equals(segments[0], "Assets", StringComparison.Ordinal) ||
                (string.Equals(segments[0], "Packages", StringComparison.Ordinal) && segments.Length >= 2);
            if (!validPrefix)
            {
                throw new InvalidDataException("Invalid " + context + " asset path prefix: " + path);
            }

            if (string.Equals(segments[0], "Packages", StringComparison.Ordinal) &&
                !IsValidPackageId(segments[1]))
            {
                throw new InvalidDataException("Invalid package id in " + context + " path: " + path);
            }

            foreach (var segment in segments)
            {
                if (string.IsNullOrEmpty(segment) || segment == "." || segment == "..")
                {
                    throw new InvalidDataException("Invalid path segment in " + context + ": " + path);
                }

                foreach (var character in segment)
                {
                    if (character < 0x20 || "\\\":*?<>|[]{}".IndexOf(character) >= 0)
                    {
                        throw new InvalidDataException(
                            "Forbidden character in " + context + " asset path: " + path);
                    }
                }
            }
        }

        private static bool IsValidPackageId(string value)
        {
            if (string.IsNullOrEmpty(value) || !IsLowerAsciiLetterOrDigit(value[0]))
            {
                return false;
            }

            return value.All(character =>
                IsLowerAsciiLetterOrDigit(character) || character == '.' || character == '_' || character == '-');
        }

        private static bool IsLowerAsciiLetterOrDigit(char value)
        {
            return (value >= 'a' && value <= 'z') || (value >= '0' && value <= '9');
        }

        private static void ValidateTypeId(string value)
        {
            var colon = value.IndexOf(':');
            if (colon <= 0 || colon != value.LastIndexOf(':') || colon == value.Length - 1 ||
                value.Any(char.IsWhiteSpace))
            {
                throw new InvalidDataException("Invalid main type identifier: " + value);
            }
        }

        private static void ValidateExtension(string value)
        {
            if (string.IsNullOrEmpty(value) || value[0] != '.' || value.Length < 2 ||
                !IsLowerAsciiLetterOrDigit(value[1]))
            {
                throw new InvalidDataException("Invalid configured extension: " + value);
            }

            for (var index = 2; index < value.Length; index++)
            {
                var character = value[index];
                if (!IsLowerAsciiLetterOrDigit(character) &&
                    character != '.' && character != '_' && character != '+' && character != '-')
                {
                    throw new InvalidDataException("Invalid configured extension: " + value);
                }
            }
        }

        private static void ValidateUuidV4(string value, string context)
        {
            if (!Guid.TryParseExact(value, "D", out var parsed) ||
                !string.Equals(parsed.ToString("D"), value, StringComparison.Ordinal) ||
                value[14] != '4' || "89ab".IndexOf(value[19]) < 0)
            {
                throw new InvalidDataException(context + " must be a lowercase RFC 4122 UUID version 4.");
            }
        }

        private static void ValidateUnique(IEnumerable<string> values, string context)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var value in values)
            {
                if (!seen.Add(value))
                {
                    throw new InvalidDataException("Duplicate value in " + context + ": " + value);
                }
            }
        }

        private static bool IsWithinAny(string path, IEnumerable<string> roots)
        {
            return roots.Any(root => IsSameOrDescendant(path, root));
        }

        private static bool IsSameOrDescendant(string path, string root)
        {
            return string.Equals(path, root, StringComparison.Ordinal) || IsStrictDescendant(path, root);
        }

        private static bool IsStrictDescendant(string path, string root)
        {
            return path.Length > root.Length &&
                path.StartsWith(root, StringComparison.Ordinal) &&
                path[root.Length] == '/';
        }

        private static string Normalize(string value)
        {
            return value.Replace('\\', '/').Normalize(NormalizationForm.FormC);
        }

        private static string NormalizeProjectRoot(string projectRoot)
        {
            var fullPath = Path.GetFullPath(projectRoot);
            var root = Path.GetPathRoot(fullPath);
            if (!string.Equals(fullPath, root, StringComparison.OrdinalIgnoreCase))
            {
                fullPath = fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }

            var normalized = Normalize(fullPath);
            if (Path.DirectorySeparatorChar == '\\')
            {
                normalized = normalized.ToLowerInvariant();
            }

            return normalized;
        }

        private static string[] Sort(IEnumerable<string> values)
        {
            return values
                .Select(value => value.Normalize(NormalizationForm.FormC))
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
        }

        private static IReadOnlyList<string> Freeze(IEnumerable<string> values)
        {
            return new ReadOnlyCollection<string>(Sort(values));
        }

        private static void RequirePathUnder(string path, string parent, string context)
        {
            var fullPath = Path.GetFullPath(path);
            var fullParent = Path.GetFullPath(parent)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            if (!fullPath.StartsWith(fullParent, comparison))
            {
                throw new InvalidDataException(context + " resolves outside the expected project directory.");
            }
        }
    }
}
