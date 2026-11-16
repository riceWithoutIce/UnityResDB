#if RESDB_PROVIDER_VALIDATION_HARNESS

using System.Text;
using EditorControlPaths = RiceWithoutIce.UnityResDB.Editor.UnityResDBExternalControlPaths;
using EditorControlStore = RiceWithoutIce.UnityResDB.Editor.UnityResDBExternalControlStore;
using EditorCoverageMatcher = RiceWithoutIce.UnityResDB.Editor.UnityResDBCoverageExclusionMatcher;
using EditorFormalBinding = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalCaptureBinding;
using EditorFormalCapture = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalImportCapture;
using EditorSettings = RiceWithoutIce.UnityResDB.Editor.UnityResDBProjectBindingSettings;

namespace Rice.UnityResDB.ProjectService;

internal static class CoverageExclusionContractTests
{
    public const int ExpectedFixtureCount = 5;
    private const string RecursiveRule = "**/AIWork/**";
    private const string UnityVersion = "2022.3.47f1";

    public static IReadOnlyList<ContractFixtureResult> RunFocused(ProjectServicePaths parent)
    {
        ArgumentNullException.ThrowIfNull(parent);
        return new[]
        {
            RunOne("authoritative_settings_binding_hash_and_initialize_are_coherent", () =>
                AuthoritativeSettingsBindingHashAndInitializeAreCoherent(parent)),
            RunOne("recursive_directory_rule_matches_segments_without_substrings", () =>
                RecursiveDirectoryRuleMatchesSegmentsWithoutSubstrings()),
            RunOne("production_inventory_and_body_routes_skip_excluded_subtrees", () =>
                ProductionInventoryAndBodyRoutesSkipExcludedSubtrees(parent)),
            RunOne("formal_callback_queue_preserves_cross_boundary_semantics", () =>
                FormalCallbackQueuePreservesCrossBoundarySemantics(parent)),
            RunOne("malformed_and_unbounded_rules_fail_closed", () =>
                MalformedAndUnboundedRulesFailClosed(parent))
        };
    }

    private static void AuthoritativeSettingsBindingHashAndInitializeAreCoherent(
        ProjectServicePaths parent)
    {
        var root = CreateProject(parent, "settings-binding");
        var projectId = Guid.NewGuid().ToString("D");
        var settingsBytes = EditorSettings.CreateAdoptionBytes(
            projectId,
            new[] { "Assets" },
            new[] { RecursiveRule });
        var settingsPath = Path.Combine(
            root,
            "ProjectSettings",
            "UnityResDBSettings.json");
        File.WriteAllBytes(settingsPath, settingsBytes);

        var settings = EditorSettings.Parse(root, settingsBytes);
        var store = new EditorControlStore(root);
        var first = store.InitializeDefaultWithOutcome(UnityVersion, DateTime.UtcNow);
        var paths = new EditorControlPaths(root);
        var firstBytes = File.ReadAllBytes(paths.ConfigurationPath);
        var second = store.InitializeDefaultWithOutcome(
            UnityVersion,
            DateTime.UtcNow.AddMinutes(1));
        var secondBytes = File.ReadAllBytes(paths.ConfigurationPath);
        var productionPaths = ProjectServicePaths.Production(root);
        var production = new ExternalControlStore(productionPaths)
            .ReadFormalConfiguration();
        production.ValidateFormalAdmission(root);

        var changedBytes = EditorSettings.CreateAdoptionBytes(
            projectId,
            new[] { "Assets" },
            Array.Empty<string>());
        var changed = EditorSettings.Parse(root, changedBytes);
        Require(settings.Excludes.SequenceEqual(new[] { RecursiveRule }) &&
                first.Configuration.Excludes.SequenceEqual(settings.Excludes) &&
                production.Excludes.SequenceEqual(settings.Excludes) &&
                first.Configuration.SettingsHash == settings.SettingsHash &&
                production.SettingsHash == settings.SettingsHash &&
                production.ConfigurationHash == first.Configuration.ConfigurationHash &&
                second.Configuration.ConfigurationHash == first.Configuration.ConfigurationHash &&
                firstBytes.SequenceEqual(secondBytes) &&
                settings.InstanceId == changed.InstanceId &&
                settings.SettingsHash != changed.SettingsHash &&
                !second.BindingCommitted && !second.AuxiliaryStateChanged &&
                !Directory.Exists(productionPaths.ManifestJobsRoot),
            "Settings, binding, hashes, identity, or non-indexing idempotence diverged.");
    }

