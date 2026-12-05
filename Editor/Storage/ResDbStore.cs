using System;
using System.Collections.Generic;
using System.Globalization;

namespace RiceWithoutIce.ResDb
{
    /// <summary>
    /// ResDB 所需的最小 SQLite 连接能力。
    /// </summary>
    public interface IResDbSqliteConnection : IDisposable
    {
        int Execute(string sql, params object[] arguments);
        T ExecuteScalar<T>(string sql, params object[] arguments);
        List<T> Query<T>(string sql, params object[] arguments) where T : new();
        void BeginTransaction();
        void Commit();
        void Rollback();
    }

    /// <summary>
    /// SQLite 持久索引的事务存储。
    /// </summary>
    public sealed class ResDbStore : IDisposable
    {
        internal const int ScannerSchemaVersion = 2;
        private const int ScanPolicyVersion = ResDbAssetPolicy.Version;
        private const int LegacySchemaVersion = 1;
        private const string RelationCountColumns =
            ", (SELECT COUNT(*) FROM dependencies d WHERE d.source_guid = assets.guid) AS DirectDependencyCount" +
            ", (SELECT COUNT(*) FROM dependencies d WHERE d.target_guid = assets.guid) AS ReferencedByCount";
        private string databasePath;
        private readonly Func<string, bool, IResDbSqliteConnection> openConnection;
        private IResDbSqliteConnection connection;
        private bool schemaReady;
        private bool connectionReadOnly;

        /// <summary>
        /// 当前存储对应的持久数据库路径。
        /// </summary>
        public string DatabasePath => databasePath;

        /// <summary>A request owns this read-only connection and deferred read transaction.</summary>
        internal static ResDbStore OpenReadSnapshot(string path, Func<string, bool, IResDbSqliteConnection> open)
        {
            if (!System.IO.File.Exists(path)) return null;
            var snapshot = new ResDbStore(path, open);
            try
            {
                snapshot.connection = open(path, true);
                snapshot.connectionReadOnly = true;
                snapshot.connection.Execute("PRAGMA query_only = ON");
                snapshot.connection.Execute("BEGIN");
                return snapshot;
            }
            catch { snapshot.Dispose(); throw; }
        }

        // Missing references are stored separately from resolved edges. Never invent asset rows.
        internal int ReadUnresolvedCount(string guid, bool incoming)
        {
            if (!EnsureSchema(true)) return 0;
            if (connection.ExecuteScalar<int>("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'unresolved_dependencies'") == 0)
                throw new System.IO.InvalidDataException("The index has no unresolved-reference table.");
            return connection.ExecuteScalar<int>("SELECT COUNT(*) FROM unresolved_dependencies WHERE " +
                (incoming ? "target_guid" : "source_guid") + " = ?", guid);
        }

        internal void SwitchDatabase(string path)
        {
            Dispose();
            databasePath = path;
        }

        internal void ValidateCandidate(string path, string expectedScope)
        {
            using (IResDbSqliteConnection candidate = openConnection(path, true))
            {
                int schemaVersion = candidate.ExecuteScalar<int>("SELECT schema_version FROM index_info WHERE id = 1");
                string actualScope = candidate.ExecuteScalar<string>("SELECT scope FROM index_info WHERE id = 1");
                if (schemaVersion != ScannerSchemaVersion || !string.Equals(actualScope, expectedScope, StringComparison.Ordinal))
                {
                    throw new System.IO.InvalidDataException("Scanner index schema or scope did not match the current configuration.");
                }
                if (!HasCurrentScanPolicy(candidate))
                {
                    throw new System.IO.InvalidDataException("Scanner index uses an older resource policy. Update the scanner and rebuild.");
                }
            }
        }

        internal bool HasCurrentScanPolicy() => EnsureSchema(true) && HasCurrentScanPolicy(connection);

        private static bool HasCurrentScanPolicy(IResDbSqliteConnection database)
        {
            return database.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'scan_policy'") == 1
                && database.ExecuteScalar<int>("SELECT version FROM scan_policy WHERE id = 1") == ScanPolicyVersion;
        }

