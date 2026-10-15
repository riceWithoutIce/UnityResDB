#nullable disable

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    /// <summary>
    /// Pure, shared implementation of the settings-defined checkout identity.
    /// This file is linked into the Project Service and Sidecar builds so the
    /// Editor, Service, Worker and bridge do not maintain separate algorithms.
    /// </summary>
    internal static class UnityResDBProjectBindingIdentity
    {
        public const string InstanceRuleVersion = "unity_resdb_instance_v1";

        private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);

        public static string ComputeInstanceId(string projectRoot, string projectId)
        {
            RequireUuidV4(projectId, nameof(projectId));
            var normalizedRoot = NormalizeProjectRoot(projectRoot);
            var canonical = "{\"algorithm\":\"" + InstanceRuleVersion +
                "\",\"project_id\":\"" + projectId +
                "\",\"unity_project_root\":\"" + EscapeJson(normalizedRoot) + "\"}";
            return ComputeSha256(StrictUtf8.GetBytes(canonical));
        }

        public static string NormalizeProjectRoot(string projectRoot)
        {
            if (string.IsNullOrWhiteSpace(projectRoot))
            {
                throw new ArgumentException("Unity project root is required.", nameof(projectRoot));
            }

            var fullPath = Path.GetFullPath(projectRoot);
            var root = Path.GetPathRoot(fullPath) ?? string.Empty;
            while (fullPath.Length > root.Length &&
                   (fullPath[fullPath.Length - 1] == Path.DirectorySeparatorChar ||
                    fullPath[fullPath.Length - 1] == Path.AltDirectorySeparatorChar))
            {
                fullPath = fullPath.Substring(0, fullPath.Length - 1);
            }

            var normalized = fullPath.Replace('\\', '/').Normalize(NormalizationForm.FormC);
            RequireValidUnicode(normalized);
            return Path.DirectorySeparatorChar == '\\'
                ? normalized.ToLowerInvariant()
                : normalized;
        }

        public static string ComputeSha256(byte[] bytes)
        {
            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }

            using (var sha256 = SHA256.Create())
            {
                var digest = sha256.ComputeHash(bytes);
                var builder = new StringBuilder(digest.Length * 2);
                for (var index = 0; index < digest.Length; index++)
                {
                    builder.Append(digest[index].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        private static void RequireUuidV4(string value, string context)
        {
            Guid parsed;
            if (value == null || !Guid.TryParseExact(value, "D", out parsed) ||
                !string.Equals(parsed.ToString("D"), value, StringComparison.Ordinal) ||
                value[14] != '4' || "89ab".IndexOf(value[19]) < 0)
            {
                throw new InvalidDataException(
                    context + " must be a lowercase RFC 4122 UUID version 4.");
            }
        }

        private static string EscapeJson(string value)
        {
            var builder = new StringBuilder(value.Length + 16);
            for (var index = 0; index < value.Length; index++)
            {
                var character = value[index];
                switch (character)
                {
                    case '"': builder.Append("\\\""); break;
                    case '\\': builder.Append("\\\\"); break;
                    case '\b': builder.Append("\\b"); break;
                    case '\f': builder.Append("\\f"); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\t': builder.Append("\\t"); break;
                    default:
                        if (character < 0x20)
                        {
                            builder.Append("\\u");
                            builder.Append(((int)character).ToString("x4"));
                        }
                        else
                        {
                            builder.Append(character);
                        }
                        break;
                }
            }
            return builder.ToString();
        }

        private static void RequireValidUnicode(string value)
        {
            for (var index = 0; index < value.Length; index++)
            {
                var character = value[index];
                if (char.IsHighSurrogate(character))
                {
                    if (index + 1 >= value.Length || !char.IsLowSurrogate(value[index + 1]))
                    {
                        throw new InvalidDataException("Unity project root contains invalid Unicode.");
                    }
                    index++;
                }
                else if (char.IsLowSurrogate(character))
                {
                    throw new InvalidDataException("Unity project root contains invalid Unicode.");
                }
            }
        }
    }

    /// <summary>
    /// Pure settings projection used by non-Unity consumers to admit a formal
    /// binding against ProjectSettings/UnityResDBSettings.json. It deliberately
    /// performs no AssetDatabase lookup or resource-tree enumeration.
    /// </summary>
    internal sealed class UnityResDBProjectBindingSettings
    {
        private const int MaximumSettingsBytes = 64 * 1024;

        private UnityResDBProjectBindingSettings(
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
            ProjectRoot = UnityResDBProjectBindingIdentity.NormalizeProjectRoot(projectRoot);
            ProjectId = UnityResDBProtocol.RequireUuidV4(projectId, "settings.project_id");
            SettingsSchemaVersion = settingsSchemaVersion;
            Policy = policy;
            Roots = Freeze(roots);
            Excludes = Freeze(excludes);
            IncludedMainTypes = Freeze(includedMainTypes);
            ExcludedMainTypes = Freeze(excludedMainTypes);
            IncludedTextExtensions = Freeze(includedTextExtensions);
            AdditionalExcludedExtensions = Freeze(additionalExcludedExtensions);
            ReferenceTargetMainTypes = Freeze(referenceTargetMainTypes);
            ProtocolSchemaVersion = UnityResDBProtocol.ResolveSchemaVersion(
                settingsSchemaVersion,
                policy);
            ValidateCoverage();
            InstanceId = UnityResDBProjectBindingIdentity.ComputeInstanceId(
                projectRoot,
                ProjectId);
            SettingsHash = UnityResDBProjectBindingIdentity.ComputeSha256(
                UnityResDBJson.Serialize(CreateSettingsHashObject()));
        }

        public string ProjectRoot { get; }

        public string ProjectId { get; }

        public string InstanceId { get; }

        public string SettingsHash { get; }

        public int SettingsSchemaVersion { get; }

        public int ProtocolSchemaVersion { get; }

        public string Policy { get; }

        public IReadOnlyList<string> Roots { get; }

        public IReadOnlyList<string> Excludes { get; }

        public IReadOnlyList<string> IncludedMainTypes { get; }

        public IReadOnlyList<string> ExcludedMainTypes { get; }

        public IReadOnlyList<string> IncludedTextExtensions { get; }

        public IReadOnlyList<string> AdditionalExcludedExtensions { get; }

        public IReadOnlyList<string> ReferenceTargetMainTypes { get; }

        public static UnityResDBProjectBindingSettings Load(string projectRoot)
        {
            var fullRoot = Path.GetFullPath(projectRoot).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            var projectSettingsRoot = Path.Combine(fullRoot, "ProjectSettings");
            var path = Path.Combine(projectSettingsRoot, "UnityResDBSettings.json");
            RequireDirectChild(path, projectSettingsRoot);
            RequireNoReparsePoint(fullRoot, "Unity project root");
            RequireNoReparsePoint(projectSettingsRoot, "ProjectSettings directory");
            RequireNoReparsePoint(path, "Unity ResDB settings file");

            var info = new FileInfo(path);
            info.Refresh();
            if (!info.Exists || info.Length < 2 || info.Length > MaximumSettingsBytes)
            {
                throw new InvalidDataException(
                    "Unity ResDB settings are missing, empty, or oversized.");
            }

            var bytes = new byte[checked((int)info.Length)];
            using (var stream = new FileStream(
                info.FullName,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                4096,
                FileOptions.SequentialScan))
            {
                var offset = 0;
                while (offset < bytes.Length)
                {
                    var read = stream.Read(bytes, offset, bytes.Length - offset);
                    if (read == 0)
                    {
                        throw new InvalidDataException(
                            "Unity ResDB settings changed while being read.");
                    }
                    offset += read;
                }
                if (stream.ReadByte() != -1)
                {
                    throw new InvalidDataException(
                        "Unity ResDB settings changed while being read.");
                }
            }

            return Parse(fullRoot, bytes);
        }

        public static UnityResDBProjectBindingSettings Parse(
            string projectRoot,
            byte[] bytes)
        {
            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }
            if (bytes.Length < 2 || bytes.Length > MaximumSettingsBytes)
            {
                throw new InvalidDataException(
                    "Unity ResDB settings are empty or oversized.");
            }

            var root = UnityResDBJson.RequireObject(
                UnityResDBJson.Parse(bytes),
                "settings");
            UnityResDBJson.RequireExactMembers(
                root,
                "settings",
                "settings_schema_version",
                "project_id",
                "coverage");
            var rawVersion = UnityResDBJson.RequireInteger(
                root,
                "settings_schema_version",
                "settings");
            if (rawVersion != UnityResDBProtocol.LegacySettingsSchemaVersion &&
                rawVersion != UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion)
            {
                throw new InvalidDataException(
                    "Unity ResDB settings schema is unsupported.");
            }

            var version = checked((int)rawVersion);
            var coverage = UnityResDBJson.RequireObject(
                UnityResDBJson.RequireMember(root, "coverage", "settings"),
                "settings.coverage");
            if (version == UnityResDBProtocol.LegacySettingsSchemaVersion)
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

            return new UnityResDBProjectBindingSettings(
                projectRoot,
                UnityResDBJson.RequireString(root, "project_id", "settings"),
                version,
                UnityResDBJson.RequireString(
                    coverage,
                    "policy",
                    "settings.coverage"),
                UnityResDBJson.RequireStringArray(
                    coverage,
                    "roots",
                    "settings.coverage"),
                UnityResDBJson.RequireStringArray(
                    coverage,
                    "excludes",
                    "settings.coverage"),
                UnityResDBJson.RequireStringArray(
                    coverage,
                    "included_main_types",
                    "settings.coverage"),
                UnityResDBJson.RequireStringArray(
                    coverage,
                    "excluded_main_types",
                    "settings.coverage"),
                UnityResDBJson.RequireStringArray(
                    coverage,
                    "included_text_extensions",
                    "settings.coverage"),
                UnityResDBJson.RequireStringArray(
                    coverage,
                    "additional_excluded_extensions",
                    "settings.coverage"),
                version == UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion
                    ? UnityResDBJson.RequireStringArray(
                        coverage,
                        "reference_target_main_types",
                        "settings.coverage")
                    : new string[0]);
        }

        public static byte[] CreateDefaultAdoptionBytes(string projectId)
        {
            return CreateAdoptionBytes(
                projectId,
                new[] { "Assets" },
                new string[0]);
        }

        internal static byte[] CreateAdoptionBytes(
            string projectId,
            IEnumerable<string> roots,
            IEnumerable<string> excludes)
        {
            UnityResDBProtocol.RequireUuidV4(projectId, "project_id");
            if (roots == null) throw new ArgumentNullException(nameof(roots));
            if (excludes == null) throw new ArgumentNullException(nameof(excludes));
            var effectiveRoots = roots
                .Select(value => value.Normalize(NormalizationForm.FormC))
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
            var effectiveExcludes = excludes
                .Select(value => value.Normalize(NormalizationForm.FormC))
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
            return UnityResDBJson.Serialize(
                UnityResDBJson.Object(
                    UnityResDBJson.Member(
                        "coverage",
                        UnityResDBJson.Object(
                            UnityResDBJson.Member(
                                "additional_excluded_extensions",
                                UnityResDBJson.Array(new string[0])),
                            UnityResDBJson.Member(
                                "excluded_main_types",
                                UnityResDBJson.Array(new string[0])),
                            UnityResDBJson.Member(
                                "excludes",
                                UnityResDBJson.Array(effectiveExcludes)),
                            UnityResDBJson.Member(
                                "included_main_types",
                                UnityResDBJson.Array(new string[0])),
                            UnityResDBJson.Member(
                                "included_text_extensions",
                                UnityResDBJson.Array(new string[0])),
                            UnityResDBJson.Member(
                                "policy",
                                UnityResDBProtocol.ReferenceTargetCoveragePolicy),
                            UnityResDBJson.Member(
                                "reference_target_main_types",
                                UnityResDBJson.Array(new[]
                                {
                                    "UnityEditor.CoreModule:UnityEditor.MonoScript",
                                    "UnityEngine.CoreModule:UnityEngine.Shader"
                                })),
                            UnityResDBJson.Member(
                                "roots",
                                UnityResDBJson.Array(effectiveRoots)))),
                    UnityResDBJson.Member("project_id", projectId),
                    UnityResDBJson.Member(
                        "settings_schema_version",
                        UnityResDBProtocol.ReferenceTargetSettingsSchemaVersion)),
                appendLf: true);
        }

        public void RequireFormalProducerProtocol()
        {
            if (ProtocolSchemaVersion != UnityResDBProtocol.ReferenceTargetSchemaVersion)
            {
                throw new InvalidDataException(
                    "Formal project binding requires settings schema v2 and its " +
                    "reference-target coverage policy.");
            }
        }

        private IDictionary<string, object> CreateSettingsHashObject()
        {
            var result = UnityResDBJson.Object(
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
                result.Add(
                    "reference_target_main_types",
                    UnityResDBJson.Array(ReferenceTargetMainTypes));
            }
            return result;
        }

        private void ValidateCoverage()
        {
            if (Roots.Count == 0)
            {
                throw new InvalidDataException(
                    "settings.coverage.roots must contain at least one path.");
            }
            ValidateUnique(Roots, "roots", UnityResDBProtocol.RequireAssetPath);
            ValidateUnique(Excludes, "excludes", UnityResDBCoverageExclusion.RequireRule);
            ValidateUnique(
                IncludedMainTypes,
                "included_main_types",
                UnityResDBProtocol.RequireTypeId);
            ValidateUnique(
                ExcludedMainTypes,
                "excluded_main_types",
                UnityResDBProtocol.RequireTypeId);
            ValidateUnique(
                IncludedTextExtensions,
                "included_text_extensions",
                UnityResDBProtocol.RequireExtension);
            ValidateUnique(
                AdditionalExcludedExtensions,
                "additional_excluded_extensions",
                UnityResDBProtocol.RequireExtension);
            ValidateUnique(
                ReferenceTargetMainTypes,
                "reference_target_main_types",
                UnityResDBProtocol.RequireTypeId);

            if (Roots.Any(value => value == "Packages"))
            {
                throw new InvalidDataException("Bare Packages is not a coverage root.");
            }
            RequireNoOverlap(Roots, "Coverage roots");
            RequireNoOverlap(Excludes, "Coverage excludes", allowRecursiveRules: true);
            UnityResDBCoverageExclusion.RequireRulesWithinRoots(
                Excludes,
                Roots,
                "settings.coverage.excludes");

            foreach (var target in ReferenceTargetMainTypes)
            {
                if (target != "UnityEditor.CoreModule:UnityEditor.MonoScript" &&
                    target != "UnityEngine.CoreModule:UnityEngine.Shader" ||
                    ExcludedMainTypes.Contains(target, StringComparer.Ordinal))
                {
                    throw new InvalidDataException(
                        "Reference-target settings are inconsistent.");
                }
            }
        }

        private static void ValidateUnique(
            IReadOnlyList<string> values,
            string context,
            Action<string, string> validate)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < values.Count; index++)
            {
                var value = values[index];
                validate(value, "settings.coverage." + context + "[" + index + "]");
                if (!seen.Add(value))
                {
                    throw new InvalidDataException(
                        "Duplicate effective value in settings.coverage." + context + ".");
                }
            }
        }

        private static void RequireNoOverlap(
            IReadOnlyList<string> values,
            string context,
            bool allowRecursiveRules = false)
        {
            for (var left = 0; left < values.Count; left++)
            {
                for (var right = left + 1; right < values.Count; right++)
                {
                    if (allowRecursiveRules
                            ? UnityResDBCoverageExclusion.ConcreteRulesOverlap(
                                values[left], values[right])
                            : IsSameOrDescendant(values[left], values[right]) ||
                              IsSameOrDescendant(values[right], values[left]))
                    {
                        throw new InvalidDataException(context + " overlap or nest.");
                    }
                }
            }
        }

        private static bool IsSameOrDescendant(string path, string root)
        {
            return path == root || IsStrictDescendant(path, root);
        }

        private static bool IsStrictDescendant(string path, string root)
        {
            return path.Length > root.Length &&
                path.StartsWith(root, StringComparison.Ordinal) &&
                path[root.Length] == '/';
        }

        private static IReadOnlyList<string> Freeze(IEnumerable<string> values)
        {
            return new ReadOnlyCollection<string>(values
                .Select(value => value.Normalize(NormalizationForm.FormC))
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray());
        }

        private static void RequireDirectChild(string path, string parent)
        {
            var fullPath = Path.GetFullPath(path);
            var fullParent = Path.GetFullPath(parent).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            if (!fullPath.StartsWith(fullParent, comparison) ||
                !string.Equals(
                    Path.GetDirectoryName(fullPath),
                    fullParent.TrimEnd(Path.DirectorySeparatorChar),
                    comparison))
            {
                throw new InvalidDataException(
                    "Unity ResDB settings path escapes ProjectSettings.");
            }
        }

        private static void RequireNoReparsePoint(string path, string context)
        {
            if (!File.Exists(path) && !Directory.Exists(path))
            {
                return;
            }
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidDataException(context + " crosses a reparse point.");
            }
        }
    }

    /// <summary>
    /// Shared exclusion grammar and matcher used by Editor, Service and Worker.
    /// The only recursive rule is **/&lt;directory-name&gt;/**; all other rules
    /// remain concrete Unity path prefixes.
    /// </summary>
    internal static class UnityResDBCoverageExclusion
    {
        public const int MaximumRuleLength = 512;

        public static void RequireRule(string value, string context)
        {
            var normalized = UnityResDBProtocol.Normalize(value, context);
            if (value.Length == 0 || value.Length > MaximumRuleLength ||
                !string.Equals(value, normalized, StringComparison.Ordinal) ||
                value[0] == '/' || value.IndexOf('\\') >= 0 ||
                value.IndexOf(':') >= 0 || value.Any(char.IsControl) ||
                value.Contains("//") ||
                value.Split('/').Any(segment =>
                    segment.Length == 0 || segment == "." || segment == ".."))
            {
                throw new InvalidDataException(
                    context + " is not a canonical bounded coverage exclusion.");
            }

            if (value.IndexOfAny(new[] { '*', '?' }) < 0)
            {
                UnityResDBProtocol.RequireAssetPath(value, context);
                return;
            }

            if (!TryGetRecursiveDirectoryName(value, out var directoryName) ||
                directoryName.Any(character =>
                    character <= 0x1f || "\\\":*?<>|[]{}".IndexOf(character) >= 0))
            {
                throw new InvalidDataException(
                    context + " must use the recursive directory form **/<directory-name>/**.");
            }
        }

        public static void RequireRulesWithinRoots(
            IEnumerable<string> rules,
            IEnumerable<string> roots,
            string context)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (roots == null) throw new ArgumentNullException(nameof(roots));
            var frozenRoots = roots.ToArray();
            foreach (var rule in rules)
            {
                RequireRule(rule, context);
                if (IsRecursiveDirectoryRule(rule))
                {
                    continue;
                }

                if (!frozenRoots.Any(root => IsStrictDescendant(rule, root)))
                {
                    throw new InvalidDataException(
                        context + " concrete prefix is not below a configured root: " + rule);
                }
            }
        }

        public static bool IsRecursiveDirectoryRule(string value)
        {
            return TryGetRecursiveDirectoryName(value, out _);
        }

        public static bool ConcreteRulesOverlap(string first, string second)
        {
            if (IsRecursiveDirectoryRule(first) || IsRecursiveDirectoryRule(second))
            {
                return false;
            }

            return IsSameOrDescendant(first, second, StringComparison.Ordinal) ||
                IsSameOrDescendant(second, first, StringComparison.Ordinal);
        }

        internal static bool TryGetRecursiveDirectoryName(
            string value,
            out string directoryName)
        {
            directoryName = null;
            if (value == null)
            {
                return false;
            }

            var segments = value.Split('/');
            if (segments.Length != 3 || segments[0] != "**" || segments[2] != "**" ||
                segments[1].Length == 0 || segments[1].IndexOfAny(new[] { '*', '?' }) >= 0)
            {
                return false;
            }

            directoryName = segments[1];
            return true;
        }

        internal static bool IsSameOrDescendant(
            string path,
            string prefix,
            StringComparison comparison)
        {
            return string.Equals(path, prefix, comparison) ||
                path.Length > prefix.Length &&
                path.StartsWith(prefix, comparison) &&
                path[prefix.Length] == '/';
        }

        private static bool IsStrictDescendant(string path, string root)
        {
            return path.Length > root.Length &&
                path.StartsWith(root, StringComparison.Ordinal) &&
                path[root.Length] == '/';
        }
    }

    internal sealed class UnityResDBCoverageExclusionMatcher
    {
        private readonly string[] directoryNames;
        private readonly bool ignoreCase;
        private readonly string[] prefixes;

        public UnityResDBCoverageExclusionMatcher(
            IEnumerable<string> rules,
            bool ignoreCase = true)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            var frozen = rules.ToArray();
            for (var index = 0; index < frozen.Length; index++)
            {
                UnityResDBCoverageExclusion.RequireRule(
                    frozen[index],
                    "coverage exclusion[" + index + "]");
            }

            this.ignoreCase = ignoreCase;
            prefixes = frozen
                .Where(rule => !UnityResDBCoverageExclusion.IsRecursiveDirectoryRule(rule))
                .ToArray();
            directoryNames = frozen
                .Where(UnityResDBCoverageExclusion.IsRecursiveDirectoryRule)
                .Select(rule => rule.Split('/')[1])
                .ToArray();
        }

        public bool IsExcluded(string logicalPath)
        {
            var normalized = UnityResDBProtocol.Normalize(logicalPath, nameof(logicalPath));
            if (!string.Equals(logicalPath, normalized, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Coverage path is not NFC-normalized.");
            }
            UnityResDBProtocol.RequireAssetPath(normalized, nameof(logicalPath));

            var comparison = ignoreCase
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            if (prefixes.Any(prefix => UnityResDBCoverageExclusion.IsSameOrDescendant(
                    normalized,
                    prefix,
                    comparison)))
            {
                return true;
            }

            var segments = normalized.Split('/');
            return directoryNames.Any(directoryName =>
                segments.Any(segment => string.Equals(segment, directoryName, comparison)));
        }
    }
}