    private static void RecursiveDirectoryRuleMatchesSegmentsWithoutSubstrings()
    {
        var shared = new EditorCoverageMatcher(new[]
        {
            RecursiveRule,
            "Assets/Generated"
        });
        var production = new ProductionExcludeMatcher(new[]
        {
            RecursiveRule,
            "Assets/Generated"
        });
        var excluded = new[]
        {
            "Assets/AIWork",
            "Assets/AIWork/Root.asset",
            "Assets/Feature/AIWork/Deep.asset",
            "Packages/com.example.tools/AIWork/Nested.asset",
            "Assets/Generated/Concrete.asset"
        };
        var included = new[]
        {
            "Assets/Feature",
            "Assets/AIWorker/Ordinary.asset",
            "Assets/MyAIWork/Ordinary.asset",
            "Assets/Feature/AIWork.asset",
            "Assets/Ordinary/FileAIWork.asset"
        };
        Require(excluded.All(path => shared.IsExcluded(path) && production.IsExcluded(path)) &&
                included.All(path => !shared.IsExcluded(path) && !production.IsExcluded(path)),
            "Recursive directory matching diverged or matched a substring/ordinary file.");
    }

    private static void ProductionInventoryAndBodyRoutesSkipExcludedSubtrees(
        ProjectServicePaths parent)
    {
        var root = CreateProject(parent, "inventory");
        WriteAsset(root, "Assets/Included.asset", '1');
        WriteAsset(root, "Assets/AIWork/RootExcluded.asset", '2');
        WriteAsset(root, "Assets/Feature/AIWork/DeepExcluded.asset", '3');
        WriteAsset(root, "Assets/AIWorker/IncludedSibling.asset", '4');

        var token = new string('a', 64);
        var sourceRoot = new ProductionSourceRoot(
            new ManifestRootStamp("Assets", ManifestRootKind.Assets, token),
            new IndexWorkerSourceRoot(
                "Assets",
                Path.Combine(root, "Assets"),
                ManifestRootKind.Assets,
                token,
                SyntheticFixture: true));
        var matcher = new ProductionExcludeMatcher(new[] { RecursiveRule });
        var binding = SourceEpochKernel.FreezeBindingForIntegration(
            new SourceEpochBindingInput(
                new[] { "Assets" },
                new[] { RecursiveRule },
                SourceEpochPathComparison.OrdinalIgnoreCase,
                "coverage_policy",
                "coverage_profile",
                new string('b', 64)));
        var inventory = new SourceEpochProductionInventory(
                new[] { sourceRoot },
                matcher,
                NullSourceEpochProductionObserver.Instance)
            .CaptureAsync(binding, CancellationToken.None)
            .AsTask()
            .GetAwaiter()
            .GetResult();
        var reads = new List<ProductionManifestReadObservation>();
        var records = ProductionManifestScanner.EnumerateFromInventory(
                inventory.Entries,
                new[] { sourceRoot },
                matcher,
                CancellationToken.None,
                reads.Add)
            .ToArray();
        var expected = new[]
        {
            "Assets/AIWorker/IncludedSibling.asset",
            "Assets/Included.asset"
        };
        Require(inventory.SourceContentBytesRead == 0 && inventory.MetaContentBytesRead == 0 &&
                inventory.Entries.Select(value => value.LogicalPath)
                    .OrderBy(value => value, StringComparer.Ordinal)
                    .SequenceEqual(expected) &&
                records.Select(value => value.LogicalPath)
                    .OrderBy(value => value, StringComparer.Ordinal)
                    .SequenceEqual(expected) &&
                reads.Count == 4,
            "Production Inventory or body routes entered an excluded AIWork subtree.");
    }

