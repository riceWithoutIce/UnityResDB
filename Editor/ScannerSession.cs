using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace RiceWithoutIce.ResDb
{
    internal sealed class ResDbScannerSession : IDisposable
    {
        private const string OwnerName = "editor-process.json";
        private readonly string projectRoot;
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly string requestPath;
        private readonly string progressPath;
        private readonly string heartbeatPath;
        private readonly string resultPath;
        private readonly string stderrPath;
        private Process process;
        private FileStream stderrWriter;
        private readonly object stderrGate = new object();
        private int stderrBytes;
        private bool stderrTruncated;
        private Task stderrRead;
        private const int MaxStderrBytes = 32768;

        public ResDbScannerSession(string projectRoot, string directory)
        {
            this.projectRoot = projectRoot;
            DirectoryPath = directory;
            requestPath = Path.Combine(directory, "request.json");
            progressPath = Path.Combine(directory, "progress.json");
            heartbeatPath = Path.Combine(directory, "heartbeat.json");
            resultPath = Path.Combine(directory, "result.json");
            stderrPath = Path.Combine(directory, "scanner-stderr.log");
        }

        public string DirectoryPath { get; }
        public string DatabasePath => Path.Combine(DirectoryPath, "index.sqlite");
        public string DiagnosticsPath => Path.Combine(DirectoryPath, "diagnostics.log");
        public string StderrPath => stderrPath;
        public TimeSpan Elapsed => clock.Elapsed;
        public bool HasExited => process == null || (process.HasExited && (stderrRead == null || stderrRead.IsCompleted));
        public int ExitCode => process.ExitCode;
        public bool CancellationRequested { get; private set; }
        public bool IsIncremental { get; private set; }
        public string StderrCaptureError { get; private set; }

        public void Start(string scannerPath, string sqliteLibraryPath, string scope,
            string baselinePath = null, string[] changedPaths = null, AssetMove[] movedPaths = null,
            string[] deletedPaths = null, ResDbPaths paths = null)
        {
            IsIncremental = !string.IsNullOrEmpty(baselinePath);
            Directory.CreateDirectory(DirectoryPath);
            stderrWriter = new FileStream(stderrPath, FileMode.Create, FileAccess.Write, FileShare.Read);
            WriteJson(requestPath, new Request
            {
                projectRoot = projectRoot,
                scope = scope,
                includePackages = true,
                sessionDirectory = DirectoryPath,
                sqliteLibraryPath = sqliteLibraryPath,
                mode = IsIncremental ? "Incremental" : "Full",
                baselinePath = baselinePath,
                changedPaths = changedPaths,
                movedPaths = movedPaths,
                deletedPaths = deletedPaths,
                pathConfigurationVersion = 1,
                metaCacheDirectory = (paths ?? ResDbService.Paths).MetaCacheDirectory,
                excludedPaths = (paths ?? ResDbService.Paths).CopyExcludedPaths(),
                registeredPackages = ReadRegisteredPackages()
            });

            bool managedAssembly = string.Equals(Path.GetExtension(scannerPath), ".dll", StringComparison.OrdinalIgnoreCase);
            string arguments = "--request \"" + requestPath + "\"";
            process = Process.Start(new ProcessStartInfo
            {
                FileName = managedAssembly ? "dotnet" : scannerPath,
                Arguments = managedAssembly ? "\"" + scannerPath + "\" " + arguments : arguments,
                WorkingDirectory = DirectoryPath,
                UseShellExecute = false,
                RedirectStandardError = true,
                CreateNoWindow = true
            });
            if (process == null)
            {
                throw new InvalidOperationException("ResDB scanner process did not start.");
            }
            stderrRead = CaptureStderr(process.StandardError.BaseStream);

            DateTime startedUtc;
            try
            {
                startedUtc = process.StartTime.ToUniversalTime();
            }
            catch (InvalidOperationException) when (process.HasExited)
            {
                return;
            }

            using (Process editor = Process.GetCurrentProcess())
            {
                WriteJson(Path.Combine(DirectoryPath, OwnerName), new ProcessOwner
                {
                    Pid = process.Id,
                    StartedUtc = FormatStartTime(startedUtc),
                    EditorPid = editor.Id,
                    EditorStartedUtc = FormatStartTime(editor.StartTime.ToUniversalTime()),
                    Executable = managedAssembly ? null : scannerPath
                });
            }
        }

        /// <summary>Snapshot UPM's actual paths once; scanning remains in the independent process.</summary>
        private static RegisteredPackage[] ReadRegisteredPackages()
        {
            var result = new List<RegisteredPackage>();
            foreach (UnityEditor.PackageManager.PackageInfo package in UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages())
            {
                result.Add(new RegisteredPackage { name = package.name, resolvedPath = package.resolvedPath });
            }
            return result.ToArray();
        }

        public void RequestCancel()
        {
            if (CancellationRequested)
            {
                return;
            }

            File.WriteAllText(Path.Combine(DirectoryPath, "cancel.request"), string.Empty);
            CancellationRequested = true;
        }

        public ScannerProgress ReadProgress() => ReadJson<ScannerProgress>(progressPath);
        public ScannerResult ReadResult() => ReadJson<ScannerResult>(resultPath);

        public bool HeartbeatExpired(TimeSpan timeout)
        {
            return Elapsed > timeout && DateTime.UtcNow - File.GetLastWriteTimeUtc(heartbeatPath) > timeout;
        }

        public void Kill()
        {
            if (process == null || process.HasExited)
            {
                return;
            }

            try
            {
                process.Kill();
            }
            catch (InvalidOperationException) when (process.HasExited)
            {
                // The scanner exited before the kill request arrived.
            }
        }

        /// <summary>
        /// 记录编辑器对扫描会话的最终处理状态和阶段耗时。
        /// </summary>
        /// <param name="status">编辑器侧会话状态。</param>
        /// <param name="message">状态附带的错误或说明。</param>
        /// <param name="timings">扫描器及发布阶段耗时。</param>
        public void RecordEditorStatus(string status, string message, IReadOnlyList<ScannerTiming> timings,
            MetaCacheStats metaCache, BodyScanStats bodyScan)
        {
            WriteJson(Path.Combine(DirectoryPath, "editor-result.json"), new ScannerResult
            {
                Status = status,
                Error = message,
                MetaCache = metaCache,
                BodyScan = bodyScan,
                Timings = timings == null ? new List<ScannerTiming>() : new List<ScannerTiming>(timings)
            });
        }

        public void Dispose()
        {
            lock (stderrGate)
            {
                stderrWriter?.Dispose();
                stderrWriter = null;
            }
            process?.Dispose();
            process = null;
        }

        private async Task CaptureStderr(Stream reader)
        {
            // Read fixed-size chunks: even a child emitting one huge line stays bounded.
            var buffer = new byte[4096];
            try
            {
                int count;
                while ((count = await reader.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0)
                {
                    lock (stderrGate)
                    {
                        if (stderrWriter == null || stderrTruncated) continue;
                        int keep = Math.Min(count, MaxStderrBytes - stderrBytes);
                        stderrWriter.Write(buffer, 0, keep);
                        stderrBytes += keep;
                        if (keep < count)
                        {
                            byte[] marker = Encoding.UTF8.GetBytes("\n[stderr truncated at " + MaxStderrBytes + " bytes]\n");
                            stderrWriter.Write(marker, 0, marker.Length);
                            stderrTruncated = true;
                        }
                        stderrWriter.Flush();
                    }
                }
            }
            catch (Exception exception)
            {
                // A logging failure must neither fault a background task nor stop draining the pipe.
                StderrCaptureError = "Scanner stderr capture was incomplete (" + exception.GetType().Name + ").";
                try
                {
                    while (await reader.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false) > 0) { }
                }
                catch { /* The process or its output stream may already be disposed. */ }
            }
            finally
            {
                try { reader.Dispose(); }
                catch (Exception exception)
                {
                    StderrCaptureError = "Scanner stderr stream cleanup was incomplete (" + exception.GetType().Name + ").";
                }
            }
        }

        public static void RecoverOrphans(string sessionsRoot, string projectRoot)
        {
            if (!Directory.Exists(sessionsRoot))
            {
                return;
            }

            foreach (string directory in Directory.EnumerateDirectories(sessionsRoot))
            {
                if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
                {
                    continue;
                }

                string editorResultPath = Path.Combine(directory, "editor-result.json");
                string ownerPath = Path.Combine(directory, OwnerName);
                if (File.Exists(editorResultPath) || !File.Exists(ownerPath))
                {
                    continue;
                }

                ProcessOwner owner = ReadJson<ProcessOwner>(ownerPath);
                Request request = ReadJson<Request>(Path.Combine(directory, "request.json"));
                if (owner == null || request == null || owner.Pid <= 0 || owner.EditorPid <= 0
                    || string.IsNullOrEmpty(owner.StartedUtc) || string.IsNullOrEmpty(owner.EditorStartedUtc)
                    || !PathsEqual(projectRoot, request.projectRoot) || !PathsEqual(directory, request.sessionDirectory))
                {
                    continue;
                }

                using (Process currentEditor = Process.GetCurrentProcess())
                {
                    if (owner.EditorPid != currentEditor.Id && IsEditorRunning(owner))
                    {
                        continue;
                    }
                }

                try
                {
                    using (Process orphan = Process.GetProcessById(owner.Pid))
                    {
                        if (HasIdentity(orphan, owner.StartedUtc))
                        {
                            if (string.IsNullOrEmpty(owner.Executable) || !PathsEqual(owner.Executable, orphan.MainModule.FileName))
                            {
                                continue;
                            }
                            orphan.Kill();
                        }
                    }
                }
                catch (ArgumentException)
                {
                    // The PID no longer exists.
                }
                catch (InvalidOperationException)
                {
                    // The identified process has already exited.
                }

                WriteJson(editorResultPath, new ScannerResult
                {
                    Status = "Abandoned",
                    Error = "The previous Editor session ended before it published the scanner result."
                });
            }
        }

        private static bool IsEditorRunning(ProcessOwner owner)
        {
            try
            {
                using (Process editor = Process.GetProcessById(owner.EditorPid))
                {
                    return HasIdentity(editor, owner.EditorStartedUtc);
                }
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        private static bool HasIdentity(Process process, string startedUtc)
        {
            return !process.HasExited && FormatStartTime(process.StartTime.ToUniversalTime()) == startedUtc;
        }

        private static string FormatStartTime(DateTime startedUtc)
        {
            return startedUtc.ToString("O", CultureInfo.InvariantCulture);
        }

        private static bool PathsEqual(string expected, string actual)
        {
            StringComparison comparison = Path.DirectorySeparatorChar == '\\' ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            return string.Equals(expected, actual, comparison);
        }

        private static T ReadJson<T>(string path) where T : class
        {
            try
            {
                using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader reader = new StreamReader(stream))
                {
                    return JsonUtility.FromJson<T>(reader.ReadToEnd());
                }
            }
            catch (IOException)
            {
                return null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private static void WriteJson<T>(string path, T value)
        {
            File.WriteAllText(path, JsonUtility.ToJson(value, true), new UTF8Encoding(false));
        }

        [Serializable]
        private sealed class Request
        {
            public string projectRoot;
            public string scope;
            public string sessionDirectory;
            public bool includePackages;
            public string sqliteLibraryPath;
            public string mode;
            public string baselinePath;
            public string[] changedPaths;
            public AssetMove[] movedPaths;
            public string[] deletedPaths;
            public int pathConfigurationVersion;
            public string metaCacheDirectory;
            public string[] excludedPaths;
            public RegisteredPackage[] registeredPackages;
        }

        [Serializable]
        private sealed class RegisteredPackage
        {
            public string name;
            public string resolvedPath;
        }

        [Serializable]
        internal sealed class AssetMove
        {
            public string fromPath;
            public string toPath;
        }

        [Serializable]
        private sealed class ProcessOwner
        {
            public int Pid;
            public string StartedUtc;
            public int EditorPid;
            public string EditorStartedUtc;
            public string Executable;
        }

        [Serializable]
        internal sealed class ScannerProgress
        {
            public string Step = null;
            public string CurrentPath = null;
            public int Processed = 0;
            public int Total = 0;
            public int QueueLength = 0;
            public int Diagnostics = 0;
        }

        [Serializable]
        internal sealed class ScannerResult
        {
            public int PathConfigurationVersion = 0;
            public string Status;
            public string Mode = null;
            public int ChangeSetVersion = 0;
            public string SqlitePath = null;
            public int AssetCount = 0;
            public int DependencyCount = 0;
            public int DiagnosticCount = 0;
            public string Error;
            public List<ScannerTiming> Timings = new List<ScannerTiming>();
            public MetaCacheStats MetaCache;
            public BodyScanStats BodyScan;
        }

        [Serializable]
        internal sealed class BodyScanStats
        {
            public int ParsedYaml = 0;
            public int SkippedByType = 0;
            public int SkippedByHeader = 0;
            public int ReadErrors = 0;
        }

        [Serializable]
        internal sealed class MetaCacheStats
        {
            public string Status = null;
            public int Hits = 0;
            public int Misses = 0;
            public bool Saved = false;
        }

        /// <summary>
        /// 扫描器或编辑器发布阶段的性能计时记录。
        /// </summary>
        [Serializable]
        internal sealed class ScannerTiming
        {
            /// <summary>
            /// 阶段名称。
            /// </summary>
            public string Name;
            /// <summary>
            /// 阶段耗时，单位为毫秒。
            /// </summary>
            public long ElapsedMilliseconds;
            /// <summary>
            /// 阶段处理的记录数量。
            /// </summary>
            public int Items;
        }
    }
}
