using RiceWithoutIce.UnityResDB.Editor;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rice.UnityResDB.ProjectService;

internal sealed class ProjectServiceContractException : Exception
{
    public ProjectServiceContractException(string code, string message, Exception? inner = null)
        : base(message, inner)
    {
        Code = code;
    }

    public string Code { get; }
}

internal sealed record ServiceOwnerDescriptor(
    string Schema,
    string ProjectId,
    string InstanceId,
    int ProcessId,
    long ProcessStartUtcTicks,
    string LaunchId,
    DateTimeOffset HeartbeatUtc,
    long HeartbeatSequence,
    string LeaseState);

internal sealed class ProjectServicePaths
{
    private readonly StringComparison comparison = StringComparison.OrdinalIgnoreCase;

    public ProjectServicePaths(string projectRoot, string runId)
        : this(projectRoot, runId, production: false)
    {
    }

    private ProjectServicePaths(string projectRoot, string runId, bool production)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        ProjectRoot = Path.GetFullPath(projectRoot).TrimEnd('\\', '/');
        foreach (var required in new[] { "Assets", "Packages", "ProjectSettings" })
        {
            if (!Directory.Exists(Path.Combine(ProjectRoot, required)))
            {
                throw new ProjectServiceContractException(
                    "unity_project_required",
                    $"Project root is missing {required}.");
            }
        }

        GeneratedRoot = Path.Combine(ProjectRoot, "Library", "ResDB");
        IsProduction = production;
        PocRoot = production
            ? Path.Combine(GeneratedRoot, "service", "external-v1")
            : Path.Combine(GeneratedRoot, "poc", "project-service-v1");
        RunRoot = production
            ? Path.Combine(PocRoot, "runtime")
            : Path.Combine(PocRoot, "runs", runId);
        ReportRoot = Path.Combine(
            GeneratedRoot,
            "reports",
            "project-service-v1",
            "runs",
            runId);
    }

    public static ProjectServicePaths Production(string projectRoot)
    {
        return new ProjectServicePaths(projectRoot, "production", production: true);
    }

    public string ProjectRoot { get; }

    public string GeneratedRoot { get; }

    public bool IsProduction { get; }

    public string PocRoot { get; }

    public string RunRoot { get; }

    public string ReportRoot { get; }

    public string PublicationRoot => Path.Combine(RunRoot, "worker", "index");

    public string ManifestJobsRoot => Path.Combine(RunRoot, "manifest-jobs");

    public string CreateCaseRoot(string name)
    {
        var path = Path.Combine(RunRoot, "cases", name);
        AssertOwned(path);
        Directory.CreateDirectory(path);
        return path;
    }

    public void AssertOwned(string path, bool allowReport = false)
    {
        var fullPath = Path.GetFullPath(path).TrimEnd('\\', '/');
        if (IsWithin(fullPath, PocRoot) || (allowReport && IsWithin(fullPath, ReportRoot)))
        {
            AssertNoReparseBoundary(fullPath);
            return;
        }

        throw new ProjectServiceContractException(
            "path_outside_project_service_ownership",
            $"Path escapes Project Service ownership: {fullPath}");
    }

    private bool IsWithin(string path, string root)
    {
        var fullRoot = Path.GetFullPath(root).TrimEnd('\\', '/');
        return string.Equals(path, fullRoot, comparison) ||
            path.StartsWith(fullRoot + Path.DirectorySeparatorChar, comparison);
    }

    private void AssertNoReparseBoundary(string path)
    {
        var current = ProjectRoot;
        var relative = Path.GetRelativePath(ProjectRoot, path);
        foreach (var segment in relative.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if (File.Exists(current) || Directory.Exists(current))
            {
                var attributes = File.GetAttributes(current);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    throw new ProjectServiceContractException(
                        "path_reparse_boundary",
                        $"Project Service path crosses a reparse point: {current}");
                }
            }
        }
    }
}

internal sealed class ProjectServiceLease : IDisposable
{
    private const string OwnerSchema = "project-service-owner-v1";
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    private readonly FileStream leaseStream;
    private readonly string ownerPath;
    private ServiceOwnerDescriptor descriptor;
    private bool disposed;

    private ProjectServiceLease(
        FileStream leaseStream,
        string ownerPath,
        ServiceOwnerDescriptor descriptor,
        ServiceOwnerDescriptor? previousOwner,
        bool recoveredStaleOwner)
    {
        this.leaseStream = leaseStream;
        this.ownerPath = ownerPath;
        this.descriptor = descriptor;
        PreviousOwner = previousOwner;
        RecoveredStaleOwner = recoveredStaleOwner;
    }

    public ServiceOwnerDescriptor Descriptor => descriptor;

    public ServiceOwnerDescriptor? PreviousOwner { get; }

    public bool RecoveredStaleOwner { get; }

    public static ProjectServiceLease Acquire(
        ProjectServicePaths paths,
        string stateRoot,
        string projectId,
        string instanceId,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceId);
        paths.AssertOwned(stateRoot);
        Directory.CreateDirectory(stateRoot);
        var leasePath = Path.Combine(stateRoot, "service.lock");
        var ownerPath = Path.Combine(stateRoot, "service-owner.json");
        FileStream leaseStream;
        try
        {
            leaseStream = new FileStream(
                leasePath,
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.Read,
                bufferSize: 1,
                FileOptions.WriteThrough);
        }
        catch (IOException exception)
        {
            throw new ProjectServiceContractException(
                "service_lease_unavailable",
                "Another Project Service owns the checkout lease.",
                exception);
        }

