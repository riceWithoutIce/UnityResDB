#nullable disable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBProjectRuntime
    {
        public const int ActiveRuntimeSchemaVersion = 1;
        public const int RuntimeManifestSchemaVersion = 1;
        public const string RuntimeIdentifier = "win-x64";
        public const string EntryPointFileName = "UnityResDB.Sidecar.exe";
        public const string LauncherFileName = "Start-UnityResDBMcp.ps1";

        private const int MaximumActivePointerBytes = 64 * 1024;
        private const int MaximumRuntimeManifestBytes = 4 * 1024 * 1024;

        private UnityResDBProjectRuntime(
            string projectRoot,
            string runtimeBase,
            string distributionRoot,
            string entryPointPath,
            string launcherPath,
            string manifestPath,
            string manifestSha256)
        {
            ProjectRoot = projectRoot;
            RuntimeBase = runtimeBase;
            DistributionRoot = distributionRoot;
            EntryPointPath = entryPointPath;
            LauncherPath = launcherPath;
            ManifestPath = manifestPath;
            ManifestSha256 = manifestSha256;
        }

        public string ProjectRoot { get; }

        public string RuntimeBase { get; }

        public string DistributionRoot { get; }

        public string EntryPointPath { get; }

        public string LauncherPath { get; }

        public string ManifestPath { get; }

        public string ManifestSha256 { get; }

        public static bool TryResolve(
            string projectRoot,
            out UnityResDBProjectRuntime runtime,
            out string error,
            string resDbRootOverride = null)
        {
            try
            {
                runtime = Resolve(projectRoot, resDbRootOverride);
                error = null;
                return true;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is OverflowException ||
                exception is ArgumentException)
            {
                runtime = null;
                error = exception.Message;
                return false;
            }
        }

        public static string GetActiveGenerationPath(
            string projectRoot,
            string resDbRootOverride = null)
        {
            var resDbRoot = ResolveResDbRoot(projectRoot, resDbRootOverride);
            return RequireContained(
                resDbRoot,
                Path.Combine(
                    resDbRoot,
                    "service",
                    "external-v1",
                    "runtime",
                    "worker",
                    "index",
                    "active-generation.json"),
                "external active generation");
        }

        public static string GetServiceOwnerPath(
            string projectRoot,
            string resDbRootOverride = null)
        {
            var resDbRoot = ResolveResDbRoot(projectRoot, resDbRootOverride);
            return RequireContained(
                resDbRoot,
                Path.Combine(
                    resDbRoot,
                    "service",
                    "external-v1",
                    "service-owner.json"),
                "external Project Service owner");
        }

        public static bool ShouldStartService(
            bool hasPendingIndexRequest,
            bool hasClaimedIndex,
            bool hasPendingProfileActivation,
            bool hasActiveGeneration)
        {
            return hasPendingIndexRequest ||
                hasClaimedIndex ||
                hasPendingProfileActivation ||
                hasActiveGeneration;
        }

        private static UnityResDBProjectRuntime Resolve(
            string projectRoot,
            string resDbRootOverride)
        {
            projectRoot = Path.GetFullPath(projectRoot)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            UnityResDBExternalControlProtocol.NormalizeProjectRoot(projectRoot);
            var resDbRoot = ResolveResDbRoot(projectRoot, resDbRootOverride);
            var runtimeBase = RequireContained(
                resDbRoot,
                Path.Combine(resDbRoot, "runtime"),
                "project runtime root");
            RequireExistingDirectory(runtimeBase, projectRoot, "Project-local Unity ResDB runtime");

            var activePath = RequireContained(
                runtimeBase,
                Path.Combine(runtimeBase, "active-runtime.json"),
                "active runtime pointer");
            var active = ParseObject(
                ReadBounded(activePath, projectRoot, MaximumActivePointerBytes, "active runtime pointer"),
                "active_runtime_pointer");
            UnityResDBJson.RequireExactMembers(
                active,
                "active_runtime_pointer",
                "active_runtime_schema_version",
                "server_version",
                "runtime_identifier",
                "runtime_directory",
                "manifest_file",
                "manifest_sha256");
            RequireInteger(
                active,
                "active_runtime_schema_version",
                ActiveRuntimeSchemaVersion,
                "active_runtime_pointer");
            RequireString(
                active,
                "server_version",
                UnityResDBExternalControlProtocol.PackageVersion,
                "active_runtime_pointer");
            RequireString(
                active,
                "runtime_identifier",
                RuntimeIdentifier,
                "active_runtime_pointer");
            var manifestSha256 = UnityResDBProtocol.RequireSha256(
                active,
                "manifest_sha256",
                "active_runtime_pointer");

            var distributionRoot = ResolveRelative(
                runtimeBase,
                UnityResDBJson.RequireString(
                    active,
                    "runtime_directory",
                    "active_runtime_pointer"),
                "runtime_directory");
            RequireExistingDirectory(
                distributionRoot,
                projectRoot,
                "Selected Unity ResDB runtime distribution");
            var manifestPath = ResolveRelative(
                distributionRoot,
                UnityResDBJson.RequireString(
                    active,
                    "manifest_file",
                    "active_runtime_pointer"),
                "runtime manifest file");
            var manifestBytes = ReadBounded(
                manifestPath,
                projectRoot,
                MaximumRuntimeManifestBytes,
                "runtime manifest");
            if (!string.Equals(
                    UnityResDBJson.Sha256Hex(manifestBytes),
                    manifestSha256,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    "Runtime manifest SHA-256 does not match the active runtime pointer.");
            }

            var manifest = ParseObject(manifestBytes, "runtime_manifest");
            UnityResDBJson.RequireExactMembers(
                manifest,
                "runtime_manifest",
                "runtime_manifest_schema_version",
                "server_version",
                "runtime_identifier",
                "entry_point",
                "files");
            RequireInteger(
                manifest,
                "runtime_manifest_schema_version",
                RuntimeManifestSchemaVersion,
                "runtime_manifest");
            RequireString(
                manifest,
                "server_version",
                UnityResDBExternalControlProtocol.PackageVersion,
                "runtime_manifest");
            RequireString(
                manifest,
                "runtime_identifier",
                RuntimeIdentifier,
                "runtime_manifest");
            RequireString(
                manifest,
                "entry_point",
                EntryPointFileName,
                "runtime_manifest");

            var entries = UnityResDBJson.RequireArray(
                UnityResDBJson.RequireMember(manifest, "files", "runtime_manifest"),
                "runtime_manifest.files");
            if (entries.Count == 0)
            {
                throw new InvalidDataException("Runtime manifest contains no files.");
            }

            string previousPath = null;
            IDictionary<string, object> entryPoint = null;
            foreach (var value in entries)
            {
                var entry = UnityResDBJson.RequireObject(value, "runtime_manifest.files[]");
                UnityResDBJson.RequireExactMembers(
                    entry,
                    "runtime_manifest.files[]",
                    "path",
                    "length",
                    "sha256");
                var relativePath = UnityResDBJson.RequireString(
                    entry,
                    "path",
                    "runtime_manifest.files[]");
                ResolveRelative(distributionRoot, relativePath, "runtime file");
                if (previousPath != null &&
                    string.CompareOrdinal(previousPath, relativePath) >= 0)
                {
                    throw new InvalidDataException(
                        "Runtime manifest file paths must be unique and ordinally sorted.");
                }

                previousPath = relativePath;
                UnityResDBProtocol.RequireSafeInteger(
                    entry,
                    "length",
                    "runtime_manifest.files[]");
                UnityResDBProtocol.RequireSha256(
                    entry,
                    "sha256",
                    "runtime_manifest.files[]");
                if (string.Equals(relativePath, EntryPointFileName, StringComparison.Ordinal))
                {
                    if (entryPoint != null)
                    {
                        throw new InvalidDataException(
                            "Runtime manifest contains duplicate entry points.");
                    }

                    entryPoint = entry;
                }
            }

            if (entryPoint == null)
            {
                throw new InvalidDataException("Runtime manifest is missing its entry point.");
            }

            var entryPointPath = ResolveRelative(
                distributionRoot,
                EntryPointFileName,
                "runtime entry point");
            VerifyManifestFile(entryPointPath, entryPoint, projectRoot, "runtime entry point");
            var launcherPath = RequireContained(
                runtimeBase,
                Path.Combine(runtimeBase, LauncherFileName),
                "project MCP launcher");
            ReadBounded(
                launcherPath,
                projectRoot,
                MaximumActivePointerBytes,
                "project MCP launcher");

            return new UnityResDBProjectRuntime(
                projectRoot,
                runtimeBase,
                distributionRoot,
                entryPointPath,
                launcherPath,
                manifestPath,
                manifestSha256);
        }

        private static string ResolveResDbRoot(string projectRoot, string resDbRootOverride)
        {
            var defaultRoot = Path.GetFullPath(Path.Combine(projectRoot, "Library", "ResDB"));
            if (resDbRootOverride == null)
            {
                return defaultRoot;
            }

            return RequireContained(
                defaultRoot,
                Path.GetFullPath(resDbRootOverride),
                "runtime test override");
        }

        private static IDictionary<string, object> ParseObject(byte[] bytes, string context)
        {
            if (bytes.Length == 0 || bytes[bytes.Length - 1] != (byte)'\n')
            {
                throw new InvalidDataException(context + " must end with one LF.");
            }

            return UnityResDBJson.RequireObject(UnityResDBJson.Parse(bytes), context);
        }

        private static byte[] ReadBounded(
            string path,
            string projectRoot,
            int maximumBytes,
            string description)
        {
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(path, projectRoot, description);
            var info = new FileInfo(UnityResDBAtomicFile.GetFileSystemPath(path));
            info.Refresh();
            if (!info.Exists || info.Length < 1 || info.Length > maximumBytes)
            {
                throw new InvalidDataException(
                    description + " is missing, empty, or exceeds its bounded size.");
            }

            var bytes = new byte[checked((int)info.Length)];
            using (var stream = new FileStream(
                info.FullName,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                64 * 1024,
                FileOptions.SequentialScan))
            {
                var offset = 0;
                while (offset < bytes.Length)
                {
                    var read = stream.Read(bytes, offset, bytes.Length - offset);
                    if (read == 0)
                    {
                        throw new InvalidDataException(description + " changed while being read.");
                    }

                    offset += read;
                }

                if (stream.ReadByte() != -1)
                {
                    throw new InvalidDataException(description + " changed while being read.");
                }
            }

            return bytes;
        }

        private static void VerifyManifestFile(
            string path,
            IDictionary<string, object> entry,
            string projectRoot,
            string description)
        {
            var expectedLength = UnityResDBProtocol.RequireSafeInteger(
                entry,
                "length",
                "runtime_manifest.files[]");
            var expectedSha256 = UnityResDBProtocol.RequireSha256(
                entry,
                "sha256",
                "runtime_manifest.files[]");
            byte[] bytes;
            try
            {
                bytes = ReadBounded(
                    path,
                    projectRoot,
                    checked((int)Math.Min(int.MaxValue, Math.Max(1L, expectedLength))),
                    description);
            }
            catch (InvalidDataException exception)
            {
                throw new InvalidDataException(
                    description + " does not match its runtime manifest entry.",
                    exception);
            }

            if (bytes.LongLength != expectedLength ||
                !string.Equals(
                    UnityResDBJson.Sha256Hex(bytes),
                    expectedSha256,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    description + " does not match its runtime manifest entry.");
            }
        }

        private static void RequireExistingDirectory(
            string path,
            string projectRoot,
            string description)
        {
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(path, projectRoot, description);
            if (!Directory.Exists(UnityResDBAtomicFile.GetFileSystemPath(path)))
            {
                throw new InvalidDataException(description + " is missing.");
            }
        }

        private static string ResolveRelative(string root, string relativePath, string description)
        {
            if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath))
            {
                throw new InvalidDataException(description + " must be a relative path.");
            }

            var segments = relativePath.Replace('/', '\\').Split('\\');
            if (segments.Length == 0 || segments.Any(segment =>
                    string.IsNullOrWhiteSpace(segment) ||
                    segment == "." ||
                    segment == ".." ||
                    segment.IndexOf(':') >= 0))
            {
                throw new InvalidDataException(description + " contains an invalid path segment.");
            }

            return RequireContained(
                root,
                Path.Combine(new[] { root }.Concat(segments).ToArray()),
                description);
        }

        private static string RequireContained(string root, string path, string description)
        {
            var fullRoot = Path.GetFullPath(root)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var fullPath = Path.GetFullPath(path)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (!string.Equals(fullPath, fullRoot, StringComparison.OrdinalIgnoreCase) &&
                !fullPath.StartsWith(
                    fullRoot + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(description + " escapes its project-local root.");
            }

            return fullPath;
        }

        private static void RequireInteger(
            IDictionary<string, object> value,
            string name,
            long expected,
            string context)
        {
            if (UnityResDBJson.RequireInteger(value, name, context) != expected)
            {
                throw new InvalidDataException(context + "." + name + " is unsupported.");
            }
        }

        private static void RequireString(
            IDictionary<string, object> value,
            string name,
            string expected,
            string context)
        {
            if (!string.Equals(
                    UnityResDBJson.RequireString(value, name, context),
                    expected,
                    StringComparison.Ordinal))
            {
                throw new InvalidDataException(context + "." + name + " is unsupported.");
            }
        }
    }
}