        /// <summary>
        /// 初始化索引存储。
        /// </summary>
        /// <param name="databasePath">数据库文件路径。</param>
        /// <param name="open">打开连接的工厂，第二个参数表示只读。</param>
        public ResDbStore(string databasePath, Func<string, bool, IResDbSqliteConnection> open)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
            {
                throw new ArgumentException("Database path is required.", nameof(databasePath));
            }

            if (open == null)
            {
                throw new ArgumentNullException(nameof(open));
            }

            this.databasePath = databasePath;
            openConnection = open;
        }

        /// <summary>
        /// 读取当前已提交的索引摘要。
        /// </summary>
        /// <returns>索引摘要，没有已提交索引时返回 null。</returns>
        public ResDbIndexInfo ReadInfo()
        {
            if (!EnsureSchema(true))
            {
                return null;
            }
            List<IndexInfoRow> rows = connection.Query<IndexInfoRow>(
                "SELECT schema_version AS SchemaVersion, scope AS Scope, updated_utc AS UpdatedUtc, " +
                "(SELECT COUNT(*) FROM assets WHERE in_scope = 1) AS AssetCount, " +
                "(SELECT COUNT(*) FROM dependencies) AS DependencyCount " +
                "FROM index_info WHERE id = 1");
            if (rows.Count == 0)
            {
                return null;
            }

            IndexInfoRow row = rows[0];
            return new ResDbIndexInfo
            {
                SchemaVersion = row.SchemaVersion,
                Scope = row.Scope,
                UpdatedUtc = row.UpdatedUtc,
                AssetCount = row.AssetCount,
                DependencyCount = row.DependencyCount
            };
        }

        /// <summary>
        /// 按精确工程相对路径读取资源。
        /// </summary>
        /// <param name="path">工程相对路径。</param>
        /// <returns>匹配资源，没有匹配时返回 null。</returns>
        public ResDbAsset FindByPath(string path)
        {
            if (!EnsureSchema(true))
            {
                return null;
            }
            List<AssetRow> rows = connection.Query<AssetRow>(
                "SELECT guid AS Guid, path AS Path, name AS Name, type AS Type, in_scope AS InScope " +
                "FROM assets WHERE path = ? LIMIT 1", NormalizePath(path));
            return rows.Count == 0 ? null : ToAsset(rows[0]);
        }

        /// <summary>
        /// 按 GUID 读取资源，用于关系导航恢复当前资源详情。
        /// </summary>
        /// <param name="guid">资源 GUID。</param>
        /// <returns>匹配资源，没有匹配时返回 null。</returns>
        public ResDbAsset FindByGuid(string guid)
        {
            if (!EnsureSchema(true) || string.IsNullOrWhiteSpace(guid))
            {
                return null;
            }

            List<AssetRow> rows = connection.Query<AssetRow>(
                "SELECT guid AS Guid, path AS Path, name AS Name, type AS Type, in_scope AS InScope " +
                "FROM assets WHERE guid = ? LIMIT 1", guid);
            return rows.Count == 0 ? null : ToAsset(rows[0]);
        }

        internal IReadOnlyList<ResDbAsset> GetProjectListCounts(IReadOnlyList<string> guids)
        {
            if (guids.Count == 0 || !EnsureSchema(true))
                return Array.Empty<ResDbAsset>();

            var parameters = new string[guids.Count];
            var arguments = new object[guids.Count];
            for (int i = 0; i < guids.Count; i++)
            {
                parameters[i] = "?";
                arguments[i] = guids[i];
            }

            return ToAssets(connection.Query<AssetRow>(
                "SELECT guid AS Guid, path AS Path, name AS Name, type AS Type, in_scope AS InScope" +
                RelationCountColumns + " FROM assets WHERE guid IN (" + string.Join(", ", parameters) + ")", arguments));
        }

