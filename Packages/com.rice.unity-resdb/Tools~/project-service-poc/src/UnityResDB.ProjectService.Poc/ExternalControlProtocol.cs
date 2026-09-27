using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Rice.UnityResDB.ProjectService;

internal interface IExternalControlAtomicReplace
{
    void Replace(string sourcePath, string destinationPath);

    void WaitBeforeRetry(int attempt);
}

internal sealed class SystemExternalControlAtomicReplace : IExternalControlAtomicReplace
{
    public static readonly SystemExternalControlAtomicReplace Instance = new();

    private SystemExternalControlAtomicReplace()
    {
    }

    public void Replace(string sourcePath, string destinationPath)
    {
        File.Replace(sourcePath, destinationPath, null);
    }

    public void WaitBeforeRetry(int attempt)
    {
        Thread.Sleep(ExternalControlProtocol.AtomicReplaceRetryDelayMilliseconds);
    }
}

internal enum ExternalCommandSlot
{
    Index,
    RunControl,
    Cancel
}

internal static partial class ExternalControlProtocol
{
    public const string PackageVersion = "0.3.0-preview.1";
    public const string ConfigurationSchema = "resdb-project-config-v1";
    public const string CommandSchema = "resdb-editor-command-v1";
    public const string EditorSessionSchema = "resdb-editor-session-v1";
    public const string StatusSchema = "resdb-project-service-status-v1";
    public const string AckSchema = "resdb-editor-command-ack-v1";
    public const string CommandAuthority = "unity_window";
    public const string LimitsProfile = "acceptance_pending";
    public const int MaximumControlBytes = 64 * 1024;
    public const long MaximumSafeInteger = 9_007_199_254_740_991L;
    internal const int MaximumAtomicReplaceAttempts = 41;
    internal const int AtomicReplaceRetryDelayMilliseconds = 5;
    private const int WindowsSharingViolation = 32;
    private const int WindowsLockViolation = 33;

    public static readonly string[] RequiredProviders =
    {
        "meta_external_object_v1",
        "meta_identity_v1",
        "opaque_identity_v1",
        "unity_yaml_reference_v1"
    };

    private static readonly JsonSerializerOptions StrictJson = CreateJsonOptions();

    [GeneratedRegex(
        "^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$",
        RegexOptions.CultureInvariant)]
    private static partial Regex UuidV4Regex();

    public static byte[] SerializeCanonical<T>(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var json = JsonSerializer.SerializeToUtf8Bytes(value, StrictJson);
        if (json.Length + 1 > MaximumControlBytes)
        {
            throw new ProjectServiceContractException(
                "external_control_too_large",
                "External control payload exceeds its hard byte limit.");
        }

        var bytes = new byte[json.Length + 1];
        json.CopyTo(bytes, 0);
        bytes[^1] = (byte)'\n';
        return bytes;
    }

    public static T ReadCanonical<T>(
        ExternalControlPaths paths,
        string path,
        string description,
        Action<T> validate)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(validate);
        var fullPath = paths.RequireOwned(path, description);
        var info = new FileInfo(fullPath);
        if (!info.Exists || info.Length is < 2 or > MaximumControlBytes)
        {
            throw new ProjectServiceContractException(
                "external_control_size_invalid",
                description + " is missing, empty, or oversized.");
        }

        var bytes = ReadStable(fullPath, checked((int)info.Length), description);
        if (bytes[^1] != (byte)'\n')
        {
            throw new ProjectServiceContractException(
                "external_control_noncanonical",
                description + " must end with one LF.");
        }

        T value;
        try
        {
            value = JsonSerializer.Deserialize<T>(bytes.AsSpan(0, bytes.Length - 1), StrictJson)
                ?? throw new JsonException(description + " deserialized as null.");
        }
        catch (JsonException exception)
        {
            throw new ProjectServiceContractException(
                "external_control_json_invalid",
                description + " is not strict protocol JSON.",
                exception);
        }

        validate(value);
        if (!bytes.AsSpan().SequenceEqual(SerializeCanonical(value)))
        {
            throw new ProjectServiceContractException(
                "external_control_noncanonical",
                description + " is not canonical protocol JSON.");
        }

