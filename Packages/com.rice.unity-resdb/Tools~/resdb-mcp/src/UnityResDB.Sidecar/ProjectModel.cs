using System.Collections.ObjectModel;
using System.Text;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar;

internal sealed class ProjectContext
{
    private const string MeasurementSuite = "phase5-large-project-v1";

    private ProjectContext(
        string projectRoot,
        SidecarSettings settings,
        string resDbRoot)
    {
        ProjectRoot = projectRoot;
        Settings = settings;
        ResDbRoot = resDbRoot;
    }

    public string ProjectRoot { get; }

    public string ResDbRoot { get; }

    public SidecarSettings Settings { get; }

    public static ProjectContext Load(string projectRoot)
    {
        if (string.IsNullOrWhiteSpace(projectRoot))
        {
            throw new ArgumentException("An explicit Unity project root is required.", nameof(projectRoot));
        }

        var fullRoot = TrimProjectRoot(Path.GetFullPath(projectRoot));
        foreach (var directory in new[] { "Assets", "Packages", "ProjectSettings" })
        {
            if (!Directory.Exists(Path.Combine(fullRoot, directory)))
            {
                throw new InvalidDataException(
                    "Unity project root is missing required directory '" + directory + "'.");
            }
        }

        UnityResDBAtomicFile.RequireNoReparsePointsBelow(
            fullRoot,
            fullRoot,
            "Unity project root");
        var settingsPath = Path.Combine(
            fullRoot,
            "ProjectSettings",
            "UnityResDBSettings.json");
        UnityResDBAtomicFile.RequireNoReparsePointsBelow(
            settingsPath,
            fullRoot,
            "UnityResDB settings");
        if (!File.Exists(settingsPath))
        {
            throw new FileNotFoundException(
                "UnityResDB settings file was not found.",
                settingsPath);
        }

        return new ProjectContext(
            fullRoot,
            SidecarSettings.Parse(
                fullRoot,
                SidecarBoundedFile.ReadAllBytes(
                    settingsPath,
                    SidecarResourceLimits.MaximumControlFileBytes,
                    "UnityResDB settings",
                    FileShare.ReadWrite | FileShare.Delete)),
            UnityResDBAtomicFile.GetDefaultResDbRoot(fullRoot));
    }

    public static ProjectContext LoadMeasurement(
        string projectRoot,
        string measurementRoot)
    {
        var project = Load(projectRoot);
        if (string.IsNullOrWhiteSpace(measurementRoot) ||
            Path.IsPathRooted(measurementRoot))
        {
            throw new ArgumentException(
                "Measurement root must be a relative Phase 5 workspace path.",
                nameof(measurementRoot));
        }

        var normalized = measurementRoot.Replace('\\', '/');
        var segments = normalized.Split('/');
        if (segments.Length != 4 ||
            !string.Equals(segments[0], "reports", StringComparison.Ordinal) ||
            !string.Equals(segments[1], MeasurementSuite, StringComparison.Ordinal) ||
            !string.Equals(segments[2], "work", StringComparison.Ordinal) ||
            !IsMeasurementWorkspaceId(segments[3]))
        {
            throw new InvalidDataException(
                "Measurement root must match reports/" + MeasurementSuite +
                "/work/<workspace-id>.");
        }

        var defaultRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(project.ProjectRoot);
        var isolatedRoot = UnityResDBAtomicFile.RequireUnder(
            defaultRoot,
            Path.Combine(defaultRoot, Path.Combine(segments)),
            "Phase 5 measurement workspace");
        if (!Directory.Exists(isolatedRoot))
        {
            throw new DirectoryNotFoundException(
                "Phase 5 measurement workspace does not exist: " + isolatedRoot);
        }

        UnityResDBAtomicFile.RequireNoReparsePointsBelow(
            isolatedRoot,
            project.ProjectRoot,
            "Phase 5 measurement workspace");
        return new ProjectContext(project.ProjectRoot, project.Settings, isolatedRoot);
    }

    private static bool IsMeasurementWorkspaceId(string value)
    {
        if (value == null || value.Length != 8)
        {
            return false;
        }

        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (!((character >= '0' && character <= '9') ||
                (character >= 'a' && character <= 'f')))
            {
                return false;
            }
        }

        return true;
    }

    private static string TrimProjectRoot(string path)
    {
        var root = Path.GetPathRoot(path);
        return string.Equals(path, root, StringComparison.OrdinalIgnoreCase)
            ? path
            : path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }
}

