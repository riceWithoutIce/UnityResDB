using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Rice.UnityResDB.ProjectService;

internal sealed record ProductionExecutionProfileDocument(
    string Schema,
    string ProfileId,
    int ProfileVersion,
    IndexWorkerLimits Limits,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    WorkerMemoryPolicy? MemoryPolicy = null)
{
    public const string ExpectedSchema = "resdb-production-execution-profile-v1";
    public const int MaximumProfileVersion = 1_000_000;
    public const long MaximumSafeInteger = 9_007_199_254_740_991L;

    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Limits);
        MemoryPolicy?.Validate();
        if (Schema != ExpectedSchema ||
            !ProductionExecutionProfileProtocol.IsProfileId(ProfileId) ||
            ProfileVersion is < 1 or > MaximumProfileVersion)
        {
            throw new ProjectServiceContractException(
                "production_profile_invalid",
                "Production execution profile identity is invalid.");
        }

        try
        {
            Limits.Validate();
        }
        catch (ProjectServiceContractException exception)
        {
            throw new ProjectServiceContractException(
                "production_profile_invalid",
                "Production execution profile limits are invalid.",
                exception);
        }

        if (Limits.ArtificialFileDelayMilliseconds != 0 ||
            !IsSafe(Limits.MaximumInputBytes) ||
            !IsSafe(Limits.MaximumSourceBytes) ||
            !IsSafe(Limits.MaximumWorkingSetBytes) ||
            !IsSafe(Limits.MinimumAvailableMemoryBytes) ||
            !IsSafe(Limits.MinimumLaunchDiskBytes) ||
            !IsSafe(Limits.MinimumAvailableDiskBytes) ||
            !IsSafe(Limits.MaximumCandidateDatabaseBytes))
        {
            throw new ProjectServiceContractException(
                "production_profile_invalid",
                "Production execution profile values exceed the canonical protocol bounds.");
        }
    }

    public byte[] ToCanonicalBytes()
    {
        Validate();
        return ProductionExecutionProfileProtocol.SerializeCanonical(this);
    }

    public string ComputeConfigurationSha256()
    {
        return ProductionExecutionProfileProtocol.ComputeSha256(ToCanonicalBytes());
    }

    public ProductionExecutionProfileSnapshot CreateSnapshot(long activationEpoch)
    {
        var snapshot = new ProductionExecutionProfileSnapshot(
            ProfileId,
            ProfileVersion,
            ComputeConfigurationSha256(),
            activationEpoch,
            Limits, MemoryPolicy);
        snapshot.Validate();
        return snapshot;
    }

    private static bool IsSafe(long value)
    {
        return value is >= 0 and <= MaximumSafeInteger;
    }
}

internal sealed record ProductionExecutionProfileSnapshot(
    string ProfileId,
    int ProfileVersion,
    string ConfigurationSha256,
    long ActivationEpoch,
    IndexWorkerLimits Limits,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    WorkerMemoryPolicy? MemoryPolicy = null)
{
    [JsonIgnore]
    public ProductionExecutionProfileDocument Document => new(
        ProductionExecutionProfileDocument.ExpectedSchema,
        ProfileId,
        ProfileVersion,
        Limits, MemoryPolicy);

    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Limits);
        if (!ProductionExecutionProfileProtocol.IsProfileId(ProfileId) ||
            ProfileVersion is < 1 or > ProductionExecutionProfileDocument.MaximumProfileVersion ||
            ActivationEpoch is < 0 or > ProductionExecutionProfileDocument.MaximumSafeInteger ||
            !IndexWorkerProtocol.IsLowerHex(ConfigurationSha256, 64))
        {
            throw new ProjectServiceContractException(
                "production_profile_snapshot_invalid",
                "Production execution profile snapshot identity is invalid.");
        }

        Limits.Validate();
        MemoryPolicy?.Validate();
        if (!string.Equals(
                ConfigurationSha256,
                ComputeEmbeddedConfigurationSha256(),
                StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "production_profile_hash_mismatch",
                "Production execution profile snapshot hash does not match its limits.");
        }
    }

    public static ProductionExecutionProfileSnapshot CreatePoc(IndexWorkerLimits limits)
    {
        ArgumentNullException.ThrowIfNull(limits);
        var snapshot = new ProductionExecutionProfileSnapshot(
            "contract_fixture",
            1,
            new string('0', 64),
            0,
            limits);
        snapshot = snapshot with
        {
            ConfigurationSha256 = snapshot.ComputeEmbeddedConfigurationSha256()
        };
        snapshot.Validate();
        return snapshot;
    }

    private string ComputeEmbeddedConfigurationSha256()
    {
        return ProductionExecutionProfileProtocol.ComputeSha256(
            ProductionExecutionProfileProtocol.SerializeCanonical(Document));
    }
}

