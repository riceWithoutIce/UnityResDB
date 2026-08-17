namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed class DocumentRangeV4LaneStepMeasurementSafetyException : Exception
{
    public DocumentRangeV4LaneStepMeasurementSafetyException(
        string code,
        string message,
        Exception? innerException = null)
        : base(message, innerException)
    {
        Code = code;
    }

    public string Code { get; }
}

internal sealed class DocumentRangeV4LaneStepMeasurementRunner
{
    public const string ContractMode =
        "document-range-v4-four-to-five-lane-measurement-contract";
    public const string MeasurementMode =
        "document-range-v4-four-to-five-lane-measurement";
    internal const string SuiteRevision =
        "unity-yaml-document-range-v4-four-to-five-lane-measurement-slice-1";
    internal const string ReportSchema =
        "unity-yaml-document-range-v4-four-to-five-lane-measurement-report-v1";
    private const long Gibibyte = 1024L * 1024 * 1024;
    private const long ExecutionSpillReservationBytes = 8 * Gibibyte;
    private const long FixedStorageHeadroomBytes = 8 * Gibibyte;
    private const string MeasurementProfileId =
        "generated-four-to-five-lane-measurement-v1";

    private readonly List<DocumentRangeV4SceneProfileV3StorageReceipt> storageReceipts =
        new();
    private readonly List<DocumentRangeV4GeneratedSourceReleaseReceipt> sourceReleases =
        new();
    private readonly List<DocumentRangeV4LaneStepMeasurementCellReceipt> cells = new();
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
        corpusRoot = options.CreateDocumentRangeV4LaneStepMeasurementCorpusRunRoot();
        var reportRoot = options.CreateDocumentRangeV4LaneStepMeasurementReportRunRoot();
        executor = new DocumentRangeV4CalibrationExecutor(
            outputProjectRoot,
            "generated-four-to-five-lane-measurement-v1");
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
                DocumentRangeV4LaneStepMeasurementMatrix.SourceBytes);
            foreach (var definition in DocumentRangeV4LaneStepMeasurementMatrix.Cells)
            {
                Console.WriteLine(
                    $"Running four-to-five lane cell {definition.CellId} " +
                    $"({definition.SourceBytes} bytes).");
                var receipt = WithGeneratedSource(definition, source =>
                    SanitizeCell(DocumentRangeV4LaneStepMeasurementAnalysis.BuildCell(
                        definition,
                        source,
                        RunScheduledCell(source))));
                cells.Add(receipt);
                Console.WriteLine(
                    $"Completed {definition.CellId}: " +
                    $"{receipt.WarmPairedRatioDistribution.SampleCount} warm pairs, " +
                    $"median B/A " +
                    $"{receipt.WarmPairedRatioDistribution.Median?.ToString("F6") ?? "n/a"}.");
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
        catch (DocumentRangeV4LaneStepMeasurementSafetyException exception)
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
        runStatus ??= DocumentRangeV4LaneStepMeasurementAnalysis.CompletedStatus(cells);
        var fiveParserExecuted = cells.SelectMany(value => value.OrderedAttempts)
            .Any(value => string.Equals(
                value.Attempt.Route,
                DocumentRangeV4LaneStepMeasurementMatrix.FiveLaneRoute,
                StringComparison.Ordinal));
        var report = new DocumentRangeV4LaneStepMeasurementReport(
            ReportSchema,
            SuiteRevision,
            DocumentRangeV4LaneStepMeasurementMatrix.ContractIdentity,
            DocumentRangeV4LaneStepMeasurementMatrix.MatrixIdentity,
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
            DocumentRangeV4LaneStepMeasurementMatrix
                .CompleteFileDeadlineMilliseconds,
            DocumentRangeV4LaneStepMeasurementMatrix.StructuralLaneLimit,
            "final_range_count=worker_count=parser_count:4_to_5",
            new[] { "target_range_bytes" },
            DocumentRangeV4LaneStepMeasurementMatrix.FourLane,
            DocumentRangeV4LaneStepMeasurementMatrix.FiveLane,
            DocumentRangeV4LaneStepMeasurementMatrix.Schedule,
            DocumentRangeV4CrossoverMeasurementAnalysis.CaptureEnvironment(
                outputProjectRoot),
            storageReceipts.ToArray(),
            sourceReleases.ToArray(),
            cells.ToArray(),
            runFailures.Distinct(StringComparer.Ordinal).ToArray(),
            PerformanceAdjudicated: false,
            RepresentativeSourceExecuted: false,
            UnityExecuted: false,
            ProfileCandidateEmitted: false,
            ActivationThresholdSelected: false,
            fiveParserExecuted,
            "This generated-only controlled measurement materializes one generic " +
            "Unity YAML source at a time below the selected output project's " +
            "Library/ResDB. Within each cell, both treatments read the exact same " +
            "source and use the same execution contract. Only target_range_bytes " +
            "differs externally, producing exact 4-lane and 5-lane plans; all " +
            "downstream range, scheduling, resource, and timing changes are measured " +
            "consequences. Performance never adjudicates the result. The run does not " +
            "read Assets, Packages, a representative source, or prior acceptance " +
            "data; start Unity; call AssetDatabase; emit or activate a profile; " +
            "select an activation threshold; publish a generation; use network " +
            "access; or modify project or user configuration.");
        DocumentRangeV4LaneStepMeasurementReportWriter.Write(reportRoot, report);

        Console.WriteLine($"Four-to-five lane cells: {cells.Count}/" +
            DocumentRangeV4LaneStepMeasurementMatrix.Cells.Count);
        Console.WriteLine($"Status: {runStatus}");
        Console.WriteLine($"Five Parser experiment executed: {fiveParserExecuted}");
        Console.WriteLine("Representative source executed: false");
        Console.WriteLine("Unity executed: false");
        Console.WriteLine("Profile candidate emitted: false");
        Console.WriteLine(
            $"Report JSON: {Path.Combine(reportRoot,
                DocumentRangeV4LaneStepMeasurementReportWriter.JsonFileName)}");
        Console.WriteLine(
            $"Report Markdown: {Path.Combine(reportRoot,
                DocumentRangeV4LaneStepMeasurementReportWriter.MarkdownFileName)}");
        return runStatus switch
        {
            DocumentRangeV4CrossoverMeasurementCodes.Completed => 0,
            DocumentRangeV4CrossoverMeasurementCodes.CompletedWithRouteFailures => 0,
            DocumentRangeV4CrossoverMeasurementCodes.AbortedBySafetyGuard => 2,
            _ => 1
        };
    }

    private DocumentRangeV4LaneStepScheduledCell RunScheduledCell(
        DocumentRangeV4GeneratedCalibrationSource source)
    {
        return DocumentRangeV4LaneStepExecutor.Run(
            executor,
            source,
            DocumentRangeV4LaneStepMeasurementMatrix.FourLane.Axes,
            DocumentRangeV4LaneStepMeasurementMatrix.FiveLane.Axes,
            DocumentRangeV4LaneStepMeasurementMatrix.Schedule,
            new DocumentRangeV4CalibrationExecutionProfile(
                MeasurementProfileId,
                ProfileVersion: 1,
                DocumentRangeV4SceneProfileV3ReplacementMatrix
                    .CandidateActivationThresholdBytes,
                ExecutionSpillReservationBytes,
                DocumentRangeV4LaneStepMeasurementMatrix
                    .CompleteFileDeadlineMilliseconds),
            DocumentRangeV4LaneStepMeasurementAnalysis.ShouldStopAfterAttempt);
    }

    private DocumentRangeV4LaneStepMeasurementCellReceipt WithGeneratedSource(
        DocumentRangeV4LaneStepMeasurementCellDefinition definition,
        Func<DocumentRangeV4GeneratedCalibrationSource,
            DocumentRangeV4LaneStepMeasurementCellReceipt> action)
    {
        Reserve("measurement", definition.CellId, definition.SourceBytes);
        var workload = DocumentRangeV4LaneStepMeasurementMatrix.CreateWorkload(definition);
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
                var cleanup = new DocumentRangeV4LaneStepMeasurementSafetyException(
                    DocumentRangeV4CrossoverMeasurementCodes.CleanupGuard,
                    release.ErrorMessage ??
                        "A generated measurement source did not release cleanly.");
                throw bodyFailure == null
                    ? cleanup
                    : new DocumentRangeV4LaneStepMeasurementSafetyException(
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
        var failures = new List<string>();
        try
        {
            AddFailure(
                failures,
                Directory.Exists(corpusRoot) &&
                    Directory.EnumerateFileSystemEntries(corpusRoot).Any(),
                "generated_corpus_not_empty");
        }
        catch (Exception exception)
        {
            failures.Add("generated_corpus_inspection_failed");
            errorMessage = Sanitize(exception.Message);
        }
        AddFailure(
            failures,
            sourceReleases.Any(value => !value.SourceUnchanged ||
                !value.MetaUnchanged || !value.DirectoryReleased ||
                value.ErrorCode != null),
            "generated_source_release");
        if (failures.Count == 0)
        {
            return;
        }
        runStatus = DocumentRangeV4CrossoverMeasurementCodes.AbortedBySafetyGuard;
        errorCode = DocumentRangeV4CrossoverMeasurementCodes.CleanupGuard;
        errorMessage ??= "The generated measurement lifecycle did not close cleanly.";
        runFailures.AddRange(failures);
    }

    private static void RequireFrozenBoundary()
    {
        var four = DocumentRangeV4LaneStepMeasurementMatrix.FourLane;
        var five = DocumentRangeV4LaneStepMeasurementMatrix.FiveLane;
        if (DocumentRangeV4LaneStepMeasurementMatrix.StructuralLaneLimit !=
                DocumentRangeV4ProfileCodec.StructuralLaneLimit ||
            DocumentRangeV4LaneStepMeasurementMatrix
                .CompleteFileDeadlineMilliseconds !=
                DocumentRangeV4ProfileCodec.MaximumDeadlineMilliseconds ||
            DocumentRangeV4LaneStepMeasurementMatrix.Cells.Count != 2 ||
            four.ExpectedLaneCount != 4 || five.ExpectedLaneCount != 5 ||
            !DocumentRangeV4LaneStepMeasurementMatrix.OnlyTargetRangeBytesDiffers(
                four.Axes,
                five.Axes))
        {
            throw new InvalidOperationException(
                "The four-to-five lane measurement boundary drifted.");
        }
    }

    private string Sanitize(string value)
    {
        return value.Replace(outputProjectRoot, "<output-project>",
                StringComparison.OrdinalIgnoreCase)
            .Replace(corpusRoot, "<generated-corpus>",
                StringComparison.OrdinalIgnoreCase);
    }

    private DocumentRangeV4LaneStepMeasurementCellReceipt SanitizeCell(
        DocumentRangeV4LaneStepMeasurementCellReceipt value)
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
