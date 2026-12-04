using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace RiceWithoutIce.ResDb
{
    // Project-local connection setup. Never reads or writes the user's Codex configuration.
    internal static class ResDbMcpProjectConnection
    {
        private const string Begin = "# BEGIN ResDB managed MCP connection";
        private const string End = "# END ResDB managed MCP connection";
        private const int MaximumFileBytes = 1024 * 1024;
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("ricewithoutice.resdb.mcp.v1");
        internal static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        internal static string DataDirectory => Path.Combine(ProjectRoot, "Library", "ricewithoutice", "ResDB", "Mcp");
        internal static string ConfigPath => Path.Combine(ProjectRoot, ".codex", "config.toml");
        private static string CredentialPath => Path.Combine(DataDirectory, "credential.bin");
        private static string PortPath => Path.Combine(DataDirectory, "port.txt");
        private static string AutoStartPath => Path.Combine(DataDirectory, "autostart.txt");
        private static string HelperPath => Path.Combine(DataDirectory, "codex-headers.ps1");

        internal static int Port
        {
            get
            {
                if (!File.Exists(PortPath)) return 18766;
                if (new FileInfo(PortPath).Length > 16 || !int.TryParse(File.ReadAllText(PortPath), out int port) || port < 1024 || port > 65535)
                    throw new InvalidDataException("Invalid project-local MCP port. Restore the port file or reset the connection.");
                return port;
            }
        }

        internal static bool IsInitialized
        {
            get
            {
                string config = ReadConfig();
                return config.Contains(Begin) && ManagedRange(config, out int offset, out int length) &&
                    config.Substring(offset, length) == ConfigBlock(Port) && File.Exists(HelperPath) && File.Exists(CredentialPath);
            }
        }

        internal static bool? AutoStartPreference
        {
            get
            {
                if (!File.Exists(AutoStartPath)) return null;
                const string invalid = "Invalid MCP automatic startup state. Reset the connection explicitly.";
                if (new FileInfo(AutoStartPath).Length != 1) throw new InvalidDataException(invalid);
                string value = File.ReadAllText(AutoStartPath);
                if (value == "1") return true;
                if (value == "0") return false;
                throw new InvalidDataException(invalid);
            }
        }

        internal static void SetAutoStartPreference(bool enabled)
        {
            AtomicWrite(AutoStartPath, enabled ? "1" : "0");
        }

        internal static int GetAutoStartPort()
        {
            if (!File.Exists(PortPath) || !IsInitialized)
                throw new InvalidDataException("The configured MCP connection is incomplete. Check Connection settings before retrying.");
            return Port;
        }

        internal static string Prepare(int port, bool allowCredentialCreation = true)
        {
            if (port < 1024 || port > 65535) throw new ArgumentOutOfRangeException(nameof(port));
            string config = ReadConfig();
            if (config.Contains(Begin) && (!ManagedRange(config, out int offset, out int length) ||
                config.Substring(offset, length) != ConfigBlock(port)))
                throw new InvalidOperationException("The Codex connection uses different settings. Stop and reset the connection before changing its port.");
            if (allowCredentialCreation)
            {
                Directory.CreateDirectory(DataDirectory);
                // Protect the local files even in a project that has no root Library ignore rule or no Git installation.
                AtomicWrite(Path.Combine(DataDirectory, ".gitignore"), "*\n!.gitignore\n");
            }
            if (File.Exists(CredentialPath))
            {
                if (new FileInfo(CredentialPath).Length > 4096) throw new InvalidDataException("Invalid MCP credential. Reset the connection explicitly.");
                byte[] clear = Transform(File.ReadAllBytes(CredentialPath), false);
                try
                {
                    string token = Encoding.UTF8.GetString(clear);
                    if (!Regex.IsMatch(token, "\\A[0-9a-f]{64}\\z")) throw new InvalidDataException("Invalid MCP credential. Reset the connection explicitly.");
                    return token;
                }
                finally { Array.Clear(clear, 0, clear.Length); }
            }
            if (!allowCredentialCreation)
                throw new InvalidDataException("The project MCP credential is missing. Reset the connection explicitly.");
            byte[] random = new byte[32];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(random);
            string created = BitConverter.ToString(random).Replace("-", "").ToLowerInvariant();
            Array.Clear(random, 0, random.Length);
            AtomicWrite(CredentialPath, Transform(Encoding.UTF8.GetBytes(created), true));
            return created;
        }

        internal static void SavePort(int port) => AtomicWrite(PortPath, port.ToString(System.Globalization.CultureInfo.InvariantCulture));

        // Called only by an explicit initialization action, never by Start or Restore.
        internal static void InitializeCodex(int port)
        {
            string original = ReadConfig();
            string block = ConfigBlock(port);
            string updated;
            if (original.Contains(Begin) || original.Contains(End))
            {
                if (!ManagedRange(original, out int offset, out int length) || original.Substring(offset, length) != block)
                    throw new InvalidOperationException("The managed Codex section was changed. Review it before resetting or initializing.");
                ValidateUnmanaged(original.Remove(offset, length));
                updated = original;
            }
            else
            {
                // Fail closed on an existing entry or a TOML shape that cannot safely be extended.
                // False positives only ask for review; we never replace a user's server configuration.
                ValidateUnmanaged(original);
                updated = original + (original.Length == 0 || original.EndsWith("\n", StringComparison.Ordinal) ? "" : "\n") + block + "\n";
            }
            Prepare(port);
            SavePort(port);
            AtomicWrite(HelperPath, HelperScript);
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            string ignorePath = Path.Combine(Path.GetDirectoryName(ConfigPath), ".gitignore");
            string ignore = File.Exists(ignorePath) ? File.ReadAllText(ignorePath) : "";
            if (!Regex.IsMatch(ignore, @"(?m)^/config\.toml\r?$"))
                AtomicWrite(ignorePath, ignore + (ignore.Length == 0 || ignore.EndsWith("\n", StringComparison.Ordinal) ? "" : "\n") + "/config.toml\n");
            if (updated != original)
            {
                if (File.Exists(ConfigPath)) File.Copy(ConfigPath, Path.Combine(DataDirectory, "codex-config-before-initialize.toml"), true);
                AtomicWrite(ConfigPath, updated);
            }
        }

        // Stop must have finished: no active requests or sessions may retain the revoked credential.
        internal static void Reset()
        {
            if (ResDbMcpEditorService.Endpoint != null || ResDbMcpEditorService.IsStopping)
                throw new InvalidOperationException("Stop the MCP service before resetting its connection.");
            string original = ReadConfig();
            bool owned = ManagedRange(original, out int offset, out int length);
            int registeredPort = 0;
            if (owned)
            {
                Match url = Regex.Match(original.Substring(offset, length), "(?m)^url = \"http://127\\.0\\.0\\.1:([0-9]+)/mcp\"$");
                if (url.Success) int.TryParse(url.Groups[1].Value, out registeredPort);
            }
            if ((original.Contains(Begin) || original.Contains(End)) && (!owned || registeredPort < 1024 || registeredPort > 65535 ||
                original.Substring(offset, length) != ConfigBlock(registeredPort)))
                throw new InvalidOperationException("The managed Codex section was changed. Restore that section before resetting.");
            if (owned)
            {
                Directory.CreateDirectory(DataDirectory);
                File.Copy(ConfigPath, Path.Combine(DataDirectory, "codex-config-before-reset.toml"), true);
                AtomicWrite(ConfigPath, original.Remove(offset, length));
            }
            File.Delete(CredentialPath);
            File.Delete(HelperPath);
            File.Delete(AutoStartPath);
            File.Delete(Path.Combine(DataDirectory, "endpoint.json"));
            // Explicit reset may repair a corrupt port using the verified registration, never during Start.
            if (registeredPort != 0) SavePort(registeredPort);
            else
            {
                try { _ = Port; }
                catch (InvalidDataException) { Directory.CreateDirectory(DataDirectory); SavePort(18766); }
            }
            // Keep project ID, chosen port and index. Reinitialization is an explicit next action.
        }

        private static void ValidateUnmanaged(string original)
        {
            if (Regex.IsMatch(original, @"(?im)^\s*[^#\r\n]*\bresdb\b") ||
                Regex.IsMatch(original, @"(?m)^\s*[""']?mcp_servers[""']?\s*=|^\s*\[\[\s*[""']?mcp_servers\b") ||
                original.Contains("\"\"\"") || original.Contains("'''") || Regex.IsMatch(original, @"\\[uU][0-9a-fA-F]{4}"))
                throw new InvalidOperationException("An existing ResDB entry or complex Codex configuration needs manual review; no configuration was changed.");
        }

        private static bool ManagedRange(string config, out int offset, out int length)
        {
            offset = config.IndexOf(Begin, StringComparison.Ordinal);
            int end = config.IndexOf(End, StringComparison.Ordinal);
            length = end < 0 || offset < 0 ? 0 : end + End.Length - offset;
            return offset >= 0 && (offset == 0 || config[offset - 1] == '\n') && end > offset &&
                (end + End.Length == config.Length || config[end + End.Length] == '\r' || config[end + End.Length] == '\n') &&
                config.IndexOf(Begin, offset + Begin.Length, StringComparison.Ordinal) < 0 &&
                config.IndexOf(End, end + End.Length, StringComparison.Ordinal) < 0 && HasTableBoundary(config.Substring(end + End.Length));
        }

        private static bool HasTableBoundary(string remaining)
        {
            using (var reader = new StringReader(remaining))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    line = line.Trim();
                    if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                    // TOML keys following the end comment still belong to the preceding managed table.
                    // Refuse to remove its header and accidentally attach these keys to another server.
                    return line.StartsWith("[", StringComparison.Ordinal);
                }
                return true;
            }
        }

        private static string ReadConfig()
        {
            if (!File.Exists(ConfigPath)) return "";
            if (new FileInfo(ConfigPath).Length > MaximumFileBytes) throw new InvalidDataException("Project Codex configuration is too large to initialize safely.");
            return File.ReadAllText(ConfigPath);
        }

        private static string Quote(string value) => "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        private static string PowerShellPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe");
        private static string HeaderCommand => "\"" + PowerShellPath + "\" -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " +
            Convert.ToBase64String(Encoding.Unicode.GetBytes("& '" + HelperPath.Replace("'", "''") + "'"));
        private static string ConfigBlock(int port) => Begin + "\n[mcp_servers.resdb]\nurl = \"http://127.0.0.1:" + port + "/mcp\"\n" +
            "enabled_tools = [\"resdb_status\", \"resdb_search\", \"resdb_get_asset\", \"resdb_get_relations\"]\n" +
            "http_headers_helper = " + Quote(HeaderCommand) + "\n" + End;

        // Windows PowerShell is included in the supported Windows environment. This command exits
        // immediately after returning headers over the client's private stdout pipe; it is no server.
        private const string HelperScript = @"$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
