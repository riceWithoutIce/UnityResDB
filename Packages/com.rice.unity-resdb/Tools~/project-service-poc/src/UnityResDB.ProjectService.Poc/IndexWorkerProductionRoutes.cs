using Aggregator = Rice.UnityResDB.FactAggregator;
using StableReader = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal static class IndexWorkerProductionRouteOwners
{
    public const string IdentityOnly = "index_worker/identity_only";
    public const string OrdinaryYaml = "index_worker/ordinary_yaml";
    public const string LargeYamlV4 = "index_worker/large_yaml_v4";
    public const string DeferredLargeYaml = "index_worker/deferred_large_yaml";
}

internal sealed record IndexWorkerProductionRouteResult(
    string Owner,
    string ResourceClass)
{
    internal StartupRouteWork? DiagnosticWork { get; init; }
}

internal static class IndexWorkerProductionRoutePolicy
{
    private static bool IsSceneOrPrefab(string logicalPath) =>
        string.Equals(Path.GetExtension(logicalPath), ".unity", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(Path.GetExtension(logicalPath), ".prefab", StringComparison.OrdinalIgnoreCase);

    internal static bool IsDeferred(ManifestRecord record, bool deferLargeYaml) =>
        record.ResourceClass is not ("code_target" or "opaque") && deferLargeYaml &&
        record.SourceFingerprint != null &&
        record.SourceFingerprint.Length >= IndexWorkerAttemptSettingsHandoff.PreviewActivationThresholdBytes &&
        IsSceneOrPrefab(record.LogicalPath);

    internal static string PredictOwner(ManifestRecord? record, string classification,
        IndexWorkerAttemptSettingsHandoff settings, bool deferLargeYaml)
    {
        if (classification is "code_target" or "opaque")
            return IndexWorkerProductionRouteOwners.IdentityOnly;
        if (record != null && IsDeferred(record, deferLargeYaml))
            return IndexWorkerProductionRouteOwners.DeferredLargeYaml;
        if (record?.SourceFingerprint != null && settings.Mode == IndexWorkerAttemptSettingsHandoff.AutomaticMode &&
            record.SourceFingerprint.Length >= settings.ParallelActivationThresholdBytes && IsSceneOrPrefab(record.LogicalPath))
            return IndexWorkerProductionRouteOwners.LargeYamlV4;
        return IndexWorkerProductionRouteOwners.OrdinaryYaml;
    }
}

internal static partial class IndexWorkerProcess
{
    internal static async ValueTask<IndexWorkerProductionRouteResult?>
        ExecuteProductionRouteAsync(
            ProjectServicePaths projectPaths,
            IndexWorkerRequest request,
            IndexWorkerSourceResolver resolver,
            Aggregator.SingleWriterFactAggregator aggregator,
            Aggregator.AggregatorLimits limits,
            StableReader.StableFileReader stableFileReader,
            StableReader.MetaYamlAdapter metaAdapter,
            StableReader.MetaFirstCoordinator stableCoordinator,
            StableReader.IdentityOnlyAssetReader identityOnlyReader,
            IndexWorkerResourceGuard guard,
            IndexWorkerDocumentRangeV4Executor v4Executor,
            IndexWorkerV4ReceiptStore v4Receipts,
            string v4EngineBinaryHash,
            IndexWorkerRuntimeMetrics metrics,
            ManifestRecord record,
            bool replaceExisting,
            CancellationToken cancellationToken,
            bool deferLargeYaml = false)
    {
        ArgumentNullException.ThrowIfNull(record);
        if (request.FormalBase != null)
            return await ExecuteFormalResourceAsync(request, aggregator, limits, stableFileReader,
                metrics, record, cancellationToken).ConfigureAwait(false);
        if (record.State != ManifestRecordState.Indexed)
        {
            return null;
        }

        string? failureRoute = null;
        try
        {
        var resolved = resolver.Resolve(record);
        if (IsIdentityOnlyResourceClass(record.ResourceClass))
        {
            failureRoute = IndexWorkerProductionRouteOwners.IdentityOnly;
            using var identityRouteCost = metrics.BeginRoute(
                IndexWorkerProductionRouteOwners.IdentityOnly,
                0,
                record.MetaFingerprint!.Length);
            guard.AdmitInput(
                sourceBytes: 0,
                metaBytes: record.MetaFingerprint!.Length);
            var outcome = await ReadIdentityOnlyPairAsync(
                identityOnlyReader,
                record,
                resolved.SourcePath,
                metrics,
                cancellationToken).ConfigureAwait(false);
            var identity = CreateIdentity(record, outcome.Node!);
            Aggregator.AggregatorMessage identityMessage = replaceExisting
                ? new Aggregator.AssetIdentityReplaced(identity)
                : new Aggregator.AssetIdentityAccepted(identity);
            await aggregator.PublishAsync(identityMessage, cancellationToken)
                .ConfigureAwait(false);
            metrics.RecordIdentity();

            if (outcome.Node!.ExternalObjectEdges.Count != 0)
            {
                metrics.RecordProviderAttempt();
                await PublishMetaFactsAsync(
                    aggregator,
                    limits.FactBatchLimits,
                    request.JobId,
                    record,
                    outcome.Node.ExternalObjectEdges,
                    cancellationToken).ConfigureAwait(false);
            }

            metrics.RecordDiagnosticFacts(outcome.Node!.ExternalObjectEdges.Count);
            identityRouteCost.Complete();
            return new IndexWorkerProductionRouteResult(
                IndexWorkerProductionRouteOwners.IdentityOnly,
                record.ResourceClass);
        }

        var ownerHint = IndexWorkerProductionRoutePolicy.IsDeferred(record, deferLargeYaml)
            ? IndexWorkerProductionRouteOwners.DeferredLargeYaml
            : IndexWorkerProductionRouteOwners.OrdinaryYaml;
        if (ownerHint == IndexWorkerProductionRouteOwners.DeferredLargeYaml)
        {
            failureRoute = IndexWorkerProductionRouteOwners.DeferredLargeYaml;
            using var deferredRouteCost = metrics.BeginRoute(
                IndexWorkerProductionRouteOwners.DeferredLargeYaml,
                record.SourceFingerprint!.Length,
                record.MetaFingerprint!.Length);
            guard.AdmitInput(
                sourceBytes: 0,
                metaBytes: record.MetaFingerprint!.Length);
            var outcome = await ReadIdentityOnlyPairAsync(
                identityOnlyReader,
                record,
                resolved.SourcePath,
                metrics,
                cancellationToken).ConfigureAwait(false);
            var node = outcome.Node ?? throw new IndexWorkerContractException(
                "deferred_identity_missing",
                "Deferred YAML identity evidence is missing.");
            var identity = CreateDeferredIdentity(record, node);
            Aggregator.AggregatorMessage identityMessage = replaceExisting
                ? new Aggregator.AssetIdentityReplaced(identity)
                : new Aggregator.AssetIdentityAccepted(identity);
            await aggregator.PublishAsync(identityMessage, cancellationToken)
                .ConfigureAwait(false);
            metrics.RecordIdentity();

            if (node.ExternalObjectEdges.Count != 0)
            {
                metrics.RecordProviderAttempt();
                await PublishMetaFactsAsync(
                    aggregator,
                    limits.FactBatchLimits,
                    request.JobId,
                    record,
                    node.ExternalObjectEdges,
                    cancellationToken).ConfigureAwait(false);
            }

            var attemptId = request.JobId + "-deferred-" + record.Guid;
            await aggregator.PublishAsync(new Aggregator.ProviderFileStarted(
                attemptId,
                record.LogicalPath,
                record.Guid!,
                "unity_yaml_deferred_v1",
                "large_yaml_policy_v1"), cancellationToken).ConfigureAwait(false);
            metrics.RecordProviderAttempt();
            await aggregator.PublishAsync(new Aggregator.ProviderFileFailed(
                attemptId,
                record.LogicalPath,
                SourceEpochWorkerFastHandoff.DeferredLargeYamlReason,
                "Large Unity YAML is explicitly deferred by Full Rebuild v1 policy.",
                Cancelled: false,
                ProvisionalBatchCount: 0,
                ProvisionalFactCount: 0,
                new Aggregator.ProviderAttemptEvidence(0, 0, 0)),
                cancellationToken).ConfigureAwait(false);
            metrics.RecordDiagnosticFacts(node.ExternalObjectEdges.Count);
            deferredRouteCost.Complete();
            return new IndexWorkerProductionRouteResult(
                IndexWorkerProductionRouteOwners.DeferredLargeYaml,
                record.ResourceClass);
        }

        guard.AdmitInput(
            record.SourceFingerprint!.Length,
            record.MetaFingerprint!.Length);
        using var preparation = await PrepareYamlRouteAsync(
            stableFileReader,
            metaAdapter,
            record,
            resolved.SourcePath,
            v4Executor,
            v4Receipts.Settings,
            metrics,
            cancellationToken).ConfigureAwait(false);
        if (preparation.Route.ParallelAttemptAdmitted)
        {
            failureRoute = IndexWorkerProductionRouteOwners.LargeYamlV4;
            using var largeRouteCost = metrics.BeginRoute(
                IndexWorkerProductionRouteOwners.LargeYamlV4,
                record.SourceFingerprint.Length,
                record.MetaFingerprint.Length);
            preparation.Dispose();
            metrics.ParserStarted();
            try
            {
                var outcome = await ReadStablePairAsync(
                    stableCoordinator,
                    record,
                    resolved.SourcePath,
                    metrics,
                    cancellationToken).ConfigureAwait(false);
                var identity = CreateIdentity(record, outcome.Node!);
                Aggregator.AggregatorMessage identityMessage = replaceExisting
                    ? new Aggregator.AssetIdentityReplaced(identity)
                    : new Aggregator.AssetIdentityAccepted(identity);
                await aggregator.PublishAsync(identityMessage, cancellationToken)
                    .ConfigureAwait(false);
                metrics.RecordIdentity();

                if (outcome.Node!.ExternalObjectEdges.Count != 0)
                {
                    metrics.RecordProviderAttempt();
                    await PublishMetaFactsAsync(
                        aggregator,
                        limits.FactBatchLimits,
                        request.JobId,
                        record,
                        outcome.Node.ExternalObjectEdges,
                        cancellationToken).ConfigureAwait(false);
                }

                metrics.RecordProviderAttempt();
                await PublishUnityYamlFactsAsync(
                    aggregator,
                    limits.FactBatchLimits,
                    request,
                    record,
                    resolved.SourcePath,
                    projectPaths.ProjectRoot,
                    outcome.Node,
                    preparation.Route.AdmissionHandoff ??
                        throw new IndexWorkerContractException(
                            "index_worker_v4_admission_handoff_missing",
                            "A pre-admitted v4 route has no source-bound admission handoff."),
                    outcome.SourceSeal!,
                    outcome.MetaSeal!,
                    outcome.Telemetry.BytesRead,
                    guard,
                    v4Executor,
                    v4Receipts,
                    v4EngineBinaryHash,
                    cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                metrics.ParserStopped();
            }

            largeRouteCost.Complete();
            return new IndexWorkerProductionRouteResult(
                IndexWorkerProductionRouteOwners.LargeYamlV4,
                record.ResourceClass);
        }

        failureRoute = IndexWorkerProductionRouteOwners.OrdinaryYaml;
        using var routeCost = metrics.BeginRoute(
            IndexWorkerProductionRouteOwners.OrdinaryYaml,
            record.SourceFingerprint.Length,
            record.MetaFingerprint.Length);
        using var readMeasurement = new OrdinaryProviderReadMeasurement(
            preparation.SourceSession,
            metrics);
        var provisional = new Aggregator.ProvisionalAssetIdentityInput(
            record.Guid!,
            record.LogicalPath,
            record.ResourceClass,
            Aggregator.AssetNodeKind.Structured,
            Aggregator.OutgoingCoverageKind.Structured,
            preparation.MetaSha256,
            record.SourceFingerprint.Length);
        Aggregator.AggregatorMessage provisionalMessage = replaceExisting
            ? new Aggregator.ProvisionalAssetIdentityReplaced(provisional)
            : new Aggregator.ProvisionalAssetIdentityAccepted(provisional);
        await aggregator.PublishAsync(provisionalMessage, cancellationToken)
            .ConfigureAwait(false);
        metrics.RecordIdentity();
        v4Receipts.RecordDecision(
            record.LogicalPath,
            record.Guid!,
            preparation.Route);
        metrics.RecordProviderAttempt();
        metrics.ParserStarted();
        try
        {
            await PublishOrdinaryYamlFactsAsync(
                aggregator,
                limits.FactBatchLimits,
                request,
                record,
                resolved.SourcePath,
                resolved.SyntheticYamlReadDelayMilliseconds,
                preparation,
                metrics,
                cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            metrics.ParserStopped();
        }

        routeCost.Complete();
        return new IndexWorkerProductionRouteResult(
            IndexWorkerProductionRouteOwners.OrdinaryYaml,
            record.ResourceClass);
        }
        catch (Exception exception)
        {
            FullRebuildFailureDiagnostics.Attach(exception,
                FastFullRebuildStageNames.ParsingProvider, failureRoute, record.LogicalPath);
            throw;
        }
    }
}