        /// <summary>
        /// 读取路径及其所有子路径，用于移动和删除前的缓存定位。
        /// </summary>
        /// <param name="path">文件或目录工程相对路径。</param>
        /// <returns>匹配的资源列表。</returns>
        public IReadOnlyList<ResDbAsset> FindAtOrBelow(string path)
        {
            if (!EnsureSchema(true))
            {
                return new List<ResDbAsset>();
            }
            string normalizedPath = NormalizePath(path);
            string prefix = normalizedPath.EndsWith("/", StringComparison.Ordinal)
                ? normalizedPath
                : normalizedPath + "/";
            List<AssetRow> rows = connection.Query<AssetRow>(
                "SELECT guid AS Guid, path AS Path, name AS Name, type AS Type, in_scope AS InScope " +
                "FROM assets WHERE path = ? OR path LIKE ? ESCAPE '\\' ORDER BY path, guid",
                normalizedPath,
                EscapeLike(prefix) + "%");
            return ToAssets(rows);
        }

        /// <summary>
        /// 搜索已提交资源。
        /// </summary>
        /// <param name="text">名称或路径包含文本。</param>
        /// <param name="type">资源类型包含文本。</param>
        /// <param name="offset">分页起点。</param>
        /// <param name="limit">分页大小。</param>
        /// <param name="total">匹配总数。</param>
        /// <returns>当前页结果。</returns>
        public IReadOnlyList<ResDbAsset> Search(string text, string type, int offset, int limit, out int total)
        {
            return SearchCore(text, type, false, offset, limit, out total);
        }

        public IReadOnlyList<ResDbAsset> SearchExactType(string text, string type, int offset, int limit, out int total)
        {
            return SearchCore(text, type, true, offset, limit, out total);
        }

        /// <summary>Searches an exact extension set before paging; null matches all, an empty set matches none.</summary>
        public IReadOnlyList<ResDbAsset> SearchTypes(string text, IReadOnlyList<string> types, int offset, int limit, out int total)
        {
            return SearchCore(text, null, true, offset, limit, out total, types);
        }

        /// <summary>Reads relationship counts and sorts all matches in SQLite before paging.</summary>
        public IReadOnlyList<ResDbAsset> SearchWithCounts(string text, IReadOnlyList<string> types,
            ResDbSearchSort sort, bool descending, int offset, int limit, out int total)
        {
            return SearchCore(text, null, true, offset, limit, out total, types, true, sort, descending);
        }

        public IReadOnlyList<string> GetAssetTypes()
        {
            if (!EnsureSchema(true)) return Array.Empty<string>();
            List<TypeRow> rows = connection.Query<TypeRow>(
                "SELECT DISTINCT type AS Type FROM assets WHERE type IS NOT NULL AND type <> '' ORDER BY type COLLATE NOCASE");
            List<string> types = new List<string>(rows.Count);
            foreach (TypeRow row in rows) types.Add(row.Type);
            return types;
        }

        private IReadOnlyList<ResDbAsset> SearchCore(string text, string type, bool exactType, int offset, int limit, out int total,
            IReadOnlyList<string> types = null, bool includeCounts = false,
            ResDbSearchSort sort = ResDbSearchSort.Name, bool descending = false)
        {
            if (!EnsureSchema(true))
            {
                total = 0;
                return new List<ResDbAsset>();
            }
            offset = Math.Max(0, offset);
            limit = Math.Max(1, limit);
            string textPattern = "%" + (text ?? string.Empty) + "%";
            bool matchExact = exactType && !string.IsNullOrEmpty(type);
            string typePattern = matchExact ? type : "%" + (type ?? string.Empty) + "%";
            var arguments = new List<object> { textPattern, textPattern };
            string predicate = BuildTypePredicate("type", types, typePattern, matchExact, arguments);
            string where = "(lower(path) LIKE lower(?) OR lower(name) LIKE lower(?)) AND " + predicate;
            total = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM assets WHERE " + where, arguments.ToArray());
            arguments.Add(limit);
            arguments.Add(offset);
            string columns = includeCounts ? RelationCountColumns : string.Empty;
            string order = "path, guid";
            if (includeCounts)
            {
                string key;
                switch (sort)
                {
                    case ResDbSearchSort.Name: key = "name COLLATE NOCASE"; break;
                    case ResDbSearchSort.Type: key = "type COLLATE NOCASE"; break;
                    case ResDbSearchSort.DirectDependencies: key = "DirectDependencyCount"; break;
                    case ResDbSearchSort.ReferencedBy: key = "ReferencedByCount"; break;
                    default: throw new ArgumentOutOfRangeException(nameof(sort));
                }
                order = key + (descending ? " DESC" : " ASC") + ", path, guid";
            }
            List<AssetRow> rows = connection.Query<AssetRow>(
                "SELECT guid AS Guid, path AS Path, name AS Name, type AS Type, in_scope AS InScope" + columns +
                " FROM assets WHERE " + where + " ORDER BY " + order + " LIMIT ? OFFSET ?",
                arguments.ToArray());
            return ToAssets(rows);
        }

