using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Rice.UnityResDB.ProjectService;

internal sealed record ManifestReconcileObservation(
    int ScaleRecordCount,
    long ScaleChangeCount,
    long ScaleManifestBytes,
    double ScaleBytesPerRecord,
    long ScaleElapsedMilliseconds,
    long ScalePeakWorkingSetBytes,
    int MaximumSortChunkRecords,
    int MaximumMergeReaders,
    bool TargetedPreservedUnchanged,
    bool SubtreeDeletionStreamed,
    bool IdentitySemanticsPassed,
    bool PackageScopeSemanticsPassed,
    bool IncompleteObservationRejected,
    bool DuplicateGuidRejected,
    bool CorruptionRejected,
    string AnomalyClassification);

internal sealed record ManifestContractExecution(
    IReadOnlyList<ContractFixtureResult> Fixtures,
    ManifestReconcileObservation Observation);

internal static class ManifestReconcileContractTests
{
    private const int ScaleRecordCount = 100_000;
    private const int ScaleChunkRecords = 512;
    private const int ScaleMergeFanIn = 8;

    private static readonly (string Name, Action<ManifestTestContext> Run)[] Fixtures =
    {
        ("planner_selects_targeted_subtree_and_full", PlannerSelectsModes),
        ("targeted_overlay_preserves_unaffected_records", TargetedOverlayPreserves),
        ("subtree_delete_and_pair_diagnostics_stream", SubtreeDeleteAndDiagnostics),
        ("move_path_exchange_case_and_guid_replacement_are_distinct", MoveAndGuidReplacement),
        ("package_and_scope_replacements_are_bounded", PackageAndScopeReplacement),
        ("incomplete_observation_preserves_prior_manifest", IncompleteObservationPreservesPrior),
        ("duplicate_active_guid_fails_before_descriptor", DuplicateGuidFailsClosed),
        ("manifest_payload_corruption_fails_closed", ManifestCorruptionFailsClosed),
        ("manifest_writes_cannot_escape_library", ManifestWritesCannotEscape),
        ("hundred_thousand_records_remain_disk_bounded", HundredThousandRecordsRemainBounded)
    };

    public static ManifestContractExecution Run(ProjectServicePaths paths)
    {
        var context = new ManifestTestContext(paths);
        var results = Fixtures
            .Select(fixture => RunOne(context, fixture.Name, fixture.Run))
            .ToArray();
        return new ManifestContractExecution(
            results,
            new ManifestReconcileObservation(
                context.ScaleRecordCount,
                context.ScaleChangeCount,
                context.ScaleManifestBytes,
                context.ScaleBytesPerRecord,
                context.ScaleElapsedMilliseconds,
                context.ScalePeakWorkingSetBytes,
                context.MaximumSortChunkRecords,
                context.MaximumMergeReaders,
                context.TargetedPreservedUnchanged,
                context.SubtreeDeletionStreamed,
                context.IdentitySemanticsPassed,
                context.PackageScopeSemanticsPassed,
                context.IncompleteObservationRejected,
                context.DuplicateGuidRejected,
                context.CorruptionRejected,
                context.AnomalyClassification));
    }

