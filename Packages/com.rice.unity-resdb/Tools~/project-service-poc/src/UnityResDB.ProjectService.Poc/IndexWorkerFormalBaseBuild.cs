using System.Security.Cryptography;
using System.Text.Json;
using Aggregator = Rice.UnityResDB.FactAggregator;
using StableReader = Rice.UnityResDB.StableReader;
using Provider = Rice.UnityResDB.UnityYamlProvider;

namespace Rice.UnityResDB.ProjectService;

internal sealed record IndexWorkerFormalBaseHandoff(string ProjectId, string InstanceId,
    string ConfigHash, string BuildEpoch, string[] ResourceTypes, string[] Roots, string[] Exclusions,
    string ManifestDescriptorSha256, string ManifestScopeHash)
{
    internal void Validate(IndexWorkerRequest request)
    {
        Aggregator.FormalBaseValidation.RequireRunIdentity(ProjectId, InstanceId, ConfigHash, BuildEpoch);
        if (request.Plan.Mode != ManifestReconcileMode.Full || request.Plan.TargetPaths.Count != 0 ||
            request.Plan.SubtreePrefixes.Count != 0 || request.Plan.PackageReplacementRoots.Count != 0 ||
            !request.RequireCompleteCandidate || request.Limits.ParserConcurrency != 1 ||
            request.AttemptSettings.ProjectId != ProjectId ||
            ResourceTypes == null || !ResourceTypes.SequenceEqual(new[] { "Material", "Animation" }) ||
            Roots == null || Roots.Length is < 1 or > 256 || Exclusions == null || Exclusions.Length > 256 ||
            Roots.Concat(Exclusions).Any(p => !Aggregator.FormalBaseCoverage.IsLogicalRoot(p)) ||
            Roots.Distinct(StringComparer.OrdinalIgnoreCase).Count() != Roots.Length ||
            Exclusions.Distinct(StringComparer.OrdinalIgnoreCase).Count() != Exclusions.Length ||
            Roots.Any(r => !request.SourceRoots.Any(s => r == s.LogicalRoot || r.StartsWith(s.LogicalRoot + "/", StringComparison.Ordinal))) ||
            ManifestDescriptorSha256 != request.ManifestReceipt.DescriptorSha256 ||
            ManifestScopeHash != request.ManifestReceipt.ScopeHash)
            throw new ProjectServiceContractException("formal_base_handoff_invalid", "Formal v5 requires a bound Full-only Material/Animation handoff and parser concurrency one.");
    }
}

internal sealed record IndexWorkerFormalBaseSummary(string PayloadKind, string BuildEpoch,
    Aggregator.FormalBaseCoverage? Coverage, int SealSourceReads, int SealMetaReads, int ParserSourceReads,
    int ParserMetaReads, int Facts, int Diagnostics, int Deferred, int MetaGraphFacts)
{
    public string? ActiveObservationFailure { get; init; }
    public string? ActivePointerBeforeSha256 { get; init; }
    public string? ActivePointerAfterSha256 { get; init; }
    internal static IndexWorkerFormalBaseSummary Empty(IndexWorkerFormalBaseHandoff h) =>
        new("resdb-base-payload-v1", h.BuildEpoch, null, 0, 0, 0, 0, 0, 0, 0, 0);
    internal void Validate(bool published)
    {
        ExternalControlProtocol.RequireUuidV4(BuildEpoch, "build_epoch");
        if (PayloadKind != "resdb-base-payload-v1" || new[] { SealSourceReads, SealMetaReads,
            ParserSourceReads, ParserMetaReads, Facts, Diagnostics, Deferred, MetaGraphFacts }.Any(n => n < 0) ||
            published && Coverage == null)
            throw new InvalidDataException("formal_base_worker_summary_invalid");
        Coverage?.Validate(Aggregator.ResourceBaseStorageProfile.Formal);
    }
}

internal sealed record IndexWorkerFormalSeal(ManifestRecord Record, string PhysicalPath,
    Aggregator.FormalBaseIdentity Identity, string MetaHash);

