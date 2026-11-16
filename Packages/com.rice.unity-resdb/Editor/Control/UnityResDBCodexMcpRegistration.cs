#nullable disable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal enum UnityResDBCodexMcpRegistrationState
    {
        Missing,
        Configured,
        RepairRequired,
        Conflict
    }

    internal sealed class UnityResDBCodexMcpRegistrationSnapshot
    {
        public UnityResDBCodexMcpRegistrationSnapshot(
            UnityResDBCodexMcpRegistrationState state,
            string repositoryRoot,
            string configurationPath,
            string message,
            bool hasServerBlock)
        {
            State = state;
            RepositoryRoot = repositoryRoot;
            ConfigurationPath = configurationPath;
            Message = message;
            HasServerBlock = hasServerBlock;
        }

        public UnityResDBCodexMcpRegistrationState State { get; }

        public string RepositoryRoot { get; }

        public string ConfigurationPath { get; }

        public string Message { get; }

        public bool HasServerBlock { get; }
    }

    internal sealed class UnityResDBCodexMcpRegistrationStore
    {
        private const int MaximumConfigurationBytes = 1024 * 1024;
        private const string ServerHeader = "[mcp_servers.unity_resdb]";
        private const string BeginMarker = "# BEGIN com.rice.unity-resdb managed MCP";
        private const string EndMarker = "# END com.rice.unity-resdb managed MCP";

        private static readonly string[] EnabledTools =
        {
            "resdb_status",
            "res_get_base",
            "res_search_base",
            "res_base_dependencies",
            "res_base_references"
        };

        private readonly string projectRoot;
        private readonly string repositoryRoot;
        private readonly string configurationPath;
        private readonly string expectedBlock;

        public UnityResDBCodexMcpRegistrationStore(
            string projectRoot,
            string repositoryRootOverride = null)
        {
            this.projectRoot = Path.GetFullPath(projectRoot)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            UnityResDBExternalControlProtocol.NormalizeProjectRoot(this.projectRoot);
            repositoryRoot = repositoryRootOverride == null
                ? FindRepositoryRoot(this.projectRoot)
                : Path.GetFullPath(repositoryRootOverride)
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            RequireProjectUnderRepository(this.projectRoot, repositoryRoot);
            configurationPath = RequireUnderRepository(
                Path.Combine(repositoryRoot, ".codex", "config.toml"),
                "Codex project configuration");
            expectedBlock = CreateExpectedBlock();
        }

        public string RepositoryRoot => repositoryRoot;

        public string ConfigurationPath => configurationPath;

        internal string ExpectedBlock => expectedBlock;

        public UnityResDBCodexMcpRegistrationSnapshot Inspect()
        {
            var content = ReadConfiguration();
            var analysis = Analyze(content, expectedBlock);
            return new UnityResDBCodexMcpRegistrationSnapshot(
                analysis.State,
                repositoryRoot,
                configurationPath,
                analysis.Message,
                analysis.HasServerBlock);
        }

        public void Configure()
        {
            var content = ReadConfiguration();
            var analysis = Analyze(content, expectedBlock);
            if (analysis.State == UnityResDBCodexMcpRegistrationState.Configured)
            {
                return;
            }

            if (analysis.State != UnityResDBCodexMcpRegistrationState.Missing)
            {
                throw new InvalidOperationException(
                    "The project MCP registration already exists. Use Repair after reviewing its state.");
            }

            var normalized = NormalizeNewlines(content);
            var updated = normalized.Length == 0
                ? expectedBlock + "\n"
                : normalized.TrimEnd('\n') + "\n\n" + expectedBlock + "\n";
            WriteConfiguration(updated);
        }

        public void Repair()
        {
            var content = ReadConfiguration();
            var analysis = Analyze(content, expectedBlock);
            if (analysis.State == UnityResDBCodexMcpRegistrationState.Configured)
            {
                return;
            }

            if (analysis.State == UnityResDBCodexMcpRegistrationState.Missing)
            {
                throw new InvalidOperationException(
                    "No Unity ResDB MCP registration exists. Use Configure.");
            }

            if (analysis.State == UnityResDBCodexMcpRegistrationState.Conflict)
            {
                throw new InvalidOperationException(analysis.Message);
            }

            WriteConfiguration(ReplaceRange(content, analysis, expectedBlock));
        }

        public void Remove()
        {
            var content = ReadConfiguration();
            var analysis = Analyze(content, expectedBlock);
            if (analysis.State == UnityResDBCodexMcpRegistrationState.Missing)
            {
                return;
            }

            if (analysis.State == UnityResDBCodexMcpRegistrationState.Conflict)
            {
                throw new InvalidOperationException(analysis.Message);
            }

            WriteConfiguration(ReplaceRange(content, analysis, null));
        }

        internal static RegistrationAnalysis Analyze(string content, string expectedBlock)
        {
            var normalized = NormalizeNewlines(content);
            var normalizedExpectedBlock = NormalizeNewlines(expectedBlock);
            var lines = normalized.Split('\n');
            var serverHeaders = FindExactLines(lines, ServerHeader);
            var beginMarkers = FindExactLines(lines, BeginMarker);
            var endMarkers = FindExactLines(lines, EndMarker);
            if (serverHeaders.Count > 1 || beginMarkers.Count > 1 || endMarkers.Count > 1)
            {
                return RegistrationAnalysis.Conflict(
                    "Multiple Unity ResDB MCP tables or managed markers were found.",
                    serverHeaders.Count != 0);
            }

            if (beginMarkers.Count != endMarkers.Count)
            {
                return RegistrationAnalysis.Conflict(
                    "The Unity ResDB MCP managed markers are incomplete.",
                    serverHeaders.Count != 0);
            }

            if (beginMarkers.Count == 1)
            {
                var begin = beginMarkers[0];
                var end = endMarkers[0];
                if (begin >= end || serverHeaders.Count != 1 ||
                    serverHeaders[0] <= begin || serverHeaders[0] >= end)
                {
                    return RegistrationAnalysis.Conflict(
                        "The Unity ResDB MCP managed block has an invalid shape.",
                        serverHeaders.Count != 0);
                }

                var actual = string.Join("\n", lines.Skip(begin).Take(end - begin + 1));
                return string.Equals(actual, normalizedExpectedBlock, StringComparison.Ordinal)
                    ? RegistrationAnalysis.Configured(begin, end + 1)
                    : RegistrationAnalysis.Repair(begin, end + 1, managed: true);
            }

            if (serverHeaders.Count == 0)
            {
                return RegistrationAnalysis.Missing();
            }

            var sectionStart = serverHeaders[0];
            var sectionEnd = FindNextTable(lines, sectionStart + 1);
            return RegistrationAnalysis.Repair(sectionStart, sectionEnd, managed: false);
        }

        private static string ReplaceRange(
            string content,
            RegistrationAnalysis analysis,
            string replacement)
        {
            var lines = NormalizeNewlines(content).Split('\n').ToList();
            if (analysis.StartLine < 0 || analysis.EndLineExclusive <= analysis.StartLine ||
                analysis.EndLineExclusive > lines.Count)
            {
                throw new InvalidOperationException(
                    "The Unity ResDB MCP registration cannot be edited safely.");
            }

            lines.RemoveRange(
                analysis.StartLine,
                analysis.EndLineExclusive - analysis.StartLine);
            if (replacement != null)
            {
                lines.InsertRange(analysis.StartLine, replacement.Split('\n'));
            }

            while (lines.Count > 0 && lines[lines.Count - 1].Length == 0)
            {
                lines.RemoveAt(lines.Count - 1);
            }

            var compact = new List<string>(lines.Count);
            var previousBlank = false;
            foreach (var line in lines)
            {
                var blank = line.Length == 0;
                if (blank && previousBlank)
                {
                    continue;
                }

                compact.Add(line);
                previousBlank = blank;
            }

            return compact.Count == 0 ? string.Empty : string.Join("\n", compact) + "\n";
        }

        private string CreateExpectedBlock()
        {
            var projectRelative = GetProjectRelativePath();
            var launcherRelative = projectRelative == "."
                ? Path.Combine("Library", "ResDB", "runtime", UnityResDBProjectRuntime.LauncherFileName)
                : Path.Combine(
                    projectRelative,
                    "Library",
                    "ResDB",
                    "runtime",
                    UnityResDBProjectRuntime.LauncherFileName);
            var builder = new StringBuilder();
            builder.AppendLine(BeginMarker);
            builder.AppendLine(ServerHeader);
            builder.AppendLine("command = \"powershell.exe\"");
            builder.AppendLine("args = [");
            foreach (var argument in new[]
            {
                "-NoProfile",
                "-NonInteractive",
                "-ExecutionPolicy",
                "Bypass",
                "-File",
                launcherRelative,
                "-ProjectRoot",
                projectRelative
            })
            {
                builder.Append("  ");
                builder.Append(ToTomlString(argument));
                builder.AppendLine(",");
            }

            builder.AppendLine("]");
            builder.AppendLine("startup_timeout_sec = 60");
            builder.AppendLine("tool_timeout_sec = 30");
            builder.AppendLine("enabled_tools = [");
            foreach (var tool in EnabledTools)
            {
                builder.Append("  ");
                builder.Append(ToTomlString(tool));
                builder.AppendLine(",");
            }

            builder.AppendLine("]");
            builder.Append(EndMarker);
            return builder.ToString();
        }

        private string GetProjectRelativePath()
        {
            if (string.Equals(projectRoot, repositoryRoot, StringComparison.OrdinalIgnoreCase))
            {
                return ".";
            }

            var prefix = repositoryRoot + Path.DirectorySeparatorChar;
            if (!projectRoot.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(
                    "Unity project is outside the selected repository root.");
            }

            return projectRoot.Substring(prefix.Length);
        }

        private string ReadConfiguration()
        {
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                configurationPath,
                repositoryRoot,
                "Codex project configuration");
            var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(configurationPath);
            if (!File.Exists(fileSystemPath))
            {
                return string.Empty;
            }

            var info = new FileInfo(fileSystemPath);
            info.Refresh();
            if (info.Length > MaximumConfigurationBytes)
            {
                throw new InvalidDataException(
                    "Codex project configuration exceeds the bounded editor limit.");
            }

            using (var reader = new StreamReader(
                new FileStream(
                    fileSystemPath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete,
                    4096,
                    FileOptions.SequentialScan),
                new UTF8Encoding(false, true),
                detectEncodingFromByteOrderMarks: true))
            {
                return reader.ReadToEnd();
            }
        }

        private void WriteConfiguration(string content)
        {
            var bytes = new UTF8Encoding(false, true).GetBytes(NormalizeNewlines(content));
            if (bytes.Length > MaximumConfigurationBytes)
            {
                throw new InvalidDataException(
                    "Codex project configuration exceeds the bounded editor limit.");
            }

            var directory = Path.GetDirectoryName(configurationPath);
            if (string.IsNullOrEmpty(directory))
            {
                throw new InvalidDataException(
                    "Codex project configuration has no project-local directory.");
            }

            RequireUnderRepository(directory, "Codex project configuration directory");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                directory,
                repositoryRoot,
                "Codex project configuration directory");
            Directory.CreateDirectory(directory);
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                configurationPath,
                repositoryRoot,
                "Codex project configuration");

            var temporary = Path.Combine(
                directory,
                ".config.toml." + Guid.NewGuid().ToString("N") + ".tmp");
            var backup = Path.Combine(
                directory,
                ".config.toml." + Guid.NewGuid().ToString("N") + ".bak");
            try
            {
                using (var stream = new FileStream(
                    temporary,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    4096,
                    FileOptions.WriteThrough))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                var fileSystemPath = UnityResDBAtomicFile.GetFileSystemPath(configurationPath);
                if (File.Exists(fileSystemPath))
                {
                    File.Replace(temporary, fileSystemPath, backup);
                    File.Delete(backup);
                }
                else
                {
                    File.Move(temporary, fileSystemPath);
                }
            }
            finally
            {
                DeleteBestEffort(temporary);
                DeleteBestEffort(backup);
            }
        }

        private string RequireUnderRepository(string path, string description)
        {
            var fullPath = Path.GetFullPath(path)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (!string.Equals(fullPath, repositoryRoot, StringComparison.OrdinalIgnoreCase) &&
                !fullPath.StartsWith(
                    repositoryRoot + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(description + " escapes the repository root.");
            }

            return fullPath;
        }

        private static string FindRepositoryRoot(string projectRoot)
        {
            var current = new DirectoryInfo(projectRoot);
            while (current != null)
            {
                if (Directory.Exists(Path.Combine(current.FullName, ".git")) ||
                    File.Exists(Path.Combine(current.FullName, ".git")) ||
                    Directory.Exists(Path.Combine(current.FullName, ".svn")))
                {
                    return current.FullName.TrimEnd(
                        Path.DirectorySeparatorChar,
                        Path.AltDirectorySeparatorChar);
                }

                current = current.Parent;
            }

            return projectRoot;
        }

        private static void RequireProjectUnderRepository(string projectRoot, string repositoryRoot)
        {
            if (!Directory.Exists(repositoryRoot))
            {
                throw new InvalidDataException("Repository root is missing.");
            }

            if (!string.Equals(projectRoot, repositoryRoot, StringComparison.OrdinalIgnoreCase) &&
                !projectRoot.StartsWith(
                    repositoryRoot + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("Unity project is outside the repository root.");
            }
        }

        private static List<int> FindExactLines(string[] lines, string value)
        {
            var result = new List<int>();
            for (var index = 0; index < lines.Length; index++)
            {
                if (string.Equals(lines[index].Trim(), value, StringComparison.Ordinal))
                {
                    result.Add(index);
                }
            }

            return result;
        }

        private static int FindNextTable(string[] lines, int start)
        {
            for (var index = start; index < lines.Length; index++)
            {
                var trimmed = lines[index].Trim();
                if (trimmed.StartsWith("[", StringComparison.Ordinal) &&
                    trimmed.IndexOf(']') > 0)
                {
                    return index;
                }
            }

            return lines.Length;
        }

        private static string ToTomlString(string value)
        {
            var builder = new StringBuilder(value.Length + 2);
            builder.Append('"');
            foreach (var character in value)
            {
                switch (character)
                {
                    case '\\': builder.Append("\\\\"); break;
                    case '"': builder.Append("\\\""); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\t': builder.Append("\\t"); break;
                    default:
                        if (character < 0x20)
                        {
                            throw new InvalidDataException(
                                "A project-relative MCP path contains a control character.");
                        }

                        builder.Append(character);
                        break;
                }
            }

            builder.Append('"');
            return builder.ToString();
        }

        private static string NormalizeNewlines(string value)
        {
            return (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');
        }

        private static void DeleteBestEffort(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
            }
        }

        internal sealed class RegistrationAnalysis
        {
            private RegistrationAnalysis(
                UnityResDBCodexMcpRegistrationState state,
                int startLine,
                int endLineExclusive,
                bool managed,
                bool hasServerBlock,
                string message)
            {
                State = state;
                StartLine = startLine;
                EndLineExclusive = endLineExclusive;
                Managed = managed;
                HasServerBlock = hasServerBlock;
                Message = message;
            }

            public UnityResDBCodexMcpRegistrationState State { get; }
            public int StartLine { get; }
            public int EndLineExclusive { get; }
            public bool Managed { get; }
            public bool HasServerBlock { get; }
            public string Message { get; }

            public static RegistrationAnalysis Missing()
            {
                return new RegistrationAnalysis(
                    UnityResDBCodexMcpRegistrationState.Missing,
                    -1,
                    -1,
                    false,
                    false,
                    "No project-level Unity ResDB MCP registration exists.");
            }

            public static RegistrationAnalysis Configured(int start, int end)
            {
                return new RegistrationAnalysis(
                    UnityResDBCodexMcpRegistrationState.Configured,
                    start,
                    end,
                    true,
                    true,
                    "Project-level Unity ResDB MCP registration is valid.");
            }

            public static RegistrationAnalysis Repair(int start, int end, bool managed)
            {
                return new RegistrationAnalysis(
                    UnityResDBCodexMcpRegistrationState.RepairRequired,
                    start,
                    end,
                    managed,
                    true,
                    managed
                        ? "The managed Unity ResDB MCP registration has drifted."
                        : "A legacy Unity ResDB MCP table requires conversion to the managed block.");
            }

            public static RegistrationAnalysis Conflict(string message, bool hasServerBlock)
            {
                return new RegistrationAnalysis(
                    UnityResDBCodexMcpRegistrationState.Conflict,
                    -1,
                    -1,
                    false,
                    hasServerBlock,
                    message);
            }
        }
    }
}
