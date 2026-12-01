using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace RiceWithoutIce.ResDb
{
    internal enum ResDbQueryOperation { Status, Search, GetAsset, GetRelations }

    // Transport adapters must validate JSON types and unknown properties before creating this DTO.
    internal sealed class ResDbQueryRequest
    {
        public ResDbQueryOperation Operation { get; set; }
        public string Text { get; set; }
        public string[] Types { get; set; }
        public string Sort { get; set; }
        public bool Descending { get; set; }
        public string Guid { get; set; }
        public string Path { get; set; }
        public string Direction { get; set; }
        public int Offset { get; set; }
        public int Limit { get; set; } = 25;
        public string ViewId { get; set; }
    }

    /// <summary>Capture on the Editor thread; workers never access live Editor/service state.</summary>
    internal sealed class ResDbQueryState
    {
        public string DatabasePath { get; }
        public string Scope { get; }
        public int Revision { get; }
        public bool Configured { get; }
        public bool Updating { get; }
        public bool IncrementalPending { get; }
        public bool NeedsRebuild { get; }
        public bool HasError { get; }

        public ResDbQueryState(string databasePath, string scope, int revision, bool configured,
            bool updating, bool incrementalPending, bool needsRebuild, bool hasError)
        {
            DatabasePath = databasePath;
            Scope = scope;
            Revision = revision;
            Configured = configured;
            Updating = updating;
            IncrementalPending = incrementalPending;
            NeedsRebuild = needsRebuild;
            HasError = hasError;
        }
    }

    internal sealed class ResDbQueryStatus
    {
        public string ProjectId { get; set; }
        public string ServiceInstanceId { get; set; }
        public string ViewId { get; set; }
        public bool HasIndex { get; set; }
        public bool CanQuery { get; set; }
        public bool Updating { get; set; }
        public bool IncrementalPending { get; set; }
        public bool NeedsRebuild { get; set; }
        public bool HasError { get; set; }
        public string IndexState { get; set; }
        public string UpdatedUtc { get; set; }
        public int? AssetCount { get; set; }
        public int? DependencyCount { get; set; }
    }

    internal sealed class ResDbQueryAsset
    {
        public string Guid { get; set; }
        public string Path { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public bool InScope { get; set; }
        public int? DirectDependencyCount { get; set; }
        public int? ReferencedByCount { get; set; }
    }

    internal sealed class ResDbQueryResponse
    {
        public bool Ok { get; set; }
        public string ErrorCode { get; set; }
        public ResDbQueryStatus Status { get; set; }
        public IReadOnlyList<ResDbQueryAsset> Assets { get; set; } = Array.Empty<ResDbQueryAsset>();
        public int? Total { get; set; }
        public int? NextOffset { get; set; }
        public int? UnresolvedReferenceCount { get; set; }
        public string RelationDirection { get; set; }
        public string Coverage { get; set; } = "indexed_file_direct_relations";
    }

    /// <summary>Bounded, SDK-independent query core. It never creates or writes an index.</summary>
    internal sealed class ResDbReadOnlyQuery
    {
        internal const int MaximumPageSize = 100;
        private readonly ResDbQueryState state;
        private readonly string projectId;
        private readonly string instanceId;
        private readonly Func<string, bool, IResDbSqliteConnection> open;

        public ResDbReadOnlyQuery(ResDbQueryState state, string projectId, string instanceId,
            Func<string, bool, IResDbSqliteConnection> open)
        {
            this.state = state ?? throw new ArgumentNullException(nameof(state));
            this.open = open ?? throw new ArgumentNullException(nameof(open));
            this.projectId = Identity(projectId);
            this.instanceId = Identity(instanceId);
        }

        public ResDbQueryResponse Execute(ResDbQueryRequest request, CancellationToken cancellation = default)
        {
            var response = new ResDbQueryResponse { Status = new ResDbQueryStatus
            {
                ProjectId = projectId, ServiceInstanceId = instanceId, Updating = state.Updating,
                IncrementalPending = state.IncrementalPending, NeedsRebuild = state.NeedsRebuild,
                HasError = state.HasError, IndexState = state.Configured ? "not_observed" : "service_unavailable"
            }};
            try
            {
                cancellation.ThrowIfCancellationRequested();
                string invalid = Validate(request);
                if (invalid != null) return Fail(response, invalid);
                if (!state.Configured) return Fail(response, "service_unavailable");
                using (ResDbStore snapshot = ResDbStore.OpenReadSnapshot(state.DatabasePath, (path, readOnly) =>
                {
                    IResDbSqliteConnection connection = open(path, readOnly);
                    try
                    {
                        if (connection is ResDbNativeSqliteConnection native) native.ObserveCancellation(cancellation);
                        return connection;
                    }
                    catch { connection.Dispose(); throw; }
                }))
                {
                    if (snapshot == null) return Missing(response, request);
                    ResDbIndexInfo info = snapshot.ReadInfo();
                    if (info == null) return Missing(response, request);
                    response.Status.HasIndex = true;
                    if (info.SchemaVersion != ResDbStore.ScannerSchemaVersion || info.Scope != state.Scope)
                    {
                        response.Status.IndexState = "index_incompatible";
                        return Fail(response, "index_incompatible");
                    }
                    response.Status.NeedsRebuild |= !snapshot.HasCurrentScanPolicy();
                    response.Status.ViewId = View(info);
                    if (!DateTimeOffset.TryParse(info.UpdatedUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset updated))
                        throw new InvalidOperationException("Invalid index timestamp.");
                    response.Status.UpdatedUtc = updated.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);
                    response.Status.AssetCount = info.AssetCount;
                    response.Status.DependencyCount = info.DependencyCount;
                    response.Status.CanQuery = true;
                    response.Status.IndexState = state.Updating ? "updating" : state.IncrementalPending ? "update_pending" :
                        response.Status.NeedsRebuild ? "needs_rebuild" : state.HasError ? "update_failed" : "ready";
                    if (request.ViewId != null && request.ViewId != response.Status.ViewId)
                        return Fail(response, "invalid_view");
                    cancellation.ThrowIfCancellationRequested();
                    if (request.Operation != ResDbQueryOperation.Status) Read(snapshot, request, response);
                    cancellation.ThrowIfCancellationRequested();
                    response.Ok = response.ErrorCode == null;
                    return response;
                }
            }
            catch (OperationCanceledException) { return Fail(response, "cancelled"); }
            catch (Exception)
            {
                // Native/IO errors can contain machine paths. Never return their raw messages.
                response.Status.CanQuery = false;
                response.Status.HasError = true;
                response.Status.IndexState = "index_unavailable";
                return Fail(response, "query_failed");
            }
        }

        private void Read(ResDbStore snapshot, ResDbQueryRequest request, ResDbQueryResponse response)
        {
            int total;
            if (request.Operation == ResDbQueryOperation.Search)
            {
                IReadOnlyList<ResDbAsset> assets = snapshot.SearchWithCounts(request.Text, request.Types,
                    Sort(request.Sort), request.Descending, request.Offset, request.Limit, out total);
                response.Assets = Project(assets, true);
                Page(response, request, total);
                return;
            }
            string guid = request.Guid?.ToLowerInvariant();
            ResDbAsset asset = guid != null ? snapshot.FindByGuid(guid) : snapshot.FindByPath(request.Path);
            if (asset == null)
            {
                int missing = guid == null ? 0 : snapshot.ReadUnresolvedCount(guid, true);
                response.UnresolvedReferenceCount = missing;
                Fail(response, missing > 0 ? "missing_reference" : "resource_not_found");
                return;
            }
            if (request.Operation == ResDbQueryOperation.GetAsset)
            {
                snapshot.GetRelatedCounts(asset.Guid, out int direct, out int incoming);
                var value = Project(asset);
                value.DirectDependencyCount = asset.InScope != 0 ? (int?)direct : null;
                value.ReferencedByCount = incoming;
                response.Assets = new[] { value };
                response.UnresolvedReferenceCount = asset.InScope != 0 ? (int?)snapshot.ReadUnresolvedCount(asset.Guid, false) : null;
                return;
            }
            bool references = request.Direction == "referenced_by";
            response.RelationDirection = request.Direction;
            if (!references && asset.InScope == 0)
            {
                Fail(response, "resource_not_in_scope");
                return;
            }
            response.UnresolvedReferenceCount = snapshot.ReadUnresolvedCount(asset.Guid, references);
            response.Assets = Project(snapshot.GetRelatedTypes(asset.Guid, references, request.Text,
                request.Types, request.Offset, request.Limit, out total), false);
            Page(response, request, total);
        }

        private static void Page(ResDbQueryResponse response, ResDbQueryRequest request, int total)
        {
            response.Total = total;
            long next = (long)request.Offset + response.Assets.Count;
            if (response.Assets.Count > 0 && next < total) response.NextOffset = (int)next;
        }

        private static ResDbQueryResponse Missing(ResDbQueryResponse response, ResDbQueryRequest request)
        {
            response.Status.IndexState = "index_missing";
            if (request.Operation != ResDbQueryOperation.Status) return Fail(response, "index_missing");
            response.Ok = true;
            return response;
        }

        private static ResDbQueryResponse Fail(ResDbQueryResponse response, string code)
        {
            response.Ok = false;
            response.ErrorCode = code;
            response.Assets = Array.Empty<ResDbQueryAsset>();
            response.Total = null;
            response.NextOffset = null;
            return response;
        }

        private static string Validate(ResDbQueryRequest r)
        {
            if (r == null || !Enum.IsDefined(typeof(ResDbQueryOperation), r.Operation)) return "invalid_arguments";
            bool paged = r.Operation == ResDbQueryOperation.Search || r.Operation == ResDbQueryOperation.GetRelations;
            bool located = r.Operation == ResDbQueryOperation.GetAsset || r.Operation == ResDbQueryOperation.GetRelations;
            if (r.Limit < 1 || r.Limit > MaximumPageSize || r.Offset < 0) return "invalid_arguments";
            if (r.ViewId != null && !Hex(r.ViewId, 64)) return "invalid_arguments";
            if (paged && r.Offset > 0 && r.ViewId == null) return "invalid_view";
            if (!paged && (r.Offset != 0 || r.Limit != 25)) return "invalid_arguments";
            if (!Text(r.Text, 256) || (r.Types != null && r.Types.Length > 32)) return "invalid_arguments";
            if (!paged && (r.Text != null || r.Types != null)) return "invalid_arguments";
            if (r.Types != null) foreach (string type in r.Types)
                if (type == null || !Text(type, 64) || type.IndexOfAny(new[] { '/', '\\', ':', '.' }) >= 0) return "invalid_arguments";
            if (located)
            {
                if ((r.Guid == null) == (r.Path == null)) return "invalid_arguments";
                if (r.Guid != null && (!Hex(r.Guid, 32) || r.Guid == new string('0', 32))) return "invalid_guid";
                if (r.Path != null && !LogicalPath(r.Path)) return "invalid_path";
            }
            else if (r.Guid != null || r.Path != null) return "invalid_arguments";
            if (r.Operation == ResDbQueryOperation.GetRelations)
            {
                if (r.Direction != "dependencies" && r.Direction != "referenced_by") return "invalid_arguments";
            }
            else if (r.Direction != null) return "invalid_arguments";
            if (r.Operation == ResDbQueryOperation.Search)
            {
                if (r.Sort != null && r.Sort != "name" && r.Sort != "type" && r.Sort != "direct_dependencies" && r.Sort != "referenced_by") return "invalid_arguments";
            }
            else if (r.Sort != null || r.Descending) return "invalid_arguments";
            return null;
        }

        private static ResDbSearchSort Sort(string sort)
        {
            switch (sort)
            {
                case "type": return ResDbSearchSort.Type;
                case "direct_dependencies": return ResDbSearchSort.DirectDependencies;
                case "referenced_by": return ResDbSearchSort.ReferencedBy;
                default: return ResDbSearchSort.Name;
            }
        }

        private static IReadOnlyList<ResDbQueryAsset> Project(IReadOnlyList<ResDbAsset> assets, bool counts)
        {
            var result = new List<ResDbQueryAsset>(assets.Count);
            foreach (ResDbAsset asset in assets)
            {
                ResDbQueryAsset value = Project(asset);
                if (counts)
                {
                    value.DirectDependencyCount = asset.InScope != 0 ? (int?)asset.DirectDependencyCount : null;
                    value.ReferencedByCount = asset.ReferencedByCount;
                }
                result.Add(value);
            }
            return result;
        }

        private static ResDbQueryAsset Project(ResDbAsset asset)
        {
            if (!Hex(asset.Guid, 32) || !LogicalPath(asset.Path) || !Text(asset.Name, 256) || !Text(asset.Type, 64))
                throw new InvalidOperationException("Indexed resource cannot be safely returned.");
            return new ResDbQueryAsset { Guid = asset.Guid, Path = asset.Path, Name = asset.Name, Type = asset.Type, InScope = asset.InScope != 0 };
        }

        private string View(ResDbIndexInfo info)
        {
            // Published databases have distinct filenames; never expose that filename or physical path.
            string identity = string.Join("\n", projectId, instanceId, state.DatabasePath,
                state.Revision.ToString(CultureInfo.InvariantCulture), info.Scope, info.UpdatedUtc);
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(identity))).Replace("-", "").ToLowerInvariant();
        }

        private static string Identity(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 128) throw new ArgumentException("Opaque identity required.");
            foreach (char c in value) if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '-' && c != '_')
                throw new ArgumentException("Opaque identity required.");
            return value;
        }

        private static bool Text(string value, int maximum)
        {
            if (value == null) return true;
            if (value.Length > maximum) return false;
            foreach (char c in value) if (char.IsControl(c)) return false;
            return true;
        }

        private static bool Hex(string value, int length)
        {
            if (value == null || value.Length != length) return false;
            foreach (char c in value) if (!(c >= '0' && c <= '9') && !(c >= 'a' && c <= 'f') && !(c >= 'A' && c <= 'F')) return false;
            return true;
        }

        private static bool LogicalPath(string value)
        {
            if (string.IsNullOrEmpty(value) || !Text(value, 1024) || value.IndexOfAny(new[] { '\\', ':' }) >= 0 ||
                !(value.StartsWith("Assets/", StringComparison.Ordinal) || value.StartsWith("Packages/", StringComparison.Ordinal))) return false;
            foreach (string segment in value.Split('/')) if (segment.Length == 0 || segment == "." || segment == "..") return false;
            return true;
        }
    }
}