internal sealed class SidecarSettings
{
    private SidecarSettings(string projectRoot, string projectId, CoverageContract coverage)
    {
        ProjectRoot = projectRoot;
        ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, "settings.project_id");
        Coverage = coverage;
        NormalizedProjectRoot = NormalizeProjectRoot(projectRoot);
        InstanceId = UnityResDBJson.Sha256Hex(UnityResDBJson.Serialize(
            UnityResDBJson.Object(
                UnityResDBJson.Member("algorithm", "unity_resdb_instance_v1"),
                UnityResDBJson.Member("project_id", ProjectId),
                UnityResDBJson.Member("unity_project_root", NormalizedProjectRoot))));
        SettingsHash = coverage.ComputeSettingsHash();
    }

    public string ProjectRoot { get; }

    public string NormalizedProjectRoot { get; }

    public string ProjectId { get; }

    public string InstanceId { get; }

    public string SettingsHash { get; }

    public CoverageContract Coverage { get; }

    public int ProtocolSchemaVersion => Coverage.ProtocolSchemaVersion;

    public static SidecarSettings Parse(string projectRoot, byte[] bytes)
    {
        var root = UnityResDBJson.RequireObject(UnityResDBJson.Parse(bytes), "settings");
        UnityResDBJson.RequireExactMembers(
            root,
            "settings",
            "settings_schema_version",
            "project_id",
            "coverage");
        var rawSettingsSchemaVersion = UnityResDBJson.RequireInteger(
            root,
            "settings_schema_version",
            "settings");
        if (rawSettingsSchemaVersion != UnityResDBProtocol.LegacySettingsSchemaVersion &&
            rawSettingsSchemaVersion != UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion)
        {
            throw new InvalidDataException(
                "Unsupported settings_schema_version: " + rawSettingsSchemaVersion + ".");
        }

        var settingsSchemaVersion = checked((int)rawSettingsSchemaVersion);
        var projectId = UnityResDBProtocol.RequireUuidV4(root, "project_id", "settings");
        var coverage = CoverageContract.ParseSettings(
            settingsSchemaVersion,
            UnityResDBJson.RequireMember(root, "coverage", "settings"));
        return new SidecarSettings(projectRoot, projectId, coverage);
    }

    private static string NormalizeProjectRoot(string projectRoot)
    {
        var fullPath = Path.GetFullPath(projectRoot);
        var root = Path.GetPathRoot(fullPath);
        if (!string.Equals(fullPath, root, StringComparison.OrdinalIgnoreCase))
        {
            fullPath = fullPath.TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
        }

        var normalized = fullPath.Replace('\\', '/').Normalize(NormalizationForm.FormC);
        return OperatingSystem.IsWindows() ? normalized.ToLowerInvariant() : normalized;
    }
}

internal enum AssetNodeRole
{
    Resource,
    ReferenceTarget
}

