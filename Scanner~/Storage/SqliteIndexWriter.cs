using System.Runtime.InteropServices;

namespace RiceWithoutIce.ResDb.Scanner;

internal sealed class SqliteIndexWriter : IDisposable
{
    private const int SchemaVersion = 2;
    private const int Row = 100;
    private const int Done = 101;
    private readonly IntPtr library;
    private IntPtr database;
    private readonly Close close;
    private readonly ErrorMessage errorMessage;
    private readonly Prepare prepare;
    private readonly Step step;
    private readonly Reset reset;
    private readonly FinalizeStatement finalize;
    private readonly BindText bindText;
    private readonly BindInteger bindInteger;
    private readonly ColumnText columnText;

    public SqliteIndexWriter(string libraryPath, string databasePath)
    {
        library = NativeLibrary.Load(libraryPath);
        try
        {
            close = Load<Close>("sqlite3_close");
            errorMessage = Load<ErrorMessage>("sqlite3_errmsg");
            prepare = Load<Prepare>("sqlite3_prepare_v2");
            step = Load<Step>("sqlite3_step");
            reset = Load<Reset>("sqlite3_reset");
            finalize = Load<FinalizeStatement>("sqlite3_finalize");
            bindText = Load<BindText>("sqlite3_bind_text");
            bindInteger = Load<BindInteger>("sqlite3_bind_int64");
            columnText = Load<ColumnText>("sqlite3_column_text");
            Check(Load<Open>("sqlite3_open_v2")(databasePath, out database, 6, IntPtr.Zero));
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public void Write(string scope, IReadOnlyList<AssetRecord> assets, IReadOnlyList<DependencyRecord> dependencies, IReadOnlyList<DependencyRecord> unresolved, Action checkCancellation, Action<string, int, int> reportProgress)
    {
        int total = assets.Count + dependencies.Count + unresolved.Count;
        int written = 0;
        reportProgress(string.Empty, written, total);
        Execute("PRAGMA foreign_keys = ON");
        Execute("PRAGMA temp_store = MEMORY");
        Execute("BEGIN IMMEDIATE");
        Execute("CREATE TABLE assets (guid TEXT NOT NULL PRIMARY KEY, path TEXT NOT NULL UNIQUE, name TEXT NOT NULL, type TEXT NOT NULL, in_scope INTEGER NOT NULL, read_only INTEGER NOT NULL)");
        Execute("CREATE TABLE dependencies (source_guid TEXT NOT NULL, target_guid TEXT NOT NULL, file_id INTEGER NOT NULL, type INTEGER NOT NULL, line_number INTEGER NOT NULL, PRIMARY KEY(source_guid, target_guid), FOREIGN KEY(source_guid) REFERENCES assets(guid) ON DELETE CASCADE, FOREIGN KEY(target_guid) REFERENCES assets(guid) ON DELETE CASCADE)");
        Execute("CREATE TABLE index_info (id INTEGER NOT NULL PRIMARY KEY, schema_version INTEGER NOT NULL, scope TEXT NOT NULL, updated_utc TEXT NOT NULL)");
        Execute("CREATE TABLE scan_policy (id INTEGER NOT NULL PRIMARY KEY CHECK (id = 1), version INTEGER NOT NULL)");
        using (Statement insert = NewStatement("INSERT INTO scan_policy VALUES(1, ?1)"))
        {
            insert.Integer(1, PolicyVersion);
            insert.Execute();
        }
        Execute("CREATE INDEX idx_assets_name ON assets(name)");
        Execute("CREATE INDEX idx_dependencies_target ON dependencies(target_guid, source_guid)");
        Execute("CREATE TABLE unresolved_dependencies (source_guid TEXT NOT NULL, target_guid TEXT NOT NULL, file_id INTEGER NOT NULL, type INTEGER NOT NULL, line_number INTEGER NOT NULL, PRIMARY KEY(source_guid, target_guid), FOREIGN KEY(source_guid) REFERENCES assets(guid) ON DELETE CASCADE)");
        Execute("CREATE INDEX idx_unresolved_dependencies_target ON unresolved_dependencies(target_guid, source_guid)");

        using (Statement insert = NewStatement("INSERT INTO assets VALUES(?1, ?2, ?3, ?4, ?5, ?6)"))
        {
            foreach (AssetRecord asset in assets)
            {
                checkCancellation();
                insert.Text(1, asset.Guid);
                insert.Text(2, asset.Path);
                insert.Text(3, asset.Name);
                insert.Text(4, asset.Type);
                insert.Integer(5, asset.InScope ? 1 : 0);
                insert.Integer(6, asset.ReadOnly ? 1 : 0);
                insert.Execute();
                written++;
                if (written % 512 == 0)
                {
                    reportProgress(asset.Path, written, total);
                }
            }
        }

        void WriteEdges(string table, IReadOnlyList<DependencyRecord> edges)
        {
            using Statement insert = NewStatement("INSERT INTO " + table + " VALUES(?1, ?2, ?3, ?4, ?5)");
            foreach (DependencyRecord edge in edges)
            {
                checkCancellation();
                InsertEdge(insert, edge);
                written++;
                if (written % 512 == 0)
                {
                    reportProgress(string.Empty, written, total);
                }
            }
        }
        WriteEdges("dependencies", dependencies);
        WriteEdges("unresolved_dependencies", unresolved);

        using (Statement insert = NewStatement("INSERT INTO index_info VALUES(1, ?1, ?2, ?3)"))
        {
            insert.Integer(1, SchemaVersion);
            insert.Text(2, scope);
            insert.Text(3, DateTime.UtcNow.ToString("O"));
            insert.Execute();
        }

        checkCancellation();
        Execute("COMMIT");
        reportProgress(string.Empty, written, total);
    }

    public void Verify()
    {
        using Statement check = NewStatement("PRAGMA quick_check");
        if (check.Next() != Row || check.GetText(0) != "ok" || check.Next() != Done)
        {
            throw new InvalidDataException("SQLite quick_check failed.");
        }

        using Statement foreignKeys = NewStatement("PRAGMA foreign_key_check");
        if (foreignKeys.Next() != Done)
        {
            throw new InvalidDataException("SQLite foreign_key_check failed.");
        }
    }

    public void RequireBaseline(string scope)
    {
        try
        {
            using Statement info = NewStatement("SELECT scope FROM index_info WHERE id=1 AND schema_version=?1");
            info.Integer(1, SchemaVersion);
            if (info.Next() != Row || info.GetText(0) != scope)
            {
                throw new RequiresRebuildException("The committed index uses a different scanner schema or scope.");
            }

            // Older editor-written indices may have the same version without the scanner columns.
            using Statement assets = NewStatement("SELECT read_only FROM assets LIMIT 0");
            using Statement edges = NewStatement("SELECT file_id, type, line_number FROM dependencies LIMIT 0");
        }
        catch (InvalidDataException exception)
        {
            throw new RequiresRebuildException("The committed index cannot be updated by this scanner. " + exception.Message);
        }

        if (!HasCurrentScanPolicy())
        {
            throw new RequiresRebuildException("Rebuild the committed index once to apply the current collection and YAML scanning rules.");
        }
    }

    private const int PolicyVersion = ResDbAssetPolicy.Version;

    private bool HasCurrentScanPolicy()
    {
        using (Statement table = NewStatement("SELECT 1 FROM sqlite_master WHERE type='table' AND name='scan_policy'"))
        {
            if (table.Next() != Row)
            {
                return false;
            }
        }
        using Statement policy = NewStatement("SELECT 1 FROM scan_policy WHERE id=1 AND version=?1");
        policy.Integer(1, PolicyVersion);
        return policy.Next() == Row;
    }

    public AssetRecord? FindAssetByPath(string path)
    {
        AssetRecord? exact = FindAsset("path", path);
        if (exact != null)
        {
            return exact;
        }

        return FindAsset("path COLLATE NOCASE", path);
    }

    public AssetRecord? FindAssetByGuid(string guid) => FindAsset("guid", guid);

    private AssetRecord? FindAsset(string key, string value)
    {
        using Statement query = NewStatement("SELECT guid, path, name, type, in_scope, read_only FROM assets WHERE " + key + "=?1");
        query.Text(1, value);
        int status = query.Next();
        if (status == Done)
        {
            return null;
        }

        Check(status, Row);
        AssetRecord asset = new(query.GetText(0)!, query.GetText(1)!, query.GetText(2)!, query.GetText(3)!, query.GetText(4) == "1", query.GetText(5) == "1");
        if (query.Next() != Done)
        {
            throw new RequiresRebuildException("The committed index contains an ambiguous resource key: " + value);
        }

        return asset;
    }

    public bool HasUnresolvedDependencies()
    {
        using Statement query = NewStatement("SELECT 1 FROM sqlite_master WHERE type='table' AND name='unresolved_dependencies'");
        int status = query.Next();
        if (status == Row)
        {
            return true;
        }

        Check(status, Done);
        return false;
    }

    public (int Assets, int Dependencies) ApplyIncremental(IReadOnlyList<AssetRecord> sources, IReadOnlyList<AssetRecord> newAssets,
        IReadOnlyList<AssetRecord> deletedAssets, IReadOnlyList<DependencyRecord> edges, IReadOnlyList<DependencyRecord> unresolved,
        bool hasUnresolvedTable, Action checkCancellation, Action<string, string, string> reportUnresolved)
    {
        Execute("PRAGMA foreign_keys = ON");
        Execute("BEGIN IMMEDIATE");

        using (Statement upsert = NewStatement("INSERT INTO assets VALUES(?1, ?2, ?3, ?4, ?5, ?6) ON CONFLICT(guid) DO UPDATE SET path=excluded.path,name=excluded.name,type=excluded.type"))
        {
            foreach (AssetRecord asset in sources)
            {
                checkCancellation();
                upsert.Text(1, asset.Guid);
                upsert.Text(2, asset.Path);
                upsert.Text(3, asset.Name);
                upsert.Text(4, asset.Type);
                upsert.Integer(5, asset.InScope ? 1 : 0);
                upsert.Integer(6, asset.ReadOnly ? 1 : 0);
                upsert.Execute();
            }
        }

        foreach (AssetRecord source in sources.Concat(deletedAssets))
        {
            checkCancellation();
            ExecuteForGuid("DELETE FROM dependencies WHERE source_guid=?1", source.Guid);
            if (hasUnresolvedTable)
            {
                ExecuteForGuid("DELETE FROM unresolved_dependencies WHERE source_guid=?1", source.Guid);
            }
        }

        if (hasUnresolvedTable)
        {
            foreach (AssetRecord deleted in deletedAssets)
            {
                checkCancellation();
                using (Statement incoming = NewStatement("SELECT assets.path, dependencies.line_number FROM dependencies JOIN assets ON assets.guid=dependencies.source_guid WHERE target_guid=?1 ORDER BY source_guid"))
                {
                    incoming.Text(1, deleted.Guid);
                    int status;
                    while ((status = incoming.Next()) == Row)
                    {
                        checkCancellation();
                        reportUnresolved(incoming.GetText(0)!, deleted.Guid, incoming.GetText(1)!);
                    }

                    Check(status, Done);
                }

                ExecuteForGuid("INSERT INTO unresolved_dependencies SELECT * FROM dependencies WHERE target_guid=?1", deleted.Guid);
                ExecuteForGuid("DELETE FROM assets WHERE guid=?1", deleted.Guid);
            }

            foreach (AssetRecord added in newAssets)
            {
                checkCancellation();
                ExecuteForGuid("INSERT INTO dependencies SELECT * FROM unresolved_dependencies WHERE target_guid=?1", added.Guid);
                ExecuteForGuid("DELETE FROM unresolved_dependencies WHERE target_guid=?1", added.Guid);
            }

            using Statement insert = NewStatement("INSERT INTO unresolved_dependencies VALUES(?1, ?2, ?3, ?4, ?5)");
            foreach (DependencyRecord edge in unresolved)
            {
                checkCancellation();
                InsertEdge(insert, edge);
            }
        }

        using (Statement insert = NewStatement("INSERT INTO dependencies VALUES(?1, ?2, ?3, ?4, ?5)"))
        {
            foreach (DependencyRecord edge in edges)
            {
                checkCancellation();
                InsertEdge(insert, edge);
            }
        }

        Execute("DELETE FROM assets WHERE in_scope=0 AND NOT EXISTS (SELECT 1 FROM dependencies WHERE target_guid=assets.guid)");
        using (Statement updateInfo = NewStatement("UPDATE index_info SET updated_utc=?1 WHERE id=1"))
        {
            updateInfo.Text(1, DateTime.UtcNow.ToString("O"));
            updateInfo.Execute();
        }

        checkCancellation();
        Execute("COMMIT");

        using Statement counts = NewStatement("SELECT (SELECT COUNT(*) FROM assets WHERE in_scope=1), (SELECT COUNT(*) FROM dependencies)");
        Check(counts.Next(), Row);
        return (int.Parse(counts.GetText(0)!), int.Parse(counts.GetText(1)!));
    }

    private static void InsertEdge(Statement insert, DependencyRecord edge)
    {
        insert.Text(1, edge.SourceGuid);
        insert.Text(2, edge.TargetGuid);
        insert.Integer(3, edge.FileId);
        insert.Integer(4, edge.Type);
        insert.Integer(5, edge.LineNumber);
        insert.Execute();
    }

    private void ExecuteForGuid(string sql, string guid)
    {
        using Statement statement = NewStatement(sql);
        statement.Text(1, guid);
        statement.Execute();
    }

    private void Execute(string sql)
    {
        using Statement statement = NewStatement(sql);
        statement.Execute();
    }

    private Statement NewStatement(string sql)
    {
        Check(prepare(database, sql, -1, out IntPtr statement, IntPtr.Zero));
        return new Statement(this, statement);
    }

    private T Load<T>(string name) where T : Delegate => Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(library, name));

    private void Check(int status, int expected = 0)
    {
        if (status != expected)
        {
            string? message = database == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(errorMessage(database));
            throw new InvalidDataException("SQLite error " + status + " " + message);
        }
    }

    public void Dispose()
    {
        if (database != IntPtr.Zero)
        {
            close(database);
            database = IntPtr.Zero;
        }

        NativeLibrary.Free(library);
    }

    private sealed class Statement(SqliteIndexWriter owner, IntPtr handle) : IDisposable
    {
        public void Text(int index, string value) => owner.Check(owner.bindText(handle, index, value, -1, new IntPtr(-1)));
        public void Integer(int index, long value) => owner.Check(owner.bindInteger(handle, index, value));
        public string? GetText(int index) => Marshal.PtrToStringUTF8(owner.columnText(handle, index));
        public int Next() => owner.step(handle);

        public void Execute()
        {
            owner.Check(Next(), Done);
            owner.Check(owner.reset(handle));
        }

        public void Dispose() => owner.finalize(handle);
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Open([MarshalAs(UnmanagedType.LPUTF8Str)] string filename, out IntPtr database, int flags, IntPtr vfs);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Close(IntPtr database);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr ErrorMessage(IntPtr database);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Prepare(IntPtr database, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, int byteCount, out IntPtr statement, IntPtr tail);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Step(IntPtr statement);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Reset(IntPtr statement);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int FinalizeStatement(IntPtr statement);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int BindText(IntPtr statement, int index, [MarshalAs(UnmanagedType.LPUTF8Str)] string value, int byteCount, IntPtr destructor);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int BindInteger(IntPtr statement, int index, long value);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate IntPtr ColumnText(IntPtr statement, int index);
}
