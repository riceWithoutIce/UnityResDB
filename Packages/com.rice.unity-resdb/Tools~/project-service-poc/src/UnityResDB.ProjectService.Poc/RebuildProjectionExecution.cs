using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.ProjectService;

internal sealed record RebuildProjectionExecutionRequest(
    string ProjectRoot,
    string RunId,
    string DatasetDirectory,
    string ExpectedManifestSha256,
    string RouteEvidencePath,
    string SettingsPath,
    string SourceSnapshotSha256,
    string OutputRoot)
{
    public void Validate(ProjectServicePaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentException.ThrowIfNullOrWhiteSpace(ProjectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(RunId);
        ArgumentException.ThrowIfNullOrWhiteSpace(DatasetDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(RouteEvidencePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(SettingsPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(OutputRoot);
        ExternalControlProtocol.RequireSha256(
            ExpectedManifestSha256,
            "rebuild_projection_execution.expected_manifest_sha256");
        ExternalControlProtocol.RequireSha256(
            SourceSnapshotSha256,
            "rebuild_projection_execution.source_snapshot_sha256");
        if (!IsRunId(RunId) ||
            !string.Equals(
                Path.GetFullPath(ProjectRoot).TrimEnd('\\', '/'),
                paths.ProjectRoot,
                StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(
                Path.GetFullPath(OutputRoot).TrimEnd('\\', '/'),
                Path.GetFullPath(paths.ReportRoot).TrimEnd('\\', '/'),
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_execution_request_invalid",
                "Projection execution identity or owned output root is invalid.");
        }
        paths.AssertOwned(OutputRoot, allowReport: true);
    }

    private static bool IsRunId(string value) =>
        value.Length is >= 1 and <= 80 &&
        char.IsAsciiLetterOrDigit(value[0]) &&
        value.All(character => char.IsAsciiLetterOrDigit(character) ||
            character is '.' or '_' or '-');
}

internal sealed record RebuildProjectionExecutionDisposition(
    string Schema,
    string RunId,
    string Decision,
    string Reason,
    string InitiatingReason,
    string? CleanupReason,
    string ExpectedDatasetManifestSha256,
    string SourceSnapshotSha256,
    string SettingsConfigurationSha256,
    string EffectiveProfileConfigurationSha256,
    string RouteEvidenceSha256,
    string InputProjectionSha256,
    bool EligibleForUserAuthorization,
    RebuildProjectionReport? Report,
    string OutputOwnership,
    string CleanupOutcome)
{
    public const string ExpectedSchema = "resdb-rebuild-projection-execution-v1";
    public const string OwnedOutput = "project_service_report_root";

    public void Validate()
    {
        ExternalControlProtocol.RequireSha256(
            ExpectedDatasetManifestSha256,
            "projection_execution.expected_dataset_manifest_sha256");
        ExternalControlProtocol.RequireSha256(
            SourceSnapshotSha256,
            "projection_execution.source_snapshot_sha256");
        if (Schema != ExpectedSchema ||
            string.IsNullOrWhiteSpace(RunId) || RunId.Length > 80 ||
            Decision is not (
                RebuildProjectionDecision.EligibleForUserAuthorization or
                RebuildProjectionDecision.FocusedOptimizationRequired or
                RebuildProjectionDecision.ArchitectureAdjustmentRequired or
                RebuildProjectionDecision.Inconclusive or
                RebuildProjectionDecision.Blocked) ||
            !IsReason(Reason) || !IsReason(InitiatingReason) ||
            Reason != InitiatingReason ||
            (CleanupReason is { } cleanupReason && !IsReason(cleanupReason)) ||
            (CleanupReason != null && CleanupOutcome != "failed") ||
            (CleanupReason == null && CleanupOutcome == "failed") ||
            OutputOwnership != OwnedOutput ||
            CleanupOutcome is not ("removed" or "not_started" or "failed" or "uncertain"))
        {
            throw Invalid("Projection execution disposition identity is invalid.");
        }
        RequireOptionalSha256(SettingsConfigurationSha256);
        RequireOptionalSha256(EffectiveProfileConfigurationSha256);
        RequireOptionalSha256(RouteEvidenceSha256);
        RequireOptionalSha256(InputProjectionSha256);

        if (Report == null)
        {
            if (Decision != RebuildProjectionDecision.Blocked ||
                EligibleForUserAuthorization)
            {
                throw Invalid("A blocked execution disposition contains eligible report state.");
            }
            return;
        }

        Report.Validate();
        if (Decision != Report.Projection.Decision || Reason != Report.Projection.Reason ||
            InitiatingReason != Reason || CleanupReason != null ||
            SourceSnapshotSha256 != Report.SourceSnapshotSha256 ||
            ExpectedDatasetManifestSha256 !=
                Report.InputProjection.DatasetManifestSha256 ||
            SettingsConfigurationSha256 !=
                Report.InputProjection.SettingsConfigurationSha256 ||
            EffectiveProfileConfigurationSha256 !=
                Report.InputProjection.EffectiveProfileConfigurationSha256 ||
            RouteEvidenceSha256 != Report.InputProjection.RouteEvidence?.EvidenceSha256 ||
            InputProjectionSha256 != Report.InputProjectionSha256 ||
            EligibleForUserAuthorization !=
                (Decision == RebuildProjectionDecision.EligibleForUserAuthorization) ||
            CleanupOutcome != "removed")
        {
            throw Invalid("Projection execution disposition lost its report binding.");
        }
    }

    private static void RequireOptionalSha256(string value)
    {
        if (value.Length != 0 && !IndexWorkerProtocol.IsLowerHex(value, 64))
        {
            throw Invalid("Projection execution disposition contains an invalid digest.");
        }
    }

    private static bool IsReason(string value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= 128 &&
        value.All(character => character is >= 'a' and <= 'z' or
            >= '0' and <= '9' or '_');

    private static ProjectServiceContractException Invalid(string message) => new(
        "rebuild_projection_execution_disposition_invalid",
        message);
}

internal sealed class RebuildProjectionCalibrationCleanupException : Exception
{
    public const string FailureCode = "rebuild_projection_calibration_cleanup_failed";

    public RebuildProjectionCalibrationCleanupException(
        Exception initiatingFailure,
        Exception cleanupFailure)
        : base(
            "Projection calibration cleanup failed after an initiating failure.",
            new AggregateException(initiatingFailure, cleanupFailure))
    {
        ArgumentNullException.ThrowIfNull(initiatingFailure);
        ArgumentNullException.ThrowIfNull(cleanupFailure);
        InitiatingReason = FailureReason(
            initiatingFailure,
            "rebuild_projection_execution_failed");
        CleanupReason = FailureReason(cleanupFailure, FailureCode);
    }

    public string InitiatingReason { get; }

    public string CleanupReason { get; }

    public string Code => FailureCode;

    private static string FailureReason(Exception exception, string fallback) =>
        exception switch
        {
            OperationCanceledException => "rebuild_projection_execution_cancelled",
            ProjectServiceContractException value => value.Code,
            IndexWorkerContractException value => value.Code,
            _ => fallback
        };
}

internal interface IRebuildProjectionExecutionFileSystem
{
    void DeleteFile(string path);

    bool FileExists(string path);
}

internal sealed class SystemRebuildProjectionExecutionFileSystem :
    IRebuildProjectionExecutionFileSystem
{
    public static readonly SystemRebuildProjectionExecutionFileSystem Instance = new();

    private SystemRebuildProjectionExecutionFileSystem()
    {
    }

    public void DeleteFile(string path) => File.Delete(path);

    public bool FileExists(string path) => File.Exists(path);
}

internal static class RebuildProjectionExecutionCoordinator
{
    public const string OutputFileName = "rebuild-projection-execution.json";

    public static Task<RebuildProjectionExecutionDisposition> ExecuteAsync(
        RebuildProjectionExecutionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var paths = new ProjectServicePaths(request.ProjectRoot, request.RunId);
        return ExecuteCoreAsync(
            paths,
            request,
            requireRepresentativeMinimum: true,
            new RebuildProjectionGateContractTests.ProductionProjectionCellExecutor(paths),
            SystemRebuildProjectionExecutionFileSystem.Instance,
            cancellationToken);
    }

    internal static Task<RebuildProjectionExecutionDisposition> ExecuteBoundedFixtureAsync(
        ProjectServicePaths paths,
        RebuildProjectionExecutionRequest request,
        IRebuildProjectionCellExecutor? executor = null,
        IRebuildProjectionExecutionFileSystem? fileSystem = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(request);
        return ExecuteCoreAsync(
            paths,
            request,
            requireRepresentativeMinimum: false,
            executor ??
                new RebuildProjectionGateContractTests.ProductionProjectionCellExecutor(paths),
            fileSystem ?? SystemRebuildProjectionExecutionFileSystem.Instance,
            cancellationToken);
    }

    private static async Task<RebuildProjectionExecutionDisposition> ExecuteCoreAsync(
        ProjectServicePaths paths,
        RebuildProjectionExecutionRequest request,
        bool requireRepresentativeMinimum,
        IRebuildProjectionCellExecutor executor,
        IRebuildProjectionExecutionFileSystem fileSystem,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(executor);
        ArgumentNullException.ThrowIfNull(fileSystem);
        request.Validate(paths);
        var datasetPaths = new RepresentativeDatasetPaths(
            paths.ProjectRoot,
            request.DatasetDirectory);
        var routeEvidencePath = datasetPaths.AssertEvidencePath(
            request.RouteEvidencePath,
            "projection route evidence");
        var settingsPath = datasetPaths.AssertEvidencePath(
            request.SettingsPath,
            "projection settings evidence");
        if (Path.GetFileName(routeEvidencePath) !=
                RebuildProjectionExecutionArtifactCodec.RouteEvidenceFileName ||
            Path.GetFileName(settingsPath) !=
                RebuildProjectionExecutionArtifactCodec.SettingsFileName)
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_execution_artifact_path_invalid",
                "Projection execution artifacts require their canonical names.");
        }

        var committedSettingsPath = datasetPaths.AssertEvidencePath(
            Path.Combine(
                datasetPaths.CaptureDirectory,
                RebuildProjectionExecutionArtifactCodec.SettingsFileName),
            "projection settings evidence");
        var committedRouteEvidencePath = datasetPaths.AssertEvidencePath(
            Path.Combine(
                datasetPaths.CaptureDirectory,
                RebuildProjectionExecutionArtifactCodec.RouteEvidenceFileName),
            "projection route evidence");
        if (!string.Equals(settingsPath, committedSettingsPath, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(routeEvidencePath, committedRouteEvidencePath, StringComparison.OrdinalIgnoreCase))
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_execution_artifact_path_invalid",
                "Projection execution artifacts must be the canonical capture-level pair.");
        }

        var outputPath = Path.Combine(request.OutputRoot, OutputFileName);
        paths.AssertOwned(outputPath, allowReport: true);
        if (File.Exists(outputPath) || Directory.Exists(outputPath))
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_execution_output_exists",
                "Projection execution requires a new owned disposition path.");
        }

        IndexWorkerAttemptSettingsHandoff? settings = null;
        RebuildProjectionRouteEvidence? routeEvidence = null;
        var routeEvidenceSha256 = string.Empty;
        var inputSha256 = string.Empty;
        var cleanupOutcome = "not_started";
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var pair = ProjectionEvidencePairCodec.ReadCommitted(datasetPaths);
            settings = pair.Settings;
            routeEvidence = pair.RouteEvidence;
            routeEvidenceSha256 = routeEvidence.ComputeSha256();
            var inputPath = datasetPaths.AssertEvidencePath(
                Path.Combine(
                    datasetPaths.CaptureDirectory,
                    RebuildProjectionDatasetAdapter.InputFileName),
                "projection transient input");
            var input = requireRepresentativeMinimum
                ? RebuildProjectionDatasetAdapter.CreateAndWrite(
                    paths,
                    request.DatasetDirectory,
                    request.ExpectedManifestSha256,
                    request.SourceSnapshotSha256,
                    settings,
                    routeEvidence,
                    inputPath,
                    cancellationToken)
                : RebuildProjectionDatasetAdapter.CreateAndWriteBoundedFixture(
                    paths,
                    request.DatasetDirectory,
                    request.ExpectedManifestSha256,
                    request.SourceSnapshotSha256,
                    settings,
                    routeEvidence,
                    inputPath,
                    cancellationToken);
            inputSha256 = RebuildProjectionInputCodec.ComputeSha256(input);
            try
            {
                fileSystem.DeleteFile(inputPath);
                if (fileSystem.FileExists(inputPath))
                {
                    throw new IOException("Projection input remained after owned cleanup.");
                }
                cleanupOutcome = "removed";
            }
            catch (Exception exception)
            {
                cleanupOutcome = "failed";
                throw new ProjectServiceContractException(
                    "rebuild_projection_input_cleanup_failed",
                    "The transient projection input did not clean up.",
                    exception);
            }

            var report = await RebuildProjectionGateRunner.EvaluateAsync(
                    request.SourceSnapshotSha256,
                    input,
                    executor,
                    cancellationToken)
                .ConfigureAwait(false);
            var disposition = new RebuildProjectionExecutionDisposition(
                RebuildProjectionExecutionDisposition.ExpectedSchema,
                request.RunId,
                report.Projection.Decision,
                report.Projection.Reason,
                report.Projection.Reason,
                null,
                request.ExpectedManifestSha256,
                request.SourceSnapshotSha256,
                settings.SettingsConfigurationHash,
                settings.EffectiveProfileConfigurationHash,
                routeEvidenceSha256,
                inputSha256,
                report.Projection.Decision ==
                    RebuildProjectionDecision.EligibleForUserAuthorization,
                report,
                RebuildProjectionExecutionDisposition.OwnedOutput,
                cleanupOutcome);
            return Persist(paths, outputPath, disposition);
        }
        catch (RebuildProjectionCalibrationCleanupException exception)
        {
            return Persist(paths, outputPath, Blocked(
                request,
                settings,
                routeEvidenceSha256,
                exception.InitiatingReason,
                inputSha256,
                cleanupOutcome: "failed",
                initiatingReason: exception.InitiatingReason,
                cleanupReason: exception.CleanupReason));
        }
        catch (OperationCanceledException)
        {
            return Persist(paths, outputPath, Blocked(
                request,
                settings,
                routeEvidenceSha256,
                "rebuild_projection_execution_cancelled",
                inputSha256,
                cleanupOutcome));
        }
        catch (ProjectServiceContractException exception)
        {
            var cleanupReason = exception.Code.Contains(
                "cleanup",
                StringComparison.Ordinal)
                ? exception.Code
                : null;
            if (cleanupReason != null)
            {
                cleanupOutcome = "failed";
            }
            return Persist(paths, outputPath, Blocked(
                request,
                settings,
                routeEvidenceSha256,
                exception.Code,
                inputSha256: inputSha256,
                cleanupOutcome: cleanupOutcome,
                initiatingReason: exception.Code,
                cleanupReason: cleanupReason));
        }
        catch (IndexWorkerContractException exception)
        {
            return Persist(paths, outputPath, Blocked(
                request,
                settings,
                routeEvidenceSha256,
                exception.Code,
                inputSha256: inputSha256,
                cleanupOutcome: cleanupOutcome,
                initiatingReason: exception.Code));
        }
        catch
        {
            return Persist(paths, outputPath, Blocked(
                request,
                settings,
                routeEvidenceSha256,
                "rebuild_projection_execution_failed",
                inputSha256: inputSha256,
                cleanupOutcome: cleanupOutcome == "removed" ? "uncertain" : cleanupOutcome,
                initiatingReason: "rebuild_projection_execution_failed"));
        }
    }

    private static RebuildProjectionExecutionDisposition Blocked(
        RebuildProjectionExecutionRequest request,
        IndexWorkerAttemptSettingsHandoff? settings,
        string routeEvidenceSha256,
        string reason,
        string inputSha256,
        string cleanupOutcome,
        string? initiatingReason = null,
        string? cleanupReason = null) => new(
            RebuildProjectionExecutionDisposition.ExpectedSchema,
            request.RunId,
            RebuildProjectionDecision.Blocked,
            NormalizeReason(reason),
            NormalizeReason(initiatingReason ?? reason),
            cleanupReason == null ? null : NormalizeReason(cleanupReason),
            request.ExpectedManifestSha256,
            request.SourceSnapshotSha256,
            settings?.SettingsConfigurationHash ?? string.Empty,
            settings?.EffectiveProfileConfigurationHash ?? string.Empty,
            routeEvidenceSha256,
            inputSha256.Length == 0 ? string.Empty : inputSha256,
            EligibleForUserAuthorization: false,
            Report: null,
            RebuildProjectionExecutionDisposition.OwnedOutput,
            cleanupOutcome);

    private static string NormalizeReason(string value)
    {
        var normalized = new string(value.Select(character =>
                character is >= 'a' and <= 'z' or >= '0' and <= '9' or '_'
                    ? character
                    : '_')
            .Take(128)
            .ToArray());
        return string.IsNullOrWhiteSpace(normalized)
            ? "rebuild_projection_execution_failed"
            : normalized;
    }

    private static RebuildProjectionExecutionDisposition Persist(
        ProjectServicePaths paths,
        string outputPath,
        RebuildProjectionExecutionDisposition disposition)
    {
        disposition.Validate();
        paths.AssertOwned(Path.GetDirectoryName(outputPath)!, allowReport: true);
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        RebuildProjectionExecutionDispositionCodec.WriteNew(outputPath, disposition);
        return RebuildProjectionExecutionDispositionCodec.Read(outputPath);
    }
}