internal sealed class IndexWorkerFormalBuildState(IndexWorkerFormalBaseHandoff handoff)
{
    internal IndexWorkerFormalBaseSummary Summary = IndexWorkerFormalBaseSummary.Empty(handoff);
    internal readonly Dictionary<string, IndexWorkerFormalSeal> Seals = new(StringComparer.Ordinal);
    internal readonly List<object> Attempts = new();
    internal Aggregator.FormalBaseWriteContext? Context;
    internal void Save(IndexWorkerPaths paths)
    {
        var path = Path.ChangeExtension(paths.ResultPath, "formal-build-audit.json");
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new { Summary, Context,
            Seals = Seals.Values.OrderBy(s => s.Record.LogicalPath, StringComparer.Ordinal).ToArray(), Attempts },
            new JsonSerializerOptions { WriteIndented = true });
        if (bytes.Length > 32 * 1024 * 1024) throw new InvalidDataException("formal_base_audit_limit");
        var temporary = path + ".tmp";
        File.WriteAllBytes(temporary, bytes); File.Move(temporary, path, true);
    }
}

internal static partial class IndexWorkerProcess
{
    // Observe schema failures explicitly. The legacy observer intentionally catches
    // InvalidDataException and must never be used for formal worker terminals.
    private static string? ReadWorkerActiveGeneration(ProjectServicePaths project, IndexWorkerPaths paths,
        IndexWorkerRequest request)
    {
        if (request.FormalBase == null) return TryReadActiveGeneration(project, paths);
        var active = Path.Combine(paths.PublicationRoot, "active-generation.json");
        if (!File.Exists(active)) return null;
        using var stream = new FileStream(active, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        if (stream.Length > 1024 * 1024) throw new InvalidDataException("formal_base_active_control_limit");
        using var document = JsonDocument.Parse(stream);
        var generation = document.RootElement.GetProperty("generation").GetString()!;
        Aggregator.ImmutableGenerationPublisher.RequireBaseGeneration(generation);
        return generation;
    }

    private static string? ObserveWorkerActiveGeneration(ProjectServicePaths project, IndexWorkerPaths paths,
        IndexWorkerRequest request, IndexWorkerRuntimeMetrics metrics, bool before = false)
    {
        if (request.FormalBase == null) return TryReadActiveGeneration(project, paths);
        var state = metrics.FormalBuild!;
        try
        {
            var active = Path.Combine(paths.PublicationRoot, "active-generation.json");
            var hash = File.Exists(active) ? FormalHash(ReadFormalBounded(active, 1024 * 1024, CancellationToken.None)) : null;
            state.Summary = before ? state.Summary with { ActivePointerBeforeSha256 = hash } :
                state.Summary with { ActivePointerAfterSha256 = hash };
            return ReadWorkerActiveGeneration(project, paths, request);
        }
        catch (Exception error) when (error is IOException or InvalidDataException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            state.Summary = state.Summary with { ActiveObservationFailure = error.GetType().Name + ":" + error.Message };
            return null; // Explicit failed observation in v5, distinct from absent active.
        }
    }

    private static string? RequireFormalActive(ProjectServicePaths project, IndexWorkerPaths paths,
        IndexWorkerRequest request, CancellationToken token)
    {
        var observed = ReadWorkerActiveGeneration(project, paths, request);
        if (observed == null) return null;
        var h = request.FormalBase!;
        try
        {
            using var session = FormalResourceBaseQuerySession.OpenActive(paths.PublicationRoot,
                h.ProjectId, h.InstanceId, h.ConfigHash, token);
            return session.Generation;
        }
        catch (InvalidDataException error) when (error.Message == "formal_base_schema_or_identity_invalid")
        {
            if (FormalBaseScopeHandover.IsRetained(paths.PublicationRoot, h.ProjectId, h.InstanceId, h.ConfigHash, token)) return null;
            throw;
        }
    }

    private static bool FormalInScope(string path, IndexWorkerFormalBaseHandoff h) =>
        h.Roots.Any(r => path.StartsWith(r + "/", StringComparison.Ordinal)) &&
        !h.Exclusions.Any(r => path == r || path.StartsWith(r + "/", StringComparison.Ordinal));

    private static string? FormalType(string path) => path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase) ? "Material" :
        path.EndsWith(".anim", StringComparison.OrdinalIgnoreCase) ? "Animation" : null;

