namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4CrossoverMeasurementSafetyException : Exception
{
    public DocumentRangeV4CrossoverMeasurementSafetyException(
        string code,
        string message,
        Exception? innerException = null)
        : base(message, innerException)
    {
        Code = code;
    }

    public string Code { get; }
}

internal sealed class DocumentRangeV4CrossoverMeasurementRunner
{
    public const string ContractMode =
        "document-range-v4-crossover-measurement-contract";
    public const string MeasurementMode =
        "document-range-v4-crossover-measurement";
    internal const string SuiteRevision =
        "unity-yaml-document-range-v4-crossover-measurement-slice-1";
    internal const string ReportSchema =
        "unity-yaml-document-range-v4-crossover-measurement-report-v1";
    private const long Gibibyte = 1024L * 1024 * 1024;
    private const long ExecutionSpillReservationBytes = 8 * Gibibyte;
    private const long FixedStorageHeadroomBytes = 8 * Gibibyte;

    private readonly List<DocumentRangeV4SceneProfileV3StorageReceipt> storageReceipts =
        new();
    private readonly List<DocumentRangeV4GeneratedSourceReleaseReceipt> sourceReleases =
        new();
    private readonly List<DocumentRangeV4CrossoverMeasurementCellReceipt> cells = new();
    private readonly List<string> runFailures = new();
    private string outputProjectRoot = string.Empty;
    private string corpusRoot = string.Empty;
    private DocumentRangeV4CalibrationExecutor executor = null!;
    private DocumentRangeV4SceneProfileV3StorageGuard storage = null!;

