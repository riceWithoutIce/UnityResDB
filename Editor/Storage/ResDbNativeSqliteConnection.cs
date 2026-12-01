using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace RiceWithoutIce.ResDb
{
    /// <summary>Editor-only, synchronous adapter for ResDB's SQL interface. Each connection owns its native library handle.</summary>
    public sealed class ResDbNativeSqliteConnection : IResDbSqliteConnection
    {
        public const string RequiredVersion = "3.54.1";
        public const string RequiredSourceId = "2026-10-16 14:45:20 555e07ef33f69a0957d24d8e555b702464a131d6f1607f4c3c1e4551e8e6ca76";
        public const string RequiredFileName = "ricewithoutice_resdb_sqlite3_3540100.dll";
        public const string RequiredSha256 = "4B59D3CDED9DC1608544160F3B4B10AC974C6AC0D6FFC23064E5F4C8DBD05AEA";
        private const int Row = 100;
        private const int Done = 101;
        private IntPtr module;
        private IntPtr database;
        private Close close;
        private ErrorMessage errorMessage;
        private Prepare prepare;
        private Step step;
        private FinalizeStatement finalize;
        private BindCount bindCount;
        private BindNull bindNull;
        private BindText bindText;
        private BindInteger bindInteger;
        private BindDouble bindDouble;
        private BindBlob bindBlob;
        private ColumnCount columnCount;
        private ColumnName columnName;
        private ColumnType columnType;
        private ColumnInteger columnInteger;
        private ColumnDouble columnDouble;
        private ColumnText columnText;
        private ColumnText columnBlob;
        private ColumnBytes columnBytes;
        private Changes changes;
        private bool disposed;
        private CancellationToken queryCancellation;
        private ProgressCallback progressCallback;
        public string LibraryPath { get; }
        public string Version { get; }
        public string SourceId { get; }

        // Only used on a request-owned connection; never attach this to the shared Editor connection.
        internal void ObserveCancellation(CancellationToken cancellation)
        {
            if (disposed) throw new ObjectDisposedException(nameof(ResDbNativeSqliteConnection));
            queryCancellation = cancellation;
            progressCallback = _ => queryCancellation.IsCancellationRequested ? 1 : 0;
            Load<ProgressHandler>("sqlite3_progress_handler")(database, 1000, progressCallback, IntPtr.Zero);
        }

        public ResDbNativeSqliteConnection(string libraryPath, string databasePath, bool readOnly)
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT || IntPtr.Size != 8)
                throw new PlatformNotSupportedException("ResDB SQLite currently supports Windows x64 Editor only.");
            bool memory = databasePath == ":memory:" && !readOnly;
            if (!Path.IsPathRooted(libraryPath) || (!memory && !Path.IsPathRooted(databasePath)))
                throw new ArgumentException("SQLite library and database paths must be absolute.");
            LibraryPath = Path.GetFullPath(libraryPath);
            if (!string.Equals(Path.GetFileName(LibraryPath), RequiredFileName, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Unexpected ResDB SQLite library filename.");
            using (var stream = File.OpenRead(LibraryPath))
            using (var sha = SHA256.Create())
            {
                string hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty);
                if (!string.Equals(hash, RequiredSha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("ResDB SQLite library hash does not match the pinned Windows x64 build.");
            }
            // Restricted dependency search; never change PATH or process-wide DLL search directories.
            module = LoadLibraryExW(LibraryPath, IntPtr.Zero, 0x00000100 | 0x00000800);
            if (module == IntPtr.Zero) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                var loadedPath = new StringBuilder(32768);
                if (GetModuleFileNameW(module, loadedPath, loadedPath.Capacity) == 0 ||
                    !string.Equals(Path.GetFullPath(loadedPath.ToString()), LibraryPath, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Loaded SQLite module path differs from the configured path.");
                Version = Utf8(Load<VersionText>("sqlite3_libversion")());
                SourceId = Utf8(Load<VersionText>("sqlite3_sourceid")());
                if (Version != RequiredVersion || SourceId != RequiredSourceId)
                    throw new InvalidDataException("Loaded SQLite build identity does not match the pinned release.");
                close = Load<Close>("sqlite3_close_v2");
                errorMessage = Load<ErrorMessage>("sqlite3_errmsg");
                prepare = Load<Prepare>("sqlite3_prepare_v2");
                step = Load<Step>("sqlite3_step");
                finalize = Load<FinalizeStatement>("sqlite3_finalize");
                bindCount = Load<BindCount>("sqlite3_bind_parameter_count");
                bindNull = Load<BindNull>("sqlite3_bind_null");
                bindText = Load<BindText>("sqlite3_bind_text");
                bindInteger = Load<BindInteger>("sqlite3_bind_int64");
                bindDouble = Load<BindDouble>("sqlite3_bind_double");
                bindBlob = Load<BindBlob>("sqlite3_bind_blob");
                columnCount = Load<ColumnCount>("sqlite3_column_count");
                columnName = Load<ColumnName>("sqlite3_column_name");
                columnType = Load<ColumnType>("sqlite3_column_type");
                columnInteger = Load<ColumnInteger>("sqlite3_column_int64");
                columnDouble = Load<ColumnDouble>("sqlite3_column_double");
                columnText = Load<ColumnText>("sqlite3_column_text");
                columnBlob = Load<ColumnText>("sqlite3_column_blob");
                columnBytes = Load<ColumnBytes>("sqlite3_column_bytes");
                changes = Load<Changes>("sqlite3_changes");
                Check(Load<Open>("sqlite3_open_v2")(Bytes(memory ? ":memory:" : Path.GetFullPath(databasePath)), out database,
                    (readOnly ? 1 : 6) | 0x10000, IntPtr.Zero));
                Check(Load<BusyTimeout>("sqlite3_busy_timeout")(database, 1000));
                Execute("PRAGMA foreign_keys = ON");
                Execute("PRAGMA temp_store = MEMORY");
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public int Execute(string sql, params object[] arguments)
        {
            IntPtr statement = PrepareStatement(sql, arguments);
            try { Check(step(statement), Done); return changes(database); }
            finally { finalize(statement); }
        }

        public T ExecuteScalar<T>(string sql, params object[] arguments)
        {
            IntPtr statement = PrepareStatement(sql, arguments);
            try
            {
                int status = step(statement);
                if (status == Done) return default(T);
                Check(status, Row);
                return (T)ConvertValue(ReadColumn(statement, 0), typeof(T));
            }
            finally { finalize(statement); }
        }

        public List<T> Query<T>(string sql, params object[] arguments) where T : new()
        {
            if (!typeof(T).IsClass) throw new NotSupportedException("ResDB result mapping requires a DTO class.");
            IntPtr statement = PrepareStatement(sql, arguments);
            try
            {
                int count = columnCount(statement);
                var properties = new PropertyInfo[count];
                for (int index = 0; index < count; index++)
                {
                    properties[index] = typeof(T).GetProperty(Utf8(columnName(statement, index)),
                        BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                    if (properties[index] == null || !properties[index].CanWrite)
                        throw new InvalidOperationException("No writable result property for SQLite column " + Utf8(columnName(statement, index)));
                }
                var rows = new List<T>();
                int status;
                while ((status = step(statement)) == Row)
                {
                    T value = new T();
                    for (int index = 0; index < count; index++)
                        properties[index].SetValue(value, ConvertValue(ReadColumn(statement, index), properties[index].PropertyType), null);
                    rows.Add(value);
                }
                Check(status, Done);
                return rows;
            }
            finally { finalize(statement); }
        }

        public void BeginTransaction() => Execute("BEGIN IMMEDIATE");
        public void Commit() => Execute("COMMIT");
        public void Rollback() => Execute("ROLLBACK");

        private IntPtr PrepareStatement(string sql, object[] arguments)
        {
            queryCancellation.ThrowIfCancellationRequested();
            if (disposed) throw new ObjectDisposedException(nameof(ResDbNativeSqliteConnection));
            if (string.IsNullOrWhiteSpace(sql) || sql.IndexOf('\0') >= 0)
                throw new ArgumentException("SQL must be a nonempty string without null characters.", nameof(sql));
            byte[] bytes = Bytes(sql);
            IntPtr memory = Marshal.AllocHGlobal(bytes.Length);
            IntPtr statement = IntPtr.Zero;
            try
            {
                Marshal.Copy(bytes, 0, memory, bytes.Length);
                Check(prepare(database, memory, bytes.Length, out statement, out IntPtr tail));
                if (statement == IntPtr.Zero || !string.IsNullOrWhiteSpace(Utf8(tail)))
                    throw new ArgumentException("Exactly one SQL statement is required.", nameof(sql));
                arguments = arguments ?? Array.Empty<object>();
                if (bindCount(statement) != arguments.Length) throw new ArgumentException("SQLite parameter count does not match.");
                for (int index = 0; index < arguments.Length; index++) Bind(statement, index + 1, arguments[index]);
                return statement;
            }
            catch
            {
                if (statement != IntPtr.Zero) finalize(statement);
                throw;
            }
            finally { Marshal.FreeHGlobal(memory); }
        }

        private void Bind(IntPtr statement, int index, object value)
        {
            int status;
            if (value == null || value is DBNull) status = bindNull(statement, index);
            else if (value is string text)
            {
                byte[] bytes = Bytes(text);
                status = bindText(statement, index, bytes, bytes.Length - 1, new IntPtr(-1));
            }
            else if (value is byte[] blob)
                status = bindBlob(statement, index, blob.Length == 0 ? new byte[1] : blob, blob.Length, new IntPtr(-1));
            else if (value is float || value is double || value is decimal)
                status = bindDouble(statement, index, Convert.ToDouble(value, CultureInfo.InvariantCulture));
            else if (value is bool || value is byte || value is sbyte || value is short || value is ushort ||
                value is int || value is uint || value is long || value.GetType().IsEnum)
                status = bindInteger(statement, index, Convert.ToInt64(value, CultureInfo.InvariantCulture));
            else throw new NotSupportedException("Unsupported SQLite parameter type: " + value.GetType().FullName);
            Check(status);
        }

        private object ReadColumn(IntPtr statement, int index)
        {
            switch (columnType(statement, index))
            {
                case 1: return columnInteger(statement, index);
                case 2: return columnDouble(statement, index);
                case 3: return Utf8(columnText(statement, index), columnBytes(statement, index));
                case 4:
                    IntPtr pointer = columnBlob(statement, index);
                    var blob = new byte[columnBytes(statement, index)];
                    if (blob.Length > 0) Marshal.Copy(pointer, blob, 0, blob.Length);
                    return blob;
                case 5: return null;
                default: throw new InvalidDataException("Unsupported SQLite column type.");
            }
        }

        private static object ConvertValue(object value, Type target)
        {
            if (value == null) return target.IsValueType && Nullable.GetUnderlyingType(target) == null ? Activator.CreateInstance(target) : null;
            target = Nullable.GetUnderlyingType(target) ?? target;
            if (target.IsInstanceOfType(value)) return value;
            if (target.IsEnum) return Enum.ToObject(target, value);
            return Convert.ChangeType(value, target, CultureInfo.InvariantCulture);
        }

        private void Check(int status, int expected = 0)
        {
            queryCancellation.ThrowIfCancellationRequested();
            if (status != expected) throw new InvalidOperationException("ResDB SQLite error " + status + ": " +
                (database == IntPtr.Zero || errorMessage == null ? "native operation failed" : Utf8(errorMessage(database))));
        }

        private T Load<T>(string name) where T : class
        {
            IntPtr symbol = GetProcAddress(module, name);
            if (symbol == IntPtr.Zero) throw new EntryPointNotFoundException(name);
            return Marshal.GetDelegateForFunctionPointer(symbol, typeof(T)) as T;
        }

        private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text + "\0");
        private static string Utf8(IntPtr pointer, int length = -1)
        {
            if (pointer == IntPtr.Zero) return string.Empty;
            if (length < 0) { length = 0; while (Marshal.ReadByte(pointer, length) != 0) length++; }
            var bytes = new byte[length];
            if (length > 0) Marshal.Copy(pointer, bytes, 0, length);
            return Encoding.UTF8.GetString(bytes);
        }

        public void Dispose() { Release(); GC.SuppressFinalize(this); }
        ~ResDbNativeSqliteConnection() { Release(); }

        private void Release()
        {
            if (disposed) return;
            disposed = true;
            if (database != IntPtr.Zero)
            {
                // Never unload executable code if SQLite could not close a still-live database handle.
                if (close == null || close(database) != 0) return;
                database = IntPtr.Zero;
                progressCallback = null;
            }
            if (module != IntPtr.Zero) { FreeLibrary(module); module = IntPtr.Zero; }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibraryExW(string path, IntPtr file, uint flags);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetModuleFileNameW(IntPtr module, StringBuilder path, int size);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, ExactSpelling = true)]
        private static extern IntPtr GetProcAddress(IntPtr module, string name);
        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FreeLibrary(IntPtr module);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr VersionText();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Open(byte[] filename, out IntPtr db, int flags, IntPtr vfs);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Close(IntPtr db);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr ErrorMessage(IntPtr db);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Prepare(IntPtr db, IntPtr sql, int size, out IntPtr statement, out IntPtr tail);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Step(IntPtr statement);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int FinalizeStatement(IntPtr statement);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int BindCount(IntPtr statement);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int BindNull(IntPtr statement, int index);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int BindText(IntPtr statement, int index, byte[] value, int size, IntPtr destructor);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int BindInteger(IntPtr statement, int index, long value);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int BindDouble(IntPtr statement, int index, double value);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int BindBlob(IntPtr statement, int index, byte[] value, int size, IntPtr destructor);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int ColumnCount(IntPtr statement);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr ColumnName(IntPtr statement, int index);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int ColumnType(IntPtr statement, int index);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate long ColumnInteger(IntPtr statement, int index);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate double ColumnDouble(IntPtr statement, int index);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr ColumnText(IntPtr statement, int index);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int ColumnBytes(IntPtr statement, int index);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Changes(IntPtr db);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int BusyTimeout(IntPtr db, int milliseconds);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int ProgressCallback(IntPtr context);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void ProgressHandler(IntPtr db, int instructions, ProgressCallback callback, IntPtr context);
    }
}