internal static class RebuildProjectionExecutionArtifactCodec
{
    public const string RouteEvidenceFileName = "projection-route-evidence.json";
    public const string SettingsFileName = "projection-settings.json";
    private const int MaximumRouteEvidenceBytes = 256 * 1024 * 1024;
    private const int MaximumSettingsBytes = 128 * 1024;

    public static IndexWorkerAttemptSettingsHandoff ReadSettings(string path)
    {
        var settings = ReadCanonical<IndexWorkerAttemptSettingsHandoff>(
            path,
            MaximumSettingsBytes,
            "rebuild_projection_settings_invalid");
        settings.Validate();
        return settings;
    }

    public static RebuildProjectionRouteEvidence ReadRouteEvidence(
        string path,
        IndexWorkerAttemptSettingsHandoff settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var evidence = ReadCanonical<RebuildProjectionRouteEvidence>(
            path,
            MaximumRouteEvidenceBytes,
            "rebuild_projection_route_evidence_invalid");
        evidence.Validate(evidence.DatasetRecordsSha256, settings);
        return evidence;
    }

    internal static void WriteSettings(
        string path,
        IndexWorkerAttemptSettingsHandoff settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Validate();
        WriteNew(path, SerializeCanonical(settings, MaximumSettingsBytes));
    }

