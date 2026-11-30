using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;
using UnityEngine;

namespace RiceWithoutIce.ResDb
{
    /// <summary>Separates installed files from project-local generated data. Construction does not create or move files.</summary>
    public sealed class ResDbPaths
    {
        private static ResDbPaths discovered;
        private readonly string[] excludedPaths;

        public string ProjectRoot { get; }
        public string InstallRoot { get; }
        public string DataRoot { get; }
        public string IndexDirectory { get; }
        public string SessionsDirectory => Path.Combine(DataRoot, "BuildSessions");
        public string WindowStateFile => Path.Combine(DataRoot, "WindowState", "window-state.json");
        public string StaleMarker => Path.Combine(DataRoot, "index-stale");
        public string MetaCacheDirectory { get; }
        public string ScannerExecutable { get; }
        public IReadOnlyList<string> ExcludedPaths => Array.AsReadOnly(excludedPaths);

        public ResDbPaths(string projectRoot, string installRoot, string dataRoot, string indexDirectory,
            string metaCacheDirectory, string scannerExecutable, params string[] additionalExcludedPaths)
        {
            ProjectRoot = Absolute(projectRoot);
            InstallRoot = Absolute(installRoot);
            DataRoot = ProjectLocal(dataRoot, nameof(dataRoot));
            IndexDirectory = ProjectLocal(indexDirectory, nameof(indexDirectory));
            MetaCacheDirectory = ProjectLocal(metaCacheDirectory, nameof(metaCacheDirectory));
            ScannerExecutable = Absolute(scannerExecutable);
            if (!Contains(Path.Combine(ProjectRoot, "Assets"), InstallRoot) &&
                (Contains(InstallRoot, DataRoot) || Contains(InstallRoot, IndexDirectory) || Contains(InstallRoot, MetaCacheDirectory)))
                throw new ArgumentException("Package installation files must be separate from generated data.");
            var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            AddLogicalExclusion(excluded, InstallRoot);
            AddLogicalExclusion(excluded, DataRoot);
            AddLogicalExclusion(excluded, IndexDirectory);
            AddLogicalExclusion(excluded, MetaCacheDirectory);
            foreach (string path in additionalExcludedPaths ?? Array.Empty<string>())
                excluded.Add(ValidateLogical(path));
            excludedPaths = new string[excluded.Count];
            excluded.CopyTo(excludedPaths);
            Array.Sort(excludedPaths, StringComparer.Ordinal);
        }

        /// <summary>Retains development data beside the tool; packaged installs use Library and a read-only Tools~ executable.</summary>
        public static ResDbPaths ForProject(string projectRoot, string installRoot, bool development)
        {
            projectRoot = Absolute(projectRoot);
            installRoot = Absolute(installRoot);
            string library = Path.Combine(projectRoot, "Library", "ricewithoutice", "ResDB");
            string data = development ? Path.Combine(installRoot, "Temp~") : library;
            string cache = Path.Combine(data, development ? "MetaCache" : "Cache");
            string scanner = development ? Path.Combine(data, "ScannerRuntime", "ResDb.Scanner.exe")
                : Path.Combine(installRoot, "Tools~", "Scanner", "Windows", "x64", "ResDb.Scanner.exe");
            return new ResDbPaths(projectRoot, installRoot, data, Path.Combine(library, "Index"), cache, scanner);
        }

        internal static ResDbPaths Discover()
        {
            if (discovered != null) return discovered;
            string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            PackageInfo package = PackageInfo.FindForAssembly(typeof(ResDbService).Assembly);
            if (package != null)
            {
                ResDbPaths packaged = ForProject(project, package.resolvedPath, false);
                discovered = new ResDbPaths(project, package.resolvedPath, packaged.DataRoot, packaged.IndexDirectory,
                    packaged.MetaCacheDirectory, packaged.ScannerExecutable, "Packages/" + package.name);
                return discovered;
            }
            foreach (string guid in AssetDatabase.FindAssets("ResDbService t:MonoScript"))
            {
                string logical = AssetDatabase.GUIDToAssetPath(guid);
                MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(logical);
                if (script == null || script.GetClass() != typeof(ResDbService)) continue;
                string editor = Path.GetDirectoryName(Path.GetFullPath(Path.Combine(project, logical)));
                discovered = ForProject(project, Path.GetDirectoryName(editor), true);
                return discovered;
            }
            throw new InvalidOperationException("ResDB installation root could not be resolved. Configure ResDbPaths explicitly.");
        }

        public bool IsExcluded(string logicalPath)
        {
            string path = (logicalPath ?? string.Empty).Replace('\\', '/').TrimEnd('/');
            foreach (string excluded in excludedPaths)
                if (path.Equals(excluded, StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith(excluded + "/", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        internal string[] CopyExcludedPaths() => (string[])excludedPaths.Clone();

        private void AddLogicalExclusion(HashSet<string> result, string physical)
        {
            if (!Contains(ProjectRoot, physical)) return;
            string logical = physical.Substring(ProjectRoot.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Replace('\\', '/');
            if (logical.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) || logical.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase))
                result.Add(logical);
        }

        private string ProjectLocal(string path, string parameter)
        {
            string full = Absolute(path);
            if (full.Equals(ProjectRoot, StringComparison.OrdinalIgnoreCase) || !Contains(ProjectRoot, full))
                throw new ArgumentException("Generated data must be inside the selected project.", parameter);
            return full;
        }

        private static string ValidateLogical(string path)
        {
            string value = (path ?? string.Empty).Replace('\\', '/').TrimEnd('/');
            if (!(value.StartsWith("Assets/", StringComparison.Ordinal) || value.StartsWith("Packages/", StringComparison.Ordinal)))
                throw new ArgumentException("Exclusions must be logical descendants of Assets or Packages.");
            foreach (string segment in value.Split('/'))
                if (segment == "." || segment == ".." || segment.Length == 0) throw new ArgumentException("Invalid exclusion path.");
            return value;
        }

        private static string Absolute(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path)) throw new ArgumentException("An absolute path is required.");
            return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        private static bool Contains(string parent, string path) => path.Equals(parent, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}