internal sealed record ProductionExecutionProfileActiveBinding(
    string Schema,
    string ProfileId,
    int ProfileVersion,
    string ConfigurationSha256,
    long ActivationEpoch)
{
    public const string ExpectedSchema = "resdb-production-execution-profile-active-v1";

    public void Validate()
    {
        if (Schema != ExpectedSchema ||
            !ProductionExecutionProfileProtocol.IsProfileId(ProfileId) ||
            ProfileVersion is < 1 or > ProductionExecutionProfileDocument.MaximumProfileVersion ||
            !IndexWorkerProtocol.IsLowerHex(ConfigurationSha256, 64) ||
            ActivationEpoch is < 1 or > ProductionExecutionProfileDocument.MaximumSafeInteger)
        {
            throw new ProjectServiceContractException(
                "production_profile_active_invalid",
                "Active production execution profile binding is invalid.");
        }
    }
}

internal static partial class ProductionExecutionProfileProtocol
{
    public const int MaximumControlBytes = 64 * 1024;

    private static readonly JsonSerializerOptions StrictJsonOptions = CreateJsonOptions();

    [GeneratedRegex(
        "^[a-z0-9](?:[a-z0-9_-]{0,62}[a-z0-9])?$",
        RegexOptions.CultureInvariant)]
    private static partial Regex ProfileIdRegex();

    public static bool IsProfileId(string? value)
    {
        return value != null && ProfileIdRegex().IsMatch(value);
    }

    public static byte[] SerializeCanonical<T>(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value, StrictJsonOptions);
        if (bytes.Length is < 2 or > MaximumControlBytes)
        {
            throw new ProjectServiceContractException(
                "production_profile_control_size_invalid",
                "Production execution profile control exceeds its byte limit.");
        }

        return bytes;
    }

    public static string ComputeSha256(ReadOnlySpan<byte> bytes)
    {
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    public static ProductionExecutionProfileActiveBinding DeserializeActive(
        ReadOnlySpan<byte> bytes)
    {
        try
        {
            StrictJson.RejectDuplicateProperties(bytes);
            return JsonSerializer.Deserialize<ProductionExecutionProfileActiveBinding>(
                    bytes,
                    StrictJsonOptions)
                ?? throw new JsonException("Active production profile deserialized as null.");
        }
        catch (JsonException exception)
        {
            throw new ProjectServiceContractException(
                "production_profile_active_invalid",
                "Active production execution profile binding is not strict JSON.",
                exception);
        }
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
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            MaxDepth = 16
        };
    }
}

internal sealed class ProductionExecutionProfileRegistry
{
    public const string BootstrapProfileId = "acceptance_pending";
    public const int BootstrapProfileVersion = 1;
    public const string DevelopmentValidationProfileId = "development_validation";
    public const int DevelopmentValidationProfileVersion = 1;
    public const int WorkerMemoryProfileVersion = 2;
    public const string FormalBaseProfileId = "formal_base";

    private readonly IReadOnlyDictionary<(string Id, int Version),
        ProductionExecutionProfileDocument> profiles;

    public ProductionExecutionProfileRegistry(
        IEnumerable<ProductionExecutionProfileDocument> profiles)
    {
        ArgumentNullException.ThrowIfNull(profiles);
        var indexed = new Dictionary<(string Id, int Version),
            ProductionExecutionProfileDocument>();
        foreach (var profile in profiles)
        {
            ArgumentNullException.ThrowIfNull(profile);
            profile.Validate();
            if (!indexed.TryAdd((profile.ProfileId, profile.ProfileVersion), profile))
            {
                throw new ProjectServiceContractException(
                    "production_profile_registry_duplicate",
                    "Production execution profile registry contains a duplicate tuple.");
            }
        }

        if (indexed.Count == 0)
        {
            throw new ProjectServiceContractException(
                "production_profile_registry_empty",
                "Production execution profile registry cannot be empty.");
        }

        this.profiles = indexed;
    }