    internal static void WriteRouteEvidence(
        string path,
        RebuildProjectionRouteEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        WriteNew(path, SerializeCanonical(evidence, MaximumRouteEvidenceBytes));
    }

    private static T ReadCanonical<T>(string path, int maximumBytes, string errorCode)
        where T : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var info = new FileInfo(path);
        if (!info.Exists || info.Length is < 2 || info.Length > maximumBytes)
        {
            throw new ProjectServiceContractException(
                errorCode,
                "Projection execution evidence is missing, empty, or oversized.");
        }
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length != info.Length || bytes[^1] != (byte)'\n' ||
            bytes.Length > 1 && bytes[^2] == (byte)'\r')
        {
            throw new ProjectServiceContractException(
                errorCode,
                "Projection execution evidence is not one canonical document.");
        }
        try
        {
            StrictJson.RejectDuplicateProperties(bytes.AsSpan(0, bytes.Length - 1));
            var value = JsonSerializer.Deserialize<T>(
                    bytes.AsSpan(0, bytes.Length - 1),
                    Options)
                ?? throw new JsonException("Projection execution evidence was null.");
            if (!bytes.AsSpan().SequenceEqual(SerializeCanonical(value, maximumBytes)))
            {
                throw new ProjectServiceContractException(
                    errorCode,
                    "Projection execution evidence is not canonical JSON.");
            }
            return value;
        }
        catch (ProjectServiceContractException)
        {
            throw;
        }
        catch (Exception exception) when (exception is JsonException or OverflowException)
        {
            throw new ProjectServiceContractException(
                errorCode,
                "Projection execution evidence is not strict JSON.",
                exception);
        }
    }

    private static byte[] SerializeCanonical<T>(T value, int maximumBytes)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(value, Options);
        var bytes = new byte[checked(json.Length + 1)];
        if (bytes.Length > maximumBytes)
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_execution_artifact_oversized",
                "Projection execution evidence exceeds its bounded size.");
        }
        json.CopyTo(bytes, 0);
        bytes[^1] = (byte)'\n';
        return bytes;
    }

    private static void WriteNew(string path, byte[] bytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        using var stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            16 * 1024,
            FileOptions.WriteThrough);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        MaxDepth = 32,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) }
    };
}