    private static byte[] ReadFormalBounded(string path, long limit, CancellationToken token)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length > limit) throw new IndexWorkerContractException("formal_base_input_limit", "Formal Base source/meta capability exceeded.");
        using var output = new MemoryStream(); var buffer = new byte[8192]; int count;
        while ((count = stream.Read(buffer)) != 0)
        {
            token.ThrowIfCancellationRequested();
            if (output.Length + count > limit) throw new IndexWorkerContractException("formal_base_input_limit", "Formal Base read capability exceeded.");
            output.Write(buffer, 0, count);
        }
        return output.ToArray();
    }
    private static string FormalHash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static List<ManifestRecord> SelectFormalRecords(IEnumerable<ManifestRecord> records,
        IndexWorkerFormalBaseHandoff handoff, CancellationToken token, out int excluded)
    {
        var selected = new List<ManifestRecord>(); excluded = 0; long total = 0;
        var guids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var record in records)
        {
            token.ThrowIfCancellationRequested();
            if (!FormalInScope(record.LogicalPath, handoff)) continue;
            if (FormalType(record.LogicalPath) == null)
            {
                if (record.State == ManifestRecordState.Indexed) excluded = checked(excluded + 1);
                continue;
            }
            if (record.State != ManifestRecordState.Indexed || record.SourceFingerprint == null ||
                record.MetaFingerprint == null || record.Guid == null || record.FailureCode != null)
                throw new IndexWorkerContractException("formal_base_manifest_not_indexed", "Selected formal resource has no complete Manifest identity.");
            if (!guids.Add(record.Guid)) throw new IndexWorkerContractException("formal_base_guid_conflict", "Selected formal GUID conflicts.");
            if (!paths.Add(record.LogicalPath)) throw new IndexWorkerContractException("formal_base_path_conflict", "Selected formal path conflicts.");
            if (selected.Count == Provider.UnityYamlFormalBaseProducer.MaximumResources ||
                record.SourceFingerprint.Length > Provider.UnityYamlFormalBaseProducer.MaximumSourceBytes ||
                record.MetaFingerprint.Length > Provider.UnityYamlFormalBaseProducer.MaximumMetaBytes ||
                (total = checked(total + record.SourceFingerprint.Length)) > Provider.UnityYamlFormalBaseProducer.MaximumTotalSourceBytes)
                throw new IndexWorkerContractException("formal_base_input_limit", "Formal Base bounded input capability exceeded.");
            selected.Add(record);
        }
        return selected;
    }

    private static async Task<IndexWorkerResult> ExecuteFormalBaseBuildAsync(ProjectServicePaths project,
        IndexWorkerPaths paths, IndexWorkerRequest request, IndexWorkerHeartbeat heartbeat,
        IndexWorkerResourceGuard guard, IndexWorkerDocumentRangeV4Executor v4Executor,
        IndexWorkerV4ReceiptStore receipts, string engineHash, IndexWorkerRuntimeMetrics metrics,
        IndexJobPhaseTimer? timer, int recovered, CancellationToken token)
    {
        var state = metrics.FormalBuild!; var h = request.FormalBase!;
        var published = false;
        try
        {
            // A pre-existing marker is observed synchronously before any input work.
            if (File.Exists(paths.CancelPath)) throw new OperationCanceledException("Formal Base cancellation marker present.");
            token.ThrowIfCancellationRequested(); guard.Checkpoint("formal_manifest");
            var before = RequireFormalActive(project, paths, request, token);
            var manifest = ReconcileManifestStore.Open(project, request.ManifestDescriptorPath, ManifestOptions);
            ValidateManifestReceipt(request, manifest);
            if (manifest.Descriptor.Scope.SettingsHash != h.ConfigHash)
                throw new IndexWorkerContractException("formal_base_manifest_config", "Manifest settings identity differs from formal config.");
            var resolver = new IndexWorkerSourceResolver(project, manifest, request.SourceRoots);
            var selected = SelectFormalRecords(ReconcileManifestStore.ReadRecords(manifest, ManifestOptions), h, token, out var excluded);
            foreach (var record in selected)
            {
                guard.AdmitInput(record.SourceFingerprint!.Length, record.MetaFingerprint!.Length);
                var physical = resolver.Resolve(record).SourcePath;
                ValidateFingerprint(metrics, physical, record.SourceFingerprint!, "source");
                ValidateFingerprint(metrics, physical + ".meta", record.MetaFingerprint!, "meta");
                var source = ReadFormalBounded(physical, Provider.UnityYamlFormalBaseProducer.MaximumSourceBytes, token);
                state.Summary = state.Summary with { SealSourceReads = state.Summary.SealSourceReads + 1 };
                var meta = ReadFormalBounded(physical + ".meta", Provider.UnityYamlFormalBaseProducer.MaximumMetaBytes, token);
                state.Summary = state.Summary with { SealMetaReads = state.Summary.SealMetaReads + 1 };
                var parsed = new StableReader.MetaYamlAdapter().Parse(meta);
                if (!parsed.Success || parsed.Identity?.Guid != record.Guid)
                    throw new IndexWorkerContractException("manifest_guid_drift", "Formal preflight meta GUID differs.");
                ValidateFingerprint(metrics, physical, record.SourceFingerprint!, "source");
                ValidateFingerprint(metrics, physical + ".meta", record.MetaFingerprint!, "meta");
                var type = FormalType(record.LogicalPath)!;
                var identity = new Aggregator.FormalBaseIdentity(record.Guid!, record.LogicalPath, FormalHash(source), h.BuildEpoch,
                    type.ToLowerInvariant() + "-base-v1", "resdb-base-facts-v1", "resdb-enrichment-facts-v1", type);
                if (!state.Seals.TryAdd(record.LogicalPath, new(record, physical, identity, FormalHash(meta))))
                    throw new IndexWorkerContractException("formal_base_duplicate_path", "Duplicate selected formal path.");
            }
            var expected = state.Seals.Values.Select(s => s.Identity).OrderBy(i => i.ResourceGuid, StringComparer.Ordinal).ToArray();
            var coverage = new Aggregator.FormalBaseCoverage(h.ResourceTypes, h.Roots, h.Exclusions,
                Aggregator.FormalBaseCoverage.HashStrings(h.Roots, "formal-roots-v1"),
                Aggregator.FormalBaseCoverage.HashStrings(h.Exclusions, "formal-exclusions-v1"),
                Aggregator.FormalBaseCoverage.HashStrings(expected.Select(i => string.Join("|", i.ResourceGuid, i.LogicalPath,
                    i.SourceHash, i.BuildEpoch, i.StrategyVersion, i.BaseSchemaVersion, i.EnrichmentSchemaVersion, i.ResourceType)), "formal-expected-v1"),
                expected.Length, expected.Length, excluded, "not_observed");
            state.Context = new Aggregator.FormalBaseWriteContext(h.ProjectId, h.InstanceId, h.ConfigHash, h.BuildEpoch, coverage, expected).Freeze();
            state.Summary = state.Summary with { Coverage = coverage }; state.Save(paths);
            var limits = new Aggregator.AggregatorLimits(request.Limits.AggregatorChannelCapacity, request.Limits.MaximumOpenAttempts,
                new(request.Limits.MaximumFactCountPerBatch, request.Limits.MaximumFactBytesPerBatch),
                new(request.Limits.MaximumTargetCatalogEntriesPerBatch, request.Limits.MaximumTargetCatalogBytesPerBatch));
            Aggregator.AggregatorRunResult candidate;
            timer?.MoveTo("candidate_build"); heartbeat.Update("building_formal_candidate", 0, false);
            var reader = new StableReader.StableFileReader(); var adapter = new StableReader.MetaYamlAdapter();
            await using (var writer = new Aggregator.SingleWriterFactAggregator(paths.CandidateDatabasePath, limits,
                cancellationToken: token, resultMode: Aggregator.AggregatorResultMode.Summary, formalBaseContext: state.Context))
            {
                metrics.AttachAggregator(writer);
                foreach (var record in selected)
                {
                    guard.Checkpoint("formal_record");
                    await ExecuteProductionRouteAsync(project, request, resolver, writer, limits, reader, adapter,
                        new StableReader.MetaFirstCoordinator(reader, adapter, 1, 1), new StableReader.IdentityOnlyAssetReader(reader, adapter),
                        guard, v4Executor, receipts, engineHash, metrics, record, false, token).ConfigureAwait(false);
                    heartbeat.Update("building_formal_candidate", metrics.RecordProcessed(), false);
                }
                await writer.PublishAsync(new Aggregator.CandidateCatalogCompleted(metrics.IdentityCount, 0, 0, 0), token).ConfigureAwait(false);
                candidate = await writer.CompleteAsync().ConfigureAwait(false);
            }
            timer?.MoveTo("candidate_validation"); guard.Checkpoint("formal_candidate_validation");
            if (candidate.Summary.CandidateStatus != "valid_complete")
                throw new IndexWorkerContractException("candidate_not_complete", "Formal Base only publishes complete candidates.");
            using var store = Aggregator.FormalBaseSnapshotStore.OpenReadOnly(candidate.DatabasePath, token);
            store.ValidateForPublication(); timer?.MoveTo("publication");
            // Bound and persist raw attempt evidence before committing active.
            state.Save(paths);
            guard.Checkpoint("formal_before_publication");
            if (RequireFormalActive(project, paths, request, token) != before)
                throw new IndexWorkerContractException("formal_base_active_drift", "Formal active changed during build.");
            var observation = new FormalBaseObservationStore(project, h.ProjectId, h.InstanceId, h.ConfigHash);
            if (observation.ReadFence(request.JobId) is { } observedFence)
            {
                if (observedFence.ParentGeneration != before)
                    throw new InvalidDataException("formal_base_observation_parent_drift");
                var inputSeal = new
                {
                    schema = "resdb-formal-base-input-seal-v1", project_id = h.ProjectId,
                    instance_id = h.InstanceId, config_hash = h.ConfigHash, job_id = request.JobId,
                    build_epoch = h.BuildEpoch, generation = request.Generation,
                    manifest_descriptor_sha256 = h.ManifestDescriptorSha256, manifest_scope_hash = h.ManifestScopeHash,
                    roots = h.Roots, exclusions = h.Exclusions,
                    sources = state.Seals.Values.OrderBy(s => s.Record.LogicalPath, StringComparer.Ordinal)
                        .Select(s => new { identity = s.Identity, meta_hash = s.MetaHash }).ToArray()
                };
                var sealBytes = JsonSerializer.SerializeToUtf8Bytes(inputSeal);
                var sealPath = Path.Combine(paths.ControlRoot, request.JobId + ".formal-input-seal.json");
                using (var sealOutput = new FileStream(sealPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read,
                    4096, FileOptions.WriteThrough)) { sealOutput.Write(sealBytes); sealOutput.Flush(true); }
                observation.Prepare(request.JobId, h.BuildEpoch, request.Generation,
                    h.ManifestDescriptorSha256, FormalHash(sealBytes), FormalHash(JsonSerializer.SerializeToUtf8Bytes(coverage)),
                    store.ValidateForPublication(), IndexWorkerProtocol.ComputeSha256(candidate.DatabasePath));
            }
            new Aggregator.ImmutableGenerationPublisher(project.RunRoot, paths.PublicationRoot).PublishFormalBase(store, request.Generation, token);
            published = true;
            guard.ObserveAfterCommit();
            var m = metrics.Capture(); var beat = heartbeat.CaptureMetrics();
            return new IndexWorkerResult(IndexWorkerResult.FormalSchema, request.JobId, request.Generation,
                IndexWorkerTerminalState.Published, true, null, null, candidate.Summary.CandidateStatus, before, request.Generation,
                request.ManifestReceipt.RecordCount, request.ManifestReceipt.IndexedRecordCount, m.ProcessedRecordCount, m.IdentityCount,
                m.ProviderAttemptCount, m.Aggregator.FactCount, m.MaximumParserConcurrency, m.Aggregator.WriterLoopCount,
                m.Aggregator.WriterConnectionCount, m.Aggregator.QueueHighWater, m.Aggregator.BackpressureWaitCount, beat.Sequence,
                recovered, guard.ElapsedMilliseconds, guard.PeakWorkingSetBytes, receipts.Snapshot(), m.ToPerformance(beat)) { FormalBase = state.Summary };
        }
        finally { if (!published) state.Save(paths); }
    }

    private static async ValueTask<IndexWorkerProductionRouteResult?> ExecuteFormalResourceAsync(IndexWorkerRequest request,
        Aggregator.SingleWriterFactAggregator writer, Aggregator.AggregatorLimits limits, StableReader.StableFileReader reader,
        IndexWorkerRuntimeMetrics metrics, ManifestRecord record, CancellationToken token)
    {
        var state = metrics.FormalBuild!; var seal = state.Seals[record.LogicalPath]; var path = seal.PhysicalPath;
        ValidateFingerprint(metrics, path, record.SourceFingerprint!, "source");
        ValidateFingerprint(metrics, path + ".meta", record.MetaFingerprint!, "meta");
        using var metaLease = reader.OpenStrongIdentityLease(path + ".meta", token);
        using var metaLock = new FileStream(path + ".meta", FileMode.Open, FileAccess.Read, FileShare.Read);
        var meta = ReadFormalBounded(path + ".meta", Provider.UnityYamlFormalBaseProducer.MaximumMetaBytes, token);
        state.Summary = state.Summary with { ParserMetaReads = state.Summary.ParserMetaReads + 1 };
        var metaIdentity = new StableReader.MetaYamlAdapter().Parse(meta);
        if (FormalHash(meta) != seal.MetaHash || !metaIdentity.Success || metaIdentity.Identity?.Guid != record.Guid)
            throw new IndexWorkerContractException("manifest_meta_drift", "Formal meta no longer matches frozen seal.");
        using var source = StableReader.LockedSourceTextSession.Open(new StableReader.LockedSourceTextRequest(path,
            record.SourceFingerprint!.Length, seal.Identity.SourceHash, false, null), token);
        var identity = new Provider.UnityYamlResourceStrategyIdentity(seal.Identity.ResourceGuid, seal.Identity.SourceHash,
            seal.Identity.BuildEpoch, seal.Identity.StrategyVersion, seal.Identity.BaseSchemaVersion, seal.Identity.EnrichmentSchemaVersion);
        var attemptId = request.JobId + "-formal-" + record.Guid;
        Provider.UnityYamlSemanticCandidate.Run run; metrics.ParserStarted(); metrics.RecordProviderAttempt();
        metrics.RecordOrdinaryProviderAttemptStarted();
        state.Summary = state.Summary with { ParserSourceReads = state.Summary.ParserSourceReads + 1 };
        try { run = Provider.UnityYamlFormalBaseProducer.Execute(source.Reader, record.LogicalPath, identity, attemptId,
            new Provider.FactBatchLimits(limits.FactBatchLimits.MaximumFactCount, limits.FactBatchLimits.MaximumSerializedBytes), token); }
        finally { metrics.ParserStopped(); }
        var completion = source.Complete(token);
        if (!completion.Success || completion.Sha256 != seal.Identity.SourceHash || completion.BytesRead != record.SourceFingerprint.Length ||
            completion.Seal == null || !metaLease.Signature.EquivalentTo(metaLease.Validate(token)))
            throw new IndexWorkerContractException("formal_base_source_drift", "Actual parser source/meta differs from frozen preflight identity.");
        ValidateFingerprint(metrics, path, record.SourceFingerprint, "source");
        ValidateFingerprint(metrics, path + ".meta", record.MetaFingerprint!, "meta");
        state.Attempts.Add(new { attempt_id = attemptId, Identity = seal.Identity, run.BaseResult, run.ProviderResult,
            Messages = run.Messages.Select(m => new { kind = m.GetType().Name, data = JsonSerializer.SerializeToElement(m, m.GetType()) }).ToArray(),
            run.Diagnostics, run.ObservedFacts, bytes_read = completion.BytesRead });
        await writer.PublishAsync(new Aggregator.AssetIdentityAccepted(new Aggregator.AssetIdentityInput(record.Guid!, record.LogicalPath,
            record.ResourceClass, Aggregator.AssetNodeKind.Structured, Aggregator.OutgoingCoverageKind.Structured, seal.MetaHash,
            completion.Sha256, Aggregator.SourceEvidenceKinds.ContentSha256V1, completion.Sha256, completion.BytesRead)), token);
        metrics.RecordIdentity();
        var bridge = new Aggregator.ProviderAttemptAggregatorBridge(writer, limits.FactBatchLimits, token);
        foreach (var message in run.Messages) bridge.Accept(message,
            message is Provider.FileCompleted or Provider.FileFailed ? new Aggregator.ProviderAttemptEvidence(0, completion.BytesRead, run.Diagnostics.Count) : null);
        if (run.BaseResult.Status != Provider.UnityYamlBaseStatus.Complete || !run.BaseResult.CanCommit)
            throw new IndexWorkerContractException("formal_base_provider_" + run.BaseResult.Status.ToString().ToLowerInvariant(), run.BaseResult.Reason);
        static string Snake<T>(T value) where T : struct, Enum => JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString());
        var facts = run.BaseResult.Facts.Select((f, i) => new Aggregator.FormalBaseFact(f.SourceGuid, i, f.TargetGuid, f.Relation.ToString(),
            Snake(f.TargetState), f.Evidence.SourcePath, f.Evidence.Provider, f.Evidence.SourceDocument?.DocumentIndex,
            f.Evidence.SourceDocument?.ClassId, f.Evidence.SourceDocument?.Anchor, f.Evidence.SourceDocument?.Stripped,
            f.Evidence.FieldPath, f.Evidence.SourceLine, f.Evidence.SourceColumn, f.Evidence.TargetFileId, f.Evidence.SerializedType)).ToArray();
        var diagnostics = run.Diagnostics.Select((d, i) => new Aggregator.FormalBaseDiagnostic(record.Guid!, i, d.Code, Snake(d.Relation),
            d.SourcePath, d.SourceDocument.DocumentIndex, d.SourceDocument.ClassId, d.SourceDocument.Anchor, d.SourceDocument.Stripped,
            d.FieldPath, d.SourceLine, d.SourceColumn, d.RawGuid, d.RawFileId, d.RawSerializedType)).ToArray();
        var deferred = (run.BaseResult.DeferredSemantics?.DeferredFields ?? Array.Empty<string>())
            .Select((p, i) => new Aggregator.FormalBaseDeferred(record.Guid!, i, p)).ToArray();
        await writer.PublishAsync(new Aggregator.FormalBaseResultMessage(new(seal.Identity, "Complete", true), attemptId,
            facts.Length, diagnostics.Length, deferred.Length, deferred.Length == 0 ? null : seal.Identity), token);
        foreach (var f in facts) await writer.PublishAsync(new Aggregator.FormalBaseFactMessage(f), token);
        foreach (var d in diagnostics) await writer.PublishAsync(new Aggregator.FormalBaseDiagnosticMessage(d), token);
        foreach (var d in deferred) await writer.PublishAsync(new Aggregator.FormalBaseDeferredMessage(d), token);
        var edges = metaIdentity.Identity!.ExternalObjects.Select(e => new StableReader.MetaExternalObjectEdge(record.Guid!, e.TargetGuid,
            "meta_external_object", e.TargetFileId, e.SerializedType, e.FirstType, e.FirstAssembly, e.FirstName, e.SourceLine, e.SourceColumn)).ToArray();
        if (edges.Length > 0) { metrics.RecordProviderAttempt(); await PublishMetaFactsAsync(writer, limits.FactBatchLimits, request.JobId, record, edges, token); }
        state.Summary = state.Summary with { Facts = state.Summary.Facts + facts.Length, Diagnostics = state.Summary.Diagnostics + diagnostics.Length,
            Deferred = state.Summary.Deferred + deferred.Length, MetaGraphFacts = state.Summary.MetaGraphFacts + edges.Length };
        return new(IndexWorkerProductionRouteOwners.OrdinaryYaml, record.ResourceClass);
    }
}