    public static ProductionExecutionProfileRegistry Package { get; } = new(
        new[]
        {
            CreateBootstrapProfile(),
            new ProductionExecutionProfileDocument(
                ProductionExecutionProfileDocument.ExpectedSchema,
                FormalBaseProfileId, 1,
                CreateBootstrapLimits() with { ParserConcurrency = 1 }),
            CreateDevelopmentValidationProfile(),
            CreateDevelopmentValidationProfile() with
            {
                ProfileVersion = WorkerMemoryProfileVersion,
                MemoryPolicy = WorkerMemoryPolicy.Candidate
            }
        });

    public ProductionExecutionProfileDocument Resolve(string profileId, int profileVersion)
    {
        if (!ProductionExecutionProfileProtocol.IsProfileId(profileId) ||
            profileVersion is < 1 or > ProductionExecutionProfileDocument.MaximumProfileVersion ||
            !profiles.TryGetValue((profileId, profileVersion), out var profile))
        {
            throw new ProjectServiceContractException(
                "production_profile_unknown",
                "Production execution profile tuple is not registered by the package.");
        }

        profile.Validate();
        return profile;
    }

    public ProductionExecutionProfileSnapshot Resolve(
        ProductionExecutionProfileActiveBinding binding)
    {
        ArgumentNullException.ThrowIfNull(binding);
        binding.Validate();
        var profile = Resolve(binding.ProfileId, binding.ProfileVersion);
        var actualHash = profile.ComputeConfigurationSha256();
        if (!string.Equals(actualHash, binding.ConfigurationSha256, StringComparison.Ordinal))
        {
            throw new ProjectServiceContractException(
                "production_profile_hash_mismatch",
                "Active production execution profile hash differs from the package registry.");
        }

        return profile.CreateSnapshot(binding.ActivationEpoch);
    }

    public void RequireRegistered(ProductionExecutionProfileSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        snapshot.Validate();
        var profile = Resolve(snapshot.ProfileId, snapshot.ProfileVersion);
        var expected = profile.CreateSnapshot(snapshot.ActivationEpoch);
        if (!string.Equals(
                expected.ConfigurationSha256,
                snapshot.ConfigurationSha256,
                StringComparison.Ordinal) ||
            expected.Limits != snapshot.Limits || expected.MemoryPolicy != snapshot.MemoryPolicy)
        {
            throw new ProjectServiceContractException(
                "production_profile_hash_mismatch",
                "Pinned production execution profile differs from the package registry.");
        }
    }

    private static ProductionExecutionProfileDocument CreateBootstrapProfile()
    {
        return new ProductionExecutionProfileDocument(
            ProductionExecutionProfileDocument.ExpectedSchema,
            BootstrapProfileId,
            BootstrapProfileVersion,
            CreateBootstrapLimits());
    }

    private static ProductionExecutionProfileDocument CreateDevelopmentValidationProfile()
    {
        return new ProductionExecutionProfileDocument(
            ProductionExecutionProfileDocument.ExpectedSchema,
            DevelopmentValidationProfileId,
            DevelopmentValidationProfileVersion,
            CreateBootstrapLimits() with
            {
                MaximumInputBytes = 128L * 1024 * 1024 * 1024,
                MaximumCandidateDatabaseBytes = 8L * 1024 * 1024 * 1024,
                FullBuildTargetMilliseconds = 30 * 60 * 1000,
                MaximumElapsedMilliseconds = 2 * 60 * 60 * 1000
            });
    }

    private static IndexWorkerLimits CreateBootstrapLimits()
    {
        return new IndexWorkerLimits(
            ParserConcurrency: 2,
            AggregatorChannelCapacity: 16,
            MaximumOpenAttempts: 4,
            MaximumFactCountPerBatch: 512,
            MaximumFactBytesPerBatch: 512 * 1024,
            MaximumTargetCatalogEntriesPerBatch: 512,
            MaximumTargetCatalogBytesPerBatch: 512 * 1024,
            MaximumInputBytes: 4L * 1024 * 1024 * 1024,
            MaximumSourceBytes: 4L * 1024 * 1024 * 1024,
            MaximumWorkingSetBytes: 2L * 1024 * 1024 * 1024,
            MinimumAvailableMemoryBytes: 512L * 1024 * 1024,
            MaximumWorkerCpuMilliCores: 0,
            CpuSampleWindowMilliseconds: 30_000,
            MinimumLaunchDiskBytes: 0,
            MinimumAvailableDiskBytes: 0,
            MaximumCandidateDatabaseBytes: 4L * 1024 * 1024 * 1024,
            FullBuildTargetMilliseconds: 5 * 60 * 1000,
            MaximumElapsedMilliseconds: 5 * 60 * 1000,
            YamlFileTimeoutMilliseconds: 0,
            HeartbeatIntervalMilliseconds: 250,
            CancellationGraceMilliseconds: 5_000,
            ArtificialFileDelayMilliseconds: 0);
    }
}

