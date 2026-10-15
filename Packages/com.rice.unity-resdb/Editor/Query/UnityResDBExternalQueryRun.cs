#nullable disable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace RiceWithoutIce.UnityResDB.Editor
{
    internal sealed class UnityResDBExternalQueryMemberResult
    {
        public UnityResDBExternalQueryMemberResult(
            int requestIndex,
            IList<object> items,
            string nextCursor,
            bool truncated,
            UnityResDBExternalQueryWireError error,
            bool? analysisComplete,
            string[] incompleteReasons)
        {
            RequestIndex = requestIndex;
            Items = items;
            NextCursor = nextCursor;
            Truncated = truncated;
            Error = error;
            AnalysisComplete = analysisComplete;
            IncompleteReasons = incompleteReasons;
        }

        public int RequestIndex { get; }
        public IList<object> Items { get; }
        public string NextCursor { get; }
        public bool Truncated { get; }
        public UnityResDBExternalQueryWireError Error { get; }
        public bool? AnalysisComplete { get; }
        public string[] IncompleteReasons { get; }
    }

    internal sealed class UnityResDBExternalQueryEnvelope
    {
        public UnityResDBExternalQueryEnvelope(
            int querySchemaVersion,
            string coveragePolicy,
            string generation,
            string candidateStatus,
            bool analysisComplete,
            string freshness,
            string[] freshnessReasons,
            string unityUpdateState,
            long? unityObservedWatermark,
            long? unityAppliedWatermark,
            UnityResDBExternalQueryMemberResult[] results,
            IDictionary<string, object> document)
        {
            QuerySchemaVersion = querySchemaVersion;
            CoveragePolicy = coveragePolicy;
            Generation = generation;
            CandidateStatus = candidateStatus;
            AnalysisComplete = analysisComplete;
            Freshness = freshness;
            FreshnessReasons = freshnessReasons;
            UnityUpdateState = unityUpdateState;
            UnityObservedWatermark = unityObservedWatermark;
            UnityAppliedWatermark = unityAppliedWatermark;
            Results = results;
            Document = document;
        }

        public string Generation { get; }
        public int QuerySchemaVersion { get; }
        public string CoveragePolicy { get; }
        public string CandidateStatus { get; }
        public bool AnalysisComplete { get; }
        public string Freshness { get; }
        public string[] FreshnessReasons { get; }
        public string UnityUpdateState { get; }
        public long? UnityObservedWatermark { get; }
        public long? UnityAppliedWatermark { get; }
        public UnityResDBExternalQueryMemberResult[] Results { get; }
        public IDictionary<string, object> Document { get; }

        public int ResultCount
        {
            get
            {
                var count = 0;
                foreach (var result in Results)
                {
                    count = checked(count + result.Items.Count);
                }

                return count;
            }
        }

        public int TruncatedMemberCount
        {
            get
            {
                var count = 0;
                foreach (var result in Results)
                {
                    if (result.Truncated)
                    {
                        count++;
                    }
                }

                return count;
            }
        }
    }

    internal sealed class UnityResDBExternalQueryRunResult
    {
        public UnityResDBExternalQueryRunResult(
            string runId,
            string status,
            string operation,
            long elapsedMicroseconds,
            int resultCount,
            int truncatedMemberCount,
            string generation,
            bool analysisComplete,
            string freshness,
            string errorCode,
            string errorMessage,
            string jsonReportPath,
            string markdownReportPath)
        {
            RunId = runId;
            Status = status;
            Operation = operation;
            ElapsedMicroseconds = elapsedMicroseconds;
            ResultCount = resultCount;
            TruncatedMemberCount = truncatedMemberCount;
            Generation = generation;
            AnalysisComplete = analysisComplete;
            Freshness = freshness;
            ErrorCode = errorCode;
            ErrorMessage = errorMessage;
            JsonReportPath = jsonReportPath;
            MarkdownReportPath = markdownReportPath;
        }

        public string RunId { get; }
        public string Status { get; }
        public string Operation { get; }
        public long ElapsedMicroseconds { get; }
        public int ResultCount { get; }
        public int TruncatedMemberCount { get; }
        public string Generation { get; }
        public bool AnalysisComplete { get; }
        public string Freshness { get; }
        public string ErrorCode { get; }
        public string ErrorMessage { get; }
        public string JsonReportPath { get; }
        public string MarkdownReportPath { get; }
    }

    internal static class UnityResDBExternalQueryEnvelopeParser
    {
        private const string ScopedCoveragePolicy = "full_rebuild_coverage_v1";
        private const string MetaCoveragePolicy = "full_rebuild_coverage_v2";
        private const string DeferredReason = "large_yaml_policy_disabled";
        private const string ConflictedMetaReason = "conflicted_meta_skipped";
        private static readonly string[] FreshnessValues =
        {
            "fresh", "building", "lagging", "offline_snapshot"
        };

        private static readonly string[] FreshnessReasonValues =
        {
            "service_offline",
            "service_building",
            "service_reconciling",
            "pending_changes",
            "active_degraded"
        };

        public static UnityResDBExternalQueryEnvelope Parse(
            IDictionary<string, object> value,
            UnityResDBExternalProjectConfiguration configuration,
            UnityResDBExternalQueryBatch batch)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            var querySchemaVersion = UnityResDBJson.RequireInteger(
                value, "query_schema_version", "query_result");
            if (querySchemaVersion == 1)
            {
                UnityResDBJson.RequireExactMembers(
                    value, "query_result", "analysis_complete", "candidate_status",
                    "config_hash", "freshness", "freshness_reasons", "generation",
                    "instance_id", "project_id", "query_schema_version", "results");
            }
            else if (querySchemaVersion == 2)
            {
                UnityResDBJson.RequireExactMembers(
                    value, "query_result", "analysis_complete", "candidate_status",
                    "config_hash", "coverage_policy", "freshness", "freshness_reasons",
                    "generation", "instance_id", "project_id", "query_schema_version",
                    "results");
            }
            else if (querySchemaVersion == 3)
            {
                UnityResDBJson.RequireExactMembers(
                    value, "query_result", "analysis_complete", "candidate_status",
                    "config_hash", "coverage_policy", "freshness", "freshness_reasons",
                    "generation", "instance_id", "project_id", "query_schema_version",
                    "results", "unity_applied_watermark", "unity_observed_watermark",
                    "unity_update_state", "conflicted_meta_skipped_count",
                    "conflicted_meta_paths", "conflicted_meta_paths_truncated",
                    "meta_projection_overflow_skipped_count", "meta_projection_overflow_paths",
                    "meta_projection_overflow_paths_truncated");
            }
            else
            {
                throw new InvalidDataException("Query result schema version is invalid.");
            }
            RequireEqual(
                UnityResDBJson.RequireString(value, "project_id", "query_result"),
                configuration.ProjectId,
                "project ID");
            RequireEqual(
                UnityResDBJson.RequireString(value, "instance_id", "query_result"),
                configuration.InstanceId,
                "instance ID");
            RequireEqual(
                UnityResDBJson.RequireString(value, "config_hash", "query_result"),
                configuration.ConfigurationHash,
                "config hash");
            string coveragePolicy = null;
            if (querySchemaVersion == 2 || querySchemaVersion == 3)
            {
                coveragePolicy = RequireBoundedString(
                    value, "coverage_policy", 64, "query_result");
                if (coveragePolicy != (querySchemaVersion == 3
                        ? MetaCoveragePolicy
                        : ScopedCoveragePolicy))
                {
                    throw new InvalidDataException("Query result coverage policy is invalid.");
                }
            }

            var generation = RequireBoundedString(value, "generation", 128, "query_result");
            UnityResDBProtocol.RequireUuidV4(generation, "query result generation");
            var candidateStatus = RequireBoundedString(
                value,
                "candidate_status",
                64,
                "query_result");
            if (candidateStatus != "valid_complete" && candidateStatus != "valid_degraded")
            {
                throw new InvalidDataException("Query result candidate status is invalid.");
            }

            var analysisComplete = UnityResDBJson.RequireBoolean(
                value,
                "analysis_complete",
                "query_result");
            if (querySchemaVersion == 1 &&
                analysisComplete != (candidateStatus == "valid_complete") ||
                querySchemaVersion is 2 or 3 && candidateStatus != "valid_complete")
            {
                throw new InvalidDataException("Query result completeness is inconsistent.");
            }

            var freshness = RequireBoundedString(value, "freshness", 32, "query_result");
            if (Array.IndexOf(FreshnessValues, freshness) < 0)
            {
                throw new InvalidDataException("Query result freshness is invalid.");
            }

            var freshnessReasons = UnityResDBJson.RequireStringArray(
                value,
                "freshness_reasons",
                "query_result");
            if ((freshness == "fresh") != (freshnessReasons.Length == 0) ||
                freshnessReasons.Length > FreshnessReasonValues.Length ||
                freshnessReasons.Distinct(StringComparer.Ordinal).Count() !=
                    freshnessReasons.Length ||
                freshnessReasons.Any(reason =>
                    Array.IndexOf(FreshnessReasonValues, reason) < 0 &&
                    (querySchemaVersion != 3 ||
                     reason != "unity_updates_unavailable")))
            {
                throw new InvalidDataException("Query result freshness reasons are invalid.");
            }

            string unityUpdateState = null;
            long? unityObservedWatermark = null;
            long? unityAppliedWatermark = null;
            if (querySchemaVersion == 3)
            {
                ValidateExclusionSummary(value, "conflicted_meta_skipped_count",
                    "conflicted_meta_paths", "conflicted_meta_paths_truncated", analysisComplete);
                ValidateExclusionSummary(value, "meta_projection_overflow_skipped_count",
                    "meta_projection_overflow_paths", "meta_projection_overflow_paths_truncated", analysisComplete);
                unityUpdateState = RequireBoundedString(
                    value, "unity_update_state", 32, "query_result");
                unityObservedWatermark = RequireOptionalWatermark(
                    value, "unity_observed_watermark", "query_result");
                unityAppliedWatermark = RequireOptionalWatermark(
                    value, "unity_applied_watermark", "query_result");
                ValidateUnityUpdateState(
                    unityUpdateState,
                    unityObservedWatermark,
                    unityAppliedWatermark,
                    freshness,
                    freshnessReasons);
            }

            var rawResults = UnityResDBJson.RequireArray(
                UnityResDBJson.RequireMember(value, "results", "query_result"),
                "query_result.results");
            if (rawResults.Count != batch.MemberCount)
            {
                throw new InvalidDataException("Query result member count does not match the batch.");
            }

            var results = new UnityResDBExternalQueryMemberResult[rawResults.Count];
            var totalItems = 0;
            for (var index = 0; index < rawResults.Count; index++)
            {
                results[index] = ParseMember(
                    rawResults[index], index, batch, (int)querySchemaVersion,
                    analysisComplete);
                totalItems = checked(totalItems + results[index].Items.Count);
            }

            if (totalItems > batch.TotalResultLimit)
            {
                throw new InvalidDataException("Query result exceeds the declared total result limit.");
            }

            return new UnityResDBExternalQueryEnvelope(
                (int)querySchemaVersion,
                coveragePolicy,
                generation,
                candidateStatus,
                analysisComplete,
                freshness,
                freshnessReasons,
                unityUpdateState,
                unityObservedWatermark,
                unityAppliedWatermark,
                results,
                value);
        }

        private static void ValidateExclusionSummary(IDictionary<string, object> value,
            string countName, string pathsName, string truncatedName, bool analysisComplete)
        {
            var count = UnityResDBJson.RequireInteger(value, countName, "query_result");
            var paths = UnityResDBJson.RequireStringArray(value, pathsName, "query_result");
            var truncated = UnityResDBJson.RequireBoolean(value, truncatedName, "query_result");
            if (count < 0 || count > int.MaxValue || paths.Length != Math.Min(count, 32) ||
                truncated != (count > paths.Length) || (analysisComplete && count != 0) ||
                !paths.SequenceEqual(paths.Distinct(StringComparer.Ordinal).OrderBy(path => path, StringComparer.Ordinal)) ||
                paths.Any(path => string.IsNullOrEmpty(path) || path.Length > 4096 ||
                    Path.IsPathRooted(path) || path.Contains("\\") || path.Contains(":") ||
                    path.Split('/').Any(part => part.Length == 0 || part == "." || part == "..")))
                throw new InvalidDataException("Query exclusion summary is invalid.");
        }

        private static UnityResDBExternalQueryMemberResult ParseMember(
            object value,
            int expectedIndex,
            UnityResDBExternalQueryBatch batch,
            int querySchemaVersion,
            bool envelopeAnalysisComplete)
        {
            var member = UnityResDBJson.RequireObject(
                value,
                "query_result.results[" + expectedIndex + "]");
            if (querySchemaVersion == 1)
            {
                UnityResDBJson.RequireExactMembers(
                    member, "query_result member", "error", "items", "next_cursor",
                    "request_index", "truncated");
            }
            else
            {
                UnityResDBJson.RequireExactMembers(
                    member, "query_result member", "analysis_complete", "error",
                    "incomplete_reasons", "items", "next_cursor", "request_index",
                    "truncated");
            }
            bool? memberAnalysisComplete = null;
            var incompleteReasons = new string[0];
            if (querySchemaVersion is 2 or 3)
            {
                memberAnalysisComplete = UnityResDBJson.RequireBoolean(
                    member, "analysis_complete", "query_result member");
                incompleteReasons = UnityResDBJson.RequireStringArray(
                    member, "incomplete_reasons", "query_result member");
                var knownReasons = incompleteReasons.Length >= 1 &&
                    incompleteReasons.Length <= (querySchemaVersion == 3 ? 3 : 2) &&
                    incompleteReasons.Distinct(StringComparer.Ordinal).Count() ==
                        incompleteReasons.Length &&
                    incompleteReasons.All(reason => reason == DeferredReason ||
                        querySchemaVersion == 3 &&
                        (reason == ConflictedMetaReason || reason == "meta_projection_overflow"));
                if (memberAnalysisComplete.Value != (incompleteReasons.Length == 0) ||
                    !memberAnalysisComplete.Value && !knownReasons ||
                    envelopeAnalysisComplete && !memberAnalysisComplete.Value ||
                    querySchemaVersion == 2 &&
                        !UnityResDBExternalQueryOperations.IsGraph(batch.Operation) &&
                        !memberAnalysisComplete.Value)
                {
                    throw new InvalidDataException("Query result member coverage is invalid.");
                }
            }
            var requestIndex = UnityResDBJson.RequireInteger(
                member,
                "request_index",
                "query_result member");
            if (requestIndex != expectedIndex)
            {
                throw new InvalidDataException("Query result member order is invalid.");
            }

            var items = UnityResDBJson.RequireArray(
                UnityResDBJson.RequireMember(member, "items", "query_result member"),
                "query_result member.items");
            var expectedLimit = batch.Operation == UnityResDBExternalQueryOperation.Get
                ? 1
                : batch.GetMemberLimit(expectedIndex);
            if (items.Count > expectedLimit)
            {
                throw new InvalidDataException("Query result member exceeds its page limit.");
            }

            for (var itemIndex = 0; itemIndex < items.Count; itemIndex++)
            {
                if (UnityResDBExternalQueryOperations.IsGraph(batch.Operation))
                {
                    ValidateGraphItem(items[itemIndex], batch.MaxDepth, itemIndex);
                }
                else
                {
                    ValidateAsset(items[itemIndex], "query result asset");
                }
            }

            var nextCursor = RequireOptionalString(
                member,
                "next_cursor",
                2048,
                "query_result member");
            var truncated = UnityResDBJson.RequireBoolean(
                member,
                "truncated",
                "query_result member");
            if (truncated != (nextCursor != null))
            {
                throw new InvalidDataException("Query result truncation state is invalid.");
            }

            var errorValue = UnityResDBJson.RequireMember(member, "error", "query_result member");
            UnityResDBExternalQueryWireError error = null;
            if (errorValue != null)
            {
                var errorObject = UnityResDBJson.RequireObject(
                    errorValue,
                    "query_result member.error");
                UnityResDBJson.RequireExactMembers(
                    errorObject,
                    "query_result member.error",
                    "code",
                    "message");
                var code = RequireBoundedString(
                    errorObject,
                    "code",
                    64,
                    "query_result member.error");
                var message = RequireBoundedString(
                    errorObject,
                    "message",
                    1024,
                    "query_result member.error");
                UnityResDBExternalQueryWireProtocol.ValidatePublicError(code, message);
                if (items.Count != 0 || truncated)
                {
                    throw new InvalidDataException(
                        "Failed query result member contains items or a cursor.");
                }

                error = new UnityResDBExternalQueryWireError(code, message);
            }

            if (querySchemaVersion == 2 && error != null &&
                !memberAnalysisComplete.Value)
            {
                throw new InvalidDataException(
                    "Failed query result member cannot claim deferred graph coverage.");
            }

            return new UnityResDBExternalQueryMemberResult(
                expectedIndex,
                items,
                nextCursor,
                truncated,
                error,
                memberAnalysisComplete,
                incompleteReasons);
        }

        private static void ValidateAsset(object value, string context)
        {
            var asset = UnityResDBJson.RequireObject(value, context);
            UnityResDBJson.RequireExactMembers(
                asset,
                context,
                "completeness",
                "freshness",
                "guid",
                "last_failure_code",
                "node_kind",
                "outgoing_coverage",
                "path",
                "resource_class",
                "validity");
            RequireGuid(asset, "guid", context);
            var path = RequireBoundedString(asset, "path", 4096, context);
            if (Path.IsPathRooted(path) || path[0] == '/' ||
                path.IndexOf('\\') >= 0 || path.IndexOf(':') >= 0 ||
                path.Contains("//") || path.Split('/').Any(segment =>
                    segment == "." || segment == ".."))
            {
                throw new InvalidDataException("Query result contains an absolute or invalid path.");
            }

            RequireBoundedString(asset, "resource_class", 128, context);
            RequireBoundedString(asset, "node_kind", 64, context);
            RequireBoundedString(asset, "outgoing_coverage", 64, context);
            RequireBoundedString(asset, "validity", 64, context);
            RequireBoundedString(asset, "completeness", 64, context);
            RequireBoundedString(asset, "freshness", 64, context);
            RequireOptionalString(asset, "last_failure_code", 128, context);
        }

        private static void ValidateGraphItem(object value, int maxDepth, int itemIndex)
        {
            var context = "query graph item[" + itemIndex + "]";
            var item = UnityResDBJson.RequireObject(value, context);
            UnityResDBJson.RequireExactMembers(
                item,
                context,
                "asset",
                "depth",
                "guid",
                "relation_types",
                "target_state");
            RequireGuid(item, "guid", context);
            var depth = UnityResDBJson.RequireInteger(item, "depth", context);
            if (depth < 1 || depth > maxDepth)
            {
                throw new InvalidDataException("Query graph item depth is invalid.");
            }

            RequireBoundedString(item, "target_state", 64, context);
            var relationTypes = UnityResDBJson.RequireStringArray(
                item,
                "relation_types",
                context);
            if (relationTypes.Length > 16)
            {
                throw new InvalidDataException("Query graph item relation list is oversized.");
            }

            var assetValue = UnityResDBJson.RequireMember(item, "asset", context);
            if (assetValue != null)
            {
                ValidateAsset(assetValue, context + ".asset");
            }
        }

        private static void RequireGuid(
            IDictionary<string, object> value,
            string name,
            string context)
        {
            var guid = UnityResDBJson.RequireString(value, name, context);
            if (!UnityResDBExternalQueryBatch.IsLowerHex(guid, 32))
            {
                throw new InvalidDataException(context + "." + name + " is not a GUID.");
            }
        }

        private static string RequireBoundedString(
            IDictionary<string, object> value,
            string name,
            int maximumLength,
            string context)
        {
            var result = UnityResDBJson.RequireString(value, name, context);
            if (string.IsNullOrEmpty(result) || result.Length > maximumLength ||
                result.IndexOf('\0') >= 0)
            {
                throw new InvalidDataException(context + "." + name + " is invalid.");
            }

            return result;
        }

        private static string RequireOptionalString(
            IDictionary<string, object> value,
            string name,
            int maximumLength,
            string context)
        {
            var member = UnityResDBJson.RequireMember(value, name, context);
            if (member == null)
            {
                return null;
            }

            if (!(member is string result) || result.Length > maximumLength ||
                result.IndexOf('\0') >= 0)
            {
                throw new InvalidDataException(context + "." + name + " is invalid.");
            }

            return result.Normalize(NormalizationForm.FormC);
        }

        private static long? RequireOptionalWatermark(
            IDictionary<string, object> value,
            string name,
            string context)
        {
            if (UnityResDBJson.RequireMember(value, name, context) == null)
            {
                return null;
            }

            var result = UnityResDBJson.RequireInteger(value, name, context);
            if (result < 0 || result > 100000)
            {
                throw new InvalidDataException(context + "." + name + " is invalid.");
            }
            return result;
        }

        private static void ValidateUnityUpdateState(
            string state,
            long? observed,
            long? applied,
            string freshness,
            string[] freshnessReasons)
        {
            var valid = state == "caught_up"
                ? observed.HasValue && applied == observed
                : state == "pending"
                    ? observed.HasValue && applied.HasValue &&
                        applied.Value < observed.Value
                    : state == "unavailable" &&
                        observed.HasValue == applied.HasValue &&
                        (!observed.HasValue || applied.Value <= observed.Value);
            if (!valid ||
                state != "caught_up" && freshness == "fresh" ||
                state == "pending" &&
                    Array.IndexOf(freshnessReasons, "pending_changes") < 0 ||
                state == "unavailable" &&
                    Array.IndexOf(freshnessReasons, "unity_updates_unavailable") < 0)
            {
                throw new InvalidDataException(
                    "Query result Unity update state is inconsistent.");
            }
        }

        private static void RequireEqual(string actual, string expected, string description)
        {
            if (!string.Equals(actual, expected, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Query result " + description + " does not match.");
            }
        }
    }

    internal static class UnityResDBExternalQueryRunner
    {
        public const string ReportSchema = "unity-resdb-query-report-v1";
        public const string ReportSuite = "integration-c5-v1";

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        public static Task<UnityResDBExternalQueryRunResult> Start(
            string projectRoot,
            UnityResDBExternalProjectConfiguration configuration,
            UnityResDBExternalQueryBatch batch,
            CancellationToken cancellationToken,
            IUnityResDBExternalQueryTransport transport = null,
            string reportRootOverride = null)
        {
            if (string.IsNullOrWhiteSpace(projectRoot))
            {
                throw new ArgumentException("Unity project root is required.", nameof(projectRoot));
            }

            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            if (batch == null)
            {
                throw new ArgumentNullException(nameof(batch));
            }

            var fullProjectRoot = Path.GetFullPath(projectRoot).TrimEnd(
                Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar);
            if (!configuration.IsFormalBinding ||
                !configuration.MatchesProject(fullProjectRoot, configuration.UnityVersion))
            {
                throw new InvalidDataException(
                    "Query configuration is not the formal binding for this checkout.");
            }

            var request = UnityResDBExternalQueryWireProtocol.CreateRequest(
                configuration,
                batch);
            var selectedTransport = transport ?? new UnityResDBNamedPipeQueryTransport();
            return Task.Run(
                () => ExecuteAsync(
                    fullProjectRoot,
                    configuration,
                    batch,
                    request,
                    selectedTransport,
                    reportRootOverride,
                    cancellationToken));
        }

        private static async Task<UnityResDBExternalQueryRunResult> ExecuteAsync(
            string projectRoot,
            UnityResDBExternalProjectConfiguration configuration,
            UnityResDBExternalQueryBatch batch,
            UnityResDBExternalQueryWireRequest request,
            IUnityResDBExternalQueryTransport transport,
            string reportRootOverride,
            CancellationToken cancellationToken)
        {
            var runId = Guid.NewGuid().ToString("D");
            var startedUtc = DateTime.UtcNow;
            var stopwatch = Stopwatch.StartNew();
            var status = "succeeded";
            string errorCode = null;
            string errorMessage = null;
            UnityResDBExternalQueryWireResponse response = null;
            UnityResDBExternalQueryEnvelope envelope = null;
            var responseByteCount = 0;
            try
            {
                var responseBytes = await transport.RoundTripAsync(
                    request.PipeName,
                    request.Bytes,
                    cancellationToken).ConfigureAwait(false);
                responseByteCount = responseBytes == null ? 0 : responseBytes.Length;
                response = UnityResDBExternalQueryWireProtocol.ParseResponse(
                    responseBytes,
                    request.RequestId);
                if (!response.Ok)
                {
                    status = "failed";
                    errorCode = response.Error.Code;
                    errorMessage = response.Error.Message;
                }
                else
                {
                    envelope = UnityResDBExternalQueryEnvelopeParser.Parse(
                        response.Result,
                        configuration,
                        batch);
                }
            }
            catch (Exception) when (cancellationToken.IsCancellationRequested)
            {
                status = "cancelled";
                errorCode = "cancelled";
                errorMessage = "The Unity query test was cancelled.";
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is TimeoutException ||
                exception is UnauthorizedAccessException)
            {
                status = "failed";
                errorCode = "query_unavailable";
                errorMessage = "The project Query Manager is unavailable.";
            }
            catch (Exception exception) when (
                exception is InvalidDataException ||
                exception is ArgumentException ||
                exception is OverflowException ||
                exception is System.Text.DecoderFallbackException)
            {
                status = "failed";
                errorCode = "query_failed";
                errorMessage = "The project Query Manager returned an invalid response.";
            }
            catch (Exception)
            {
                status = "failed";
                errorCode = "query_failed";
                errorMessage = "The Unity query test failed within its bounded client operation.";
            }

            stopwatch.Stop();
            var completedUtc = DateTime.UtcNow;
            var elapsedMicroseconds = ToMicroseconds(stopwatch.ElapsedTicks);
            string jsonReportPath = null;
            string markdownReportPath = null;
            try
            {
                var paths = WriteReport(
                    projectRoot,
                    reportRootOverride,
                    runId,
                    status,
                    startedUtc,
                    completedUtc,
                    elapsedMicroseconds,
                    configuration,
                    batch,
                    request,
                    response,
                    responseByteCount,
                    envelope,
                    errorCode,
                    errorMessage);
                jsonReportPath = paths.Item1;
                markdownReportPath = paths.Item2;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidDataException ||
                exception is ArgumentException ||
                exception is OverflowException)
            {
                status = "failed";
                errorCode = "report_failed";
                errorMessage = "The query completed, but its project-local report could not be written.";
            }

            return new UnityResDBExternalQueryRunResult(
                runId,
                status,
                batch.OperationName,
                elapsedMicroseconds,
                envelope == null ? 0 : envelope.ResultCount,
                envelope == null ? 0 : envelope.TruncatedMemberCount,
                envelope == null ? null : envelope.Generation,
                envelope != null && envelope.AnalysisComplete,
                envelope == null ? null : envelope.Freshness,
                errorCode,
                errorMessage,
                jsonReportPath,
                markdownReportPath);
        }

        private static Tuple<string, string> WriteReport(
            string projectRoot,
            string reportRootOverride,
            string runId,
            string status,
            DateTime startedUtc,
            DateTime completedUtc,
            long elapsedMicroseconds,
            UnityResDBExternalProjectConfiguration configuration,
            UnityResDBExternalQueryBatch batch,
            UnityResDBExternalQueryWireRequest request,
            UnityResDBExternalQueryWireResponse response,
            int responseByteCount,
            UnityResDBExternalQueryEnvelope envelope,
            string errorCode,
            string errorMessage)
        {
            var resDbRoot = UnityResDBAtomicFile.GetDefaultResDbRoot(projectRoot);
            var reportRoot = reportRootOverride == null
                ? Path.Combine(resDbRoot, "reports", ReportSuite)
                : UnityResDBAtomicFile.RequireUnderOrEqual(
                    resDbRoot,
                    reportRootOverride,
                    "query report root override");
            reportRoot = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                reportRoot,
                "query report root");
            var runRoot = UnityResDBAtomicFile.RequireUnder(
                resDbRoot,
                Path.Combine(reportRoot, "runs", runId),
                "query report run root");
            UnityResDBAtomicFile.RequireNoReparsePointsBelow(
                runRoot,
                resDbRoot,
                "query report run root");

            var error = errorCode == null
                ? null
                : UnityResDBJson.Object(
                    UnityResDBJson.Member("code", errorCode),
                    UnityResDBJson.Member("message", errorMessage));
            var identity = UnityResDBJson.Object(
                UnityResDBJson.Member("config_hash", configuration.ConfigurationHash),
                UnityResDBJson.Member("instance_id", configuration.InstanceId),
                UnityResDBJson.Member("package_version", configuration.PackageVersion),
                UnityResDBJson.Member("project_id", configuration.ProjectId));
            var requestSummary = UnityResDBJson.Object(
                UnityResDBJson.Member("max_depth", batch.MaxDepth == 0 ? (object)null : batch.MaxDepth),
                UnityResDBJson.Member("member_count", batch.MemberCount),
                UnityResDBJson.Member("members", batch.ToReportMembers()),
                UnityResDBJson.Member("operation", batch.OperationName),
                UnityResDBJson.Member("request_bytes", request.Bytes.Length),
                UnityResDBJson.Member("require_fresh", batch.RequireFresh),
                UnityResDBJson.Member("total_result_limit", batch.TotalResultLimit),
                UnityResDBJson.Member("wire", request.Document));
            var resultSummary = UnityResDBJson.Object(
                UnityResDBJson.Member(
                    "analysis_complete",
                    envelope == null ? (object)null : envelope.AnalysisComplete),
                UnityResDBJson.Member(
                    "candidate_status",
                    envelope == null ? null : envelope.CandidateStatus),
                UnityResDBJson.Member(
                    "freshness",
                    envelope == null ? null : envelope.Freshness),
                UnityResDBJson.Member(
                    "freshness_reasons",
                    envelope == null
                        ? (object)new List<object>()
                        : UnityResDBJson.Array(envelope.FreshnessReasons)),
                UnityResDBJson.Member(
                    "generation",
                    envelope == null ? null : envelope.Generation),
                UnityResDBJson.Member(
                    "result_count",
                    envelope == null ? 0 : envelope.ResultCount),
                UnityResDBJson.Member(
                    "truncated_member_count",
                    envelope == null ? 0 : envelope.TruncatedMemberCount),
                UnityResDBJson.Member(
                    "wire",
                    response == null ? null : response.Document));
            var report = UnityResDBJson.Object(
                UnityResDBJson.Member("completed_utc", FormatUtc(completedUtc)),
                UnityResDBJson.Member("elapsed_us", elapsedMicroseconds),
                UnityResDBJson.Member("error", error),
                UnityResDBJson.Member("identity", identity),
                UnityResDBJson.Member("request", requestSummary),
                UnityResDBJson.Member(
                    "response_bytes",
                    responseByteCount),
                UnityResDBJson.Member("result", resultSummary),
                UnityResDBJson.Member("run_id", runId),
                UnityResDBJson.Member("schema", ReportSchema),
                UnityResDBJson.Member("started_utc", FormatUtc(startedUtc)),
                UnityResDBJson.Member("status", status));

            var jsonPath = Path.Combine(runRoot, "report.json");
            var markdownPath = Path.Combine(runRoot, "report.md");
            UnityResDBAtomicFile.WriteNew(
                resDbRoot,
                jsonPath,
                UnityResDBJson.Serialize(report, appendLf: true));
            UnityResDBAtomicFile.WriteNew(
                resDbRoot,
                markdownPath,
                Utf8.GetBytes(CreateMarkdown(
                    status,
                    startedUtc,
                    completedUtc,
                    elapsedMicroseconds,
                    configuration,
                    batch,
                    responseByteCount,
                    envelope,
                    errorCode,
                    errorMessage)));
            return Tuple.Create(jsonPath, markdownPath);
        }

        private static string CreateMarkdown(
            string status,
            DateTime startedUtc,
            DateTime completedUtc,
            long elapsedMicroseconds,
            UnityResDBExternalProjectConfiguration configuration,
            UnityResDBExternalQueryBatch batch,
            int responseByteCount,
            UnityResDBExternalQueryEnvelope envelope,
            string errorCode,
            string errorMessage)
        {
            var builder = new StringBuilder();
            builder.AppendLine("# Unity ResDB Query Report");
            builder.AppendLine();
            AppendBullet(builder, "Status", status);
            AppendBullet(builder, "Operation", batch.OperationName);
            AppendBullet(builder, "Started UTC", FormatUtc(startedUtc));
            AppendBullet(builder, "Completed UTC", FormatUtc(completedUtc));
            AppendBullet(
                builder,
                "Elapsed",
                (elapsedMicroseconds / 1000d).ToString("0.###", CultureInfo.InvariantCulture) + " ms");
            AppendBullet(builder, "Members", batch.MemberCount.ToString(CultureInfo.InvariantCulture));
            AppendBullet(
                builder,
                "Total result limit",
                batch.TotalResultLimit.ToString(CultureInfo.InvariantCulture));
            if (UnityResDBExternalQueryOperations.IsGraph(batch.Operation))
            {
                AppendBullet(builder, "Maximum depth", batch.MaxDepth.ToString(CultureInfo.InvariantCulture));
            }

            AppendBullet(builder, "Require fresh", batch.RequireFresh ? "true" : "false");
            AppendBullet(builder, "Project ID", configuration.ProjectId);
            AppendBullet(
                builder,
                "Generation",
                envelope == null ? "unavailable" : envelope.Generation);
            AppendBullet(
                builder,
                "Analysis complete",
                envelope == null ? "unavailable" : envelope.AnalysisComplete ? "true" : "false");
            if (envelope != null && envelope.QuerySchemaVersion == 2)
            {
                AppendBullet(builder, "Coverage policy", envelope.CoveragePolicy);
            }
            AppendBullet(
                builder,
                "Freshness",
                envelope == null ? "unavailable" : envelope.Freshness);
            AppendBullet(
                builder,
                "Response bytes",
                responseByteCount.ToString(CultureInfo.InvariantCulture));

            if (errorCode != null)
            {
                builder.AppendLine();
                builder.AppendLine("## Error");
                builder.AppendLine();
                AppendBullet(builder, "Code", errorCode);
                AppendBullet(builder, "Message", errorMessage);
            }

            builder.AppendLine();
            builder.AppendLine("## Members");
            for (var index = 0; index < batch.MemberCount; index++)
            {
                builder.AppendLine();
                builder.AppendLine("### " + index.ToString(CultureInfo.InvariantCulture));
                builder.AppendLine();
                AppendBullet(builder, "Input", batch.GetMember(index));
                if (envelope == null)
                {
                    continue;
                }

                var member = envelope.Results[index];
                AppendBullet(
                    builder,
                    "Items",
                    member.Items.Count.ToString(CultureInfo.InvariantCulture));
                AppendBullet(builder, "Truncated", member.Truncated ? "true" : "false");
                if (member.AnalysisComplete.HasValue)
                {
                    AppendBullet(builder, "Analysis complete",
                        member.AnalysisComplete.Value ? "true" : "false");
                    if (member.IncompleteReasons.Length != 0)
                    {
                        AppendBullet(builder, "Incomplete reasons",
                            string.Join(", ", member.IncompleteReasons));
                    }
                }
                if (member.NextCursor != null)
                {
                    AppendBullet(builder, "Next cursor", member.NextCursor);
                }

                if (member.Error != null)
                {
                    AppendBullet(builder, "Member error", member.Error.Code + ": " + member.Error.Message);
                    continue;
                }

                if (UnityResDBExternalQueryOperations.IsGraph(batch.Operation))
                {
                    AppendGraphTable(builder, member.Items);
                }
                else
                {
                    AppendAssetTable(builder, member.Items);
                }
            }

            return builder.ToString();
        }

        private static void AppendAssetTable(StringBuilder builder, IList<object> items)
        {
            if (items.Count == 0)
            {
                return;
            }

            builder.AppendLine();
            builder.AppendLine("| GUID | Path | Class | Node | Coverage | Validity | Completeness | Freshness |");
            builder.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- |");
            foreach (var itemValue in items)
            {
                var item = (IDictionary<string, object>)itemValue;
                builder.AppendLine("| " + Cell(item["guid"]) + " | " +
                    Cell(item["path"]) + " | " +
                    Cell(item["resource_class"]) + " | " +
                    Cell(item["node_kind"]) + " | " +
                    Cell(item["outgoing_coverage"]) + " | " +
                    Cell(item["validity"]) + " | " +
                    Cell(item["completeness"]) + " | " +
                    Cell(item["freshness"]) + " |");
            }
        }

        private static void AppendGraphTable(StringBuilder builder, IList<object> items)
        {
            if (items.Count == 0)
            {
                return;
            }

            builder.AppendLine();
            builder.AppendLine("| Depth | GUID | Path | Target state | Relations |");
            builder.AppendLine("| ---: | --- | --- | --- | --- |");
            foreach (var itemValue in items)
            {
                var item = (IDictionary<string, object>)itemValue;
                var asset = item["asset"] as IDictionary<string, object>;
                var relationValues = (IList<object>)item["relation_types"];
                var relations = new List<string>(relationValues.Count);
                foreach (var relation in relationValues)
                {
                    relations.Add(Convert.ToString(relation, CultureInfo.InvariantCulture));
                }

                builder.AppendLine("| " + Cell(item["depth"]) + " | " +
                    Cell(item["guid"]) + " | " +
                    Cell(asset == null ? null : asset["path"]) + " | " +
                    Cell(item["target_state"]) + " | " +
                    Cell(string.Join(", ", relations.ToArray())) + " |");
            }
        }

        private static void AppendBullet(StringBuilder builder, string name, string value)
        {
            builder.AppendLine("- " + name + ": `" + Inline(value) + "`");
        }

        private static string Inline(string value)
        {
            return (value ?? string.Empty)
                .Replace("`", "'")
                .Replace("\r", " ")
                .Replace("\n", " ");
        }

        private static string Cell(object value)
        {
            return Convert.ToString(value, CultureInfo.InvariantCulture)
                .Replace("|", "\\|")
                .Replace("\r", " ")
                .Replace("\n", " ");
        }

        private static string FormatUtc(DateTime value)
        {
            return value.ToUniversalTime().ToString(
                "yyyy-MM-dd'T'HH:mm:ss.fff'Z'",
                CultureInfo.InvariantCulture);
        }

        private static long ToMicroseconds(long elapsedTicks)
        {
            return checked((long)Math.Round(
                elapsedTicks * 1000000d / Stopwatch.Frequency,
                MidpointRounding.AwayFromZero));
        }
    }
}