        private static string BuildTypePredicate(string column, IReadOnlyList<string> types, string pattern,
            bool exact, List<object> arguments)
        {
            if (types == null)
            {
                arguments.Add(pattern);
                return "lower(" + column + ") " + (exact ? "= lower(?)" : "LIKE lower(?)");
            }
            if (types.Count == 0) return "1 = 0";
            var placeholders = new string[types.Count];
            for (int index = 0; index < types.Count; index++)
            {
                placeholders[index] = "?";
                arguments.Add((types[index] ?? string.Empty).ToLowerInvariant());
            }
            return "lower(" + column + ") IN (" + string.Join(",", placeholders) + ")";
        }

        /// <summary>
        /// 查询直接依赖或直接引用者。
        /// </summary>
        /// <param name="guid">目标资源 GUID。</param>
        /// <param name="incoming">为 true 时查询引用者。</param>
        /// <param name="offset">分页起点。</param>
        /// <param name="limit">分页大小。</param>
        /// <param name="total">匹配总数。</param>
        /// <returns>当前页结果。</returns>
        public IReadOnlyList<ResDbAsset> GetRelated(string guid, bool incoming, int offset, int limit, out int total)
        {
            return GetRelated(guid, incoming, null, null, offset, limit, out total);
        }

        /// <summary>
        /// 按关系方向及资源信息筛选直接依赖或直接引用者。
        /// </summary>
        /// <param name="guid">目标资源 GUID。</param>
        /// <param name="incoming">为 true 时查询引用者。</param>
        /// <param name="text">资源名称或路径筛选文本。</param>
        /// <param name="type">资源类型筛选文本。</param>
        /// <param name="offset">分页起点。</param>
        /// <param name="limit">分页大小。</param>
        /// <param name="total">筛选后的匹配总数。</param>
        /// <returns>当前筛选页结果。</returns>
        public IReadOnlyList<ResDbAsset> GetRelated(
            string guid,
            bool incoming,
            string text,
            string type,
            int offset,
            int limit,
            out int total)
        {
            return GetRelatedCore(guid, incoming, text, type, false, offset, limit, out total);
        }

        public IReadOnlyList<ResDbAsset> GetRelatedExactType(
            string guid, bool incoming, string text, string type, int offset, int limit, out int total)
        {
            return GetRelatedCore(guid, incoming, text, type, true, offset, limit, out total);
        }

        /// <summary>Filters the entire relation set by exact extensions before counting and paging.</summary>
        public IReadOnlyList<ResDbAsset> GetRelatedTypes(
            string guid, bool incoming, string text, IReadOnlyList<string> types, int offset, int limit, out int total)
        {
            return GetRelatedCore(guid, incoming, text, null, true, offset, limit, out total, types);
        }

