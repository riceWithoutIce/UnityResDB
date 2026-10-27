#if RESDB_PROVIDER_VALIDATION_HARNESS
using System.Diagnostics;
using Stable = Rice.UnityResDB.StableReader;
namespace Rice.UnityResDB.ProjectService;
internal static partial class IndexWorkerProcess
{
    internal static async Task PairedPrepareComplete(IndexWorkerSourceResolver resolver, ManifestRecord record,
        WorkerInputPreparationAttribution.Input expected, PairedPathObservationScreening.Observation observation,
        CancellationToken token)
    {
        using var gate = new SemaphoreSlim(1);
        var settings = IndexWorkerV4PinnedSettings.FromHandoff(IndexWorkerPreviewProfileComposer.Compose(
            IndexWorkerParallelSettingsDocument.CreateDefault("16700000-0000-4000-8000-000000000001")));
        var metrics = new IndexWorkerRuntimeMetrics(false);
        var reader = new Stable.StableFileReader();
        var adapter = new Stable.MetaYamlAdapter();
        var executor = new IndexWorkerDocumentRangeV4Executor(gate);
        var start = Stopwatch.GetTimestamp();
        ResolvedWorkerSource resolved;
        using (PairedPathObservationScreening.Measure(observation))
            resolved = resolver.Resolve(record);
        observation.R = Stopwatch.GetTimestamp() - start;
        start = Stopwatch.GetTimestamp();
        using (var preparation = await PrepareYamlRouteAsync(reader, adapter, record, resolved.SourcePath,
                   executor, settings, metrics, token).ConfigureAwait(false))
        {
            WorkerInputPreparationAttribution.Require(preparation.Route.OrdinaryRouteSelected &&
                !preparation.Route.ParallelAttemptAdmitted && preparation.ExternalObjectEdges.Count == 0, "task167_ordinary_route");
            _ = preparation.SourceSession.OpenReaderAfterPrefix();
            var identity = CompleteOrdinaryIdentity(record, resolved.SourcePath, preparation, metrics, token);
            WorkerInputPreparationAttribution.Require(identity.Guid == expected.Guid && identity.SourcePath == expected.Logical &&
                identity.SourceSha256 == expected.SourceHash && identity.MetaSha256 == expected.MetaHash &&
                identity.SourceLength == expected.SourceBytes, "task167_identity_completion");
        }
        observation.P = Stopwatch.GetTimestamp() - start;
        WorkerInputPreparationAttribution.Require(resolved.SourcePath == observation.Physical, "task167_resolved_path");
    }
}
#endif