internal sealed record ProductionExecutionProfileActivationResult(
    string Disposition,
    ProductionExecutionProfileSnapshot Snapshot);

internal sealed class ProductionExecutionProfileStore
{
    private readonly ProjectServicePaths projectPaths;
    private readonly ProductionExecutionProfileRegistry registry;
    private readonly string bootstrapProfileId;
    private readonly int bootstrapProfileVersion;

    public ProductionExecutionProfileStore(
        ProjectServicePaths projectPaths,
        ProductionExecutionProfileRegistry? registry = null,
        string bootstrapProfileId = ProductionExecutionProfileRegistry.BootstrapProfileId,
        int bootstrapProfileVersion = ProductionExecutionProfileRegistry.BootstrapProfileVersion)
    {
        this.projectPaths = projectPaths ?? throw new ArgumentNullException(nameof(projectPaths));
        this.registry = registry ?? ProductionExecutionProfileRegistry.Package;
        this.bootstrapProfileId = bootstrapProfileId;
        this.bootstrapProfileVersion = bootstrapProfileVersion;
        ProfileRoot = Path.Combine(projectPaths.PocRoot, "execution-profile");
        ActivePath = Path.Combine(ProfileRoot, "active.json");
        projectPaths.AssertOwned(ProfileRoot);
        projectPaths.AssertOwned(ActivePath);
    }

    public string ProfileRoot { get; }

    public string ActivePath { get; }

    public ProductionExecutionProfileSnapshot ObserveActive()
    {
        projectPaths.AssertOwned(ActivePath);
        var attributes = ObserveActiveAttributes();
        if (attributes == null)
        {
            return registry.Resolve(bootstrapProfileId, bootstrapProfileVersion)
                .CreateSnapshot(activationEpoch: 0);
        }

        if ((attributes.Value & FileAttributes.Directory) != 0)
        {
            throw ActiveInvalid("Active production profile path is a directory.");
        }

        return registry.Resolve(ReadActiveBinding());
    }

    public ProductionExecutionProfileActivationResult Activate(
        ProjectServiceSnapshot serviceSnapshot,
        string profileId,
        int profileVersion,
        ProductionExecutionProfileSnapshot? expectedActive = null)
    {
        ArgumentNullException.ThrowIfNull(serviceSnapshot);
        expectedActive?.Validate();
        var target = registry.Resolve(profileId, profileVersion);
        if (serviceSnapshot.Phase != ServicePhase.Idle || serviceSnapshot.ActiveWorkers != 0)
        {
            throw new ProjectServiceContractException(
                "production_profile_activation_not_idle",
                "Production profile activation requires an idle Project Service.");
        }

        try
        {
            var workerPaths = new IndexWorkerPaths(projectPaths, "profile-activation");
            Directory.CreateDirectory(workerPaths.WorkerRoot);
            using var launchLock = AcquireWorkerLock(workerPaths.LaunchLockPath);
            using var workerLock = AcquireWorkerLock(workerPaths.WorkerLockPath);
            if (Directory.Exists(workerPaths.StagingRoot) &&
                Directory.EnumerateFileSystemEntries(workerPaths.StagingRoot).Any())
            {
                throw new ProjectServiceContractException(
                    "production_profile_activation_staging_not_empty",
                    "Production profile activation requires empty Worker staging.");
            }

            var current = ObserveActive();
            if (expectedActive != null && current != expectedActive)
            {
                throw new ProjectServiceContractException(
                    "production_profile_activation_state_changed",
                    "The active production profile changed before publication.");
            }

            var targetHash = target.ComputeConfigurationSha256();
            if (current.ProfileId == target.ProfileId &&
                current.ProfileVersion == target.ProfileVersion &&
                string.Equals(current.ConfigurationSha256, targetHash, StringComparison.Ordinal))
            {
                return new ProductionExecutionProfileActivationResult("unchanged", current);
            }

            long nextEpoch;
            try
            {
                nextEpoch = checked(current.ActivationEpoch + 1);
            }
            catch (OverflowException exception)
            {
                throw new ProjectServiceContractException(
                    "production_profile_activation_failed",
                    "Production profile activation epoch overflowed.",
                    exception);
            }

            var binding = new ProductionExecutionProfileActiveBinding(
                ProductionExecutionProfileActiveBinding.ExpectedSchema,
                target.ProfileId,
                target.ProfileVersion,
                targetHash,
                nextEpoch);
            binding.Validate();
            WriteActiveBinding(binding);
            var active = ObserveActive();
            return new ProductionExecutionProfileActivationResult("activated", active);
        }
        catch (ProjectServiceContractException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException)
        {
            throw new ProjectServiceContractException(
                "production_profile_activation_failed",
                "Production profile activation could not establish its safety gate.",
                exception);
        }
    }