        private IReadOnlyList<ResDbAsset> GetRelatedCore(
            string guid, bool incoming, string text, string type, bool exactType, int offset, int limit, out int total,
            IReadOnlyList<string> types = null)
        {
            if (!EnsureSchema(true))
            {
                total = 0;
                return new List<ResDbAsset>();
            }
            if (string.IsNullOrWhiteSpace(guid))
            {
                total = 0;
                return new List<ResDbAsset>();
            }

            offset = Math.Max(0, offset);
            limit = Math.Max(1, limit);
            string keyColumn = incoming ? "target_guid" : "source_guid";
            string resultColumn = incoming ? "source_guid" : "target_guid";
            // 关系筛选仅在用户实际输入条件时启用，空条件继续沿用旧关系查询路径。
            bool hasTextFilter = !string.IsNullOrWhiteSpace(text);
            bool hasTypeFilter = types != null || !string.IsNullOrWhiteSpace(type);
            if (!hasTextFilter && !hasTypeFilter)
            {
                // 无筛选时直接读取已解析关系总数。
                string unfilteredCountSql = "SELECT COUNT(*) FROM dependencies WHERE " + keyColumn + " = ?";
                total = connection.ExecuteScalar<int>(unfilteredCountSql, guid);
                string unfilteredQuery = "SELECT a.guid AS Guid, a.path AS Path, a.name AS Name, a.type AS Type, a.in_scope AS InScope " +
                    "FROM dependencies d INNER JOIN assets a ON a.guid = d." + resultColumn +
                    " WHERE d." + keyColumn + " = ? ORDER BY a.path, a.guid LIMIT ? OFFSET ?";
                return ToAssets(connection.Query<AssetRow>(unfilteredQuery, guid, limit, offset));
            }

            // 名称和路径共享文本条件，确保 COUNT 与分页结果使用完全相同的匹配范围。
            string textPattern = "%" + (text ?? string.Empty) + "%";
            // 类型条件使用独立参数，保留资源类型的大小写不敏感匹配。
            bool matchExact = exactType && hasTypeFilter;
            string typePattern = matchExact ? type : "%" + (type ?? string.Empty) + "%";
            // 关系计数与分页查询共用此过滤片段，避免筛选总数与列表内容漂移。
            var arguments = new List<object> { guid, textPattern, textPattern };
            string predicate = BuildTypePredicate("a.type", types, typePattern, matchExact, arguments);
            string filter = " AND (lower(a.path) LIKE lower(?) OR lower(a.name) LIKE lower(?)) AND " + predicate;
            // 计数查询先绑定目标 GUID，再绑定文本和类型参数。
            string countSql = "SELECT COUNT(*) FROM dependencies d INNER JOIN assets a ON a.guid = d." + resultColumn +
                " WHERE d." + keyColumn + " = ?" + filter;
            total = connection.ExecuteScalar<int>(countSql, arguments.ToArray());
            // 列表查询复用同一过滤条件，并在最后追加分页参数。
            string query = "SELECT a.guid AS Guid, a.path AS Path, a.name AS Name, a.type AS Type, a.in_scope AS InScope " +
                "FROM dependencies d INNER JOIN assets a ON a.guid = d." + resultColumn +
                " WHERE d." + keyColumn + " = ?" + filter + " ORDER BY a.path, a.guid LIMIT ? OFFSET ?";
            arguments.Add(limit);
            arguments.Add(offset);
            return ToAssets(connection.Query<AssetRow>(query, arguments.ToArray()));
        }

        /// <summary>
        /// 读取资源两种直接关系的总数。
        /// </summary>
        /// <param name="guid">目标资源 GUID。</param>
        /// <param name="directDependencies">直接依赖数量。</param>
        /// <param name="referencedBy">直接引用者数量。</param>
        public void GetRelatedCounts(string guid, out int directDependencies, out int referencedBy)
        {
            directDependencies = 0;
            referencedBy = 0;
            if (!EnsureSchema(true) || string.IsNullOrWhiteSpace(guid))
            {
                return;
            }

            directDependencies = connection.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM dependencies WHERE source_guid = ?", guid);
            referencedBy = connection.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM dependencies WHERE target_guid = ?", guid);
        }