        try
        {
            var previousOwner = ReadDescriptor(ownerPath);
            if (previousOwner != null &&
                (!string.Equals(
                    previousOwner.ProjectId,
                    projectId,
                    StringComparison.Ordinal) ||
                 !string.Equals(
                    previousOwner.InstanceId,
                    instanceId,
                    StringComparison.Ordinal)))
            {
                throw new ProjectServiceContractException(
                    "service_owner_identity_mismatch",
                    "The persisted service owner belongs to another project instance.");
            }

            var process = Process.GetCurrentProcess();
            var descriptor = new ServiceOwnerDescriptor(
                OwnerSchema,
                projectId,
                instanceId,
                Environment.ProcessId,
                process.StartTime.ToUniversalTime().Ticks,
                Guid.NewGuid().ToString("D"),
                now,
                HeartbeatSequence: 0,
                LeaseState: "active");
            WriteDescriptor(ownerPath, descriptor);
            var recoveredStaleOwner = previousOwner is { LeaseState: "active" };
            return new ProjectServiceLease(
                leaseStream,
                ownerPath,
                descriptor,
                previousOwner,
                recoveredStaleOwner);
        }
        catch
        {
            leaseStream.Dispose();
            throw;
        }
    }

    public void Heartbeat(DateTimeOffset now)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        var current = ReadDescriptor(ownerPath);
        if (current == null ||
            !string.Equals(current.LaunchId, descriptor.LaunchId, StringComparison.Ordinal) ||
            current.ProcessId != descriptor.ProcessId ||
            current.ProcessStartUtcTicks != descriptor.ProcessStartUtcTicks)
        {
            throw new ProjectServiceContractException(
                "service_owner_drift",
                "The persisted service owner no longer matches this lease.");
        }

        if (now < descriptor.HeartbeatUtc)
        {
            throw new ProjectServiceContractException(
                "heartbeat_time_regressed",
                "Service heartbeat time cannot move backwards.");
        }

        descriptor = descriptor with
        {
            HeartbeatUtc = now,
            HeartbeatSequence = checked(descriptor.HeartbeatSequence + 1)
        };
        WriteDescriptor(ownerPath, descriptor);
    }

    public static ServiceOwnerDescriptor? ReadOwner(string stateRoot)
    {
        return ReadDescriptor(Path.Combine(stateRoot, "service-owner.json"));
    }

    public static void WriteStaleOwnerForContract(
        ProjectServicePaths paths,
        string stateRoot,
        ServiceOwnerDescriptor descriptor)
    {
        paths.AssertOwned(stateRoot);
        Directory.CreateDirectory(stateRoot);
        WriteDescriptor(Path.Combine(stateRoot, "service-owner.json"), descriptor);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        try
        {
            var current = ReadDescriptor(ownerPath);
            if (current != null &&
                string.Equals(current.LaunchId, descriptor.LaunchId, StringComparison.Ordinal))
            {
                descriptor = descriptor with { LeaseState = "stopped" };
                WriteDescriptor(ownerPath, descriptor);
            }
        }
        finally
        {
            disposed = true;
            leaseStream.Dispose();
        }
    }

    private static ServiceOwnerDescriptor? ReadDescriptor(string path) =>
        UnityResDBOwnerSnapshot.With(path, () => ReadDescriptorHeld(path));

    private static ServiceOwnerDescriptor? ReadDescriptorHeld(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            using var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            var descriptor = JsonSerializer.Deserialize<ServiceOwnerDescriptor>(stream, JsonOptions)
                ?? throw new InvalidDataException("Owner descriptor was null.");
            if (!string.Equals(descriptor.Schema, OwnerSchema, StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(descriptor.ProjectId) ||
                string.IsNullOrWhiteSpace(descriptor.InstanceId) ||
                descriptor.ProcessId <= 0 ||
                descriptor.ProcessStartUtcTicks <= 0 ||
                !Guid.TryParse(descriptor.LaunchId, out _) ||
                descriptor.HeartbeatSequence < 0 ||
                (descriptor.LeaseState != "active" && descriptor.LeaseState != "stopped"))
            {
                throw new InvalidDataException("Owner descriptor failed validation.");
            }

            return descriptor;
        }
        catch (Exception exception) when (
            exception is JsonException or InvalidDataException or IOException)
        {
            throw new ProjectServiceContractException(
                "service_owner_invalid",
                "The persisted service owner descriptor is invalid.",
                exception);
        }
    }

    private static void WriteDescriptor(string path, ServiceOwnerDescriptor descriptor) =>
        UnityResDBOwnerSnapshot.With(path, () => { WriteDescriptorHeld(path, descriptor); return true; });

    private static void WriteDescriptorHeld(string path, ServiceOwnerDescriptor descriptor)
    {
        var directory = Path.GetDirectoryName(path)
            ?? throw new InvalidOperationException("Owner descriptor has no directory.");
        Directory.CreateDirectory(directory);
        var temporaryPath = Path.Combine(
            directory,
            $"service-owner.{descriptor.LaunchId}.tmp");
        var bytes = JsonSerializer.SerializeToUtf8Bytes(descriptor, JsonOptions);
        try
        {
            using (var stream = new FileStream(
                temporaryPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                FileOptions.WriteThrough))
            {
                stream.Write(bytes);
                stream.WriteByte((byte)'\n');
                stream.Flush(flushToDisk: true);
            }

            if (File.Exists(path))
            {
                // Windows Move(overwrite) cannot replace an open owner file even
                // when its reader permits deletion. Replace preserves the atomic
                // snapshot contract used by the Editor's shared owner reader.
                File.Replace(temporaryPath, path, destinationBackupFileName: null);
            }
            else
            {
                File.Move(temporaryPath, path);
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
}