        return value;
    }

    public static void WriteCanonical<T>(
        ExternalControlPaths paths,
        string path,
        T value,
        bool replace,
        IExternalControlAtomicReplace? atomicReplace = null)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var fullPath = paths.RequireOwned(path, "external control output");
        var parent = Path.GetDirectoryName(fullPath)
            ?? throw new InvalidOperationException("External control output has no parent.");
        paths.RequireOwned(parent, "external control output directory");
        Directory.CreateDirectory(parent);
        paths.RequireOwned(parent, "external control output directory");
        var temporaryPath = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        paths.RequireOwned(temporaryPath, "external control temporary output");
        var bytes = SerializeCanonical(value);
        try
        {
            using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                4096,
                FileOptions.WriteThrough))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }

            paths.RequireOwned(fullPath, "external control output");
            if (File.Exists(fullPath))
            {
                if (!replace)
                {
                    throw new ProjectServiceContractException(
                        "external_control_exists",
                        "Create-new external control output already exists.");
                }

                ReplaceWithSharingRetry(
                    temporaryPath,
                    fullPath,
                    atomicReplace ?? SystemExternalControlAtomicReplace.Instance);
            }
            else
            {
                File.Move(temporaryPath, fullPath);
            }
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static void ReplaceWithSharingRetry(
        string sourcePath,
        string destinationPath,
        IExternalControlAtomicReplace atomicReplace)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                atomicReplace.Replace(sourcePath, destinationPath);
                return;
            }
            catch (IOException exception) when (
                attempt < MaximumAtomicReplaceAttempts &&
                IsWindowsSharingOrLockViolation(exception))
            {
                atomicReplace.WaitBeforeRetry(attempt);
            }
        }
    }

    private static bool IsWindowsSharingOrLockViolation(IOException exception)
    {
        var nativeError = exception.HResult & 0xFFFF;
        return nativeError is WindowsSharingViolation or WindowsLockViolation;
    }

    public static string ComputeInstanceId(string projectRoot, string projectId)
    {
        RequireUuidV4(projectId, "project_id");
        var input = new ExternalInstanceIdentity(
            "unity_resdb_external_instance_v1",
            projectId,
            NormalizeProjectRoot(projectRoot));
        var bytes = JsonSerializer.SerializeToUtf8Bytes(input, StrictJson);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    public static string ComputeSha256(ReadOnlySpan<byte> bytes)
    {
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    public static string NormalizeProjectRoot(string projectRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
        var fullPath = Path.GetFullPath(projectRoot).TrimEnd('\\', '/');
        foreach (var directory in new[] { "Assets", "Packages", "ProjectSettings" })
        {
            if (!Directory.Exists(Path.Combine(fullPath, directory)))
            {
                throw new ProjectServiceContractException(
                    "unity_project_required",
                    "Unity project root is missing " + directory + ".");
            }
        }

        var normalized = fullPath.Replace('\\', '/').Normalize(NormalizationForm.FormC);
        return OperatingSystem.IsWindows() ? normalized.ToLowerInvariant() : normalized;
    }

    public static string FormatUtc(DateTimeOffset value)
    {
        value = value.ToUniversalTime();
        value = new DateTimeOffset(
            value.Ticks - value.Ticks % TimeSpan.TicksPerSecond,
            TimeSpan.Zero);
        return value.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    }

    public static void RequireUuidV4(string? value, string context)
    {
        if (value == null || !UuidV4Regex().IsMatch(value))
        {
            throw new ProjectServiceContractException(
                "external_uuid_invalid",
                context + " must be a lowercase RFC 4122 UUID version 4.");
        }
    }

    public static void RequireSha256(string? value, string context)
    {
        if (value == null || value.Length != 64 ||
            value.Any(character => character is not (>= '0' and <= '9') and
                not (>= 'a' and <= 'f')))
        {
            throw new ProjectServiceContractException(
                "external_sha256_invalid",
                context + " must be lowercase SHA-256 hex.");
        }
    }

    public static void RequireUtc(string? value, string context)
    {
        if (value == null || !DateTimeOffset.TryParseExact(
                value,
                "yyyy-MM-dd'T'HH:mm:ss'Z'",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var parsed) ||
            !string.Equals(FormatUtc(parsed), value, StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "external_timestamp_invalid",
                context + " must be a real whole-second RFC 3339 UTC timestamp.");
        }
    }

    public static void RequireSafe(long value, string context, bool positive = false)
    {
        if (value < (positive ? 1 : 0) || value > MaximumSafeInteger)
        {
            throw new ProjectServiceContractException(
                "external_integer_invalid",
                context + " is outside the protocol safe-integer range.");
        }
    }

    public static void RequireCanonicalText(
        string? value,
        string context,
        int maximumLength,
        bool allowEmpty)
    {
        if (value == null || value.Length > maximumLength ||
            (!allowEmpty && value.Length == 0) ||
            !string.Equals(value, value.Normalize(NormalizationForm.FormC), StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "external_text_invalid",
                context + " is missing, oversized, empty, or not NFC-normalized.");
        }
    }

    public static ExternalCommandSlot GetSlot(string command)
    {
        return command switch
        {
            "fast_full_rebuild_v1" or "full_rebuild_v1" or "full_index" or "incremental_index" =>
                ExternalCommandSlot.Index,
            "pause" or "resume" => ExternalCommandSlot.RunControl,
            "cancel" => ExternalCommandSlot.Cancel,
            _ => throw new ProjectServiceContractException(
                "external_command_unsupported",
                "Unsupported external Editor command.")
        };
    }

    private static byte[] ReadStable(string path, int length, string description)
    {
        var bytes = new byte[length];
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            4096,
            FileOptions.SequentialScan);
        var offset = 0;
        while (offset < bytes.Length)
        {
            var read = stream.Read(bytes, offset, bytes.Length - offset);
            if (read == 0)
            {
                throw new ProjectServiceContractException(
                    "external_control_changed",
                    description + " changed while being read.");
            }

            offset += read;
        }

        if (stream.ReadByte() != -1)
        {
            throw new ProjectServiceContractException(
                "external_control_changed",
                description + " changed while being read.");
        }

        return bytes;
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        return new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            WriteIndented = false,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never,
            PropertyNameCaseInsensitive = false,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
    }

    private sealed record ExternalInstanceIdentity(
        string Algorithm,
        string ProjectId,
        string UnityProjectRoot);
}