internal sealed class CoverageContract
{
    private static readonly HashSet<string> HardExcludedExtensions = new(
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

    private static readonly HashSet<string> HardExcludedMainTypes = new(
        new[]
        {
            "UnityEditor.CoreModule:UnityEditor.MonoScript",
            "UnityEngine.CoreModule:UnityEngine.Shader",
            "UnityEngine.CoreModule:UnityEngine.ComputeShader",
            "UnityEngine.CoreModule:UnityEngine.ShaderVariantCollection"
        },
        StringComparer.Ordinal);

    private static readonly HashSet<string> HardExcludedImporterTypes = new(
        new[]
        {
            "UnityEditor.CoreModule:UnityEditor.MonoImporter",
            "UnityEditor.CoreModule:UnityEditor.PluginImporter"
        },
        StringComparer.Ordinal);

    private static readonly HashSet<string> OpaqueTextMainTypes = new(
        new[]
        {
            "UnityEngine.CoreModule:UnityEngine.TextAsset",
            "UnityEditor.CoreModule:UnityEditor.DefaultAsset"
        },
        StringComparer.Ordinal);

    private static readonly HashSet<string> AllowedReferenceTargetMainTypes = new(
        new[]
        {
            "UnityEditor.CoreModule:UnityEditor.MonoScript",
            "UnityEngine.CoreModule:UnityEngine.Shader"
        },
        StringComparer.Ordinal);

    private readonly HashSet<string> additionalExcludedExtensionSet;
    private readonly HashSet<string> excludedMainTypeSet;
    private readonly HashSet<string> includedMainTypeSet;
    private readonly HashSet<string> includedTextExtensionSet;
    private readonly HashSet<string> referenceTargetMainTypeSet;

    private CoverageContract(
        int settingsSchemaVersion,
        string policy,
        IEnumerable<string> roots,
        IEnumerable<string> excludes,
        IEnumerable<string> includedMainTypes,
        IEnumerable<string> excludedMainTypes,
        IEnumerable<string> includedTextExtensions,
        IEnumerable<string> additionalExcludedExtensions,
        IEnumerable<string> referenceTargetMainTypes)
    {
        SettingsSchemaVersion = settingsSchemaVersion;
        Policy = policy;
        ProtocolSchemaVersion = UnityResDBProtocol.ResolveSchemaVersion(
            SettingsSchemaVersion,
            Policy);
        Roots = Freeze(roots);
        Excludes = Freeze(excludes);
        IncludedMainTypes = Freeze(includedMainTypes);
        ExcludedMainTypes = Freeze(excludedMainTypes);
        IncludedTextExtensions = Freeze(includedTextExtensions);
        AdditionalExcludedExtensions = Freeze(additionalExcludedExtensions);
        ReferenceTargetMainTypes = Freeze(referenceTargetMainTypes);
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
        Validate();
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

    public static CoverageContract ParseSettings(int settingsSchemaVersion, object value)
    {
        const string context = "settings.coverage";
        var root = UnityResDBJson.RequireObject(value, context);
        if (settingsSchemaVersion == UnityResDBProtocol.LegacySettingsSchemaVersion)
        {
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "policy",
                "roots",
                "excludes",
                "included_main_types",
                "excluded_main_types",
                "included_text_extensions",
                "additional_excluded_extensions");
        }
        else if (settingsSchemaVersion == UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion)
        {
            UnityResDBJson.RequireExactMembers(
                root,
                context,
                "policy",
                "roots",
                "excludes",
                "included_main_types",
                "excluded_main_types",
                "included_text_extensions",
                "additional_excluded_extensions",
                "reference_target_main_types");
        }
        else
        {
            throw new InvalidDataException(
                "Unsupported settings.coverage schema version: " + settingsSchemaVersion + ".");
        }

        var policy = UnityResDBJson.RequireString(root, "policy", context);
        UnityResDBProtocol.ResolveSchemaVersion(settingsSchemaVersion, policy);
        return new CoverageContract(
            settingsSchemaVersion,
            policy,
            RequireUniqueStrings(root, "roots", context),
            RequireUniqueStrings(root, "excludes", context),
            RequireUniqueStrings(root, "included_main_types", context),
            RequireUniqueStrings(root, "excluded_main_types", context),
            RequireUniqueStrings(root, "included_text_extensions", context),
            RequireUniqueStrings(root, "additional_excluded_extensions", context),
            settingsSchemaVersion == UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion
                ? RequireUniqueStrings(root, "reference_target_main_types", context)
                : Array.Empty<string>());
    }

    public static CoverageContract ParseManifest(object value)
    {
        const string context = "snapshot.coverage";
        var root = UnityResDBJson.RequireObject(value, context);
        var rawSettingsSchemaVersion = UnityResDBJson.RequireInteger(
            root,
            "settings_schema_version",
            context);
        if (rawSettingsSchemaVersion != UnityResDBProtocol.LegacySettingsSchemaVersion &&
            rawSettingsSchemaVersion != UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion)
        {
            throw new InvalidDataException(
                "Unsupported snapshot.coverage.settings_schema_version: " +
                rawSettingsSchemaVersion + ".");
        }

        var settingsSchemaVersion = checked((int)rawSettingsSchemaVersion);
        if (settingsSchemaVersion == UnityResDBProtocol.LegacySettingsSchemaVersion)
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
        if (settingsSchemaVersion == UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion)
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
        if (settingsSchemaVersion == UnityResDBProtocol.LegacySettingsSchemaVersion)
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
        return new CoverageContract(
            settingsSchemaVersion,
            policy,
            UnityResDBProtocol.RequireSortedStrings(
                root,
                "roots",
                context,
                UnityResDBProtocol.RequireAssetPath),
            UnityResDBProtocol.RequireSortedStrings(
                root,
                "excludes",
                context,
                UnityResDBProtocol.RequireAssetPath),
            UnityResDBProtocol.RequireSortedStrings(
                root,
                "included_main_types",
                context,
                UnityResDBProtocol.RequireTypeId),
            UnityResDBProtocol.RequireSortedStrings(
                root,
                "excluded_main_types",
                context,
                UnityResDBProtocol.RequireTypeId),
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
            settingsSchemaVersion == UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion
                ? UnityResDBProtocol.RequireSortedStrings(
                    root,
                    "reference_target_main_types",
                    context,
                    UnityResDBProtocol.RequireTypeId)
                : Array.Empty<string>());
    }

    public IDictionary<string, object> ToJsonObject()
    {
        var result = UnityResDBJson.Object(
            UnityResDBJson.Member("settings_schema_version", SettingsSchemaVersion),
            UnityResDBJson.Member("policy", Policy),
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
        if (SettingsSchemaVersion == UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion)
        {
            result.Add(
                "reference_target_main_types",
                UnityResDBJson.Array(ReferenceTargetMainTypes));
        }

        result.Add("asset_identity", "main_asset_guid");
        if (SettingsSchemaVersion == UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion)
        {
            result.Add("asset_name", "path_derived");
            result.Add("asset_labels", "excluded");
        }

        result.Add(
            "dependency_extraction",
            "asset_database_get_dependencies_recursive_false");
        result.Add("dependency_scope", "direct");
        result.Add(
            "dependency_targets",
            SettingsSchemaVersion == UnityResDBProtocol.LegacySettingsSchemaVersion
                ? "in_scope_targets_only"
                : "in_scope_resources_plus_reference_targets");
        if (SettingsSchemaVersion == UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion)
        {
            result.Add("reference_target_metadata", "identity_only");
            result.Add("reference_target_outgoing_dependencies", "excluded");
        }

        result.Add("sub_assets", "excluded");
        result.Add("dynamic_references", "excluded");
        return result;
    }

    public byte[] ToCanonicalBytes()
    {
        return UnityResDBJson.Serialize(ToJsonObject());
    }

    public string ComputeSettingsHash()
    {
        var value = UnityResDBJson.Object(
            UnityResDBJson.Member(
                "algorithm",
                SettingsSchemaVersion == UnityResDBProtocol.LegacySettingsSchemaVersion
                    ? "unity_resdb_settings_v1"
                    : "unity_resdb_settings_v2"),
            UnityResDBJson.Member("settings_schema_version", SettingsSchemaVersion),
            UnityResDBJson.Member("policy", Policy),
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
        if (SettingsSchemaVersion == UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion)
        {
            value.Add(
                "reference_target_main_types",
                UnityResDBJson.Array(ReferenceTargetMainTypes));
        }

        return UnityResDBJson.Sha256Hex(UnityResDBJson.Serialize(value));
    }

    public bool Includes(string path, string mainType, string importerType)
    {
        var inRoot = Roots.Any(root => IsSameOrDescendant(path, root));
        var excludedByPath = Excludes.Any(exclude => IsSameOrDescendant(path, exclude));
        if (!inRoot || excludedByPath)
        {
            return false;
        }

        var extension = Path.GetExtension(path).ToLowerInvariant();
        if (HardExcludedExtensions.Contains(extension) ||
            HardExcludedMainTypes.Contains(mainType) ||
            HardExcludedImporterTypes.Contains(importerType) ||
            additionalExcludedExtensionSet.Contains(extension))
        {
            return false;
        }

        if (OpaqueTextMainTypes.Contains(mainType) &&
            !includedTextExtensionSet.Contains(extension))
        {
            return false;
        }

        if (includedMainTypeSet.Count > 0 && !includedMainTypeSet.Contains(mainType))
        {
            return false;
        }

        return !excludedMainTypeSet.Contains(mainType);
    }

    public bool IsReferenceTarget(string path, string mainType, string importerType)
    {
        var inRoot = Roots.Any(root => IsSameOrDescendant(path, root));
        var excludedByPath = Excludes.Any(exclude => IsSameOrDescendant(path, exclude));
        if (!inRoot || excludedByPath || !referenceTargetMainTypeSet.Contains(mainType))
        {
            return false;
        }

        var extension = Path.GetExtension(path).ToLowerInvariant();
        return string.Equals(extension, ".cs", StringComparison.Ordinal) &&
                string.Equals(
                    mainType,
                    "UnityEditor.CoreModule:UnityEditor.MonoScript",
                    StringComparison.Ordinal) &&
                string.Equals(
                    importerType,
                    "UnityEditor.CoreModule:UnityEditor.MonoImporter",
                    StringComparison.Ordinal) ||
            string.Equals(extension, ".shader", StringComparison.Ordinal) &&
                string.Equals(
                    mainType,
                    "UnityEngine.CoreModule:UnityEngine.Shader",
                    StringComparison.Ordinal) &&
                string.Equals(
                    importerType,
                    "UnityEditor.CoreModule:UnityEditor.ShaderImporter",
                    StringComparison.Ordinal);
    }

    public bool TryClassifyNode(
        string path,
        string mainType,
        string importerType,
        out AssetNodeRole role)
    {
        if (Includes(path, mainType, importerType))
        {
            role = AssetNodeRole.Resource;
            return true;
        }

        if (IsReferenceTarget(path, mainType, importerType))
        {
            role = AssetNodeRole.ReferenceTarget;
            return true;
        }

        role = default;
        return false;
    }

    private static IEnumerable<string> RequireUniqueStrings(
        IDictionary<string, object> root,
        string name,
        string context)
    {
        var values = UnityResDBJson.RequireStringArray(root, name, context);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var value in values)
        {
            if (!seen.Add(value))
            {
                throw new InvalidDataException(
                    context + "." + name + " contains duplicate value '" + value + "'.");
            }
        }

        return values;
    }

    private static IReadOnlyList<string> Freeze(IEnumerable<string> values)
    {
        return new ReadOnlyCollection<string>(values
            .Select(value => value.Normalize(NormalizationForm.FormC))
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray());
    }

    private void Validate()
    {
        if (Roots.Count == 0)
        {
            throw new InvalidDataException("Coverage roots must not be empty.");
        }

        foreach (var root in Roots)
        {
            UnityResDBProtocol.RequireAssetPath(root, "coverage root");
            if (string.Equals(root, "Packages", StringComparison.Ordinal))
            {
                throw new InvalidDataException("Bare Packages is not a valid coverage root.");
            }
        }

        ValidateNoOverlap(Roots, "Coverage roots");
        foreach (var exclude in Excludes)
        {
            UnityResDBProtocol.RequireAssetPath(exclude, "coverage exclude");
            if (!Roots.Any(root => IsStrictDescendant(exclude, root)))
            {
                throw new InvalidDataException(
                    "Coverage exclude must be strictly below a configured root: " + exclude);
            }
        }

        ValidateNoOverlap(Excludes, "Coverage excludes");
        foreach (var typeId in IncludedMainTypes.Concat(ExcludedMainTypes))
        {
            UnityResDBProtocol.RequireTypeId(typeId, "coverage main type");
        }

        foreach (var typeId in IncludedMainTypes)
        {
            if (HardExcludedMainTypes.Contains(typeId))
            {
                throw new InvalidDataException(
                    "included_main_types cannot restore a policy hard-excluded type: " + typeId);
            }
        }

        foreach (var extension in IncludedTextExtensions)
        {
            UnityResDBProtocol.RequireExtension(extension, "included text extension");
            if (HardExcludedExtensions.Contains(extension))
            {
                throw new InvalidDataException(
                    "included_text_extensions cannot restore a hard-excluded extension: " +
                    extension);
            }
        }

        foreach (var extension in AdditionalExcludedExtensions)
        {
            UnityResDBProtocol.RequireExtension(extension, "additional excluded extension");
            if (HardExcludedExtensions.Contains(extension))
            {
                throw new InvalidDataException(
                    "additional_excluded_extensions contains a redundant hard exclusion: " +
                    extension);
            }
        }

        foreach (var typeId in ReferenceTargetMainTypes)
        {
            UnityResDBProtocol.RequireTypeId(typeId, "coverage reference target main type");
            if (!AllowedReferenceTargetMainTypes.Contains(typeId))
            {
                throw new InvalidDataException(
                    "reference_target_main_types contains an unsupported type: " + typeId);
            }

            if (excludedMainTypeSet.Contains(typeId))
            {
                throw new InvalidDataException(
                    "reference_target_main_types overlaps excluded_main_types: " + typeId);
            }
        }

        if (SettingsSchemaVersion == UnityResDBProtocol.LegacySettingsSchemaVersion &&
            ReferenceTargetMainTypes.Count != 0)
        {
            throw new InvalidDataException(
                "settings schema v1 cannot configure reference_target_main_types.");
        }
    }

    private static void ValidateNoOverlap(IReadOnlyList<string> paths, string context)
    {
        for (var left = 0; left < paths.Count; left++)
        {
            for (var right = left + 1; right < paths.Count; right++)
            {
                if (IsSameOrDescendant(paths[left], paths[right]) ||
                    IsSameOrDescendant(paths[right], paths[left]))
                {
                    throw new InvalidDataException(context + " must not overlap or nest.");
                }
            }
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
