using System.Security.Cryptography;
using System.Text.Json;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4IntegrityReductionSession
{
    public DocumentRangeV4IntegrityReductionResult Execute(
        DocumentRangeV4IntegrityReductionRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateRequest(request);
        return new Operation(request, cancellationToken).Execute();
    }

    private static void ValidateRequest(DocumentRangeV4IntegrityReductionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request.Plan);
        ArgumentNullException.ThrowIfNull(request.ActiveProfile);
        ArgumentNullException.ThrowIfNull(request.LockedSourceIdentity);
        ArgumentNullException.ThrowIfNull(request.LockedMetaIdentity);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.SourcePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.MetaPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.OutputProjectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.SessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.LogicalPath);
        _ = UnityGuid.NormalizeNonZero(request.SourceGuid, nameof(request.SourceGuid));
        if (Path.IsPathFullyQualified(request.LogicalPath) ||
            UnityYamlExtensionRegistry.Select(request.LogicalPath).SourceProvider !=
                SourceProviderKind.UnityYaml)
        {
            throw new ArgumentException(
                "The v4 logical path must route to the Unity YAML Provider.",
                nameof(request));
        }
        if (request.Plan.Ranges.Count == 0 ||
            request.Plan.SourceLength != request.LockedSourceIdentity.Length ||
            request.LockedSourceIdentity.Strength !=
                Rice.UnityResDB.StableReader.FileIdentityStrength.Strong ||
            request.LockedMetaIdentity.Strength !=
                Rice.UnityResDB.StableReader.FileIdentityStrength.Strong)
        {
            throw new ArgumentException(
                "The v4 session requires a complete plan and strong locked identities.",
                nameof(request));
        }
        if (request.Plan.UniqueProbeBytes >= request.Plan.SourceLength)
        {
            throw new ArgumentException(
                "Planning evidence cannot cover the complete source before Parser start.",
                nameof(request));
        }
        if (request.ExpectedSourceSha256 != null &&
            (request.ExpectedSourceSha256.Length != 64 ||
             request.ExpectedSourceSha256.Any(value =>
                 value is not (>= '0' and <= '9') and not (>= 'a' and <= 'f'))))
        {
            throw new ArgumentException(
                "The expected source SHA-256 must be a lowercase canonical digest.",
                nameof(request));
        }
    }

    private sealed class Operation
    {
        private readonly DocumentRangeV4IntegrityReductionRequest request;
        private readonly CancellationToken callerCancellation;
        private readonly DocumentRangeV4WorkerLocalResult?[] workerResults;
        private readonly long[] parserBytes;
        private readonly long[] workerStartSequences;
        private readonly long[] workerCompleteSequences;
        private readonly int[] workerThreadIds;
        private readonly object integrityGate = new();
        private readonly SessionResourceLedger reductionResources = new();
        private long sequence;
        private long integrityBytesRead;
        private long integrityStartedSequence;
        private long integrityEofSequence;
        private int integrityThreadId;
        private int identityMetadataOperationCount;
        private long spillReplayLogicalBytes;
        private bool commitObserved;
        private DocumentRangeV4IndependentIntegrityResult? integrity;
        private DocumentRangeV4ReductionResult? provisionalReduction;
        private DocumentRangeV4ReductionResult? committedReduction;

        public Operation(
            DocumentRangeV4IntegrityReductionRequest request,
            CancellationToken callerCancellation)
        {
            this.request = request;
            this.callerCancellation = callerCancellation;
            workerResults = new DocumentRangeV4WorkerLocalResult?[
                request.Plan.FinalRangeCount];
            parserBytes = new long[request.Plan.FinalRangeCount];
            workerStartSequences = new long[request.Plan.FinalRangeCount];
            workerCompleteSequences = new long[request.Plan.FinalRangeCount];
            workerThreadIds = new int[request.Plan.FinalRangeCount];
        }

        public DocumentRangeV4IntegrityReductionResult Execute()
        {
            var capacityHooks = new DocumentRangeV4CapacityHooks(
                RunParser: RunWorker,
                RunIntegrity: RunIntegrity,
                RunReduction: Reduce,
                OnCommit: () => commitObserved = true);
            var capacityRequest = new DocumentRangeV4CapacityRequest(
                request.Plan,
                request.ActiveProfile,
                request.SourcePath,
                request.LockedSourceIdentity,
                request.OutputProjectRoot,
                request.SessionId,
                capacityHooks,
                request.CapacityFault,
                request.CapacityFaults);
            var admission = new DocumentRangeV4CapacityAdmission(request.ResourceProbe)
                .Execute(capacityRequest, callerCancellation);
            var success = admission.Receipt.Success && commitObserved &&
                committedReduction != null;
            var receipt = BuildReceipt(admission.Receipt, success);
            return new DocumentRangeV4IntegrityReductionResult(
                receipt,
                success
                    ? committedReduction!.Facts
                    : Array.Empty<NormalizedReferenceFact>(),
                success
                    ? committedReduction!.Diagnostics
                    : Array.Empty<ReferenceDiagnostic>());
        }

        private void RunWorker(
            DocumentRangeV4WorkerLane lane,
            CancellationToken cancellationToken)
        {
            var workerIndex = lane.WorkerIndex;
            workerThreadIds[workerIndex] = Environment.CurrentManagedThreadId;
            workerStartSequences[workerIndex] = NextSequence();
            request.Hooks?.BeforeWorkerParse?.Invoke(workerIndex, cancellationToken);
            var result = ParseRange(lane, cancellationToken);
            workerCompleteSequences[workerIndex] = NextSequence();
            result = result with
            {
                StartedSequence = workerStartSequences[workerIndex],
                CompletedSequence = workerCompleteSequences[workerIndex],
                ManagedThreadId = workerThreadIds[workerIndex]
            };
            if (Interlocked.CompareExchange(
                    ref workerResults[workerIndex],
                    result,
                    comparand: null) != null)
            {
                throw Failure(
                    DocumentRangeV4CapacityCodes.ReductionFailed,
                    "A v4 worker produced more than one terminal result.");
            }
            request.Hooks?.AfterWorkerParse?.Invoke(workerIndex);
        }

        private void RunIntegrity(
            DocumentRangeV4IntegrityLane lane,
            CancellationToken cancellationToken)
        {
            integrityThreadId = Environment.CurrentManagedThreadId;
            integrityStartedSequence = NextSequence();
            try
            {
                ValidateCurrentIdentity(
                    request.SourcePath,
                    request.LockedSourceIdentity,
                    "source");
                ValidateCurrentIdentity(
                    request.MetaPath,
                    request.LockedMetaIdentity,
                    "meta");
                request.Hooks?.BeforeIntegrityScan?.Invoke(cancellationToken);
                var completed = DocumentRangeV4IndependentIntegrityScanner.Scan(
                    lane,
                    request.Plan,
                    value => Interlocked.Exchange(ref integrityBytesRead, value),
                    cancellationToken);
                lock (integrityGate)
                {
                    integrity = completed;
                }
                integrityEofSequence = NextSequence();
                request.Hooks?.OnIntegrityEof?.Invoke();
            }
            finally
            {
                request.Hooks?.OnIntegrityTerminated?.Invoke();
            }
        }

        private DocumentRangeV4WorkerLocalResult ParseRange(
            DocumentRangeV4WorkerLane lane,
            CancellationToken cancellationToken)
        {
            var range = lane.Range;
            var localRange = new DocumentRangeV2RunnableRange(
                new DocumentRangeV2PlannedRange(
                    range.RangeIndex,
                    range.StartByteOffset,
                    range.EndByteOffsetExclusive,
                    RequiresDirectivePrefix: !range.OwnsDirectiveEnvelope),
                new DocumentRangeV2CoordinateBase(
                    range.RangeIndex,
                    range.StartByteOffset,
                    DocumentOrdinal: 0,
                    PhysicalLine: 1,
                    PublishedMilliseconds: 0));
            var created = DocumentRangeV2ReaderFactory.Create(
                lane.SourceHandle,
                localRange,
                lane.Buffer.Length,
                (_, bytesRead) => Interlocked.Exchange(
                    ref parserBytes[lane.WorkerIndex],
                    bytesRead),
                cancellationToken);
            using var rangeStream = created.Stream;
            using var textReader = created.Reader;
            using var facts = new DigestSpillWriter(
                lane.SpillLedger,
                lane.Resources,
                "facts.sha256-items.bin");
            using var diagnostics = new DigestSpillWriter(
                lane.SpillLedger,
                lane.Resources,
                "diagnostics.sha256-items.bin");
            using var factBatchDigest = new CanonicalItemDigest();
            var retainedFacts = new List<NormalizedReferenceFact>();
            var retainedDiagnostics = new List<ReferenceDiagnostic>();
            var validator = new ProviderAttemptLifecycleValidator(CreateBatchLimits());
            ProviderAttemptTerminal? terminal = null;
            var serializedFactBatchBytes = 0L;

            void AcceptMessage(ProviderFileMessage message)
            {
                terminal = validator.Accept(message) ?? terminal;
                if (message is not FactBatchProduced produced)
                {
                    return;
                }
                var batch = produced.Batch.SerializeCanonical();
                lane.LocalBatch.Add(batch);
                factBatchDigest.Append(batch);
                serializedFactBatchBytes = checked(
                    serializedFactBatchBytes + batch.LongLength);
                foreach (var fact in produced.Batch.Facts)
                {
                    retainedFacts.Add(fact);
                    facts.Add(ProviderFactJson.SerializeFact(fact));
                }
            }

            void AcceptDiagnostic(ReferenceDiagnostic diagnostic)
            {
                retainedDiagnostics.Add(diagnostic);
                diagnostics.Add(JsonSerializer.SerializeToUtf8Bytes(
                    diagnostic,
                    ProviderFactJson.Options));
            }

            var provider = lane.Provider.Execute(
                textReader,
                $"document-range-v4-{range.RangeIndex}",
                request.LogicalPath,
                request.SourceGuid,
                CreateBatchLimits(),
                AcceptMessage,
                AcceptDiagnostic,
                cancellationToken,
                created.Map,
                retainDocumentSummaries: true);
            Interlocked.Exchange(ref parserBytes[lane.WorkerIndex], rangeStream.BytesRead);
            if (!provider.Success || terminal is not { CanCommit: true })
            {
                throw Failure(
                    provider.FailureCode ?? terminal?.FailureCode ??
                        DocumentRangeV4CapacityCodes.WorkerExecutionFailed,
                    provider.FailureMessage ??
                        "A v4 Parser range did not produce a committable terminal.");
            }
            if (rangeStream.BytesRead != range.Length)
            {
                throw Failure(
                    DocumentRangeV4CapacityCodes.ReductionFailed,
                    "A v4 Parser did not consume its complete assigned interval.");
            }
            var localDocumentCount = provider.SyntaxSummary?.DocumentCount ?? 0;
            if (localDocumentCount < 1 || retainedFacts.Any(value =>
                    value.Evidence.SourceDocument is not { DocumentIndex: >= 0 } document ||
                    document.DocumentIndex >= localDocumentCount) ||
                retainedDiagnostics.Any(value =>
                    value.SourceDocument.DocumentIndex < 0 ||
                    value.SourceDocument.DocumentIndex >= localDocumentCount))
            {
                throw Failure(
                    DocumentRangeV4CapacityCodes.ReductionFailed,
                    "A worker-local coordinate escaped its assigned document interval.");
            }
            var localPhysicalLineCount = checked(
                rangeStream.NewlineCount +
                (range.EndByteOffsetExclusive == request.Plan.SourceLength ? 1 : 0));
            if (localPhysicalLineCount < 1)
            {
                throw Failure(
                    DocumentRangeV4CapacityCodes.ReductionFailed,
                    "A v4 Parser range has no physical-line coverage.");
            }
            var factSpill = facts.Complete();
            var diagnosticSpill = diagnostics.Complete();
            if (terminal.FactCount != retainedFacts.Count ||
                provider.DiagnosticCount != retainedDiagnostics.Count ||
                terminal.BatchCount != lane.LocalBatch.Batches.Count ||
                serializedFactBatchBytes !=
                    lane.LocalBatch.Batches.Sum(value => value.LongLength) ||
                factSpill.ItemCount != retainedFacts.Count ||
                diagnosticSpill.ItemCount != retainedDiagnostics.Count)
            {
                throw Failure(
                    DocumentRangeV4CapacityCodes.ReductionFailed,
                    "Worker-local Fact, diagnostic, and spill counts do not reconcile.");
            }

            return new DocumentRangeV4WorkerLocalResult(
                request.Plan.PlanIdentity,
                request.Plan.ConfigurationHash,
                lane.WorkerIndex,
                range,
                rangeStream.BytesRead,
                localDocumentCount,
                localPhysicalLineCount,
                retainedFacts.Count,
                retainedDiagnostics.Count,
                terminal.BatchCount,
                serializedFactBatchBytes,
                factBatchDigest.Complete(),
                factSpill.CanonicalDigest,
                diagnosticSpill.CanonicalDigest,
                factSpill,
                diagnosticSpill,
                retainedFacts.ToArray(),
                retainedDiagnostics.ToArray(),
                lane.LocalBatch.Batches,
                StartedSequence: 0,
                CompletedSequence: 0,
                ManagedThreadId: 0);
        }

        private void Reduce(CancellationToken cancellationToken)
        {
            var integrityResult = RequiredIntegrity();
            request.Hooks?.BeforeIdentityRevalidation?.Invoke();
            ValidateCurrentIdentity(
                request.SourcePath,
                request.LockedSourceIdentity,
                "source");
            ValidateCurrentIdentity(
                request.MetaPath,
                request.LockedMetaIdentity,
                "meta");
            if (request.ExpectedSourceSha256 != null &&
                !string.Equals(
                    integrityResult.Sha256,
                    request.ExpectedSourceSha256,
                    StringComparison.Ordinal))
            {
                throw Failure(
                    DocumentRangeV4IntegrityReductionCodes.LockedSourceDigestMismatch,
                    "The authoritative source digest differs from locked evidence.");
            }
            var reduced = ReduceCanonical(integrityResult, cancellationToken);
            provisionalReduction = reduced;
            request.Hooks?.BeforeGeneratedCommit?.Invoke();
            committedReduction = reduced;
        }

        private DocumentRangeV4ReductionResult ReduceCanonical(
            DocumentRangeV4IndependentIntegrityResult integrityResult,
            CancellationToken cancellationToken)
        {
            var workers = workerResults
                .Select(value => value ?? throw ReductionFailure(
                    "A planned worker has no terminal local result."))
                .ToArray();
            if (workers.Length != request.Plan.FinalRangeCount ||
                workers.Select(value => value.WorkerIndex).Distinct().Count() !=
                    request.Plan.FinalRangeCount ||
                integrityResult.CoordinateBases.Count != request.Plan.FinalRangeCount ||
                integrityResult.RangePhysicalLineCounts.Count !=
                    request.Plan.FinalRangeCount)
            {
                throw ReductionFailure(
                    "Every planned range requires one worker result and one integrity base.");
            }

            var facts = new List<NormalizedReferenceFact>();
            var diagnostics = new List<ReferenceDiagnostic>();
            var receipts = new List<DocumentRangeV4IntegrityReductionRangeReceipt>(
                workers.Length);
            using var factDigest = new CanonicalItemDigest();
            using var diagnosticDigest = new CanonicalItemDigest();
            var cumulativeBytes = 0L;
            var cumulativeDocuments = 0;
            var cumulativeLines = 0L;
            var replayBytes = 0L;
            foreach (var worker in workers)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var index = worker.WorkerIndex;
                var planRange = request.Plan.Ranges[index];
                var coordinate = integrityResult.CoordinateBases[index];
                if (!string.Equals(
                        worker.PlanIdentity,
                        request.Plan.PlanIdentity,
                        StringComparison.Ordinal) ||
                    !string.Equals(
                        worker.ConfigurationHash,
                        request.Plan.ConfigurationHash,
                        StringComparison.Ordinal) ||
                    worker.Range != planRange ||
                    coordinate.RangeIndex != index ||
                    coordinate.StartByteOffset != planRange.StartByteOffset ||
                    coordinate.GlobalDocumentOrdinal != cumulativeDocuments ||
                    coordinate.GlobalPhysicalLine != cumulativeLines + 1)
                {
                    throw ReductionFailure(
                        "Worker, plan, configuration, and coordinate identities diverged.");
                }
                if (worker.ParserBytesRead != planRange.Length ||
                    worker.LocalPhysicalLineCount !=
                        integrityResult.RangePhysicalLineCounts[index])
                {
                    throw ReductionFailure(
                        "Worker byte or physical-line coverage differs from integrity.");
                }

                using (var batchDigest = new CanonicalItemDigest())
                {
                    foreach (var batch in worker.FactBatches)
                    {
                        batchDigest.Append(batch);
                    }
                    if (worker.FactBatches.Count != worker.FactBatchCount ||
                        worker.FactBatches.Sum(value => value.LongLength) !=
                            worker.SerializedFactBatchBytes ||
                        !string.Equals(
                            batchDigest.Complete(),
                            worker.LocalFactBatchDigest,
                            StringComparison.Ordinal))
                    {
                        throw ReductionFailure(
                            "A worker-local FactBatch set differs from its terminal receipt.");
                    }
                }

                var factReplay = Replay(worker.FactSpill, cancellationToken);
                var diagnosticReplay = Replay(worker.DiagnosticSpill, cancellationToken);
                replayBytes = checked(
                    replayBytes + factReplay.LogicalBytes +
                    diagnosticReplay.LogicalBytes);
                if (factReplay.ItemCount != worker.FactCount ||
                    diagnosticReplay.ItemCount != worker.DiagnosticCount ||
                    !string.Equals(
                        factReplay.CanonicalDigest,
                        worker.LocalFactDigest,
                        StringComparison.Ordinal) ||
                    !string.Equals(
                        diagnosticReplay.CanonicalDigest,
                        worker.LocalDiagnosticDigest,
                        StringComparison.Ordinal))
                {
                    throw ReductionFailure(
                        "A worker-local digest spill does not match its terminal receipt.");
                }

                foreach (var fact in worker.Facts)
                {
                    var rebased = Rebase(fact, coordinate);
                    facts.Add(rebased);
                    factDigest.Append(ProviderFactJson.SerializeFact(rebased));
                }
                foreach (var diagnostic in worker.Diagnostics)
                {
                    var rebased = Rebase(diagnostic, coordinate);
                    diagnostics.Add(rebased);
                    diagnosticDigest.Append(JsonSerializer.SerializeToUtf8Bytes(
                        rebased,
                        ProviderFactJson.Options));
                }
                receipts.Add(new DocumentRangeV4IntegrityReductionRangeReceipt(
                    index,
                    planRange.StartByteOffset,
                    planRange.EndByteOffsetExclusive,
                    worker.ParserBytesRead,
                    worker.LocalDocumentCount,
                    worker.LocalPhysicalLineCount,
                    coordinate.GlobalDocumentOrdinal,
                    coordinate.GlobalPhysicalLine,
                    worker.FactCount,
                    worker.DiagnosticCount,
                    worker.FactBatchCount,
                    worker.SerializedFactBatchBytes,
                    worker.LocalFactBatchDigest,
                    worker.LocalFactDigest,
                    worker.LocalDiagnosticDigest,
                    checked(worker.FactSpill.LogicalWriteBytes +
                        worker.DiagnosticSpill.LogicalWriteBytes),
                    checked(factReplay.LogicalBytes + diagnosticReplay.LogicalBytes),
                    worker.StartedSequence,
                    worker.CompletedSequence,
                    worker.ManagedThreadId));
                cumulativeBytes = checked(cumulativeBytes + worker.ParserBytesRead);
                cumulativeDocuments = checked(
                    cumulativeDocuments + worker.LocalDocumentCount);
                cumulativeLines = checked(
                    cumulativeLines + worker.LocalPhysicalLineCount);
            }
            if (cumulativeBytes != request.Plan.SourceLength ||
                cumulativeDocuments != integrityResult.DocumentCount ||
                cumulativeLines != integrityResult.PhysicalLineCount ||
                facts.Count != workers.Sum(value => value.FactCount) ||
                diagnostics.Count != workers.Sum(value => value.DiagnosticCount))
            {
                throw ReductionFailure(
                    "Global byte, document, line, Fact, or diagnostic coverage is incomplete.");
            }

            Interlocked.Exchange(ref spillReplayLogicalBytes, replayBytes);
            var parity = new DocumentRangeV4ParityReceipt(
                PlanIdentity: true,
                ConfigurationIdentity: true,
                ByteCoverage: true,
                DocumentCoverage: true,
                PhysicalLineCoverage: true,
                CoordinateCoverage: true,
                BatchCount: true,
                BatchDigest: true,
                FactCount: true,
                DiagnosticCount: true,
                FactDigest: true,
                DiagnosticDigest: true,
                SpillReplay: true,
                SourceIdentity: true,
                MetaIdentity: true,
                Complete: true);
            return new DocumentRangeV4ReductionResult(
                receipts,
                facts,
                diagnostics,
                factDigest.Complete(),
                diagnosticDigest.Complete(),
                replayBytes,
                parity);
        }

        private DocumentRangeV4IntegrityReductionReceipt BuildReceipt(
            DocumentRangeV4CapacityAdmissionReceipt admission,
            bool success)
        {
            var integrityResult = TryGetIntegrity();
            var reduced = success ? committedReduction : provisionalReduction;
            var parserLogicalBytes = parserBytes.Sum(value => Interlocked.Read(ref value));
            var spillAttemptedReservationBytes = admission.Workers.Sum(value =>
                value.Spill.AttemptedReservationBytes);
            var spillReservedBytes = admission.Workers.Sum(value =>
                value.Spill.ReservedBytes);
            var spillWriteBytes = admission.Workers.Sum(value =>
                value.Spill.WrittenBytes);
            var replayBytes = Interlocked.Read(ref spillReplayLogicalBytes);
            var integrityLogicalBytes = Interlocked.Read(ref integrityBytesRead);
            var totalSourceReads = checked(
                request.Plan.LogicalProbeBytes + parserLogicalBytes +
                integrityLogicalBytes);
            var totalLogicalBytes = checked(
                totalSourceReads + spillWriteBytes + replayBytes);
            var readAccounting = new DocumentRangeV4ReadAccountingReceipt(
                request.Plan.LogicalProbeBytes,
                parserLogicalBytes,
                integrityLogicalBytes,
                IdentityRevalidationLogicalBytes: 0,
                Volatile.Read(ref identityMetadataOperationCount),
                spillAttemptedReservationBytes,
                spillReservedBytes,
                spillWriteBytes,
                replayBytes,
                totalSourceReads,
                totalLogicalBytes,
                request.Plan.SourceLength == 0
                    ? 0
                    : (double)totalSourceReads / request.Plan.SourceLength);
            var integrityReceipt = new DocumentRangeV4IntegrityReceipt(
                Completed: integrityResult != null,
                DigestAlgorithm: "sha256",
                DigestRole: "authoritative_standard_sequential_digest",
                Sha256: integrityResult?.Sha256,
                BomBytes: integrityResult?.BomBytes ?? 0,
                DocumentCount: integrityResult?.DocumentCount ?? 0,
                PhysicalLineCount: integrityResult?.PhysicalLineCount ?? 0,
                LogicalBytesRead: integrityLogicalBytes,
                CoordinateBaseCount: integrityResult?.CoordinateBases.Count ?? 0,
                integrityStartedSequence,
                integrityEofSequence,
                integrityThreadId,
                WorkerComposableDigestUsed: false,
                WorkerComposableDigest: null);
            var reducedFactCount = reduced?.Facts.Count ?? 0;
            var reducedDiagnosticCount = reduced?.Diagnostics.Count ?? 0;
            var committedFactCount = success ? reducedFactCount : 0;
            var committedDiagnosticCount = success ? reducedDiagnosticCount : 0;
            var allOrZero = success
                ? committedFactCount == reducedFactCount &&
                    committedDiagnosticCount == reducedDiagnosticCount
                : committedFactCount == 0 && committedDiagnosticCount == 0;
            return new DocumentRangeV4IntegrityReductionReceipt(
                success,
                success
                    ? DocumentRangeV4IntegrityReductionCodes.ReadyForCalibration
                    : DocumentRangeV4IntegrityReductionCodes.Rejected,
                admission.ErrorCode,
                admission.ErrorMessage,
                request.Plan.ContractIdentity,
                request.Plan.CapabilityRegistryVersion,
                request.Plan.PlanIdentity,
                request.Plan.ConfigurationHash,
                request.Plan.SourceLength,
                request.Plan.FinalRangeCount,
                integrityReceipt,
                readAccounting,
                new DocumentRangeV4PhysicalIoReceipt(
                    Available: false,
                    ProcessReadBytes: null,
                    ProcessReadOperations: null,
                    Attribution:
                        "not_measured; logical bytes are not process or operating-system I/O"),
                reduced?.Parity ?? FailedParity(),
                reduced?.RangeReceipts ??
                    Array.Empty<DocumentRangeV4IntegrityReductionRangeReceipt>(),
                reduced?.FactEvidenceSha256,
                reduced?.DiagnosticSha256,
                reducedFactCount,
                reducedDiagnosticCount,
                committedFactCount,
                committedDiagnosticCount,
                allOrZero,
                PreviousActiveGenerationPreserved: !success,
                ProvisionalResultDiscarded: !success && provisionalReduction != null,
                SourceCopyCreated: false,
                YamlFragmentCreated: false,
                ParserWaitedForIntegrityCoordinates: false,
                reductionResources.Snapshot(),
                admission);
        }

        private DocumentRangeV4IndependentIntegrityResult RequiredIntegrity()
        {
            return TryGetIntegrity() ?? throw Failure(
                DocumentRangeV4CapacityCodes.ReductionFailed,
                "Reduction cannot begin without a complete independent integrity result.");
        }

        private DocumentRangeV4IndependentIntegrityResult? TryGetIntegrity()
        {
            lock (integrityGate)
            {
                return integrity;
            }
        }

        private void ValidateCurrentIdentity(
            string path,
            Rice.UnityResDB.StableReader.FileSignature expected,
            string kind)
        {
            Rice.UnityResDB.StableReader.FileSignature observed;
            try
            {
                observed = Rice.UnityResDB.StableReader.WindowsFileIdentity.CapturePath(path);
                Interlocked.Increment(ref identityMetadataOperationCount);
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException or
                    System.ComponentModel.Win32Exception or
                    Rice.UnityResDB.StableReader.WeakIdentityUnavailableException)
            {
                throw Failure(
                    DocumentRangeV4IntegrityReductionCodes.ChangedDuringRead,
                    $"The {kind} identity could not be revalidated.",
                    exception);
            }
            if (!observed.EquivalentTo(expected) || observed.DeletePending)
            {
                throw Failure(
                    DocumentRangeV4IntegrityReductionCodes.ChangedDuringRead,
                    $"The {kind} identity changed during the v4 attempt.");
            }
        }

        private FactBatchLimits CreateBatchLimits()
        {
            return new FactBatchLimits(
                request.ActiveProfile.Profile.WorkerBatchItemLimit,
                checked((int)request.ActiveProfile.Profile.WorkerBatchTargetBytes));
        }

        private long NextSequence() => Interlocked.Increment(ref sequence);

        private static NormalizedReferenceFact Rebase(
            NormalizedReferenceFact value,
            DocumentRangeV4CoordinateBase coordinate)
        {
            var document = value.Evidence.SourceDocument ?? throw ReductionFailure(
                "A worker-local Fact has no document identity.");
            var evidence = value.Evidence with
            {
                SourceDocument = document with
                {
                    DocumentIndex = checked(
                        document.DocumentIndex + coordinate.GlobalDocumentOrdinal)
                },
                SourceLine = checked(
                    value.Evidence.SourceLine + coordinate.GlobalPhysicalLine - 1)
            };
            return new NormalizedReferenceFact(
                value.SourceGuid,
                value.TargetGuid,
                value.Relation,
                evidence);
        }

        private static ReferenceDiagnostic Rebase(
            ReferenceDiagnostic value,
            DocumentRangeV4CoordinateBase coordinate)
        {
            return value with
            {
                SourceDocument = value.SourceDocument with
                {
                    DocumentIndex = checked(
                        value.SourceDocument.DocumentIndex +
                        coordinate.GlobalDocumentOrdinal)
                },
                SourceLine = checked(
                    value.SourceLine + coordinate.GlobalPhysicalLine - 1)
            };
        }

        private ReplayResult Replay(
            DocumentRangeV4DigestSpillResult spill,
            CancellationToken cancellationToken)
        {
            using var digest = new CanonicalItemDigest();
            if (spill.Path == null)
            {
                var empty = digest.Complete();
                if (spill.ItemCount != 0 || spill.LogicalWriteBytes != 0 ||
                    !string.Equals(empty, spill.CanonicalDigest, StringComparison.Ordinal))
                {
                    throw ReductionFailure(
                        "An empty worker-local spill has a contradictory receipt.");
                }
                return new ReplayResult(0, 0, empty);
            }

            FileStream? stream = null;
            var handleAcquired = false;
            var bufferAcquired = false;
            try
            {
                stream = new FileStream(
                    spill.Path,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    4 * 1024,
                    FileOptions.SequentialScan);
                reductionResources.Acquire("spill_replay_handle");
                handleAcquired = true;
                var buffer = new byte[CanonicalItemDigest.ItemDigestBytes];
                reductionResources.Acquire("spill_replay_buffer");
                bufferAcquired = true;
                var count = 0;
                var bytes = 0L;
                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var filled = 0;
                    while (filled < buffer.Length)
                    {
                        var read = stream.Read(buffer, filled, buffer.Length - filled);
                        if (read == 0)
                        {
                            break;
                        }
                        filled += read;
                    }
                    if (filled == 0)
                    {
                        break;
                    }
                    if (filled != buffer.Length)
                    {
                        throw ReductionFailure(
                            "A worker-local digest spill ended on a partial item.");
                    }
                    digest.AppendDigest(buffer);
                    count = checked(count + 1);
                    bytes = checked(bytes + buffer.Length);
                }
                return new ReplayResult(count, bytes, digest.Complete());
            }
            finally
            {
                if (bufferAcquired)
                {
                    reductionResources.Release("spill_replay_buffer");
                }
                stream?.Dispose();
                if (handleAcquired)
                {
                    reductionResources.Release("spill_replay_handle");
                }
            }
        }

        private static DocumentRangeV4ParityReceipt FailedParity()
        {
            return new DocumentRangeV4ParityReceipt(
                false,
                false,
                false,
                false,
                false,
                false,
                false,
                false,
                false,
                false,
                false,
                false,
                false,
                false,
                false,
                false);
        }

        private static DocumentRangeV4CapacityException Failure(
            string code,
            string message,
            Exception? innerException = null)
        {
            return new DocumentRangeV4CapacityException(code, message, innerException);
        }

        private static DocumentRangeV4CapacityException ReductionFailure(string message)
        {
            return Failure(DocumentRangeV4CapacityCodes.ReductionFailed, message);
        }
    }

    private sealed class DigestSpillWriter : IDisposable
    {
        private readonly DocumentRangeV4SpillLedger ledger;
        private readonly SessionResourceLedger resources;
        private readonly string fileName;
        private readonly CanonicalItemDigest digest = new();
        private FileStream? stream;
        private DocumentRangeV4DigestSpillResult? completed;
        private int itemCount;
        private long bytesWritten;
        private bool disposed;
        private bool handleAcquired;

        public DigestSpillWriter(
            DocumentRangeV4SpillLedger ledger,
            SessionResourceLedger resources,
            string fileName)
        {
            this.ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            this.resources = resources ?? throw new ArgumentNullException(nameof(resources));
            ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
            this.fileName = fileName;
        }

        public void Add(ReadOnlySpan<byte> canonicalItem)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (completed != null)
            {
                throw new InvalidOperationException("The digest spill is already complete.");
            }
            Span<byte> itemDigest = stackalloc byte[CanonicalItemDigest.ItemDigestBytes];
            _ = SHA256.HashData(canonicalItem, itemDigest);
            ledger.Reserve(itemDigest.Length);
            stream ??= Open();
            stream.Write(itemDigest);
            ledger.RecordWritten(itemDigest.Length);
            digest.AppendDigest(itemDigest);
            itemCount = checked(itemCount + 1);
            bytesWritten = checked(bytesWritten + itemDigest.Length);
        }

        public DocumentRangeV4DigestSpillResult Complete()
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (completed != null)
            {
                return completed;
            }
            stream?.Flush(flushToDisk: false);
            CloseStream();
            completed = new DocumentRangeV4DigestSpillResult(
                itemCount == 0 ? null : Path.Combine(ledger.DirectoryPath, fileName),
                itemCount,
                bytesWritten,
                digest.Complete());
            return completed;
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            CloseStream();
            if (completed == null)
            {
                digest.Dispose();
            }
            disposed = true;
        }

        private FileStream Open()
        {
            Directory.CreateDirectory(ledger.DirectoryPath);
            var value = new FileStream(
                Path.Combine(ledger.DirectoryPath, fileName),
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.Read,
                4 * 1024,
                FileOptions.SequentialScan);
            try
            {
                resources.Acquire("digest_spill_handle");
                handleAcquired = true;
                return value;
            }
            catch
            {
                value.Dispose();
                throw;
            }
        }

        private void CloseStream()
        {
            stream?.Dispose();
            stream = null;
            if (handleAcquired)
            {
                resources.Release("digest_spill_handle");
                handleAcquired = false;
            }
        }
    }

    private sealed record ReplayResult(
        int ItemCount,
        long LogicalBytes,
        string CanonicalDigest);
}