internal sealed record ExternalProjectConfiguration(
    string ConfigSchema,
    IReadOnlyList<string> Excludes,
    string InitializedUtc,
    string InstanceId,
    string LimitsProfile,
    string PackageVersion,
    string ProjectId,
    IReadOnlyList<string> Providers,
    IReadOnlyList<string> Roots,
    string UnityVersion)
{
    [JsonIgnore]
    public string ConfigurationHash =>
        ExternalControlProtocol.ComputeSha256(ToCanonicalBytes());

    public byte[] ToCanonicalBytes() => ExternalControlProtocol.SerializeCanonical(this);

    public void Validate(string projectRoot)
    {
        ExternalControlProtocol.RequireCanonicalText(
            UnityVersion,
            "unity_version",
            128,
            allowEmpty: false);
        if (ConfigSchema != ExternalControlProtocol.ConfigurationSchema ||
            LimitsProfile != ExternalControlProtocol.LimitsProfile ||
            PackageVersion != ExternalControlProtocol.PackageVersion)
        {
            throw new ProjectServiceContractException(
                "external_configuration_incompatible",
                "External project configuration is incompatible with this preview contract.");
        }

        ExternalControlProtocol.RequireUuidV4(ProjectId, "project_id");
        ExternalControlProtocol.RequireSha256(InstanceId, "instance_id");
        ExternalControlProtocol.RequireUtc(InitializedUtc, "initialized_utc");
        if (InstanceId != ExternalControlProtocol.ComputeInstanceId(projectRoot, ProjectId))
        {
            throw new ProjectServiceContractException(
                "external_configuration_project_mismatch",
                "External project configuration belongs to another checkout.");
        }

        RequireSorted(Roots, "roots", RequireLogicalRoot);
        RequireSorted(Excludes, "excludes", RequireExclude);
        RequireSorted(Providers, "providers", RequireProvider);
        if (Roots.Count == 0 || !Providers.SequenceEqual(ExternalControlProtocol.RequiredProviders))
        {
            throw new ProjectServiceContractException(
                "external_configuration_contract_mismatch",
                "External project configuration does not contain the frozen roots/providers contract.");
        }
    }

    private static void RequireSorted(
        IReadOnlyList<string>? values,
        string context,
        Action<string, string> validate)
    {
        if (values == null)
        {
            throw new ProjectServiceContractException(
                "external_configuration_array_missing",
                context + " is required.");
        }

        string? previous = null;
        for (var index = 0; index < values.Count; index++)
        {
            var value = values[index];
            validate(value, context + "[" + index.ToString(CultureInfo.InvariantCulture) + "]");
            if (previous != null && string.CompareOrdinal(previous, value) >= 0)
            {
                throw new ProjectServiceContractException(
                    "external_configuration_array_unsorted",
                    context + " must be duplicate-free and ordinally sorted.");
            }

            previous = value;
        }
    }

    private static void RequireLogicalRoot(string value, string context)
    {
        ExternalControlProtocol.RequireCanonicalText(value, context, 512, allowEmpty: false);
        if (
            (value != "Assets" &&
             !value.StartsWith("Assets/", StringComparison.Ordinal) &&
             !value.StartsWith("Packages/", StringComparison.Ordinal)) ||
            value.Contains('\\') || value.Contains(':') || value.Contains("//") ||
            value.Split('/').Any(segment => segment is "." or ".."))
        {
            throw new ProjectServiceContractException(
                "external_configuration_root_invalid",
                context + " is not a canonical Unity logical root.");
        }
    }

    private static void RequireExclude(string value, string context)
    {
        ExternalControlProtocol.RequireCanonicalText(value, context, 512, allowEmpty: false);
        if (value[0] == '/' ||
            value.Contains('\\') || value.Contains(':') || value.Contains('\0') ||
            value.Split('/').Any(segment => segment is "." or ".."))
        {
            throw new ProjectServiceContractException(
                "external_configuration_exclude_invalid",
                context + " is not a bounded project-relative exclude.");
        }
    }

    private static void RequireProvider(string value, string context)
    {
        ExternalControlProtocol.RequireCanonicalText(value, context, 128, allowEmpty: false);
        if (value.Any(character =>
                character is not (>= 'a' and <= 'z') and
                not (>= '0' and <= '9') and not '_'))
        {
            throw new ProjectServiceContractException(
                "external_configuration_provider_invalid",
                context + " is not a canonical Provider name.");
        }
    }
}

