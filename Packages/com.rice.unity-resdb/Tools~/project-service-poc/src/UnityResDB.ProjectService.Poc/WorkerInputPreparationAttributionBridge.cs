#if RESDB_PROVIDER_VALIDATION_HARNESS
using Stable = Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.ProjectService;

internal static partial class IndexWorkerProcess
{
    internal static async Task<WorkerInputPreparationAttribution.Observation> MeasureWorkerInputPreparation(
        IndexWorkerSourceResolver resolver, ManifestRecord record,
        WorkerInputPreparationAttribution.Input expected, CancellationToken token)
    {
        var observation=new WorkerInputPreparationAttribution.Observation();
        WorkerInputPreparationAttribution.Set(observation);
        try
        {
            var resolved=resolver.Resolve(record);
            using var gate=new SemaphoreSlim(1);
            var settings=IndexWorkerV4PinnedSettings.FromHandoff(IndexWorkerPreviewProfileComposer.Compose(
                IndexWorkerParallelSettingsDocument.CreateDefault("16600000-0000-4000-8000-000000000001")));
            var metrics=new IndexWorkerRuntimeMetrics(false);
            var stableReader=new Stable.StableFileReader();
            var metaAdapter=new Stable.MetaYamlAdapter();
            var executor=new IndexWorkerDocumentRangeV4Executor(gate);
            OrdinaryYamlPreparation preparation;
            using(WorkerInputPreparationAttribution.Measure("P"))
                preparation=await PrepareYamlRouteAsync(stableReader,metaAdapter,
                    record,resolved.SourcePath,executor,settings,metrics,token).ConfigureAwait(false);
            using(preparation)
            {
                WorkerInputPreparationAttribution.Require(preparation.Route.OrdinaryRouteSelected && !preparation.Route.ParallelAttemptAdmitted && preparation.ExternalObjectEdges.Count==0,"task166_ordinary_route");
                // The real completion requires prefix replay even when no Provider is executed.
                _=preparation.SourceSession.OpenReaderAfterPrefix();
                var identity=CompleteOrdinaryIdentity(record,resolved.SourcePath,preparation,metrics,token);
                WorkerInputPreparationAttribution.Require(identity.Guid==expected.Guid && identity.SourcePath==expected.Logical && identity.SourceSha256==expected.SourceHash && identity.MetaSha256==expected.MetaHash && identity.SourceLength==expected.SourceBytes,"task166_identity_completion");
            }
            return observation;
        }
        finally { WorkerInputPreparationAttribution.Set(null); }
    }
}
#endif
