using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Data.Sqlite;
using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.Sidecar;

internal sealed record NativeSqliteResult(
    string RawVersion,
    string QueryVersion,
    string LibraryPath,
    string LibrarySha256);

internal static class NativeSqliteInfo
{
    public static NativeSqliteResult Read(string runtimeRoot, string? expectedVersion)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Sidecar slice 7A supports Windows only.");
        }

        var fullRuntimeRoot = Path.GetFullPath(runtimeRoot).TrimEnd(
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar);
        if (!Directory.Exists(fullRuntimeRoot))
        {
            throw new DirectoryNotFoundException(
                "Runtime root does not exist: " + fullRuntimeRoot);
        }

        SqliteRuntime.Initialize();
        var rawVersion = SQLitePCL.raw.sqlite3_libversion().utf8_to_string();
        string queryVersion;
        using (var connection = new SqliteConnection("Data Source=:memory:;Pooling=False"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT sqlite_version();";
            queryVersion = Convert.ToString(command.ExecuteScalar()) ?? throw new InvalidDataException(
                "SELECT sqlite_version() returned null.");
        }

        if (!string.Equals(rawVersion, queryVersion, StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "SQLitePCL raw and SQL query versions do not match.");
        }

        if (expectedVersion != null && !string.Equals(
                rawVersion,
                expectedVersion,
                StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "Loaded SQLite version " + rawVersion +
                " does not match expected " + expectedVersion + ".");
        }

        var modulePath = GetLoadedModulePath("e_sqlite3.dll");
        var comparison = StringComparison.OrdinalIgnoreCase;
        if (!string.Equals(modulePath, fullRuntimeRoot, comparison) &&
            !modulePath.StartsWith(
                fullRuntimeRoot + Path.DirectorySeparatorChar,
                comparison))
        {
            throw new InvalidDataException(
                "Loaded e_sqlite3.dll is outside the selected runtime root: " + modulePath);
        }

        return new NativeSqliteResult(
            rawVersion,
            queryVersion,
            modulePath,
            UnityResDBJson.Sha256Hex(modulePath));
    }

    private static string GetLoadedModulePath(string moduleName)
    {
        var module = GetModuleHandle(moduleName);
        if (module == IntPtr.Zero)
        {
            throw new InvalidOperationException(
                "The expected native SQLite module is not loaded: " + moduleName);
        }

        var builder = new StringBuilder(32768);
        var length = GetModuleFileName(module, builder, builder.Capacity);
        if (length == 0 || length >= builder.Capacity)
        {
            throw new InvalidOperationException(
                "Unable to resolve the loaded native SQLite module path. Win32 error: " +
                Marshal.GetLastWin32Error() + ".");
        }

        return Path.GetFullPath(builder.ToString());
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string moduleName);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetModuleFileName(
        IntPtr module,
        StringBuilder fileName,
        int size);
}