    private FileAttributes? ObserveActiveAttributes()
    {
        try
        {
            return File.GetAttributes(ActivePath);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException)
        {
            throw new ProjectServiceContractException(
                "production_profile_active_invalid",
                "Active production profile path cannot be inspected safely.",
                exception);
        }
    }

    private ProductionExecutionProfileActiveBinding ReadActiveBinding()
    {
        try
        {
            var info = new FileInfo(ActivePath);
            if (!info.Exists || info.Length is < 2 or > ProductionExecutionProfileProtocol.MaximumControlBytes)
            {
                throw ActiveInvalid("Active production profile is empty or oversized.");
            }

            var bytes = ReadStable(ActivePath, checked((int)info.Length));
            if (bytes[^1] != (byte)'\n')
            {
                throw ActiveInvalid("Active production profile must end with one LF.");
            }

            var payload = bytes.AsSpan(0, bytes.Length - 1);
            var binding = ProductionExecutionProfileProtocol.DeserializeActive(payload);
            binding.Validate();
            var canonical = WithFinalLf(
                ProductionExecutionProfileProtocol.SerializeCanonical(binding));
            if (!bytes.AsSpan().SequenceEqual(canonical))
            {
                throw ActiveInvalid("Active production profile is not canonical JSON.");
            }

            return binding;
        }
        catch (ProjectServiceContractException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException or
            OverflowException)
        {
            throw new ProjectServiceContractException(
                "production_profile_active_invalid",
                "Active production execution profile cannot be read safely.",
                exception);
        }
    }

    private void WriteActiveBinding(ProductionExecutionProfileActiveBinding binding)
    {
        binding.Validate();
        projectPaths.AssertOwned(ProfileRoot);
        Directory.CreateDirectory(ProfileRoot);
        var temporaryPath = ActivePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        projectPaths.AssertOwned(temporaryPath);
        var bytes = WithFinalLf(ProductionExecutionProfileProtocol.SerializeCanonical(binding));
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

            if (File.Exists(ActivePath))
            {
                File.Replace(temporaryPath, ActivePath, null);
            }
            else
            {
                File.Move(temporaryPath, ActivePath);
            }
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException)
        {
            throw new ProjectServiceContractException(
                "production_profile_activation_failed",
                "Production profile activation could not publish the active binding.",
                exception);
        }
        finally
        {
            try
            {
                File.Delete(temporaryPath);
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException)
            {
                throw new ProjectServiceContractException(
                    "production_profile_activation_failed",
                    "Production profile activation could not clean its temporary output.",
                    exception);
            }
        }
    }

    private FileStream AcquireWorkerLock(string path)
    {
        projectPaths.AssertOwned(path);
        try
        {
            return new FileStream(
                path,
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None);
        }
        catch (IOException exception)
        {
            throw new ProjectServiceContractException(
                "production_profile_activation_busy",
                "Production profile activation found an active Worker lock.",
                exception);
        }
    }

    private static byte[] ReadStable(string path, int length)
    {
        var bytes = new byte[length];
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            4096,
            FileOptions.SequentialScan);
        stream.ReadExactly(bytes);
        if (stream.ReadByte() != -1)
        {
            throw ActiveInvalid("Active production profile changed while being read.");
        }

        return bytes;
    }

    private static byte[] WithFinalLf(ReadOnlySpan<byte> payload)
    {
        var result = new byte[payload.Length + 1];
        payload.CopyTo(result);
        result[^1] = (byte)'\n';
        return result;
    }

    private static ProjectServiceContractException ActiveInvalid(string message)
    {
        return new ProjectServiceContractException(
            "production_profile_active_invalid",
            message);
    }
}
