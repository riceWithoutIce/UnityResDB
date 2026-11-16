#nullable disable
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace RiceWithoutIce.UnityResDB.Editor
{
    // Matching writer AND readers are required. Creating this mutex cannot prove
    // that a separately installed runtime participates. This is not the service lease.
    internal static class UnityResDBOwnerSnapshot
    {
        internal const int AcquisitionMilliseconds = 250;
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint CharUpperBuffW(StringBuilder text, uint length);

        internal static string CanonicalPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Owner path is required.");
            path = path.Replace('/', '\\');
            if (path.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase)) path = @"\\" + path.Substring(8);
            else if (path.StartsWith(@"\\?\", StringComparison.Ordinal)) path = path.Substring(4);
            if (!((path.Length > 2 && char.IsLetter(path[0]) && path[1] == ':' && path[2] == '\\') || path.StartsWith(@"\\", StringComparison.Ordinal)))
                throw new ArgumentException("Owner path must be absolute.");
            var full = Path.GetFullPath(path).TrimEnd('\\');
            if (!string.Equals(Path.GetFileName(full), "service-owner.json", StringComparison.OrdinalIgnoreCase) || full.IndexOf(':', 2) >= 0)
                throw new ArgumentException("Owner coordination requires the canonical owner file.");
            var text = new StringBuilder(full);
            if (CharUpperBuffW(text, (uint)text.Length) == 0) throw new IOException("Owner path case canonicalization failed.");
            return text.ToString();
        }

        internal static string MutexName(string path)
        {
            using (var hash = SHA256.Create())
            {
                var bytes = hash.ComputeHash(Encoding.Unicode.GetBytes(CanonicalPath(path)));
                return @"Local\UnityResDB.OwnerSnapshot.v1." + BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
            }
        }

        private static void Validate(string path)
        {
            // Inspect every existing ancestor, including the destination, while held.
            // Missing destination remains the reader/writer's original policy.
            for (var current = CanonicalPath(path); !string.IsNullOrEmpty(current); current = Path.GetDirectoryName(current))
            {
                try
                {
                    if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                        throw new IOException("Owner snapshot reparse path: " + current);
                }
                catch (FileNotFoundException) { }
                catch (DirectoryNotFoundException) { }
            }
        }

        internal static T With<T>(string path, Func<T> action)
        {
            var mutex = new Mutex(false, MutexName(path));
            bool held = false;
            Exception primary = null;
            try
            {
                try { held = mutex.WaitOne(AcquisitionMilliseconds); }
                catch (AbandonedMutexException error)
                {
                    held = true; // WaitOne transfers ownership even on abandonment.
                    throw new IOException("Owner snapshot coordination abandoned.", error);
                }
                if (!held) throw new IOException("Owner snapshot coordination timeout (250 ms).");
                Validate(path);
                return action();
            }
            catch (Exception error) { primary = error; throw; }
            finally
            {
                Exception cleanup = null;
                if (held)
                {
                    try { mutex.ReleaseMutex(); }
                    catch (Exception error) { cleanup = error; }
                }
                try { mutex.Dispose(); }
                catch (Exception error)
                {
                    if (cleanup == null) cleanup = error;
                    else cleanup.Data["owner_snapshot_handle_close_error"] = error.ToString();
                }
                if (cleanup != null)
                {
                    if (primary == null) throw cleanup;
                    primary.Data["owner_snapshot_cleanup_error"] = cleanup.ToString() +
                        (cleanup.Data.Contains("owner_snapshot_handle_close_error")
                            ? "; handle close: " + cleanup.Data["owner_snapshot_handle_close_error"]
                            : string.Empty);
                }
            }
        }
    }
}