    private static void FormalCallbackQueuePreservesCrossBoundarySemantics(
        ProjectServicePaths parent)
    {
        var root = CreateProject(parent, "callbacks");
        var projectId = Guid.NewGuid().ToString("D");
        var settingsBytes = EditorSettings.CreateAdoptionBytes(
            projectId,
            new[] { "Assets" },
            new[] { RecursiveRule });
        File.WriteAllBytes(
            Path.Combine(root, "ProjectSettings", "UnityResDBSettings.json"),
            settingsBytes);
        var settings = EditorSettings.Parse(root, settingsBytes);
        var editorStore = new EditorControlStore(root);
        var initialized = editorStore.InitializeDefaultWithOutcome(UnityVersion, DateTime.UtcNow);
        var binding = new EditorFormalBinding(
            root,
            settings.ProjectId,
            settings.InstanceId,
            settings.SettingsHash,
            settings.Roots,
            settings.Excludes);
        var editorPaths = new EditorControlPaths(root);
        // Initialization may prepare empty legacy directories. Capture must preserve
        // that exact old-queue file state, rather than requiring directories absent.
        var legacyQueueRoot = Path.Combine(editorPaths.ResDbRoot, "control", "import-queue-v2");
        string[] LegacyQueueFiles() => !Directory.Exists(legacyQueueRoot) ? Array.Empty<string>() :
            Directory.EnumerateFiles(legacyQueueRoot, "*", SearchOption.AllDirectories)
                .Order(StringComparer.Ordinal).Select(path => Path.GetRelativePath(legacyQueueRoot, path) + ":" +
                    Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path)))).ToArray();
        var legacyQueueBefore = LegacyQueueFiles();
        EditorFormalCapture.ClearForTests();
        var result = EditorFormalCapture.Record(
            binding,
            new[]
            {
                "Assets/AIWork/ExcludedImport.asset",
                "Assets/AIWorker/IncludedImport.asset"
            },
            new[]
            {
                "Assets/Feature/AIWork/ExcludedDelete.asset.meta",
                "Assets/Ordinary/IncludedDelete.asset.meta"
            },
            new[]
            {
                "Assets/Ordinary/Entered.asset",
                "Assets/Feature/AIWork/Exited.asset",
                "Assets/Feature/AIWork/StillExcluded.asset",
                "Assets/Ordinary/MovedNew.asset"
            },
            new[]
            {
                "Assets/AIWork/Entered.asset",
                "Assets/Ordinary/Exited.asset",
                "Assets/AIWork/StillExcluded.asset",
                "Assets/Ordinary/MovedOld.asset"
            },
            editorPaths.ResDbRoot);
        var productionPaths = ProjectServicePaths.Production(root);
        var productionConfiguration = new ExternalControlStore(productionPaths)
            .ReadFormalConfiguration();
        var journal = new RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal(
            editorPaths.ResDbRoot, productionConfiguration.ProjectId, productionConfiguration.InstanceId,
            productionConfiguration.ConfigurationHash);
        var producer = journal.ReadProducer();
        var head = journal.ValidateHead(producer);
        var epoch = RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal.S(producer, "queue_epoch");
        var observation = journal.Read(journal.ObservationPath(epoch, 1), "resdb-formal-base-observation-v1",
            RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal.MaximumObservationBytes,
            "sequence", "imported", "deleted", "moved");
        var moves = RiceWithoutIce.UnityResDB.Editor.UnityResDBJson.RequireArray(observation["moved"], "moved")
            .Select(value => RiceWithoutIce.UnityResDB.Editor.UnityResDBJson.RequireObject(value, "move")).ToArray();
        Require(result.Outcome == RiceWithoutIce.UnityResDB.Editor.UnityResDBCaptureOutcome.Recorded &&
                initialized.Configuration.Excludes.SequenceEqual(new[] { RecursiveRule }) &&
                RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal.N(head, "high_watermark") == 1 &&
                RiceWithoutIce.UnityResDB.Editor.UnityResDBJson.RequireStringArray(observation, "imported", "observation")
                    .SequenceEqual(new[] { "Assets/AIWorker/IncludedImport.asset" }) &&
                RiceWithoutIce.UnityResDB.Editor.UnityResDBJson.RequireStringArray(observation, "deleted", "observation")
                    .SequenceEqual(new[] { "Assets/Ordinary/IncludedDelete.asset" }) &&
                moves.Select(value => RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal.S(value, "from_path"))
                    .SequenceEqual(new[] { "Assets/AIWork/Entered.asset", "Assets/Ordinary/Exited.asset", "Assets/Ordinary/MovedOld.asset" }) &&
                moves.Select(value => RiceWithoutIce.UnityResDB.Editor.UnityResDBFormalObservationJournal.S(value, "to_path"))
                    .SequenceEqual(new[] { "Assets/Ordinary/Entered.asset", "Assets/Feature/AIWork/Exited.asset", "Assets/Ordinary/MovedNew.asset" }) &&
                legacyQueueBefore.SequenceEqual(LegacyQueueFiles()) &&
                (!Directory.Exists(Path.Combine(legacyQueueRoot, "observations")) ||
                    !Directory.EnumerateFileSystemEntries(Path.Combine(legacyQueueRoot, "observations")).Any()),
            "Formal journal filtering lost exclusions, original cross-boundary move pairs, or isolated queue routing.");
    }

    private static void MalformedAndUnboundedRulesFailClosed(ProjectServicePaths parent)
    {
        var root = CreateProject(parent, "invalid-rules");
        var invalid = new[]
        {
            "/Assets/AIWork",
            "Assets/../AIWork",
            "Assets\\AIWork",
            "Assets/Bad\0Rule",
            "**/**",
            "Assets/*/AIWork",
            "**/AIWork/*",
            "**/AIWork/**/More",
            "Packages/com.example/Outside"
        };
        foreach (var rule in invalid)
        {
            var bytes = EditorSettings.CreateAdoptionBytes(
                Guid.NewGuid().ToString("D"),
                new[] { "Assets" },
                new[] { rule });
            var failure = ObserveFailure(() => EditorSettings.Parse(root, bytes));
            Require(failure is InvalidDataException,
                "Malformed exclusion was admitted: " + Escape(rule));
        }

        var concrete = EditorSettings.CreateAdoptionBytes(
            Guid.NewGuid().ToString("D"),
            new[] { "Assets" },
            new[] { "Assets/Generated" });
        Require(EditorSettings.Parse(root, concrete).Excludes
                .SequenceEqual(new[] { "Assets/Generated" }),
            "The established bounded concrete-prefix exclusion was rejected.");
    }

    private static string CreateProject(ProjectServicePaths parent, string name)
    {
        var root = parent.CreateCaseRoot(
            "coverage-exclusion-" + name + "-" + Guid.NewGuid().ToString("N")[..8]);
        foreach (var directory in new[] { "Assets", "Packages", "ProjectSettings" })
        {
            Directory.CreateDirectory(Path.Combine(root, directory));
        }
        return root;
    }

    private static void WriteAsset(string projectRoot, string logicalPath, char guidDigit)
    {
        var physicalPath = Path.Combine(
            projectRoot,
            logicalPath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(physicalPath)!);
        File.WriteAllText(
            physicalPath,
            "%YAML 1.1\n--- !u!114 &1\nMonoBehaviour:\n  m_Name: Fixture\n",
            new UTF8Encoding(false));
        File.WriteAllText(
            physicalPath + ".meta",
            "fileFormatVersion: 2\nguid: " + new string(guidDigit, 32) + "\n",
            new UTF8Encoding(false));
    }

    private static ContractFixtureResult RunOne(string name, Action body)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            body();
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                true,
                stopwatch.ElapsedTicks * 1_000_000L / System.Diagnostics.Stopwatch.Frequency,
                "All assertions passed.");
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            return new ContractFixtureResult(
                name,
                false,
                stopwatch.ElapsedTicks * 1_000_000L / System.Diagnostics.Stopwatch.Frequency,
                exception.GetType().Name + ": " + exception.Message);
        }
    }

    private static Exception? ObserveFailure(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            return exception;
        }
        return null;
    }

    private static string Escape(string value)
    {
        return value.Replace("\0", "\\0");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}

#endif