    public int Run(PocOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var started = DateTimeOffset.UtcNow;
        outputProjectRoot = options.ProjectRoot;
        corpusRoot = options.CreateDocumentRangeV4CrossoverMeasurementCorpusRunRoot();
        var reportRoot = options.CreateDocumentRangeV4CrossoverMeasurementReportRunRoot();
        executor = new DocumentRangeV4CalibrationExecutor(
            outputProjectRoot,
            "generated-crossover-measurement-v1");
        storage = new DocumentRangeV4SceneProfileV3StorageGuard(
            Path.Combine(outputProjectRoot, "Library", "ResDB"),
            ExecutionSpillReservationBytes,
            FixedStorageHeadroomBytes);

        string? runStatus = null;
        string? errorCode = null;
        string? errorMessage = null;
        string? abortedAtCellId = null;
        try
        {
            RequireFrozenBoundary();
            Reserve(
                "initial_preflight",
                "maximum_generated_source",
                DocumentRangeV4CrossoverMeasurementMatrix.Cells.Max(value =>
                    value.SourceBytes));
            foreach (var definition in DocumentRangeV4CrossoverMeasurementMatrix.Cells)
            {
                Console.WriteLine(
                    $"Running crossover cell {definition.CellId} " +
                    $"({definition.SourceBytes} bytes).");
                var receipt = WithGeneratedSource(definition, source =>
                {
                    var scheduled = executor.RunScheduledCell(
                        source,
                        DocumentRangeV4CrossoverMeasurementMatrix.Axes,
                        DocumentRangeV4CrossoverMeasurementMatrix.Schedule,
                        ExecutionProfile(),
                        DocumentRangeV4CrossoverMeasurementAnalysis
                            .ShouldStopAfterAttempt);
                    return SanitizeCell(
                        DocumentRangeV4CrossoverMeasurementAnalysis.BuildCell(
                            definition,
                            source,
                            scheduled));
                });
                cells.Add(receipt);
                Console.WriteLine(
                    $"Completed {definition.CellId}: " +
                    $"{receipt.WarmPairedRatioDistribution.SampleCount} warm pairs, " +
                    $"median {receipt.WarmPairedRatioDistribution.Median?.ToString("F6") ?? "n/a"}.");
                if (receipt.SafetyFailures.Count != 0)
                {
                    runStatus =
                        DocumentRangeV4CrossoverMeasurementCodes.AbortedBySafetyGuard;
                    errorCode = receipt.SafetyFailures[0];
                    errorMessage = "A measurement safety guard stopped the matrix.";
                    abortedAtCellId = definition.CellId;
                    runFailures.AddRange(receipt.SafetyFailures.Select(value =>
                        $"{definition.CellId}:{value}"));
                    break;
                }
                if (receipt.TelemetryFailures.Count != 0)
                {
                    runStatus = DocumentRangeV4CrossoverMeasurementCodes.Invalid;
                    errorCode = DocumentRangeV4CrossoverMeasurementCodes.TelemetryInvalid;
                    errorMessage = "The measurement telemetry contract was not trustworthy.";
                    abortedAtCellId = definition.CellId;
                    runFailures.AddRange(receipt.TelemetryFailures.Select(value =>
                        $"{definition.CellId}:{value}"));
                    break;
                }
            }
        }
        catch (DocumentRangeV4SceneProfileV3StorageBlockedException exception)
        {
            runStatus = DocumentRangeV4CrossoverMeasurementCodes.AbortedBySafetyGuard;
            errorCode = DocumentRangeV4CrossoverMeasurementCodes.StorageGuard;
            errorMessage = Sanitize(exception.Message);
            runFailures.Add(errorCode);
        }
        catch (DocumentRangeV4CrossoverMeasurementSafetyException exception)
        {
            runStatus = DocumentRangeV4CrossoverMeasurementCodes.AbortedBySafetyGuard;
            errorCode = exception.Code;
            errorMessage = Sanitize(exception.Message);
            runFailures.Add(errorCode);
        }
        catch (OutOfMemoryException exception)
        {
            runStatus = DocumentRangeV4CrossoverMeasurementCodes.AbortedBySafetyGuard;
            errorCode = DocumentRangeV4CapacityCodes.ResourceAdmissionFailed;
            errorMessage = Sanitize(exception.Message);
            runFailures.Add(errorCode);
        }
        catch (IOException exception)
        {
            runStatus = DocumentRangeV4CrossoverMeasurementCodes.AbortedBySafetyGuard;
            errorCode = DocumentRangeV4CrossoverMeasurementCodes.StorageGuard;
            errorMessage = Sanitize(exception.Message);
            runFailures.Add(errorCode);
        }
        catch (Exception exception)
        {
            runStatus = DocumentRangeV4CrossoverMeasurementCodes.Invalid;
            errorCode = "measurement_runner_failed";
            errorMessage = Sanitize(exception.Message);
            runFailures.Add(errorCode);
        }

        ApplyFinalLifecycleGuards(ref runStatus, ref errorCode, ref errorMessage);
        runStatus ??= DocumentRangeV4CrossoverMeasurementAnalysis.CompletedStatus(cells);
        var report = new DocumentRangeV4CrossoverMeasurementReport(
            ReportSchema,
            SuiteRevision,
            DocumentRangeV4CrossoverMeasurementMatrix.ContractIdentity,
            DocumentRangeV4CrossoverMeasurementMatrix.MatrixIdentity,
            options.RunId,
            started,
            DateTimeOffset.UtcNow,
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_RESDB_COMMIT") ??
                "unknown",
            Environment.GetEnvironmentVariable("UNITY_YAML_PROVIDER_SOURCE_STATE") ??
                "unknown",
            runStatus,
            errorCode,
            errorMessage,
            abortedAtCellId,
            DocumentRangeV4CrossoverMeasurementMatrix
                .CompleteFileDeadlineMilliseconds,
            DocumentRangeV4CrossoverMeasurementMatrix.StructuralLaneLimit,
            DocumentRangeV4CrossoverMeasurementMatrix.Axes,
            DocumentRangeV4CrossoverMeasurementMatrix.Schedule,
            DocumentRangeV4CrossoverMeasurementAnalysis.CaptureEnvironment(
                outputProjectRoot),
            storageReceipts.ToArray(),
            sourceReleases.ToArray(),
            cells.ToArray(),
            runFailures.Distinct(StringComparer.Ordinal).ToArray(),
            RepresentativeSourceExecuted: false,
            UnityExecuted: false,
            ProfileCandidateEmitted: false,
            ActivationThresholdSelected: false,
            FiveParserExperimentExecuted: false,
            "This generated-only measurement materializes one generic Unity YAML " +
            "source at a time below the selected output project's Library/ResDB. " +
            "It compares the existing single-stream and document-range v4 routes " +
            "without applying a performance acceptance limit. It does not read " +
            "Assets, Packages, a representative source, or prior acceptance data; " +
            "start Unity; call AssetDatabase; emit or activate a profile; select an " +
            "activation threshold; run a five-Parser experiment; publish a " +
            "generation; use network access; or modify project or user configuration.");
        DocumentRangeV4CrossoverMeasurementReportWriter.Write(reportRoot, report);

        Console.WriteLine($"Crossover cells: {cells.Count}/" +
            DocumentRangeV4CrossoverMeasurementMatrix.Cells.Count);
        Console.WriteLine($"Status: {runStatus}");
        Console.WriteLine("Representative source executed: false");
        Console.WriteLine("Unity executed: false");
        Console.WriteLine("Profile candidate emitted: false");
        Console.WriteLine(
            $"Report JSON: {Path.Combine(reportRoot,
                DocumentRangeV4CrossoverMeasurementReportWriter.JsonFileName)}");
        Console.WriteLine(
            $"Report Markdown: {Path.Combine(reportRoot,
                DocumentRangeV4CrossoverMeasurementReportWriter.MarkdownFileName)}");
        return runStatus switch
        {
            DocumentRangeV4CrossoverMeasurementCodes.Completed => 0,
            DocumentRangeV4CrossoverMeasurementCodes.CompletedWithRouteFailures => 0,
            DocumentRangeV4CrossoverMeasurementCodes.AbortedBySafetyGuard => 2,
            _ => 1
        };
    }

    private DocumentRangeV4CrossoverMeasurementCellReceipt WithGeneratedSource(
        DocumentRangeV4CrossoverMeasurementCellDefinition definition,
        Func<DocumentRangeV4GeneratedCalibrationSource,
            DocumentRangeV4CrossoverMeasurementCellReceipt> action)
    {
        Reserve("measurement", definition.CellId, definition.SourceBytes);
        var workload = DocumentRangeV4CrossoverMeasurementMatrix.CreateWorkload(definition);
        var lease = DocumentRangeV4GeneratedSourceLease.Acquire(corpusRoot, workload);
        Exception? bodyFailure = null;
        try
        {
            return action(lease.Source);
        }
        catch (Exception exception)
        {
            bodyFailure = exception;
            throw;
        }
        finally
        {
            var release = lease.Release();
            sourceReleases.Add(release);
            if (!release.SourceUnchanged || !release.MetaUnchanged ||
                !release.DirectoryReleased || release.ErrorCode != null)
            {
                var cleanup = new DocumentRangeV4CrossoverMeasurementSafetyException(
                    DocumentRangeV4CrossoverMeasurementCodes.CleanupGuard,
                    release.ErrorMessage ??
                        "A generated measurement source did not release cleanly.");
                throw bodyFailure == null
                    ? cleanup
                    : new DocumentRangeV4CrossoverMeasurementSafetyException(
                        cleanup.Code,
                        cleanup.Message,
                        new AggregateException(bodyFailure, cleanup));
            }
        }
    }

    private void Reserve(string phase, string workloadId, long sourceBytes)
    {
        try
        {
            storage.Reserve(phase, workloadId, sourceBytes);
        }
        finally
        {
            storageReceipts.Clear();
            storageReceipts.AddRange(storage.Receipts);
        }
    }

    private void ApplyFinalLifecycleGuards(
        ref string? runStatus,
        ref string? errorCode,
        ref string? errorMessage)
    {
        var cleanupFailures = new List<string>();
        try
        {
            AddFailure(
                cleanupFailures,
                Directory.Exists(corpusRoot) &&
                    Directory.EnumerateFileSystemEntries(corpusRoot).Any(),
                "generated_corpus_not_empty");
        }
        catch (Exception exception)
        {
            cleanupFailures.Add("generated_corpus_inspection_failed");
            errorMessage = Sanitize(exception.Message);
        }
        AddFailure(
            cleanupFailures,
            sourceReleases.Any(value => !value.SourceUnchanged ||
                !value.MetaUnchanged || !value.DirectoryReleased ||
                value.ErrorCode != null),
            "generated_source_release");
        if (cleanupFailures.Count == 0)
        {
            return;
        }
        runStatus = DocumentRangeV4CrossoverMeasurementCodes.AbortedBySafetyGuard;
        errorCode = DocumentRangeV4CrossoverMeasurementCodes.CleanupGuard;
        errorMessage ??= "The generated measurement lifecycle did not close cleanly.";
        runFailures.AddRange(cleanupFailures);
    }

    private static DocumentRangeV4CalibrationExecutionProfile ExecutionProfile()
    {
        return new DocumentRangeV4CalibrationExecutionProfile(
            "generated-crossover-measurement-v1",
            ProfileVersion: 1,
            ActivationThresholdBytes:
                DocumentRangeV4SceneProfileV3ReplacementMatrix
                    .CandidateActivationThresholdBytes,
            MaximumSessionSpillBytes: ExecutionSpillReservationBytes,
            DeadlineMilliseconds: DocumentRangeV4CrossoverMeasurementMatrix
                .CompleteFileDeadlineMilliseconds);
    }

    private static void RequireFrozenBoundary()
    {
        if (DocumentRangeV4CrossoverMeasurementMatrix.StructuralLaneLimit !=
                DocumentRangeV4ProfileCodec.StructuralLaneLimit ||
            DocumentRangeV4CrossoverMeasurementMatrix
                .CompleteFileDeadlineMilliseconds !=
                DocumentRangeV4ProfileCodec.MaximumDeadlineMilliseconds ||
            DocumentRangeV4CrossoverMeasurementMatrix.Cells.Count != 8)
        {
            throw new InvalidOperationException(
                "The crossover measurement engine boundary drifted.");
        }
    }

    private string Sanitize(string value)
    {
        return value.Replace(outputProjectRoot, "<output-project>",
                StringComparison.OrdinalIgnoreCase)
            .Replace(corpusRoot, "<generated-corpus>",
                StringComparison.OrdinalIgnoreCase);
    }

    private DocumentRangeV4CrossoverMeasurementCellReceipt SanitizeCell(
        DocumentRangeV4CrossoverMeasurementCellReceipt value)
    {
        return value with
        {
            OrderedAttempts = value.OrderedAttempts.Select(item => item with
            {
                Attempt = item.Attempt with
                {
                    ErrorMessage = item.Attempt.ErrorMessage == null
                        ? null
                        : Sanitize(item.Attempt.ErrorMessage)
                }
            }).ToArray()
        };
    }

    private static void AddFailure(List<string> values, bool condition, string value)
    {
        if (condition)
        {
            values.Add(value);
        }
    }
}