internal sealed record ExternalEditorCommand(
    string Authority,
    string Command,
    string CommandId,
    string CommandSchema,
    string ConfigHash,
    string CreatedUtc,
    string InstanceId,
    string PackageVersion,
    string ProjectId)
{
    [JsonIgnore]
    public ExternalCommandSlot Slot => ExternalControlProtocol.GetSlot(Command);

    public byte[] ToCanonicalBytes() => ExternalControlProtocol.SerializeCanonical(this);

    public void Validate(ExternalProjectConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (Authority != ExternalControlProtocol.CommandAuthority ||
            CommandSchema != ExternalControlProtocol.CommandSchema ||
            PackageVersion != ExternalControlProtocol.PackageVersion)
        {
            throw new ProjectServiceContractException(
                "external_command_contract_invalid",
                "External Editor command authority or schema is invalid.");
        }

        _ = Slot;
        ExternalControlProtocol.RequireUuidV4(CommandId, "command_id");
        ExternalControlProtocol.RequireSha256(ConfigHash, "config_hash");
        ExternalControlProtocol.RequireUtc(CreatedUtc, "created_utc");
        ExternalControlProtocol.RequireSha256(InstanceId, "instance_id");
        ExternalControlProtocol.RequireUuidV4(ProjectId, "project_id");
        if (ProjectId != configuration.ProjectId ||
            InstanceId != configuration.InstanceId ||
            ConfigHash != configuration.ConfigurationHash ||
            PackageVersion != configuration.PackageVersion)
        {
            throw new ProjectServiceContractException(
                "external_command_project_mismatch",
                "External Editor command does not match the active project configuration.");
        }
    }
}

