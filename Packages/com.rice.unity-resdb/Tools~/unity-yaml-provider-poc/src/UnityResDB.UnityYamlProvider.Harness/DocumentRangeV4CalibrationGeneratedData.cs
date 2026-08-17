using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Rice.UnityResDB.StableReader;

namespace Rice.UnityResDB.UnityYamlProvider;

internal sealed record DocumentRangeV4GeneratedCalibrationSource(
    DocumentRangeV4CalibrationWorkload Workload,
    string DirectoryPath,
    string SourcePath,
    string MetaPath,
    long SourceLength,
    long FirstDocumentStart,
    int DocumentCount,
    long PhysicalLineCount,
    int ExpectedFactCount,
    int ExpectedDiagnosticCount,
    string SourceSha256,
    string MetaSha256,
    FileSignature LockedSourceIdentity,
    FileSignature LockedMetaIdentity,
    long SourceLastWriteTicks,
    long MetaLastWriteTicks);

internal sealed record DocumentRangeV4CalibrationPlanningSetup(
    DocumentRangeV4GeneratedCalibrationSource Source,
    DocumentRangeV4ActiveProfile ActiveProfile,
    DocumentRangeV4AdmissionTicket Ticket,
    DocumentRangeV4PlanningIdentity Identity,
    string EngineBinaryHash);

internal static class DocumentRangeV4CalibrationGeneratedData
{
    public const string SourceGuid = "22222222222222222222222222222222";
    public const string LogicalPath = "Assets/Generated/document-range-v4-calibration.unity";
    private const int WriteBufferBytes = 64 * 1024;
    private const long CalibrationProcessMemoryCeilingBytes =
        16L * 1024 * 1024 * 1024;