internal static class RebuildProjectionExecutionDispositionCodec
{
    public const int MaximumDispositionBytes = 256 * 1024;

    public static void WriteNew(
        string path,
        RebuildProjectionExecutionDisposition disposition)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        disposition.Validate();
        var bytes = SerializeCanonical(disposition);
        var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                16 * 1024,
                FileOptions.WriteThrough))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporaryPath, path);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    public static RebuildProjectionExecutionDisposition Read(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var info = new FileInfo(path);
        if (!info.Exists || info.Length is < 2 or > MaximumDispositionBytes)
        {
            throw Invalid("Projection execution disposition is missing or oversized.");
        }
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length != info.Length || bytes[^1] != (byte)'\n' ||
            bytes.Length > 1 && bytes[^2] == (byte)'\r')
        {
            throw Invalid("Projection execution disposition is not canonical LF JSON.");
        }
        try
        {
            StrictJson.RejectDuplicateProperties(bytes.AsSpan(0, bytes.Length - 1));
            var disposition = JsonSerializer.Deserialize<RebuildProjectionExecutionDisposition>(
                    bytes.AsSpan(0, bytes.Length - 1),
                    Options)
                ?? throw new JsonException("Projection execution disposition was null.");
            disposition.Validate();
            if (!bytes.AsSpan().SequenceEqual(SerializeCanonical(disposition)))
            {
                throw Invalid("Projection execution disposition is not canonical JSON.");
            }
            return disposition;
        }
        catch (ProjectServiceContractException)
        {
            throw;
        }
        catch (JsonException exception)
        {
            throw new ProjectServiceContractException(
                "rebuild_projection_execution_disposition_json_invalid",
                "Projection execution disposition is not strict JSON.",
                exception);
        }
    }

    public static byte[] SerializeCanonical(
        RebuildProjectionExecutionDisposition disposition)
    {
        ArgumentNullException.ThrowIfNull(disposition);
        disposition.Validate();
        var json = JsonSerializer.SerializeToUtf8Bytes(disposition, Options);
        var bytes = new byte[checked(json.Length + 1)];
        if (bytes.Length > MaximumDispositionBytes)
        {
            throw Invalid("Projection execution disposition exceeds its bounded size.");
        }
        json.CopyTo(bytes, 0);
        bytes[^1] = (byte)'\n';
        return bytes;
    }

    private static ProjectServiceContractException Invalid(string message) => new(
        "rebuild_projection_execution_disposition_invalid",
        message);

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        MaxDepth = 64
    };
}

