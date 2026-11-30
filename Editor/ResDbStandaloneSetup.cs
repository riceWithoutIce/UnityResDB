using System;
using System.IO;

namespace RiceWithoutIce.ResDb
{
    /// <summary>Validates a standalone installation and opens its index without publishing, migrating or scanning.</summary>
    public sealed class ResDbStandaloneSetup : IDisposable
    {
        public ResDbPaths Paths { get; }
        public string SqliteLibrary { get; }
        public ResDbStore Store { get; }

        public ResDbStandaloneSetup(ResDbPaths paths, string sqliteLibrary = null)
        {
            Paths = paths ?? throw new ArgumentNullException(nameof(paths));
            SqliteLibrary = sqliteLibrary ?? Path.Combine(paths.InstallRoot, "Editor", "Plugins", "Windows", "x64",
                ResDbNativeSqliteConnection.RequiredFileName);
            if (!File.Exists(paths.ScannerExecutable))
                throw new FileNotFoundException("ResDB standalone scanner is missing. Install the matching runtime.", paths.ScannerExecutable);
            if (!File.Exists(SqliteLibrary))
                throw new FileNotFoundException("ResDB pinned SQLite is missing. Host SQLite will not be used as a fallback.", SqliteLibrary);
            using (var probe = new ResDbNativeSqliteConnection(SqliteLibrary, ":memory:", false))
            {
                if (probe.ExecuteScalar<int>("SELECT 1") != 1) throw new InvalidDataException("SQLite initialization probe failed.");
            }
            string database = ResolveDatabase(paths.IndexDirectory);
            Store = new ResDbStore(database, (path, readOnly) =>
            {
                if (!readOnly) Directory.CreateDirectory(Path.GetDirectoryName(path));
                return new ResDbNativeSqliteConnection(SqliteLibrary, path, readOnly);
            });
            try { Store.ReadInfo(); }
            catch { Store.Dispose(); throw; }
        }

        private static string ResolveDatabase(string directory)
        {
            string pointer = Path.Combine(directory, "active-index.txt");
            if (!File.Exists(pointer)) return Path.Combine(directory, "resdb.sqlite");
            var info = new FileInfo(pointer);
            if (info.Length > 4096) throw new InvalidDataException("ResDB active-index pointer is too large.");
            string name = File.ReadAllText(pointer).Trim();
            if (string.IsNullOrEmpty(name) || name != Path.GetFileName(name) || name.IndexOfAny(new[] { '/', '\\', ':' }) >= 0 ||
                !name.EndsWith(".sqlite", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("ResDB active-index pointer must name a local SQLite file.");
            string database = Path.Combine(directory, name);
            if (!File.Exists(database)) throw new FileNotFoundException("ResDB published index referenced by active-index.txt is missing.", database);
            return database;
        }

        public void Dispose() => Store?.Dispose();
    }
}
