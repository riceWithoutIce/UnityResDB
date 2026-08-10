using System.Diagnostics;

namespace Rice.UnityResDB.ProjectService;

internal static class ProductionExecutionProfileContractTests
{
    private const string BootstrapConfigurationSha256 =
        "7aa849f1f125fed55f10cd03f96c08c4c3908bc66933eb16f565db9774319043";
    private const string DevelopmentValidationConfigurationSha256 =
        "f3ba4c90ae76950ec804ae4f40a74d0c661a69f62f6ef51689b3090eebc0a9b9";

    public static IReadOnlyList<ContractFixtureResult> Run(ProjectServicePaths suitePaths)
    {
        return new[]
        {
            RunOne("production_profile_registry_is_canonical", RegistryIsCanonical),
            RunOne("production_profile_development_limits_are_scoped", DevelopmentLimitsAreScoped),
            RunOne("production_profile_registry_rejects_duplicates", RegistryRejectsDuplicates),
            RunOne("production_profile_bootstrap_is_epoch_zero", () => BootstrapIsEpochZero(suitePaths)),
            RunOne("production_profile_activation_is_atomic", () => ActivationIsAtomic(suitePaths)),
            RunOne("production_profile_activation_requires_idle", () => ActivationRequiresIdle(suitePaths)),
            RunOne("production_profile_activation_requires_free_locks", () => ActivationRequiresFreeLocks(suitePaths)),
            RunOne("production_profile_activation_requires_empty_staging", () => ActivationRequiresEmptyStaging(suitePaths)),
            RunOne("production_profile_damaged_active_fails_closed", () => DamagedActiveFailsClosed(suitePaths)),
            RunOne("production_profile_registry_drift_fails_closed", () => RegistryDriftFailsClosed(suitePaths))
        };
    }