internal sealed record ExternalEditorSession(
    string ConfigHash,
    long EditorProcessId,
    long EditorProcessStartUnixMs,
    string InstanceId,
    string PackageVersion,
    string ProjectId,
    long Sequence,
    string SessionId,
    string SessionSchema,
    string State,
    string UpdatedUtc)
{
    public byte[] ToCanonicalBytes() => ExternalControlProtocol.SerializeCanonical(this);

    public void Validate(ExternalProjectConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (SessionSchema != ExternalControlProtocol.EditorSessionSchema ||
            PackageVersion != ExternalControlProtocol.PackageVersion ||
            State is not ("open" or "closing"))
        {
            throw new ProjectServiceContractException(
                "external_editor_session_invalid",
                "External Editor session schema or state is invalid.");
        }

        ExternalControlProtocol.RequireSafe(EditorProcessId, "editor_process_id", positive: true);
        ExternalControlProtocol.RequireSafe(
            EditorProcessStartUnixMs,
            "editor_process_start_unix_ms",
            positive: true);
        ExternalControlProtocol.RequireSafe(Sequence, "sequence");
        ExternalControlProtocol.RequireUuidV4(SessionId, "session_id");
        ExternalControlProtocol.RequireUtc(UpdatedUtc, "updated_utc");
        ExternalControlProtocol.RequireSha256(ConfigHash, "config_hash");
        ExternalControlProtocol.RequireSha256(InstanceId, "instance_id");
        ExternalControlProtocol.RequireUuidV4(ProjectId, "project_id");
        if (ProjectId != configuration.ProjectId ||
            InstanceId != configuration.InstanceId ||
            ConfigHash != configuration.ConfigurationHash ||
            PackageVersion != configuration.PackageVersion)
        {
            throw new ProjectServiceContractException(
                "external_editor_session_project_mismatch",
                "External Editor session does not match the active project configuration.");
        }
    }
}

internal sealed record ExternalServiceStatus(
    string ActiveGeneration,
    long AssetCount,
    string ConfigHash,
    long CpuMs,
    long DatabaseBytes,
    bool Dirty,
    long EdgeCount,
    long ElapsedMs,
    bool FirstFullComplete,
    string InstanceId,
    string LastError,
    string PackageVersion,
    bool Paused,
    long ProcessedRecords,
    string ProjectId,
    string ServiceState,
    string StatusSchema,
    long TotalRecords,
    string UpdatedUtc,
    string WorkerPhase,
    long WorkingSetBytes)
{
    public byte[] ToCanonicalBytes() => ExternalControlProtocol.SerializeCanonical(this);

    public void Validate(ExternalProjectConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ExternalControlProtocol.RequireCanonicalText(
            ActiveGeneration,
            "active_generation",
            36,
            allowEmpty: true);
        ExternalControlProtocol.RequireCanonicalText(
            LastError,
            "last_error",
            4096,
            allowEmpty: true);
        if (StatusSchema != ExternalControlProtocol.StatusSchema ||
            PackageVersion != ExternalControlProtocol.PackageVersion ||
            ServiceState is not ("stopped" or "idle" or "running" or "draining" or "failed" or "blocked") ||
            WorkerPhase is not ("none" or "recovering" or "reconciling" or
                "validating_manifest" or "building_candidate" or "publishing" or
                "complete" or "cancelled" or "failed" or "blocked") ||
            FirstFullComplete != (ActiveGeneration.Length != 0))
        {
            throw new ProjectServiceContractException(
                "external_service_status_invalid",
                "External Project Service status is inconsistent.");
        }

        if (ActiveGeneration.Length != 0)
        {
            ExternalControlProtocol.RequireUuidV4(ActiveGeneration, "active_generation");
        }

        foreach (var value in new[]
        {
            AssetCount, CpuMs, DatabaseBytes, EdgeCount, ElapsedMs, ProcessedRecords,
            TotalRecords, WorkingSetBytes
        })
        {
            ExternalControlProtocol.RequireSafe(value, "service status count");
        }

        if (ProcessedRecords > TotalRecords)
        {
            throw new ProjectServiceContractException(
                "external_service_status_progress_invalid",
                "Processed records exceed total records.");
        }

        ExternalControlProtocol.RequireUtc(UpdatedUtc, "updated_utc");
        ExternalControlProtocol.RequireSha256(ConfigHash, "config_hash");
        ExternalControlProtocol.RequireSha256(InstanceId, "instance_id");
        ExternalControlProtocol.RequireUuidV4(ProjectId, "project_id");
        if (ProjectId != configuration.ProjectId ||
            InstanceId != configuration.InstanceId ||
            ConfigHash != configuration.ConfigurationHash ||
            PackageVersion != configuration.PackageVersion)
        {
            throw new ProjectServiceContractException(
                "external_service_status_project_mismatch",
                "External Project Service status does not match the active configuration.");
        }
    }
}