    private static ContractFixtureResult RunOne(
        ManifestTestContext context,
        string name,
        Action<ManifestTestContext> run)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            run(context);
            stopwatch.Stop();
            return new ContractFixtureResult(name, true, ToMicroseconds(stopwatch.ElapsedTicks), null);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                ToMicroseconds(stopwatch.ElapsedTicks),
                exception.ToString().ReplaceLineEndings(" "));
        }
    }

    private static void PlannerSelectsModes(ManifestTestContext context)
    {
        var baselineScope = Scope("settings-v1", "assets-v1", "package-v1");
        var targeted = ManifestReconcilePlanner.Create(
            baselineScope,
            baselineScope,
            Intent(TargetedBatch("Assets/One.prefab")),
            maximumSelectors: 8);
        Require(
            targeted.Mode == ManifestReconcileMode.Targeted &&
            targeted.TargetPaths.SequenceEqual(new[] { "Assets/One.prefab" }),
            "Small Watcher path set did not select targeted reconciliation.");

        var subtree = ManifestReconcilePlanner.Create(
            baselineScope,
            baselineScope,
            Intent(TargetedBatch(), subtreeHints: new[] { "Assets/NewFolder" }),
            maximumSelectors: 8);
        Require(
            subtree.Mode == ManifestReconcileMode.Subtree &&
            subtree.SubtreePrefixes.SequenceEqual(new[] { "Assets/NewFolder" }),
            "Explicit directory hint did not select subtree reconciliation.");

        var packageScope = Scope("settings-v1", "assets-v1", "package-v2");
        var package = ManifestReconcilePlanner.Create(
            baselineScope,
            packageScope,
            Intent(TargetedBatch()),
            maximumSelectors: 8);
        Require(
            package.Mode == ManifestReconcileMode.Subtree &&
            package.PackageReplacementRoots.SequenceEqual(new[] { "Packages/com.example.data" }),
            "Resolved package identity did not select one package subtree replacement.");

        var bulk = ManifestReconcilePlanner.Create(
            baselineScope,
            baselineScope,
            Intent(FullBatch(BulkDirtyReason.WatcherOverflow)),
            maximumSelectors: 8);
        Require(
            bulk.Mode == ManifestReconcileMode.Full &&
            bulk.Reasons.Contains(ManifestReconcileReason.WatcherBulk),
            "Watcher overflow did not select full reconciliation.");

        var offline = ManifestReconcilePlanner.Create(
            baselineScope,
            baselineScope,
            Intent(TargetedBatch(), offline: true),
            maximumSelectors: 8);
        Require(
            offline.Mode == ManifestReconcileMode.Full &&
            offline.Reasons.Contains(ManifestReconcileReason.OfflineInterval),
            "Offline interval did not select full reconciliation.");

        var scopeChanged = Scope("settings-v2", "assets-v1", "package-v1");
        var scope = ManifestReconcilePlanner.Create(
            baselineScope,
            scopeChanged,
            Intent(TargetedBatch()),
            maximumSelectors: 8);
        Require(
            scope.Mode == ManifestReconcileMode.Full &&
            scope.Reasons.Contains(ManifestReconcileReason.ScopeChange),
            "Settings/scope change did not select full reconciliation.");

        var capacity = ManifestReconcilePlanner.Create(
            baselineScope,
            baselineScope,
            Intent(TargetedBatch("Assets/A.asset", "Assets/B.asset")),
            maximumSelectors: 1);
        Require(
            capacity.Mode == ManifestReconcileMode.Full &&
            capacity.Reasons.Contains(ManifestReconcileReason.SelectorCapacity),
            "Selector pressure did not promote to full reconciliation.");
    }

    private static void TargetedOverlayPreserves(ManifestTestContext context)
    {
        var caseRoot = context.Paths.CreateCaseRoot("manifest-targeted");
        var scope = AssetsScope();
        var options = DefaultOptions();
        var first = Indexed("Assets/A.asset", "a", revision: 1);
        var originalTarget = Indexed("Assets/B.asset", "b", revision: 1);
        var third = Indexed("Assets/C.asset", "c", revision: 1);
        var baseline = ReconcileManifestStore.Publish(
            context.Paths,
            Path.Combine(caseRoot, "baseline"),
            scope,
            new[] { third, originalTarget, first },
            options);
        var plan = ManifestReconcilePlanner.Create(
            scope,
            scope,
            Intent(TargetedBatch("Assets/B.asset", "Assets/D.asset")),
            maximumSelectors: 8);
        var updatedTarget = Indexed("Assets/B.asset", "b", revision: 2);
        var added = Indexed("Assets/D.asset", "d", revision: 1);
        var result = ManifestReconciler.Execute(
            context.Paths,
            baseline,
            scope,
            plan,
            ManifestObservationSet.Complete(
                plan,
                scope,
                new[] { added, updatedTarget }),
            Path.Combine(caseRoot, "reconcile"),
            options);
        var records = ReconcileManifestStore.ReadRecords(result.Candidate, options).ToArray();
        Require(
            records.Length == 4 &&
            records.Single(record => record.LogicalPath == first.LogicalPath) == first &&
            records.Single(record => record.LogicalPath == third.LogicalPath) == third &&
            records.Single(record => record.LogicalPath == updatedTarget.LogicalPath) == updatedTarget &&
            records.Single(record => record.LogicalPath == added.LogicalPath) == added,
            "Targeted overlay changed or dropped an unselected Manifest record.");
        Require(
            result.Changes.Total == 2 &&
            result.Changes.Changed == 1 &&
            result.Changes.Added == 1,
            "Targeted overlay emitted the wrong streamed diff.");
        context.TargetedPreservedUnchanged = true;
    }

    private static void SubtreeDeleteAndDiagnostics(ManifestTestContext context)
    {
        var caseRoot = context.Paths.CreateCaseRoot("manifest-subtree-delete");
        var scope = AssetsScope();
        var options = DefaultOptions();
        var keep = Indexed("Assets/Keep.asset", "keep", revision: 1);
        var baseline = ReconcileManifestStore.Publish(
            context.Paths,
            Path.Combine(caseRoot, "baseline"),
            scope,
            new[]
            {
                keep,
                Indexed("Assets/Deleted/A.prefab", "delete-a", revision: 1),
                Indexed("Assets/Deleted/B.mat", "delete-b", revision: 1),
                Indexed("Assets/LoseMeta.prefab", "lose-meta", revision: 1),
                Indexed("Assets/LoseSource.mat", "lose-source", revision: 1),
                Indexed("Assets/Invalid.asset", "invalid", revision: 1)
            },
            options);
        var plan = ManifestReconcilePlanner.Create(
            scope,
            scope,
            Intent(
                TargetedBatch(
                    "Assets/LoseMeta.prefab",
                    "Assets/LoseSource.mat",
                    "Assets/Invalid.asset"),
                subtreeHints: new[] { "Assets/Deleted" }),
            maximumSelectors: 8);
        var missingMeta = MissingMeta("Assets/LoseMeta.prefab", revision: 2);
        var orphanMeta = OrphanMeta("Assets/LoseSource.mat", "lose-source", revision: 2);
        var invalidMeta = InvalidMeta("Assets/Invalid.asset", revision: 2);
        var result = ManifestReconciler.Execute(
            context.Paths,
            baseline,
            scope,
            plan,
            ManifestObservationSet.Complete(
                plan,
                scope,
                new[] { missingMeta, orphanMeta, invalidMeta }),
            Path.Combine(caseRoot, "reconcile"),
            options);
        var records = ReconcileManifestStore.ReadRecords(result.Candidate, options).ToArray();
        Require(
            records.Length == 4 &&
            records.Contains(keep) &&
            records.Contains(missingMeta) &&
            records.Contains(orphanMeta) &&
            records.Contains(invalidMeta),
            "Subtree deletion did not preserve only final pair states.");
        Require(
            result.Changes.Removed == 2 &&
            result.Changes.MissingMeta == 1 &&
            result.Changes.OrphanMeta == 1 &&
            result.Changes.InvalidMeta == 1,
            "Subtree deletion or pair diagnostics emitted the wrong operations.");
        context.SubtreeDeletionStreamed = true;
    }

    private static void MoveAndGuidReplacement(ManifestTestContext context)
    {
        var caseRoot = context.Paths.CreateCaseRoot("manifest-identity-semantics");
        var scope = AssetsScope();
        var options = DefaultOptions();
        var baseline = ReconcileManifestStore.Publish(
            context.Paths,
            Path.Combine(caseRoot, "baseline"),
            scope,
            new[]
            {
                Indexed("Assets/MoveOld.prefab", "move", revision: 1),
                Indexed("Assets/Replace.mat", "replace-old", revision: 1),
                Indexed("Assets/Case.asset", "case", revision: 1),
                Indexed("Assets/SwapA.asset", "swap-a", revision: 1),
                Indexed("Assets/SwapB.asset", "swap-b", revision: 1),
                Indexed("Assets/MetaLeft.asset", "meta-move", revision: 1)
            },
            options);
        var plan = ManifestReconcilePlanner.Create(
            scope,
            scope,
            Intent(TargetedBatch(), manualFull: true),
            maximumSelectors: 8);
        var result = ManifestReconciler.Execute(
            context.Paths,
            baseline,
            scope,
            plan,
            ManifestObservationSet.Complete(
                plan,
                scope,
                new[]
                {
                    Indexed("Assets/MoveNew.prefab", "move", revision: 2),
                    Indexed("Assets/Replace.mat", "replace-new", revision: 2),
                    Indexed("Assets/case.asset", "case", revision: 2),
                    Indexed("Assets/SwapA.asset", "swap-b", revision: 2),
                    Indexed("Assets/SwapB.asset", "swap-a", revision: 2),
                    MissingMeta("Assets/MetaLeft.asset", revision: 2),
                    Indexed("Assets/MetaMoved.asset", "meta-move", revision: 2)
                }),
            Path.Combine(caseRoot, "reconcile"),
            options);
        var changes = ManifestReconciler.ReadChanges(result, options).ToArray();
        Require(
            result.Changes.Total == 7 &&
            result.Changes.Moved == 5 &&
            result.Changes.GuidReplaced == 1 &&
            result.Changes.MissingMeta == 1 &&
            changes.Any(change =>
                change.Kind == ManifestChangeKind.Moved &&
                change.Previous?.LogicalPath == "Assets/MoveOld.prefab" &&
                change.Current?.LogicalPath == "Assets/MoveNew.prefab") &&
            changes.Any(change =>
                change.Kind == ManifestChangeKind.GuidReplaced &&
                change.Previous?.Guid != change.Current?.Guid) &&
            changes.Count(change =>
                change.Kind == ManifestChangeKind.Moved &&
                change.Detail == "same_guid_new_path") == 4,
            "Move, path exchange, case-only move, and GUID replacement were conflated.");
        context.IdentitySemanticsPassed = true;
    }

    private static void PackageAndScopeReplacement(ManifestTestContext context)
    {
        var caseRoot = context.Paths.CreateCaseRoot("manifest-package-scope");
        var baselineScope = Scope("settings-v1", "assets-v1", "package-v1");
        var packageScope = Scope("settings-v1", "assets-v1", "package-v2");
        var options = DefaultOptions();
        var keep = Indexed("Assets/Keep.asset", "keep", revision: 1);
        var oldPackage = Indexed(
            "Packages/com.example.data/Old.asset",
            "package-old",
            revision: 1,
            scopeRoot: "Packages/com.example.data");
        var baseline = ReconcileManifestStore.Publish(
            context.Paths,
            Path.Combine(caseRoot, "baseline"),
            baselineScope,
            new[] { keep, oldPackage },
            options);
        var packagePlan = ManifestReconcilePlanner.Create(
            baselineScope,
            packageScope,
            Intent(TargetedBatch()),
            maximumSelectors: 8);
        var newPackage = Indexed(
            "Packages/com.example.data/New.asset",
            "package-new",
            revision: 2,
            scopeRoot: "Packages/com.example.data");
        var packageResult = ManifestReconciler.Execute(
            context.Paths,
            baseline,
            packageScope,
            packagePlan,
            ManifestObservationSet.Complete(
                packagePlan,
                packageScope,
                new[] { newPackage }),
            Path.Combine(caseRoot, "package-reconcile"),
            options);
        Require(
            packageResult.Changes.PackageReplaced == 1 &&
            packageResult.Changes.Removed == 1 &&
            packageResult.Changes.Added == 1,
            "Package replacement did not remain one bounded scope marker plus streamed diff.");

        var assetsOnlyScope = new ManifestScopeDescriptor(
            Hash("settings-assets-only"),
            new[]
            {
                new ManifestRootStamp(
                    "Assets",
                    ManifestRootKind.Assets,
                    Hash("assets-v1"))
            });
        var scopePlan = ManifestReconcilePlanner.Create(
            baselineScope,
            assetsOnlyScope,
            Intent(TargetedBatch()),
            maximumSelectors: 8);
        var scopeResult = ManifestReconciler.Execute(
            context.Paths,
            baseline,
            assetsOnlyScope,
            scopePlan,
            ManifestObservationSet.Complete(
                scopePlan,
                assetsOnlyScope,
                new[] { keep }),
            Path.Combine(caseRoot, "scope-reconcile"),
            options);
        Require(
            scopeResult.Changes.ScopeChanged == 1 &&
            scopeResult.Changes.RemovedFromScope == 1 &&
            scopeResult.Changes.Total == 2,
            "Scope change did not distinguish removed-from-scope from deletion.");
        context.PackageScopeSemanticsPassed = true;
    }

    private static void DuplicateGuidFailsClosed(ManifestTestContext context)
    {
        var caseRoot = context.Paths.CreateCaseRoot("manifest-duplicate-guid");
        var scope = AssetsScope();
        var options = DefaultOptions();
        var baseline = ReconcileManifestStore.Publish(
            context.Paths,
            Path.Combine(caseRoot, "baseline"),
            scope,
            new[] { Indexed("Assets/Stable.asset", "stable", revision: 1) },
            options);
        var baselineDescriptor = File.ReadAllBytes(baseline.DescriptorPath);
        var plan = ManifestReconcilePlanner.Create(
            scope,
            scope,
            Intent(TargetedBatch(), manualFull: true),
            maximumSelectors: 8);
        var duplicateGuid = GuidFor("duplicate");
        var exception = RequireThrows<ProjectServiceContractException>(() =>
            ManifestReconciler.Execute(
                context.Paths,
                baseline,
                scope,
                plan,
                ManifestObservationSet.Complete(
                    plan,
                    scope,
                    new[]
                    {
                        IndexedWithGuid("Assets/First.asset", duplicateGuid, revision: 1),
                        IndexedWithGuid("Assets/Second.asset", duplicateGuid, revision: 1)
                    }),
                Path.Combine(caseRoot, "failed-reconcile"),
                options));
        Require(
            exception.Code == "manifest_duplicate_guid" &&
            File.ReadAllBytes(baseline.DescriptorPath).SequenceEqual(baselineDescriptor) &&
            !File.Exists(Path.Combine(
                caseRoot,
                "failed-reconcile",
                "candidate",
                "manifest.json")),
            "Duplicate active GUID published a descriptor or changed the prior Manifest.");
        context.DuplicateGuidRejected = true;
    }

    private static void IncompleteObservationPreservesPrior(ManifestTestContext context)
    {
        var caseRoot = context.Paths.CreateCaseRoot("manifest-incomplete-observation");
        var baselineScope = Scope("settings-v1", "assets-v1", "package-v1");
        var currentScope = Scope("settings-v1", "assets-v1", "package-v2");
        var options = DefaultOptions();
        var baseline = ReconcileManifestStore.Publish(
            context.Paths,
            Path.Combine(caseRoot, "baseline"),
            baselineScope,
            new[]
            {
                Indexed(
                    "Packages/com.example.data/Stable.asset",
                    "package-stable",
                    revision: 1,
                    scopeRoot: "Packages/com.example.data")
            },
            options);
        var descriptorBytes = File.ReadAllBytes(baseline.DescriptorPath);
        var plan = ManifestReconcilePlanner.Create(
            baselineScope,
            currentScope,
            Intent(TargetedBatch()),
            maximumSelectors: 8);
        var exception = RequireThrows<ProjectServiceContractException>(() =>
            ManifestReconciler.Execute(
                context.Paths,
                baseline,
                currentScope,
                plan,
                ManifestObservationSet.Incomplete(
                    plan,
                    currentScope,
                    ManifestObservationFailure.PackageUnavailable,
                    ThrowIfEnumerated()),
                Path.Combine(caseRoot, "failed-reconcile"),
                options));
        Require(
            exception.Code == "manifest_observation_incomplete" &&
            File.ReadAllBytes(baseline.DescriptorPath).SequenceEqual(descriptorBytes) &&
            !Directory.Exists(Path.Combine(caseRoot, "failed-reconcile")),
            "Incomplete Provider observation created a candidate or changed prior state.");
        context.IncompleteObservationRejected = true;
    }

    private static void ManifestCorruptionFailsClosed(ManifestTestContext context)
    {
        var caseRoot = context.Paths.CreateCaseRoot("manifest-corruption");
        var options = DefaultOptions();
        var snapshot = ReconcileManifestStore.Publish(
            context.Paths,
            Path.Combine(caseRoot, "snapshot"),
            AssetsScope(),
            new[] { Indexed("Assets/Stable.asset", "stable", revision: 1) },
            options);
        File.AppendAllText(snapshot.RecordsPath, " ", Encoding.UTF8);
        var exception = RequireThrows<ProjectServiceContractException>(() =>
            ReconcileManifestStore.Open(context.Paths, snapshot.DescriptorPath, options));
        Require(exception.Code == "manifest_records_invalid",
            "Manifest payload corruption used the wrong fail-closed classification.");
        context.CorruptionRejected = true;
    }

    private static void ManifestWritesCannotEscape(ManifestTestContext context)
    {
        var escaped = Path.Combine(
            context.Paths.ProjectRoot,
            "Assets",
            "ManifestMustNotWrite");
        var exception = RequireThrows<ProjectServiceContractException>(() =>
            ReconcileManifestStore.Publish(
                context.Paths,
                escaped,
                AssetsScope(),
                Array.Empty<ManifestRecord>(),
                DefaultOptions()));
        Require(
            exception.Code == "path_outside_project_service_ownership" &&
            !Directory.Exists(escaped),
            "Manifest path confinement failed after creating a source directory.");
    }

    private static void HundredThousandRecordsRemainBounded(ManifestTestContext context)
    {
        var caseRoot = context.Paths.CreateCaseRoot("manifest-scale-100k");
        var options = new ManifestStoreOptions(new ExternalSortOptions(
            ScaleChunkRecords,
            ScaleMergeFanIn,
            MaximumRecordBytes: 64 * 1024));
        var scope = AssetsScope();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var stopwatch = Stopwatch.StartNew();
        var process = Process.GetCurrentProcess();
        process.Refresh();
        var baseline = ReconcileManifestStore.Publish(
            context.Paths,
            Path.Combine(caseRoot, "baseline"),
            scope,
            ScaleRecords(),
            options);
        const string deletedPrefix = "Assets/Scale/D050";
        var plan = ManifestReconcilePlanner.Create(
            scope,
            scope,
            Intent(TargetedBatch(), subtreeHints: new[] { deletedPrefix }),
            maximumSelectors: 128);
        var result = ManifestReconciler.Execute(
            context.Paths,
            baseline,
            scope,
            plan,
            ManifestObservationSet.Complete(
                plan,
                scope,
                Array.Empty<ManifestRecord>()),
            Path.Combine(caseRoot, "reconcile"),
            options);
        stopwatch.Stop();
        process.Refresh();
        var manifestBytes = baseline.Descriptor.RecordsBytes +
            baseline.Descriptor.IdentityBytes;
        var bytesPerRecord = manifestBytes / (double)ScaleRecordCount;
        var maximumChunk = Math.Max(
            baseline.Descriptor.BuildMetrics.MaximumChunkRecordsObserved,
            result.Candidate.Descriptor.BuildMetrics.MaximumChunkRecordsObserved);
        var maximumReaders = Math.Max(
            baseline.Descriptor.BuildMetrics.MaximumMergeReadersObserved,
            result.Candidate.Descriptor.BuildMetrics.MaximumMergeReadersObserved);
        Require(
            baseline.Descriptor.RecordCount == ScaleRecordCount &&
            result.Candidate.Descriptor.RecordCount == ScaleRecordCount - 1000 &&
            result.Changes.Total == 1000 &&
            result.Changes.Removed == 1000,
            "100,000-record subtree reconcile did not stream the expected prefix deletion.");
        Require(
            maximumChunk <= ScaleChunkRecords &&
            maximumReaders <= ScaleMergeFanIn &&
            baseline.Descriptor.BuildMetrics.InitialRunCount > 2,
            "Manifest sort exceeded its fixed record or reader bound.");
        Require(bytesPerRecord <= 768,
            "Synthetic compact Manifest exceeded 768 bytes per logical resource.");

        context.ScaleRecordCount = ScaleRecordCount;
        context.ScaleChangeCount = result.Changes.Total;
        context.ScaleManifestBytes = manifestBytes;
        context.ScaleBytesPerRecord = bytesPerRecord;
        context.ScaleElapsedMilliseconds = stopwatch.ElapsedMilliseconds;
        context.ScalePeakWorkingSetBytes = process.PeakWorkingSet64;
        context.MaximumSortChunkRecords = maximumChunk;
        context.MaximumMergeReaders = maximumReaders;
        var warnings = new List<string>();
        if (stopwatch.Elapsed > TimeSpan.FromSeconds(30))
        {
            warnings.Add("scale_elapsed_over_30s");
        }

        if (process.PeakWorkingSet64 > 512L * 1024 * 1024)
        {
            warnings.Add("peak_working_set_over_512_mib");
        }

        context.AnomalyClassification = warnings.Count == 0
            ? "none"
            : string.Join(',', warnings);

        File.Delete(result.OperationsPath);
        ReconcileManifestStore.DeleteSnapshot(context.Paths, result.Candidate);
        ReconcileManifestStore.DeleteSnapshot(context.Paths, baseline);
        RemoveEmptyDirectory(Path.Combine(caseRoot, "reconcile"));
        RemoveEmptyDirectory(caseRoot);
    }

    private static ManifestStoreOptions DefaultOptions()
    {
        return new ManifestStoreOptions(new ExternalSortOptions(
            MaximumChunkRecords: 16,
            MaximumMergeFanIn: 4,
            MaximumRecordBytes: 64 * 1024));
    }

    private static ManifestScopeDescriptor AssetsScope()
    {
        return new ManifestScopeDescriptor(
            Hash("settings-assets"),
            new[]
            {
                new ManifestRootStamp(
                    "Assets",
                    ManifestRootKind.Assets,
                    Hash("assets-v1"))
            });
    }

    private static ManifestScopeDescriptor Scope(
        string settings,
        string assets,
        string package)
    {
        return new ManifestScopeDescriptor(
            Hash(settings),
            new[]
            {
                new ManifestRootStamp(
                    "Assets",
                    ManifestRootKind.Assets,
                    Hash(assets)),
                new ManifestRootStamp(
                    "Packages/com.example.data",
                    ManifestRootKind.RegistryPackage,
                    Hash(package))
            });
    }

    private static ManifestReconcileIntent Intent(
        SealedChangeBatch batch,
        IReadOnlyList<string>? subtreeHints = null,
        bool offline = false,
        bool manualFull = false)
    {
        return new ManifestReconcileIntent(
            batch,
            subtreeHints ?? Array.Empty<string>(),
            offline,
            manualFull);
    }

    private static SealedChangeBatch TargetedBatch(params string[] paths)
    {
        var observed = DateTimeOffset.Parse("2026-07-27T16:00:00Z");
        return new SealedChangeBatch(
            ReconcileSelection.Targeted,
            observed,
            observed,
            paths.LongLength,
            paths.Select(path => new DirtyPathRecord(
                path,
                SourceObserved: true,
                MetaObserved: true,
                DirtyOperations.Changed)).ToArray(),
            Array.Empty<BulkDirtyReason>());
    }

    private static SealedChangeBatch FullBatch(params BulkDirtyReason[] reasons)
    {
        var observed = DateTimeOffset.Parse("2026-07-27T16:00:00Z");
        return new SealedChangeBatch(
            ReconcileSelection.Full,
            observed,
            observed,
            EventCount: 1,
            Array.Empty<DirtyPathRecord>(),
            reasons);
    }

    private static ManifestRecord Indexed(
        string path,
        string guidSeed,
        int revision,
        string scopeRoot = "Assets")
    {
        return IndexedWithGuid(path, GuidFor(guidSeed), revision, scopeRoot);
    }

    private static ManifestRecord IndexedWithGuid(
        string path,
        string guid,
        int revision,
        string scopeRoot = "Assets")
    {
        return new ManifestRecord(
            path,
            scopeRoot,
            guid,
            "yaml_candidate",
            ManifestRecordState.Indexed,
            Fingerprint(100 + revision, revision, "source"),
            Fingerprint(40 + revision, revision, "meta"));
    }

    private static ManifestRecord MissingMeta(string path, int revision)
    {
        return new ManifestRecord(
            path,
            "Assets",
            null,
            "yaml_candidate",
            ManifestRecordState.MissingMeta,
            Fingerprint(100 + revision, revision, "source"),
            null);
    }

    private static ManifestRecord OrphanMeta(
        string path,
        string guidSeed,
        int revision)
    {
        return new ManifestRecord(
            path,
            "Assets",
            GuidFor(guidSeed),
            "yaml_candidate",
            ManifestRecordState.OrphanMeta,
            null,
            Fingerprint(40 + revision, revision, "meta"));
    }

    private static ManifestRecord InvalidMeta(string path, int revision)
    {
        return new ManifestRecord(
            path,
            "Assets",
            null,
            "yaml_candidate",
            ManifestRecordState.InvalidMeta,
            Fingerprint(100 + revision, revision, "source"),
            Fingerprint(40 + revision, revision, "meta"),
            FailureCode: "yaml_syntax_error");
    }

    private static ManifestFileFingerprint Fingerprint(
        long length,
        int revision,
        string side)
    {
        return new ManifestFileFingerprint(
            length,
            638000000000000000L + revision,
            $"ntfs:{side}:{revision}");
    }

    private static IEnumerable<ManifestRecord> ScaleRecords()
    {
        for (var index = ScaleRecordCount - 1; index >= 0; index--)
        {
            yield return ScaleRecord(index, revision: 1);
        }
    }

    private static IEnumerable<ManifestRecord> ThrowIfEnumerated()
    {
        return Enumerable.Range(0, 1).Select<int, ManifestRecord>(_ =>
            throw new InvalidOperationException(
                "Incomplete observations must be rejected before record enumeration."));
    }

    private static ManifestRecord ScaleRecord(int index, int revision)
    {
        return new ManifestRecord(
            ScalePath(index),
            "Assets",
            index.ToString("x32"),
            "opaque",
            ManifestRecordState.Indexed,
            new ManifestFileFingerprint(
                1024 + revision,
                638000000000000000L + revision,
                null),
            new ManifestFileFingerprint(
                128 + revision,
                638000000000000000L + revision,
                null));
    }

    private static string ScalePath(int index)
    {
        return $"Assets/Scale/D{index / 1000:D3}/A{index:D6}.asset";
    }

    private static string GuidFor(string value)
    {
        return Hash(value)[..32];
    }

    private static string Hash(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))
            .ToLowerInvariant();
    }

    private static TException RequireThrows<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException exception)
        {
            return exception;
        }

        throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static long ToMicroseconds(long elapsedTicks)
    {
        return (long)Math.Round(
            elapsedTicks * 1_000_000d / Stopwatch.Frequency,
            MidpointRounding.AwayFromZero);
    }

    private static void RemoveEmptyDirectory(string path)
    {
        if (Directory.Exists(path) && !Directory.EnumerateFileSystemEntries(path).Any())
        {
            Directory.Delete(path);
        }
    }

    private sealed class ManifestTestContext
    {
        public ManifestTestContext(ProjectServicePaths paths)
        {
            Paths = paths;
        }

        public ProjectServicePaths Paths { get; }

        public int ScaleRecordCount { get; set; }

        public long ScaleChangeCount { get; set; }

        public long ScaleManifestBytes { get; set; }

        public double ScaleBytesPerRecord { get; set; }

        public long ScaleElapsedMilliseconds { get; set; }

        public long ScalePeakWorkingSetBytes { get; set; }

        public int MaximumSortChunkRecords { get; set; }

        public int MaximumMergeReaders { get; set; }

        public bool TargetedPreservedUnchanged { get; set; }

        public bool SubtreeDeletionStreamed { get; set; }

        public bool IdentitySemanticsPassed { get; set; }

        public bool PackageScopeSemanticsPassed { get; set; }

        public bool IncompleteObservationRejected { get; set; }

        public bool DuplicateGuidRejected { get; set; }

        public bool CorruptionRejected { get; set; }

        public string AnomalyClassification { get; set; } = "not_run";
    }
}