try {
    Add-Type -AssemblyName System.Security
    $resDbCredential = Join-Path $PSScriptRoot 'credential.bin'
    if ((Get-Item -LiteralPath $resDbCredential).Length -gt 4096) { throw 'Invalid credential' }
    $resDbClear = [Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($resDbCredential), [Text.Encoding]::UTF8.GetBytes('ricewithoutice.resdb.mcp.v1'), [Security.Cryptography.DataProtectionScope]::CurrentUser)
    try {
        $resDbToken = [Text.Encoding]::UTF8.GetString($resDbClear)
        if ($resDbToken -cnotmatch '\A[0-9a-f]{64}\z') { throw 'Invalid credential' }
        @{ Authorization = 'Bearer ' + $resDbToken } | ConvertTo-Json -Compress
    } finally { [Array]::Clear($resDbClear, 0, $resDbClear.Length); $resDbToken = $null }
} catch { [Console]::Error.WriteLine('ResDB project credential is unavailable. Initialize the connection in Unity.'); exit 1 }
";

        private static void AtomicWrite(string path, string text) => AtomicWrite(path, new UTF8Encoding(false).GetBytes(text));
        private static void AtomicWrite(string path, byte[] bytes)
        {
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllBytes(temporary, bytes);
                if (File.Exists(path)) File.Replace(temporary, path, null); else File.Move(temporary, path);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        [StructLayout(LayoutKind.Sequential)] private struct Blob { public int Size; public IntPtr Data; }
        [DllImport("crypt32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CryptProtectData(ref Blob input, string description, ref Blob entropy, IntPtr reserved, IntPtr prompt, int flags, out Blob output);
        [DllImport("crypt32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CryptUnprotectData(ref Blob input, IntPtr description, ref Blob entropy, IntPtr reserved, IntPtr prompt, int flags, out Blob output);
        [DllImport("kernel32.dll")] private static extern IntPtr LocalFree(IntPtr memory);
        private static byte[] Transform(byte[] value, bool protect)
        {
            var input = new Blob { Size = value.Length, Data = Marshal.AllocHGlobal(value.Length) };
            var entropy = new Blob { Size = Entropy.Length, Data = Marshal.AllocHGlobal(Entropy.Length) };
            Blob output = default;
            try
            {
                Marshal.Copy(value, 0, input.Data, value.Length); Marshal.Copy(Entropy, 0, entropy.Data, Entropy.Length);
                bool success = protect ? CryptProtectData(ref input, null, ref entropy, IntPtr.Zero, IntPtr.Zero, 1, out output) :
                    CryptUnprotectData(ref input, IntPtr.Zero, ref entropy, IntPtr.Zero, IntPtr.Zero, 1, out output);
                if (!success) throw new InvalidDataException("Project credential could not be protected or decrypted. Reset the connection explicitly.");
                byte[] result = new byte[output.Size]; Marshal.Copy(output.Data, result, 0, result.Length); return result;
            }
            finally
            {
                Marshal.Copy(new byte[value.Length], 0, input.Data, value.Length); Array.Clear(value, 0, value.Length);
                Marshal.FreeHGlobal(input.Data); Marshal.FreeHGlobal(entropy.Data);
                if (output.Data != IntPtr.Zero)
                {
                    Marshal.Copy(new byte[output.Size], 0, output.Data, output.Size); LocalFree(output.Data);
                }
            }
        }
    }
}