        /// <summary>
        /// 在一个 SQLite 事务内提交全量或增量更新。
        /// </summary>
        /// <param name="replaceAll">是否替换当前范围的全部索引。</param>
        /// <param name="scope">当前索引范围。</param>
        /// <param name="updates">源资源及其直接依赖。</param>
        /// <param name="deleteGuids">已经删除的资源 GUID。</param>
        public void Apply(bool replaceAll, string scope, IReadOnlyList<ResDbSourceUpdate> updates, IReadOnlyCollection<string> deleteGuids)
        {
            EnsureSchema(false);
            if (string.IsNullOrWhiteSpace(scope))
            {
                throw new ArgumentException("Scope is required.", nameof(scope));
            }

            ResDbIndexInfo current = ReadInfo();
            if (!replaceAll && (current == null || !string.Equals(current.Scope, scope, StringComparison.Ordinal)))
            {
                throw new InvalidOperationException("An incremental update requires the committed scope.");
            }

            IReadOnlyList<ResDbSourceUpdate> safeUpdates = updates ?? new List<ResDbSourceUpdate>();
            IReadOnlyCollection<string> safeDeletes = deleteGuids ?? new List<string>();
            connection.BeginTransaction();
            try
            {
                if (replaceAll)
                {
                    connection.Execute("DELETE FROM dependencies");
                    connection.Execute("DELETE FROM assets");
                }

                PreparePathClaims(safeUpdates, safeDeletes);

                foreach (string guid in safeDeletes)
                {
                    if (!string.IsNullOrWhiteSpace(guid))
                    {
                        connection.Execute("DELETE FROM assets WHERE guid = ?", guid);
                    }
                }

                for (int index = 0; index < safeUpdates.Count; index++)
                {
                    ResDbSourceUpdate update = safeUpdates[index];
                    if (update == null || update.Source == null || string.IsNullOrWhiteSpace(update.Source.Guid))
                    {
                        throw new ArgumentException("Every update must have a source with a GUID.", nameof(updates));
                    }

                    UpsertAsset(update.Source, true);
                    connection.Execute("DELETE FROM dependencies WHERE source_guid = ?", update.Source.Guid);
                    IReadOnlyList<ResDbAsset> targets = update.Targets ?? new List<ResDbAsset>();
                    for (int targetIndex = 0; targetIndex < targets.Count; targetIndex++)
                    {
                        ResDbAsset target = targets[targetIndex];
                        if (target == null || string.IsNullOrWhiteSpace(target.Guid))
                        {
                            continue;
                        }

                        UpsertAsset(target, target.InScope != 0);
                        connection.Execute(
                            "INSERT OR IGNORE INTO dependencies(source_guid, target_guid) VALUES(?, ?)",
                            update.Source.Guid, target.Guid);
                    }
                }

                connection.Execute(
                    "DELETE FROM assets WHERE in_scope = 0 AND guid NOT IN " +
                    "(SELECT target_guid FROM dependencies UNION SELECT source_guid FROM dependencies)");
                WriteInfo(scope);
                connection.Commit();
            }
            catch
            {
                connection.Rollback();
                throw;
            }
        }

        /// <summary>
        /// 释放 SQLite 连接。
        /// </summary>
        public void Dispose()
        {
            if (connection == null)
            {
                return;
            }

            connection.Dispose();
            connection = null;
            schemaReady = false;
            connectionReadOnly = false;
        }