internal sealed record RebuildProjectionExecutionOptions(
    string ProjectRoot,
    string RunId,
    string DatasetDirectory,
    string ExpectedManifestSha256,
    string RouteEvidencePath,
    string SettingsPath,
    string SourceSnapshotSha256,
    string OutputRoot)
{
    public static RebuildProjectionExecutionOptions Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < args.Length; index++)
        {
            var option = args[index];
            if (!Supported.Contains(option) || values.ContainsKey(option) ||
                ++index >= args.Length || string.IsNullOrWhiteSpace(args[index]))
            {
                throw new ArgumentException("Projection execution arguments are incomplete or ambiguous.");
            }
            values.Add(option, args[index]);
        }
        if (values.Count != Supported.Count)
        {
            throw new ArgumentException("Projection execution requires every documented argument.");
        }
        return new RebuildProjectionExecutionOptions(
            Path.GetFullPath(values["--project-root"]),
            values["--run-id"],
            Path.GetFullPath(values["--dataset"]),
            values["--expected-manifest-sha256"],
            Path.GetFullPath(values["--route-evidence"]),
            Path.GetFullPath(values["--settings"]),
            values["--source-snapshot-sha256"],
            Path.GetFullPath(values["--output-root"]));
    }

    public RebuildProjectionExecutionRequest ToRequest() => new(
        ProjectRoot,
        RunId,
        DatasetDirectory,
        ExpectedManifestSha256,
        RouteEvidencePath,
        SettingsPath,
        SourceSnapshotSha256,
        OutputRoot);

    private static readonly HashSet<string> Supported = new(StringComparer.Ordinal)
    {
        "--project-root",
        "--run-id",
        "--dataset",
        "--expected-manifest-sha256",
        "--route-evidence",
        "--settings",
        "--source-snapshot-sha256",
        "--output-root"
    };
}

internal static class RebuildProjectionExecutionCommand
{
    public const string Command = "rebuild-projection-execute";

    public static int Run(string[] args)
    {
        try
        {
            var disposition = RebuildProjectionExecutionCoordinator.ExecuteAsync(
                    RebuildProjectionExecutionOptions.Parse(args).ToRequest())
                .GetAwaiter().GetResult();
            Console.WriteLine(
                "Rebuild projection execution: " + disposition.Decision +
                "; reason=" + disposition.Reason + ".");
            return disposition.Decision == RebuildProjectionDecision.Blocked ? 2 : 0;
        }
        catch (ProjectServiceContractException exception)
        {
            Console.Error.WriteLine(
                "Rebuild projection execution failed: " + exception.Code + ".");
            return 1;
        }
        catch (IndexWorkerContractException exception)
        {
            Console.Error.WriteLine(
                "Rebuild projection execution failed: " + exception.Code + ".");
            return 1;
        }
        catch (ArgumentException)
        {
            Console.Error.WriteLine(
                "Rebuild projection execution failed: invalid_arguments.");
            return 1;
        }
        catch
        {
            Console.Error.WriteLine(
                "Rebuild projection execution failed: unexpected_failure.");
            return 1;
        }
    }
}