    public static DocumentRangeV4GeneratedCalibrationSource Create(
        string corpusRoot,
        DocumentRangeV4CalibrationWorkload workload)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(corpusRoot);
        ArgumentNullException.ThrowIfNull(workload);
        var densitySegments = ValidateDensitySegments(workload);
        workload = workload with { DensitySegments = densitySegments };
        var directory = Path.Combine(corpusRoot, workload.VariantId);
        Directory.CreateDirectory(directory);
        var sourcePath = Path.Combine(directory, "generated-source.unity");
        var metaPath = sourcePath + ".meta";
        var prefix = Encoding.UTF8.GetBytes(
            "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n");
        if (workload.SourceBytes <= prefix.LongLength)
        {
            throw new InvalidOperationException("A calibration source is smaller than its envelope.");
        }
        var minimumDocumentBytes = MinimumDocumentBytes(workload);
        var lengths = BuildDocumentLengths(
            workload.SourceBytes - prefix.LongLength,
            workload.DocumentTargetBytes,
            minimumDocumentBytes);
        var paddingBuffer = new byte[WriteBufferBytes];
        Array.Fill(paddingBuffer, (byte)'x');
        long newlineCount = 2;
        var expectedFactCount = 0;
        var expectedDiagnosticCount = 0;
        using (var stream = new FileStream(
            sourcePath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            WriteBufferBytes,
            FileOptions.SequentialScan))
        {
            stream.Write(prefix);
            for (var documentIndex = 0; documentIndex < lengths.Count; documentIndex++)
            {
                var density = ResolveDensity(workload, stream.Position);
                newlineCount = checked(newlineCount + WriteDocument(
                    stream,
                    documentIndex,
                    lengths[documentIndex],
                    density.ExternalReferencesPerDocument,
                    density.DiagnosticsPerDocument,
                    paddingBuffer));
                expectedFactCount = checked(
                    expectedFactCount + density.ExternalReferencesPerDocument);
                expectedDiagnosticCount = checked(
                    expectedDiagnosticCount + density.DiagnosticsPerDocument);
            }
            stream.Flush(flushToDisk: false);
            if (stream.Length != workload.SourceBytes)
            {
                throw new InvalidOperationException(
                    "A generated calibration source did not reach its exact byte contract.");
            }
        }
        File.WriteAllText(
            metaPath,
            $"fileFormatVersion: 2\nguid: {SourceGuid}\n",
            new UTF8Encoding(false, true));
        var sourceSha = HashFile(sourcePath);
        var metaSha = HashFile(metaPath);
        return new DocumentRangeV4GeneratedCalibrationSource(
            workload,
            directory,
            sourcePath,
            metaPath,
            workload.SourceBytes,
            prefix.LongLength,
            lengths.Count,
            checked(newlineCount + 1),
            expectedFactCount,
            expectedDiagnosticCount,
            sourceSha,
            metaSha,
            WindowsFileIdentity.CapturePath(sourcePath),
            WindowsFileIdentity.CapturePath(metaPath),
            File.GetLastWriteTimeUtc(sourcePath).Ticks,
            File.GetLastWriteTimeUtc(metaPath).Ticks);
    }

    public static DocumentRangeV4ActiveProfile CreateProbeProfile(
        DocumentRangeV4CalibrationAxes axes,
        long activationThresholdBytes = 1,
        long maximumSessionSpillBytes = 1024L * 1024 * 1024,
        long deadlineMilliseconds = 120_000,
        string profileId = "generated-scene-calibration-probe-v1",
        int profileVersion = 1)
    {
        ArgumentNullException.ThrowIfNull(axes);
        var candidate = new DocumentRangeV4ProfileCandidate(
            DocumentRangeV4ProfileCodec.ProfileSchema,
            DocumentRangeV4ProfileCodec.ContractIdentity,
            profileId,
            profileVersion,
            Enabled: true,
            axes.TargetRangeBytes,
            axes.BoundarySearchBeforeBytes,
            axes.BoundarySearchAfterBytes,
            axes.SmallTailBytes,
            axes.MaximumMergedRangeBytes,
            deadlineMilliseconds,
            MaximumProcessWorkingSetBytes: CalibrationProcessMemoryCeilingBytes,
            maximumSessionSpillBytes,
            axes.WorkerBatchTargetBytes,
            axes.WorkerBatchItemLimit,
            PerLaneMemoryReservationBytes: 128L * 1024 * 1024,
            CoordinatorMemoryReservationBytes: 256L * 1024 * 1024,
            IntegrityMemoryReservationBytes: 256L * 1024 * 1024,
            ReductionMemoryReservationBytes: 256L * 1024 * 1024,
            new[]
            {
                new DocumentRangeV4ProviderProfile(
                    DocumentRangeV4ProviderKinds.Scene,
                    Enabled: true,
                    activationThresholdBytes)
            });
        var store = new DocumentRangeV4ProfileStore();
        var update = store.TryPromote(DocumentRangeV4ProfileCodec.SerializeCandidate(candidate));
        if (update is not { Accepted: true, Changed: true } || store.Active == null)
        {
            throw new InvalidOperationException(
                "The generated calibration probe profile did not promote.");
        }
        return store.Active;
    }

    public static DocumentRangeV4CalibrationPlanningSetup CreatePlanningSetup(
        DocumentRangeV4GeneratedCalibrationSource source,
        DocumentRangeV4ActiveProfile activeProfile)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(activeProfile);
        var prefix = ReadPrefix(source.SourcePath);
        var admission = DocumentRangeV4AdmissionFilter.Evaluate(
            LogicalPath,
            activeProfile,
            new DocumentRangeV4SourceMetaIdentityAdmission(
                SourceIdentitySucceeded: true,
                MetaIdentitySucceeded: true,
                PairIdentitySucceeded: true,
                source.SourceLength),
            prefix);
        if (!admission.Receipt.ParallelAttemptAdmitted || admission.Ticket == null)
        {
            throw new InvalidOperationException(
                "The generated calibration source did not pass Provider admission.");
        }
        return new DocumentRangeV4CalibrationPlanningSetup(
            source,
            activeProfile,
            admission.Ticket,
            new DocumentRangeV4PlanningIdentity(
                source.SourceSha256,
                source.MetaSha256,
                HashToken(source.SourceSha256 + ":" + source.MetaSha256)),
            HashAssembly());
    }

    public static DocumentRangeV4PlanningResult Plan(
        DocumentRangeV4CalibrationPlanningSetup setup,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(setup);
        using var sourceHandle = File.OpenHandle(
            setup.Source.SourcePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            FileOptions.RandomAccess);
        return DocumentRangeV4AutomaticPlanner.TryCreate(
            sourceHandle,
            new DocumentRangeV4PlanningRequest(
                setup.ActiveProfile,
                setup.Ticket,
                setup.Identity,
                setup.EngineBinaryHash),
            cancellationToken);
    }

    public static DocumentRangeV4CalibrationSemanticReceipt RunSingleStream(
        DocumentRangeV4GeneratedCalibrationSource source,
        DocumentRangeV4CalibrationAxes axes,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(axes);
        using var factDigest = new CanonicalItemDigest();
        using var diagnosticDigest = new CanonicalItemDigest();
        var factCount = 0;
        var diagnosticCount = 0;
        var limits = new FactBatchLimits(
            axes.WorkerBatchItemLimit,
            checked((int)axes.WorkerBatchTargetBytes));
        var validator = new ProviderAttemptLifecycleValidator(limits);
        ProviderAttemptTerminal? terminal = null;
        string? terminalFailureMessage = null;
        using var stream = new FileStream(
            source.SourcePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            64 * 1024,
            FileOptions.SequentialScan);
        using var reader = new StreamReader(
            stream,
            new UTF8Encoding(false, true),
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 64 * 1024,
            leaveOpen: false);
        var provider = new UnityYamlReferenceProvider().Execute(
            reader,
            "document-range-v4-calibration-baseline",
            LogicalPath,
            SourceGuid,
            limits,
            message =>
            {
                terminal = validator.Accept(message) ?? terminal;
                if (message is FileFailed failed)
                {
                    terminalFailureMessage = failed.FailureMessage;
                }
                if (message is not FactBatchProduced produced)
                {
                    return;
                }
                foreach (var fact in produced.Batch.Facts)
                {
                    factDigest.Append(ProviderFactJson.SerializeFact(fact));
                    factCount = checked(factCount + 1);
                }
            },
            diagnostic =>
            {
                diagnosticDigest.Append(JsonSerializer.SerializeToUtf8Bytes(
                    diagnostic,
                    ProviderFactJson.Options));
                diagnosticCount = checked(diagnosticCount + 1);
            },
            cancellationToken);
        var success = provider.Success && terminal is { CanCommit: true };
        return new DocumentRangeV4CalibrationSemanticReceipt(
            success,
            provider.SyntaxSummary?.DocumentCount ?? 0,
            source.PhysicalLineCount,
            factCount,
            diagnosticCount,
            source.SourceSha256,
            factDigest.Complete(),
            diagnosticDigest.Complete(),
            success ? null : terminal?.FailureCode ?? "single_stream_failed",
            success ? null : terminalFailureMessage ?? "Single-stream Provider failed.");
    }

    public static DocumentRangeV4CalibrationSemanticReceipt Semantics(
        DocumentRangeV4IntegrityReductionResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var receipt = result.Receipt;
        return new DocumentRangeV4CalibrationSemanticReceipt(
            receipt.Success,
            receipt.Integrity.DocumentCount,
            receipt.Integrity.PhysicalLineCount,
            receipt.CommittedFactCount,
            receipt.CommittedDiagnosticCount,
            receipt.Integrity.Sha256,
            receipt.FactEvidenceSha256,
            receipt.DiagnosticSha256,
            receipt.ErrorCode,
            receipt.ErrorMessage);
    }

    public static bool IsUnchanged(DocumentRangeV4GeneratedCalibrationSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return IsSourceUnchanged(source) && IsMetaUnchanged(source);
    }

    public static bool IsSourceUnchanged(DocumentRangeV4GeneratedCalibrationSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return new FileInfo(source.SourcePath).Length == source.SourceLength &&
            File.GetLastWriteTimeUtc(source.SourcePath).Ticks == source.SourceLastWriteTicks &&
            string.Equals(HashFile(source.SourcePath), source.SourceSha256, StringComparison.Ordinal);
    }

    public static bool IsMetaUnchanged(DocumentRangeV4GeneratedCalibrationSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return File.GetLastWriteTimeUtc(source.MetaPath).Ticks == source.MetaLastWriteTicks &&
            string.Equals(HashFile(source.MetaPath), source.MetaSha256, StringComparison.Ordinal);
    }

    public static string HashFile(string path)
    {
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            64 * 1024,
            FileOptions.SequentialScan);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    public static string HashToken(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))
            .ToLowerInvariant();
    }

    private static IReadOnlyList<long> BuildDocumentLengths(
        long totalDocumentBytes,
        IReadOnlyList<int> targetBytes,
        int minimumDocumentBytes)
    {
        if (totalDocumentBytes < minimumDocumentBytes || targetBytes.Count == 0 ||
            targetBytes.Any(value => value < minimumDocumentBytes))
        {
            throw new InvalidOperationException(
                "The generated document-size contract cannot fit its semantic body.");
        }
        var values = new List<long>();
        var remaining = totalDocumentBytes;
        var index = 0;
        while (remaining > 0)
        {
            var target = Math.Min((long)targetBytes[index % targetBytes.Count], remaining);
            if (remaining - target > 0 && remaining - target < minimumDocumentBytes)
            {
                target = remaining;
            }
            if (target < minimumDocumentBytes)
            {
                values[^1] = checked(values[^1] + target);
                break;
            }
            values.Add(target);
            remaining = checked(remaining - target);
            index++;
        }
        if (values.Sum() != totalDocumentBytes)
        {
            throw new InvalidOperationException(
                "Generated document intervals do not cover the requested source length.");
        }
        return values;
    }

    private static int MinimumDocumentBytes(DocumentRangeV4CalibrationWorkload workload)
    {
        return new[]
            {
                new DocumentRangeV4CalibrationDensitySegment(
                    0,
                    workload.SourceBytes,
                    workload.ExternalReferencesPerDocument,
                    workload.DiagnosticsPerDocument)
            }
            .Concat(workload.DensitySegments ??
                Array.Empty<DocumentRangeV4CalibrationDensitySegment>())
            .Max(value => checked(Encoding.UTF8.GetByteCount(BuildDocumentBody(
                documentIndex: 0,
                value.ExternalReferencesPerDocument,
                value.DiagnosticsPerDocument)) + 2));
    }

    private static long WriteDocument(
        Stream stream,
        int documentIndex,
        long intervalBytes,
        int externalReferencesPerDocument,
        int diagnosticsPerDocument,
        byte[] paddingBuffer)
    {
        var body = Encoding.UTF8.GetBytes(BuildDocumentBody(
            documentIndex,
            externalReferencesPerDocument,
            diagnosticsPerDocument));
        if (body.LongLength + 2 > intervalBytes)
        {
            throw new InvalidOperationException(
                "A generated semantic body exceeded its document interval.");
        }
        stream.Write(body);
        var remaining = checked(intervalBytes - body.LongLength);
        WritePadding(stream, remaining, paddingBuffer);
        return CountNewlines(body) + 1;
    }

    private static string BuildDocumentBody(
        int documentIndex,
        int externalReferencesPerDocument,
        int diagnosticsPerDocument)
    {
        var builder = new StringBuilder();
        builder.Append("--- !u!114 &");
        builder.Append(documentIndex + 1);
        builder.Append("\nMonoBehaviour:\n");
        for (var reference = 0; reference < externalReferencesPerDocument; reference++)
        {
            var ordinal = checked((long)documentIndex * 32 + reference + 1);
            builder.Append("  m_External");
            builder.Append(reference);
            builder.Append(": {fileID: ");
            builder.Append(1000 + reference);
            builder.Append(", guid: ");
            builder.Append(ordinal.ToString("x32"));
            builder.Append(", type: 3}\n");
        }
        for (var diagnostic = 0; diagnostic < diagnosticsPerDocument; diagnostic++)
        {
            builder.Append("  m_Local");
            builder.Append(diagnostic);
            builder.Append(": {fileID: ");
            builder.Append(3000 + diagnostic);
            builder.Append("}\n");
        }
        return builder.ToString();
    }

    private static IReadOnlyList<DocumentRangeV4CalibrationDensitySegment>
        ValidateDensitySegments(DocumentRangeV4CalibrationWorkload workload)
    {
        if (workload.ExternalReferencesPerDocument < 0 ||
            workload.DiagnosticsPerDocument < 0)
        {
            throw new InvalidOperationException(
                "Generated calibration density cannot be negative.");
        }

        var segments = (workload.DensitySegments ??
                Array.Empty<DocumentRangeV4CalibrationDensitySegment>())
            .ToArray();
        long previousEnd = 0;
        for (var index = 0; index < segments.Length; index++)
        {
            var segment = segments[index];
            if (segment.StartByteInclusive < 0 ||
                segment.StartByteInclusive >= segment.EndByteExclusive ||
                segment.EndByteExclusive > workload.SourceBytes ||
                segment.ExternalReferencesPerDocument < 0 ||
                segment.DiagnosticsPerDocument < 0)
            {
                throw new InvalidOperationException(
                    "A generated calibration density segment is invalid.");
            }
            if (index > 0 && segment.StartByteInclusive < previousEnd)
            {
                throw new InvalidOperationException(
                    "Generated calibration density segments must be ordered and non-overlapping.");
            }
            previousEnd = segment.EndByteExclusive;
        }
        return Array.AsReadOnly(segments);
    }

    private static DocumentRangeV4CalibrationDensitySegment ResolveDensity(
        DocumentRangeV4CalibrationWorkload workload,
        long documentStartByte)
    {
        foreach (var segment in workload.DensitySegments ??
            Array.Empty<DocumentRangeV4CalibrationDensitySegment>())
        {
            if (documentStartByte >= segment.StartByteInclusive &&
                documentStartByte < segment.EndByteExclusive)
            {
                return segment;
            }
        }
        return new DocumentRangeV4CalibrationDensitySegment(
            0,
            workload.SourceBytes,
            workload.ExternalReferencesPerDocument,
            workload.DiagnosticsPerDocument);
    }

    private static void WritePadding(Stream stream, long length, byte[] buffer)
    {
        if (length < 2)
        {
            throw new InvalidOperationException("Generated padding cannot form a complete line.");
        }
        stream.WriteByte((byte)'#');
        var remaining = length - 2;
        while (remaining > 0)
        {
            var count = (int)Math.Min(buffer.Length, remaining);
            stream.Write(buffer, 0, count);
            remaining -= count;
        }
        stream.WriteByte((byte)'\n');
    }

    private static long CountNewlines(ReadOnlySpan<byte> value)
    {
        var count = 0L;
        foreach (var item in value)
        {
            if (item == (byte)'\n')
            {
                count++;
            }
        }
        return count;
    }

    private static ReadOnlyMemory<byte> ReadPrefix(string path)
    {
        var buffer = new byte[DocumentRangeV4UnityYamlPrefixClassifier.MaximumPrefixProbeBytes];
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            buffer.Length,
            FileOptions.SequentialScan);
        var count = stream.Read(buffer);
        return buffer.AsMemory(0, count);
    }

    private static string HashAssembly()
    {
        var path = typeof(DocumentRangeV4CalibrationGeneratedData).Assembly.Location;
        if (string.IsNullOrWhiteSpace(path))
        {
            return HashToken("generated-calibration-engine-binary");
        }
        return HashFile(path);
    }
}