        private bool EnsureSchema(bool readOnly)
        {
            if (connection == null)
            {
                if (readOnly && !System.IO.File.Exists(databasePath))
                {
                    return false;
                }

                // 读取已存在的数据库时复用可写连接，避免窗口查询后首次建库拿到只读连接。
                // 路径存在性检查仍保证查询不会创建数据库文件。
                connection = openConnection(databasePath, readOnly);
                connectionReadOnly = readOnly;
            }

            if (!readOnly && connectionReadOnly)
            {
                connection.Dispose();
                connection = openConnection(databasePath, false);
                connectionReadOnly = false;
                schemaReady = false;
            }

            if (schemaReady)
            {
                return true;
            }

            if (readOnly)
            {
                int schemaTableCount = connection.ExecuteScalar<int>(
                    "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'index_info'");
                if (schemaTableCount == 0)
                {
                    return false;
                }

                schemaReady = true;
                return true;
            }

            connection.Execute("PRAGMA foreign_keys = ON");
            connection.Execute("CREATE TABLE IF NOT EXISTS assets (guid TEXT NOT NULL PRIMARY KEY, path TEXT NOT NULL UNIQUE, name TEXT NOT NULL, type TEXT NOT NULL, in_scope INTEGER NOT NULL)");
            connection.Execute("CREATE TABLE IF NOT EXISTS dependencies (source_guid TEXT NOT NULL, target_guid TEXT NOT NULL, PRIMARY KEY(source_guid, target_guid), FOREIGN KEY(source_guid) REFERENCES assets(guid) ON DELETE CASCADE, FOREIGN KEY(target_guid) REFERENCES assets(guid) ON DELETE CASCADE)");
            connection.Execute("CREATE TABLE IF NOT EXISTS index_info (id INTEGER NOT NULL PRIMARY KEY, schema_version INTEGER NOT NULL, scope TEXT NOT NULL, updated_utc TEXT NOT NULL)");
            connection.Execute("CREATE INDEX IF NOT EXISTS idx_assets_path ON assets(path)");
            connection.Execute("CREATE INDEX IF NOT EXISTS idx_assets_name ON assets(name)");
            connection.Execute("CREATE INDEX IF NOT EXISTS idx_dependencies_target ON dependencies(target_guid, source_guid)");
            schemaReady = true;
            return true;
        }