    private static ContractFixtureResult RunOne(string name, Action run)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            run();
            stopwatch.Stop();
            return new ContractFixtureResult(name, true, ToMicroseconds(stopwatch), null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void RegistryIsCanonical()
    {
        var bootstrap = ProductionExecutionProfileRegistry.Package.Resolve(
            ProductionExecutionProfileRegistry.BootstrapProfileId,
            ProductionExecutionProfileRegistry.BootstrapProfileVersion);
        var development = ProductionExecutionProfileRegistry.Package.Resolve(
            ProductionExecutionProfileRegistry.DevelopmentValidationProfileId,
            ProductionExecutionProfileRegistry.DevelopmentValidationProfileVersion);
        foreach (var profile in new[] { bootstrap, development })
        {
            var first = profile.ToCanonicalBytes();
            var second = profile.ToCanonicalBytes();
            Require(first.SequenceEqual(second) && first[^1] != (byte)'\n',
                "Package profile serialization was not compact and deterministic.");
            Require(IndexWorkerProtocol.IsLowerHex(profile.ComputeConfigurationSha256(), 64),
                "Package profile hash was not lowercase SHA-256.");
        }

        var bootstrapHash = bootstrap.ComputeConfigurationSha256();
        var developmentHash = development.ComputeConfigurationSha256();
        Require(bootstrapHash == BootstrapConfigurationSha256 &&
            developmentHash == DevelopmentValidationConfigurationSha256,
            "Package profile content changed without a new immutable tuple. " +
            $"Observed {bootstrapHash} and {developmentHash}.");
        Require(bootstrap.ProfileId == ExternalControlProtocol.LimitsProfile,
            "Project configuration bootstrap identity diverged from the package registry.");
    }

    private static void RegistryRejectsDuplicates()
    {
        var profile = ProductionExecutionProfileRegistry.Package.Resolve(
            ProductionExecutionProfileRegistry.BootstrapProfileId,
            ProductionExecutionProfileRegistry.BootstrapProfileVersion);
        RequireCode(
            "production_profile_registry_duplicate",
            () => _ = new ProductionExecutionProfileRegistry(new[] { profile, profile }));
    }

    private static void DevelopmentLimitsAreScoped()
    {
        var baseline = ProductionExecutionProfileRegistry.Package.Resolve(
            ProductionExecutionProfileRegistry.BootstrapProfileId,
            ProductionExecutionProfileRegistry.BootstrapProfileVersion);
        var development = ProductionExecutionProfileRegistry.Package.Resolve(
            ProductionExecutionProfileRegistry.DevelopmentValidationProfileId,
            ProductionExecutionProfileRegistry.DevelopmentValidationProfileVersion);
        var changed = new[]
        {
            development.Limits.MaximumInputBytes != baseline.Limits.MaximumInputBytes,
            development.Limits.MaximumCandidateDatabaseBytes !=
                baseline.Limits.MaximumCandidateDatabaseBytes,
            development.Limits.FullBuildTargetMilliseconds !=
                baseline.Limits.FullBuildTargetMilliseconds,
            development.Limits.MaximumElapsedMilliseconds !=
                baseline.Limits.MaximumElapsedMilliseconds
        };
        Require(changed.All(value => value) &&
            development.Limits == baseline.Limits with
            {
                MaximumInputBytes = 128L * 1024 * 1024 * 1024,
                MaximumCandidateDatabaseBytes = 8L * 1024 * 1024 * 1024,
                FullBuildTargetMilliseconds = 30 * 60 * 1000,
                MaximumElapsedMilliseconds = 2 * 60 * 60 * 1000
            },
            "Development validation profile changed an unreviewed safety dimension.");
    }

    private static void BootstrapIsEpochZero(ProjectServicePaths suitePaths)
    {
        var paths = CreatePaths(suitePaths, "bootstrap");
        var store = new ProductionExecutionProfileStore(paths);
        var first = store.ObserveActive();
        var second = store.ObserveActive();
        Require(first == second &&
            first.ProfileId == ProductionExecutionProfileRegistry.BootstrapProfileId &&
            first.ProfileVersion == ProductionExecutionProfileRegistry.BootstrapProfileVersion &&
            first.ActivationEpoch == 0 &&
            !File.Exists(store.ActivePath),
            "Missing generated state did not resolve the exact epoch-zero bootstrap tuple.");
    }

    private static void ActivationIsAtomic(ProjectServicePaths suitePaths)
    {
        var paths = CreatePaths(suitePaths, "activation");
        var (registry, replacement) = CreateReplacementRegistry();
        var store = new ProductionExecutionProfileStore(paths, registry);
        var activated = store.Activate(
            CreateIdleSnapshot(),
            replacement.ProfileId,
            replacement.ProfileVersion);
        Require(activated.Disposition == "activated" &&
            activated.Snapshot.ProfileId == replacement.ProfileId &&
            activated.Snapshot.ActivationEpoch == 1 &&
            File.Exists(store.ActivePath),
            "A reviewed replacement profile was not activated at epoch one.");
        var bytes = File.ReadAllBytes(store.ActivePath);
        Require(bytes.Length > 1 && bytes[^1] == (byte)'\n' &&
            bytes[^2] != (byte)'\n',
            "Active profile binding was not canonical LF-terminated JSON.");

        var sentinelTimestamp = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(store.ActivePath, sentinelTimestamp);
        var unchanged = store.Activate(
            CreateIdleSnapshot(),
            replacement.ProfileId,
            replacement.ProfileVersion);
        Require(unchanged.Disposition == "unchanged" &&
            unchanged.Snapshot.ActivationEpoch == 1 &&
            File.GetLastWriteTimeUtc(store.ActivePath) == sentinelTimestamp,
            "No-op profile activation rewrote the binding or advanced its epoch.");

        var restored = store.Activate(
            CreateIdleSnapshot(),
            ProductionExecutionProfileRegistry.BootstrapProfileId,
            ProductionExecutionProfileRegistry.BootstrapProfileVersion);
        Require(restored.Disposition == "activated" &&
            restored.Snapshot.ProfileId == ProductionExecutionProfileRegistry.BootstrapProfileId &&
            restored.Snapshot.ActivationEpoch == 2,
            "Profile replacement did not preserve monotonic activation epochs.");
    }

    private static void ActivationRequiresIdle(ProjectServicePaths suitePaths)
    {
        var paths = CreatePaths(suitePaths, "not-idle");
        var (registry, replacement) = CreateReplacementRegistry();
        var store = new ProductionExecutionProfileStore(paths, registry);
        var coordinator = new ProjectServiceCoordinator(
            initialized: true,
            hasCompleteActiveIndex: true);
        Require(coordinator.TryStart(ServiceStartOrigin.EditorOpened),
            "Profile fixture could not start its service kernel.");
        Require(coordinator.RequestIndex(
                IndexJobKind.ManualFull,
                IndexRequestOrigin.UnityWindow) == IndexRequestDisposition.Started,
            "Profile fixture could not enter the running state.");
        RequireCode(
            "production_profile_activation_not_idle",
            () => store.Activate(
                coordinator.Snapshot(),
                replacement.ProfileId,
                replacement.ProfileVersion));
        Require(!File.Exists(store.ActivePath) && store.ObserveActive().ActivationEpoch == 0,
            "Rejected non-idle activation changed the active binding.");
    }

    private static void ActivationRequiresFreeLocks(ProjectServicePaths suitePaths)
    {
        var paths = CreatePaths(suitePaths, "busy-lock");
        var (registry, replacement) = CreateReplacementRegistry();
        var store = new ProductionExecutionProfileStore(paths, registry);
        var workerPaths = new IndexWorkerPaths(paths, "profile-activation");
        Directory.CreateDirectory(workerPaths.WorkerRoot);
        using (new FileStream(
            workerPaths.LaunchLockPath,
            FileMode.OpenOrCreate,
            FileAccess.ReadWrite,
            FileShare.None))
        {
            RequireCode(
                "production_profile_activation_busy",
                () => store.Activate(
                    CreateIdleSnapshot(),
                    replacement.ProfileId,
                    replacement.ProfileVersion));
        }

        using (new FileStream(
            workerPaths.WorkerLockPath,
            FileMode.OpenOrCreate,
            FileAccess.ReadWrite,
            FileShare.None))
        {
            RequireCode(
                "production_profile_activation_busy",
                () => store.Activate(
                    CreateIdleSnapshot(),
                    replacement.ProfileId,
                    replacement.ProfileVersion));
        }

        Require(!File.Exists(store.ActivePath) && store.ObserveActive().ActivationEpoch == 0,
            "Busy Worker locks allowed profile replacement.");
    }

    private static void ActivationRequiresEmptyStaging(ProjectServicePaths suitePaths)
    {
        var paths = CreatePaths(suitePaths, "staging");
        var (registry, replacement) = CreateReplacementRegistry();
        var store = new ProductionExecutionProfileStore(paths, registry);
        var workerPaths = new IndexWorkerPaths(paths, "profile-activation");
        var abandoned = Path.Combine(workerPaths.StagingRoot, "job-abandoned");
        Directory.CreateDirectory(abandoned);
        File.WriteAllText(Path.Combine(abandoned, "marker"), "owned\n");
        RequireCode(
            "production_profile_activation_staging_not_empty",
            () => store.Activate(
                CreateIdleSnapshot(),
                replacement.ProfileId,
                replacement.ProfileVersion));
        Require(!File.Exists(store.ActivePath) && store.ObserveActive().ActivationEpoch == 0,
            "Owned staging did not preserve the prior active profile.");
    }

    private static void DamagedActiveFailsClosed(ProjectServicePaths suitePaths)
    {
        var paths = CreatePaths(suitePaths, "damaged");
        var store = new ProductionExecutionProfileStore(paths);
        Directory.CreateDirectory(store.ProfileRoot);
        File.WriteAllText(store.ActivePath, "{}\n");
        RequireCode("production_profile_active_invalid", () => store.ObserveActive());
        Require(File.Exists(store.ActivePath),
            "Damaged active profile was deleted or replaced by bootstrap state.");
    }

    private static void RegistryDriftFailsClosed(ProjectServicePaths suitePaths)
    {
        var paths = CreatePaths(suitePaths, "drift");
        var store = new ProductionExecutionProfileStore(paths);
        Directory.CreateDirectory(store.ProfileRoot);
        var binding = new ProductionExecutionProfileActiveBinding(
            ProductionExecutionProfileActiveBinding.ExpectedSchema,
            ProductionExecutionProfileRegistry.BootstrapProfileId,
            ProductionExecutionProfileRegistry.BootstrapProfileVersion,
            new string('0', 64),
            ActivationEpoch: 1);
        var payload = ProductionExecutionProfileProtocol.SerializeCanonical(binding);
        File.WriteAllBytes(store.ActivePath, payload.Concat(new[] { (byte)'\n' }).ToArray());
        RequireCode("production_profile_hash_mismatch", () => store.ObserveActive());
        Require(File.Exists(store.ActivePath),
            "Drifted active profile silently returned to bootstrap state.");
    }

    private static ProjectServicePaths CreatePaths(ProjectServicePaths suitePaths, string name)
    {
        var projectRoot = Path.Combine(
            suitePaths.CreateCaseRoot("production-profile-" + name),
            "UnityProject");
        Directory.CreateDirectory(Path.Combine(projectRoot, "Assets"));
        Directory.CreateDirectory(Path.Combine(projectRoot, "Packages"));
        Directory.CreateDirectory(Path.Combine(projectRoot, "ProjectSettings"));
        return new ProjectServicePaths(projectRoot, "profile-contract");
    }

    private static ProjectServiceSnapshot CreateIdleSnapshot()
    {
        var coordinator = new ProjectServiceCoordinator(
            initialized: true,
            hasCompleteActiveIndex: true);
        Require(coordinator.TryStart(ServiceStartOrigin.EditorOpened),
            "Profile fixture could not create an idle service snapshot.");
        return coordinator.Snapshot();
    }

    private static (ProductionExecutionProfileRegistry Registry,
        ProductionExecutionProfileDocument Replacement) CreateReplacementRegistry()
    {
        var replacement = ProductionExecutionProfileRegistry.Package.Resolve(
            ProductionExecutionProfileRegistry.DevelopmentValidationProfileId,
            ProductionExecutionProfileRegistry.DevelopmentValidationProfileVersion);
        return (ProductionExecutionProfileRegistry.Package, replacement);
    }

    private static void RequireCode(string code, Action action)
    {
        try
        {
            action();
        }
        catch (ProjectServiceContractException exception) when (exception.Code == code)
        {
            return;
        }

        throw new InvalidOperationException("Expected profile failure code was not observed: " + code);
    }

    private static long ToMicroseconds(Stopwatch stopwatch)
    {
        return (long)Math.Round(
            stopwatch.ElapsedTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