internal sealed record ExternalCommandAck(
    string AckSchema,
    string Command,
    string CommandId,
    string CompletedUtc,
    string ConfigHash,
    string Disposition,
    string ErrorCode,
    string ErrorMessage,
    string InstanceId,
    string PackageVersion,
    string ProjectId)
{
    public byte[] ToCanonicalBytes() => ExternalControlProtocol.SerializeCanonical(this);

    public void Validate(ExternalProjectConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ExternalControlProtocol.RequireCanonicalText(
            ErrorCode,
            "error_code",
            128,
            allowEmpty: true);
        ExternalControlProtocol.RequireCanonicalText(
            ErrorMessage,
            "error_message",
            4096,
            allowEmpty: true);
        if (AckSchema != ExternalControlProtocol.AckSchema ||
            PackageVersion != ExternalControlProtocol.PackageVersion ||
            Disposition is not ("published" or "completed" or "cancelled" or
                "failed" or "rejected" or "blocked") ||
            ((Disposition is "failed" or "rejected" or "blocked") != (ErrorCode.Length != 0)) ||
            (Disposition == "blocked" && Command is not
                (SourceEpochWorkerFastHandoff.ExpectedCommandIdentity or
                 SourceEpochWorkerFastHandoff.CanonicalCommandIdentity)) ||
            (ErrorCode.Length == 0) != (ErrorMessage.Length == 0))
        {
            throw new ProjectServiceContractException(
                "external_command_ack_invalid",
                "External command acknowledgement is inconsistent.");
        }

        _ = ExternalControlProtocol.GetSlot(Command);
        ExternalControlProtocol.RequireUuidV4(CommandId, "command_id");
        ExternalControlProtocol.RequireUtc(CompletedUtc, "completed_utc");
        ExternalControlProtocol.RequireSha256(ConfigHash, "config_hash");
        ExternalControlProtocol.RequireSha256(InstanceId, "instance_id");
        ExternalControlProtocol.RequireUuidV4(ProjectId, "project_id");
        if (ProjectId != configuration.ProjectId ||
            InstanceId != configuration.InstanceId ||
            ConfigHash != configuration.ConfigurationHash ||
            PackageVersion != configuration.PackageVersion)
        {
            throw new ProjectServiceContractException(
                "external_command_ack_project_mismatch",
                "External command acknowledgement does not match the active configuration.");
        }
    }
}

internal sealed class ExternalControlPaths
{
    private readonly ProjectServicePaths projectPaths;