        private void UpsertAsset(ResDbAsset asset, bool sourceOwned)
        {
            string path = NormalizePath(asset.Path);
            if (string.IsNullOrWhiteSpace(asset.Guid) || string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Indexed assets require a GUID and path.", nameof(asset));
            }

            if (asset.Guid.Length != 32)
            {
                throw new ArgumentException("Indexed asset GUIDs must be 32 hexadecimal characters.", nameof(asset));
            }

            List<AssetRow> pathRows = connection.Query<AssetRow>("SELECT guid AS Guid, path AS Path, name AS Name, type AS Type, in_scope AS InScope FROM assets WHERE path = ?", path);
            if (pathRows.Count > 0 && !string.Equals(pathRows[0].Guid, asset.Guid, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Two GUIDs claim the same indexed path: " + path);
            }

            connection.Execute(
                "INSERT INTO assets(guid, path, name, type, in_scope) VALUES(?, ?, ?, ?, ?) " +
                "ON CONFLICT(guid) DO UPDATE SET path = excluded.path, name = excluded.name, type = excluded.type, in_scope = CASE WHEN assets.in_scope = 1 OR excluded.in_scope = 1 THEN 1 ELSE 0 END",
                asset.Guid, path, asset.Name ?? string.Empty, asset.Type ?? string.Empty, sourceOwned ? 1 : (asset.InScope != 0 ? 1 : 0));
        }

        private void PreparePathClaims(IReadOnlyList<ResDbSourceUpdate> updates, IReadOnlyCollection<string> deleteGuids)
        {
            List<string> updateGuids = new List<string>();
            List<string> claimedPaths = new List<string>();
            for (int updateIndex = 0; updateIndex < updates.Count; updateIndex++)
            {
                ResDbSourceUpdate update = updates[updateIndex];
                if (update == null || update.Source == null || string.IsNullOrWhiteSpace(update.Source.Guid))
                {
                    continue;
                }

                AddPathClaim(update.Source, updateGuids, claimedPaths);
                IReadOnlyList<ResDbAsset> targets = update.Targets ?? new List<ResDbAsset>();
                for (int targetIndex = 0; targetIndex < targets.Count; targetIndex++)
                {
                    AddPathClaim(targets[targetIndex], updateGuids, claimedPaths);
                }
            }

            for (int claimIndex = 0; claimIndex < claimedPaths.Count; claimIndex++)
            {
                string claimedPath = claimedPaths[claimIndex];
                string claimedGuid = updateGuids[claimIndex];
                List<AssetRow> existing = connection.Query<AssetRow>(
                    "SELECT guid AS Guid, path AS Path, name AS Name, type AS Type, in_scope AS InScope FROM assets WHERE path = ?",
                    claimedPath);
                for (int existingIndex = 0; existingIndex < existing.Count; existingIndex++)
                {
                    string existingGuid = existing[existingIndex].Guid;
                if (string.Equals(existingGuid, claimedGuid, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (ContainsGuid(updateGuids, existingGuid) || ContainsGuid(deleteGuids, existingGuid))
                    {
                        if (ContainsGuid(deleteGuids, existingGuid))
                        {
                            connection.Execute("DELETE FROM assets WHERE guid = ?", existingGuid);
                        }
                        else
                        {
                            // 先释放旧路径，允许同一批次内安全交换或移动路径。
                            connection.Execute(
                                "UPDATE assets SET path = ? WHERE guid = ?",
                                "__resdb_pending__/" + existingGuid,
                                existingGuid);
                        }
                        continue;
                    }

                    throw new InvalidOperationException("Two live GUIDs claim the same indexed path: " + claimedPath);
                }
            }
        }

        private static void AddPathClaim(ResDbAsset asset, List<string> guids, List<string> paths)
        {
            if (asset == null || string.IsNullOrWhiteSpace(asset.Guid) || string.IsNullOrWhiteSpace(asset.Path))
            {
                return;
            }

            string path = NormalizePath(asset.Path);
            for (int index = 0; index < paths.Count; index++)
            {
                if (string.Equals(paths[index], path, StringComparison.Ordinal) &&
                    !string.Equals(guids[index], asset.Guid, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Two live GUIDs claim the same indexed path: " + path);
                }

                if (string.Equals(paths[index], path, StringComparison.Ordinal))
                {
                    return;
                }
            }

            guids.Add(asset.Guid);
            paths.Add(path);
        }

        private static bool ContainsGuid(IEnumerable<string> guids, string guid)
        {
            foreach (string candidate in guids)
            {
                if (string.Equals(candidate, guid, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private void WriteInfo(string scope)
        {
            string updatedUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            connection.Execute(
                "INSERT INTO index_info(id, schema_version, scope, updated_utc) VALUES(1, ?, ?, ?) " +
                "ON CONFLICT(id) DO UPDATE SET schema_version = excluded.schema_version, scope = excluded.scope, updated_utc = excluded.updated_utc",
                ScannerSchemaVersion, scope, updatedUtc);
        }

        private static string NormalizePath(string path)
        {
            return (path ?? string.Empty).Replace('\\', '/').TrimEnd('/');
        }

        private static string EscapeLike(string value)
        {
            return value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        }

        private static ResDbAsset ToAsset(AssetRow row)
        {
            return new ResDbAsset
            {
                Guid = row.Guid,
                Path = row.Path,
                Name = row.Name,
                Type = row.Type,
                InScope = row.InScope,
                DirectDependencyCount = row.DirectDependencyCount,
                ReferencedByCount = row.ReferencedByCount
            };
        }

        private static IReadOnlyList<ResDbAsset> ToAssets(IReadOnlyList<AssetRow> rows)
        {
            List<ResDbAsset> assets = new List<ResDbAsset>(rows.Count);
            for (int index = 0; index < rows.Count; index++)
            {
                assets.Add(ToAsset(rows[index]));
            }

            return assets;
        }

        private sealed class TypeRow
        {
            public string Type { get; set; }
        }

        private sealed class AssetRow
        {
            public string Guid { get; set; }
            public string Path { get; set; }
            public string Name { get; set; }
            public string Type { get; set; }
            public int InScope { get; set; }
            public int DirectDependencyCount { get; set; }
            public int ReferencedByCount { get; set; }
        }

        private sealed class IndexInfoRow
        {
            public int SchemaVersion { get; set; }
            public int AssetCount { get; set; }
            public int DependencyCount { get; set; }
            public string Scope { get; set; }
            public string UpdatedUtc { get; set; }
        }
    }
}
