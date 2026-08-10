using System.Diagnostics;

namespace Rice.UnityResDB.ProjectService;

internal static class ProductionExecutionProfileActivationContractTests
{
    private const string ProjectId = "79e53ca3-21ec-4b54-bf8f-0e409313c3bd";
    private const string ForeignProjectId = "01a4bf63-9f6e-442b-a5aa-9b5317b79a44";

    public static IReadOnlyList<ContractFixtureResult> Run(ProjectServicePaths suitePaths)
    {
        return new[]
        {
            RunOne(
                "production_profile_activation_request_is_canonical_and_project_bound",
                () => RequestIsCanonicalAndProjectBound(suitePaths)),
            RunOne(
                "production_profile_activation_command_publishes_activated_ack",
                () => IdleActivationPublishesAck(suitePaths)),
            RunOne(
                "production_profile_activation_command_preserves_unchanged_epoch",
                () => SameTargetPreservesEpochAndFile(suitePaths)),
            RunOne(
                "production_profile_activation_command_rejects_stale_expected_active",
                () => StaleExpectedActiveIsRejected(suitePaths)),
            RunOne(
                "production_profile_activation_command_rejects_running_worker",
                () => RunningWorkerIsRejected(suitePaths)),
            RunOne(
                "production_profile_activation_command_recovers_after_binding_publish",
                () => BindingPublishCrashIsRecovered(suitePaths)),
            RunOne(
                "production_profile_activation_invalid_target_remains_unclaimed",
                () => InvalidTargetRemainsUnclaimed(suitePaths))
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

    private static void RequestIsCanonicalAndProjectBound(ProjectServicePaths suitePaths)
    {
        var canonical = new ActivationHarness(suitePaths, "activation-request-canonical");
        var request = canonical.CreateRequest(
            "73b2d1be-babc-42a9-bf3f-c83cb05730ef",
            canonical.BootstrapIdentity,
            canonical.DevelopmentTarget);
        canonical.WriteRequest(request);
        var bytes = File.ReadAllBytes(canonical.Store.Paths.ProfileActivationRequestPath);
        var observed = canonical.Channel.Peek(canonical.Configuration);
        Require(
            observed == request &&
            bytes.AsSpan().SequenceEqual(ExternalControlProtocol.SerializeCanonical(request)) &&
            File.Exists(canonical.Store.Paths.ProfileActivationRequestPath) &&
            !File.Exists(canonical.Store.Paths.ProfileActivationClaimPath),
            "Canonical activation request was changed or claimed during validation.");

        var foreign = new ActivationHarness(suitePaths, "activation-request-foreign");
        var foreignRequest = foreign.CreateRequest(
            "de19c14b-4346-49b7-96a3-fbbdc6cb5d01",
            foreign.BootstrapIdentity,
            foreign.DevelopmentTarget) with
        {
            ProjectId = ForeignProjectId
        };
        foreign.WriteRequest(foreignRequest);
        var original = File.ReadAllBytes(foreign.Store.Paths.ProfileActivationRequestPath);
        Require(!foreign.CreateAdapter().ProcessOnce(),
            "Foreign activation request was accepted.");
        var status = foreign.Store.ReadStatus(foreign.Configuration)
            ?? throw new InvalidOperationException(
                "Foreign activation request did not publish failed status.");
        Require(
            original.AsSpan().SequenceEqual(
                File.ReadAllBytes(foreign.Store.Paths.ProfileActivationRequestPath)) &&
            !File.Exists(foreign.Store.Paths.ProfileActivationClaimPath) &&
            !File.Exists(foreign.Store.Paths.ProfileActivationAckPath) &&
            status.ServiceState == "failed" &&
            status.LastError.Contains(
                "production_profile_activation_project_mismatch",
                StringComparison.Ordinal),
            "Foreign activation request did not fail closed in its request slot.");
    }

    private static void IdleActivationPublishesAck(ProjectServicePaths suitePaths)
    {
        var harness = new ActivationHarness(suitePaths, "activation-idle");
        var request = harness.CreateRequest(
            "3757cd10-f97e-4b5f-8d4d-d95569630019",
            harness.BootstrapIdentity,
            harness.DevelopmentTarget);
        harness.WriteRequest(request);
        var adapter = harness.CreateAdapter();
        Require(adapter.ProcessOnce(), "Idle activation command failed.");
        var active = harness.ProfileStore.ObserveActive();
        var ack = harness.Channel.ReadAck(harness.Configuration)
            ?? throw new InvalidOperationException("Activated acknowledgement is missing.");
        Require(
            active.ProfileId == harness.DevelopmentTarget.ProfileId &&
            active.ProfileVersion == harness.DevelopmentTarget.ProfileVersion &&
            active.ConfigurationSha256 == harness.DevelopmentTarget.ConfigurationSha256 &&
            active.ActivationEpoch == 1 &&
            ack.CommandId == request.CommandId &&
            ack.Disposition == "activated" &&
            ack.Active.Matches(active) &&
            ack.Target == request.Target &&
            !File.Exists(harness.Store.Paths.ProfileActivationRequestPath) &&
            !File.Exists(harness.Store.Paths.ProfileActivationClaimPath) &&
            File.Exists(harness.Store.Paths.ProfileActivationAckPath) &&
            adapter.Snapshot().Service.Phase == ServicePhase.Idle,
            "Idle activation did not atomically publish its binding and acknowledgement.");
    }

    private static void SameTargetPreservesEpochAndFile(ProjectServicePaths suitePaths)
    {
        var harness = new ActivationHarness(suitePaths, "activation-unchanged");
        var adapter = harness.CreateAdapter();
        harness.WriteRequest(harness.CreateRequest(
            "2c512818-f3c1-457b-9dc2-469cc757c647",
            harness.BootstrapIdentity,
            harness.DevelopmentTarget));
        Require(adapter.ProcessOnce(), "Initial profile activation failed.");
        var active = harness.ProfileStore.ObserveActive();
        var original = File.ReadAllBytes(harness.ProfileStore.ActivePath);
        var sentinel = new DateTime(2020, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(harness.ProfileStore.ActivePath, sentinel);

        var request = harness.CreateRequest(
            "0dc50fed-f2e6-471c-8d8c-7df2d9021a13",
            ProductionExecutionProfileIdentity.FromSnapshot(active),
            harness.DevelopmentTarget);
        harness.WriteRequest(request);
        Require(adapter.ProcessOnce(), "Same-target activation command failed.");
        var ack = harness.Channel.ReadAck(harness.Configuration)
            ?? throw new InvalidOperationException("Unchanged acknowledgement is missing.");
        var observed = harness.ProfileStore.ObserveActive();
        Require(
            ack.Disposition == "unchanged" &&
            observed == active &&
            observed.ActivationEpoch == 1 &&
            original.AsSpan().SequenceEqual(File.ReadAllBytes(harness.ProfileStore.ActivePath)) &&
            File.GetLastWriteTimeUtc(harness.ProfileStore.ActivePath) == sentinel,
            "Same-target activation rewrote the binding or advanced its epoch.");
    }

    private static void StaleExpectedActiveIsRejected(ProjectServicePaths suitePaths)
    {
        var harness = new ActivationHarness(suitePaths, "activation-stale-cas");
        var activated = harness.ProfileStore.Activate(
            CreateIdleSnapshot(),
            harness.DevelopmentTarget.ProfileId,
            harness.DevelopmentTarget.ProfileVersion).Snapshot;
        var original = File.ReadAllBytes(harness.ProfileStore.ActivePath);
        var request = harness.CreateRequest(
            "3106b653-b1c2-4fad-ab1e-6c925c40d57b",
            harness.BootstrapIdentity,
            harness.BootstrapTarget);
        harness.WriteRequest(request);
        Require(harness.CreateAdapter().ProcessOnce(),
            "Stale activation request did not produce a terminal acknowledgement.");
        var ack = harness.Channel.ReadAck(harness.Configuration)
            ?? throw new InvalidOperationException("Stale request acknowledgement is missing.");
        Require(
            ack.Disposition == "rejected" &&
            ack.ErrorCode == "production_profile_activation_state_changed" &&
            ack.Active.Matches(activated) &&
            harness.ProfileStore.ObserveActive() == activated &&
            original.AsSpan().SequenceEqual(File.ReadAllBytes(harness.ProfileStore.ActivePath)),
            "Stale compare-and-swap request changed the active profile.");
        RequireCode(
            "production_profile_activation_state_changed",
            () => harness.ProfileStore.Activate(
                CreateIdleSnapshot(),
                harness.BootstrapTarget.ProfileId,
                harness.BootstrapTarget.ProfileVersion,
                harness.ProfileStore.ObserveActive() with
                {
                    ActivationEpoch = 0
                }));
        Require(harness.ProfileStore.ObserveActive() == activated,
            "Locked compare-and-swap recheck changed the active profile.");
    }

    private static void RunningWorkerIsRejected(ProjectServicePaths suitePaths)
    {
        var harness = new ActivationHarness(suitePaths, "activation-running");
        var adapter = harness.CreateAdapter("7dba5b68-a4fb-4d86-b2b3-55dc5a95e878");
        harness.WriteIndexCommand("aa02aa46-81a6-410b-bf31-bfe255ece6e8");
        Require(adapter.ProcessOnce() &&
            adapter.Snapshot().Service.Phase == ServicePhase.Running &&
            adapter.Snapshot().Service.ActiveWorkers == 1,
            "Running-Worker fixture did not start one Worker.");
        harness.WriteRequest(harness.CreateRequest(
            "0fe42371-86a7-4d86-bb89-f4983719117b",
            harness.BootstrapIdentity,
            harness.DevelopmentTarget));
        Require(adapter.ProcessOnce(),
            "Running-Worker activation did not produce a terminal acknowledgement.");
        var ack = harness.Channel.ReadAck(harness.Configuration)
            ?? throw new InvalidOperationException("Running-Worker acknowledgement is missing.");
        var active = harness.ProfileStore.ObserveActive();
        Require(
            ack.Disposition == "rejected" &&
            ack.ErrorCode == "production_profile_activation_not_idle" &&
            active.ActivationEpoch == 0 &&
            active.ProfileId == harness.BootstrapTarget.ProfileId &&
            !File.Exists(harness.ProfileStore.ActivePath) &&
            adapter.Snapshot().Service.ActiveWorkers == 1,
            "Running Worker was disturbed by a rejected profile activation.");
    }

    private static void BindingPublishCrashIsRecovered(ProjectServicePaths suitePaths)
    {
        var harness = new ActivationHarness(suitePaths, "activation-crash-recovery");
        var request = harness.CreateRequest(
            "5dad3d76-a987-40e7-847d-aa351d0f3b8a",
            harness.BootstrapIdentity,
            harness.DevelopmentTarget);
        harness.WriteRequest(request);
        var claim = harness.Channel.TryClaim(harness.Configuration)
            ?? throw new InvalidOperationException("Activation request was not claimed.");
        var activated = harness.ProfileStore.Activate(
            CreateIdleSnapshot(),
            claim.Target.ProfileId,
            claim.Target.ProfileVersion).Snapshot;
        var original = File.ReadAllBytes(harness.ProfileStore.ActivePath);
        Require(
            activated.ActivationEpoch == 1 &&
            File.Exists(harness.Store.Paths.ProfileActivationClaimPath) &&
            !File.Exists(harness.Store.Paths.ProfileActivationAckPath),
            "Crash fixture did not stop between binding publication and acknowledgement.");

        Require(harness.CreateAdapter().ProcessOnce(),
            "Activation claim was not recovered after binding publication.");
        var ack = harness.Channel.ReadAck(harness.Configuration)
            ?? throw new InvalidOperationException("Recovered acknowledgement is missing.");
        var observed = harness.ProfileStore.ObserveActive();
        Require(
            ack.Disposition == "activated" &&
            ack.Active.Matches(observed) &&
            observed.ActivationEpoch == 1 &&
            original.AsSpan().SequenceEqual(File.ReadAllBytes(harness.ProfileStore.ActivePath)) &&
            !File.Exists(harness.Store.Paths.ProfileActivationClaimPath),
            "Crash recovery repeated activation or failed to retire the claim.");
    }

    private static void InvalidTargetRemainsUnclaimed(ProjectServicePaths suitePaths)
    {
        var harness = new ActivationHarness(suitePaths, "activation-invalid-target");
        var invalidTarget = harness.DevelopmentTarget with
        {
            ConfigurationSha256 = new string('0', 64)
        };
        var request = harness.CreateRequest(
            "fac86d60-eb7c-4c86-8588-fdf888e51b19",
            harness.BootstrapIdentity,
            invalidTarget);
        harness.WriteRequest(request);
        var original = File.ReadAllBytes(harness.Store.Paths.ProfileActivationRequestPath);
        Require(!harness.CreateAdapter().ProcessOnce(),
            "Invalid target hash was accepted.");
        var status = harness.Store.ReadStatus(harness.Configuration)
            ?? throw new InvalidOperationException("Invalid target did not publish failed status.");
        var active = harness.ProfileStore.ObserveActive();
        Require(
            original.AsSpan().SequenceEqual(
                File.ReadAllBytes(harness.Store.Paths.ProfileActivationRequestPath)) &&
            !File.Exists(harness.Store.Paths.ProfileActivationClaimPath) &&
            !File.Exists(harness.Store.Paths.ProfileActivationAckPath) &&
            !File.Exists(harness.ProfileStore.ActivePath) &&
            active.ActivationEpoch == 0 &&
            status.LastError.Contains(
                "production_profile_activation_target_hash_mismatch",
                StringComparison.Ordinal),
            "Invalid target was claimed or changed the active profile.");
    }

    private static ProjectServiceSnapshot CreateIdleSnapshot()
    {
        var coordinator = new ProjectServiceCoordinator(
            initialized: true,
            hasCompleteActiveIndex: true);
        Require(coordinator.TryStart(ServiceStartOrigin.UnityWindow),
            "Activation fixture could not create an idle service snapshot.");
        return coordinator.Snapshot();
    }

    private static long ToMicroseconds(Stopwatch stopwatch)
    {
        return (long)Math.Round(
            stopwatch.ElapsedTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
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

        throw new InvalidOperationException("Expected activation failure code: " + code);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class ActivationHarness
    {
        public ActivationHarness(ProjectServicePaths suitePaths, string name)
        {
            var projectRoot = Path.Combine(
                suitePaths.CreateCaseRoot(name),
                "UnityProject");
            Directory.CreateDirectory(Path.Combine(projectRoot, "Assets"));
            Directory.CreateDirectory(Path.Combine(projectRoot, "Packages"));
            Directory.CreateDirectory(Path.Combine(projectRoot, "ProjectSettings"));
            Paths = ProjectServicePaths.Production(projectRoot);
            Store = new ExternalControlStore(Paths);
            Clock = new FixedClock(
                new DateTimeOffset(2026, 8, 10, 9, 0, 0, TimeSpan.Zero));
            var instanceId = ExternalControlProtocol.ComputeInstanceId(projectRoot, ProjectId);
            var configuration = new ExternalProjectConfiguration(
                ExternalControlProtocol.ConfigurationSchema,
                Array.Empty<string>(),
                "2026-08-10T08:00:00Z",
                instanceId,
                ExternalControlProtocol.LimitsProfile,
                ExternalControlProtocol.PackageVersion,
                ProjectId,
                ExternalControlProtocol.RequiredProviders.ToArray(),
                new[] { "Assets" },
                "2022.3.47f1");
            configuration.Validate(projectRoot);
            ExternalControlProtocol.WriteCanonical(
                Store.Paths,
                Store.Paths.ConfigurationPath,
                configuration,
                replace: false);
            Configuration = Store.ReadConfiguration();
            ProfileStore = new ProductionExecutionProfileStore(Paths);
            Channel = new ProductionExecutionProfileActivationChannel(Store);
            var registry = ProductionExecutionProfileRegistry.Package;
            BootstrapTarget = ProductionExecutionProfileTarget.FromDocument(registry.Resolve(
                ProductionExecutionProfileRegistry.BootstrapProfileId,
                ProductionExecutionProfileRegistry.BootstrapProfileVersion));
            DevelopmentTarget = ProductionExecutionProfileTarget.FromDocument(registry.Resolve(
                ProductionExecutionProfileRegistry.DevelopmentValidationProfileId,
                ProductionExecutionProfileRegistry.DevelopmentValidationProfileVersion));
            BootstrapIdentity = ProductionExecutionProfileIdentity.FromSnapshot(
                ProfileStore.ObserveActive());
        }

        public ProjectServicePaths Paths { get; }
        public ExternalControlStore Store { get; }
        public ExternalProjectConfiguration Configuration { get; }
        public ProductionExecutionProfileStore ProfileStore { get; }
        public ProductionExecutionProfileActivationChannel Channel { get; }
        public ProductionExecutionProfileTarget BootstrapTarget { get; }
        public ProductionExecutionProfileTarget DevelopmentTarget { get; }
        public ProductionExecutionProfileIdentity BootstrapIdentity { get; }
        public FixedClock Clock { get; }

        public ProductionExecutionProfileActivationRequest CreateRequest(
            string commandId,
            ProductionExecutionProfileIdentity expectedActive,
            ProductionExecutionProfileTarget target)
        {
            return new ProductionExecutionProfileActivationRequest(
                ProductionExecutionProfileActivationRequest.ExpectedSchema,
                ExternalControlProtocol.CommandAuthority,
                commandId,
                Configuration.ConfigurationHash,
                "2026-08-10T09:00:00Z",
                expectedActive,
                Configuration.InstanceId,
                Configuration.PackageVersion,
                Configuration.ProjectId,
                target);
        }

        public ExternalProjectServiceAdapter CreateAdapter(string? activeGeneration = null)
        {
            return new ExternalProjectServiceAdapter(
                Store,
                activeGeneration,
                Clock,
                new NeverAliveProcessProbe());
        }

        public void WriteRequest(ProductionExecutionProfileActivationRequest request)
        {
            ExternalControlProtocol.WriteCanonical(
                Store.Paths,
                Store.Paths.ProfileActivationRequestPath,
                request,
                replace: false);
        }

        public void WriteIndexCommand(string commandId)
        {
            var command = new ExternalEditorCommand(
                ExternalControlProtocol.CommandAuthority,
                "full_index",
                commandId,
                ExternalControlProtocol.CommandSchema,
                Configuration.ConfigurationHash,
                "2026-08-10T09:00:00Z",
                Configuration.InstanceId,
                Configuration.PackageVersion,
                Configuration.ProjectId);
            command.Validate(Configuration);
            ExternalControlProtocol.WriteCanonical(
                Store.Paths,
                Store.Paths.GetRequestPath(ExternalCommandSlot.Index),
                command,
                replace: false);
        }
    }

    private sealed class FixedClock : IExternalControlClock
    {
        public FixedClock(DateTimeOffset utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTimeOffset UtcNow { get; }
    }

    private sealed class NeverAliveProcessProbe : IExternalEditorProcessProbe
    {
        public bool Matches(long processId, long processStartUnixMilliseconds)
        {
            return false;
        }
    }
}