    public ExternalControlPaths(ProjectServicePaths projectPaths, string? controlRootOverride = null)
    {
        this.projectPaths = projectPaths ?? throw new ArgumentNullException(nameof(projectPaths));
        ControlRoot = controlRootOverride == null
            ? Path.Combine(projectPaths.GeneratedRoot, "control", "external-v1")
            : Path.GetFullPath(controlRootOverride);
        if (controlRootOverride != null)
        {
            projectPaths.AssertOwned(ControlRoot);
        }

        RequestsRoot = Path.Combine(ControlRoot, "requests");
        ClaimsRoot = Path.Combine(ControlRoot, "claims");
        AcksRoot = Path.Combine(ControlRoot, "acks");
        StatusRoot = Path.Combine(ControlRoot, "status");
        ServiceStateRoot = controlRootOverride == null
            ? Path.Combine(projectPaths.GeneratedRoot, "service", "external-v1")
            : Path.Combine(ControlRoot, "service-state");
        ConfigurationPath = Path.Combine(ControlRoot, "project.json");
        EditorSessionPath = Path.Combine(ControlRoot, "editor-session.json");
        ParallelSettingsPath = Path.Combine(ControlRoot, "parallel-settings.json");
        ProfileActivationRequestPath = Path.Combine(
            RequestsRoot,
            "execution-profile-activation.request.json");
        ProfileActivationClaimPath = Path.Combine(
            ClaimsRoot,
            "execution-profile-activation.claim.json");
        ProfileActivationAckPath = Path.Combine(
            AcksRoot,
            "execution-profile-activation.ack.json");
        ServiceStatusPath = Path.Combine(StatusRoot, "project-service.json");
        foreach (var path in new[]
        {
            ControlRoot, RequestsRoot, ClaimsRoot, AcksRoot, StatusRoot, ServiceStateRoot,
            ConfigurationPath, EditorSessionPath, ParallelSettingsPath,
            ProfileActivationRequestPath, ProfileActivationClaimPath,
            ProfileActivationAckPath, ServiceStatusPath
        })
        {
            RequireOwned(path, "external control path");
        }
    }

    public string ControlRoot { get; }
    public string RequestsRoot { get; }
    public string ClaimsRoot { get; }
    public string AcksRoot { get; }
    public string StatusRoot { get; }
    public string ServiceStateRoot { get; }
    public string ConfigurationPath { get; }
    public string EditorSessionPath { get; }
    public string ParallelSettingsPath { get; }
    public string ProfileActivationRequestPath { get; }
    public string ProfileActivationClaimPath { get; }
    public string ProfileActivationAckPath { get; }
    public string ServiceStatusPath { get; }

    public string GetRequestPath(ExternalCommandSlot slot) =>
        Path.Combine(RequestsRoot, GetSlotFileName(slot, "request"));

    public string GetClaimPath(ExternalCommandSlot slot) =>
        Path.Combine(ClaimsRoot, GetSlotFileName(slot, "claim"));

    public string GetAckPath(ExternalCommandSlot slot) =>
        Path.Combine(AcksRoot, GetSlotFileName(slot, "ack"));

    public string RequireOwned(string path, string description)
    {
        var fullPath = Path.GetFullPath(path).TrimEnd('\\', '/');
        if (!IsWithin(fullPath, ControlRoot) && !IsWithin(fullPath, ServiceStateRoot))
        {
            throw new ProjectServiceContractException(
                "external_control_path_escape",
                description + " escapes external Project Service ownership.");
        }

        RequireNoReparsePoints(fullPath);
        return fullPath;
    }

    private static string GetSlotFileName(ExternalCommandSlot slot, string suffix)
    {
        var prefix = slot switch
        {
            ExternalCommandSlot.Index => "index",
            ExternalCommandSlot.RunControl => "run-control",
            ExternalCommandSlot.Cancel => "cancel",
            _ => throw new ArgumentOutOfRangeException(nameof(slot))
        };
        return prefix + "." + suffix + ".json";
    }

    private static bool IsWithin(string path, string root)
    {
        var fullRoot = Path.GetFullPath(root).TrimEnd('\\', '/');
        return string.Equals(path, fullRoot, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(fullRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    private void RequireNoReparsePoints(string path)
    {
        var current = projectPaths.ProjectRoot;
        var relative = Path.GetRelativePath(projectPaths.ProjectRoot, path);
        if (relative.StartsWith("..", StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "external_control_path_escape",
                "External control path escapes the Unity project.");
        }

        foreach (var segment in relative.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if ((File.Exists(current) || Directory.Exists(current)) &&
                (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
            {
                throw new ProjectServiceContractException(
                    "external_control_reparse_boundary",
                    "External control path crosses a reparse point: " + current);
            }
        }
    }
}
