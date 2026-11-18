using RiceWithoutIce.UnityResDB.Editor;

namespace Rice.UnityResDB.ProjectService;

internal static class Program
{
    public static int Main(string[] args)
    {
        try
        {
#if RESDB_PROVIDER_VALIDATION_HARNESS
            if (args.Length != 0 && args[0] == "focused-editor-readiness")
            {
                var readiness = PocOptions.Parse(args[1..]);
                return ProjectBindingAdmissionContractTests.RunEditorReadiness(new ProjectServicePaths(readiness.ProjectRoot, readiness.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-reserved-command-submission")
            {
                var reserved = PocOptions.Parse(args[1..]);
                return ProjectBindingAdmissionContractTests.RunReservedSubmission(new ProjectServicePaths(reserved.ProjectRoot, reserved.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task329-publication-read")
            {
                var publicationRead = PocOptions.Parse(args[1..]);
                var publicationReadPaths = new ProjectServicePaths(publicationRead.ProjectRoot, publicationRead.RunId);
                Task329PublicationReadControls.Run(publicationReadPaths);
                return Task327LockContentionControls.Run(publicationReadPaths);
            }
            if (args.Length != 0 && args[0] == "focused-task327-lock-contention")
            {
                var contention = PocOptions.Parse(args[1..]);
                var contentionPaths = new ProjectServicePaths(contention.ProjectRoot, contention.RunId);
                Task327LockContentionControls.Run(contentionPaths);
                return Task189ObservationDiagnosticsControls.Run(contentionPaths);
            }
            if (args.Length != 0 && args[0] == "focused-scope-runtime-handover")
            {
                var handover = PocOptions.Parse(args[1..]);
                return ProjectBindingAdmissionContractTests.RunScopeHandover(new ProjectServicePaths(handover.ProjectRoot, handover.RunId));
            }
            if (args.Length == 2 && args[0] == "task314-idle-host")
                return ProductionProjectServiceHost.RunAsync(args[1], CancellationToken.None).GetAwaiter().GetResult();
            if (args.Length != 0 && args[0] == "focused-scope-service-lifecycle")
            {
                var lifecycle = PocOptions.Parse(args[1..]);
                return ProjectBindingAdmissionContractTests.RunScopeLifecycle(new ProjectServicePaths(lifecycle.ProjectRoot, lifecycle.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-service-owner-coordination")
            {
                var coordinationOptions = PocOptions.Parse(args[1..]);
                return ProjectServiceOwnerCoordinationContractTests.Run(new ProjectServicePaths(coordinationOptions.ProjectRoot, coordinationOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task209-recovery-reader")
            {
                var readerOptions = PocOptions.Parse(args[1..]);
                return Task209RecoveryReaderControls.Run(new ProjectServicePaths(readerOptions.ProjectRoot, readerOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task204-observation-presence")
            {
                var presenceOptions = PocOptions.Parse(args[1..]);
                return Task204ObservationPresenceControls.Run(new ProjectServicePaths(presenceOptions.ProjectRoot, presenceOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task302-mutation-window")
            {
                var mutationOptions = PocOptions.Parse(args[1..]);
                return Task302MutationWindowControls.Run(new ProjectServicePaths(mutationOptions.ProjectRoot, mutationOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task303-mutation-adapter")
            {
                var mutationOptions = PocOptions.Parse(args[1..]);
                return Task303MutationAdapterControls.Run(new ProjectServicePaths(mutationOptions.ProjectRoot, mutationOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-material-keyword-arrays")
            {
                var keywordOptions = PocOptions.Parse(args[1..]);
                return MaterialKeywordArrayContractTests.Run(new ProjectServicePaths(keywordOptions.ProjectRoot, keywordOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task189-observation-recovery")
            {
                var recoveryOptions = PocOptions.Parse(args[1..]);
                var recoveryPaths = new ProjectServicePaths(recoveryOptions.ProjectRoot, recoveryOptions.RunId);
                Task189ObservationControls.Run(recoveryPaths);
                return Task189ObservationRecoveryControls.Run(recoveryPaths);
            }
            if (args.Length != 0 && args[0] == "focused-task189-host-lifecycle")
            {
                var hostOptions = PocOptions.Parse(args[1..]);
                return Task189HostLifecycleControls.Run(new ProjectServicePaths(hostOptions.ProjectRoot, hostOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task189-maintenance")
            {
                var maintenanceOptions = PocOptions.Parse(args[1..]);
                var maintenancePaths = new ProjectServicePaths(maintenanceOptions.ProjectRoot, maintenanceOptions.RunId);
                Task189ObservationControls.Run(maintenancePaths);
                return Task189MaintenanceControls.Run(maintenancePaths);
            }
            if (args.Length != 0 && args[0] == "focused-task189-observation-diagnostics")
            {
                var diagnosticOptions = PocOptions.Parse(args[1..]);
                var diagnosticPaths = new ProjectServicePaths(diagnosticOptions.ProjectRoot, diagnosticOptions.RunId);
                Task189ObservationControls.Run(diagnosticPaths);
                Task189ProducerDiagnosticsControls.Run(diagnosticPaths);
                return Task189ObservationDiagnosticsControls.Run(diagnosticPaths);
            }
            if (args.Length != 0 && args[0] == "focused-task189-formal-refresh")
            {
                var refreshOptions = PocOptions.Parse(args[1..]);
                return Task189FormalRefreshControls.Run(new ProjectServicePaths(refreshOptions.ProjectRoot, refreshOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task188-base-pages")
            {
                var pageOptions = PocOptions.Parse(args[1..]);
                return Task188BasePageControls.Run(new ProjectServicePaths(pageOptions.ProjectRoot, pageOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-formal-zero-deferred")
            {
                var zeroOptions = PocOptions.Parse(args[1..]);
                return FormalBaseZeroDeferredContractTests.Run(
                    new ProjectServicePaths(zeroOptions.ProjectRoot, zeroOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-service-owner-replace")
            {
                var ownerOptions = PocOptions.Parse(args[1..]);
                return ProjectServiceOwnerReplaceContractTests.Run(
                    new ProjectServicePaths(ownerOptions.ProjectRoot, ownerOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-p3b-actual-worker")
            {
                var p3bOptions = PocOptions.Parse(args[1..]);
                return Task186P3BActualWorkerControls.Run(new ProjectServicePaths(p3bOptions.ProjectRoot, p3bOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-p3a-generated-pipe")
            {
                var p3aOptions = PocOptions.Parse(args[1..]);
                return Task186P3AGeneratedPipeControls.Run(new ProjectServicePaths(p3aOptions.ProjectRoot, p3aOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-p2-bounded-query")
            {
                var p2Options = PocOptions.Parse(args[1..]);
                return Task186P2BoundedQueryControls.Run(new ProjectServicePaths(p2Options.ProjectRoot, p2Options.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-p1-production-core")
            {
                var p1Options = PocOptions.Parse(args[1..]);
                return Task186P1ProductionCoreControls.Run(new ProjectServicePaths(p1Options.ProjectRoot, p1Options.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-d2-producer-service")
            {
                var d2Options = PocOptions.Parse(args[1..]);
                return Task186D2ProducerServiceControls.Run(new ProjectServicePaths(d2Options.ProjectRoot, d2Options.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-d3-query-contract")
            {
                var d3Options = PocOptions.Parse(args[1..]);
                return Task186D3QueryContractControls.Run(new ProjectServicePaths(d3Options.ProjectRoot, d3Options.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-d4-real-input")
            {
                var d4Options = PocOptions.Parse(args[1..]);
                return Task186D4RealInputControls.Run(new ProjectServicePaths(d4Options.ProjectRoot, d4Options.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-c1-formal-base-storage")
            {
                var formalOptions = PocOptions.Parse(args[1..]);
                return Task186FormalBaseStorageControls.Run(new ProjectServicePaths(formalOptions.ProjectRoot, formalOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-diagnostic-lossless-controls")
            {
                var diagnosticOptions = PocOptions.Parse(args[1..]);
                return Task186DiagnosticLosslessControls.Run(new ProjectServicePaths(diagnosticOptions.ProjectRoot, diagnosticOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-animation-wiring-controls")
            {
                var animationControls = PocOptions.Parse(args[1..]);
                return Task186AnimationWiringControls.Run(new ProjectServicePaths(animationControls.ProjectRoot, animationControls.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-animation-base-query")
            {
                var animationBase = PocOptions.Parse(args[1..]);
                return Task186AnimationBaseSnapshotQuery.Run(new ProjectServicePaths(animationBase.ProjectRoot, animationBase.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-base-behavior-controls")
            {
                var behaviorOptions = PocOptions.Parse(args[1..]);
                return Task186BaseSnapshotContractTests.RunBehaviorControls(
                    new ProjectServicePaths(behaviorOptions.ProjectRoot, behaviorOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-base-snapshot")
                throw new InvalidOperationException("task186_draft_entry_retired_use_focused_groups");
            if (args.Length != 0 && args[0] == "focused-task186-draft-retirement")
            {
                var retirementOptions = PocOptions.Parse(args[1..]);
                return Task186BaseSnapshotContractTests.RunDraftRetirementControls(
                    new ProjectServicePaths(retirementOptions.ProjectRoot, retirementOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-base-lifecycle-controls")
            {
                var lifecycleOptions = PocOptions.Parse(args[1..]);
                return Task186BaseSnapshotContractTests.RunLifecycleControls(
                    new ProjectServicePaths(lifecycleOptions.ProjectRoot, lifecycleOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-base-descriptor-controls")
            {
                var descriptorOptions = PocOptions.Parse(args[1..]);
                return Task186BaseSnapshotContractTests.RunDescriptorControls(
                    new ProjectServicePaths(descriptorOptions.ProjectRoot, descriptorOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-base-identity-controls")
            {
                var identityOptions = PocOptions.Parse(args[1..]);
                return Task186BaseSnapshotContractTests.RunIdentityControls(
                    new ProjectServicePaths(identityOptions.ProjectRoot, identityOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-base-legacy-isolation")
            {
                var legacyOptions = PocOptions.Parse(args[1..]);
                return Task186BaseSnapshotContractTests.RunLegacyIsolationControls(
                    new ProjectServicePaths(legacyOptions.ProjectRoot, legacyOptions.RunId));
            }
            if (args.Length == 3 && args[0] == "task186-production-isolation-child")
                return Task186BaseSnapshotContractTests.ProductionIsolationChild(args[1], args[2]);
            if (args.Length != 0 && args[0] == "focused-task186-base-cancellation")
            {
                var cancellationOptions = PocOptions.Parse(args[1..]);
                return Task186BaseSnapshotContractTests.RunCancellationControl(
                    new ProjectServicePaths(cancellationOptions.ProjectRoot, cancellationOptions.RunId));
            }
            if (args.Length == 3 && args[0] == "task186-query-reopen-child")
                return Task186BaseSnapshotContractTests.QueryReopenChild(args[1], args[2]);
            if (args.Length != 0 && args[0] is "focused-task186-base-query-controls" or "focused-task186-base-query-remaining")
            {
                var queryOptions = PocOptions.Parse(args[1..]);
                return Task186BaseSnapshotContractTests.RunQueryControls(
                    new ProjectServicePaths(queryOptions.ProjectRoot, queryOptions.RunId),
                    remainingOnly: args[0] == "focused-task186-base-query-remaining");
            }
            if (args.Length == 3 && args[0] == "task184-material-supervise")
                return Task184SealedMaterialComparison.Supervise(args[1], args[2]);
            if (args.Length != 0 && args[0] == "focused-task184-material-real")
            {
                var materialOptions = PocOptions.Parse(args[1..]);
                return Task184SealedMaterialComparison.Run(new ProjectServicePaths(materialOptions.ProjectRoot, materialOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-material-base-query")
            {
                var materialBaseOptions = PocOptions.Parse(args[1..]);
                return Task186MaterialBaseSnapshotQuery.Run(new ProjectServicePaths(materialBaseOptions.ProjectRoot, materialBaseOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task186-material-identity-controls")
            {
                var materialIdentityOptions = PocOptions.Parse(args[1..]);
                return Task186MaterialIdentityControls.Run(new ProjectServicePaths(materialIdentityOptions.ProjectRoot, materialIdentityOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "focused-task184-material-controls")
            {
                var materialOptions = PocOptions.Parse(args[1..]);
                return Task184SealedMaterialComparison.Controls(new ProjectServicePaths(materialOptions.ProjectRoot, materialOptions.RunId));
            }
            if (args.Length != 0 && args[0] == "task182-control-child")
                return Task182HarnessContractTests.Child(args[1..]);
            if (args.Length != 0 && args[0] == "task182-supervise")
                return Task182ProcessControl.Supervise(args[1..]);
            if (args.Length != 0 && args[0] == "focused-paired-path-observation-ab")
            {
                var pairedOptions = PocOptions.Parse(args[1..]);
                var pairedPaths = new ProjectServicePaths(pairedOptions.ProjectRoot, pairedOptions.RunId);
                pairedPaths.AssertOwned(pairedPaths.RunRoot);
                Directory.CreateDirectory(pairedPaths.RunRoot);
                return PairedPathObservationScreening.Run(pairedPaths);
            }
            if (args.Length != 0 && args[0] == "focused-worker-input-preparation-attribution")
            {
                var preparationOptions = PocOptions.Parse(args[1..]);
                var preparationPaths = new ProjectServicePaths(preparationOptions.ProjectRoot, preparationOptions.RunId);
                preparationPaths.AssertOwned(preparationPaths.RunRoot);
                Directory.CreateDirectory(preparationPaths.RunRoot);
                return WorkerInputPreparationAttribution.Run(preparationPaths);
            }
            if (args.Length != 0 && args[0] == "inplace-result-storage-child")
                return InplaceResultStorage.Child(args[1..]);
            if (args.Length != 0 && args[0] == "focused-inplace-result-storage")
            {
                var inplaceOptions = PocOptions.Parse(args[1..]);
                var inplacePaths = new ProjectServicePaths(inplaceOptions.ProjectRoot, inplaceOptions.RunId);
                inplacePaths.AssertOwned(inplacePaths.RunRoot);
                Directory.CreateDirectory(inplacePaths.RunRoot);
                return InplaceResultStorage.Run(inplacePaths);
            }
            if (args.Length != 0 && args[0] == "focused-source-identity-parser-mode")
            {
                var indexOptions = PocOptions.Parse(args[1..]);
                var indexPaths = new ProjectServicePaths(indexOptions.ProjectRoot, indexOptions.RunId);
                indexPaths.AssertOwned(indexPaths.RunRoot);
                Directory.CreateDirectory(indexPaths.RunRoot);
                return SourceIdentityParserModeIndex.Run(indexPaths);
            }
            if (args.Length != 0 && args[0] == "preparation-parser-overlap-child")
                return PreparationParserOverlap.Child(args[1..]);
            if (args.Length != 0 && args[0] == "focused-preparation-parser-overlap")
            {
                var overlapOptions = PocOptions.Parse(args[1..]);
                var overlapPaths = new ProjectServicePaths(overlapOptions.ProjectRoot, overlapOptions.RunId);
                overlapPaths.AssertOwned(overlapPaths.RunRoot);
                Directory.CreateDirectory(overlapPaths.RunRoot);
                return PreparationParserOverlap.Run(overlapPaths);
            }
            if (args.Length != 0 && args[0] == "focused-yaml-event-boundary")
            {
                var boundaryOptions = PocOptions.Parse(args[1..]);
                var boundaryPaths = new ProjectServicePaths(boundaryOptions.ProjectRoot, boundaryOptions.RunId);
                boundaryPaths.AssertOwned(boundaryPaths.RunRoot);
                Directory.CreateDirectory(boundaryPaths.RunRoot);
                return YamlEventBoundaryContractTests.Run(boundaryPaths);
            }
            if (args.Length != 0 && args[0] == "yaml-cost-child") return YamlParserCostDiagnostic.Child(args[1], args[2]);
            if (args.Length != 0 && args[0] == "yaml-cost-capability") return YamlParserCostDiagnostic.Capability(args[1]);
            if (args.Length != 0 && args[0] == "yaml-cost-final") return YamlParserCostDiagnostic.Final(args[1], args[2]);
            if (args.Length != 0 && args[0] == "focused-yaml-parser-cost")
            {
                var costOptions = PocOptions.Parse(args[1..]);
                var costPaths = new ProjectServicePaths(costOptions.ProjectRoot, costOptions.RunId);
                costPaths.AssertOwned(costPaths.RunRoot); Directory.CreateDirectory(costPaths.RunRoot);
                return YamlParserCostDiagnostic.Generated(costPaths);
            }
            if (args.Length != 0 && args[0] == "animation-sample-real")
                return AnimationSampleDiagnostic.RealAttempt(args[1], args[2]);
            if (args.Length != 0 && args[0] == "focused-animation-sample-diagnostic")
            {
                var sampleOptions = PocOptions.Parse(args[1..]);
                var samplePaths = new ProjectServicePaths(sampleOptions.ProjectRoot, sampleOptions.RunId);
                samplePaths.AssertOwned(samplePaths.RunRoot); Directory.CreateDirectory(samplePaths.RunRoot);
                return AnimationSampleDiagnostic.GeneratedControls(samplePaths);
            }
            if (args.Length != 0 && args[0] == "focused-animation-subtree-policy")
            {
                var animationOptions = PocOptions.Parse(args[1..]);
                var animationPaths = new ProjectServicePaths(animationOptions.ProjectRoot, animationOptions.RunId);
                animationPaths.AssertOwned(animationPaths.RunRoot);
                Directory.CreateDirectory(animationPaths.RunRoot);
                return AnimationSubtreePolicyContractTests.Run(animationPaths);
            }
            if (args.Length != 0 && args[0] == "focused-yaml-parser-modes")
            {
                var modeOptions = PocOptions.Parse(args[1..]);
                var modePaths = new ProjectServicePaths(modeOptions.ProjectRoot, modeOptions.RunId);
                modePaths.AssertOwned(modePaths.RunRoot);
                Directory.CreateDirectory(modePaths.RunRoot);
                return YamlParserModesContractTests.Run(modePaths);
            }
            if (args.Length != 0 && args[0] == "focused-compact-parser-poc")
            {
                var compactOptions = PocOptions.Parse(args[1..]);
                var compactPaths = new ProjectServicePaths(compactOptions.ProjectRoot, compactOptions.RunId);
                compactPaths.AssertOwned(compactPaths.RunRoot);
                Directory.CreateDirectory(compactPaths.RunRoot);
                return CompactParserPoc.Run(compactPaths);
            }
            if (args.Length != 0 && args[0] == "focused-yaml-resource-profiles")
            {
                var profileOptions = PocOptions.Parse(args[1..]);
                var profilePaths = new ProjectServicePaths(profileOptions.ProjectRoot, profileOptions.RunId);
                profilePaths.AssertOwned(profilePaths.RunRoot);
                Directory.CreateDirectory(profilePaths.RunRoot);
                return YamlResourceProfilesContractTests.Run(profilePaths);
            }
            if (args.Length != 0 && args[0] == "focused-resource-strategy-registry")
            {
                var strategyOptions = PocOptions.Parse(args[1..]);
                var strategyPaths = new ProjectServicePaths(strategyOptions.ProjectRoot, strategyOptions.RunId);
                strategyPaths.AssertOwned(strategyPaths.RunRoot);
                Directory.CreateDirectory(strategyPaths.RunRoot);
                return ResourceStrategyRegistryContractTests.Run(strategyPaths);
            }
            if (args.Length != 0 && args[0] == "focused-provider-base-result-adapter")
            {
                var adapterOptions = PocOptions.Parse(args[1..]);
                var adapterPaths = new ProjectServicePaths(adapterOptions.ProjectRoot, adapterOptions.RunId);
                adapterPaths.AssertOwned(adapterPaths.RunRoot);
                Directory.CreateDirectory(adapterPaths.RunRoot);
                return ProviderBaseResultAdapterContractTests.Run(adapterPaths);
            }
            if (args.Length != 0 && args[0] == "focused-animation-shell")
            {
                var semanticOptions = PocOptions.Parse(args[1..]);
                var semanticPaths = new ProjectServicePaths(semanticOptions.ProjectRoot, semanticOptions.RunId);
                semanticPaths.AssertOwned(semanticPaths.RunRoot);
                Directory.CreateDirectory(semanticPaths.RunRoot);
                return AnimationShellContractTests.Run(semanticPaths);
            }
            if (args.Length != 0 && args[0] == "focused-task182-real-sample")
            {
                var taskOptions = PocOptions.Parse(args[1..]);
                var taskPaths = new ProjectServicePaths(taskOptions.ProjectRoot, taskOptions.RunId);
                taskPaths.AssertOwned(taskPaths.RunRoot);
                Directory.CreateDirectory(taskPaths.RunRoot);
                return Task182SealedAnimationComparison.Run(taskPaths);
            }
            if (args.Length != 0 && args[0] == "focused-task185-real-sample")
            {
                var taskOptions = PocOptions.Parse(args[1..]);
                var taskPaths = new ProjectServicePaths(taskOptions.ProjectRoot, taskOptions.RunId);
                taskPaths.AssertOwned(taskPaths.RunRoot);
                Directory.CreateDirectory(taskPaths.RunRoot);
                return Task185SealedAnimationComparison.Run(taskPaths);
            }
            if (args.Length != 0 && args[0] == "focused-task182-harness-controls")
            {
                var controlOptions = PocOptions.Parse(args[1..]);
                var controlPaths = new ProjectServicePaths(controlOptions.ProjectRoot, controlOptions.RunId);
                controlPaths.AssertOwned(controlPaths.RunRoot);
                Directory.CreateDirectory(controlPaths.RunRoot);
                return Task182HarnessContractTests.Run(controlPaths);
            }
            if (args.Length != 0 && args[0] == "focused-resource-semantic-boundary")
            {
                var semanticOptions = PocOptions.Parse(args[1..]);
                var semanticPaths = new ProjectServicePaths(semanticOptions.ProjectRoot, semanticOptions.RunId);
                semanticPaths.AssertOwned(semanticPaths.RunRoot);
                Directory.CreateDirectory(semanticPaths.RunRoot);
                return ResourceSemanticBoundaryContractTests.Run(semanticPaths);
            }
            if (args.Length != 0 && args[0] == "focused-task186-base-publisher-faults")
            {
                var publisherOptions = PocOptions.Parse(args[1..]);
                var publisherPaths = new ProjectServicePaths(publisherOptions.ProjectRoot, publisherOptions.RunId);
                publisherPaths.AssertOwned(publisherPaths.RunRoot);
                Directory.CreateDirectory(publisherPaths.RunRoot);
                return Task186BaseSnapshotContractTests.RunPublisherFaults(publisherPaths);
            }
            if (args.Length != 0 && args[0] == "focused-task186-base-hash-controls")
            {
                var hashOptions = PocOptions.Parse(args[1..]);
                var hashPaths = new ProjectServicePaths(hashOptions.ProjectRoot, hashOptions.RunId);
                hashPaths.AssertOwned(hashPaths.RunRoot);
                Directory.CreateDirectory(hashPaths.RunRoot);
                return Task186BaseSnapshotContractTests.RunHashControls(hashPaths);
            }
            if (args.Length != 0 && args[0] == "focused-manifest-preparation-concurrency")
            {
                var preparationOptions = PocOptions.Parse(args[1..]);
                var preparationPaths = new ProjectServicePaths(preparationOptions.ProjectRoot, preparationOptions.RunId);
                preparationPaths.AssertOwned(preparationPaths.RunRoot);
                Directory.CreateDirectory(preparationPaths.RunRoot);
                return ManifestPreparationConcurrencyContractTests.Run(preparationPaths);
            }
            if (args.Length != 0 && args[0] == "focused-startup-prefix-diagnostics")
            {
                var startupOptions = PocOptions.Parse(args[1..]);
                var startupPaths = new ProjectServicePaths(startupOptions.ProjectRoot, startupOptions.RunId);
                startupPaths.AssertOwned(startupPaths.RunRoot);
                Directory.CreateDirectory(startupPaths.RunRoot);
                return StartupPrefixDiagnosticsContractTests.Run(startupPaths);
            }
            if (args.Length != 0 && args[0] == "focused-candidate-write-cost")
            {
                var writeCostOptions = PocOptions.Parse(args[1..]);
                var writeCostPaths = new ProjectServicePaths(writeCostOptions.ProjectRoot, writeCostOptions.RunId);
                writeCostPaths.AssertOwned(writeCostPaths.RunRoot);
                Directory.CreateDirectory(writeCostPaths.RunRoot);
                return CandidateWriteCostContractTests.Run(writeCostPaths, writeCostOptions.RunId);
            }
#endif
            if (args.Length != 0 && string.Equals(
                    args[0],
                    ProjectionRouteEvidencePlanningCommand.Command,
                    StringComparison.Ordinal))
            {
                return ProjectionRouteEvidencePlanningCommand.Run(args[1..]);
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    ProjectionRouteEvidenceMaterializationCommand.Command,
                    StringComparison.Ordinal))
            {
                return ProjectionRouteEvidenceMaterializationCommand.Run(args[1..]);
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    RebuildProjectionExecutionCommand.Command,
                    StringComparison.Ordinal))
            {
                return RebuildProjectionExecutionCommand.Run(args[1..]);
            }

            if (args.Length != 0 &&
                RepresentativeProjectCommandDispatcher.IsSupportedCommand(args[0]))
            {
                return RepresentativeProjectCommandDispatcher.Run(args[0], args[1..]);
            }

            if (args.Length != 0 && string.Equals(args[0], "service", StringComparison.Ordinal))
            {
                return ProjectServiceRuntime.RunServiceAsync(args[1..])
                    .GetAwaiter()
                    .GetResult();
            }

            if (args.Length != 0 && string.Equals(args[0], "worker", StringComparison.Ordinal))
            {
                var worker = WorkerOptions.Parse(args[1..]);
                return ProjectServiceRuntime.RunWorkerAsync(
                        worker.ProjectRoot,
                        worker.RequestPath,
                        worker.Production,
                        worker.RunId)
                    .GetAwaiter()
                    .GetResult();
            }

            if (args.Length != 0 && string.Equals(args[0], "fast-worker", StringComparison.Ordinal))
            {
                var worker = FastWorkerOptions.Parse(args[1..]);
                return ProjectServiceRuntime.RunFastWorkerAsync(
                        worker.ProjectRoot,
                        worker.HandoffPath,
                        worker.Production,
                        worker.RunId)
                    .GetAwaiter()
                    .GetResult();
            }

            if (args.Length != 0 && string.Equals(args[0], "focused-lifecycle", StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = ExternalControlContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused lifecycle fixtures: {fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-worker-terminal-convergence",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = ExternalControlContractTests.RunWorkerTerminalConvergenceFocused(
                    focusedPaths);
                Console.WriteLine(
                    $"Focused Worker terminal convergence fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(args[0], "focused-host", StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = ProductionHostContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused host fixtures: {fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(args[0], "focused-timing", StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = IndexJobPhaseTimingContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused timing fixtures: {fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

#if RESDB_PROVIDER_VALIDATION_HARNESS
            if (args.Length != 0 && args[0] == "yaml-cost-child") return YamlParserCostDiagnostic.Child(args[1], args[2]);
            if (args.Length != 0 && args[0] == "yaml-cost-capability") return YamlParserCostDiagnostic.Capability(args[1]);
            if (args.Length != 0 && args[0] == "yaml-cost-final") return YamlParserCostDiagnostic.Final(args[1], args[2]);
            if (args.Length != 0 && args[0] == "focused-yaml-parser-cost")
            {
                var costOptions = PocOptions.Parse(args[1..]);
                var costPaths = new ProjectServicePaths(costOptions.ProjectRoot, costOptions.RunId);
                costPaths.AssertOwned(costPaths.RunRoot); Directory.CreateDirectory(costPaths.RunRoot);
                return YamlParserCostDiagnostic.Generated(costPaths);
            }

            if (args.Length != 0 && args[0] is "focused-provider-combined-cost" or "provider-combined-child")
            {
                var combinedOptions = PocOptions.Parse(args[1..]);
                var combinedPaths = new ProjectServicePaths(combinedOptions.ProjectRoot, combinedOptions.RunId);
                combinedPaths.AssertOwned(combinedPaths.RunRoot);
                Directory.CreateDirectory(combinedPaths.RunRoot);
                return ProviderCombinedCostContractTests.Run(combinedPaths,
                    args[0] == "provider-combined-child"
                        ? "child"
                        : (Environment.GetEnvironmentVariable("RESDB_COMBINED_OPERATION") ?? "evaluate"));
            }

            if (args.Length != 0 && args[0] == "focused-validation-frame-reuse")
            {
                var frameReuseOptions = PocOptions.Parse(args[1..]);
                var frameReusePaths = new ProjectServicePaths(frameReuseOptions.ProjectRoot, frameReuseOptions.RunId);
                frameReusePaths.AssertOwned(frameReusePaths.RunRoot); Directory.CreateDirectory(frameReusePaths.RunRoot);
                return ValidationFrameReuseScreening.Run(frameReusePaths);
            }
            if (args.Length != 0 && args[0] == "focused-provider-container-reuse")
            {
                var temporaryOptions = PocOptions.Parse(args[1..]);
                var temporaryPaths = new ProjectServicePaths(temporaryOptions.ProjectRoot, temporaryOptions.RunId);
                temporaryPaths.AssertOwned(temporaryPaths.RunRoot);
                Directory.CreateDirectory(temporaryPaths.RunRoot);
                return ProviderContainerReuseContractTests.Run(temporaryPaths);
            }

            if (args.Length != 0 && args[0] == "focused-provider-temporary-state")
            {
                var temporaryOptions = PocOptions.Parse(args[1..]);
                var temporaryPaths = new ProjectServicePaths(temporaryOptions.ProjectRoot, temporaryOptions.RunId);
                temporaryPaths.AssertOwned(temporaryPaths.RunRoot);
                Directory.CreateDirectory(temporaryPaths.RunRoot);
                return ProviderTemporaryStateContractTests.Run(temporaryPaths);
            }

            if (args.Length != 0 && args[0] == "focused-provider-fact-sizing")
            {
                var sizingOptions = PocOptions.Parse(args[1..]);
                var sizingPaths = new ProjectServicePaths(sizingOptions.ProjectRoot, sizingOptions.RunId);
                sizingPaths.AssertOwned(sizingPaths.RunRoot);
                Directory.CreateDirectory(sizingPaths.RunRoot);
                return ProviderFactSizingContractTests.Run(sizingPaths);
            }

            if (args.Length != 0 && args[0] == "focused-provider-cost-ownership")
            {
                var ownershipOptions = PocOptions.Parse(args[1..]);
                var ownershipPaths = new ProjectServicePaths(ownershipOptions.ProjectRoot, ownershipOptions.RunId);
                ownershipPaths.AssertOwned(ownershipPaths.RunRoot);
                Directory.CreateDirectory(ownershipPaths.RunRoot);
                return ProviderCostOwnershipContractTests.Run(ownershipPaths);
            }

            if (args.Length != 0 && args[0] is "focused-provider-cost-attribution" or "provider-cost-child")
            {
                var costOptions = PocOptions.Parse(args[1..]);
                var costPaths = new ProjectServicePaths(costOptions.ProjectRoot, costOptions.RunId);
                costPaths.AssertOwned(costPaths.RunRoot);
                Directory.CreateDirectory(costPaths.RunRoot);
                return args[0] == "provider-cost-child"
                    ? ProviderCostAttributionContractTests.RunChild(costPaths)
                    : ProviderCostAttributionContractTests.Run(costPaths);
            }

            if (args.Length != 0 && args[0] is "focused-provider-scaling-diagnostic" or "provider-scaling-child")
            {
                var scalingOptions = PocOptions.Parse(args[1..]);
                var scalingPaths = new ProjectServicePaths(scalingOptions.ProjectRoot, scalingOptions.RunId);
                scalingPaths.AssertOwned(scalingPaths.RunRoot);
                Directory.CreateDirectory(scalingPaths.RunRoot);
                return args[0] == "provider-scaling-child"
                    ? ProviderScalingDiagnosticContractTests.RunChild(scalingPaths)
                    : ProviderScalingDiagnosticContractTests.Run(scalingPaths);
            }

            if (args.Length != 0 && args[0] == "focused-ordinary-route-concurrency")
            {
                var concurrencyOptions = PocOptions.Parse(args[1..]);
                var concurrencyPaths = new ProjectServicePaths(concurrencyOptions.ProjectRoot, concurrencyOptions.RunId);
                concurrencyPaths.AssertOwned(concurrencyPaths.RunRoot);
                Directory.CreateDirectory(concurrencyPaths.RunRoot);
                return OrdinaryRouteConcurrencyContractTests.Run(concurrencyPaths);
            }

            if (args.Length != 0 && args[0] == "focused-preparation-attribution")
            {
                var attributionOptions = PocOptions.Parse(args[1..]);
                var attributionPaths = new ProjectServicePaths(attributionOptions.ProjectRoot, attributionOptions.RunId);
                attributionPaths.AssertOwned(attributionPaths.RunRoot);
                Directory.CreateDirectory(attributionPaths.RunRoot);
                return PreparationAttributionContractTests.Run(attributionPaths);
            }

            if (args.Length != 0 && args[0] == "focused-parse-preparation-cost")
            {
                var costOptions = PocOptions.Parse(args[1..]);
                var costPaths = new ProjectServicePaths(costOptions.ProjectRoot, costOptions.RunId);
                costPaths.AssertOwned(costPaths.RunRoot);
                Directory.CreateDirectory(costPaths.RunRoot);
                return ParsePreparationCostContractTests.Run(costPaths);
            }

            if (args.Length != 0 && args[0] == "focused-inspection-cost-attribution")
            {
                var inspectionOptions = PocOptions.Parse(args[1..]);
                var inspectionPaths = new ProjectServicePaths(inspectionOptions.ProjectRoot, inspectionOptions.RunId);
                inspectionPaths.AssertOwned(inspectionPaths.RunRoot);
                Directory.CreateDirectory(inspectionPaths.RunRoot);
                return InspectionCostAttributionContractTests.Run(inspectionPaths);
            }

            if (args.Length != 0 && args[0] == "focused-hash-validation-publisher-attribution")
            {
                var attributionOptions = PocOptions.Parse(args[1..]);
                var attributionPaths = new ProjectServicePaths(attributionOptions.ProjectRoot, attributionOptions.RunId);
                attributionPaths.AssertOwned(attributionPaths.RunRoot);
                Directory.CreateDirectory(attributionPaths.RunRoot);
                return HashValidationPublisherAttributionContractTests.Run(attributionPaths);
            }

            if (args.Length != 0 && args[0] == "focused-summary-critical-path-reassessment")
            {
                var criticalPathOptions = PocOptions.Parse(args[1..]);
                var criticalPathPaths = new ProjectServicePaths(criticalPathOptions.ProjectRoot, criticalPathOptions.RunId);
                criticalPathPaths.AssertOwned(criticalPathPaths.RunRoot);
                Directory.CreateDirectory(criticalPathPaths.RunRoot);
                return SummaryCriticalPathReassessmentContractTests.Run(criticalPathPaths);
            }

            if (args.Length != 0 && args[0] == "focused-direct-candidate-summary")
            {
                var directOptions = PocOptions.Parse(args[1..]);
                var directPaths = new ProjectServicePaths(directOptions.ProjectRoot, directOptions.RunId);
                directPaths.AssertOwned(directPaths.RunRoot);
                Directory.CreateDirectory(directPaths.RunRoot);
                return DirectCandidateSummaryContractTests.Run(directPaths);
            }

            if (args.Length != 0 && args[0] == "focused-summary-degradation-projection")
            {
                var projectionOptions = PocOptions.Parse(args[1..]);
                var projectionPaths = new ProjectServicePaths(projectionOptions.ProjectRoot, projectionOptions.RunId);
                projectionPaths.AssertOwned(projectionPaths.RunRoot);
                Directory.CreateDirectory(projectionPaths.RunRoot);
                return SummaryDegradationProjectionContractTests.Run(projectionPaths);
            }

            if (args.Length != 0 && args[0] == "focused-preparation-writer")
            {
                var preparationOptions = PocOptions.Parse(args[1..]);
                var preparationPaths = new ProjectServicePaths(preparationOptions.ProjectRoot, preparationOptions.RunId);
                preparationPaths.AssertOwned(preparationPaths.RunRoot);
                Directory.CreateDirectory(preparationPaths.RunRoot);
                return PreparationWriterContractTests.Run(preparationPaths);
            }

            if (args.Length != 0 && args[0] == "focused-preparation-writer-matrix")
            {
                var writerOptions = PocOptions.Parse(args[1..]);
                var writerPaths = new ProjectServicePaths(writerOptions.ProjectRoot, writerOptions.RunId);
                writerPaths.AssertOwned(writerPaths.RunRoot);
                Directory.CreateDirectory(writerPaths.RunRoot);
                var writerResults = PreparationWriterWriterContractTests.RunFocused(writerPaths);
                return writerResults.Count == PreparationWriterWriterContractTests.ExpectedPrimaryCount && writerResults.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && args[0] == "focused-yaml-event-paths")
            {
                var eventPathsOptions = PocOptions.Parse(args[1..]);
                var eventPathsPaths = new ProjectServicePaths(eventPathsOptions.ProjectRoot, eventPathsOptions.RunId);
                eventPathsPaths.AssertOwned(eventPathsPaths.RunRoot);
                Directory.CreateDirectory(eventPathsPaths.RunRoot);
                return YamlEventPathsContractTests.Run(eventPathsPaths);
            }

            if (args.Length != 0 && args[0] == "focused-yaml-fact-v4-repair")
            {
                var repairOptions = PocOptions.Parse(args[1..]);
                var repairPaths = new ProjectServicePaths(repairOptions.ProjectRoot, repairOptions.RunId);
                repairPaths.AssertOwned(repairPaths.RunRoot);
                Directory.CreateDirectory(repairPaths.RunRoot);
                var repairFixtures = IndexWorkerContractTests
                    .RunOrdinaryYamlSingleStreamRepairFocused(repairPaths);
                Console.WriteLine($"Focused V4 repair fixtures: {repairFixtures.Count(value => value.Passed)}/{repairFixtures.Count}");
                foreach (var fixture in repairFixtures)
                {
                    Console.WriteLine($"{fixture.Name}: {(fixture.Passed ? "PASS" : "FAIL")}");
                    if (!fixture.Passed)
                    {
                        Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                    }
                }
                return repairFixtures.Count == 3 && repairFixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && args[0] == "focused-yaml-fact-lifecycle")
            {
                var yamlLifecycleOptions = PocOptions.Parse(args[1..]);
                var yamlLifecyclePaths = new ProjectServicePaths(yamlLifecycleOptions.ProjectRoot, yamlLifecycleOptions.RunId);
                yamlLifecyclePaths.AssertOwned(yamlLifecyclePaths.RunRoot);
                Directory.CreateDirectory(yamlLifecyclePaths.RunRoot);
                return YamlFactLifecycleContractTests.Run(yamlLifecyclePaths);
            }

            if (args.Length != 0 && args[0] == "focused-manifest-observation-reuse")
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(focusedOptions.ProjectRoot, focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var adjacent = ManifestPreparationCostContractTests.RunFocused(focusedPaths);
                Console.WriteLine($"Focused manifest observation reuse adjacent fixtures: {adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (adjacent.Count != ManifestPreparationCostContractTests.ExpectedFixtureCount || adjacent.Any(value => !value.Passed)) return 1;
                var primary = ManifestObservationReuseContractTests.RunFocused(focusedPaths);
                Console.WriteLine($"Focused manifest observation reuse primary fixtures: {primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                return primary.Count == ManifestObservationReuseContractTests.ExpectedFixtureCount && primary.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && args[0] == "focused-manifest-preparation-cost")
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(focusedOptions.ProjectRoot, focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = ManifestPreparationCostContractTests.RunFocused(focusedPaths);
                Console.WriteLine($"Focused manifest preparation cost primary fixtures: {primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (primary.Count != ManifestPreparationCostContractTests.ExpectedFixtureCount || primary.Any(value => !value.Passed)) return 1;
                var adjacent = CandidateCostDiagnosticsContractTests.RunFocused(focusedPaths, stopOnFirstFailure: true);
                Console.WriteLine($"Focused manifest preparation cost adjacent fixtures: {adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                return adjacent.Count == 11 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && args[0] == "focused-candidate-phase-attribution")
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(focusedOptions.ProjectRoot, focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = CandidatePhaseAttributionContractTests.RunFocused(focusedPaths);
                Console.WriteLine($"Focused candidate phase attribution primary fixtures: {primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (primary.Count != 6 || primary.Any(value => !value.Passed)) return 1;
                var adjacent = CandidateCostDiagnosticsContractTests.RunFocused(focusedPaths, stopOnFirstFailure: true);
                Console.WriteLine($"Focused candidate phase attribution adjacent fixtures: {adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (CandidateCostDiagnosticsContractTests.LastOverheadEvidence is { } overhead)
                    Console.WriteLine($"Candidate phase generated overhead: enabled_us={overhead.EnabledElapsedMicroseconds};disabled_us={overhead.DisabledElapsedMicroseconds};enabled_current_thread_allocated_bytes={overhead.EnabledCurrentThreadAllocatedBytes};disabled_current_thread_allocated_bytes={overhead.DisabledCurrentThreadAllocatedBytes};uncertainty={overhead.Uncertainty};hard_gate=false");
                return adjacent.Count == 11 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-candidate-cost-diagnostics",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = CandidateCostDiagnosticsContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused candidate cost diagnostics fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                if (CandidateCostDiagnosticsContractTests.LastOverheadEvidence is { } overhead)
                {
                    Console.WriteLine(
                        "Candidate cost generated overhead: " +
                        $"enabled_us={overhead.EnabledElapsedMicroseconds};" +
                        $"disabled_us={overhead.DisabledElapsedMicroseconds};" +
                        $"elapsed_ratio={overhead.ElapsedRatio.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"enabled_current_thread_allocated_bytes={overhead.EnabledCurrentThreadAllocatedBytes};" +
                        $"disabled_current_thread_allocated_bytes={overhead.DisabledCurrentThreadAllocatedBytes};" +
                        $"allocation_ratio={overhead.AllocationRatio.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"uncertainty={overhead.Uncertainty};advisory_target=approximately_1_percent;hard_gate=false");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-yaml-resource-cost",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = AggregatorProducerBatchContractTests
                    .RunYamlResourceCostComparisonFocused(
                        focusedPaths,
                        focusedOptions.RunId);
                Console.WriteLine(
                    $"Focused YAML resource-cost primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                if (!primary.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = CandidateCostDiagnosticsContractTests.RunFocused(
                    focusedPaths,
                    stopOnFirstFailure: true);
                Console.WriteLine(
                    $"Focused YAML resource-cost adjacent fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return adjacent.Count == 11 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-aggregator-batch-window",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = AggregatorBatchWindowContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Aggregator batch-window primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (AggregatorBatchWindowContractTests.LastEvidence is { } evidence)
                {
                    foreach (var sample in evidence.Samples)
                    {
                        var batches = sample.Batches;
                        var operations = batches.OperationCountBuckets;
                        var bytes = batches.DeclaredWorkByteBuckets;
                        Console.WriteLine(
                            $"Aggregator batch-window sample: label={sample.Label};" +
                            $"fill_window_ms={sample.FillWindowMilliseconds};" +
                            $"logical_content_sha256={sample.LogicalContentSha256};" +
                            $"assets={sample.AssetCount};edges={sample.EdgeCount};" +
                            $"identity_routes={sample.IdentityRouteCount};" +
                            $"ordinary_routes={sample.OrdinaryRouteCount};" +
                            $"candidate_build_inclusive_us={sample.CandidateBuildInclusiveMicroseconds};" +
                            $"end_to_end_inclusive_us={sample.EndToEndInclusiveMicroseconds};" +
                            $"provider_execution_inclusive_us={sample.ProviderExecutionInclusiveMicroseconds};" +
                            $"provider_bridge_publication_inclusive_us={sample.ProviderBridgePublicationInclusiveMicroseconds};" +
                            $"queue_wait_count={sample.BackpressureWaitCount};" +
                            $"queue_wait_inclusive_us={sample.BackpressureWaitInclusiveMicroseconds};" +
                            $"writer_drain_wait_count={sample.DrainWaitCount};" +
                            $"writer_drain_wait_inclusive_us={sample.DrainWaitInclusiveMicroseconds};" +
                            $"collection_wait_count={batches.CollectionWaitCount};" +
                            $"collection_wait_inclusive_us={batches.CollectionWaitInclusiveMicroseconds};" +
                            $"writer_inclusive_us={sample.WriterInclusiveMicroseconds};" +
                            $"transactions={sample.TransactionCount};" +
                            $"transaction_inclusive_us={sample.TransactionInclusiveMicroseconds};" +
                            $"commits={sample.CommitCount};" +
                            $"commit_inclusive_us={sample.CommitInclusiveMicroseconds};" +
                            $"batch_count={batches.CommittedBatchCount};" +
                            $"ops_sum={batches.OperationCountSum};" +
                            $"ops_min={batches.OperationCountMinimum};" +
                            $"ops_max={batches.OperationCountMaximum};" +
                            $"ops_buckets_inclusive=1:{operations.One},2-4:{operations.TwoToFour},5-8:{operations.FiveToEight},9-16:{operations.NineToSixteen},17-32:{operations.SeventeenToThirtyTwo},33-64:{operations.ThirtyThreeToSixtyFour};" +
                            $"declared_bytes_sum={batches.DeclaredWorkBytesSum};" +
                            $"declared_bytes_min={batches.DeclaredWorkBytesMinimum};" +
                            $"declared_bytes_max={batches.DeclaredWorkBytesMaximum};" +
                            $"byte_buckets_inclusive=0:{bytes.Zero},1-4096:{bytes.OneToFourKiB},4097-65536:{bytes.OverFourKiBToSixtyFourKiB},65537-1048576:{bytes.OverSixtyFourKiBToOneMiB},1048577-4194304:{bytes.OverOneMiBToFourMiB}");
                    }
                    Console.WriteLine("Aggregator batch-window order bias: " +
                        evidence.OrderBiasDisclosure);
                    Console.WriteLine("Aggregator batch-window conclusion: " +
                        evidence.PerformanceConclusion);
                }
                if (primary.Count !=
                        AggregatorBatchWindowContractTests.ExpectedPrimaryFixtureCount ||
                    !primary.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = CandidateCostDiagnosticsContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Candidate-cost nearest regression fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return adjacent.Count == 11 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-aggregator-producer-batching",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = AggregatorProducerBatchContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Aggregator producer-batch primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (AggregatorProducerBatchContractTests.LastEvidence is { } evidence)
                {
                    foreach (var sample in evidence.Samples)
                    {
                        var batches = sample.Batches;
                        var producer = sample.Producer;
                        var resources = sample.Resources;
                        Console.WriteLine(
                            $"Aggregator producer-batch sample: label={sample.Label};" +
                            $"grouped={sample.Grouped};" +
                            $"logical_content_sha256={sample.LogicalContentSha256};" +
                            $"assets={sample.AssetCount};edges={sample.EdgeCount};" +
                            $"identity_routes={sample.IdentityRouteCount};" +
                            $"ordinary_routes={sample.OrdinaryRouteCount};" +
                            $"candidate_build_inclusive_us={sample.CandidateBuildInclusiveMicroseconds};" +
                            $"end_to_end_inclusive_us={sample.EndToEndInclusiveMicroseconds};" +
                            $"provider_execution_inclusive_us={sample.ProviderExecutionInclusiveMicroseconds};" +
                            $"provider_bridge_publication_inclusive_us={sample.ProviderBridgePublicationInclusiveMicroseconds};" +
                            $"producer_queue_wait_count={sample.BackpressureWaitCount};" +
                            $"producer_queue_wait_inclusive_us={sample.BackpressureWaitInclusiveMicroseconds};" +
                            $"writer_drain_wait_count={sample.DrainWaitCount};" +
                            $"writer_drain_wait_inclusive_us={sample.DrainWaitInclusiveMicroseconds};" +
                            $"writer_collection_wait_count={batches.CollectionWaitCount};" +
                            $"writer_collection_wait_inclusive_us={batches.CollectionWaitInclusiveMicroseconds};" +
                            $"writer_inclusive_us={sample.WriterInclusiveMicroseconds};" +
                            $"transactions={sample.TransactionCount};" +
                            $"transaction_inclusive_us={sample.TransactionInclusiveMicroseconds};" +
                            $"commits={sample.CommitCount};" +
                            $"commit_inclusive_us={sample.CommitInclusiveMicroseconds};" +
                            $"batch_count={batches.CommittedBatchCount};" +
                            $"ops_sum={batches.OperationCountSum};" +
                            $"ops_min={batches.OperationCountMinimum};" +
                            $"ops_max={batches.OperationCountMaximum};" +
                            $"declared_bytes_sum={batches.DeclaredWorkBytesSum};" +
                            $"declared_bytes_min={batches.DeclaredWorkBytesMinimum};" +
                            $"declared_bytes_max={batches.DeclaredWorkBytesMaximum};" +
                            $"producer_batch_count={producer.PublishedBatchCount};" +
                            $"producer_message_count={producer.PublishedLogicalMessageCount};" +
                            $"producer_buffer_peak_messages={producer.PeakBufferedLogicalMessageCount};" +
                            $"producer_buffer_peak_declared_bytes={producer.PeakBufferedDeclaredWorkBytes};" +
                            $"queue_peak_messages={producer.QueueHighWaterLogicalMessages};" +
                            $"queue_peak_declared_bytes={producer.QueueHighWaterDeclaredWorkBytes};" +
                            $"inflight_peak_messages={producer.InFlightHighWaterLogicalMessages};" +
                            $"inflight_peak_declared_bytes={producer.InFlightHighWaterDeclaredWorkBytes};" +
                            $"aggregator_elapsed_us={resources.ElapsedMicroseconds};" +
                            $"aggregator_cpu_us={resources.CpuMicroseconds};" +
                            $"managed_allocated_bytes={resources.ManagedAllocatedBytes};" +
                            $"working_set_before_bytes={resources.WorkingSetBeforeBytes};" +
                            $"process_peak_working_set_bytes={resources.ProcessPeakWorkingSetBytes};" +
                            $"working_set_after_bytes={resources.WorkingSetAfterBytes};" +
                            $"private_before_bytes={resources.PrivateBytesBefore};" +
                            $"observed_peak_private_bytes={resources.ObservedPeakPrivateBytes};" +
                            $"private_after_bytes={resources.PrivateBytesAfter};" +
                            $"gen0={resources.Gen0Collections};gen1={resources.Gen1Collections};" +
                            $"gen2={resources.Gen2Collections}");
                    }
                    Console.WriteLine(
                        "Aggregator producer-batch comparison: " +
                        $"commit_improvement_percent={evidence.CommitImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"candidate_improvement_percent={evidence.CandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"pair1_candidate_improvement_percent={evidence.PairOneCandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"pair2_candidate_improvement_percent={evidence.PairTwoCandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}");
                    Console.WriteLine("Aggregator producer-batch limitations: " +
                        evidence.MeasurementLimitations);
                    Console.WriteLine("Aggregator producer-batch recommendation: " +
                        evidence.AdoptionRecommendation);
                }
                if (primary.Count !=
                        AggregatorProducerBatchContractTests.ExpectedPrimaryFixtureCount ||
                    !primary.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = CandidateCostDiagnosticsContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Candidate-cost nearest regression fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return adjacent.Count == 11 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-aggregator-timeout-diagnostics",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = AggregatorTimeoutDiagnosticsContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Aggregator timeout diagnostics fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (AggregatorTimeoutDiagnosticsContractTests.LastEvidence is { } evidence)
                {
                    Console.WriteLine(
                        "Aggregator timeout diagnostics evidence: " +
                        $"sample={evidence.LastDurableSample};phase={evidence.LastDurablePhase};" +
                        $"status={evidence.TerminalStatus};reason={evidence.TerminalReason};" +
                        $"milestones={evidence.MilestoneCount};wait_attribution={evidence.WaitAttribution};" +
                        $"cleanup={evidence.CleanupOutcome}");
                }
                return primary.Count == AggregatorTimeoutDiagnosticsContractTests.ExpectedPrimaryFixtureCount &&
                    primary.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-tail-barrier-attribution",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);

                var attribution = AggregatorProducerBatchContractTests
                    .RunTailBarrierAttributionFocused(
                        focusedPaths, focusedOptions.RunId);
                Console.WriteLine(
                    "Aggregator tail/barrier attribution fixtures: " +
                    $"{attribution.Count(value => value.Passed)}/{attribution.Count}");
                foreach (var fixture in attribution.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (AggregatorProducerBatchContractTests
                        .LastTailBarrierAttributionEvidence is { } evidence)
                {
                    Console.WriteLine(
                        "Aggregator tail/barrier attribution summary: " +
                        $"first_mismatch={evidence.FirstMismatch};" +
                        $"input_message_order={evidence.InputMessageOrder};" +
                        $"producer_batch_order={evidence.ProducerBatchOrder}");
                }
                return attribution.Count ==
                        AggregatorProducerBatchContractTests
                            .ExpectedTailBarrierAttributionFixtureCount &&
                    attribution.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-aggregator-producer-closure",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);

                var behavioral = AggregatorProducerBatchContractTests.RunBehavioralFocused(
                    focusedPaths, focusedOptions.RunId);
                Console.WriteLine(
                    "Aggregator producer-closure behavioral fixtures: " +
                    $"{behavioral.Count(value => value.Passed)}/{behavioral.Count}");
                foreach (var fixture in behavioral.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (behavioral.Count !=
                        AggregatorProducerBatchContractTests.ExpectedBehavioralFixtureCount ||
                    !behavioral.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = CandidateCostDiagnosticsContractTests.RunFocused(
                    focusedPaths,
                    (name, status) => AggregatorProducerBatchContractTests.RecordClosureCase(
                        focusedOptions.RunId, name, status),
                    stopOnFirstFailure: true);
                Console.WriteLine(
                    "Candidate-cost nearest regression fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (adjacent.Count != 11 || !adjacent.All(value => value.Passed))
                    return 1;

                var comparison = AggregatorProducerBatchContractTests.RunComparisonFocused(
                    focusedPaths, focusedOptions.RunId);
                foreach (var fixture in comparison.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                var primaryPassed = behavioral.Count(value => value.Passed) +
                    comparison.Count(value => value.Passed);
                Console.WriteLine(
                    $"Aggregator producer-closure primary fixtures: {primaryPassed}/" +
                    $"{behavioral.Count + comparison.Count}");
                if (AggregatorProducerBatchContractTests.LastEvidence is { } evidence)
                {
                    Console.WriteLine(
                        "Aggregator producer-closure comparison: " +
                        $"commit_improvement_percent={evidence.CommitImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"candidate_improvement_percent={evidence.CandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"pair1_candidate_improvement_percent={evidence.PairOneCandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"pair2_candidate_improvement_percent={evidence.PairTwoCandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}");
                    Console.WriteLine("Aggregator producer-closure limitations: " +
                        evidence.MeasurementLimitations);
                    Console.WriteLine("Aggregator producer-closure recommendation: " +
                        evidence.AdoptionRecommendation);
                }
                return comparison.Count ==
                        AggregatorProducerBatchContractTests.ExpectedComparisonFixtureCount &&
                    comparison.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-producer-metrics-closure",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);

                var behavioral = AggregatorProducerBatchContractTests
                    .RunMetricsClosureBehavioralFocused(
                        focusedPaths, focusedOptions.RunId);
                Console.WriteLine(
                    "Producer metrics-closure behavioral fixtures: " +
                    $"{behavioral.Count(value => value.Passed)}/{behavioral.Count}");
                foreach (var fixture in behavioral.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (AggregatorProducerBatchContractTests
                        .LastProducerMetricsClosureEvidence is { } metrics)
                {
                    Console.WriteLine(
                        "Producer metrics-closure tail/barrier: " +
                        $"assets={metrics.AssetCount};" +
                        $"catalog_completions={metrics.CatalogCompletionCount};" +
                        $"lifecycle_commits={metrics.LifecycleCommitCount};" +
                        $"committed_writer_batches={metrics.CommittedWriterBatchCount};" +
                        $"published_producer_batches={metrics.PublishedProducerBatchCount};" +
                        $"published_logical_messages={metrics.PublishedLogicalMessageCount}");
                }
                if (behavioral.Count !=
                        AggregatorProducerBatchContractTests.ExpectedBehavioralFixtureCount ||
                    !behavioral.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = CandidateCostDiagnosticsContractTests.RunFocused(
                    focusedPaths,
                    (name, status) => AggregatorProducerBatchContractTests.RecordClosureCase(
                        focusedOptions.RunId, name, status),
                    stopOnFirstFailure: true);
                Console.WriteLine(
                    "Candidate-cost nearest regression fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (adjacent.Count != 11 || !adjacent.All(value => value.Passed))
                    return 1;

                var repositoryIdentity = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_REPOSITORY_IDENTITY") ?? string.Empty;
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var comparison = AggregatorProducerBatchContractTests
                    .RunCostAttributionComparisonFocused(
                        focusedPaths,
                        focusedOptions.RunId,
                        repositoryIdentity,
                        sourceSnapshotSha256);
                foreach (var fixture in comparison.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                var primaryPassed = behavioral.Count(value => value.Passed) +
                    comparison.Count(value => value.Passed);
                Console.WriteLine(
                    $"Producer metrics-closure primary fixtures: {primaryPassed}/" +
                    $"{behavioral.Count + comparison.Count}");
                if (AggregatorProducerBatchContractTests.LastEvidence is { } evidence)
                {
                    Console.WriteLine(
                        "Producer metrics-closure comparison: " +
                        $"commit_improvement_percent={evidence.CommitImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"candidate_improvement_percent={evidence.CandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"pair1_candidate_improvement_percent={evidence.PairOneCandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)};" +
                        $"pair2_candidate_improvement_percent={evidence.PairTwoCandidateImprovementPercent.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}");
                    Console.WriteLine("Producer metrics-closure limitations: " +
                        evidence.MeasurementLimitations);
                    Console.WriteLine("Producer metrics-closure recommendation: " +
                        evidence.AdoptionRecommendation);
                }
                if (AggregatorProducerBatchContractTests.LastCriticalPathEvidence is { } attribution)
                {
                    Console.WriteLine(
                        "Producer metrics-closure critical-path attribution: " +
                        $"conclusion={attribution.CriticalPathConclusion};" +
                        $"boundary={attribution.ObservationBoundary};" +
                        $"recommendation={attribution.Recommendation}");
                }
                return comparison.Count ==
                        AggregatorProducerBatchContractTests.ExpectedComparisonFixtureCount &&
                    comparison.All(value => value.Passed) ? 0 : 1;
            }
#endif

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-identity-only-lane",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = IndexWorkerContractTests.RunIdentityOnlyFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused identity-only lane fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-ordinary-yaml-single-stream",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = IndexWorkerContractTests
                    .RunOrdinaryYamlSingleStreamFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused ordinary YAML single-stream fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-rebuild-measurement",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = RebuildMeasurementContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused rebuild measurement fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-source-evidence-schema",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = SourceEvidenceSchemaContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Source Evidence schema fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-source-epoch-kernel",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = SourceEpochKernelContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Source Epoch kernel fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-source-epoch-worker-gate",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = SourceEpochWorkerGateContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Source Epoch Worker gate fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-fast-route-integration",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = FastRouteIntegrationContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Fast route integration fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-fast-full-rebuild-integration",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = FastFullRebuildIntegrationContractTests.RunFocused(
                    focusedPaths);
                Console.WriteLine(
                    $"Focused Fast Full Rebuild integration fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-full-rebuild-v1",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = FullRebuildV1ContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Full Rebuild v1 fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-full-rebuild-import-queue",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot, focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = FullRebuildImportQueueV2ContractTests.RunFocused(focusedPaths);
                Console.WriteLine($"Focused Full Rebuild import queue fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

#if RESDB_PROVIDER_VALIDATION_HARNESS
            if (args.Length != 0 && args[0] == "yaml-cost-child") return YamlParserCostDiagnostic.Child(args[1], args[2]);
            if (args.Length != 0 && args[0] == "yaml-cost-capability") return YamlParserCostDiagnostic.Capability(args[1]);
            if (args.Length != 0 && args[0] == "yaml-cost-final") return YamlParserCostDiagnostic.Final(args[1], args[2]);
            if (args.Length != 0 && args[0] == "focused-yaml-parser-cost")
            {
                var costOptions = PocOptions.Parse(args[1..]);
                var costPaths = new ProjectServicePaths(costOptions.ProjectRoot, costOptions.RunId);
                costPaths.AssertOwned(costPaths.RunRoot); Directory.CreateDirectory(costPaths.RunRoot);
                return YamlParserCostDiagnostic.Generated(costPaths);
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-incremental-completion",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = FullRebuildMetaCoverageContractTests
                    .RunIncrementalCompletionFocused(focusedPaths);
                Console.WriteLine(
                    $"Incremental completion primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (primary.Count != 4 || !primary.All(value => value.Passed))
                {
                    return 1;
                }

                var metaCoverage =
                    FullRebuildMetaCoverageContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Existing production meta-coverage fixtures: " +
                    $"{metaCoverage.Count(value => value.Passed)}/{metaCoverage.Count}");
                foreach (var fixture in metaCoverage.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (metaCoverage.Count != 7 || !metaCoverage.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = FullRebuildImportQueueV2ContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Adjacent import-queue fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return adjacent.Count == 6 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-formal-stop-budget",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = ProjectBindingAdmissionContractTests.RunFormalBudgetFocused(focusedPaths);
                Console.WriteLine(
                    $"Formal host stop-budget fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return primary.Count == ProjectBindingAdmissionContractTests.ExpectedFormalBudgetFixtureCount &&
                    primary.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-project-binding-scope",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = ProjectBindingAdmissionContractTests.RunScopeTransitionFocused(
                    focusedPaths);
                Console.WriteLine(
                    $"Reviewed scope transition fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return primary.Count ==
                    ProjectBindingAdmissionContractTests.ExpectedScopeTransitionFixtureCount &&
                    primary.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-project-binding-admission",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = ProjectBindingAdmissionContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Project binding admission primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (primary.Count != ProjectBindingAdmissionContractTests.ExpectedFixtureCount ||
                    !primary.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = FullRebuildImportQueueV2ContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Full Rebuild import-queue adjacent fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return adjacent.Count == 6 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-coverage-exclusion",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = CoverageExclusionContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Coverage exclusion primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (primary.Count != CoverageExclusionContractTests.ExpectedFixtureCount ||
                    !primary.All(value => value.Passed))
                {
                    return 1;
                }

                var binding = ProjectBindingAdmissionContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Project binding admission adjacent fixtures: " +
                    $"{binding.Count(value => value.Passed)}/{binding.Count}");
                foreach (var fixture in binding.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (binding.Count != ProjectBindingAdmissionContractTests.ExpectedFixtureCount ||
                    !binding.All(value => value.Passed))
                {
                    return 1;
                }

                var queue = FullRebuildImportQueueV2ContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Full Rebuild import-queue adjacent fixtures: " +
                    $"{queue.Count(value => value.Passed)}/{queue.Count}");
                foreach (var fixture in queue.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return queue.Count == 6 && queue.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-manifest-projection-reuse",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = ManifestProjectionReuseContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Manifest projection reuse primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                var adjacent = SourceEpochWorkerGateContractTests.RunFocused(focusedPaths);
                Console.WriteLine($"Source Epoch worker gate adjacent fixtures: {adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                return primary.Count == ManifestProjectionReuseContractTests.ExpectedFixtureCount &&
                    primary.All(value => value.Passed) && adjacent.Count == 9 &&
                    adjacent.All(value => value.Passed) ? 0 : 1;
            }
#endif

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-full-rebuild-meta-coverage",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var productionFixtures =
                    FullRebuildMetaCoverageContractTests.RunFocused(focusedPaths);
                var queueFixtures =
                    FullRebuildImportQueueV2ContractTests.RunFocused(focusedPaths);
                var v1Fixtures = FullRebuildV1ContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"TASK-065 production meta coverage fixtures: " +
                    $"{productionFixtures.Count(value => value.Passed)}/" +
                    $"{productionFixtures.Count}");
                Console.WriteLine(
                    $"TASK-066 Full Rebuild import queue fixtures: " +
                    $"{queueFixtures.Count(value => value.Passed)}/{queueFixtures.Count}");
                Console.WriteLine(
                    $"Adjacent Full Rebuild v1 fixtures: " +
                    $"{v1Fixtures.Count(value => value.Passed)}/{v1Fixtures.Count}");
                var fixtures = productionFixtures.Concat(queueFixtures).Concat(v1Fixtures)
                    .ToArray();
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-coverage-timing-closure",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = CoverageTimingClosureContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused coverage/timing closure fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-fast-production-activation",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = FastProductionActivationContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Fast production activation fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-fast-production-progress-repair",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = ExternalControlContractTests
                    .RunWorkerLiveWaitRepairFocused(focusedPaths)
                    .Concat(FastProductionActivationContractTests
                        .RunLiveProgressRepairFocused(focusedPaths))
                    .ToArray();
                Console.WriteLine(
                    $"Focused Fast production progress repair fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Length}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

#if RESDB_PROVIDER_VALIDATION_HARNESS
            if (args.Length != 0 && args[0] == "yaml-cost-child") return YamlParserCostDiagnostic.Child(args[1], args[2]);
            if (args.Length != 0 && args[0] == "yaml-cost-capability") return YamlParserCostDiagnostic.Capability(args[1]);
            if (args.Length != 0 && args[0] == "yaml-cost-final") return YamlParserCostDiagnostic.Final(args[1], args[2]);
            if (args.Length != 0 && args[0] == "focused-yaml-parser-cost")
            {
                var costOptions = PocOptions.Parse(args[1..]);
                var costPaths = new ProjectServicePaths(costOptions.ProjectRoot, costOptions.RunId);
                costPaths.AssertOwned(costPaths.RunRoot); Directory.CreateDirectory(costPaths.RunRoot);
                return YamlParserCostDiagnostic.Generated(costPaths);
            }

            if (args.Length != 0 && args[0] == "focused-worker-memory-policy")
            {
                var memoryOptions = PocOptions.Parse(args[1..]);
                var memoryPaths = new ProjectServicePaths(memoryOptions.ProjectRoot, memoryOptions.RunId);
                Directory.CreateDirectory(memoryPaths.RunRoot);
                var primary = WorkerMemoryPolicyContractTests.RunFocused(memoryPaths);
                foreach (var fixture in primary)
                    Console.WriteLine($"Memory policy fixture {fixture.Name}: {(fixture.Passed ? "PASS" : "FAIL")}");
                foreach (var fixture in primary.Where(x => !x.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                Console.WriteLine($"Focused memory policy fixtures: {primary.Count(x => x.Passed)}/{primary.Count}");
                if (primary.Count != WorkerMemoryPolicyContractTests.ExpectedFixtureCount || !primary.All(x => x.Passed)) return 1;
                var adjacent = FullRebuildFailureAttributionContractTests.RunFocused(memoryPaths);
                foreach (var fixture in adjacent)
                    Console.WriteLine($"Failure attribution fixture {fixture.Name}: {(fixture.Passed ? "PASS" : "FAIL")}");
                foreach (var fixture in adjacent.Where(x => !x.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                Console.WriteLine($"Adjacent failure attribution fixtures: {adjacent.Count(x => x.Passed)}/{adjacent.Count}");
                return adjacent.Count == FullRebuildFailureAttributionContractTests.ExpectedFixtureCount && adjacent.All(x => x.Passed) ? 0 : 1;
            }
            if (args.Length != 0 && args[0] == "focused-memory-incident-evidence")
            {
                var incidentOptions = PocOptions.Parse(args[1..]);
                var incidentPaths = new ProjectServicePaths(incidentOptions.ProjectRoot, incidentOptions.RunId);
                Directory.CreateDirectory(incidentPaths.RunRoot);
                var fixtures = MemoryIncidentEvidenceContractTests.RunFocused(incidentPaths);
                foreach (var f in fixtures) Console.WriteLine($"Memory incident fixture {f.Name}: {(f.Passed ? "PASS" : "FAIL")}");
                foreach (var f in fixtures.Where(x => !x.Passed)) Console.Error.WriteLine($"{f.Name}: {f.Difference}");
                Console.WriteLine($"Focused memory incident fixtures: {fixtures.Count(x => x.Passed)}/{fixtures.Count}");
                return fixtures.Count == MemoryIncidentEvidenceContractTests.ExpectedFixtureCount && fixtures.All(x => x.Passed) ? 0 : 1;
            }
            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-full-rebuild-failure-attribution",
                    StringComparison.Ordinal))
            {
                var failureOptions = PocOptions.Parse(args[1..]);
                var failurePaths = new ProjectServicePaths(failureOptions.ProjectRoot, failureOptions.RunId);
                failurePaths.AssertOwned(failurePaths.RunRoot);
                Directory.CreateDirectory(failurePaths.RunRoot);
                var primary = FullRebuildFailureAttributionContractTests.RunFocused(failurePaths);
                foreach (var fixture in primary)
                    Console.WriteLine($"Failure attribution fixture {fixture.Name}: {(fixture.Passed ? "PASS" : "FAIL")}");
                Console.WriteLine($"Focused failure attribution fixtures: {primary.Count(x => x.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(x => !x.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (primary.Count != FullRebuildFailureAttributionContractTests.ExpectedFixtureCount ||
                    !primary.All(x => x.Passed)) return 1;
                var adjacent = FullRebuildRunControlClosureContractTests.RunFocused(failurePaths);
                foreach (var fixture in adjacent)
                    Console.WriteLine($"Run control fixture {fixture.Name}: {(fixture.Passed ? "PASS" : "FAIL")}");
                Console.WriteLine($"Adjacent run-control fixtures: {adjacent.Count(x => x.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(x => !x.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                return adjacent.Count == FullRebuildRunControlClosureContractTests.ExpectedFixtureCount &&
                    adjacent.All(x => x.Passed) ? 0 : 1;
            }
            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-rebuild-run-control-closure",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);

                var primary = FullRebuildRunControlClosureContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused rebuild run-control primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (primary.Count != FullRebuildRunControlClosureContractTests.ExpectedFixtureCount ||
                    !primary.All(value => value.Passed))
                    return 1;

                var terminal = ExternalControlContractTests
                    .RunWorkerTerminalConvergenceFocused(focusedPaths);
                Console.WriteLine(
                    $"Adjacent Worker terminal convergence fixtures: " +
                    $"{terminal.Count(value => value.Passed)}/{terminal.Count}");
                foreach (var fixture in terminal.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (terminal.Count != 6 || !terminal.All(value => value.Passed))
                    return 1;

                var repair = ExternalControlContractTests.RunFastTerminalRepairFocused(focusedPaths);
                Console.WriteLine(
                    $"Adjacent Fast terminal repair fixtures: " +
                    $"{repair.Count(value => value.Passed)}/{repair.Count}");
                foreach (var fixture in repair.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (repair.Count != 4 || !repair.All(value => value.Passed))
                    return 1;

                var activation = FullRebuildV2ActivationContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Adjacent Full Rebuild v2 activation fixtures: " +
                    $"{activation.Count(value => value.Passed)}/{activation.Count}");
                foreach (var fixture in activation.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                if (activation.Count != 6 || !activation.All(value => value.Passed))
                    return 1;

                var timing = IndexJobPhaseTimingContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Adjacent phase timing fixtures: " +
                    $"{timing.Count(value => value.Passed)}/{timing.Count}");
                foreach (var fixture in timing.Where(value => !value.Passed))
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                return timing.Count == 9 && timing.All(value => value.Passed) ? 0 : 1;
            }
#endif

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-rebuild-diagnostics",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var primary = FullRebuildDiagnosticsContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused rebuild diagnostics primary fixtures: " +
                    $"{primary.Count(value => value.Passed)}/{primary.Count}");
                foreach (var fixture in primary.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (primary.Count != FullRebuildDiagnosticsContractTests.ExpectedFixtureCount ||
                    !primary.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = IndexJobPhaseTimingContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Adjacent phase timing fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return adjacent.Count == 9 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-full-rebuild-v2-activation",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = FullRebuildV2ActivationContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Full Rebuild v2 activation fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (fixtures.Count != FullRebuildV2ActivationContractTests.ExpectedFixtureCount ||
                    !fixtures.All(value => value.Passed))
                {
                    return 1;
                }

                var adjacent = ExternalControlContractTests
                    .RunFastTerminalRepairFocused(focusedPaths);
                Console.WriteLine(
                    $"Adjacent Fast terminal repair fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return adjacent.Count == 4 && adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0], "focused-fast-terminal-repair", StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot, focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = ExternalControlContractTests
                    .RunFastTerminalRepairFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused Fast terminal repair fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                if (!fixtures.All(value => value.Passed))
                {
                    return 1;
                }
                var adjacent = FastProductionActivationContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Adjacent Fast production activation fixtures: " +
                    $"{adjacent.Count(value => value.Passed)}/{adjacent.Count}");
                foreach (var fixture in adjacent.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return adjacent.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-representative-v1-advisory",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var fixtures = RepresentativeV1RebuildAdvisoryContractTests.RunFocused(
                    focusedPaths,
                    sourceSnapshotSha256);
                Console.WriteLine(
                    $"Focused representative v1 advisory fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }
                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-rebuild-projection-input",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var inputFixtures = RebuildProjectionInputContractTests.RunFocused(
                    focusedPaths,
                    sourceSnapshotSha256);
                var regressionPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId + "-task032");
                regressionPaths.AssertOwned(regressionPaths.RunRoot);
                Directory.CreateDirectory(regressionPaths.RunRoot);
                var regressionFixtures = RebuildProjectionGateContractTests.RunFocused(
                    regressionPaths,
                    sourceSnapshotSha256);
                Console.WriteLine(
                    $"Focused rebuild projection input fixtures: " +
                    $"{inputFixtures.Count(value => value.Passed)}/{inputFixtures.Count}");
                Console.WriteLine(
                    $"Adjacent rebuild projection gate fixtures: " +
                    $"{regressionFixtures.Count(value => value.Passed)}/" +
                    $"{regressionFixtures.Count}");
                foreach (var fixture in inputFixtures.Concat(regressionFixtures)
                    .Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return inputFixtures.Concat(regressionFixtures)
                    .All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-rebuild-projection-gate",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var fixtures = RebuildProjectionGateContractTests.RunFocused(
                    focusedPaths,
                    sourceSnapshotSha256);
                Console.WriteLine(
                    $"Focused rebuild projection gate fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-rebuild-projection-execution",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var fixtures = RebuildProjectionExecutionContractTests.RunFocused(
                    focusedPaths,
                    sourceSnapshotSha256);
                Console.WriteLine(
                    $"Focused rebuild projection execution fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-integrated-dataset-route-capture",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var integrated = IntegratedDatasetRouteEvidenceContractTests
                    .RunFocused(focusedPaths);
                var manifest = RepresentativeDatasetManifestContractTests
                    .Run(focusedPaths);
                var ordinary = IndexWorkerContractTests
                    .RunOrdinaryYamlSingleStreamFocused(focusedPaths);
                var sourceEpoch = SourceEpochKernelContractTests
                    .RunFocused(focusedPaths);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var projection = RebuildProjectionInputContractTests.RunFocused(
                    focusedPaths, sourceSnapshotSha256);
                var fixtures = integrated.Concat(manifest).Concat(ordinary)
                    .Concat(sourceEpoch).Concat(projection).ToArray();
                Console.WriteLine(
                    $"Focused integrated Dataset route fixtures: " +
                    $"{integrated.Count(value => value.Passed)}/{integrated.Count}");
                Console.WriteLine(
                    $"Adjacent Dataset, ordinary, Source Epoch and projection fixtures: " +
                    $"{fixtures.Count(value => value.Passed) - integrated.Count(value => value.Passed)}/" +
                    $"{fixtures.Length - integrated.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-projection-route-evidence",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var routeFixtures = ProjectionRouteEvidenceMaterializerContractTests
                    .RunFocused(focusedPaths);
                var adjacentPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId + "-task033");
                adjacentPaths.AssertOwned(adjacentPaths.RunRoot);
                Directory.CreateDirectory(adjacentPaths.RunRoot);
                var sourceSnapshotSha256 = Environment.GetEnvironmentVariable(
                    "PROJECT_SERVICE_VALIDATION_SOURCE_SHA256") ?? string.Empty;
                var adjacentFixtures = RebuildProjectionInputContractTests.RunFocused(
                    adjacentPaths,
                    sourceSnapshotSha256);
                Console.WriteLine(
                    $"Focused projection route evidence fixtures: " +
                    $"{routeFixtures.Count(value => value.Passed)}/{routeFixtures.Count}");
                Console.WriteLine(
                    $"Adjacent rebuild projection input fixtures: " +
                    $"{adjacentFixtures.Count(value => value.Passed)}/{adjacentFixtures.Count}");
                foreach (var fixture in routeFixtures.Concat(adjacentFixtures)
                    .Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return routeFixtures.Concat(adjacentFixtures)
                    .All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-global-capacity-governor",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = GlobalCapacityGovernorContractTests.RunFocused(focusedPaths);
                Console.WriteLine(
                    $"Focused global capacity Governor fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Count}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-representative-observability",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = RepresentativeCaptureObservabilityContractTests.Run(focusedPaths)
                    .Concat(RepresentativeDatasetManifestContractTests.Run(focusedPaths))
                    .Concat(RepresentativeProjectEntryCompositionContractTests
                        .RunCaptureReceiptFocused(focusedPaths))
                    .ToArray();
                Console.WriteLine(
                    $"Focused representative observability fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Length}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            if (args.Length != 0 && string.Equals(
                    args[0],
                    "focused-representative-contracts",
                    StringComparison.Ordinal))
            {
                var focusedOptions = PocOptions.Parse(args[1..]);
                var focusedPaths = new ProjectServicePaths(
                    focusedOptions.ProjectRoot,
                    focusedOptions.RunId);
                focusedPaths.AssertOwned(focusedPaths.RunRoot);
                Directory.CreateDirectory(focusedPaths.RunRoot);
                var fixtures = RepresentativeDatasetManifestContractTests.Run(focusedPaths)
                    .Concat(RepresentativeProjectEntryCompositionContractTests.Run(focusedPaths))
                    .Concat(RepresentativeProjectEntryContractTests.Run(focusedPaths))
                    .ToArray();
                Console.WriteLine(
                    $"Focused representative fixtures: " +
                    $"{fixtures.Count(value => value.Passed)}/{fixtures.Length}");
                foreach (var fixture in fixtures.Where(value => !value.Passed))
                {
                    Console.Error.WriteLine($"{fixture.Name}: {fixture.Difference}");
                }

                return fixtures.All(value => value.Passed) ? 0 : 1;
            }

            var options = PocOptions.Parse(args);
            var paths = new ProjectServicePaths(options.ProjectRoot, options.RunId);
            paths.AssertOwned(paths.RunRoot);
            paths.AssertOwned(paths.ReportRoot, allowReport: true);
            Directory.CreateDirectory(paths.RunRoot);
            Directory.CreateDirectory(paths.ReportRoot);
            var report = ContractTestSuite.Run(
                paths,
                options.RunId,
                Environment.GetEnvironmentVariable("PROJECT_SERVICE_RESDB_COMMIT") ?? "unknown",
                Environment.GetEnvironmentVariable("PROJECT_SERVICE_SOURCE_STATE") ?? "unknown");
            ContractReportWriter.Write(paths, report);
            Console.WriteLine(
                $"Project Service contract fixtures: {report.PassedCount}/{report.Fixtures.Count}");
            Console.WriteLine(
                $"Decision: {(report.Passed ? "ready_for_integration_c_service_host_slice" : "stop_and_fix_project_service_contract")}");
            Console.WriteLine($"Report Markdown: {Path.Combine(paths.ReportRoot, "report.md")}");
            return report.Passed ? 0 : 1;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

}

internal sealed record WorkerOptions(
    string ProjectRoot,
    string? RunId,
    bool Production,
    string RequestPath)
{
    public static WorkerOptions Parse(string[] args)
    {
        string? projectRoot = null;
        string? runId = null;
        string? mode = null;
        string? requestPath = null;
        for (var index = 0; index < args.Length; index++)
        {
            var option = args[index];
            var value = ReadValue(args, ref index, option);
            switch (option)
            {
                case "--project-root":
                    projectRoot = value;
                    break;
                case "--run-id":
                    runId = value;
                    break;
                case "--mode":
                    mode = value;
                    break;
                case "--request":
                    requestPath = value;
                    break;
                default:
                    throw new ArgumentException($"Unknown worker argument: {option}");
            }
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(mode);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestPath);
        if (mode is not ("poc" or "production") || (mode == "poc" && runId == null))
        {
            throw new ArgumentException("Worker mode or run identity is invalid.");
        }

        return new WorkerOptions(
            Path.GetFullPath(projectRoot),
            runId,
            mode == "production",
            Path.GetFullPath(requestPath));
    }

    private static string ReadValue(string[] args, ref int index, string option)
    {
        if (++index >= args.Length || string.IsNullOrWhiteSpace(args[index]))
        {
            throw new ArgumentException($"Missing value for {option}.");
        }

        return args[index];
    }
}

internal sealed record FastWorkerOptions(
    string ProjectRoot,
    string? RunId,
    bool Production,
    string HandoffPath)
{
    public static FastWorkerOptions Parse(string[] args)
    {
        string? projectRoot = null;
        string? runId = null;
        string? mode = null;
        string? handoffPath = null;
        for (var index = 0; index < args.Length; index++)
        {
            var option = args[index];
            if (++index >= args.Length || string.IsNullOrWhiteSpace(args[index]))
            {
                throw new ArgumentException($"Missing value for {option}.");
            }
            switch (option)
            {
                case "--project-root": projectRoot = args[index]; break;
                case "--run-id": runId = args[index]; break;
                case "--mode": mode = args[index]; break;
                case "--handoff": handoffPath = args[index]; break;
                default: throw new ArgumentException($"Unknown Fast Worker argument: {option}");
            }
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(mode);
        ArgumentException.ThrowIfNullOrWhiteSpace(handoffPath);
        if (mode is not ("poc" or "production") || (mode == "poc" && runId == null))
        {
            throw new ArgumentException("Fast Worker mode or run identity is invalid.");
        }
        return new FastWorkerOptions(
            Path.GetFullPath(projectRoot),
            runId,
            mode == "production",
            Path.GetFullPath(handoffPath));
    }
}

internal sealed record PocOptions(string ProjectRoot, string RunId)
{
    public static PocOptions Parse(string[] args)
    {
        string? projectRoot = null;
        string? runId = null;
        for (var index = 0; index < args.Length; index++)
        {
            var value = args[index];
            if (value == "--project-root")
            {
                projectRoot = ReadValue(args, ref index, value);
            }
            else if (value == "--run-id")
            {
                runId = ReadValue(args, ref index, value);
            }
            else
            {
                throw new ArgumentException($"Unknown argument: {value}");
            }
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        return new PocOptions(Path.GetFullPath(projectRoot), runId);
    }

    private static string ReadValue(string[] args, ref int index, string option)
    {
        if (++index >= args.Length || string.IsNullOrWhiteSpace(args[index]))
        {
            throw new ArgumentException($"Missing value for {option}.");
        }

        return args[index];
    }
}
